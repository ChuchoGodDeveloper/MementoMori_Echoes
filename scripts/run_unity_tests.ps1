param(
    [string]$UnityPath = "",
    [switch]$SkipAutomatedSuite
)

$ErrorActionPreference = "Stop"
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path

if ([string]::IsNullOrWhiteSpace($UnityPath)) {
    $versionFile = Join-Path $RepoRoot "ProjectSettings\ProjectVersion.txt"
    $match = Select-String -Path $versionFile -Pattern "m_EditorVersion:\s*(\S+)"
    $editorVersion = $match.Matches[0].Groups[1].Value
    $candidate = "C:\Program Files\Unity\Hub\Editor\$editorVersion\Editor\Unity.exe"
    if (Test-Path $candidate) {
        $UnityPath = $candidate
    } else {
        throw "No se encontró Unity.exe para la versión $editorVersion en $candidate. Pasa -UnityPath."
    }
}

Write-Host "=== 1/3: Higiene del Repositorio ===" -ForegroundColor Cyan
python (Join-Path $RepoRoot "scripts\unity_repo_hygiene.py")
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$TempDir = Join-Path $RepoRoot "Temp\LocalTestRuns"
New-Item -ItemType Directory -Force -Path $TempDir | Out-Null

Write-Host "=== 2/3: NUnit EditMode Tests ===" -ForegroundColor Cyan
$nunitXml = Join-Path $TempDir "nunit_editmode_results.xml"
$nunitLog = Join-Path $TempDir "nunit_editmode.log"
$p1 = Start-Process -FilePath $UnityPath -ArgumentList @(
    "-batchmode", "-nographics",
    "-projectPath", "`"$RepoRoot`"",
    "-runTests", "-testPlatform", "EditMode",
    "-testResults", "`"$nunitXml`"",
    "-logFile", "`"$nunitLog`""
) -Wait -PassThru -NoNewWindow

if ($p1.ExitCode -ne 0) {
    Write-Error "NUnit EditMode tests fallaron (ExitCode: $($p1.ExitCode)). Revisa $nunitLog"
    exit $p1.ExitCode
}

[xml]$xmlDoc = Get-Content $nunitXml
$runNode = $xmlDoc.'test-run'
Write-Host "NUnit EditMode: $($runNode.passed)/$($runNode.total) pasadas (failed=$($runNode.failed))" -ForegroundColor Green
if ([int]$runNode.failed -gt 0) { exit 1 }

if (-not $SkipAutomatedSuite) {
    Write-Host "=== 3/3: AutomatedTestSuite (48 pruebas de gameplay/escena) ===" -ForegroundColor Cyan
    $suiteLog = Join-Path $TempDir "automated_suite.log"
    $p2 = Start-Process -FilePath $UnityPath -ArgumentList @(
        "-batchmode", "-nographics", "-quit",
        "-projectPath", "`"$RepoRoot`"",
        "-executeMethod", "MementoMori.Testing.AutomatedTestSuite.RunAllTests",
        "-logFile", "`"$suiteLog`""
    ) -Wait -PassThru -NoNewWindow

    if ($p2.ExitCode -ne 0) {
        Write-Error "AutomatedTestSuite falló (ExitCode: $($p2.ExitCode)). Revisa $suiteLog"
        exit $p2.ExitCode
    }
    Get-Content (Join-Path $RepoRoot "test_results.txt") -Encoding UTF8 | Select-Object -Last 6
}

Write-Host "=== TODAS LAS VERIFICACIONES LOCALES SUPERADAS ===" -ForegroundColor Green
