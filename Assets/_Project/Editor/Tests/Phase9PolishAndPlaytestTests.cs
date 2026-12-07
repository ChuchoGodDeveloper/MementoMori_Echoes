#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using MementoMori.Combat;
using MementoMori.Core;
using MementoMori.Echoes;
using MementoMori.EditorTools;
using MementoMori.Enemies;
using MementoMori.Environment;
using MementoMori.Narrative;
using MementoMori.Persistence;
using MementoMori.Player;
using MementoMori.UI;
using MementoMori.World;

namespace MementoMori.Testing
{
    [TestFixture]
    public class Phase9PolishAndPlaytestTests
    {
        private static readonly string[] PlayableScenes =
        {
            WorldPopulationBuilder.SceneForest,
            WorldPopulationBuilder.SceneCaverns,
            WorldPopulationBuilder.SceneTower
        };

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            WorldPopulationBuilder.PopulateAllScenes();
        }

        [TearDown]
        public void TearDown()
        {
            EnemyBase.HighContrastTelegraphs = false;
        }

        [Test]
        public void CameraFollow2D_ScreenShakeMultiplierZero_DisablesShake()
        {
            GameObject go = new GameObject("TestCam");
            try
            {
                CameraFollow2D cam = go.AddComponent<CameraFollow2D>();
                cam.ScreenShakeMultiplier = 0f;
                cam.TriggerShake(0.25f, 0.5f);
                cam.TriggerDirectionalShake(0.25f, 0.5f, Vector2.right);

                Assert.AreEqual(0f, cam.ActiveShakeTimer);
                Assert.AreEqual(0f, cam.ActiveShakeMagnitude);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CameraFollow2D_BindAccessibility_ScalesShakeByIntensity()
        {
            GameObject go = new GameObject("TestCam");
            try
            {
                CameraFollow2D cam = go.AddComponent<CameraFollow2D>();
                var settings = new AccessibilitySettings { ScreenShakeIntensity = 1.5f };
                cam.BindAccessibility(settings);
                cam.TriggerShake(0.2f, 0.4f);

                Assert.AreEqual(0.2f, cam.ActiveShakeTimer, 0.001f);
                Assert.AreEqual(0.6f, cam.ActiveShakeMagnitude, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void EnemyBase_HighContrastTelegraphs_AmplifiesScaleAndColor()
        {
            GameObject go = new GameObject("TestEnemy");
            try
            {
                go.AddComponent<BoxCollider2D>();
                go.AddComponent<Rigidbody2D>();
                go.AddComponent<SpriteRenderer>();
                ShadowSentinel enemy = go.AddComponent<ShadowSentinel>();

                EnemyBase.HighContrastTelegraphs = false;
                float normalScale = enemy.GetTelegraphScaleMultiplier();
                Color normalColor = enemy.GetTelegraphColor();

                EnemyBase.HighContrastTelegraphs = true;
                float hcScale = enemy.GetTelegraphScaleMultiplier();
                Color hcColor = enemy.GetTelegraphColor();
                enemy.ApplyTelegraphVisual(true);

                Assert.Greater(hcScale, normalScale);
                Assert.AreNotEqual(normalColor, hcColor);
                Assert.AreEqual(hcColor, enemy.GetComponent<SpriteRenderer>().color);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CombatFeedbackCoordinator_HandlesAllEventsSafelyWithoutManagers()
        {
            GameObject root = new GameObject("TestFeedbackRoot");
            try
            {
                PlayerStats stats = root.AddComponent<PlayerStats>();
                stats.InitStats();
                PostureSystem posture = stats.Posture ?? root.AddComponent<PostureSystem>();
                PlayerCombat combat = root.AddComponent<PlayerCombat>();
                PauseSettingsUIController settings = root.AddComponent<PauseSettingsUIController>();
                CombatFeedbackCoordinator coordinator = root.AddComponent<CombatFeedbackCoordinator>();

                coordinator.Bind(stats, combat, settings);
                int before = coordinator.FeedbackEventsTriggered;

                coordinator.TriggerGuardBreakHitstop(CombatFeedbackCoordinator.GuardBreakHitstopDuration);
                Assert.AreEqual(before + 1, coordinator.FeedbackEventsTriggered);
                Assert.AreEqual(CombatFeedbackCoordinator.GuardBreakHitstopDuration, coordinator.LastHitstopDuration, 0.0001f);

                settings.SetHighContrastTelegraphs(true);
                Assert.IsTrue(EnemyBase.HighContrastTelegraphs);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void AudioManager_AndVFXManager_NewMethodsAreSafeInEditMode()
        {
            GameObject go = new GameObject("TestManagers");
            try
            {
                AudioManager audio = go.AddComponent<AudioManager>();
                VFXManager vfx = go.AddComponent<VFXManager>();

                Assert.DoesNotThrow(() =>
                {
                    audio.PlayHealStart();
                    audio.PlayHealComplete();
                    audio.PlayHealInterrupt();
                    audio.PlayPostureBreak();
                    audio.PlayMemoryRend();
                    audio.PlayExplosion();

                    vfx.SpawnHealChannelAura(Vector3.zero);
                    vfx.SpawnHealCompleteFlash(Vector3.zero);
                    vfx.SpawnHealInterruptScatter(Vector3.zero);
                    vfx.SpawnPostureBreakSparks(Vector3.zero);
                    vfx.SpawnMemoryRendWave(Vector3.zero, Vector2.right);
                    vfx.SpawnShadowExplosion(Vector3.zero, 2.5f);
                });
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void WispKamikaze_AndShadowBomb_DetonateSafelyWithoutManagers()
        {
            GameObject wispGo = new GameObject("TestWisp");
            GameObject bombGo = new GameObject("TestBomb");
            try
            {
                wispGo.AddComponent<BoxCollider2D>();
                wispGo.AddComponent<Rigidbody2D>();
                WispKamikaze wisp = wispGo.AddComponent<WispKamikaze>();
                wisp.EnsureInitialized();

                bombGo.AddComponent<CircleCollider2D>();
                bombGo.AddComponent<Rigidbody2D>();
                ShadowBombProjectile bomb = bombGo.AddComponent<ShadowBombProjectile>();
                bomb.Initialize(Vector2.right, 15f, 2f, 1f);

                Assert.DoesNotThrow(() => wisp.Detonate());
                Assert.IsTrue(wisp.HasDetonated);

                Assert.DoesNotThrow(() => bomb.Explode());
                Assert.IsTrue(bomb.HasExploded);
            }
            finally
            {
                if (wispGo != null) Object.DestroyImmediate(wispGo);
                if (bombGo != null) Object.DestroyImmediate(bombGo);
            }
        }

        [Test]
        public void RuntimeUiOverlayBuilder_BuildsAllSixPanelsAndIsIdempotent()
        {
            GameObject root = new GameObject("TestUiRoot");
            try
            {
                var hud = root.AddComponent<GameHudController>();
                var lantern = root.AddComponent<LanternEchoMenuController>();
                var map = root.AddComponent<WorldMapUIController>();
                var dialogue = root.AddComponent<DialogueUIController>();
                var pause = root.AddComponent<PauseSettingsUIController>();
                var ending = root.AddComponent<EndingScreenController>();
                var builder = root.AddComponent<RuntimeUiOverlayBuilder>();

                builder.BuildOrBind(hud, lantern, map, dialogue, pause, ending);

                Assert.IsTrue(builder.IsBuilt);
                Assert.IsNotNull(builder.OverlayCanvas);
                Assert.AreEqual(RenderMode.ScreenSpaceOverlay, builder.OverlayCanvas.renderMode);
                Assert.IsNotNull(builder.OverlayCanvas.GetComponent<CanvasScaler>());
                Assert.IsNotNull(builder.OverlayCanvas.GetComponent<GraphicRaycaster>());
                Assert.IsNotNull(builder.HudPanelRoot);
                Assert.IsNotNull(builder.LanternPanelRoot);
                Assert.IsNotNull(builder.MapPanelRoot);
                Assert.IsNotNull(builder.DialoguePanelRoot);
                Assert.IsNotNull(builder.PausePanelRoot);
                Assert.IsNotNull(builder.EndingPanelRoot);

                Canvas firstCanvas = builder.OverlayCanvas;
                builder.BuildOrBind(hud, lantern, map, dialogue, pause, ending);
                Assert.AreSame(firstCanvas, builder.OverlayCanvas);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RuntimeUiOverlayBuilder_PanelVisibilityTracksControllerState()
        {
            GameObject root = new GameObject("TestUiVisibility");
            try
            {
                var hud = root.AddComponent<GameHudController>();
                var lantern = root.AddComponent<LanternEchoMenuController>();
                var map = root.AddComponent<WorldMapUIController>();
                var dialogue = root.AddComponent<DialogueUIController>();
                var pause = root.AddComponent<PauseSettingsUIController>();
                var ending = root.AddComponent<EndingScreenController>();
                var builder = root.AddComponent<RuntimeUiOverlayBuilder>();

                builder.BuildOrBind(hud, lantern, map, dialogue, pause, ending);

                map.OpenMap();
                Assert.IsTrue(builder.MapPanelRoot.activeSelf);
                map.CloseMap();
                Assert.IsFalse(builder.MapPanelRoot.activeSelf);

                pause.OpenSettings();
                Assert.IsTrue(builder.PausePanelRoot.activeSelf);
                pause.CloseSettings();
                Assert.IsFalse(builder.PausePanelRoot.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RuntimeUiOverlayBuilder_PauseButtons_SwitchControlProfileAndAccessibility()
        {
            GameObject root = new GameObject("TestPauseButtons");
            try
            {
                var reader = root.AddComponent<PlayerInputReader>();
                var hud = root.AddComponent<GameHudController>();
                var lantern = root.AddComponent<LanternEchoMenuController>();
                var map = root.AddComponent<WorldMapUIController>();
                var dialogue = root.AddComponent<DialogueUIController>();
                var pause = root.AddComponent<PauseSettingsUIController>();
                var ending = root.AddComponent<EndingScreenController>();
                var builder = root.AddComponent<RuntimeUiOverlayBuilder>();

                pause.BindInputReader(reader);
                builder.BuildOrBind(hud, lantern, map, dialogue, pause, ending);

                Button btn2H = builder.PausePanelRoot.transform.Find("Btn_2H").GetComponent<Button>();
                Button btnPad = builder.PausePanelRoot.transform.Find("Btn_Pad").GetComponent<Button>();
                Button btnContrast = builder.PausePanelRoot.transform.Find("Btn_Contrast").GetComponent<Button>();
                Button btnShake = builder.PausePanelRoot.transform.Find("Btn_Shake").GetComponent<Button>();

                btn2H.onClick.Invoke();
                Assert.AreEqual(ControlProfile.TwoHandedKeyboard, reader.ActiveProfile);

                btnPad.onClick.Invoke();
                Assert.AreEqual(ControlProfile.Gamepad, reader.ActiveProfile);

                bool prevContrast = pause.Accessibility.HighContrastTelegraphs;
                btnContrast.onClick.Invoke();
                Assert.AreEqual(!prevContrast, pause.Accessibility.HighContrastTelegraphs);

                btnShake.onClick.Invoke();
                Assert.AreEqual(0f, pause.Accessibility.ScreenShakeIntensity, 0.01f);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_Bootstrapper_WiresUiOverlayBuilderAndFeedbackCoordinator(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameplaySceneBootstrapper bootstrapper = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            Assert.IsNotNull(bootstrapper);
            bootstrapper.EnsureInitialized();

            Assert.IsNotNull(bootstrapper.UiOverlayBuilder, $"{scenePath}: UiOverlayBuilder not wired.");
            Assert.IsTrue(bootstrapper.UiOverlayBuilder.IsBuilt, $"{scenePath}: UiOverlayBuilder not built.");
            Assert.IsNotNull(bootstrapper.FeedbackCoordinator, $"{scenePath}: FeedbackCoordinator not wired.");
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_SpawnPoints_DoNotOverlapHazardsOrSolidGround(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            SceneSpawnPoint[] spawns = Object.FindObjectsByType<SceneSpawnPoint>(FindObjectsInactive.Include);
            ToxicMist[] mists = Object.FindObjectsByType<ToxicMist>(FindObjectsInactive.Include);
            SpikeTrap[] spikes = Object.FindObjectsByType<SpikeTrap>(FindObjectsInactive.Include);

            foreach (SceneSpawnPoint spawn in spawns)
            {
                Vector2 pos = spawn.transform.position;
                foreach (ToxicMist mist in mists)
                {
                    Collider2D col = mist.GetComponent<Collider2D>();
                    if (col != null)
                    {
                        Assert.IsFalse(col.bounds.Contains(pos), $"{scenePath}: Spawn {spawn.name} overlaps {mist.name}.");
                    }
                }

                foreach (SpikeTrap spike in spikes)
                {
                    Collider2D col = spike.GetComponent<Collider2D>();
                    if (col != null)
                    {
                        Assert.IsFalse(col.bounds.Contains(pos), $"{scenePath}: Spawn {spawn.name} overlaps {spike.name}.");
                    }
                }
            }
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_ExpansionRelics_HaveFloorBelowAndAvoidHazards(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameObject expansion = GameObject.Find(WorldPopulationBuilder.ExpansionRootName);
            Assert.IsNotNull(expansion);

            RelicPickup[] relics = expansion.GetComponentsInChildren<RelicPickup>(true);
            ToxicMist[] mists = Object.FindObjectsByType<ToxicMist>(FindObjectsInactive.Include);
            Collider2D[] allColliders = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include);

            foreach (RelicPickup relic in relics)
            {
                Vector2 pos = relic.transform.position;
                foreach (ToxicMist mist in mists)
                {
                    Collider2D mistCol = mist.GetComponent<Collider2D>();
                    if (mistCol != null)
                    {
                        Assert.IsFalse(mistCol.bounds.Contains(pos), $"{scenePath}: Relic {relic.name} inside ToxicMist.");
                    }
                }

                bool hasReachableFloor = false;
                foreach (Collider2D col in allColliders)
                {
                    if (col == null || col.isTrigger) continue;
                    if (col.GetComponent<EnemyBase>() != null || col.GetComponent<PlayerController2D>() != null) continue;
                    Bounds b = col.bounds;
                    if (pos.x >= b.min.x - 1.5f && pos.x <= b.max.x + 1.5f && b.max.y <= pos.y + 0.5f && (pos.y - b.max.y) <= 5.5f)
                    {
                        hasReachableFloor = true;
                        break;
                    }
                }

                Assert.IsTrue(hasReachableFloor, $"{scenePath}: Relic {relic.name} at {pos} has no reachable solid floor within 5.5u below.");
            }
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_ExpansionGroundedEnemies_HaveFloorBelow(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameObject expansion = GameObject.Find(WorldPopulationBuilder.ExpansionRootName);
            Assert.IsNotNull(expansion);

            EnemyBase[] enemies = expansion.GetComponentsInChildren<EnemyBase>(true);
            Collider2D[] allColliders = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include);

            foreach (EnemyBase enemy in enemies)
            {
                Rigidbody2D rb = enemy.GetComponent<Rigidbody2D>();
                if (rb != null && rb.gravityScale <= 0.01f) continue; // flying enemy

                Vector2 pos = enemy.transform.position;
                bool hasFloor = false;
                foreach (Collider2D col in allColliders)
                {
                    if (col == null || col.isTrigger) continue;
                    if (col.GetComponent<EnemyBase>() != null || col.GetComponent<PlayerController2D>() != null) continue;
                    Bounds b = col.bounds;
                    if (pos.x >= b.min.x - 1.5f && pos.x <= b.max.x + 1.5f && b.max.y <= pos.y + 0.5f && (pos.y - b.max.y) <= 4.5f)
                    {
                        hasFloor = true;
                        break;
                    }
                }

                Assert.IsTrue(hasFloor, $"{scenePath}: Grounded enemy {enemy.name} at {pos} has no floor within 4.5u below.");
            }
        }

        [Test]
        public void EndToEndPlaytest_ProgressionEchoesMapDialogueAndSaveReload()
        {
            GameObject root = new GameObject("TestPlaytestFlow");
            try
            {
                var state = new ProgressionState();
                state.UnlockAbility(AbilityId.Dash);
                state.UnlockAbility(AbilityId.LightOrb);
                state.UnlockAbility(AbilityId.DoubleJump);
                state.UnlockAbility(AbilityId.MemoryRend);
                state.UnlockEcho(EchoCatalog.BleedingCrystalId);
                state.CollectFragment("frag_playtest_1");

                var loadout = root.AddComponent<EchoLoadoutController>();
                loadout.Initialize(state, EchoCatalog.GetById);

                var lanternGo = new GameObject("PlaytestLantern");
                lanternGo.transform.SetParent(root.transform, false);
                lanternGo.AddComponent<BoxCollider2D>().isTrigger = true;
                var lantern = lanternGo.AddComponent<BlueLantern>();

                var lanternMenu = root.AddComponent<LanternEchoMenuController>();
                lanternMenu.BindLantern(lantern, state, loadout);
                Assert.IsTrue(state.EquipEcho(EchoCatalog.BleedingCrystalId));
                lanternMenu.Refresh();
                Assert.AreEqual(1, state.EquippedEchoIds.Count);

                var registry = WorldMapRegistry.CreateDefault();
                var mapUi = root.AddComponent<WorldMapUIController>();
                mapUi.Initialize(registry, state);
                foreach (RoomMetadata room in registry.AllRooms)
                {
                    state.MarkRoomVisited(room.RoomId);
                }
                mapUi.Refresh();
                Assert.Greater(mapUi.DiscoveryPercentage, 0f);

                var dialogueUi = root.AddComponent<DialogueUIController>();
                Assert.IsTrue(dialogueUi.StartDialogue(GuardianDialogueFactory.CreateGuardianTree(), state));
                dialogueUi.CloseDialogue();

                state.MarkBossDefeated(EndingResolver.PrimevalEchoBossId);
                state.MarkBossDefeated(EndingResolver.GreaterShadowBossId);

                var endingUi = root.AddComponent<EndingScreenController>();
                Assert.IsTrue(endingUi.ShowEnding(state, registry));
                Assert.AreEqual(EndingId.Ending3_EchoTranscended, endingUi.ResolvedEnding.Ending);

                SaveData saveData = state.ToSaveData();
                string json = SaveSerializer.Serialize(saveData);
                Assert.IsTrue(SaveSerializer.TryDeserialize(json, out SaveData reloaded, out _));
                var restoredState = new ProgressionState();
                restoredState.LoadFrom(reloaded);

                Assert.IsTrue(restoredState.HasAbility(AbilityId.MemoryRend));
                Assert.IsTrue(restoredState.IsBossDefeated(EndingResolver.GreaterShadowBossId));
                Assert.IsTrue(restoredState.EquippedEchoIds.Contains(EchoCatalog.BleedingCrystalId));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_ExpansionSpawnPoints_HaveValidIds(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameObject expansion = GameObject.Find(WorldPopulationBuilder.ExpansionRootName);
            Assert.IsNotNull(expansion);
            SceneSpawnPoint[] spawns = expansion.GetComponentsInChildren<SceneSpawnPoint>(true);
            Assert.GreaterOrEqual(spawns.Length, 2);
            foreach (SceneSpawnPoint spawn in spawns)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(spawn.SpawnPointId), $"{scenePath}: Empty SpawnPointId on {spawn.name}");
            }
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_ExpansionEnemies_DoNotOverlapToxicMist(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameObject expansion = GameObject.Find(WorldPopulationBuilder.ExpansionRootName);
            Assert.IsNotNull(expansion);
            EnemyBase[] enemies = expansion.GetComponentsInChildren<EnemyBase>(true);
            ToxicMist[] mists = Object.FindObjectsByType<ToxicMist>(FindObjectsInactive.Include);
            foreach (EnemyBase enemy in enemies)
            {
                Vector2 pos = enemy.transform.position;
                foreach (ToxicMist mist in mists)
                {
                    Collider2D col = mist.GetComponent<Collider2D>();
                    if (col != null)
                    {
                        Assert.IsFalse(col.bounds.Contains(pos), $"{scenePath}: Enemy {enemy.name} overlaps {mist.name}.");
                    }
                }
            }
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_UiOverlay_HasInteractiveButtonsInPanels(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameplaySceneBootstrapper bootstrapper = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            Assert.IsNotNull(bootstrapper);
            bootstrapper.EnsureInitialized();

            var ui = bootstrapper.UiOverlayBuilder;
            Assert.GreaterOrEqual(ui.LanternPanelRoot.GetComponentsInChildren<Button>(true).Length, 3);
            Assert.GreaterOrEqual(ui.MapPanelRoot.GetComponentsInChildren<Button>(true).Length, 5);
            Assert.GreaterOrEqual(ui.DialoguePanelRoot.GetComponentsInChildren<Button>(true).Length, 3);
            Assert.GreaterOrEqual(ui.PausePanelRoot.GetComponentsInChildren<Button>(true).Length, 5);
            Assert.GreaterOrEqual(ui.EndingPanelRoot.GetComponentsInChildren<Button>(true).Length, 2);
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_LanternMenu_BindsToSceneLantern(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameplaySceneBootstrapper bootstrapper = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            Assert.IsNotNull(bootstrapper);
            bootstrapper.EnsureInitialized();

            Assert.IsNotNull(bootstrapper.LanternMenuController);
            Assert.GreaterOrEqual(bootstrapper.LanternMenuController.MaxSlots, 3);
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_DialogueController_SyncsTextSpeedFromAccessibility(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameplaySceneBootstrapper bootstrapper = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            Assert.IsNotNull(bootstrapper);
            bootstrapper.EnsureInitialized();

            Assert.AreEqual(
                bootstrapper.PauseSettingsController.Accessibility.TextSpeedMultiplier,
                bootstrapper.DialogueController.TextSpeedMultiplier,
                0.001f);
        }

        [Test]
        public void RuntimeUiOverlayBuilder_MapFilterButtons_FilterByBiome()
        {
            GameObject root = new GameObject("TestMapButtons");
            try
            {
                var hud = root.AddComponent<GameHudController>();
                var lantern = root.AddComponent<LanternEchoMenuController>();
                var map = root.AddComponent<WorldMapUIController>();
                var dialogue = root.AddComponent<DialogueUIController>();
                var pause = root.AddComponent<PauseSettingsUIController>();
                var ending = root.AddComponent<EndingScreenController>();
                var builder = root.AddComponent<RuntimeUiOverlayBuilder>();

                map.Initialize(WorldMapRegistry.CreateDefault(), new ProgressionState());
                builder.BuildOrBind(hud, lantern, map, dialogue, pause, ending);

                builder.MapPanelRoot.transform.Find("Btn_Forest").GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual(BiomeFilter.BosqueDelOlvido, map.ActiveFilter);

                builder.MapPanelRoot.transform.Find("Btn_Caverns").GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual(BiomeFilter.CavernasDelLamento, map.ActiveFilter);

                builder.MapPanelRoot.transform.Find("Btn_Tower").GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual(BiomeFilter.TorreonDelJuicio, map.ActiveFilter);

                builder.MapPanelRoot.transform.Find("Btn_All").GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual(BiomeFilter.All, map.ActiveFilter);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RuntimeUiOverlayBuilder_DialogueButtons_AdvanceAndClose()
        {
            GameObject root = new GameObject("TestDialogueButtons");
            try
            {
                var hud = root.AddComponent<GameHudController>();
                var lantern = root.AddComponent<LanternEchoMenuController>();
                var map = root.AddComponent<WorldMapUIController>();
                var dialogue = root.AddComponent<DialogueUIController>();
                var pause = root.AddComponent<PauseSettingsUIController>();
                var ending = root.AddComponent<EndingScreenController>();
                var builder = root.AddComponent<RuntimeUiOverlayBuilder>();

                builder.BuildOrBind(hud, lantern, map, dialogue, pause, ending);
                dialogue.StartDialogue(GuardianDialogueFactory.CreateGuardianTree(), new ProgressionState());
                Assert.IsTrue(dialogue.IsOpen);

                builder.DialoguePanelRoot.transform.Find("Btn_Choice3").GetComponent<Button>().onClick.Invoke();
                Assert.IsFalse(dialogue.IsOpen);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RuntimeUiOverlayBuilder_EndingButtons_ContinueExploringClosesPanel()
        {
            GameObject root = new GameObject("TestEndingButtons");
            try
            {
                var hud = root.AddComponent<GameHudController>();
                var lantern = root.AddComponent<LanternEchoMenuController>();
                var map = root.AddComponent<WorldMapUIController>();
                var dialogue = root.AddComponent<DialogueUIController>();
                var pause = root.AddComponent<PauseSettingsUIController>();
                var ending = root.AddComponent<EndingScreenController>();
                var builder = root.AddComponent<RuntimeUiOverlayBuilder>();

                builder.BuildOrBind(hud, lantern, map, dialogue, pause, ending);
                var state = new ProgressionState();
                state.MarkBossDefeated(EndingResolver.GreaterShadowBossId);
                ending.ShowEnding(state);
                Assert.IsTrue(ending.IsOpen);

                builder.EndingPanelRoot.transform.Find("Btn_Continue").GetComponent<Button>().onClick.Invoke();
                Assert.IsFalse(ending.IsOpen);
                Assert.IsFalse(builder.EndingPanelRoot.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RuntimeUiOverlayBuilder_LanternButtons_ExpandSlotAndClose()
        {
            GameObject root = new GameObject("TestLanternButtons");
            try
            {
                var state = new ProgressionState();
                state.CollectFragment("f1");
                state.CollectFragment("f2");
                state.CollectFragment("f3");

                var loadout = root.AddComponent<EchoLoadoutController>();
                loadout.Initialize(state, EchoCatalog.GetById);

                var lanternGo = new GameObject("L");
                lanternGo.transform.SetParent(root.transform, false);
                lanternGo.AddComponent<BoxCollider2D>().isTrigger = true;
                var blueLantern = lanternGo.AddComponent<BlueLantern>();

                var hud = root.AddComponent<GameHudController>();
                var lantern = root.AddComponent<LanternEchoMenuController>();
                var map = root.AddComponent<WorldMapUIController>();
                var dialogue = root.AddComponent<DialogueUIController>();
                var pause = root.AddComponent<PauseSettingsUIController>();
                var ending = root.AddComponent<EndingScreenController>();
                var builder = root.AddComponent<RuntimeUiOverlayBuilder>();

                lantern.BindLantern(blueLantern, state, loadout);
                builder.BuildOrBind(hud, lantern, map, dialogue, pause, ending);

                int beforeSlots = state.MaxEchoSlots;
                builder.LanternPanelRoot.transform.Find("Btn_ExpandSlot").GetComponent<Button>().onClick.Invoke();
                Assert.GreaterOrEqual(state.MaxEchoSlots, beforeSlots);

                builder.LanternPanelRoot.transform.Find("Btn_CloseLantern").GetComponent<Button>().onClick.Invoke();
                Assert.IsFalse(lantern.IsOpen);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void CombatFeedbackCoordinator_HealEvents_TriggerWithoutException()
        {
            GameObject root = new GameObject("TestHealFeedback");
            try
            {
                var stats = root.AddComponent<PlayerStats>();
                stats.InitStats();
                stats.TakeDamage(40f, Vector2.left);
                var combat = root.AddComponent<PlayerCombat>();
                var coordinator = root.AddComponent<CombatFeedbackCoordinator>();
                coordinator.Bind(stats, combat);

                int before = coordinator.FeedbackEventsTriggered;
                Assert.IsTrue(stats.TryStartTacticalHeal(true, false, false));
                Assert.Greater(coordinator.FeedbackEventsTriggered, before);

                stats.InterruptTacticalHeal();
                Assert.Greater(coordinator.FeedbackEventsTriggered, before + 1);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void CombatFeedbackCoordinator_PostureBreakEvent_SetsHitstop()
        {
            GameObject root = new GameObject("TestPostureFeedback");
            try
            {
                var posture = root.AddComponent<PostureSystem>();
                var stats = root.AddComponent<PlayerStats>();
                stats.InitStats();
                var combat = root.AddComponent<PlayerCombat>();
                var coordinator = root.AddComponent<CombatFeedbackCoordinator>();
                coordinator.Bind(stats, combat);

                posture.AddPostureDamage(posture.MaxPosture + 10f);
                Assert.AreEqual(CombatFeedbackCoordinator.GuardBreakHitstopDuration, coordinator.LastHitstopDuration, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void AccessibilitySettings_ClampsValuesWithinBounds()
        {
            var settings = new AccessibilitySettings();
            settings.ScreenShakeIntensity = -5f;
            Assert.AreEqual(0f, settings.ScreenShakeIntensity);

            settings.ScreenShakeIntensity = 10f;
            Assert.AreEqual(1.5f, settings.ScreenShakeIntensity);

            settings.TextSpeedMultiplier = 0.1f;
            Assert.AreEqual(0.5f, settings.TextSpeedMultiplier);

            settings.TextSpeedMultiplier = 5f;
            Assert.AreEqual(2.0f, settings.TextSpeedMultiplier);
        }

        [Test]
        public void EndToEndPlaytest_Ending1_And_Ending2_ResolveCorrectly()
        {
            var state1 = new ProgressionState();
            state1.MarkBossDefeated(EndingResolver.GreaterShadowBossId);
            Assert.AreEqual(EndingId.Ending1_CycleOfOblivion, EndingResolver.Resolve(state1).Ending);

            var state2 = new ProgressionState();
            state2.MarkBossDefeated(EndingResolver.GreaterShadowBossId);
            state2.CollectFragment("f1");
            state2.CollectFragment("f2");
            state2.CollectFragment("f3");
            state2.SetNarrativeFlag(GuardianDialogueFactory.FlagGuardianTruth);
            Assert.AreEqual(EndingId.Ending2_DawnOfMemory, EndingResolver.Resolve(state2).Ending);
        }

        [Test]
        public void RuntimeUiOverlayBuilder_WithLegacyGameHud_UsesCompactModeAndHidesDuplicateBars()
        {
            GameObject root = new GameObject("TestCompactHud");
            try
            {
                root.AddComponent<GameHUD>();
                var hud = root.AddComponent<GameHudController>();
                var lantern = root.AddComponent<LanternEchoMenuController>();
                var map = root.AddComponent<WorldMapUIController>();
                var dialogue = root.AddComponent<DialogueUIController>();
                var pause = root.AddComponent<PauseSettingsUIController>();
                var ending = root.AddComponent<EndingScreenController>();
                var builder = root.AddComponent<RuntimeUiOverlayBuilder>();

                builder.BuildOrBind(hud, lantern, map, dialogue, pause, ending);

                Assert.IsTrue(builder.IsCompactHudMode);
                Assert.IsFalse(builder.HealthBarRoot.activeSelf);
                Assert.IsFalse(builder.ManaBarRoot.activeSelf);
                Assert.LessOrEqual(builder.HudPanelRoot.GetComponent<RectTransform>().anchoredPosition.y, -140f);
                Assert.IsTrue(builder.AbilitiesText.gameObject.activeSelf);
                Assert.IsNotNull(builder.InventoryPanelRoot);
                Assert.IsNotNull(builder.CombatManualPanel);
                Assert.IsNotNull(builder.PauseControlsSection);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RuntimeUiOverlayBuilder_BossBar_HiddenOutOfCombat_AndVisibleInCombat()
        {
            GameObject root = new GameObject("TestBossBarVisibility");
            GameObject bossGo = new GameObject("TestBoss");
            try
            {
                bossGo.AddComponent<BoxCollider2D>();
                bossGo.AddComponent<Rigidbody2D>();
                ThresholdCaptainBoss boss = bossGo.AddComponent<ThresholdCaptainBoss>();

                var hud = root.AddComponent<GameHudController>();
                var lantern = root.AddComponent<LanternEchoMenuController>();
                var map = root.AddComponent<WorldMapUIController>();
                var dialogue = root.AddComponent<DialogueUIController>();
                var pause = root.AddComponent<PauseSettingsUIController>();
                var ending = root.AddComponent<EndingScreenController>();
                var builder = root.AddComponent<RuntimeUiOverlayBuilder>();

                hud.BindBoss(boss);
                builder.BuildOrBind(hud, lantern, map, dialogue, pause, ending);

                Assert.IsTrue(hud.Snapshot.HasActiveBoss);
                Assert.IsFalse(hud.Snapshot.IsBossCombatActive);
                Assert.IsFalse(builder.BossPanelRoot.activeSelf);

                boss.StartEncounter();
                hud.RefreshSnapshot();
                Assert.IsTrue(hud.Snapshot.IsBossCombatActive);
                Assert.IsTrue(builder.BossPanelRoot.activeSelf);

                boss.TakeHit(new DamageContext { Damage = 10000f, BypassesShield = true, IsMemoryRend = true });
                Assert.IsFalse(builder.BossPanelRoot.activeSelf);
            }
            finally
            {
                if (bossGo != null) Object.DestroyImmediate(bossGo);
                Object.DestroyImmediate(root);
            }
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_BossBar_IsHiddenOnSceneInit(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameplaySceneBootstrapper bootstrapper = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            Assert.IsNotNull(bootstrapper);
            bootstrapper.EnsureInitialized();

            Assert.IsNotNull(bootstrapper.UiOverlayBuilder.BossPanelRoot);
            Assert.IsFalse(bootstrapper.UiOverlayBuilder.BossPanelRoot.activeSelf, $"{scenePath}: Boss bar must stay hidden before boss combat.");
        }

        [Test]
        public void PlayerInputReader_SupportsJumpWithWAndUpArrowAndCustomKeyRemap()
        {
            var kb = new CustomKeybindings();
            PlayerInputFrame wFrame = PlayerInputReader.EvaluateCustomKeyboardMouse(
                kb, _ => false, k => k == KeyCode.W, _ => false, 0f, false, false);
            PlayerInputFrame upFrame = PlayerInputReader.EvaluateCustomKeyboardMouse(
                kb, _ => false, k => k == KeyCode.UpArrow, _ => false, 0f, false, false);

            Assert.IsTrue(wFrame.JumpPressed);
            Assert.IsTrue(upFrame.JumpPressed);

            kb.SetKey(KeyAction.Scythe, KeyCode.Z, persist: false);
            PlayerInputFrame customScythe = PlayerInputReader.EvaluateCustomKeyboardMouse(
                kb, _ => false, k => k == KeyCode.Z, _ => false, 0f, false, false);
            Assert.IsTrue(customScythe.ScythePressed);

            kb.ResetToDefault(persist: false);
            Assert.AreEqual(KeyCode.Q, kb.GetKey(KeyAction.Scythe));
        }

        [Test]
        public void PauseSettings_RebindAndRestoreDefaults_UpdatesReaderKeybindings()
        {
            GameObject root = new GameObject("TestRebind");
            try
            {
                var reader = root.AddComponent<PlayerInputReader>();
                var pause = root.AddComponent<PauseSettingsUIController>();
                pause.BindInputReader(reader);

                pause.BeginRebind(KeyAction.Dash);
                Assert.IsTrue(pause.IsListeningForRebind);
                Assert.IsTrue(pause.TryCaptureRebindKey(KeyCode.C));
                Assert.IsFalse(pause.IsListeningForRebind);
                Assert.AreEqual(KeyCode.C, reader.Keybindings.GetKey(KeyAction.Dash));

                pause.RestoreDefaultKeybindings();
                Assert.AreEqual(KeyCode.LeftShift, reader.Keybindings.GetKey(KeyAction.Dash));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ForestScene_InitialCombat_ScytheAndParryUnlocked_AndLockedOrbFiresToast()
        {
            EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneForest, OpenSceneMode.Single);
            GameplaySceneBootstrapper bootstrapper = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            Assert.IsNotNull(bootstrapper);
            bootstrapper.EnsureInitialized();

            PlayerCombat combat = Object.FindAnyObjectByType<PlayerCombat>();
            Assert.IsNotNull(combat);
            Assert.IsTrue(combat.IsAbilityUnlocked(AbilityId.Scythe));
            Assert.IsTrue(combat.IsAbilityUnlocked(AbilityId.Parry));

            bool prevEnforce = combat.EnforceAbilityProgression;
            combat.EnforceAbilityProgression = true;
            try
            {
                GameSaveManager.Instance.State.LoadFrom(SaveData.CreateDefault());
                GameSaveManager.Instance.State.UnlockAbility(AbilityId.Scythe);
                GameSaveManager.Instance.State.UnlockAbility(AbilityId.Parry);

                Assert.IsNull(combat.CastLightOrb());
                Assert.IsFalse(string.IsNullOrEmpty(bootstrapper.UiOverlayBuilder.LastToastMessage));
            }
            finally
            {
                combat.EnforceAbilityProgression = prevEnforce;
            }
        }

        [Test]
        public void NpcGuardian_AutoTriggersDialogueOnce_OnFirstRangeEntry()
        {
            EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneForest, OpenSceneMode.Single);
            GameplaySceneBootstrapper bootstrapper = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            Assert.IsNotNull(bootstrapper);
            bootstrapper.EnsureInitialized();

            NPCGuardian guardian = Object.FindAnyObjectByType<NPCGuardian>();
            Assert.IsNotNull(guardian);

            Assert.IsFalse(guardian.HasAutoTriggeredDialogue);
            guardian.HandlePlayerEnteredRange();
            Assert.IsTrue(guardian.HasAutoTriggeredDialogue);
            Assert.IsTrue(guardian.IsTalking);

            for (int i = 0; i < guardian.TotalDialogueLines + 2 && guardian.IsTalking; i++)
            {
                guardian.TriggerDialogueInput();
            }
            Assert.IsFalse(guardian.IsTalking);

            guardian.HandlePlayerEnteredRange();
            Assert.IsFalse(guardian.IsTalking);
        }

        [Test]
        public void InventoryUIController_OpensAndReflectsAbilitiesEchoesAndProgress()
        {
            GameObject root = new GameObject("TestInventory");
            try
            {
                var state = new ProgressionState();
                state.UnlockAbility(AbilityId.Scythe);
                state.UnlockAbility(AbilityId.Dash);
                state.UnlockEcho(EchoCatalog.BleedingCrystalId);
                state.CollectFragment("inv_frag_1");

                var reader = root.AddComponent<PlayerInputReader>();
                var inv = root.AddComponent<InventoryUIController>();
                inv.Initialize(state, reader, WorldMapRegistry.CreateDefault());

                inv.ToggleInventory();
                Assert.IsTrue(inv.IsOpen);
                StringAssert.Contains("[ACTIVA] Guadaña de Cristal", inv.AbilitiesSummary);
                StringAssert.Contains("[SELLADA] Desgarro de Memoria", inv.AbilitiesSummary);
                StringAssert.Contains("Farol Azul", inv.EchoesSummary);
                StringAssert.Contains("Fragmentos de Memoria: 1", inv.ProgressSummary);

                inv.ToggleInventory();
                Assert.IsFalse(inv.IsOpen);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RuntimeUiOverlayBuilder_ManualPanel_OpensAndClosesCleanly()
        {
            GameObject root = new GameObject("TestManual");
            try
            {
                var hud = root.AddComponent<GameHudController>();
                var lantern = root.AddComponent<LanternEchoMenuController>();
                var map = root.AddComponent<WorldMapUIController>();
                var dialogue = root.AddComponent<DialogueUIController>();
                var pause = root.AddComponent<PauseSettingsUIController>();
                var ending = root.AddComponent<EndingScreenController>();
                var inv = root.AddComponent<InventoryUIController>();
                var builder = root.AddComponent<RuntimeUiOverlayBuilder>();

                builder.BuildOrBind(hud, lantern, map, dialogue, pause, ending, inv);
                Assert.IsFalse(builder.IsManualOpen);
                Assert.IsFalse(builder.CombatManualPanel.activeSelf);

                builder.OpenManual();
                Assert.IsTrue(builder.IsManualOpen);
                Assert.IsTrue(builder.CombatManualPanel.activeSelf);

                builder.CombatManualPanel.transform.Find("Btn_StartManual").GetComponent<Button>().onClick.Invoke();
                Assert.IsFalse(builder.IsManualOpen);
                Assert.IsFalse(builder.CombatManualPanel.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_ToxicMist_HasProceduralSurfaceComponent(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            ToxicMist[] mists = Object.FindObjectsByType<ToxicMist>(FindObjectsInactive.Include);
            foreach (ToxicMist mist in mists)
            {
                AcidPoolVisual acid = mist.GetComponent<AcidPoolVisual>();
                Assert.IsNotNull(acid, $"{scenePath}: {mist.name} missing AcidPoolVisual.");
                SpriteRenderer sr = mist.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(sr);
                Assert.LessOrEqual(sr.sortingOrder, 0, $"{scenePath}: {mist.name} must not render above floors/subsoil.");
            }
        }

        [Test]
        public void BosqueScene_ArtAudit_PrintsBoundsSortingOrderAndZeroLegacySpritesOrGaps()
        {
            EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneForest, OpenSceneMode.Single);
            Physics2D.SyncTransforms();

            PlayerController2D player = Object.FindAnyObjectByType<PlayerController2D>();
            NPCGuardian guardian = Object.FindAnyObjectByType<NPCGuardian>();
            BlueLantern lantern = Object.FindAnyObjectByType<BlueLantern>();
            GameObject barrel = GameObject.Find("Prop_MossyBarrel_Forest");
            GameObject obelisk = GameObject.Find("Prop_RuneObelisk_Forest");
            GameObject relic = GameObject.Find("Relic_Ability_Dash");
            ParallaxBackground[] parallaxes = Object.FindObjectsByType<ParallaxBackground>(FindObjectsInactive.Include);

            Assert.IsNotNull(player);
            Assert.IsNotNull(guardian);
            Assert.IsNotNull(lantern);
            Assert.IsNotNull(barrel);
            Assert.IsNotNull(obelisk);
            Assert.IsNotNull(relic);
            Assert.GreaterOrEqual(parallaxes.Length, 4);

            GameObject[] targets = { player.gameObject, guardian.gameObject, lantern.gameObject, barrel, obelisk, relic };
            foreach (GameObject go in targets)
            {
                SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>();
                Assert.IsNotNull(sr, $"{go.name} missing SpriteRenderer");
                Assert.IsNotNull(sr.sprite, $"{go.name} missing Sprite");
                string path = UnityEditor.AssetDatabase.GetAssetPath(sr.sprite);
                Assert.IsFalse(path.StartsWith("Assets/_Project/Sprites/"), $"{go.name} still uses legacy sprite: {path}");
                Debug.Log($"[BosqueArtAudit] {go.name}: sprite={sr.sprite.name}, pos.y={go.transform.position.y:F3}, bounds.size={sr.bounds.size}, sortingOrder={sr.sortingOrder}");
            }

            foreach (Animator anim in player.GetComponentsInChildren<Animator>(true))
            {
                Assert.IsFalse(anim.enabled, "Player Animator must be disabled so it does not overwrite Lumen_01.");
            }

            SpriteRenderer barrelSr = barrel.GetComponent<SpriteRenderer>();
            SpriteRenderer playerSr = player.GetComponentInChildren<SpriteRenderer>();
            Assert.Less(barrelSr.bounds.size.y, playerSr.bounds.size.y, "MossyBarrel must be shorter than Lumen.");

            GameObject[] groundedProps = { lantern.gameObject, barrel, obelisk, relic };
            Collider2D[] allCols = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude);
            foreach (GameObject prop in groundedProps)
            {
                SpriteRenderer sr = prop.GetComponent<SpriteRenderer>();
                Assert.Greater(sr.sortingOrder, 0, $"{prop.name} must render above Ground (sortingOrder > 0).");
                float x = prop.transform.position.x;
                float bestFloorY = float.NegativeInfinity;
                foreach (Collider2D col in allCols)
                {
                    if (col.isTrigger || col.GetComponent<EnemyBase>() != null || col.GetComponent<PlayerController2D>() != null) continue;
                    if (col.gameObject == prop) continue;
                    Bounds b = col.bounds;
                    if (x >= b.min.x - 0.25f && x <= b.max.x + 0.25f && b.max.y <= prop.transform.position.y + 0.5f && b.max.y > bestFloorY)
                    {
                        bestFloorY = b.max.y;
                    }
                }
                Assert.IsFalse(float.IsNegativeInfinity(bestFloorY), $"{prop.name} has no floor below!");
                Assert.LessOrEqual(Mathf.Abs(prop.transform.position.y - bestFloorY), 0.02f, $"{prop.name} pivot gap: pos.y={prop.transform.position.y}, floorY={bestFloorY}");
                Debug.Log($"[BosqueArtAudit] Grounded {prop.name}: transform.position.y={prop.transform.position.y:F3}, floorY={bestFloorY:F3}, sortingOrder={sr.sortingOrder}");
            }

            bool foundNewGround = false;
            foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
            {
                if (sr.sprite == null) continue;
                if (sr.gameObject.name.IndexOf("Wall", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Assert.IsFalse(sr.sprite.name.StartsWith("ForestGroundTile"), $"Vertical wall {sr.gameObject.name} must not use ForestGroundTile moss grass.");
                    Assert.AreEqual(0, sr.sortingOrder, $"Wall {sr.gameObject.name} sortingOrder must be 0.");
                }
                if (sr.sprite.name.StartsWith("ForestGroundTile"))
                {
                    foundNewGround = true;
                    Assert.AreEqual(0, sr.sortingOrder, $"Ground {sr.gameObject.name} sortingOrder must be 0.");
                    Debug.Log($"[BosqueArtAudit] Ground={sr.gameObject.name}: sprite={sr.sprite.name}, pos.y={sr.transform.position.y:F3}, sortingOrder={sr.sortingOrder}");
                }
            }
            Assert.IsTrue(foundNewGround, "No ForestGroundTile ground sprite found in Bosque.");

            foreach (ParallaxBackground pb in parallaxes)
            {
                SpriteRenderer sr = pb.GetComponent<SpriteRenderer>();
                string path = UnityEditor.AssetDatabase.GetAssetPath(sr.sprite);
                Assert.IsFalse(path.StartsWith("Assets/_Project/Sprites/"), $"Legacy parallax remaining: {pb.name}");
                Debug.Log($"[BosqueArtAudit] {pb.name}: sprite={sr.sprite.name}, bounds.size={sr.bounds.size}, bounds.min.y={sr.bounds.min.y:F3}, sortingOrder={sr.sortingOrder}");
            }
        }

        [Test]
        public void BosqueScene_NoInvisibleBlockingWall_OnIntroWalkableRoute()
        {
            EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneForest, OpenSceneMode.Single);

            SealedDoor subExit = GameObject.Find("SealedDoor_Forest_SubExit")?.GetComponent<SealedDoor>();
            Assert.IsNotNull(subExit, "SealedDoor_Forest_SubExit missing in Bosque.");
            Assert.Greater(subExit.transform.position.x, 150f, $"SealedDoor_Forest_SubExit must not block intro route (pos={subExit.transform.position}).");

            Collider2D[] allCols = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude);
            foreach (Collider2D col in allCols)
            {
                if (col == null || col.isTrigger) continue;
                if (col.GetComponent<PlayerController2D>() != null || col.GetComponent<EnemyBase>() != null) continue;

                // Intro floor spans roughly x = -20..11; no vertical solid blocker should stand on it
                Vector3 p = col.transform.position;
                if (p.x >= -20f && p.x <= 11f && p.y >= -0.4f && p.y <= 3.0f && col.bounds.size.y > 0.8f)
                {
                    Assert.Fail($"Unexpected solid blocking collider on intro walkable route: {col.gameObject.name} at {p}, size={col.bounds.size}");
                }
            }
        }

        [Test]
        public void DialogueUIController_SinglePanel_ShowsRealChoicesAndContinueHint()
        {
            GameObject root = new GameObject("TestUnifiedDialogue");
            try
            {
                var hud = root.AddComponent<GameHudController>();
                var lantern = root.AddComponent<LanternEchoMenuController>();
                var map = root.AddComponent<WorldMapUIController>();
                var dialogue = root.AddComponent<DialogueUIController>();
                var pause = root.AddComponent<PauseSettingsUIController>();
                var ending = root.AddComponent<EndingScreenController>();
                var builder = root.AddComponent<RuntimeUiOverlayBuilder>();

                builder.BuildOrBind(hud, lantern, map, dialogue, pause, ending);

                var tree = new MementoMori.Narrative.DialogueTree();
                tree.AddNode(new MementoMori.Narrative.DialogueNode
                {
                    NodeId = "root",
                    Speaker = "El Guardián",
                    Line = "Bienvenido al claro.",
                    Choices =
                    {
                        new MementoMori.Narrative.DialogueChoice { Text = "Preguntar por las runas", NextNodeId = "leaf" },
                        new MementoMori.Narrative.DialogueChoice { Text = "Despedirse", NextNodeId = null }
                    }
                });
                tree.AddNode(new MementoMori.Narrative.DialogueNode
                {
                    NodeId = "leaf",
                    Speaker = "El Guardián",
                    Line = "Las runas responden al Orbe de Luz."
                });

                Assert.IsTrue(dialogue.StartDialogue(tree, new ProgressionState()));
                Assert.IsTrue(DialogueUIController.IsAnyDialogueOpen);

                Text btn1Text = builder.DialoguePanelRoot.transform.Find("Btn_Choice1").GetComponentInChildren<Text>(true);
                Text btn2Text = builder.DialoguePanelRoot.transform.Find("Btn_Choice2").GetComponentInChildren<Text>(true);
                GameObject btn3Go = builder.DialoguePanelRoot.transform.Find("Btn_Choice3").gameObject;
                GameObject continueHintGo = builder.DialoguePanelRoot.transform.Find("ContinueHint").gameObject;

                Assert.IsTrue(btn1Text.text.Contains("Preguntar por las runas"));
                Assert.IsTrue(btn2Text.text.Contains("Despedirse"));
                Assert.IsFalse(btn1Text.text.Contains("Opción 1"));
                Assert.IsFalse(btn3Go.activeSelf, "Unused choice button 3 should be hidden.");
                Assert.IsFalse(continueHintGo.activeSelf, "ContinueHint should be hidden while choices are shown.");

                Assert.IsTrue(dialogue.ChooseOption(0));
                Assert.IsFalse(builder.DialoguePanelRoot.transform.Find("Btn_Choice1").gameObject.activeSelf);
                Assert.IsTrue(continueHintGo.activeSelf);
                Assert.AreEqual("Presiona [F] para continuar", continueHintGo.GetComponent<Text>().text);

                Assert.IsTrue(dialogue.AdvanceOrClose());
                Assert.IsFalse(dialogue.IsOpen);
                Assert.IsFalse(DialogueUIController.IsAnyDialogueOpen);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void PlayerCombat_ScytheSlash_SpawnsVisualAndDamagesInRangeEnemy()
        {
            GameObject playerGo = new GameObject("TestLumenCombat");
            GameObject enemyGo = new GameObject("TestLesserShadow");
            try
            {
                playerGo.transform.position = Vector3.zero;
                playerGo.AddComponent<Rigidbody2D>().gravityScale = 0f;
                playerGo.AddComponent<BoxCollider2D>();
                playerGo.AddComponent<PlayerStats>();
                playerGo.AddComponent<PlayerInputReader>();
                playerGo.AddComponent<PlayerController2D>();
                PlayerCombat combat = playerGo.AddComponent<PlayerCombat>();
                Sprite scytheSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Weapons_Projectiles/CrystalScythe_01.png");
                Assert.IsNotNull(scytheSprite, "CrystalScythe_01.png sprite missing.");
                combat.ConfigureScytheSprites(new[] { scytheSprite });

                enemyGo.transform.position = new Vector3(1.2f, 0f, 0f);
                enemyGo.AddComponent<Rigidbody2D>().gravityScale = 0f;
                enemyGo.AddComponent<BoxCollider2D>().size = new Vector2(1f, 1f);
                LesserShadow enemy = enemyGo.AddComponent<LesserShadow>();
                Physics2D.SyncTransforms();

                float hpBefore = enemy.CurrentHealth;
                bool hit = combat.PerformScytheSlash();

                Assert.IsTrue(hit, "PerformScytheSlash should hit enemy in melee range.");
                Assert.Less(enemy.CurrentHealth, hpBefore, "Enemy HP must decrease after scythe hit.");
                Assert.IsNotNull(combat.LastScytheVisualSpawned, "Scythe visual GameObject must spawn on slash.");
                Assert.IsNotNull(combat.LastScytheVisualSpawned.GetComponent<SpriteRenderer>()?.sprite);

                if (combat.LastScytheVisualSpawned != null)
                {
                    Object.DestroyImmediate(combat.LastScytheVisualSpawned);
                }
            }
            finally
            {
                Object.DestroyImmediate(enemyGo);
                Object.DestroyImmediate(playerGo);
            }
        }

        [Test]
        public void VisualPolish_GroundTilesHaveNoPadding_SubsoilAndProceduralAnimatorWired()
        {
            string[] tilePaths =
            {
                "Assets/Art/Sprites/Tiles_Platforms/ForestGroundTile_01.png",
                "Assets/Art/Sprites/Tiles_Platforms/ForestGroundTile_02.png",
                "Assets/Art/Sprites/Tiles_Platforms/ObsidianWall_01.png"
            };
            foreach (string path in tilePaths)
            {
                Texture2D tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.IsNotNull(tex, $"Missing tile texture: {path}");
                Sprite sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.IsNotNull(sp, $"Missing tile sprite: {path}");
                Assert.AreEqual(tex.width, Mathf.RoundToInt(sp.rect.width), $"{path} width mismatch");
                Assert.AreEqual(tex.height, Mathf.RoundToInt(sp.rect.height), $"{path} height mismatch");
            }

            EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneForest, OpenSceneMode.Single);
            PlayerController2D player = Object.FindAnyObjectByType<PlayerController2D>();
            Assert.IsNotNull(player);
            ProceduralSpriteAnimator playerAnim = player.GetComponent<ProceduralSpriteAnimator>();
            Assert.IsNotNull(playerAnim, "Lumen must have ProceduralSpriteAnimator.");

            GameObject subsoil = GameObject.Find("Subsoil_Floor_Awakening");
            Assert.IsNotNull(subsoil, "Subsoil_Floor_Awakening must exist under Floor_Awakening.");
            SpriteRenderer subSr = subsoil.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(subSr);
            Assert.AreEqual(-1, subSr.sortingOrder);

            Sprite before = player.GetComponentInChildren<SpriteRenderer>().sprite;
            playerAnim.TriggerAttackLunge(1);
            playerAnim.TriggerDamageFlash();
            playerAnim.TriggerJumpStretch();
            playerAnim.TriggerLandSquash();
            Assert.AreSame(before, player.GetComponentInChildren<SpriteRenderer>().sprite, "ProceduralSpriteAnimator must never overwrite SpriteRenderer.sprite.");
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScenes_AllSolidColliders_HaveVisibleSpriteAndAlignedBounds(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Physics2D.SyncTransforms();

            Collider2D[] allCols = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude);
            foreach (Collider2D col in allCols)
            {
                if (col == null || !col.enabled || col.isTrigger) continue;
                GameObject go = col.gameObject;
                if (go.GetComponent<PlayerController2D>() != null || go.GetComponent<EnemyBase>() != null) continue;
                if (go.name == "Wall_Left" || go.name == "Wall_Right" || go.name.StartsWith("Ceiling", System.StringComparison.OrdinalIgnoreCase)) continue;

                SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(sr, $"{scenePath}: Solid collider {go.name} has no SpriteRenderer.");
                Assert.IsTrue(sr.enabled && sr.sprite != null && sr.color.a > 0.05f, $"{scenePath}: Solid collider {go.name} has no visible sprite.");
                Assert.LessOrEqual(col.bounds.max.y, sr.bounds.max.y + 0.15f,
                    $"{scenePath}: Solid collider {go.name} protrudes above its sprite (col.max.y={col.bounds.max.y:F2} > sr.max.y={sr.bounds.max.y:F2}).");
            }
        }

        [Test]
        public void PlayerInputReader_DrivesControllerJumpWithWAndUpArrow_AndCombatScytheWithQ()
        {
            GameObject floorGo = new GameObject("TestFloor");
            GameObject playerGo = new GameObject("TestLumenInputFlow");
            GameObject enemyGo = new GameObject("TestEnemyInputFlow");
            try
            {
                int groundLayer = LayerMask.NameToLayer("Ground");
                if (groundLayer >= 0) floorGo.layer = groundLayer;
                floorGo.transform.position = new Vector3(0f, -1f, 0f);
                floorGo.AddComponent<BoxCollider2D>().size = new Vector2(12f, 1f);

                playerGo.transform.position = new Vector3(0f, 0.1f, 0f);
                Rigidbody2D rb = playerGo.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                playerGo.AddComponent<BoxCollider2D>().size = new Vector2(0.7f, 1.0f);
                playerGo.AddComponent<PlayerStats>();
                PlayerInputReader reader = playerGo.AddComponent<PlayerInputReader>();
                PlayerController2D ctrl = playerGo.AddComponent<PlayerController2D>();
                PlayerCombat combat = playerGo.AddComponent<PlayerCombat>();

                Sprite scytheSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Weapons_Projectiles/CrystalScythe_01.png");
                combat.ConfigureScytheSprites(new[] { scytheSprite });

                enemyGo.transform.position = new Vector3(1.1f, 0.1f, 0f);
                enemyGo.AddComponent<Rigidbody2D>().gravityScale = 0f;
                enemyGo.AddComponent<BoxCollider2D>().size = new Vector2(1f, 1f);
                LesserShadow enemy = enemyGo.AddComponent<LesserShadow>();
                Physics2D.SyncTransforms();

                // 1) W -> PlayerInputReader -> PlayerController2D jump
                PlayerInputFrame wFrame = PlayerInputReader.EvaluateCustomKeyboardMouse(
                    reader.Keybindings, k => k == KeyCode.W, k => k == KeyCode.W, _ => false, 0f, false, false);
                Assert.IsTrue(wFrame.JumpPressed);
                reader.SetInjectedFrame(wFrame);
                ctrl.StepInputAndMovement(0.016f);
                Assert.Greater(rb.linearVelocity.y, 0.5f, "W key through PlayerInputReader must trigger upward jump velocity.");

                // 2) UpArrow -> PlayerInputReader -> PlayerController2D jump
                rb.linearVelocity = Vector2.zero;
                playerGo.transform.position = new Vector3(0f, 0.1f, 0f);
                Physics2D.SyncTransforms();
                PlayerInputFrame upFrame = PlayerInputReader.EvaluateCustomKeyboardMouse(
                    reader.Keybindings, k => k == KeyCode.UpArrow, k => k == KeyCode.UpArrow, _ => false, 0f, false, false);
                Assert.IsTrue(upFrame.JumpPressed);
                reader.SetInjectedFrame(upFrame);
                ctrl.StepInputAndMovement(0.016f);
                Assert.Greater(rb.linearVelocity.y, 0.5f, "UpArrow key through PlayerInputReader must trigger upward jump velocity.");

                // 3) Q -> PlayerInputReader -> PlayerCombat slash
                float hpBefore = enemy.CurrentHealth;
                PlayerInputFrame qFrame = PlayerInputReader.EvaluateCustomKeyboardMouse(
                    reader.Keybindings, _ => false, k => k == KeyCode.Q, _ => false, 0f, false, false);
                Assert.IsTrue(qFrame.ScythePressed);
                reader.SetInjectedFrame(qFrame);
                bool slashed = combat.StepCombatInput(0.016f);
                Assert.IsTrue(slashed, "Q key through PlayerInputReader must execute PlayerCombat scythe slash.");
                Assert.Less(enemy.CurrentHealth, hpBefore, "Enemy HP must decrease from Q slash via PlayerInputReader.");
                Assert.IsNotNull(combat.LastScytheVisualSpawned);
                Object.DestroyImmediate(combat.LastScytheVisualSpawned);
            }
            finally
            {
                Object.DestroyImmediate(enemyGo);
                Object.DestroyImmediate(playerGo);
                Object.DestroyImmediate(floorGo);
            }
        }
    }
}
#endif
