#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MementoMori.Core;
using MementoMori.Echoes;
using MementoMori.EditorTools;
using MementoMori.Enemies;
using MementoMori.Environment;
using MementoMori.Narrative;
using MementoMori.Persistence;
using MementoMori.UI;
using MementoMori.World;

namespace MementoMori.Testing
{
    [TestFixture]
    public class Phase8SceneIntegrationTests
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

        [Test]
        public void BuildSettings_ContainsAllFourScenes()
        {
            var paths = EditorBuildSettings.scenes.Select(s => s.path).ToList();
            Assert.Contains(WorldPopulationBuilder.SceneMenu, paths);
            Assert.Contains(WorldPopulationBuilder.SceneForest, paths);
            Assert.Contains(WorldPopulationBuilder.SceneCaverns, paths);
            Assert.Contains(WorldPopulationBuilder.SceneTower, paths);
        }

        [Test]
        public void MainMenu_HasMainMenuController_AndNoMissingScripts()
        {
            Scene scene = EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneMenu, OpenSceneMode.Single);
            Assert.IsNotNull(Object.FindAnyObjectByType<MainMenuController>(), "MainMenu.unity missing MainMenuController.");
            AssertZeroMissingScripts(scene);
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_HasGameplaySceneBootstrapper(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameplaySceneBootstrapper bootstrapper = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            Assert.IsNotNull(bootstrapper, $"{scenePath} missing GameplaySceneBootstrapper.");
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_Bootstrapper_WiresInputAndLoadout(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameplaySceneBootstrapper bootstrapper = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            Assert.IsNotNull(bootstrapper);
            bootstrapper.EnsureInitialized();

            Assert.IsNotNull(bootstrapper.InputReader, $"{scenePath}: InputReader not wired.");
            Assert.IsNotNull(bootstrapper.EchoLoadout, $"{scenePath}: EchoLoadout not wired.");
            Assert.IsNotNull(bootstrapper.MapTracker, $"{scenePath}: MapTracker not wired.");
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_Bootstrapper_WiresAllSixUIControllers(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameplaySceneBootstrapper bootstrapper = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            Assert.IsNotNull(bootstrapper);
            bootstrapper.EnsureInitialized();

            Assert.IsNotNull(bootstrapper.HudController, $"{scenePath}: GameHudController not wired.");
            Assert.IsNotNull(bootstrapper.LanternMenuController, $"{scenePath}: LanternEchoMenuController not wired.");
            Assert.IsNotNull(bootstrapper.WorldMapController, $"{scenePath}: WorldMapUIController not wired.");
            Assert.IsNotNull(bootstrapper.DialogueController, $"{scenePath}: DialogueUIController not wired.");
            Assert.IsNotNull(bootstrapper.PauseSettingsController, $"{scenePath}: PauseSettingsUIController not wired.");
            Assert.IsNotNull(bootstrapper.EndingController, $"{scenePath}: EndingScreenController not wired.");
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_HasZeroMissingScripts(string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            AssertZeroMissingScripts(scene);
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_HasZeroDegenerateColliders(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Collider2D[] colliders = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include);
            foreach (Collider2D col in colliders)
            {
                if (col is BoxCollider2D box)
                {
                    Assert.Greater(box.size.x, 0.01f, $"{scenePath}: Degenerate BoxCollider2D width on {box.name}");
                    Assert.Greater(box.size.y, 0.01f, $"{scenePath}: Degenerate BoxCollider2D height on {box.name}");
                }
                else if (col is CircleCollider2D circle)
                {
                    Assert.Greater(circle.radius, 0.01f, $"{scenePath}: Degenerate CircleCollider2D radius on {circle.name}");
                }
            }
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_PreservesFourBlueLanterns(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            BlueLantern[] lanterns = Object.FindObjectsByType<BlueLantern>(FindObjectsInactive.Include);
            Assert.AreEqual(4, lanterns.Length, $"{scenePath} must preserve exactly 4 BlueLanterns.");
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_AllEnemiesHaveEnemyTagAndCollider(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EnemyBase[] enemies = Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include);
            Assert.Greater(enemies.Length, 0, $"{scenePath} has no EnemyBase instances.");
            foreach (EnemyBase enemy in enemies)
            {
                Assert.IsTrue(enemy.CompareTag("Enemy"), $"{scenePath}: {enemy.name} must have tag 'Enemy'.");
                Assert.IsNotNull(enemy.GetComponent<Collider2D>(), $"{scenePath}: {enemy.name} missing Collider2D.");
            }
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_HasSpawnPointsAndRoomZones(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            SceneSpawnPoint[] spawns = Object.FindObjectsByType<SceneSpawnPoint>(FindObjectsInactive.Include);
            WorldMapTracker[] zones = Object.FindObjectsByType<WorldMapTracker>(FindObjectsInactive.Include);
            Assert.GreaterOrEqual(spawns.Length, 2, $"{scenePath} needs at least 2 SceneSpawnPoints.");
            Assert.GreaterOrEqual(zones.Length, 2, $"{scenePath} needs at least 2 WorldMapTracker zones.");
        }

        [Test]
        public void TowerScene_PreservesTwoAmbushArenas()
        {
            EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneTower, OpenSceneMode.Single);
            AmbushArena[] arenas = Object.FindObjectsByType<AmbushArena>(FindObjectsInactive.Include);
            Assert.AreEqual(2, arenas.Length);
        }

        [Test]
        public void World_ContainsAllFourProgressionAbilityRelics()
        {
            var foundAbilities = new HashSet<AbilityId>();
            foreach (string scenePath in PlayableScenes)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                foreach (RelicPickup relic in Object.FindObjectsByType<RelicPickup>(FindObjectsInactive.Include))
                {
                    if (relic.Type == RelicType.Ability)
                    {
                        foundAbilities.Add(relic.GrantedAbility);
                    }
                }
            }

            Assert.IsTrue(foundAbilities.Contains(AbilityId.Dash), "Missing AbilityId.Dash relic.");
            Assert.IsTrue(foundAbilities.Contains(AbilityId.LightOrb), "Missing AbilityId.LightOrb relic.");
            Assert.IsTrue(foundAbilities.Contains(AbilityId.DoubleJump), "Missing AbilityId.DoubleJump relic.");
            Assert.IsTrue(foundAbilities.Contains(AbilityId.MemoryRend), "Missing AbilityId.MemoryRend relic.");
        }

        [Test]
        public void World_ContainsAllFourEchoRelics()
        {
            var foundEchoes = new HashSet<string>();
            foreach (string scenePath in PlayableScenes)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                foreach (RelicPickup relic in Object.FindObjectsByType<RelicPickup>(FindObjectsInactive.Include))
                {
                    if (relic.Type == RelicType.Echo && !string.IsNullOrEmpty(relic.GrantedEchoId))
                    {
                        foundEchoes.Add(relic.GrantedEchoId);
                    }
                }
            }

            Assert.IsTrue(foundEchoes.Contains(EchoCatalog.BleedingCrystalId), "Missing BleedingCrystal relic.");
            Assert.IsTrue(foundEchoes.Contains(EchoCatalog.ResonantEdgeId), "Missing ResonantEdge relic.");
            Assert.IsTrue(foundEchoes.Contains(EchoCatalog.PhantomStepId), "Missing PhantomStep relic.");
            Assert.IsTrue(foundEchoes.Contains(EchoCatalog.LethalRiposteId), "Missing LethalRiposte relic.");
        }

        [Test]
        public void World_ContainsAllSixNewEnemyArchetypes()
        {
            bool hasWisp = false;
            bool hasMimic = false;
            bool hasBomber = false;
            bool hasWeaver = false;
            bool hasBrute = false;
            bool hasBroodmother = false;

            foreach (string scenePath in PlayableScenes)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                hasWisp |= Object.FindAnyObjectByType<WispKamikaze>() != null;
                hasMimic |= Object.FindAnyObjectByType<OblivionMimic>() != null;
                hasBomber |= Object.FindAnyObjectByType<AshBomber>() != null;
                hasWeaver |= Object.FindAnyObjectByType<VeilWeaver>() != null;
                hasBrute |= Object.FindAnyObjectByType<AbyssalBrute>() != null;
                hasBroodmother |= Object.FindAnyObjectByType<CinderBroodmother>() != null;
            }

            Assert.IsTrue(hasWisp, "Missing WispKamikaze.");
            Assert.IsTrue(hasMimic, "Missing OblivionMimic.");
            Assert.IsTrue(hasBomber, "Missing AshBomber.");
            Assert.IsTrue(hasWeaver, "Missing VeilWeaver.");
            Assert.IsTrue(hasBrute, "Missing AbyssalBrute.");
            Assert.IsTrue(hasBroodmother, "Missing CinderBroodmother.");
        }

        [Test]
        public void World_ContainsEliteModifiers()
        {
            int totalElites = 0;
            foreach (string scenePath in PlayableScenes)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                totalElites += Object.FindObjectsByType<EliteModifier>(FindObjectsInactive.Include).Length;
            }

            Assert.GreaterOrEqual(totalElites, 3, "Expected at least 3 EliteModifier enemies across the world.");
        }

        [Test]
        public void World_ContainsAllFourBosses()
        {
            EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneForest, OpenSceneMode.Single);
            Assert.IsNotNull(Object.FindAnyObjectByType<ThresholdCaptainBoss>(), "Bosque missing ThresholdCaptainBoss.");

            EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneCaverns, OpenSceneMode.Single);
            Assert.IsNotNull(Object.FindAnyObjectByType<AshWeaverBoss>(), "Cavernas missing AshWeaverBoss.");

            EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneTower, OpenSceneMode.Single);
            Assert.IsNotNull(Object.FindAnyObjectByType<PrimevalEchoBoss>(), "Torreon missing PrimevalEchoBoss.");
            Assert.IsNotNull(Object.FindAnyObjectByType<GreaterShadowBoss>(), "Torreon missing GreaterShadowBoss.");
        }

        [Test]
        public void PopulateAllScenes_IsIdempotent_DoesNotDuplicateExpansionRootOrEnemies()
        {
            EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneForest, OpenSceneMode.Single);
            int beforeEnemies = Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

            WorldPopulationBuilder.PopulateAllScenes();

            Scene forestAfter = EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneForest, OpenSceneMode.Single);
            int afterEnemies = Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int expansionRoots = forestAfter.GetRootGameObjects().Count(g => g.name == WorldPopulationBuilder.ExpansionRootName);

            Assert.AreEqual(1, expansionRoots, "Expected exactly 1 MetroidvaniaExpansion root.");
            Assert.AreEqual(beforeEnemies, afterEnemies, "Enemy count changed after second PopulateAllScenes() call.");
        }

        [Test]
        public void ForestScene_NpcGuardian_CanTriggerDialogueWithDialogueUIController()
        {
            EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneForest, OpenSceneMode.Single);
            GameplaySceneBootstrapper bootstrapper = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            Assert.IsNotNull(bootstrapper);
            bootstrapper.EnsureInitialized();

            NPCGuardian guardian = Object.FindAnyObjectByType<NPCGuardian>();
            Assert.IsNotNull(guardian, "Bosque missing NPCGuardian.");

            guardian.TriggerDialogueInput();
            Assert.IsTrue(guardian.IsTalking);
            Assert.IsTrue(bootstrapper.DialogueController.IsOpen);
        }

        [Test]
        public void EndingResolver_AndScreenController_ResolvesAllThreeEndings()
        {
            GameObject go = new GameObject("TestEndingScreen");
            try
            {
                EndingScreenController controller = go.AddComponent<EndingScreenController>();

                var state1 = new ProgressionState();
                state1.MarkBossDefeated(EndingResolver.GreaterShadowBossId);
                Assert.IsTrue(controller.ShowEnding(state1));
                Assert.AreEqual(EndingId.Ending1_CycleOfOblivion, controller.ResolvedEnding.Ending);

                var state2 = new ProgressionState();
                state2.MarkBossDefeated(EndingResolver.GreaterShadowBossId);
                for (int i = 0; i < 6; i++)
                {
                    state2.CollectFragment($"frag_{i}");
                }
                state2.SetNarrativeFlag(GuardianDialogueFactory.FlagGuardianTruth);
                Assert.IsTrue(controller.ShowEnding(state2));
                Assert.AreEqual(EndingId.Ending2_DawnOfMemory, controller.ResolvedEnding.Ending);

                var state3 = new ProgressionState();
                state3.MarkBossDefeated(EndingResolver.GreaterShadowBossId);
                state3.MarkBossDefeated(EndingResolver.PrimevalEchoBossId);
                state3.UnlockAbility(AbilityId.MemoryRend);
                Assert.IsTrue(controller.ShowEnding(state3));
                Assert.AreEqual(EndingId.Ending3_EchoTranscended, controller.ResolvedEnding.Ending);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_HasPlayerAndCameraAndSingleAudioListener(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Assert.IsNotNull(Object.FindAnyObjectByType<MementoMori.Player.PlayerController2D>(), $"{scenePath} missing PlayerController2D.");
            Assert.IsNotNull(Camera.main, $"{scenePath} missing MainCamera.");
            AudioListener[] listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include);
            Assert.AreEqual(1, listeners.Length, $"{scenePath} must have exactly 1 AudioListener.");
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_Bootstrapper_CanInitializeTwiceWithoutDuplicates(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameplaySceneBootstrapper bootstrapper = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            Assert.IsNotNull(bootstrapper);
            bootstrapper.EnsureInitialized();
            var firstHud = bootstrapper.HudController;
            bootstrapper.EnsureInitialized();
            Assert.AreSame(firstHud, bootstrapper.HudController);
        }

        [TestCaseSource(nameof(PlayableScenes))]
        public void PlayableScene_AllEnemyRigidbodiesAreFiniteAndValid(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EnemyBase[] enemies = Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include);
            foreach (EnemyBase enemy in enemies)
            {
                Vector3 pos = enemy.transform.position;
                Assert.IsFalse(float.IsNaN(pos.x) || float.IsNaN(pos.y), $"{scenePath}: {enemy.name} has NaN position.");
                Assert.Less(pos.magnitude, 1000f, $"{scenePath}: {enemy.name} exceeds world bounds.");
            }
        }

        [Test]
        public void TowerScene_GreaterShadowBoss_IsAboveBossArenaFloor()
        {
            EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneTower, OpenSceneMode.Single);
            GreaterShadowBoss boss = Object.FindAnyObjectByType<GreaterShadowBoss>();
            Assert.IsNotNull(boss);
            Assert.GreaterOrEqual(boss.transform.position.y, 105f);
        }

        [Test]
        public void ForestScene_NpcGuardian_AdvancesAndEndsDialogue()
        {
            EditorSceneManager.OpenScene(WorldPopulationBuilder.SceneForest, OpenSceneMode.Single);
            GameplaySceneBootstrapper bootstrapper = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            Assert.IsNotNull(bootstrapper);
            bootstrapper.EnsureInitialized();

            NPCGuardian guardian = Object.FindAnyObjectByType<NPCGuardian>();
            Assert.IsNotNull(guardian);

            guardian.TriggerDialogueInput();
            Assert.IsTrue(guardian.IsTalking);
            for (int i = 0; i < guardian.TotalDialogueLines + 2 && guardian.IsTalking; i++)
            {
                guardian.TriggerDialogueInput();
            }

            Assert.IsFalse(guardian.IsTalking);
        }

        [Test]
        public void EchoCatalog_ResolvesAllFourWorldRelicEchoIds()
        {
            Assert.IsNotNull(EchoCatalog.GetById(EchoCatalog.BleedingCrystalId));
            Assert.IsNotNull(EchoCatalog.GetById(EchoCatalog.ResonantEdgeId));
            Assert.IsNotNull(EchoCatalog.GetById(EchoCatalog.PhantomStepId));
            Assert.IsNotNull(EchoCatalog.GetById(EchoCatalog.LethalRiposteId));
        }

        private static void AssertZeroMissingScripts(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject);
                    Assert.AreEqual(0, missing, $"{scene.path}: Missing script on {child.name}");
                }
            }
        }
    }
}
#endif
