# 06. Pruebas y QA

## 1. Comandos Exactos de Verificación

### A. Higiene rápida del repositorio (sin abrir Unity)
```powershell
python scripts/unity_repo_hygiene.py
```
Valida: ausencia de `.meta` huérfanos o faltantes, cero GUIDs duplicados, cero archivos binarios `> 5 MB` fuera de Git LFS, cero secretos o rutas personales absolutas y cero `using UnityEditor;` fuera de `#if UNITY_EDITOR` en `Assets/_Project/Scripts/`.

### B. Suite EditMode + AutomatedTestSuite (`scripts/run_unity_tests.ps1`)
> **Importante:** cierra Unity Editor antes de ejecutar pruebas en `-batchmode` para que `Temp/UnityLockfile` no bloquee el proyecto.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/run_unity_tests.ps1
```
Ejecuta en orden:
1. `python scripts/unity_repo_hygiene.py`
2. Unity NUnit **EditMode** (`-runTests -testPlatform EditMode`) — resultados en `Temp/LocalTestRuns/nunit_editmode_results.xml`.
3. `MementoMori.Testing.AutomatedTestSuite.RunAllTests` — **48 pruebas** de integración de escenas, alcance de plataformas, jefes, prefabs y portales (`Temp/LocalTestRuns/automated_suite.log`).

### C. Suite PlayMode en tiempo real (`-testPlatform PlayMode`)
```powershell
$Unity = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$Repo  = (Get-Location).Path
& $Unity -batchmode -nographics -projectPath $Repo -runTests -testPlatform PlayMode `
  -testResults "$Repo\Temp\LocalTestRuns\playmode_results.xml" `
  -logFile "$Repo\Temp\LocalTestRuns\playmode.log"
```

---

## 2. Cobertura de Pruebas Actuales

### Pruebas PlayMode (`Assets/_Project/Tests/PlayMode/RuntimeGameplayVerificationTests.cs`)
5 `[UnityTest]` que cargan las escenas reales con `SceneManager.LoadScene`, esperan 10 frames + `WaitForFixedUpdate()` tras `Awake()`/`Start()`:
1. `PlayMode_Bosque_AllSolidColliders_HaveVisibleSpriteAndAlignedBounds_AndAcidValid`
2. `PlayMode_Caverns_AllSolidColliders_HaveVisibleSpriteAndAlignedBounds_AndAcidValid`
3. `PlayMode_Tower_AllSolidColliders_HaveVisibleSpriteAndAlignedBounds_AndAcidValid`
   - Auditan **todos** los `Collider2D` sólidos activos (`isTrigger == false`): verifican `SpriteRenderer` visible, alineación de los 4 bordes (`<= 0.15u`), porcentaje real de píxeles opacos (`overall >= 45%`, `topHalf >= 75%`) en pisos/plataformas, y validan que cada `ToxicMist` tenga `AcidPoolVisual`, `sortingOrder < 0`, sin repetición vertical de tile, sin `SpriteRenderer` extra en hijos, `ParticleSystem` reproduciéndose y sin traslape sobre `Floor_*`/`Subsoil_*`.
4. `PlayMode_AllScenes_FloorStepDowns_SealedWithSolidSubsoil_AndFallKillZonePresent`
   - Lanza `Physics2D.RaycastAll` horizontal en cada desnivel adyacente entre `Floor_*` en las 3 escenas verificando impacto contra collider sólido (`Subsoil_*`), y confirma que `FallKillZone` cubra de borde a borde por debajo del piso más bajo.
5. `PlayMode_Bosque_LumenInputFlow_W_UpArrow_And_Q_WorkInRealTime`
   - Verifica `Time.timeScale > 0`, `!DialogueUIController.IsAnyDialogueOpen`, `Lumen.IsGrounded == true`, salto real con `W` y `UpArrow` vía `PlayerInputReader -> PlayerController2D`, y corte `Q` vía `PlayerInputReader -> PlayerCombat` comprobando `ScytheSlash_Visual` (`sortingOrder == 6`, visible `>= 0.12s`) y reducción de HP en `LesserShadow`.

### Suites EditMode (`Assets/_Project/Editor/Tests/`)
15 archivos NUnit (`906` pruebas en el último conteo verificado):
- **`Phase2LumenSystemsTests.cs` .. `Phase9PolishAndPlaytestTests.cs`**: progresión, controles, arquetipos de enemigos, ecos, faroles, jefes, finales, HUD/UI, integración de escenas, diálogo unificado, audio/VFX y cobertura de sprites.
- **`PlayerStatsAndCombatContractTests.cs`**, **`EnemyBossAndEnvironmentContractTests.cs`**: contratos de combate, postura, daño y jefes.
- **`SaveContractAndFuzzTests.cs`**: serialización atómica JSON y fuzzing de guardado.
- **`SceneAndPrefabIntegrityTests.cs`**, **`AssetAndMetaHygieneTests.cs`**, **`ArchitectureAndSecurityGuardrailTests.cs`**, **`PerformanceAndMemoryBudgetTests.cs`**: integridad de escenas/prefabs, higiene de assets y guardrails arquitectónicos.

Para el detalle del pipeline CI/CD en GitHub Actions, consultar [docs/TESTING_AND_DEVSECOPS.md](TESTING_AND_DEVSECOPS.md).
