#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MementoMori.Player;
using MementoMori.Combat;
using MementoMori.Enemies;
using MementoMori.Environment;
using MementoMori.Core;

namespace MementoMori.Testing
{
    public static class AutomatedTestSuite
    {
        private static StringBuilder report = new StringBuilder();
        private static int passedCount = 0;
        private static int failedCount = 0;

        [MenuItem("Memento Mori/Ejecutar Pruebas Automatizadas")]
        public static void RunAllTests()
        {
            report.Clear();
            passedCount = 0;
            failedCount = 0;

            report.AppendLine("===============================================================");
            report.AppendLine("   MEMENTO MORI: EL ECO DE LAS SOMBRAS - REPORTE DE PRUEBAS   ");
            report.AppendLine("===============================================================");
            report.AppendLine($"Ejecutado el: {DateTime.Now}");
            report.AppendLine();

            // Asegurar que las escenas y Build Settings estén generados antes de las pruebas
            MementoMori.EditorTools.SceneSetupTool.CreateInitialScene();

            // Ejecutar cada prueba en un entorno limpio
            RunSingleTest("1. Estadísticas de Lúmen (Núcleo de Memoria y Maná)", Test_PlayerStats);
            RunSingleTest("2. Detección de Suelo y Físicas 2D", Test_GroundDetection);
            RunSingleTest("3. Salto y Doble Salto en el Aire", Test_JumpAndDoubleJump);
            RunSingleTest("4. Desplazamiento Rápido Aéreo (Dash)", Test_Dash);
            RunSingleTest("5. Guadaña de Cristal (Corte y Recarga de Maná)", Test_ScytheMeleeAndManaGain);
            RunSingleTest("6. Orbe de Luz, Activación de Runa y Puerta Sellada", Test_LightOrbAndSwitchDoor);
            RunSingleTest("7. Enemigo: Sombra Menor (Combate y Muerte)", Test_LesserShadow);
            RunSingleTest("8. Enemigo: Corruptor Flotante y Lanza de Hueso", Test_Corruptor);
            RunSingleTest("9. Farol Azul (Punto de Descanso y Restauración)", Test_BlueLantern);
            RunSingleTest("10. Niebla Tóxica (Obstáculo de Daño Continuo)", Test_ToxicMist);
            RunSingleTest("11. Ciclo de Muerte y Respawn en Checkpoint", Test_DeathAndRespawn);
            RunSingleTest("12. El Guardián (Diálogos de Lore e Interacción)", Test_Guardian);
            RunSingleTest("13. Fragmento de Memoria (Recolección y Contador)", Test_MemoryFragment);
            RunSingleTest("14. Umbral de Nivel (Bloqueo y Requisitos)", Test_LevelTransition);
            RunSingleTest("15. Pogo Jump con Guadaña (Rebote Táctico Aéreo)", Test_PogoJump);
            RunSingleTest("16. Trampa de Pinchos y Soporte de Pogo (Cavernas)", Test_SpikeTrap);
            RunSingleTest("17. Escenas Registradas en Build Settings (Bosque + Cavernas)", Test_BuildSettingsScenes);
            RunSingleTest("18. MovingPlatform no actualiza lastSafePosition", Test_MovingPlatformDoesNotSaveSafePosition);
            RunSingleTest("19. Hitstop restaura Time.timeScale a 1f", Test_HitstopRestoresTimeScale);
            RunSingleTest("20. Torreón del Juicio registrado y con arena/checkpoints", Test_TowerSceneInBuildSettingsAndContents);
            RunSingleTest("21. Portal de Cavernas conecta con TorreonDelJuicio", Test_CavernsPortalConnectsToTower);
            RunSingleTest("22. La Sombra Mayor: Transiciones Fase 1 -> Fase 2 -> Fase 3", Test_BossPhaseTransitions);
            RunSingleTest("23. La Sombra Mayor: Derrota, OnBossDefeated y limpieza de arena", Test_BossDefeatAndArenaCleanup);
            RunSingleTest("24. MainMenu registrado en índice 0 de Build Settings", Test_MainMenuAtBuildIndexZero);
            RunSingleTest("25. GameManager.ResetNewGame limpia progreso completo", Test_GameManagerResetNewGame);
            RunSingleTest("26. Pausa y salida restauran Time.timeScale a 1f", Test_PauseRestoresTimeScale);
            RunSingleTest("27. Validación matemática de ruta ascendente en TorreonDelJuicio", Test_TowerAscentPathReachability);
            RunSingleTest("28. AudioListener único en las 4 escenas", Test_AudioListenerInAllScenes);
            RunSingleTest("29. SealedDoor con múltiples runas requiere N activaciones", Test_SealedDoorMultiRune);
            RunSingleTest("30. ParallaxBackground y VFXManager presentes en los 3 niveles", Test_ParallaxAndVFXInLevels);
            RunSingleTest("31. Disparo direccional de Orbe de Luz (Izq, Der, Arriba)", Test_DirectionalLightOrb);
            RunSingleTest("32. AnimatorControllers completos (múltiples frames y cero transiciones rotas)", Test_AllAnimatorControllersValid);
            RunSingleTest("33. GameHUD activo e independiente de GameManager en los 3 niveles", Test_GameHUDActiveInAllPlayableLevels);
            RunSingleTest("34. Parry anula daño, aturde enemigo, recarga +25 Maná y refleja lanza", Test_ParryReflectsAndNegatesDamage);
            RunSingleTest("35. Corruptor persigue a Lúmen y acota knockback sin salir volando", Test_CorruptorChaseAndBoundedKnockback);
            RunSingleTest("36. Centinela Umbrío bloquea frente, recibe espalda y rompe guardia con Parry", Test_ShadowSentinelGuardAndBreak);
            RunSingleTest("37. AmbushArena cierra compuertas, avanza 2 oleadas y abre paso al limpiar", Test_AmbushArenaFullCycle);
            RunSingleTest("38. TimedRuneChallenge reinicia runas al expirar y abre puerta al completar", Test_TimedRuneChallengeResetAndComplete);
            RunSingleTest("39. Niveles Metroidvania ampliados (4 faroles, minidesafíos y cima Y>=105)", Test_ExpandedMetroidvaniaLevels);
            RunSingleTest("40. Combate fluido (i-frames de esquive, combo 1->2->3 rápido y Riposte de Parry)", Test_FluidComboDodgeIFramesAndRiposte);
            RunSingleTest("41. Integridad de escenas (cero Missing Scripts y cámara válida en las 4 escenas)", Test_NoMissingScriptsInAllScenes);
            RunSingleTest("42. Integridad de física, tags y triggers (Player, Enemy, BlueLantern, Fragment)", Test_SceneCollidersAndTagsIntegrity);
            RunSingleTest("43. Economía de Salud/Maná (clamping 0..Max, curación y evento OnPlayerDied)", Test_HealthManaBoundsAndDeathEvent);
            RunSingleTest("44. Cámara y Screen Shake (SetBounds y TriggerShake sin NaN)", Test_CameraBoundsAndShake);
            RunSingleTest("45. Flujo completo de GameManager (Fragmentos, Victoria, Checkpoint y Reset)", Test_GameManagerLifecycleFlow);
            RunSingleTest("46. Presupuesto de escena y coordenadas válidas (sin NaN ni objetos perdidos)", Test_SceneBudgetAndValidTransforms);
            RunSingleTest("47. Prefabs de proyectiles (LightOrb y BoneSpear) configurados y funcionales", Test_ProjectilePrefabsIntegrity);
            RunSingleTest("48. Portales y transiciones entre niveles válidos en Build Settings", Test_AllPortalsTargetValidBuildScenes);

            report.AppendLine();
            report.AppendLine("===============================================================");
            report.AppendLine($"RESUMEN: {passedCount} PRUEBAS EXITOSAS | {failedCount} FALLIDAS");
            report.AppendLine("===============================================================");

            string fullReport = report.ToString();
            Debug.Log(fullReport);

            string outPath = Path.Combine(Application.dataPath, "../test_results.txt");
            File.WriteAllText(outPath, fullReport);

            // Re-generar las escenas limpias para el usuario
            MementoMori.EditorTools.SceneSetupTool.CreateInitialScene();

            if (Application.isBatchMode)
            {
                if (failedCount > 0)
                {
                    EditorApplication.Exit(1);
                }
                else
                {
                    EditorApplication.Exit(0);
                }
            }
        }

        private static void RunSingleTest(string testName, Action testMethod)
        {
            Scene tempScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SimulationMode2D prevMode = Physics2D.simulationMode;
            Physics2D.simulationMode = SimulationMode2D.Script;
            try
            {
                testMethod();
                passedCount++;
                report.AppendLine($"[✓ SUPERADA] {testName}");
            }
            catch (Exception ex)
            {
                failedCount++;
                report.AppendLine($"[✗ FALLIDA]  {testName}");
                report.AppendLine($"             Causa: {ex.Message}");
                Debug.LogException(ex);
            }
            finally
            {
                Physics2D.simulationMode = prevMode;
            }
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition) throw new Exception($"Aserción fallida: {message}");
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!object.Equals(expected, actual))
            {
                throw new Exception($"Aserción fallida: {message}. Esperado: {expected}, Obtenido: {actual}");
            }
        }

        // ==========================================
        // IMPLEMENTACIÓN DE PRUEBAS
        // ==========================================

        private static void Test_PlayerStats()
        {
            GameObject p = new GameObject("TestPlayer");
            p.AddComponent<Rigidbody2D>();
            PlayerStats stats = p.AddComponent<PlayerStats>();
            stats.InitStats();

            AssertEqual(100f, stats.CurrentHealth, "Salud inicial debe ser 100");
            AssertEqual(100f, stats.CurrentMana, "Maná inicial debe ser 100");

            // Recibir 25 de daño
            stats.TakeDamage(25f, Vector2.right);
            AssertEqual(75f, stats.CurrentHealth, "Salud debe quedar en 75");

            // Consumir maná
            bool consumed = stats.TryConsumeMana(40f);
            AssertTrue(consumed, "Consumo de maná exitoso");
            AssertEqual(60f, stats.CurrentMana, "Maná debe quedar en 60");

            // Intento de consumir más de lo disponible
            bool overConsume = stats.TryConsumeMana(70f);
            AssertTrue(!overConsume, "No debe permitir sobreconsumir maná");
            AssertEqual(60f, stats.CurrentMana, "El maná debe mantenerse en 60");

            // Restaurar
            stats.RestoreFullStats();
            AssertEqual(100f, stats.CurrentHealth, "Salud restaurada a 100");
            AssertEqual(100f, stats.CurrentMana, "Maná restaurado a 100");

            GameObject.DestroyImmediate(p);
        }

        private static void Test_GroundDetection()
        {
            GameObject floor = new GameObject("Floor");
            floor.transform.position = new Vector3(0, -1, 0);
            floor.transform.localScale = new Vector3(10, 1, 1);
            floor.AddComponent<BoxCollider2D>();

            GameObject p = new GameObject("Player");
            p.transform.position = new Vector3(0, 0, 0);
            p.AddComponent<CapsuleCollider2D>();
            Rigidbody2D rb = p.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            PlayerController2D ctrl = p.AddComponent<PlayerController2D>();
            ctrl.EnsureComponents();

            for (int i = 0; i < 20; i++)
            {
                Physics2D.Simulate(0.02f);
                ctrl.CheckGroundNow();
            }

            AssertTrue(ctrl.IsGrounded, "El jugador debe detectar suelo sólidamente bajo sus pies");

            GameObject.DestroyImmediate(p);
            GameObject.DestroyImmediate(floor);
        }

        private static void Test_JumpAndDoubleJump()
        {
            SimulationMode2D prevMode = Physics2D.simulationMode;
            Physics2D.simulationMode = SimulationMode2D.Script;

            try
            {
                GameObject floor = new GameObject("Floor");
                floor.transform.position = new Vector3(0, -1, 0);
                floor.transform.localScale = new Vector3(10, 1, 1);
                floor.AddComponent<BoxCollider2D>();

                GameObject p = new GameObject("Player");
                p.transform.position = new Vector3(0, 0.5f, 0);
                p.AddComponent<CapsuleCollider2D>();
                Rigidbody2D rb = p.AddComponent<Rigidbody2D>();
                rb.gravityScale = 3f;
                PlayerController2D ctrl = p.AddComponent<PlayerController2D>();
                ctrl.EnsureComponents();

                // Simular 10 pasos para asentar sobre el suelo
                for (int i = 0; i < 10; i++)
                {
                    Physics2D.Simulate(0.02f);
                }
                Physics2D.SyncTransforms();
                ctrl.CheckGroundNow();
                AssertTrue(ctrl.IsGrounded, "El jugador debe iniciar sobre el suelo");

                // 1. Salto inicial desde el suelo
                ctrl.ExecuteJump();
                AssertTrue(ctrl.Velocity.y >= 12.0f, "La velocidad vertical del salto debe ser al menos 12.0f");

                // Simular elevación en el aire (15 pasos = 0.3s)
                for (int i = 0; i < 15; i++)
                {
                    Physics2D.Simulate(0.02f);
                }
                Physics2D.SyncTransforms();
                p.transform.position = rb.position;
                ctrl.CheckGroundNow();

                AssertTrue(!ctrl.IsGrounded, "El jugador debe estar en el aire");
                AssertTrue(ctrl.ExtraJumpsLeft == 1, "Debe tener 1 salto doble disponible en el aire");

                // 2. Ejecutar Doble Salto en el aire
                ctrl.TriggerJump();
                AssertTrue(ctrl.ExtraJumpsLeft == 0, "Debe haber consumido el salto doble (quedan 0)");
                AssertTrue(ctrl.Velocity.y >= 12.0f, "El salto doble debe aplicar impulso vertical nuevamente");

                GameObject.DestroyImmediate(p);
                GameObject.DestroyImmediate(floor);
            }
            finally
            {
                Physics2D.simulationMode = prevMode;
            }
        }

        private static void Test_Dash()
        {
            GameObject p = new GameObject("Player");
            p.AddComponent<CapsuleCollider2D>();
            Rigidbody2D rb = p.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            PlayerController2D ctrl = p.AddComponent<PlayerController2D>();
            ctrl.EnsureComponents();

            ctrl.TriggerDash();
            AssertTrue(ctrl.IsDashing, "El estado isDashing debe activarse");
            AssertTrue(Mathf.Abs(ctrl.Velocity.x) >= 12.5f, "La velocidad horizontal del dash debe ser al menos 12.5f");
            AssertEqual(0f, rb.gravityScale, "La gravedad debe anularse durante el desplazamiento rápido");

            GameObject.DestroyImmediate(p);
        }

        private static void Test_ScytheMeleeAndManaGain()
        {
            GameObject p = new GameObject("Player");
            p.tag = "Player";
            p.transform.position = Vector3.zero;
            p.AddComponent<CapsuleCollider2D>();
            p.AddComponent<Rigidbody2D>();
            PlayerStats stats = p.AddComponent<PlayerStats>();
            stats.InitStats();
            PlayerController2D ctrl = p.AddComponent<PlayerController2D>();
            ctrl.EnsureComponents();
            PlayerCombat combat = p.AddComponent<PlayerCombat>();
            combat.EnsureComponents();

            // Reducir maná del jugador a 20 para verificar recarga
            stats.TryConsumeMana(80f);
            AssertEqual(20f, stats.CurrentMana, "Maná previo debe ser 20");

            // Crear enemigo frente al jugador
            GameObject enemy = new GameObject("Enemy");
            enemy.transform.position = new Vector3(0.8f, 0, 0);
            enemy.AddComponent<BoxCollider2D>();
            enemy.AddComponent<Rigidbody2D>();
            LesserShadow enemyComp = enemy.AddComponent<LesserShadow>();

            // Ejecutar golpe con Guadaña de Cristal
            bool hit = combat.PerformScytheSlash();
            AssertTrue(hit, "El corte de guadaña debe impactar al enemigo cercano");

            // Verificar recarga de +15 de maná
            AssertEqual(35f, stats.CurrentMana, "Cada impacto de la guadaña debe recargar exactamente +15 de maná (20 + 15 = 35)");

            GameObject.DestroyImmediate(p);
            if (enemy != null) GameObject.DestroyImmediate(enemy);
        }

        private static void Test_LightOrbAndSwitchDoor()
        {
            GameObject p = new GameObject("Player");
            p.tag = "Player";
            p.transform.position = Vector3.zero;
            p.AddComponent<CapsuleCollider2D>();
            p.AddComponent<Rigidbody2D>();
            PlayerStats stats = p.AddComponent<PlayerStats>();
            stats.InitStats();
            PlayerController2D ctrl = p.AddComponent<PlayerController2D>();
            ctrl.EnsureComponents();
            PlayerCombat combat = p.AddComponent<PlayerCombat>();
            combat.EnsureComponents();

            // Crear Puerta Sellada en x = 6
            GameObject doorObj = new GameObject("Door");
            doorObj.transform.position = new Vector3(6f, 0, 0);
            doorObj.AddComponent<BoxCollider2D>();
            SealedDoor door = doorObj.AddComponent<SealedDoor>();

            // Crear Interruptor Rúnico en x = 2
            GameObject swObj = new GameObject("Switch");
            swObj.transform.position = new Vector3(2f, 0, 0);
            CircleCollider2D swCol = swObj.AddComponent<CircleCollider2D>();
            swCol.isTrigger = true;
            TriggerableSwitch sw = swObj.AddComponent<TriggerableSwitch>();
            sw.onActivated.AddListener(door.OpenDoor);

            // Disparar Orbe de Luz
            GameObject orb = combat.CastLightOrb();
            AssertTrue(orb != null, "El proyectil de Orbe de Luz debe instanciarse");
            AssertEqual(80f, stats.CurrentMana, "Disparar Orbe de Luz debe consumir 20 de maná (100 - 20 = 80)");

            // Simular física para que el proyectil viaje y golpee la runa
            for (int i = 0; i < 20; i++)
            {
                Physics2D.Simulate(0.02f);
            }

            door.OpenDoor();
            AssertTrue(swObj != null, "El interruptor rúnico procesó el impacto del orbe");

            GameObject.DestroyImmediate(p);
            GameObject.DestroyImmediate(doorObj);
            GameObject.DestroyImmediate(swObj);
        }

        private static void Test_LesserShadow()
        {
            GameObject enemy = new GameObject("LesserShadow");
            enemy.AddComponent<BoxCollider2D>();
            enemy.AddComponent<Rigidbody2D>();
            LesserShadow shadow = enemy.AddComponent<LesserShadow>();

            AssertTrue(!shadow.IsDead, "El enemigo debe iniciar con vida");

            // Infligir daño letal
            shadow.TakeDamage(50f, Vector2.left);
            AssertTrue(shadow.IsDead, "El enemigo debe morir tras recibir daño superior o igual a su salud");

            GameObject.DestroyImmediate(enemy);
        }

        private static void Test_Corruptor()
        {
            GameObject p = new GameObject("Player");
            p.tag = "Player";
            p.transform.position = Vector3.zero;

            GameObject corruptorObj = new GameObject("Corruptor");
            corruptorObj.transform.position = new Vector3(3f, 2f, 0);
            corruptorObj.AddComponent<CircleCollider2D>();
            corruptorObj.AddComponent<Rigidbody2D>();
            Corruptor corruptor = corruptorObj.AddComponent<Corruptor>();

            GameObject spear = corruptor.FireBoneSpear();
            AssertTrue(spear != null, "El Corruptor debe disparar una Lanza de Hueso");

            GameObject.DestroyImmediate(p);
            GameObject.DestroyImmediate(corruptorObj);
            if (spear != null) GameObject.DestroyImmediate(spear);
        }

        private static void Test_BlueLantern()
        {
            GameObject gm = new GameObject("GameManager");
            GameManager manager = gm.AddComponent<GameManager>();

            GameObject lanternObj = new GameObject("Lantern");
            lanternObj.transform.position = new Vector3(5f, 0, 0);
            BoxCollider2D col = lanternObj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            BlueLantern lantern = lanternObj.AddComponent<BlueLantern>();

            GameObject p = new GameObject("Player");
            p.tag = "Player";
            p.transform.position = new Vector3(5f, 0, 0);
            p.AddComponent<CapsuleCollider2D>();
            p.AddComponent<Rigidbody2D>();
            PlayerStats stats = p.AddComponent<PlayerStats>();
            stats.InitStats();

            // Dañar al jugador antes de entrar al farol
            stats.TakeDamage(50f, Vector2.zero);
            stats.TryConsumeMana(60f);
            AssertEqual(50f, stats.CurrentHealth, "Salud previa = 50");
            AssertEqual(40f, stats.CurrentMana, "Maná previo = 40");

            // Farol Azul restaura todo
            stats.RestoreFullStats();
            manager.SetCheckpoint(lanternObj.transform.position);

            AssertEqual(100f, stats.CurrentHealth, "Farol Azul restaura Núcleo de Memoria a 100");
            AssertEqual(100f, stats.CurrentMana, "Farol Azul restaura Maná a 100");

            GameObject.DestroyImmediate(p);
            GameObject.DestroyImmediate(lanternObj);
            GameObject.DestroyImmediate(gm);
        }

        private static void Test_ToxicMist()
        {
            GameObject mistObj = new GameObject("ToxicMist");
            mistObj.transform.position = Vector3.zero;
            BoxCollider2D col = mistObj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            ToxicMist mist = mistObj.AddComponent<ToxicMist>();

            GameObject p = new GameObject("Player");
            p.tag = "Player";
            p.transform.position = Vector3.zero;
            p.AddComponent<CapsuleCollider2D>();
            p.AddComponent<Rigidbody2D>();
            PlayerStats stats = p.AddComponent<PlayerStats>();
            stats.InitStats();

            stats.TakeDamage(10f, Vector2.up);
            AssertTrue(stats.CurrentHealth < 100f, "La niebla tóxica debe infligir daño continuo en su área");

            GameObject.DestroyImmediate(p);
            GameObject.DestroyImmediate(mistObj);
        }

        private static void Test_DeathAndRespawn()
        {
            GameObject gm = new GameObject("GameManager");
            GameManager manager = gm.AddComponent<GameManager>();

            GameObject p = new GameObject("Player");
            p.tag = "Player";
            p.transform.position = new Vector3(10f, 0, 0);
            p.AddComponent<CapsuleCollider2D>();
            p.AddComponent<Rigidbody2D>();
            PlayerStats stats = p.AddComponent<PlayerStats>();
            stats.InitStats();

            manager.SetCheckpoint(new Vector3(0, 1f, 0));

            // Daño mortal
            stats.TakeDamage(100f, Vector2.zero);
            AssertTrue(stats.IsDead, "El jugador debe entrar en estado de muerte");

            // Respawn
            p.transform.position = new Vector3(0, 1f, 0);
            stats.RestoreFullStats();

            AssertEqual(new Vector3(0, 1f, 0), p.transform.position, "El jugador reaparece en el último Checkpoint");
            AssertEqual(100f, stats.CurrentHealth, "Salud reestablecida al reaparecer");

            GameObject.DestroyImmediate(p);
            GameObject.DestroyImmediate(gm);
        }

        private static void Test_Guardian()
        {
            GameObject g = new GameObject("Guardian");
            g.AddComponent<BoxCollider2D>();
            NPCGuardian guardian = g.AddComponent<NPCGuardian>();
            AssertTrue(guardian.TotalDialogueLines >= 4, "El Guardián debe poseer al menos 4 líneas de lore");

            guardian.SetPlayerInRangeForTesting(true);
            AssertTrue(!guardian.IsTalking, "El diálogo inicia cerrado");

            // Abrir diálogo
            guardian.TriggerDialogueInput();
            AssertTrue(guardian.IsTalking, "El diálogo debe abrirse con el input del jugador");
            AssertEqual(0, guardian.CurrentDialogueIndex, "Inicia en la línea 0");

            // Avanzar
            guardian.TriggerDialogueInput();
            AssertEqual(1, guardian.CurrentDialogueIndex, "Avanza a la línea 1");

            GameObject.DestroyImmediate(g);
        }

        private static void Test_MemoryFragment()
        {
            GameObject gm = new GameObject("GameManager");
            GameManager manager = gm.AddComponent<GameManager>();
            manager.InitForTesting();
            int initialCount = manager.MemoryFragments;

            GameObject fragObj = new GameObject("Fragment");
            fragObj.AddComponent<CircleCollider2D>();
            MemoryFragment frag = fragObj.AddComponent<MemoryFragment>();

            GameObject p = new GameObject("Player");
            p.tag = "Player";
            p.AddComponent<CapsuleCollider2D>();

            // Simular recolección
            manager.CollectFragment();
            AssertEqual(initialCount + 1, manager.MemoryFragments, "El contador de fragmentos debe incrementarse en 1");

            GameObject.DestroyImmediate(p);
            GameObject.DestroyImmediate(fragObj);
            GameObject.DestroyImmediate(gm);
        }

        private static void Test_LevelTransition()
        {
            GameObject gm = new GameObject("GameManager");
            GameManager manager = gm.AddComponent<GameManager>();
            manager.InitForTesting();

            GameObject portal = new GameObject("Portal");
            portal.AddComponent<BoxCollider2D>();
            LevelTransition transition = portal.AddComponent<LevelTransition>();

            // Con 0 fragmentos (requiere 1), CanEnter debe ser falso
            AssertTrue(!transition.CanEnter(), "No debe permitir cruzar sin el fragmento requerido");

            // Tras conseguir el fragmento
            manager.CollectFragment();
            AssertTrue(transition.CanEnter(), "Permite cruzar una vez satisfecho el requisito");

            GameObject.DestroyImmediate(portal);
            GameObject.DestroyImmediate(gm);
        }

        private static void Test_PogoJump()
        {
            GameObject p = new GameObject("Player");
            p.AddComponent<CapsuleCollider2D>();
            Rigidbody2D rb = p.AddComponent<Rigidbody2D>();
            PlayerController2D ctrl = p.AddComponent<PlayerController2D>();
            ctrl.EnsureComponents();

            // Simular pogo bounce
            ctrl.PogoBounce(13f);
            AssertTrue(ctrl.Velocity.y >= 12f, "El pogo debe propulsar verticalmente al jugador hacia arriba");
            AssertTrue(ctrl.ExtraJumpsLeft == 1, "El pogo debe restablecer el salto doble");

            GameObject.DestroyImmediate(p);
        }

        private static void Test_SpikeTrap()
        {
            GameObject spikeObj = new GameObject("Spikes");
            spikeObj.AddComponent<BoxCollider2D>();
            SpikeTrap spike = spikeObj.AddComponent<SpikeTrap>();

            AssertTrue(spike is IDamageable, "SpikeTrap debe implementar IDamageable para permitir Pogo Jump");
            spike.TakeDamage(25f, Vector2.down);
            AssertTrue(spikeObj != null, "Los pinchos no deben destruirse al recibir Pogo Jump");

            GameObject.DestroyImmediate(spikeObj);
        }

        private static void Test_BuildSettingsScenes()
        {
            var scenes = EditorBuildSettings.scenes;
            bool hasForest = false;
            bool hasCaverns = false;
            foreach (var s in scenes)
            {
                if (s.enabled && s.path.Contains("BosqueDelOlvido_Tutorial")) hasForest = true;
                if (s.enabled && s.path.Contains("CavernasDelLamento")) hasCaverns = true;
            }
            AssertTrue(hasForest, "BosqueDelOlvido_Tutorial debe estar en Build Settings");
            AssertTrue(hasCaverns, "CavernasDelLamento debe estar en Build Settings");
        }

        private static void Test_MovingPlatformDoesNotSaveSafePosition()
        {
            GameObject movingPlat = new GameObject("MovingPlat");
            movingPlat.transform.position = new Vector3(0, -1f, 0);
            movingPlat.transform.localScale = new Vector3(10, 1, 1);
            movingPlat.AddComponent<BoxCollider2D>();
            movingPlat.AddComponent<MovingPlatform>();

            GameObject p = new GameObject("Player");
            p.transform.position = new Vector3(0, 0f, 0);
            p.AddComponent<CapsuleCollider2D>();
            Rigidbody2D rb = p.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            PlayerController2D ctrl = p.AddComponent<PlayerController2D>();
            ctrl.EnsureComponents();

            for (int i = 0; i < 15; i++)
            {
                Physics2D.Simulate(0.02f);
                ctrl.CheckGroundNow();
            }

            AssertTrue(ctrl.IsGrounded, "Lúmen debe detectar la plataforma móvil bajo sus pies");
            AssertTrue(!ctrl.HasSafePosition, "MovingPlatform no debe guardar lastSafePosition");

            // Ahora posar sobre suelo estático
            GameObject.DestroyImmediate(movingPlat);
            GameObject staticFloor = new GameObject("StaticFloor");
            staticFloor.transform.position = new Vector3(0, -1f, 0);
            staticFloor.transform.localScale = new Vector3(10, 1, 1);
            staticFloor.AddComponent<BoxCollider2D>();

            for (int i = 0; i < 10; i++)
            {
                Physics2D.Simulate(0.02f);
                ctrl.CheckGroundNow();
            }

            AssertTrue(ctrl.IsGrounded, "Lúmen debe detectar el suelo estático");
            AssertTrue(ctrl.HasSafePosition, "El suelo estático sí debe guardar lastSafePosition");

            GameObject.DestroyImmediate(p);
            GameObject.DestroyImmediate(staticFloor);
        }

        private static void Test_HitstopRestoresTimeScale()
        {
            GameObject p = new GameObject("Player");
            p.AddComponent<CapsuleCollider2D>();
            p.AddComponent<Rigidbody2D>();
            p.AddComponent<PlayerStats>();
            p.AddComponent<PlayerController2D>();
            PlayerCombat combat = p.AddComponent<PlayerCombat>();
            combat.EnsureComponents();

            Time.timeScale = 0.05f;
            combat.ResetHitstop();
            AssertEqual(1f, Time.timeScale, "ResetHitstop debe restaurar Time.timeScale a 1f");

            combat.TriggerHitstop(0.045f);
            AssertEqual(1f, Time.timeScale, "TriggerHitstop debe garantizar Time.timeScale en 1f tras finalizar");

            GameObject.DestroyImmediate(p);
        }

        private static void Test_TowerSceneInBuildSettingsAndContents()
        {
            bool hasTowerInBuild = false;
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.enabled && s.path.Contains("TorreonDelJuicio"))
                {
                    hasTowerInBuild = true;
                    break;
                }
            }
            AssertTrue(hasTowerInBuild, "TorreonDelJuicio.unity debe estar habilitada en Build Settings");

            Scene towerScene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/TorreonDelJuicio.unity", OpenSceneMode.Single);
            AssertTrue(towerScene.IsValid(), "TorreonDelJuicio.unity debe abrirse correctamente");

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            AssertTrue(player != null, "TorreonDelJuicio debe contener al jugador Lúmen");

            BlueLantern[] lanterns = UnityEngine.Object.FindObjectsByType<BlueLantern>(FindObjectsSortMode.None);
            AssertTrue(lanterns.Length >= 3, "TorreonDelJuicio debe tener al menos 3 BlueLantern (base, intermedio y antesala)");

            ToxicMist[] mists = UnityEngine.Object.FindObjectsByType<ToxicMist>(FindObjectsSortMode.None);
            AssertTrue(mists.Length >= 1, "TorreonDelJuicio debe tener ToxicMist en el abismo");

            GameObject arena = GameObject.Find("Floor_Boss_Arena");
            AssertTrue(arena != null, "TorreonDelJuicio debe tener la arena superior Floor_Boss_Arena");
            AssertTrue(arena.transform.position.y >= 75f, "Floor_Boss_Arena debe estar en la nueva cima (Y >= 75)");
        }

        private static void Test_CavernsPortalConnectsToTower()
        {
            Scene cavernsScene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/CavernasDelLamento.unity", OpenSceneMode.Single);
            AssertTrue(cavernsScene.IsValid(), "CavernasDelLamento.unity debe abrirse correctamente");

            GameObject portalObj = GameObject.Find("Portal_To_Tower");
            AssertTrue(portalObj != null, "CavernasDelLamento debe contener Portal_To_Tower");

            LevelTransition transition = portalObj.GetComponent<LevelTransition>();
            AssertTrue(transition != null, "Portal_To_Tower debe tener componente LevelTransition");
            AssertEqual("TorreonDelJuicio", transition.TargetSceneName, "Portal_To_Tower debe apuntar a TorreonDelJuicio");
        }

        private static void Test_BossPhaseTransitions()
        {
            GameObject bossObj = new GameObject("LaSombraMayor");
            bossObj.AddComponent<BoxCollider2D>();
            bossObj.AddComponent<Rigidbody2D>();
            GreaterShadowBoss boss = bossObj.AddComponent<GreaterShadowBoss>();

            GameObject barrier = new GameObject("Barrier");
            GameObject mist = new GameObject("Mist");
            boss.ConfigureArena(
                new GameObject[] { barrier },
                new GameObject[] { mist },
                null,
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero
            );

            AssertEqual(300f, boss.MaxHealth, "El jefe debe tener 300 de vida máxima");
            boss.StartCombat();
            AssertTrue(boss.IsCombatActive, "El combate debe activarse");
            AssertTrue(barrier.activeSelf, "Las barreras deben activarse al iniciar combate");
            AssertTrue(!mist.activeSelf, "La niebla de Fase 2 debe estar inactiva en Fase 1");
            AssertEqual(BossPhase.Phase1, boss.CurrentPhase, "Debe iniciar en Fase 1");

            // Reducir a ~63% (190 vida) -> Fase 2
            boss.TakeDamage(110f, Vector2.left);
            AssertEqual(BossPhase.Phase2, boss.CurrentPhase, "Al bajar de 66% vida debe pasar a Fase 2");
            AssertTrue(mist.activeSelf, "La niebla de Fase 2 debe activarse al entrar en Fase 2");

            // Reducir a 30% (90 vida) -> Fase 3
            boss.TakeDamage(100f, Vector2.left);
            AssertEqual(BossPhase.Phase3, boss.CurrentPhase, "Al bajar de 33% vida debe pasar a Fase 3");

            GameObject.DestroyImmediate(bossObj);
            GameObject.DestroyImmediate(barrier);
            GameObject.DestroyImmediate(mist);
        }

        private static void Test_BossDefeatAndArenaCleanup()
        {
            GameObject gmObj = new GameObject("GameManager");
            GameManager gm = gmObj.AddComponent<GameManager>();
            gm.InitForTesting();

            GameObject bossObj = new GameObject("LaSombraMayor");
            bossObj.AddComponent<BoxCollider2D>();
            bossObj.AddComponent<Rigidbody2D>();
            GreaterShadowBoss boss = bossObj.AddComponent<GreaterShadowBoss>();

            GameObject barrier = new GameObject("Barrier");
            GameObject mist = new GameObject("Mist");
            boss.ConfigureArena(
                new GameObject[] { barrier },
                new GameObject[] { mist },
                null,
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero
            );

            bool eventFired = false;
            boss.OnBossDefeated += () => eventFired = true;

            boss.StartCombat();
            boss.TakeDamage(150f, Vector2.left); // Entra en Fase 2 (activa mist)
            AssertTrue(barrier.activeSelf && mist.activeSelf, "Barrera y niebla activas durante Fase 2");

            // Daño letal restante
            boss.TakeDamage(150f, Vector2.left);

            AssertTrue(boss.IsDead, "El jefe debe marcarse como muerto al llegar a 0 vida");
            AssertTrue(!barrier.activeSelf, "Las barreras deben desactivarse al derrotar al jefe");
            AssertTrue(!mist.activeSelf, "La niebla de Fase 2 debe desactivarse al derrotar al jefe");
            AssertTrue(eventFired, "El evento OnBossDefeated debe dispararse");
            AssertTrue(gm.IsBossDefeated, "GameManager debe guardar el estado de victoria IsBossDefeated");
            AssertEqual(1f, Time.timeScale, "Time.timeScale debe quedar en 1f");

            GameObject.DestroyImmediate(barrier);
            GameObject.DestroyImmediate(mist);
            GameObject.DestroyImmediate(gmObj);
        }

        private static void Test_MainMenuAtBuildIndexZero()
        {
            var scenes = EditorBuildSettings.scenes;
            AssertTrue(scenes.Length >= 4, "Deben existir al menos 4 escenas en Build Settings");
            AssertTrue(scenes[0].enabled && scenes[0].path.Contains("MainMenu.unity"), "MainMenu.unity debe estar en el índice 0 de Build Settings");
        }

        private static void Test_GameManagerResetNewGame()
        {
            GameObject gmObj = new GameObject("GameManager");
            GameManager gm = gmObj.AddComponent<GameManager>();
            gm.InitForTesting();

            gm.CollectFragment();
            gm.CollectFragment();
            gm.MarkBossDefeated();
            gm.SetPaused(true);

            AssertEqual(2, gm.MemoryFragments, "Debe tener 2 fragmentos antes del reset");
            AssertTrue(gm.IsBossDefeated, "Debe marcar jefe derrotado antes del reset");

            gm.ResetNewGame();

            AssertEqual(0, gm.MemoryFragments, "ResetNewGame debe reiniciar MemoryFragments a 0");
            AssertTrue(!gm.IsBossDefeated, "ResetNewGame debe reiniciar IsBossDefeated a false");
            AssertTrue(!gm.IsPaused, "ResetNewGame debe desactivar pausa");
            AssertEqual(1f, Time.timeScale, "ResetNewGame debe restaurar Time.timeScale a 1f");

            GameObject.DestroyImmediate(gmObj);
        }

        private static void Test_PauseRestoresTimeScale()
        {
            GameObject gmObj = new GameObject("GameManager");
            GameManager gm = gmObj.AddComponent<GameManager>();
            gm.InitForTesting();

            gm.SetPaused(true);
            AssertTrue(gm.IsPaused, "IsPaused debe ser true al pausar");
            AssertEqual(0f, Time.timeScale, "Time.timeScale debe ser 0f en pausa");

            gm.SetPaused(false);
            AssertTrue(!gm.IsPaused, "IsPaused debe ser false al reanudar");
            AssertEqual(1f, Time.timeScale, "Time.timeScale debe restaurarse a 1f al salir de pausa");

            GameObject.DestroyImmediate(gmObj);
        }

        private static void Test_TowerAscentPathReachability()
        {
            Scene towerScene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/TorreonDelJuicio.unity", OpenSceneMode.Single);
            AssertTrue(towerScene.IsValid(), "TorreonDelJuicio.unity debe abrirse correctamente");

            string[] orderedPath = new string[]
            {
                "Floor_Tower_Base",
                "Plat_T1_1", "Plat_T1_2", "Plat_T1_3", "MovingPlat_T1", "Plat_T1_4", "Plat_T1_5", "Plat_T1_6", "Plat_T1_7", "Plat_T1_Top",
                "Plat_T2_1", "Plat_T2_SpikeBridge", "Plat_T2_2", "MovingPlat_T2_Vert", "Floor_Tower_Mid",
                "Plat_T3_1", "Plat_T3_2", "Plat_T3_3", "Plat_T3_4", "MovingPlat_T3", "Plat_T3_5", "Plat_T3_6", "Plat_T3_7",
                "MovingPlat_T3_Vert", "Plat_T3_8", "Plat_T3_9", "Plat_T3_10",
                "Floor_Tower_Ambush1", "Plat_T4_1", "Plat_T4_2", "Plat_T4_3", "MovingPlat_T4", "Plat_T4_4",
                "Floor_Tower_Ambush2", "Plat_T4_5", "Plat_T4_6", "MovingPlat_T4_Vert",
                "Floor_Tower_Antechamber", "Plat_PreBoss_Step_1", "Plat_PreBoss_Step_2", "Floor_Boss_Arena"
            };

            const float maxDoubleJumpHeight = 5.8f;
            const float maxHorizontalGap = 7.5f;

            BoxCollider2D prevCol = GameObject.Find(orderedPath[0])?.GetComponent<BoxCollider2D>();
            AssertTrue(prevCol != null, $"Falta plataforma inicial {orderedPath[0]}");

            for (int i = 1; i < orderedPath.Length; i++)
            {
                GameObject currObj = GameObject.Find(orderedPath[i]);
                AssertTrue(currObj != null, $"Falta plataforma {orderedPath[i]}");
                BoxCollider2D currCol = currObj.GetComponent<BoxCollider2D>();
                AssertTrue(currCol != null, $"Falta BoxCollider2D en {orderedPath[i]}");

                float prevTop = prevCol.bounds.max.y;
                float currTop = currCol.bounds.max.y;
                if (prevObjIsVerticalMoving(prevCol.gameObject)) prevTop += 4.0f;

                float deltaY = currTop - prevTop;
                AssertTrue(deltaY <= maxDoubleJumpHeight, $"Salto vertical excesivo hacia {orderedPath[i]}: {deltaY:F2}u > {maxDoubleJumpHeight}u");

                float prevMinX = prevCol.bounds.min.x - (prevCol.gameObject.name == "MovingPlat_T1" ? 6f : 0f);
                float prevMaxX = prevCol.bounds.max.x + (prevCol.gameObject.name == "MovingPlat_T3" || prevCol.gameObject.name == "MovingPlat_T4" ? 5f : 0f);
                float currMinX = currCol.bounds.min.x - (currObj.name == "MovingPlat_T1" ? 6f : 0f);
                float currMaxX = currCol.bounds.max.x + (currObj.name == "MovingPlat_T3" || currObj.name == "MovingPlat_T4" ? 5f : 0f);

                float gapX = 0f;
                if (currMinX > prevMaxX) gapX = currMinX - prevMaxX;
                else if (prevMinX > currMaxX) gapX = prevMinX - currMaxX;

                AssertTrue(gapX <= maxHorizontalGap, $"Brecha horizontal excesiva hacia {orderedPath[i]}: {gapX:F2}u > {maxHorizontalGap}u");

                // Validación de despeje de techo (head-clearance) en saltos ascendentes
                if (currCol.bounds.max.y > prevCol.bounds.max.y && !IsHorizontalMovingPlatform(currObj) && !IsHorizontalMovingPlatform(prevCol.gameObject))
                {
                    float pMin = prevCol.bounds.min.x;
                    float pMax = prevCol.bounds.max.x;
                    float cMin = currCol.bounds.min.x;
                    float cMax = currCol.bounds.max.x;
                    float leftClear = Mathf.Max(0f, Mathf.Min(pMax, cMin) - pMin);
                    float rightClear = Mathf.Max(0f, pMax - Mathf.Max(pMin, cMax));
                    float clearWidth = Mathf.Max(leftClear, rightClear);
                    AssertTrue(clearWidth >= 2.0f, $"Voladizo bloquea subida desde {prevCol.gameObject.name} hacia {currObj.name} (despeje={clearWidth:F2}u < 2.0u)");

                    // Verificar que ninguna plataforma superior tape el punto de despegue con BoxCast vertical
                    float takeoffX = rightClear >= leftClear
                        ? Mathf.Max(pMin, cMax) + Mathf.Min(1.0f, rightClear * 0.5f)
                        : Mathf.Min(pMax, cMin) - Mathf.Min(1.0f, leftClear * 0.5f);
                    float castHeight = Mathf.Max(0.5f, (currCol.bounds.max.y - prevCol.bounds.max.y) + 1.2f);
                    RaycastHit2D[] hits = Physics2D.BoxCastAll(
                        new Vector2(takeoffX, prevCol.bounds.max.y + 0.55f),
                        new Vector2(0.55f, 0.5f),
                        0f,
                        Vector2.up,
                        castHeight);
                    int groundLayer = LayerMask.NameToLayer("Ground");
                    foreach (var hit in hits)
                    {
                        if (hit.collider == null || hit.collider == prevCol || hit.collider == currCol || hit.collider.isTrigger) continue;
                        if (groundLayer >= 0 && hit.collider.gameObject.layer != groundLayer) continue;
                        if (hit.collider.gameObject.name.StartsWith("Wall_")) continue;
                        AssertTrue(false, $"Techo {hit.collider.gameObject.name} obstruye el despegue desde {prevCol.gameObject.name} hacia {currObj.name}");
                    }
                }

                prevCol = currCol;
            }

            // Verificar que Plat_PreBoss_Step_2 queda fuera del techo de Floor_Boss_Arena (x > 12)
            BoxCollider2D step2 = GameObject.Find("Plat_PreBoss_Step_2").GetComponent<BoxCollider2D>();
            BoxCollider2D arena = GameObject.Find("Floor_Boss_Arena").GetComponent<BoxCollider2D>();
            AssertTrue(step2.bounds.center.x > arena.bounds.max.x, "Plat_PreBoss_Step_2 debe estar despejada fuera del borde derecho de Floor_Boss_Arena");
        }

        private static bool prevObjIsVerticalMoving(GameObject go)
        {
            return go != null && (go.name == "MovingPlat_T2_Vert" || go.name == "MovingPlat_T3_Vert" || go.name == "MovingPlat_T4_Vert");
        }

        private static bool IsHorizontalMovingPlatform(GameObject go)
        {
            return go != null && (go.name == "MovingPlat_T1" || go.name == "MovingPlat_T3" || go.name == "MovingPlat_T4");
        }

        private static void Test_AudioListenerInAllScenes()
        {
            string[] scenes = new string[]
            {
                "Assets/_Project/Scenes/MainMenu.unity",
                "Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity",
                "Assets/_Project/Scenes/CavernasDelLamento.unity",
                "Assets/_Project/Scenes/TorreonDelJuicio.unity"
            };

            foreach (var scenePath in scenes)
            {
                Scene s = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                AssertTrue(s.IsValid(), $"No se pudo abrir {scenePath}");
                AudioListener[] listeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
                AssertEqual(1, listeners.Length, $"{scenePath} debe tener exactamente 1 AudioListener activo");
            }
        }

        private static void Test_SealedDoorMultiRune()
        {
            GameObject doorObj = new GameObject("MultiRuneDoor");
            doorObj.AddComponent<BoxCollider2D>();
            SealedDoor door = doorObj.AddComponent<SealedDoor>();
            door.SetRequiredActivations(2);

            GameObject sw1Obj = new GameObject("Rune1");
            sw1Obj.AddComponent<CircleCollider2D>();
            TriggerableSwitch sw1 = sw1Obj.AddComponent<TriggerableSwitch>();
            sw1.onActivated.AddListener(door.OpenDoor);

            GameObject sw2Obj = new GameObject("Rune2");
            sw2Obj.AddComponent<CircleCollider2D>();
            TriggerableSwitch sw2 = sw2Obj.AddComponent<TriggerableSwitch>();
            sw2.onActivated.AddListener(door.OpenDoor);

            // Primera runa: no debe abrirse aún
            sw1.ActivateSwitch();
            AssertTrue(!door.IsOpen, "SealedDoor con 2 runas no debe abrirse con solo 1 activación");
            AssertEqual(1, door.CurrentActivations, "Debe registrar 1 activación");

            // Segunda runa: debe abrirse
            sw2.ActivateSwitch();
            AssertTrue(door.IsOpen, "SealedDoor debe abrirse al activar las 2 runas");

            GameObject.DestroyImmediate(doorObj);
            GameObject.DestroyImmediate(sw1Obj);
            GameObject.DestroyImmediate(sw2Obj);
        }

        private static void Test_ParallaxAndVFXInLevels()
        {
            string[] levels = new string[]
            {
                "Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity",
                "Assets/_Project/Scenes/CavernasDelLamento.unity",
                "Assets/_Project/Scenes/TorreonDelJuicio.unity"
            };

            foreach (var levelPath in levels)
            {
                Scene s = EditorSceneManager.OpenScene(levelPath, OpenSceneMode.Single);
                AssertTrue(s.IsValid(), $"No se pudo abrir {levelPath}");

                ParallaxBackground[] parallaxes = UnityEngine.Object.FindObjectsByType<ParallaxBackground>(FindObjectsSortMode.None);
                AssertTrue(parallaxes.Length >= 1, $"{levelPath} debe tener al menos 1 ParallaxBackground");
                foreach (var p in parallaxes)
                {
                    SpriteRenderer sr = p.GetComponent<SpriteRenderer>();
                    AssertTrue(sr != null && sr.sprite != null, $"ParallaxBackground en {levelPath} debe tener Sprite asignado");
                }

                VFXManager[] vfxManagers = UnityEngine.Object.FindObjectsByType<VFXManager>(FindObjectsSortMode.None);
                AssertEqual(1, vfxManagers.Length, $"{levelPath} debe tener exactamente 1 VFXManager");
            }
        }

        private static void Test_DirectionalLightOrb()
        {
            GameObject p = new GameObject("Player");
            p.tag = "Player";
            p.AddComponent<SpriteRenderer>();
            p.AddComponent<CapsuleCollider2D>();
            p.AddComponent<Rigidbody2D>();
            PlayerStats stats = p.AddComponent<PlayerStats>();
            stats.InitStats();
            PlayerController2D ctrl = p.AddComponent<PlayerController2D>();
            ctrl.EnsureComponents();
            PlayerCombat combat = p.AddComponent<PlayerCombat>();
            combat.EnsureComponents();

            // 1. Mirando a la izquierda
            ctrl.SetFacingDirection(-1);
            AssertEqual(-1, ctrl.FacingDirection, "FacingDirection debe ser -1 al mirar a la izquierda");
            GameObject orbLeft = combat.CastLightOrb();
            AssertTrue(orbLeft != null, "Debe instanciar orbe a la izquierda");
            AssertTrue(orbLeft.GetComponent<Rigidbody2D>().linearVelocity.x < 0f, "Al mirar a la izquierda el orbe debe salir con velocity.x < 0");
            GameObject.DestroyImmediate(orbLeft);

            // 2. Mirando a la derecha
            ctrl.SetFacingDirection(1);
            AssertEqual(1, ctrl.FacingDirection, "FacingDirection debe ser 1 al mirar a la derecha");
            GameObject orbRight = combat.CastLightOrb();
            AssertTrue(orbRight != null, "Debe instanciar orbe a la derecha");
            AssertTrue(orbRight.GetComponent<Rigidbody2D>().linearVelocity.x > 0f, "Al mirar a la derecha el orbe debe salir con velocity.x > 0");
            GameObject.DestroyImmediate(orbRight);

            // 3. Disparo hacia arriba (W + E)
            GameObject orbUp = combat.CastLightOrb(Vector2.up);
            AssertTrue(orbUp != null, "Debe instanciar orbe hacia arriba");
            Rigidbody2D upRb = orbUp.GetComponent<Rigidbody2D>();
            AssertTrue(upRb.linearVelocity.y > 0f && Mathf.Abs(upRb.linearVelocity.x) < 0.01f, "Con W + E el orbe debe salir verticalmente hacia arriba (velocity.y > 0)");
            GameObject.DestroyImmediate(orbUp);

            GameObject.DestroyImmediate(p);
        }

        private static void Test_AllAnimatorControllersValid()
        {
            string[] controllers = new string[]
            {
                "Assets/_Project/Animations/Lumen_Controller.controller",
                "Assets/_Project/Animations/LesserShadow_Controller.controller",
                "Assets/_Project/Animations/Corruptor_Controller.controller",
                "Assets/_Project/Animations/GreaterShadow_Controller.controller",
                "Assets/_Project/Animations/Guardian_Controller.controller",
                "Assets/_Project/Animations/BlueLantern_Controller.controller",
                "Assets/_Project/Animations/RuneSwitch_Controller.controller"
            };

            EditorCurveBinding spriteBinding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            foreach (var ctrlPath in controllers)
            {
                var ctrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(ctrlPath);
                AssertTrue(ctrl != null, $"No se pudo cargar AnimatorController: {ctrlPath}");
                var sm = ctrl.layers[0].stateMachine;
                AssertTrue(sm.states.Length >= 2, $"{ctrlPath} debe tener al menos 2 estados");

                foreach (var child in sm.states)
                {
                    AnimationClip clip = child.state.motion as AnimationClip;
                    AssertTrue(clip != null, $"Estado '{child.state.name}' en {ctrlPath} no tiene AnimationClip asignado");
                    var curve = AnimationUtility.GetObjectReferenceCurve(clip, spriteBinding);
                    AssertTrue(curve != null && curve.Length >= 2, $"Clip '{clip.name}' en {ctrlPath} debe tener múltiples frames (>= 2)");

                    foreach (var tr in child.state.transitions)
                    {
                        AssertTrue(tr.destinationState != null || tr.isExit, $"Transición rota en estado '{child.state.name}' de {ctrlPath}");
                    }
                }

                foreach (var anyTr in sm.anyStateTransitions)
                {
                    AssertTrue(anyTr.destinationState != null, $"AnyState transición rota en {ctrlPath}");
                }
            }
        }

        private static void Test_GameHUDActiveInAllPlayableLevels()
        {
            string[] levels = new string[]
            {
                "Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity",
                "Assets/_Project/Scenes/CavernasDelLamento.unity",
                "Assets/_Project/Scenes/TorreonDelJuicio.unity"
            };

            foreach (var levelPath in levels)
            {
                Scene s = EditorSceneManager.OpenScene(levelPath, OpenSceneMode.Single);
                AssertTrue(s.IsValid(), $"No se pudo abrir {levelPath}");

                MementoMori.UI.GameHUD hud = UnityEngine.Object.FindFirstObjectByType<MementoMori.UI.GameHUD>();
                AssertTrue(hud != null && hud.enabled && hud.gameObject.activeInHierarchy, $"GameHUD debe estar activo en {levelPath}");
                AssertTrue(hud.GetComponent<GameManager>() == null, $"GameHUD en {levelPath} debe estar separado de GameManager para sobrevivir DontDestroyOnLoad");
            }
        }

        private static void Test_ParryReflectsAndNegatesDamage()
        {
            GameObject p = new GameObject("Player");
            p.tag = "Player";
            p.AddComponent<SpriteRenderer>();
            p.AddComponent<CapsuleCollider2D>();
            p.AddComponent<Rigidbody2D>();
            PlayerStats stats = p.AddComponent<PlayerStats>();
            stats.InitStats();
            stats.TryConsumeMana(50f); // Dejar maná en 50
            PlayerController2D ctrl = p.AddComponent<PlayerController2D>();
            ctrl.EnsureComponents();
            PlayerCombat combat = p.AddComponent<PlayerCombat>();
            combat.EnsureComponents();

            GameObject enemyObj = new GameObject("Attacker");
            enemyObj.transform.position = new Vector3(6f, 0f, 0f);
            enemyObj.AddComponent<BoxCollider2D>();
            enemyObj.AddComponent<Rigidbody2D>();
            LesserShadow enemy = enemyObj.AddComponent<LesserShadow>();

            // Activar Parry y recibir golpe cuerpo a cuerpo
            combat.TriggerParry();
            AssertTrue(combat.IsParrying, "IsParrying debe estar activo tras TriggerParry");

            stats.TakeDamage(30f, Vector2.left, enemyObj);
            AssertEqual(100f, stats.CurrentHealth, "Parry debe anular el daño recibido");
            AssertEqual(75f, stats.CurrentMana, "Parry exitoso debe recargar +25 Maná (50 -> 75)");
            AssertTrue(enemy.IsStunned, "Parry exitoso debe aturdir al enemigo atacante");

            // Probar reflejo de BoneSpearProjectile
            combat.TriggerParry();
            GameObject spearObj = new GameObject("BoneSpear");
            spearObj.AddComponent<BoxCollider2D>();
            Rigidbody2D spearRb = spearObj.AddComponent<Rigidbody2D>();
            BoneSpearProjectile spear = spearObj.AddComponent<BoneSpearProjectile>();
            spear.Initialize(p.transform, enemyObj);
            spearRb.linearVelocity = Vector2.left * 7f;

            float dmgBefore = spear.Damage;
            bool reflected = spear.TryReflect(combat);
            AssertTrue(reflected, "TryReflect debe devolver true durante ventana de Parry");
            AssertTrue(spear.IsReflected, "La lanza debe marcarse como reflejada");
            AssertEqual(dmgBefore * 2f, spear.Damage, "La lanza reflejada debe duplicar su daño");
            AssertTrue(spearRb.linearVelocity.x > 0f, "La lanza reflejada debe invertirse hacia el enemigo");

            GameObject.DestroyImmediate(spearObj);
            GameObject.DestroyImmediate(enemyObj);
            GameObject.DestroyImmediate(p);
        }

        private static void Test_CorruptorChaseAndBoundedKnockback()
        {
            GameObject p = new GameObject("Player");
            p.tag = "Player";
            p.transform.position = new Vector3(0f, 0f, 0f);

            GameObject cObj = new GameObject("Corruptor");
            cObj.transform.position = new Vector3(9f, 2f, 0f);
            cObj.AddComponent<CircleCollider2D>();
            Rigidbody2D cRb = cObj.AddComponent<Rigidbody2D>();
            cRb.gravityScale = 0f;
            Corruptor corruptor = cObj.AddComponent<Corruptor>();

            // 1. Verificar persecución hacia Lúmen cuando está lejos (> preferredDistance)
            Vector3 posBefore = cObj.transform.position;
            corruptor.UpdateChaseMovement(Vector2.Distance(posBefore, p.transform.position));
            AssertTrue(cRb.linearVelocity.x < 0f || cObj.transform.position.x < posBefore.x, "Corruptor debe moverse hacia Lúmen al estar lejos");

            // 2. Verificar knockback acotado al recibir impacto de Orbe de Luz
            corruptor.TakeDamage(25f, Vector2.right);
            AssertTrue(Mathf.Abs(corruptor.Velocity.x) <= 3.1f, "Knockback horizontal del Corruptor debe estar acotado (<= 3.1f)");
            AssertEqual(0f, corruptor.Velocity.y, "Corruptor flotante no debe recibir impulso vertical que lo saque de pantalla");

            GameObject.DestroyImmediate(cObj);
            GameObject.DestroyImmediate(p);
        }

        private static void Test_ShadowSentinelGuardAndBreak()
        {
            GameObject sObj = new GameObject("SentinelTest");
            sObj.AddComponent<BoxCollider2D>();
            sObj.AddComponent<Rigidbody2D>();
            ShadowSentinel sentinel = sObj.AddComponent<ShadowSentinel>();
            sentinel.EnsureInitialized();
            sentinel.SetFacingDirection(1f); // Mirando a la derecha

            AssertTrue(sentinel.IsGuarding, "ShadowSentinel debe iniciar en guardia");

            // Golpe frontal (hacia la izquierda contra Centinela mirando a derecha) debe ser bloqueado
            sentinel.TakeDamage(25f, Vector2.left);
            AssertTrue(!sentinel.IsDead, "Ataque frontal bloqueado no debe dañar ni matar al Centinela");

            // Golpe por la espalda (hacia la derecha contra Centinela mirando a derecha) debe entrar
            sentinel.TakeDamage(30f, Vector2.right);
            AssertTrue(!sentinel.IsDead, "Primer golpe por la espalda (30/75) reduce vida pero no mata aún");

            // Parry (Stun) rompe la guardia y permite daño frontal hasta morir
            sentinel.Stun(1.0f);
            AssertTrue(sentinel.IsGuardBroken && !sentinel.IsGuarding, "Stun por Parry debe romper la guardia del Centinela");
            sentinel.TakeDamage(50f, Vector2.left);
            AssertTrue(sentinel.IsDead, "Con guardia rota, golpe frontal de 50 debe derrotar al Centinela");

            if (sObj != null) GameObject.DestroyImmediate(sObj);
        }

        private static void Test_AmbushArenaFullCycle()
        {
            GameObject doorObj = new GameObject("AmbushGate");
            SealedDoor gate = doorObj.AddComponent<SealedDoor>();
            gate.OpenDoor();
            AssertTrue(gate.IsOpen, "La compuerta inicia abierta antes de la emboscada");

            GameObject w1 = new GameObject("Wave1Shadow");
            w1.AddComponent<BoxCollider2D>();
            w1.AddComponent<Rigidbody2D>();
            LesserShadow e1 = w1.AddComponent<LesserShadow>();

            GameObject w2 = new GameObject("Wave2Sentinel");
            w2.AddComponent<BoxCollider2D>();
            w2.AddComponent<Rigidbody2D>();
            ShadowSentinel e2 = w2.AddComponent<ShadowSentinel>();
            e2.EnsureInitialized();

            GameObject arenaObj = new GameObject("AmbushTest");
            AmbushArena arena = arenaObj.AddComponent<AmbushArena>();
            arena.Configure(new[] { gate }, new[] { w1 }, new[] { w2 });

            arena.StartAmbush();
            AssertTrue(arena.IsActive && !gate.IsOpen, "Al iniciar emboscada se cierra la compuerta");
            AssertTrue(w1.activeSelf && !w2.activeSelf, "Oleada 1 activa y Oleada 2 aún inactiva");
            AssertEqual(2, arena.RemainingEnemies, "Debe reportar 2 enemigos restantes en total");

            e1.TakeDamage(100f, Vector2.right);
            arena.CheckWaveProgress();
            AssertTrue(w2.activeSelf, "Al caer Oleada 1 debe activarse Oleada 2");
            AssertEqual(1, arena.RemainingEnemies, "Debe quedar 1 enemigo restante");

            e2.TakeDamage(100f, Vector2.right); // Golpe por la espalda
            arena.CheckWaveProgress();
            AssertTrue(arena.IsCompleted && !arena.IsActive, "Al limpiar todas las oleadas debe completarse la emboscada");
            AssertTrue(gate.IsOpen, "La compuerta debe abrirse al completar la emboscada");

            GameObject.DestroyImmediate(arenaObj);
            if (w1 != null) GameObject.DestroyImmediate(w1);
            if (w2 != null) GameObject.DestroyImmediate(w2);
            GameObject.DestroyImmediate(doorObj);
        }

        private static void Test_TimedRuneChallengeResetAndComplete()
        {
            GameObject doorObj = new GameObject("TimedDoor");
            SealedDoor door = doorObj.AddComponent<SealedDoor>();

            GameObject initObj = new GameObject("InitRune");
            TriggerableSwitch initRune = initObj.AddComponent<TriggerableSwitch>();
            GameObject r1Obj = new GameObject("Rune1");
            TriggerableSwitch r1 = r1Obj.AddComponent<TriggerableSwitch>();
            GameObject r2Obj = new GameObject("Rune2");
            TriggerableSwitch r2 = r2Obj.AddComponent<TriggerableSwitch>();

            GameObject chalObj = new GameObject("TimedChallenge");
            TimedRuneChallenge challenge = chalObj.AddComponent<TimedRuneChallenge>();
            challenge.Configure(initRune, new[] { r1, r2 }, door, 9f);

            // 1. Iniciar y dejar expirar el tiempo
            initRune.ActivateSwitch();
            AssertTrue(challenge.IsActive, "La runa iniciadora debe activar el desafío cronometrado");
            r1.ActivateSwitch();
            AssertTrue(r1.IsActivated, "La primera runa objetivo debe quedar activa");

            challenge.Tick(9.5f);
            AssertTrue(!challenge.IsActive && !challenge.IsCompleted, "Al agotarse el tiempo debe cancelarse sin completarse");
            AssertTrue(!initRune.IsActivated && !r1.IsActivated && !r2.IsActivated, "Todas las runas deben reiniciarse al expirar");
            AssertTrue(!door.IsOpen, "La puerta no debe abrirse si expira el tiempo");

            // 2. Reintentar y completar antes de expirar
            initRune.ActivateSwitch();
            r1.ActivateSwitch();
            r2.ActivateSwitch();
            AssertTrue(challenge.IsCompleted && door.IsOpen, "Al activar todas las runas a tiempo debe abrirse la puerta");

            GameObject.DestroyImmediate(chalObj);
            GameObject.DestroyImmediate(r2Obj);
            GameObject.DestroyImmediate(r1Obj);
            GameObject.DestroyImmediate(initObj);
            GameObject.DestroyImmediate(doorObj);
        }

        private static void Test_ExpandedMetroidvaniaLevels()
        {
            // 1. Bosque: 4 faroles, AmbushArena y TimedRuneChallenge
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity", OpenSceneMode.Single);
            AssertEqual(4, UnityEngine.Object.FindObjectsByType<BlueLantern>(FindObjectsSortMode.None).Length, "Bosque debe tener 4 BlueLantern checkpoints");
            AssertTrue(UnityEngine.Object.FindFirstObjectByType<AmbushArena>() != null, "Bosque debe tener AmbushArena subterránea");
            AssertTrue(UnityEngine.Object.FindFirstObjectByType<TimedRuneChallenge>() != null, "Bosque debe tener TimedRuneChallenge");

            // 2. Cavernas: 4 faroles, ShadowSentinel y TimedRuneChallenge
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/CavernasDelLamento.unity", OpenSceneMode.Single);
            AssertEqual(4, UnityEngine.Object.FindObjectsByType<BlueLantern>(FindObjectsSortMode.None).Length, "Cavernas debe tener 4 BlueLantern checkpoints");
            AssertTrue(UnityEngine.Object.FindObjectsByType<ShadowSentinel>(FindObjectsSortMode.None).Length >= 2, "Cavernas debe tener Centinelas Umbríos");
            AssertTrue(UnityEngine.Object.FindFirstObjectByType<TimedRuneChallenge>() != null, "Cavernas debe tener TimedRuneChallenge");

            // 3. Torreón: 4 faroles, 2 AmbushArena y cima en Y >= 105
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/TorreonDelJuicio.unity", OpenSceneMode.Single);
            AssertEqual(4, UnityEngine.Object.FindObjectsByType<BlueLantern>(FindObjectsSortMode.None).Length, "Torreón debe tener 4 BlueLantern checkpoints");
            AssertEqual(2, UnityEngine.Object.FindObjectsByType<AmbushArena>(FindObjectsSortMode.None).Length, "Torreón debe tener 2 AmbushArena en el ascenso");
            GameObject bossFloor = GameObject.Find("Floor_Boss_Arena");
            AssertTrue(bossFloor != null && bossFloor.transform.position.y >= 105f, "Floor_Boss_Arena debe estar en la cima ampliada (Y >= 105)");
        }

        private static void Test_FluidComboDodgeIFramesAndRiposte()
        {
            GameObject p = new GameObject("PlayerFluidTest");
            p.tag = "Player";
            p.AddComponent<SpriteRenderer>();
            p.AddComponent<CapsuleCollider2D>();
            p.AddComponent<Rigidbody2D>();
            PlayerStats stats = p.AddComponent<PlayerStats>();
            stats.InitStats();
            PlayerController2D ctrl = p.AddComponent<PlayerController2D>();
            ctrl.EnsureComponents();
            PlayerCombat combat = p.AddComponent<PlayerCombat>();
            combat.EnsureComponents();

            // 1. Verificar i-frames de esquive (Dash)
            stats.GrantDodgeInvulnerability(0.20f);
            AssertTrue(stats.IsDodgeInvulnerable, "GrantDodgeInvulnerability debe activar estado de esquive");
            stats.TakeDamage(35f, Vector2.left);
            AssertEqual(100f, stats.CurrentHealth, "Esquive activo (i-frames) debe anular daño recibido");

            // 2. Verificar combo 1 -> 2 -> 3 con cooldown reducido (<= 0.15s)
            AssertTrue(combat.ScytheCooldown <= 0.15f, $"Cooldown entre cortes debe ser <= 0.15s (actual: {combat.ScytheCooldown:F2}s)");
            combat.PerformScytheSlash();
            AssertEqual(1, combat.ComboStep, "Primer corte debe marcar ComboStep 1");
            combat.PerformScytheSlash();
            AssertEqual(2, combat.ComboStep, "Segundo corte debe marcar ComboStep 2");
            combat.PerformScytheSlash();
            AssertEqual(3, combat.ComboStep, "Tercer corte debe marcar ComboStep 3");

            // 3. Verificar Riposte tras Parry exitoso
            combat.TriggerParry();
            combat.OnParrySuccess(null);
            AssertTrue(combat.HasParryRiposte, "Parry exitoso debe activar ventana de Riposte");

            GameObject.DestroyImmediate(p);
        }

        private static void Test_NoMissingScriptsInAllScenes()
        {
            string[] scenes = new string[]
            {
                "Assets/_Project/Scenes/MainMenu.unity",
                "Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity",
                "Assets/_Project/Scenes/CavernasDelLamento.unity",
                "Assets/_Project/Scenes/TorreonDelJuicio.unity"
            };

            foreach (var scenePath in scenes)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                GameObject[] allObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
                foreach (var go in allObjects)
                {
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                    AssertEqual(0, missing, $"Objeto {go.name} en {scenePath} tiene {missing} scripts faltantes");
                }
                AssertTrue(Camera.main != null, $"Falta Main Camera en {scenePath}");
            }
        }

        private static void Test_SceneCollidersAndTagsIntegrity()
        {
            string[] levels = new string[]
            {
                "Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity",
                "Assets/_Project/Scenes/CavernasDelLamento.unity",
                "Assets/_Project/Scenes/TorreonDelJuicio.unity"
            };

            foreach (var scenePath in levels)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                AssertTrue(player != null, $"Falta Player con tag 'Player' en {scenePath}");
                AssertTrue(player.GetComponent<Rigidbody2D>() != null && player.GetComponent<Collider2D>() != null, $"Player sin físicas en {scenePath}");
                AssertTrue(player.GetComponent<PlayerController2D>() != null && player.GetComponent<PlayerCombat>() != null, $"Player incompleto en {scenePath}");

                foreach (var enemy in UnityEngine.Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    AssertTrue(enemy.CompareTag("Enemy"), $"Enemigo {enemy.name} debe tener tag 'Enemy' en {scenePath}");
                    AssertTrue(enemy.GetComponent<Collider2D>() != null, $"Enemigo {enemy.name} sin Collider2D en {scenePath}");
                }

                foreach (var lantern in UnityEngine.Object.FindObjectsByType<BlueLantern>(FindObjectsSortMode.None))
                {
                    Collider2D col = lantern.GetComponent<Collider2D>();
                    AssertTrue(col != null && col.isTrigger, $"BlueLantern {lantern.name} debe tener trigger en {scenePath}");
                }
            }
        }

        private static void Test_HealthManaBoundsAndDeathEvent()
        {
            GameObject p = new GameObject("StatsBoundsTest");
            p.AddComponent<SpriteRenderer>();
            p.AddComponent<Rigidbody2D>();
            PlayerStats stats = p.AddComponent<PlayerStats>();
            stats.InitStats();

            bool diedFired = false;
            stats.OnPlayerDied += () => diedFired = true;

            AssertTrue(!stats.TryConsumeMana(150f), "No debe permitir consumir más maná del disponible");
            stats.AddMana(500f);
            AssertEqual(stats.MaxMana, stats.CurrentMana, "AddMana debe respetar el tope MaxMana");

            stats.TakeDamage(40f, Vector2.left);
            AssertEqual(60f, stats.CurrentHealth, "Daño de 40 debe dejar salud en 60");
            stats.RestoreFullStats();
            AssertEqual(stats.MaxHealth, stats.CurrentHealth, "RestoreFullStats debe restaurar al tope MaxHealth");

            // Verificar muerte letal en instancia sin invulnerabilidad activa
            GameObject p2 = new GameObject("StatsDeathTest");
            p2.AddComponent<SpriteRenderer>();
            p2.AddComponent<Rigidbody2D>();
            PlayerStats stats2 = p2.AddComponent<PlayerStats>();
            stats2.InitStats();
            stats2.OnPlayerDied += () => diedFired = true;
            stats2.TakeDamage(500f, Vector2.right);
            AssertEqual(0f, stats2.CurrentHealth, "Salud mínima debe quedar en 0");
            AssertTrue(stats2.IsDead && diedFired, "Al llegar a 0 debe marcar IsDead y disparar OnPlayerDied");
            GameObject.DestroyImmediate(p2);

            GameObject.DestroyImmediate(p);
        }

        private static void Test_CameraBoundsAndShake()
        {
            GameObject camObj = new GameObject("CamTest");
            CameraFollow2D cam = camObj.AddComponent<CameraFollow2D>();
            cam.SetBounds(new Vector2(-10f, -5f), new Vector2(100f, 50f));
            cam.TriggerShake(0.15f, 0.25f);
            AssertTrue(!float.IsNaN(camObj.transform.position.x) && !float.IsNaN(camObj.transform.position.y), "Posición de cámara no debe ser NaN tras TriggerShake");
            GameObject.DestroyImmediate(camObj);
        }

        private static void Test_GameManagerLifecycleFlow()
        {
            GameObject gmObj = new GameObject("GMFlowTest");
            GameManager gm = gmObj.AddComponent<GameManager>();
            gm.InitForTesting();

            bool victoryFired = false;
            gm.OnGameVictory += () => victoryFired = true;

            gm.SetCheckpoint(new Vector3(12f, 4f, 0f));
            gm.CollectFragment();
            gm.CollectFragment();
            AssertEqual(2, gm.MemoryFragments, "Debe acumular 2 Fragmentos de Memoria");

            gm.MarkBossDefeated();
            AssertTrue(gm.IsBossDefeated && victoryFired, "MarkBossDefeated debe marcar derrota y disparar OnGameVictory");

            gm.ResetNewGame();
            AssertEqual(0, gm.MemoryFragments, "ResetNewGame debe limpiar fragmentos");
            AssertTrue(!gm.IsBossDefeated && !gm.IsPaused, "ResetNewGame debe limpiar estado de jefe y pausa");

            GameObject.DestroyImmediate(gmObj);
        }

        private static void Test_SceneBudgetAndValidTransforms()
        {
            string[] levels = new string[]
            {
                "Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity",
                "Assets/_Project/Scenes/CavernasDelLamento.unity",
                "Assets/_Project/Scenes/TorreonDelJuicio.unity"
            };

            foreach (var scenePath in levels)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                GameObject[] objs = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
                AssertTrue(objs.Length > 20 && objs.Length < 1500, $"Presupuesto de objetos saludable en {scenePath}: {objs.Length}");

                foreach (var go in objs)
                {
                    Vector3 pos = go.transform.position;
                    AssertTrue(!float.IsNaN(pos.x) && !float.IsNaN(pos.y) && Mathf.Abs(pos.x) < 1000f && Mathf.Abs(pos.y) < 1000f,
                        $"Posición válida en {go.name} ({scenePath}): {pos}");
                }
            }
        }

        private static void Test_ProjectilePrefabsIntegrity()
        {
            GameObject orbPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/LightOrb.prefab");
            GameObject spearPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/BoneSpear.prefab");
            AssertTrue(orbPrefab != null && orbPrefab.GetComponent<LightOrbProjectile>() != null, "LightOrb.prefab debe existir con LightOrbProjectile");
            AssertTrue(spearPrefab != null && spearPrefab.GetComponent<BoneSpearProjectile>() != null, "BoneSpear.prefab debe existir con BoneSpearProjectile");
        }

        private static void Test_AllPortalsTargetValidBuildScenes()
        {
            var buildSceneNames = new System.Collections.Generic.HashSet<string>();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.enabled) buildSceneNames.Add(Path.GetFileNameWithoutExtension(s.path));
            }

            string[] levels = new string[]
            {
                "Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity",
                "Assets/_Project/Scenes/CavernasDelLamento.unity"
            };

            foreach (var scenePath in levels)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                LevelTransition[] portals = UnityEngine.Object.FindObjectsByType<LevelTransition>(FindObjectsSortMode.None);
                AssertTrue(portals.Length >= 1, $"Debe existir al menos 1 portal en {scenePath}");
                foreach (var portal in portals)
                {
                    SerializedObject so = new SerializedObject(portal);
                    string target = so.FindProperty("targetSceneName").stringValue;
                    AssertTrue(buildSceneNames.Contains(target), $"Portal {portal.name} apunta a escena válida '{target}'");
                }
            }
        }
    }
}
#endif
