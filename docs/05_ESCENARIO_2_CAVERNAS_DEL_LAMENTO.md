# 05. Escenario 2: `CavernasDelLamento.unity` (Documentación Completa)

> Auditoría directa sobre `Assets/_Project/Scenes/CavernasDelLamento.unity` y `WorldPopulationBuilder.PopulateCavernsScene()`.

## 1. Visión General y Flujo del Nivel
- **Recorrido horizontal:** `x = -13.5` (cara interior de `Wall_Cavern_Left`) hasta `x = 234.5` (cara interior de `Wall_Cavern_Right`).
- **Eje vertical principal:** `y = -8.5` (galería inferior y abismo de cristal) hasta `y = +7.2` (plataformas altas y corruptores).
- **Progresión clave:**
  1. **Umbral del Lamento (`x = -14..28`):** entrada, farol `BlueLantern_Cavern_1`, primer combate y salto sobre el abismo inicial.
  2. **Abismo 1 y Puente Alto (`x = 14..52`):** plataforma móvil horizontal, isla con pinchos, plataforma móvil vertical y puente superior (`Plat_High_Bridge`).
  3. **Cámara de Pinchos (`x = 52..78`):** Eco `ResonantEdge`, farol `BlueLantern_Cavern_2`, `AshBomber`, plataformas de precisión (`Plat_Precision_A/B`) y fragmento secreto superior (`Plat_Cavern_Secret_1`).
  4. **Abismo 2 Sincronizado (`x = 78..109`):** dos plataformas móviles + isla central con pinchos + `Corruptor_Sync_1`.
  5. **Abismo Resonante (`x = 109..127`):** `VeilWeaver` Élite, farol `BlueLantern_Cavern_3`, **Reliquia `DoubleJump` (`AbilityId.DoubleJump`)**, `AbyssalBrute` y `LesserShadow`.
  6. **Santuario de Runas y Jefe (`x = 127..165`):** 3 interruptores de runa en altura para abrir `SealedDoor_Caverns`, combate contra **`Boss_AshWeaver` (`AshWeaverBoss`)**, Eco `PhantomStep` y farol `BlueLantern_Cavern_4`.
  7. **Galería de Cristal — Desafío Cronometrado (`x = 165..210`):** descenso inferior a `Floor_Crystal_Gallery_1`, `TimedRuneChallenge_Caverns` (`12s`, 1 iniciador + 3 runas objetivo sobre el abismo `ToxicMist_Cavern_CrystalAbyss`) para abrir `SealedDoor_Cavern_CrystalLoop`.
  8. **Santuario Final y Portal (`x = 210..235`):** `MemoryFragment_Lament` y `Portal_To_Tower` hacia `TorreonDelJuicio`.

---

## 2. Estructura y Geometría Exacta

### 2.1 Pisos Principales (`Floor_*`), Subsuelos (`Subsoil_*`) y Muros (`Wall_*`)
Todos en Layer `6` (`Ground`), `sortingOrder = 0` para pisos/muros y `sortingOrder = -1` para `Subsoil_*` (con `BoxCollider2D` sólido y `SubsoilNoFriction`).

| Objeto | Posición `(X, Y)` | Tamaño `(W x H)` | Rango `X` / Borde Sup `Y` | `Subsoil_*` asociado (Pos / Tamaño) |
| :--- | :--- | :--- | :--- | :--- |
| `Wall_Cavern_Left` | `(-18.5, 4.0)` | `10.0 x 14.0` | `x = -23.5..-13.5` | N/A (textura `StoneWall_Dark`, `Continuous`) |
| `Floor_Cavern_Entry` | `(0.0, -1.0)` | `28.0 x 1.0` | `x = -14.0..14.0`, `top = -0.5` | `Subsoil_Floor_Cavern_Entry` `(0.0, -8.5)` / `28.0 x 14.0` |
| `Floor_Spikes_Chamber` | `(65.0, 0.0)` | `26.0 x 1.0` | `x = 52.0..78.0`, `top = 0.5` | `Subsoil_Floor_Spikes_Chamber` `(65.0, -7.5)` / `26.0 x 14.0` |
| `Floor_Cavern_Mid_3` | `(118.0, 0.5)` | `18.0 x 1.0` | `x = 109.0..127.0`, `top = 1.0` | `Subsoil_Floor_Cavern_Mid_3` `(118.0, -7.0)` / `18.0 x 14.0` |
| `Floor_Cavern_End` | `(146.0, 0.5)` | `38.0 x 1.0` | `x = 127.0..165.0`, `top = 1.0` | `Subsoil_Floor_Cavern_End` `(145.475, -7.0)` / `36.95 x 14.0` *(borde recortado junto a `Floor_Crystal_Gallery_1`)* |
| `Floor_Crystal_Gallery_1` | `(172.0, -5.5)` | `10.0 x 1.0` | `x = 167.0..177.0`, `top = -5.0` | `Subsoil_Floor_Crystal_Gallery_1` `(172.0, -13.0)` / `10.0 x 14.0` |
| `Floor_Cavern_UpperGate` | `(183.0, 0.5)` | `28.0 x 1.0` | `x = 169.0..197.0`, `top = 1.0` | *Sin `Subsoil` (debajo pasa la Galería de Cristal con `MovingPlat_Crystal_*` e `Island_Crystal_Mid`)* |
| `Floor_Crystal_Gallery_2` | `(204.0, -2.0)` | `10.0 x 1.0` | `x = 199.0..209.0`, `top = -1.5` | `Subsoil_Floor_Crystal_Gallery_2` `(204.0, -9.5)` / `10.0 x 14.0` |
| `Floor_Cavern_Portal` | `(222.0, 0.5)` | `24.0 x 1.0` | `x = 210.0..234.0`, `top = 1.0` | `Subsoil_Floor_Cavern_Portal` `(222.0, -7.0)` / `24.0 x 14.0` |
| `Wall_Cavern_Right` | `(235.0, 4.0)` | `1.0 x 16.0` | `x = 234.5..235.5` | N/A (`ObsidianWall_01`) |

### 2.2 Plataformas Fijas, Islas y Plataformas Móviles (`Layer 6: Ground`, `sortingOrder = 0`)
| Objeto | Posición `(X, Y)` | Tamaño `(W x H)` | Movimiento (`MovingPlatform`) |
| :--- | :--- | :--- | :--- |
| `Plat_Cavern_1` | `(-1.0, 2.0)` | `3.0 x 0.5` | Estática |
| `MovingPlat_1` | `(19.0, 0.5)` | `3.5 x 0.5` | `offset = (+5.0, 0.0)`, `speed = 1.4` |
| `Island_Cavern_Mid` | `(31.0, 1.2)` | `6.0 x 1.0` | Estática (sobre Abismo 1) |
| `MovingPlat_Vertical` | `(39.0, 1.5)` | `3.5 x 0.5` | `offset = (0.0, +3.0)`, `speed = 1.3` |
| `Plat_High_Bridge` | `(46.0, 4.2)` | `7.0 x 0.6` | Estática |
| `Plat_Precision_A` | `(61.0, 2.5)` | `2.4 x 0.4` | Estática (sobre pinchos) |
| `Plat_Precision_B` | `(66.0, 3.3)` | `2.4 x 0.4` | Estática (sobre pinchos) |
| `Plat_Cavern_Secret_1` | `(69.0, 5.1)` | `3.2 x 0.4` | Estática (lleva a `MemoryFragment_Cavern_Secret`) |
| `MovingPlat_Sync_1` | `(82.0, 1.0)` | `3.5 x 0.5` | `offset = (+5.0, 0.0)`, `speed = 1.4` |
| `Island_Cavern_Sync` | `(94.0, 1.6)` | `6.0 x 1.0` | Estática (sobre Abismo 2) |
| `MovingPlat_Sync_2` | `(101.0, 1.6)` | `3.5 x 0.5` | `offset = (+5.0, +1.5)`, `speed = 1.4` |
| `Plat_Cavern_Rune_1` | `(132.0, 3.0)` | `3.0 x 0.5` | Estática |
| `Plat_Cavern_Rune_2` | `(139.0, 4.8)` | `3.0 x 0.5` | Estática |
| `Plat_Cavern_Rune_3` | `(146.0, 3.2)` | `3.0 x 0.5` | Estática |
| `Plat_Crystal_Drop` | `(166.0, -2.5)` | `4.0 x 0.5` | Estática (bajada a Galería de Cristal) |
| `MovingPlat_Crystal_1` | `(180.0, -4.5)` | `3.5 x 0.5` | `offset = (+4.0, +0.8)`, `speed = 1.4` |
| `Island_Crystal_Mid` | `(188.0, -3.5)` | `6.0 x 1.0` | Estática |
| `MovingPlat_Crystal_2` | `(194.0, -3.2)` | `3.5 x 0.5` | `offset = (+4.0, +1.2)`, `speed = 1.4` |
| `Plat_Crystal_Climb_1` | `(209.0, 0.2)` | `4.0 x 0.5` | Estática (subida a `Floor_Cavern_Portal`) |

### 2.3 Red de Seguridad contra Vacío
- `FallKillZone_VoidSafety`: `pos = (110.0, -13.5)`, `BoxCollider2D` trigger `296.0 x 4.0` (cubre `x = -38..258` debajo de la cota más baja).

---

## 3. Enemigos y Combates (`Layer 8: Enemy`, `Tag: Enemy`, `sortingOrder = 4`)
Todos los enemigos de la escena llevan `ProceduralSpriteAnimator` y colliders sólidos en capa `Enemy`:

| Objeto en escena | Script | Posición `(X, Y)` | HP / Daño contacto | Comportamiento / Notas |
| :--- | :--- | :--- | :--- | :--- |
| `LesserShadow_Cavern_1` | `LesserShadow` | `(8.0, 0.2)` | `50` / `15` | Patrulla terrestre básica y embestida corta. |
| `Corruptor_Cavern_1` | `Corruptor` | `(26.0, 4.2)` | `50` / `15` | Volador; dispara proyectil al detectar a Lúmen. |
| `Corruptor_Cavern_2` | `Corruptor` | `(47.0, 6.8)` | `50` / `15` | Volador sobre `Plat_High_Bridge`. |
| `Enemy_AshBomber_Caverns` | `AshBomber` | `(56.0, 0.5)` | `65` / `15` | Lanza `ShadowBombProjectile` parabólico (`attackDamage = 25`) con telegraphing. |
| `LesserShadow_Cavern_2` | `LesserShadow` | `(72.0, 1.0)` | `50` / `15` | Patrulla al final de `Floor_Spikes_Chamber`. |
| `Corruptor_Sync_1` | `Corruptor` | `(94.0, 5.0)` | `50` / `15` | Volador sobre `Island_Cavern_Sync`. |
| `Enemy_Elite_VeilWeaver_Caverns` | `VeilWeaver` + `EliteModifier` + `PostureSystem` | `(112.0, 1.0)` | `55` base (+Élite) / `10` | Soporte que protege a aliados con vínculo (`OnTetherStarted`). Afijos Élite: **`ShadowAegis` + `ArcaneCaster`**. |
| `Enemy_AbyssalBrute_Caverns` | `AbyssalBrute` | `(118.0, 1.0)` | `140` / `22` | Tanque pesado: golpe sísmico (`attackDamage = 32`, postura `45`) y jalón con cadena (`chainPullDamage = 10`). |
| `LesserShadow_Cavern_3` | `LesserShadow` | `(121.0, 1.3)` | `50` / `15` | Acompaña al grupo de `Floor_Cavern_Mid_3`. |
| `Corruptor_Cavern_Gate` | `Corruptor` | `(142.0, 7.2)` | `50` / `15` | Custodia las runas antes de `SealedDoor_Caverns`. |
| **`Boss_AshWeaver`** | `AshWeaverBoss` (`BossBase`) | `(152.0, 3.8)` | **`260` / `18`** | Jefe volador del Escenario 2 (`AshWeaverBoss_01.png`, collider `2.0 x 2.6`). Activa barra de jefe al entrar en combate. |
| `ShadowSentinel_Cavern_1` | `ShadowSentinel` | `(174.0, -4.2)` | `75` / `20` | Guardia rápido con estocada telegrafiada en `Floor_Crystal_Gallery_1`. |
| `ShadowSentinel_Cavern_2` | `ShadowSentinel` | `(205.0, -0.7)` | `75` / `20` | Guardia en `Floor_Crystal_Gallery_2`. |

> **Nota sobre `AmbushArena`:** A diferencia del Bosque y el Torreón, `CavernasDelLamento.unity` **no tiene** ningún objeto `AmbushArena`; los combates están distribuidos en pasillos abiertos, plataformas sobre abismos y el encuentro del jefe `Boss_AshWeaver` frente a `SealedDoor_Caverns`.

---

## 4. Peligros, Acertijos e Interactivos

### 4.1 Charcos de Ácido (`ToxicMist` + `AcidPoolVisual`, `sortingOrder = -2`)
| Objeto | Posición `(X, Y)` | Tamaño visual / Trigger | Ubicación |
| :--- | :--- | :--- | :--- |
| `ToxicMist_Cavern_Abyss` | `(33.0, -5.0)` | `37.9 x 2.0` / `37.9 x 1.56` | Abismo 1 (`x = 14..52`, bajo `Island_Cavern_Mid`) |
| `ToxicMist_Cavern_Abyss_2` | `(93.5, -5.0)` | `30.9 x 2.0` / `30.9 x 1.56` | Abismo 2 (`x = 78..109`, bajo `Island_Cavern_Sync`) |
| `ToxicMist_Cavern_CrystalAbyss` | `(188.0, -8.5)` | `21.9 x 2.0` / `21.9 x 1.56` | Galería de Cristal (`x = 177..199`, bajo `Island_Crystal_Mid`) |

Todos aplican `hazardDamage = 20` y regresan a Lúmen a `lastSafePosition`.

### 4.2 Trampas de Pinchos (`SpikeTrap`, `Layer 6`, `sortingOrder = 2`)
- `Spikes_Entry_1`: `(-1.0, -0.2)`, visual `3.0 x 0.6` (trigger `2.70 x 0.42`).
- `Spikes_Island_Mid`: `(31.0, 2.0)`, visual `2.0 x 0.6` (trigger `1.80 x 0.42`).
- `Spikes_Chamber_1`: `(63.0, 0.8)`, visual `6.0 x 0.6` (trigger `5.40 x 0.42`).
- `Spikes_Sync`: `(94.0, 2.4)`, visual `2.0 x 0.6` (trigger `1.80 x 0.42`).

### 4.3 Puertas Selladas, Runas y Desafío Cronometrado
1. **`SealedDoor_Caverns`** en `(152.0, 1.0)` (tamaño `0.9 x 3.6`, `sortingOrder = 2`):
   - Requiere activar los 3 interruptores **`RuneSwitch_Caverns_1`** `(132.0, 4.2)`, **`RuneSwitch_Caverns_2`** `(139.0, 6.0)` y **`RuneSwitch_Caverns_3`** `(146.0, 4.4)` (`TriggerableSwitch`, `CircleCollider2D` trigger `r = 0.55`).
2. **`SealedDoor_Cavern_CrystalLoop`** en `(195.0, 1.0)` (tamaño `0.9 x 3.6`):
   - Controlada por **`TimedRuneChallenge_Caverns`** `(169.0, -4.0)` con **`duration = 12s`**:
     - Runa iniciadora: `RuneSwitch_Crystal_TimedInit` `(169.0, -4.2)`.
     - 3 runas objetivo: `RuneSwitch_Crystal_Timed1` `(179.0, -2.2)`, `RuneSwitch_Crystal_Timed2` `(188.0, -1.2)` y `RuneSwitch_Crystal_Timed3` `(198.0, -1.0)`.

### 4.4 Checkpoints (`BlueLantern`), Coleccionables, Reliquias y Props
- **Faroles (`Layer 9`, `Tag: Checkpoint`, `sortingOrder = 3`, trigger `1.0 x 1.6`):**
  - `BlueLantern_Cavern_1` `(-10.0, -0.5)`
  - `BlueLantern_Cavern_2` `(54.0, 0.5)`
  - `BlueLantern_Cavern_3` `(114.0, 1.0)`
  - `BlueLantern_Cavern_4` `(159.0, 1.0)`
- **Reliquias (`RelicPickup`, `sortingOrder = 3`, trigger `1.2 x 1.2`):**
  - `Relic_Echo_ResonantEdge` `(52.0, 0.5)` — Eco `ResonantEdge` (`EchoCatalog.ResonantEdgeId`).
  - `Relic_Ability_DoubleJump` `(116.0, 1.0)` — **Habilidad `AbilityId.DoubleJump`**.
  - `Relic_Echo_PhantomStep` `(154.0, 1.0)` — Eco `PhantomStep` (`EchoCatalog.PhantomStepId`).
- **Fragmentos de Memoria (`MemoryFragment`, `Layer 9`, `Tag: Interactable`, `sortingOrder = 3`, trigger circular `r = 0.6`):**
  - `MemoryFragment_Cavern_Secret` `(69.0, 6.4)` (sobre `Plat_Cavern_Secret_1`).
  - `MemoryFragment_Lament` `(222.0, 2.0)` (en `Floor_Cavern_Portal`).
- **Props decorativos (`sortingOrder = 2`, sin collider):**
  - `Prop_RuneObelisk_Caverns` `(-6.0, -0.5)` (`RuneObelisk_02.png`).
  - `Prop_IronChest_Caverns` `(53.0, 0.5)` (`IronChest_01.png`).
- **NPCs / Diálogos:** No hay `NPCGuardian` ni diálogos en `CavernasDelLamento.unity`.

---

## 5. Flujo de Entrada/Salida, Cámara y Parallax

### 5.1 Spawns, Zonas de Mapa y Transiciones
- **Spawn inicial de `Lumen`:** `(-10.0, 0.4)`.
- **`SceneSpawnPoint`:**
  - `Spawn_Caverns_West`: `(-8.0, 1.2)` (`spawnId = "caverns_west_entry"`, entrada desde Bosque).
  - `Spawn_Caverns_East`: `(156.0, 2.2)` (`spawnId = "caverns_east_exit"`, retorno desde Torreón).
- **`WorldMapTracker` (zonas de mapa):**
  - `RoomZone_Cavernas_Umbral`: `(-4.0, 2.0)`, trigger `26 x 14`.
  - `RoomZone_Cavernas_Abismo`: `(114.0, 3.0)`, trigger `30 x 14`.
- **Portal de salida (`LevelTransition`):**
  - `Portal_To_Tower`: `(229.0, 2.3)`, trigger `1.5 x 3.6`, `Layer 9`, conduce a `TorreonDelJuicio`.

### 5.2 Cámara (`Main Camera` + `CameraFollow2D`)
- **Posición inicial:** `(-8.0, 1.5, -10.0)`, `orthographic = true`, **`orthographic size = 5.5`**.
- **`CameraFollow2D`:**
  - `smoothSpeed = 0.14`
  - `offset = (0, 1.5, -10)`
  - `lookAheadFactor = 1.6`
  - `useBounds = true`, `minBounds = (-8, -9)`, `maxBounds = (226, 14)`.

### 5.3 Capas Parallax Actuales (`Parallax_Art_01..04`)
Todas en `Layer 0` (`Default`), `DrawMode = Tiled`, `Size = (360.0, 22.0)`, `Position = (0.0, 1.5, Z)`, `Scale = (1.6, 1.6, 1.0)`:

| Objeto | Sprite | `Order in Layer` | `Z` | `ParallaxFactor (X, Y)` | `BaseOffset` |
| :--- | :--- | :---: | :---: | :---: | :--- |
| `Parallax_Art_01` | `LamentCavernsBg_01` | `-50` | `18.0` | `(0.88, 0.35)` | `(0, 1.5, 18.0)` |
| `Parallax_Art_02` | `LamentCavernsBg_02` | `-42` | `16.5` | `(0.74, 0.30)` | `(0, 1.5, 16.5)` |
| `Parallax_Art_03` | `LamentCavernsBg_03` | `-34` | `15.0` | `(0.60, 0.25)` | `(0, 1.5, 15.0)` |
| `Parallax_Art_04` | `LamentCavernsBg_04` | `-26` | `13.5` | `(0.46, 0.20)` | `(0, 1.5, 13.5)` |

---

## 6. Estado Actual y Pendientes para el Colaborador

### Qué ya funciona y está cubierto por pruebas
- Todos los pisos (`Floor_*`), subsuelos (`Subsoil_*` con `SubsoilNoFriction`) y plataformas (`Plat_*` / `MovingPlat*`) tienen sprites recortados sin padding transparente, cobertura opaca verificada y colliders alineados en **EditMode** y **PlayMode**.
- Todos los escalones entre pisos están sellados y existe `FallKillZone_VoidSafety` cubriendo `x = -38..258`.
- Los 3 charcos de ácido (`ToxicMist_Cavern_*`) usan `AcidPoolVisual` (`sortingOrder = -2`) sin solapamiento sobre `Floor_*` o `Subsoil_*`.
- Controles `W`/`UpArrow`/`Space` y `Q` verificados vía `PlayerInputReader` -> `PlayerController2D` / `PlayerCombat`.

### Pendientes concretos para pulir en `CavernasDelLamento.unity`
1. **Ajuste visual manual de Parallax y Encuadre:** revisar en Game View (16:9) la altura vertical (`BaseOffset.y`) de `Parallax_Art_01..04` al bajar hacia `Floor_Crystal_Gallery_1` (`y = -5.5`) para confirmar que las estalactitas/capas de fondo luzcan bien encuadradas en la zona profunda.
2. **Muro derecho (`Wall_Cavern_Right`):** actualmente `Wall_Cavern_Left` ya tiene `StoneWall_Dark` ensanchado a `10u`, pero `Wall_Cavern_Right` (`x = 235`, ancho `1.0u`) sigue usando `ObsidianWall_01`; conviene ensancharlo hacia la derecha y aplicar `StoneWall_Dark` manualmente en el Editor si se desea simetría al llegar al portal.
3. **Iluminación y ambientación:** agregar tintes/luces 2D o `GlowHalo` sutiles alrededor de la Galería de Cristal (`x = 167..209`), el jefe `Boss_AshWeaver` y el portal `Portal_To_Tower` (actualmente `Portal_To_Tower` usa sprite `ObsidianWall_01` a `sortingOrder = 0` como placeholder visual).
4. **Balance del jefe y `TimedRuneChallenge_Caverns`:** probar en Play Mode real el combate contra `Boss_AshWeaver` (`260 HP`) y la holgura de `12s` del desafío cronometrado con `DoubleJump` recién desbloqueado.
