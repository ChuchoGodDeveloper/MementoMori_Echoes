# 02. Sistemas, Mecánicas y Controles

## 1. Controles y `PlayerInputReader`
El proyecto utiliza **Legacy Input Manager** (`activeInputHandler: 0`) gestionado desde `PlayerInputReader` (`[DefaultExecutionOrder(-50)]`).

### Buffer consumible y lectura sin pérdida de frames
- En `PlayerInputReader.Update()` se llama a `ReadFrame()` una vez por `Time.frameCount` (`lastReadUnityFrame`) y se activan temporizadores de buffer (`InputBufferWindow = 0.14s`) para cada acción (`jumpBufferTimer`, `scytheBufferTimer`, `dashBufferTimer`, `parryBufferTimer`, `orbBufferTimer`, `memoryRendBufferTimer`, `healBufferTimer`, `interactBufferTimer`).
- `PlayerController2D` (`StepInputAndMovement`) y `PlayerCombat` (`StepCombatInput`) consumen esos buffers mediante `ConsumeJumpPressed()`, `ConsumeScythePressed()`, etc., evitando que una pulsación `GetKeyDown` se pierda entre `Update()` y `FixedUpdate()`.
- Las preferencias se persisten en `PlayerPrefs`:
  - `MementoMori.ControlProfile`: `0 = KeyboardMouse` (por defecto), `1 = TwoHandedKeyboard`, `2 = Gamepad`.
  - `MementoMori.Key.<KeyAction>`: remapeo individual (`CustomKeybindings`) configurable desde el menú de Pausa (`PauseSettingsUIController`), con botón de restauración (`ResetKeybindingsToDefault()`).

### Mapa de Controles (Perfil `KeyboardMouse` por defecto)
| Acción (`KeyAction`) | Teclas activas | Script que la consume | Notas |
| :--- | :--- | :--- | :--- |
| Mover Izquierda / Derecha | `A` / `D` y `←` / `→` | `PlayerController2D` | Aceleración `42`, desaceleración `45`, velocidad `6.0`. |
| Saltar / Doble Salto | `W`, `↑` y `Space` | `PlayerController2D` | Misma tecla sostenida regula altura (`lowJumpMultiplier = 2.0`, `fallMultiplier = 2.4`). Doble salto requiere `AbilityId.DoubleJump`. |
| Atacar (Guadaña de Cristal) | `Q` y `Clic Izq (Mouse0)` | `PlayerCombat` | Combo de 3 cortes (`scytheDamage = 25`, 3er golpe `1.35x`). Soporta ataque hacia arriba (`W`/`↑`) y pogo hacia abajo en el aire (`S`/`↓`). |
| Orbe de Luz | `E` y `Clic Der (Mouse1)` | `PlayerCombat` | Proyectil direccional (`orbManaCost = 20`, `orbCooldown = 0.22s`). Requiere `AbilityId.LightOrb` si progresión está activa. |
| Parry Táctico | `R` | `PlayerCombat` | Ventana `0.25s`, `parryCooldown = 0.50s`. Al acertar aturde, da `+25` Maná y habilita Riposte. |
| Dash | `LeftShift` / `RightShift` | `PlayerController2D` | `dashSpeed = 16`, `dashDuration = 0.16s`, `dashCooldown = 0.38s`. Requiere `AbilityId.Dash`. |
| Curación Táctica | `C` / `V` | `PlayerStats` via `PlayerController2D` | `tacticalHealManaCost = 40`. Requiere estar en el suelo y quieto. |
| Desgarro de Memoria | `X` | `PlayerCombat` | AoE (`memoryRendManaCost = 35`, daño `45`, daño de postura `40`). Requiere `AbilityId.MemoryRend`. |
| Interactuar / Diálogo | `F` / `Return` | `NPCGuardian`, `BlueLantern`, `RuntimeUiOverlayBuilder` | Abre faroles, avanza o cierra diálogos. |
| Mapa / Inventario / Manual / Pausa | `M` o `Tab` / `I` / `H` / `Esc` o `P` | `RuntimeUiOverlayBuilder` | Paneles UGUI superpuestos sin `OnGUI` de controles en juego. |

## 2. Arquitectura de Scripts Core y Flujo entre Sistemas
- **`GameplaySceneBootstrapper`**: Presente en cada escena jugable; en `Awake()` garantiza `GameSaveManager`, desbloquea `AbilityId.Scythe` y `AbilityId.Parry` iniciales, añade/vincula `PlayerInputReader`, `EchoLoadoutController`, `PostureSystem`, `WorldMapTracker`, controladores UI (`GameHudController`, `LanternEchoMenuController`, `WorldMapUIController`, `DialogueUIController`, `PauseSettingsUIController`, `EndingScreenController`, `InventoryUIController`) y construye el overlay UGUI con `RuntimeUiOverlayBuilder`.
- **`GameManager`**: Singleton `DontDestroyOnLoad` que gestiona `IsPaused`, `Time.timeScale`, `PendingSpawnPointId` y transiciones limpias entre escenas (`LoadSceneClean`).
- **`GameSaveManager`**: Singleton `DontDestroyOnLoad` sobre `JsonFileSaveStorage` (`ProgressionState` con salud, maná, habilidades desbloqueadas, fragmentos de memoria, Ecos equipados, puertas abiertas, jefes derrotados y último farol).
- **`PlayerController2D` + `PlayerCombat` + `PlayerStats`**:
  - Tanto `PlayerController2D` como `PlayerCombat` detienen movimiento y ataques cuando `DialogueUIController.IsAnyDialogueOpen` es `true`, cuando el jugador está muerto/aturdido o canalizando curación.
  - `PlayerCombat.PerformScytheSlash()` lanza `Physics2D.OverlapCircleAll` en la dirección de mira, daña `IDamageable`, activa `ISwitchTarget` (runas), regenera maná (`+15` por golpe), instancia `ScytheSlash_Visual` (`CrystalScythe_01`/`02`, `0.20s`, `sortingOrder = 6`), dispara `VFXManager.SpawnHitSparks` y llama a `ProceduralSpriteAnimator.TriggerAttackLunge()`.
- **`DialogueUIController` + `RuntimeUiOverlayBuilder` + `NPCGuardian`**:
  - Un único panel oscuro inferior (`Dialogue_Panel`) con efecto *typewriter* (`DisplayedText`, `RevealAll()`), botones dinámicos `Btn_Choice1..3` con texto real (`DialogueChoice.Text`) y aviso `"Presiona [F] para continuar"` cuando no hay opciones.
  - `GameHUD` conserva únicamente las barras superiores de Núcleo (Salud), Maná y contador de Fragmentos; `RuntimeUiOverlayBuilder` oculta sus barras duplicadas en modo compacto (`IsCompactHudMode`) para mostrar solo Postura, habilidades desbloqueadas y barra de jefe (oculta mientras `!HasActiveBoss || !IsBossCombatActive`).
- **Entorno y Peligros:**
  - `ParallaxBackground`: sigue a `Camera.main` aplicando `(1 - parallaxFactorX)` y `(1 - parallaxFactorY)`.
  - `MovingPlatform`: oscila suavemente entre `startPos` y `startPos + moveOffset` usando `Mathf.PingPong` y arrastra al jugador encima mediante parentesco temporal o delta.
  - `ToxicMist` + `AcidPoolVisual`: trigger de daño (`hazardDamage = 20`) que devuelve a Lúmen al último suelo seguro (`ReturnToSafeGround()`), renderizado con textura procedural pixel art animada y `ParticleSystem` de burbujas.
  - `FallKillZone`: trigger de red de seguridad bajo todo el ancho del nivel (`FallKillZone_VoidSafety`) que aplica daño (`20`) y reubica a Lúmen en suelo seguro si cae al vacío.
  - `AmbushArena`, `SealedDoor`, `TriggerableSwitch`, `TimedRuneChallenge`: compuertas y arenas por oleadas o runas cronometradas.
- **Cámara (`CameraFollow2D`):** seguimiento suave (`smoothSpeed = 0.14`, `offset = (0, 1.5, -10)`, `lookAheadFactor = 1.6`) acotado por `minBounds` / `maxBounds` y `TriggerShake(...)` escalado por accesibilidad.

## 3. Tags, Layers, Sorting Orders y PhysicsMaterial2D

### Tags (`ProjectSettings/TagManager.asset`)
`Player`, `Enemy`, `Checkpoint`, `Interactable`.

### Layers (`ProjectSettings/TagManager.asset`)
| Índice | Layer | Uso principal |
| :--- | :--- | :--- |
| `0` | `Default` | Parallax, fondos, props decorativos, `ToxicMist`, `FallKillZone`, UI/Managers |
| `5` | `UI` | Canvas UGUI (`RuntimeUiOverlayCanvas`) |
| `6` | `Ground` | `Floor_*`, `Subsoil_*`, `Plat_*`, `MovingPlat*`, `Wall_*`, `SealedDoor_*`, `Spikes_*` |
| `7` | `Player` | `Lumen` (`CapsuleCollider2D` `0.65 x 1.0`) |
| `8` | `Enemy` | Enemigos y jefes |
| `9` | `Interactable` | `BlueLantern_*`, `MemoryFragment_*`, `RuneSwitch_*`, `Portal_*`, `NPC_Guardian` |

### Jerarquía de `sortingOrder` (Sorting Layer `Default`)
| `sortingOrder` | Elementos |
| :--- | :--- |
| `-50` a `-26` | Capas `Parallax_Art_01..04` (`-50`, `-42`, `-34`, `-26`) |
| `-2` | Charcos de ácido (`ToxicMist_*` con `AcidPoolVisual`) |
| `-1` | Relleno sólido de subsuelo (`Subsoil_Floor_*` con `ObsidianWall_01`) |
| `0` | Pisos (`Floor_*`), plataformas (`Plat_*`, `MovingPlat*`), muros (`Wall_*`) |
| `2` | Props de suelo y trampas (`MossyBarrel`, `AshenUrn`, `RuneObelisk`, `IronChest`, `SealedDoor`, `StoneSpikes`) |
| `3` | Interactuables y NPCs (`BlueLantern`, `RelicPedestal`, `MemoryFragment`, `RuneSwitch`, `NPC_Guardian`) |
| `4` | Enemigos y Jefes |
| `5` | Jugador (`Lumen`) |
| `6` a `8` | Tajos de guadaña (`ScytheSlash_Visual` = `6`), proyectiles y partículas VFX (`7`–`8`) |

### `PhysicsMaterial2D`
- `Assets/_Project/Physics/SubsoilNoFriction.physicsMaterial2D`: `friction = 0`, `bounciness = 0`. Aplicado a los `BoxCollider2D` de todos los `Subsoil_*` para que Lúmen no se adhiera a los escalones verticales al saltar.
