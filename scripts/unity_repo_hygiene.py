#!/usr/bin/env python3
"""
Unity Repository Hygiene & Security Guardrails Checker.
Cross-platform (Windows local + Ubuntu GitHub Actions), zero third-party dependencies.
"""

from __future__ import annotations

import os
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ASSETS_DIR = ROOT / "Assets"
PROJECT_SETTINGS_DIR = ROOT / "ProjectSettings"
SCRIPTS_DIR = ASSETS_DIR / "_Project" / "Scripts"

GUID_RE = re.compile(r"^guid:\s*([0-9a-fA-F]{32})\s*$", re.MULTILINE)
SCENE_PATH_RE = re.compile(r"^\s*path:\s*(Assets/.+\.unity)\s*$", re.MULTILINE)
PERSONAL_PATH_RE = re.compile(r"[A-Za-z]:[/\\]Users[/\\]")
SECRET_RE = re.compile(
    r"(ghp_[A-Za-z0-9]{20,}|gho_[A-Za-z0-9]{20,}|AKIA[0-9A-Z]{16}|BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY)"
)
FORBIDDEN_EXTENSIONS = {".ulf", ".env", ".pem", ".key", ".p12", ".pfx"}
FORBIDDEN_TRACKED_PREFIXES = (
    "Library/",
    "Temp/",
    "Obj/",
    "Build/",
    "Builds/",
    "Logs/",
    "UserSettings/",
    ".vs/",
)
MAX_NON_LFS_BYTES = 5 * 1024 * 1024  # 5 MB


def check_meta_and_guids(errors: list[str]) -> None:
    if not ASSETS_DIR.exists():
        errors.append("Missing Assets/ directory.")
        return

    seen_guids: dict[str, Path] = {}

    for dirpath, dirnames, filenames in os.walk(ASSETS_DIR):
        dp = Path(dirpath)
        for d in dirnames:
            sub = dp / d
            meta = Path(str(sub) + ".meta")
            if not meta.exists():
                errors.append(f"Missing .meta for directory: {sub.relative_to(ROOT)}")

        for f in filenames:
            fp = dp / f
            if f.endswith(".meta"):
                target = Path(str(fp)[:-5])
                if not target.exists():
                    errors.append(f"Orphan .meta file: {fp.relative_to(ROOT)}")
                try:
                    content = fp.read_text(encoding="utf-8", errors="replace")
                except OSError as exc:
                    errors.append(f"Cannot read {fp.relative_to(ROOT)}: {exc}")
                    continue
                m = GUID_RE.search(content)
                if m:
                    guid = m.group(1).lower()
                    if guid in seen_guids:
                        errors.append(
                            f"Duplicate GUID {guid}: {seen_guids[guid].relative_to(ROOT)} <-> {fp.relative_to(ROOT)}"
                        )
                    else:
                        seen_guids[guid] = fp
            else:
                meta = Path(str(fp) + ".meta")
                if not meta.exists():
                    errors.append(f"Missing .meta for file: {fp.relative_to(ROOT)}")


def check_build_settings(errors: list[str]) -> None:
    ebs = PROJECT_SETTINGS_DIR / "EditorBuildSettings.asset"
    if not ebs.exists():
        errors.append("Missing ProjectSettings/EditorBuildSettings.asset")
        return

    content = ebs.read_text(encoding="utf-8", errors="replace")
    scenes = SCENE_PATH_RE.findall(content)
    if not scenes:
        errors.append("No scenes registered in EditorBuildSettings.asset")
        return

    if not scenes[0].endswith("MainMenu.unity"):
        errors.append(f"Index 0 in EditorBuildSettings must be MainMenu.unity, found: {scenes[0]}")

    for scene_rel in scenes:
        if not (ROOT / scene_rel).exists():
            errors.append(f"Build scene missing on disk: {scene_rel}")


def check_runtime_scripts(errors: list[str]) -> None:
    if not SCRIPTS_DIR.exists():
        errors.append("Missing Assets/_Project/Scripts directory.")
        return

    for cs_file in SCRIPTS_DIR.rglob("*.cs"):
        rel = cs_file.relative_to(ROOT)
        lines = cs_file.read_text(encoding="utf-8", errors="replace").splitlines()
        editor_depth = 0
        for idx, raw in enumerate(lines, start=1):
            stripped = raw.strip()
            if stripped.startswith("#if") and "UNITY_EDITOR" in stripped:
                editor_depth += 1
            elif stripped.startswith("#endif") and editor_depth > 0:
                editor_depth -= 1
            elif editor_depth == 0 and re.match(r"^using\s+UnityEditor\b", stripped):
                errors.append(f"UnityEditor leak outside #if UNITY_EDITOR: {rel}:{idx}")


def check_git_tracked_hygiene(errors: list[str]) -> None:
    if not (ROOT / ".git").exists():
        return

    try:
        out = subprocess.check_output(
            ["git", "ls-files", "-z"], cwd=ROOT, stderr=subprocess.STDOUT
        )
    except (OSError, subprocess.CalledProcessError) as exc:
        errors.append(f"git ls-files failed: {exc}")
        return

    try:
        lfs_out = subprocess.check_output(
            ["git", "lfs", "ls-files", "-n"], cwd=ROOT, stderr=subprocess.DEVNULL
        ).decode("utf-8", errors="replace")
        lfs_files = {line.strip() for line in lfs_out.splitlines() if line.strip()}
    except (OSError, subprocess.CalledProcessError):
        lfs_files = set()

    for raw_path in out.decode("utf-8", errors="replace").split("\0"):
        if not raw_path:
            continue
        norm = raw_path.replace("\\", "/")
        for prefix in FORBIDDEN_TRACKED_PREFIXES:
            if norm.startswith(prefix):
                errors.append(f"Forbidden Unity generated path tracked in Git: {norm}")

        p = ROOT / norm
        name = p.name
        if p.suffix.lower() in FORBIDDEN_EXTENSIONS or name.startswith(".env") or name.startswith("id_rsa"):
            errors.append(f"Forbidden secret/license file tracked in Git: {norm}")

        if p.is_file() and norm not in lfs_files and p.stat().st_size > MAX_NON_LFS_BYTES:
            errors.append(f"Large binary (>5MB) tracked outside Git LFS: {norm}")

        if p.is_file() and p.suffix.lower() in {".cs", ".py", ".ps1", ".sh", ".yml", ".yaml", ".json", ".md"}:
            if norm in {"scripts/unity_repo_hygiene.py"} or norm.startswith("Assets/_Project/Editor/Tests/"):
                continue
            text = p.read_text(encoding="utf-8", errors="replace")
            if PERSONAL_PATH_RE.search(text):
                errors.append(f"Personal user path detected in tracked file: {norm}")
            if SECRET_RE.search(text):
                errors.append(f"Potential hardcoded secret detected in tracked file: {norm}")


def main() -> int:
    errors: list[str] = []
    check_meta_and_guids(errors)
    check_build_settings(errors)
    check_runtime_scripts(errors)
    check_git_tracked_hygiene(errors)

    if errors:
        print("UNITY REPO HYGIENE FAILED:", file=sys.stderr)
        for err in errors:
            print(f"  - {err}", file=sys.stderr)
        return 1

    print("UNITY REPO HYGIENE PASSED (0 errors).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
