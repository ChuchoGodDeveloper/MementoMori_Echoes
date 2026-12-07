# Memento Mori: El Eco de las Sombras

Metroidvania 2D desarrollado en **Unity 6 (`6000.6.2f1`)** con arquitectura modular orientada a persistencia desacoplada (`MementoMori.Persistence`), flujo **GitFlow**, suite de **300+ pruebas automatizadas locales** y pipeline **DevSecOps 100% gratuito** en GitHub Actions.

## Requisitos
- **Unity `6000.6.2f1`**
- **Git + Git LFS** (`git lfs install`)
- **Python 3.10+** (para `scripts/unity_repo_hygiene.py`)
- **PowerShell 5.1+** (Windows)

## Inicio Rápido
```powershell
# 1. Activar los Git hooks versionados (.githooks)
powershell -ExecutionPolicy Bypass -File scripts/install_hooks.ps1

# 2. Ejecutar verificación rápida de higiene (sin Unity)
python scripts/unity_repo_hygiene.py

# 3. Ejecutar la suite completa de 300+ pruebas en Unity batchmode
powershell -ExecutionPolicy Bypass -File scripts/run_unity_tests.ps1
```

## Estructura del Monorepo
- `Assets/_Project/Scripts/Persistence/` — Sistema de guardado atómico y estado de progresión (`MementoMori.Persistence`).
- `Assets/_Project/Editor/Tests/` — Suites NUnit especializadas (fuzzing, integridad de escenas/prefabs, higiene, guardrails de seguridad/arquitectura, contratos y rendimiento).
- `Assets/_Project/Editor/AutomatedTestSuite.cs` — Suite de integración de gameplay y escenas (48 pruebas).
- `scripts/` — Scripts de higiene multiplataforma y ejecución local de pruebas Unity.
- `.githooks/` — Hooks `pre-commit` (rápido) y `pre-push` (suite completa).
- `.github/` — Workflows DevSecOps gratuitos (CodeQL, Semgrep, Trivy, Gitleaks, Dependency Review, SBOM, Actionlint, Unity Hygiene).
- `docs/` — Documentación de [GitFlow](docs/GITFLOW.md) y [Testing & DevSecOps](docs/TESTING_AND_DEVSECOPS.md).
