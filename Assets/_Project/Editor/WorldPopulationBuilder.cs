#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MementoMori.Core;
using MementoMori.Echoes;
using MementoMori.Enemies;
using MementoMori.Environment;
using MementoMori.Persistence;
using MementoMori.UI;
using MementoMori.World;

namespace MementoMori.EditorTools
{
    /// <summary>
    /// Pobla de forma idempotente las escenas jugables del Metroidvania con
    /// puntos de aparición, zonas de mapa, reliquias de habilidades y Ecos,
    /// los 6 nuevos arquetipos de enemigos (con variantes Élite), los 3 jefes
    /// adicionales y el GameplaySceneBootstrapper.
    /// </summary>
    public static class WorldPopulationBuilder
    {
        public const string ExpansionRootName = "MetroidvaniaExpansion";

        public const string SceneMenu = "Assets/_Project/Scenes/MainMenu.unity";
        public const string SceneForest = "Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity";
        public const string SceneCaverns = "Assets/_Project/Scenes/CavernasDelLamento.unity";
        public const string SceneTower = "Assets/_Project/Scenes/TorreonDelJuicio.unity";

        [MenuItem("Memento Mori/World/Populate Metroidvania World")]
        public static void PopulateAllScenes()
        {
            VerifyMainMenuScene();
            PopulateForestScene();
            PopulateCavernsScene();
            PopulateTowerScene();

            Debug.Log("[WorldPopulationBuilder] Metroidvania world population completed idempotently.");
        }

        private static void VerifyMainMenuScene()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneMenu, OpenSceneMode.Single);
            MainMenuController menu = Object.FindAnyObjectByType<MainMenuController>();
            if (menu == null)
            {
                Debug.LogWarning("[WorldPopulationBuilder] MainMenu.unity does not contain a MainMenuController.");
            }

            EditorSceneManager.SaveScene(scene);
        }

        private static void PopulateForestScene()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneForest, OpenSceneMode.Single);
            Transform root = ResetExpansionRoot(scene);

            EnsureBootstrapper(root);

            CreateSpawnPoint(root, "Spawn_Forest_West", "forest_west_entry", new Vector3(-14f, 1.2f, 0f), 1f);
            CreateSpawnPoint(root, "Spawn_Forest_East", "forest_east_exit", new Vector3(110f, 2.2f, 0f), -1f);

            CreateRoomZone(root, "RoomZone_Bosque_Claro", "bosque_claro_inicial", "Claro del Olvido", new Vector3(-4f, 2f, 0f), new Vector2(24f, 12f));
            CreateRoomZone(root, "RoomZone_Bosque_Senda", "bosque_senda_ecos", "Senda de los Ecos", new Vector3(54f, 3f, 0f), new Vector2(28f, 12f));

            CreateAbilityRelic(root, "Relic_Ability_Dash", AbilityId.Dash, "relic_ability_dash", new Vector3(-10f, 1.5f, 0f));
            CreateAbilityRelic(root, "Relic_Ability_LightOrb", AbilityId.LightOrb, "relic_ability_light_orb", new Vector3(51f, 2.6f, 0f));
            CreateEchoRelic(root, "Relic_Echo_BleedingCrystal", EchoCatalog.BleedingCrystalId, "relic_echo_bleeding_crystal", new Vector3(103f, 2.6f, 0f));

            CreateEnemy<WispKamikaze>(root, "Enemy_WispKamikaze_Forest", new Vector3(45f, 4.0f, 0f), flying: true);
            CreateEnemy<OblivionMimic>(root, "Enemy_OblivionMimic_Forest", new Vector3(47f, 2.5f, 0f), flying: false);
            GameObject eliteSentinel = CreateEnemy<ShadowSentinel>(root, "Enemy_Elite_ShadowSentinel_Forest", new Vector3(104f, 2.5f, 0f), flying: false);
            ApplyElite(eliteSentinel, EliteAffix.Frenzied, EliteAffix.ShadowAegis);

            CreateEnemy<ThresholdCaptainBoss>(root, "Boss_ThresholdCaptain", new Vector3(108f, 2.8f, 0f), flying: false, size: new Vector2(1.8f, 2.6f));

            UpgradeToxicMistVisuals();
            EditorSceneManager.SaveScene(scene);
        }

        private static void PopulateCavernsScene()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneCaverns, OpenSceneMode.Single);
            Transform root = ResetExpansionRoot(scene);

            EnsureBootstrapper(root);

            CreateSpawnPoint(root, "Spawn_Caverns_West", "caverns_west_entry", new Vector3(-8f, 1.2f, 0f), 1f);
            CreateSpawnPoint(root, "Spawn_Caverns_East", "caverns_east_exit", new Vector3(156f, 2.2f, 0f), -1f);

            CreateRoomZone(root, "RoomZone_Cavernas_Umbral", "cavernas_umbral", "Umbral del Lamento", new Vector3(-4f, 2f, 0f), new Vector2(26f, 14f));
            CreateRoomZone(root, "RoomZone_Cavernas_Abismo", "cavernas_abismo", "Abismo Resonante", new Vector3(114f, 3f, 0f), new Vector2(30f, 14f));

            CreateAbilityRelic(root, "Relic_Ability_DoubleJump", AbilityId.DoubleJump, "relic_ability_double_jump", new Vector3(116f, 2.6f, 0f));
            CreateEchoRelic(root, "Relic_Echo_ResonantEdge", EchoCatalog.ResonantEdgeId, "relic_echo_resonant_edge", new Vector3(52f, 2.1f, 0f));
            CreateEchoRelic(root, "Relic_Echo_PhantomStep", EchoCatalog.PhantomStepId, "relic_echo_phantom_step", new Vector3(154f, 2.6f, 0f));

            CreateEnemy<AshBomber>(root, "Enemy_AshBomber_Caverns", new Vector3(56f, 2.2f, 0f), flying: false);
            GameObject eliteWeaver = CreateEnemy<VeilWeaver>(root, "Enemy_Elite_VeilWeaver_Caverns", new Vector3(112f, 2.5f, 0f), flying: false);
            ApplyElite(eliteWeaver, EliteAffix.PhaseShift, EliteAffix.ToxicTrail);
            CreateEnemy<AbyssalBrute>(root, "Enemy_AbyssalBrute_Caverns", new Vector3(118f, 2.5f, 0f), flying: false, size: new Vector2(1.6f, 2.2f));

            CreateEnemy<AshWeaverBoss>(root, "Boss_AshWeaver", new Vector3(152f, 3.8f, 0f), flying: true, size: new Vector2(2.0f, 2.6f));

            UpgradeToxicMistVisuals();
            EditorSceneManager.SaveScene(scene);
        }

        private static void PopulateTowerScene()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneTower, OpenSceneMode.Single);
            Transform root = ResetExpansionRoot(scene);

            EnsureBootstrapper(root);

            CreateSpawnPoint(root, "Spawn_Tower_West", "tower_west_entry", new Vector3(-8f, 1.2f, 0f), 1f);
            CreateSpawnPoint(root, "Spawn_Tower_Summit", "tower_summit_entry", new Vector3(-2f, 107f, 0f), 1f);

            CreateRoomZone(root, "RoomZone_Torreon_Atrio", "torreon_atrio", "Atrio del Juicio", new Vector3(-4f, 4f, 0f), new Vector2(26f, 14f));
            CreateRoomZone(root, "RoomZone_Torreon_Cumbre", "torreon_cumbre", "Cumbre del Olvido", new Vector3(4f, 109f, 0f), new Vector2(32f, 14f));

            CreateAbilityRelic(root, "Relic_Ability_MemoryRend", AbilityId.MemoryRend, "relic_ability_memory_rend", new Vector3(6f, 39.6f, 0f));
            CreateEchoRelic(root, "Relic_Echo_LethalRiposte", EchoCatalog.LethalRiposteId, "relic_echo_lethal_riposte", new Vector3(-5f, 72.1f, 0f));

            CreateEnemy<CinderBroodmother>(root, "Enemy_CinderBroodmother_Tower", new Vector3(4f, 39.8f, 0f), flying: false, size: new Vector2(1.6f, 2.0f));
            GameObject eliteBrute = CreateEnemy<AbyssalBrute>(root, "Enemy_Elite_AbyssalBrute_Tower", new Vector3(-4f, 72.3f, 0f), flying: false, size: new Vector2(1.6f, 2.2f));
            ApplyElite(eliteBrute, EliteAffix.Vampiric, EliteAffix.Frenzied);
            CreateEnemy<WispKamikaze>(root, "Enemy_WispKamikaze_Tower", new Vector3(2f, 74.5f, 0f), flying: true);

            CreateEnemy<PrimevalEchoBoss>(root, "Boss_PrimevalEcho", new Vector3(1f, 102.5f, 0f), flying: true, size: new Vector2(2.0f, 2.8f));

            UpgradeToxicMistVisuals();
            EditorSceneManager.SaveScene(scene);
        }

        private static void UpgradeToxicMistVisuals()
        {
            ToxicMist[] mists = Object.FindObjectsByType<ToxicMist>(FindObjectsInactive.Include);
            foreach (ToxicMist mist in mists)
            {
                if (mist == null) continue;
                ToxicMistSurface surface = mist.GetComponent<ToxicMistSurface>();
                if (surface == null)
                {
                    surface = mist.gameObject.AddComponent<ToxicMistSurface>();
                }
                surface.ApplySurfaceVisual();
            }
        }

        private static Transform ResetExpansionRoot(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == ExpansionRootName)
                {
                    Object.DestroyImmediate(roots[i]);
                }
            }

            GameObject root = new GameObject(ExpansionRootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            return root.transform;
        }

        private static void EnsureBootstrapper(Transform root)
        {
            GameplaySceneBootstrapper existing = Object.FindAnyObjectByType<GameplaySceneBootstrapper>();
            if (existing != null)
            {
                return;
            }

            GameObject go = new GameObject("GameplaySceneBootstrapper");
            go.transform.SetParent(root, false);
            go.AddComponent<GameplaySceneBootstrapper>();
        }

        private static void CreateSpawnPoint(Transform root, string name, string spawnId, Vector3 position, float facing)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;
            SceneSpawnPoint spawnPoint = go.AddComponent<SceneSpawnPoint>();
            spawnPoint.Configure(spawnId, facing);
        }

        private static void CreateRoomZone(Transform root, string name, string roomId, string displayName, Vector3 position, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;

            WorldMapTracker tracker = go.AddComponent<WorldMapTracker>();
            tracker.Configure(roomId, displayName);
        }

        private static void CreateAbilityRelic(Transform root, string name, AbilityId ability, string relicId, Vector3 position)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.2f, 1.2f);

            RelicPickup pickup = go.AddComponent<RelicPickup>();
            pickup.ConfigureAbility(ability, relicId);
        }

        private static void CreateEchoRelic(Transform root, string name, string echoId, string relicId, Vector3 position)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.2f, 1.2f);

            RelicPickup pickup = go.AddComponent<RelicPickup>();
            pickup.ConfigureEcho(echoId, relicId);
        }

        private static GameObject CreateEnemy<T>(Transform root, string name, Vector3 position, bool flying, Vector2? size = null)
            where T : EnemyBase
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;
            go.tag = "Enemy";

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0)
            {
                go.layer = enemyLayer;
            }

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size ?? new Vector2(1.2f, 1.8f);

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            if (flying)
            {
                rb.gravityScale = 0f;
            }

            go.AddComponent<T>();
            return go;
        }

        private static void ApplyElite(GameObject enemyGo, EliteAffix primary, EliteAffix secondary)
        {
            EliteModifier modifier = enemyGo.AddComponent<EliteModifier>();
            modifier.ApplyElite(primary, secondary);
        }
    }
}
#endif
