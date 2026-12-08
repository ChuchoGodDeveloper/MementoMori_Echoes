# 01. Onboarding y Arquitectura — *Memento Mori: El Eco de las Sombras*

## 1. Requisitos de Entorno y Configuración de Unity
- **Versión exacta de Unity:** `6000.6.2f1` (`770e33f6875c`), verificada en `ProjectSettings/ProjectVersion.txt`.
- **Sistema de entrada (`ProjectSettings/ProjectSettings.asset`):** `activeInputHandler: 0` (**Legacy Input Manager**). No hay archivos `.inputactions` del New Input System en el proyecto.
- **Paquetes principales (`Packages/manifest.json`):**
  - `com.unity.ugui` (`2.0.0`) — UI en runtime (`RuntimeUiOverlayBuilder` y `GameHUD`).
  - `com.unity.ide.visualstudio` (`2.0.26`) y `com.unity.ide.rider` (`3.0.38`).
  - Módulos integrados de Unity (`physics2d`, `physicscore2d`, `particlesystem`, `animation`, `audio`, `tilemap`, `ui`, `uielements`, `jsonserialize`, etc.).
- **Herramientas locales recomendadas:**
  - **Git + Git LFS** (`git lfs install`).
  - **Python 3.10+** (para `scripts/unity_repo_hygiene.py`).
  - **PowerShell 5.1+** (Windows, para `scripts/install_hooks.ps1` y `scripts/run_unity_tests.ps1`).

## 2. Estructura del Repositorio y `.asmdef`
```text
MementoMori_Echoes/
├── Assets/
│   ├── Art/Sprites/                # Arte pixel art importado (69 PNGs en 8 categorías)
│   │   ├── Backgrounds/            # 12 fondos parallax (ForestRuinsBg, LamentCavernsBg, JudgmentTowerBg)
│   │   ├── Bosses/                 # 4 sprites de jefes
│   │   ├── Characters/             # Lumen_01.png
│   │   ├── Enemies/                # 18 sprites (variantes _01.._04)
│   │   ├── Props_Traps/            # 20 props, reliquias, farol, cuervos, puertas y pinchos
│   │   ├── Tiles_Platforms/        # 6 tiles: ForestGroundTile_01/02, FloatingMossPlatform_01/02, ObsidianWall_01, StoneWall_Dark
│   │   ├── VFX/                    # ArcaneBurstVfx_01.png
│   │   └── Weapons_Projectiles/    # 6 sprites (CrystalScythe_01/02, LightOrb_01/02, BoneSpear_01/02)
│   ├── Editor/
│   │   └── SpriteImportConfigurator.cs  # Configurador de TextureImporter para Assets/Art/Sprites/
│   └── _Project/
│       ├── Animations/             # Controladores/clips legacy (desactivados en runtime para usar sprites nuevos)
│       ├── Editor/
│       │   ├── MementoMori.Editor.asmdef
│       │   ├── AutomatedTestSuite.cs
│       │   ├── SaveSystemTests.cs
│       │   ├── SceneSetupTool.cs
│       │   ├── SpriteAssetPipeline.cs
│       │   ├── WorldPopulationBuilder.cs
│       │   └── Tests/              # 15 suites NUnit EditMode
│       ├── Physics/                # SubsoilNoFriction.physicsMaterial2D
│       ├── Prefabs/                # BoneSpear.prefab, LightOrb.prefab
│       ├── Scenes/                 # MainMenu, BosqueDelOlvido_Tutorial, CavernasDelLamento, TorreonDelJuicio
│       ├── Scripts/
│       │   ├── MementoMori.Runtime.asmdef
│       │   ├── Combat/             # IDamageable, LightOrbProjectile, PlayerCombat, PostureSystem
│       │   ├── Core/               # AudioManager, CameraFollow2D, CombatFeedbackCoordinator, GameManager, GameplaySceneBootstrapper, ProceduralSpriteAnimator, SpriteVariantSelector, VFXManager
│       │   ├── Echoes/             # EchoCatalog, EchoCategory, EchoEffectType, EchoLoadoutController, EchoSO
│       │   ├── Enemies/            # EnemyBase, BossBase, arquetipos y jefes (25 archivos)
│       │   ├── Environment/        # AcidPoolVisual, AmbushArena, BlueLantern, FallKillZone, MovingPlatform, NPCGuardian, ParallaxBackground, SealedDoor, SpikeTrap, TimedRuneChallenge, ToxicMist, etc. (19 archivos)
│       │   ├── Narrative/          # DialogueSystem, EndingResolver
│       │   ├── Persistence/        # AbilityId, GameSaveManager, ISaveStorage, JsonFileSaveStorage, ProgressionState, SaveData, SaveSerializer
│       │   ├── Player/             # ControlProfile, PlayerController2D, PlayerInputReader, PlayerStats
│       │   ├── UI/                 # DialogueUIController, EndingScreenController, GameHUD, GameHudController, InventoryUIController, LanternEchoMenuController, MainMenuController, PauseSettingsUIController, RuntimeUiOverlayBuilder, WorldMapUIController
│       │   └── World/              # WorldMapRegistry, WorldMapTracker
│       ├── Sprites/                # Sprites procedurales legacy (conservados por compatibilidad de referencias)
│       └── Tests/PlayMode/
│           ├── MementoMori.PlayModeTests.asmdef
│           └── RuntimeGameplayVerificationTests.cs
├── docs/                           # Documentación técnica, GitFlow y DevSecOps
└── scripts/
    ├── install_hooks.ps1
    ├── run_unity_tests.ps1
    └── unity_repo_hygiene.py
```

### Assembly Definitions (`.asmdef`)
1. `Assets/_Project/Scripts/MementoMori.Runtime.asmdef` (`MementoMori.Runtime`): todo el código de gameplay en runtime. Referencia `UnityEngine.UI`.
2. `Assets/_Project/Editor/MementoMori.Editor.asmdef` (`MementoMori.Editor`, solo `Editor`): herramientas de escena/mundo y pruebas NUnit EditMode. Referencia `MementoMori.Runtime`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `UnityEngine.UI`.
3. `Assets/_Project/Tests/PlayMode/MementoMori.PlayModeTests.asmdef` (`MementoMori.PlayModeTests`, `UNITY_INCLUDE_TESTS`): pruebas PlayMode en tiempo real (`RuntimeGameplayVerificationTests.cs`).

## 3. Convenciones de Git y Hooks
- El repositorio sigue **GitFlow** (ver [docs/GITFLOW.md](GITFLOW.md)):
  - `main`: producción/releases estables.
  - `develop`: integración principal.
  - `feature/*`, `fix/*`, `chore/*`: ramas de trabajo diario.
- Mensajes de commit estilo **Conventional Commits**: `feat(...)`, `fix(...)`, `chore(...)`, `docs(...)`, `test(...)`.
- Hooks versionados en `.githooks/` (activar con `powershell -ExecutionPolicy Bypass -File scripts/install_hooks.ps1`):
  - `pre-commit`: ejecuta `python scripts/unity_repo_hygiene.py` (bloquea `.meta` huérfanos, GUIDs duplicados, archivos > 5 MB sin LFS o `using UnityEditor;` fuera de `#if UNITY_EDITOR`).
  - `pre-push`: ejecuta la verificación completa antes de subir cambios.

> [!CAUTION]
> **ADVERTENCIA CRÍTICA SOBRE `WorldPopulationBuilder.PopulateAllScenes()`:**
> El menú **`Memento Mori/World/Populate Metroidvania World`** (`WorldPopulationBuilder.PopulateAllScenes`) abre las 4 escenas (`MainMenu`, `BosqueDelOlvido_Tutorial`, `CavernasDelLamento`, `TorreonDelJuicio`), destruye y recrea el objeto raíz `MetroidvaniaExpansion` (spawn points, zonas de mapa, reliquias, enemigos de expansión, capas `Parallax_Art_01..04`, `Subsoil_*` y `FallKillZone_VoidSafety`), sobrescribe los sprites de pisos/muros/plataformas/personajes y **guarda todas las escenas**.
>
> **NO lo ejecutes sobre escenas que ya hayan recibido ajustes manuales en el Editor** (como posiciones de cámara, encuadres de parallax o retoques visuales a mano), porque revertirá y sobrescribirá esos cambios. Si necesitas regenerar solo un elemento puntual, edita directamente la escena en Unity o crea una herramienta incremental específica que no haga `ResetExpansionRoot`.
