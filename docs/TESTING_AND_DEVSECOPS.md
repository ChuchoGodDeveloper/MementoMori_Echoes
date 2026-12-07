# Estrategia de Pruebas Locales y Pipeline DevSecOps (100% Gratuito)

## Arquitectura Híbrida (Local Unity + CI Gratuito en la Nube)
Este proyecto **no utiliza `game-ci` en la nube** para evitar dependencias de licencias de Unity en runners remotos. En su lugar:
- **Validación Unity completa (300+ pruebas reales)** se ejecuta localmente en Unity `6000.6.2f1` batchmode mediante scripts en `scripts/` y Git hooks en `.githooks/`.
- **Validación DevSecOps y de Higiene en GitHub Actions** se ejecuta gratis en cada push y Pull Request utilizando exclusivamente herramientas Open Source y capacidades nativas gratuitas para repositorios públicos.

## Capas de Pruebas Locales
1. **`AutomatedTestSuite.cs`** (48 pruebas de integración de gameplay, físicas 2D, escenas, enemigos, jefe y prefabs).
2. **`SaveSystemTests.cs`** (7 pruebas base de `MementoMori.Persistence`).
3. **7 Suites Especializadas en `Assets/_Project/Editor/Tests/`** (260+ pruebas NUnit):
   - `SaveContractAndFuzzTests.cs`: Contratos JSON v1, fuzzing de corrupción, path traversal en `slotKey`, property-based simulation (1,000 ops), resiliencia en disco.
   - `SceneAndPrefabIntegrityTests.cs`: Validación dinámica de todas las escenas en `EditorBuildSettings` y prefabs (0 Missing Scripts, 0 Transforms NaN, 0 colliders degenerados, contratos de escena).
   - `AssetAndMetaHygieneTests.cs`: `.meta` faltantes/huérfanos, GUIDs duplicados, nombres cross-platform, prohibición de secretos, dimensiones de texturas.
   - `ArchitectureAndSecurityGuardrailTests.cs`: Aislamiento de `MementoMori.Persistence`, fugas de `UnityEditor`, APIs obsoletas, guardrails SAST C# y compatibilidad `JsonUtility` por reflexión.
   - `PlayerStatsAndCombatContractTests.cs`: Contratos numéricos de Salud, Maná, daño, invulnerabilidad, movimiento y combate de Lúmen.
   - `EnemyBossAndEnvironmentContractTests.cs`: Contratos de `GreaterShadowBoss`, `ShadowSentinel`, `TimedRuneChallenge`, `AmbushArena`, `BlueLantern`, `MemoryFragment`.
   - `PerformanceAndMemoryBudgetTests.cs`: Benchmarks deterministas (0 B GC en consultas O(1), tiempo de serialización y presupuesto de payload).

## Comandos Locales
- Higiene rápida (sin abrir Unity): `python scripts/unity_repo_hygiene.py`
- Suite completa Unity (EditMode NUnit + `AutomatedTestSuite`): `powershell -ExecutionPolicy Bypass -File scripts/run_unity_tests.ps1`
- Activar Git hooks versionados: `powershell -ExecutionPolicy Bypass -File scripts/install_hooks.ps1`

## Gates Gratuitos en GitHub Actions
- **Unity Repo Hygiene** (`scripts/unity_repo_hygiene.py`)
- **Actionlint** (validación sintáctica de workflows YAML)
- **Gitleaks OSS** (detección de secretos en commits y árbol de trabajo)
- **Semgrep OSS** (SAST sobre C# y Python)
- **CodeQL** (análisis semántico nativo de GitHub para `csharp` y `python`)
- **Trivy** (escaneo de vulnerabilidades y configuraciones inseguras)
- **Dependency Review** (revisión de dependencias en Pull Requests)
- **Anchore SBOM (CycloneDX)** (generación de inventario de componentes como artifact)
