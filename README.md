# Memento Mori: El Eco de las Sombras

Metroidvania 2D desarrollado en **Unity 6 (`6000.6.2f1`)** con arquitectura modular orientada a persistencia desacoplada (`MementoMori.Persistence`), arte pixel art propio, animación procedural, flujo **GitFlow** y verificación automatizada en **EditMode + PlayMode**.

## Índice de Documentación (`docs/`)
1. [01. Onboarding y Arquitectura](docs/01_ONBOARDING_Y_ARQUITECTURA.md) — Requisitos, estructura de carpetas, `.asmdef`, GitFlow y advertencia sobre `WorldPopulationBuilder`.
2. [02. Sistemas, Mecánicas y Controles](docs/02_SISTEMAS_MECANICAS_Y_CONTROLES.md) — `PlayerInputReader`, mapa de teclas, arquitectura de scripts core, Tags/Layers/Sorting Orders y `PhysicsMaterial2D`.
3. [03. Arte, Sprites, Animación y Audio](docs/03_ARTE_SPRITES_Y_AUDIO.md) — Inventario de `Assets/Art/Sprites/`, `SpriteImportConfigurator`, `ProceduralSpriteAnimator`, `AudioManager` y `VFXManager`.
4. [04. Escenas y Niveles (General)](docs/04_ESCENAS_Y_NIVELES_GENERAL.md) — Orden en Build Settings y resumen de `BosqueDelOlvido_Tutorial` y `TorreonDelJuicio`.
5. [05. Escenario 2: `CavernasDelLamento.unity`](docs/05_ESCENARIO_2_CAVERNAS_DEL_LAMENTO.md) — Desglose completo de geometría, enemigos, acertijos, cámara, parallax y pendientes.
6. [06. Pruebas y QA](docs/06_PRUEBAS_Y_QA.md) — Comandos y cobertura de Higiene, EditMode (`906`), AutomatedTestSuite (`48`) y PlayMode (`5`).
- [GitFlow del Proyecto](docs/GITFLOW.md)
- [Testing & DevSecOps](docs/TESTING_AND_DEVSECOPS.md)

## Inicio Rápido
```powershell
# 1. Activar los Git hooks versionados (.githooks)
powershell -ExecutionPolicy Bypass -File scripts/install_hooks.ps1

# 2. Verificación rápida de higiene (sin abrir Unity)
python scripts/unity_repo_hygiene.py

# 3. Suite EditMode + AutomatedTestSuite (con Unity Editor cerrado)
powershell -ExecutionPolicy Bypass -File scripts/run_unity_tests.ps1
```
