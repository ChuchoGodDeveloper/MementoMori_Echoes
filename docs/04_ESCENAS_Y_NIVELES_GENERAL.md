# 04. Escenas y Niveles (Visión General)

## 1. Orden en `ProjectSettings/EditorBuildSettings.asset`
| Índice | Escena | Ruta | Rol |
| :---: | :--- | :--- | :--- |
| `0` | `MainMenu` | `Assets/_Project/Scenes/MainMenu.unity` | Menú principal (`MainMenuController`), Nueva Partida / Continuar |
| `1` | `BosqueDelOlvido_Tutorial` | `Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity` | Escenario 1 (Tutorial, Dash, Orbe de Luz, Jefe `El Capitán del Umbral`) |
| `2` | `CavernasDelLamento` | `Assets/_Project/Scenes/CavernasDelLamento.unity` | Escenario 2 (Doble Salto, Runas cronometradas, Jefe `AshWeaverBoss`) |
| `3` | `TorreonDelJuicio` | `Assets/_Project/Scenes/TorreonDelJuicio.unity` | Escenario 3 (Ascenso vertical, `MemoryRend`, `PrimevalEchoBoss` y `La Sombra Mayor`) |

---

## 2. Escenario 1: `BosqueDelOlvido_Tutorial.unity`
- **Objetivo:** Introducir movimiento, salto, combate con guadaña (`Q`), parry (`R`), diálogo con `El Guardián` (`NPC_Guardian` en `x = -13`), uso del primer farol (`BlueLantern_Start` en `x = -18`) y desbloqueo de `Dash` (`Relic_Ability_Dash` en `x = -10`) y `LightOrb` (`Relic_Ability_LightOrb` en `x = 51`).
- **Flujo de progresión:**
  1. **Claro del Olvido (`x = -22..12`):** spawn de `Lumen` (`-18, 0.4`), `Wall_Left` ensanchado (`10u`, `StoneWall_Dark`), plataformas `Plat_Practice_1..3` (`FloatingMossPlatform_01`) y primer `LesserShadow_Intro` (`4, 0.2`).
  2. **Islas sobre la Niebla (`x = 12..46`):** `Floor_Mist_Island_1..3` sobre el charco `ToxicMist_Forest_1` (`AcidPoolVisual`), con `Corruptor_Mist_1`, `Enemy_WispKamikaze_Forest` y `Enemy_OblivionMimic_Forest`.
  3. **Ruinas y Escalonamiento (`x = 46..102`):** `Floor_Ruins` (`y = 0.5`) desciende a `Floor_Ruins_Lower` (`y = -2.5`), con `Subsoil_Floor_Ruins` sellando el escalón y `SealedDoor_Forest_Mid` (`x = 92`, requiere 2 runas).
  4. **Bosque Profundo y Jefe (`x = 102..220`):** `Enemy_Elite_ShadowSentinel_Forest` (`x = 104`), `Boss_ThresholdCaptain` (`ThresholdCaptainBoss` en `x = 108`), `Relic_Echo_BleedingCrystal` (`x = 103`), `SealedDoor_Forest`, desvío subterráneo `AmbushArena_Forest_Ruins` (`Floor_Forest_SubAmbush` con `SealedDoor_Forest_SubExit` en `x = 189`), desafío de 2 runas cronometradas antes de `SealedDoor_Forest_Final` (`x = 211`) y `Portal_To_Caverns` (`x = 216`) hacia `CavernasDelLamento`.
- **Estado visual actual:**
  - `ForestGroundTile_01` y `FloatingMossPlatform_01` sin padding transparente, `Subsoil_*` sólido con `SubsoilNoFriction`, `AcidPoolVisual` en `ToxicMist_Forest_1/2`, `Wall_Left` con `StoneWall_Dark` (`10u`), y ajustes visuales manuales recientes guardados.

---

## 3. Escenario 3: `TorreonDelJuicio.unity`
- **Objetivo:** Ascenso vertical por el torreón (`y = -1` hasta `y = 108`), dominio de plataformas móviles verticales/horizontales, desbloqueo de `AbilityId.MemoryRend` (`x = 6, y = 39.6`), obtención del Eco `LethalRiposte` (`x = -5, y = 72.1`), enfrentamiento con `PrimevalEchoBoss` (`y = 102.5`) y clímax contra `La Sombra Mayor` (`GreaterShadowBoss` en `x = 6, y = 107.6`) en `Floor_Boss_Arena` (`y = 105.5`).
- **Enemigos y mecánicas principales:**
  - Enemigos verticales y de torre: `LesserShadow_T1..T3`, `Corruptor_T3_2`/`T4_1`, `Enemy_CinderBroodmother_Tower` (`y = 39.8`), `Enemy_Elite_AbyssalBrute_Tower` (`Vampiric + Frenzied` en `y = 72.3`), `Enemy_WispKamikaze_Tower` (`y = 74.5`).
  - Emboscadas en altura: `AmbushArena_Tower_1` (`y = 70`, compuerta `SealedDoor_Tower_Gate1`) y `AmbushArena_Tower_2` (`y = 88`, compuerta `SealedDoor_Tower_Gate2`).
  - **Fases de `La Sombra Mayor` (`GreaterShadowBoss.cs`):** `maxHealth = 300`, `contactDamage = 20`.
    - `Phase1` (`100%–66% HP`): patrones base de embestida y proyectiles.
    - `Phase2` (`<= 66% HP`): activa zonas de niebla tóxica en la arena (`phase2MistZones`, `BossMist_Left`/`Right`).
    - `Phase3` (`<= 33% HP`): fase final intensificada; al derrotarla dispara `OnBossDefeated` y `EndingResolver` / `EndingScreenController` (3 finales posibles según progresión).
- **Estado visual actual:**
  - `Wall_Tower_Left` (`x = -20.5, y = 56`, ancho `10u`, altura `126u`) con `StoneWall_Dark`, `ForestGroundTile_02` y `FloatingMossPlatform_02`, `Subsoil_*` recortados con `5.0u` de despeje sobre plataformas inferiores para no obstruir saltos verticales, `ToxicMist_Tower_Abyss` (`y = -4.5`) con `AcidPoolVisual`, y `FallKillZone_VoidSafety` cubriendo todo el ancho base.
