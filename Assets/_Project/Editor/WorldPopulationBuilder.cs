#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MementoMori.Combat;
using MementoMori.Core;
using MementoMori.Echoes;
using MementoMori.Enemies;
using MementoMori.Environment;
using MementoMori.Persistence;
using MementoMori.Player;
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

        public const string ArtSpritesRoot = "Assets/Art/Sprites";
        public const string LightOrbPrefabPath = "Assets/_Project/Prefabs/LightOrb.prefab";
        public const string BoneSpearPrefabPath = "Assets/_Project/Prefabs/BoneSpear.prefab";

        [MenuItem("Memento Mori/World/Populate Metroidvania World")]
        public static void PopulateAllScenes()
        {
            WireArtPrefabs();
            VerifyMainMenuScene();
            PopulateForestScene();
            PopulateCavernsScene();
            PopulateTowerScene();

            Debug.Log("[WorldPopulationBuilder] Metroidvania world population completed idempotently.");
        }

        [MenuItem("Memento Mori/Art/Wire Prefabs Only")]
        public static void WireArtPrefabs()
        {
            WireProjectilePrefab(
                LightOrbPrefabPath,
                $"{ArtSpritesRoot}/Weapons_Projectiles/LightOrb_01.png",
                $"{ArtSpritesRoot}/Weapons_Projectiles/LightOrb_02.png");

            WireProjectilePrefab(
                BoneSpearPrefabPath,
                $"{ArtSpritesRoot}/Weapons_Projectiles/BoneSpear_01.png",
                $"{ArtSpritesRoot}/Weapons_Projectiles/BoneSpear_02.png");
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

            GameObject wisp = CreateEnemy<WispKamikaze>(root, "Enemy_WispKamikaze_Forest", new Vector3(45f, 4.0f, 0f), flying: true);
            AssignVariantSprites(wisp, "Enemies/WispKamikaze_01.png", "Enemies/WispKamikaze_02.png", "Enemies/WispKamikaze_03.png", "Enemies/WispKamikaze_04.png");

            GameObject mimic = CreateEnemy<OblivionMimic>(root, "Enemy_OblivionMimic_Forest", new Vector3(47f, 2.5f, 0f), flying: false);
            if (mimic.TryGetComponent<OblivionMimic>(out var mimicComp))
            {
                mimicComp.ConfigureMimicSprites(
                    LoadArtSprite("Enemies/OblivionMimic_01.png"),
                    LoadArtSprite("Enemies/OblivionMimic_02.png"));
            }

            GameObject eliteSentinel = CreateEnemy<ShadowSentinel>(root, "Enemy_Elite_ShadowSentinel_Forest", new Vector3(104f, 2.5f, 0f), flying: false);
            AssignVariantSprites(eliteSentinel, "Enemies/ShadowSentinel_01.png", "Enemies/ShadowSentinel_02.png");
            ApplyElite(eliteSentinel, EliteAffix.Frenzied, EliteAffix.ShadowAegis);

            GameObject captain = CreateEnemy<ThresholdCaptainBoss>(root, "Boss_ThresholdCaptain", new Vector3(108f, 2.8f, 0f), flying: false, size: new Vector2(1.8f, 2.6f));
            AssignSingleSprite(captain, "Bosses/ThresholdCaptainBoss_01.png");

            CreateDecorativeProp(root, "Prop_RuneObelisk_Forest", "Props_Traps/RuneObelisk_01.png", new Vector3(-12f, 0.2f, 0f));
            CreateDecorativeProp(root, "Prop_MossyBarrel_Forest", "Props_Traps/MossyBarrel_01.png", new Vector3(-16f, 0.2f, 0f));
            CreateDecorativeProp(root, "Prop_FloatingPlatform_Forest", "Tiles_Platforms/FloatingMossPlatform_01.png", new Vector3(49f, 4.2f, 0f));
            CreateDecorativeProp(root, "Prop_GroundTile_Forest", "Tiles_Platforms/ForestGroundTile_01.png", new Vector3(52f, 0.2f, 0f));

            WireSceneArtAndParallax(
                root,
                "Backgrounds/ForestRuinsBg_01.png",
                "Backgrounds/ForestRuinsBg_02.png",
                "Backgrounds/ForestRuinsBg_03.png",
                "Backgrounds/ForestRuinsBg_04.png");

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

            GameObject bomber = CreateEnemy<AshBomber>(root, "Enemy_AshBomber_Caverns", new Vector3(56f, 2.2f, 0f), flying: false);
            AssignVariantSprites(bomber, "Enemies/WingedHarbinger_01.png", "Enemies/WingedHarbinger_02.png");

            GameObject eliteWeaver = CreateEnemy<VeilWeaver>(root, "Enemy_Elite_VeilWeaver_Caverns", new Vector3(112f, 2.5f, 0f), flying: false);
            AssignVariantSprites(eliteWeaver, "Enemies/VeilWeaver_01.png", "Enemies/VeilWeaver_02.png");
            ApplyElite(eliteWeaver, EliteAffix.PhaseShift, EliteAffix.ToxicTrail);

            GameObject brute = CreateEnemy<AbyssalBrute>(root, "Enemy_AbyssalBrute_Caverns", new Vector3(118f, 2.5f, 0f), flying: false, size: new Vector2(1.6f, 2.2f));
            AssignVariantSprites(brute, "Enemies/AbyssalBrute_01.png", "Enemies/AbyssalBrute_02.png");

            GameObject ashBoss = CreateEnemy<AshWeaverBoss>(root, "Boss_AshWeaver", new Vector3(152f, 3.8f, 0f), flying: true, size: new Vector2(2.0f, 2.6f));
            AssignSingleSprite(ashBoss, "Bosses/AshWeaverBoss_01.png");

            CreateDecorativeProp(root, "Prop_RuneObelisk_Caverns", "Props_Traps/RuneObelisk_02.png", new Vector3(-6f, 0.2f, 0f));
            CreateDecorativeProp(root, "Prop_IronChest_Caverns", "Props_Traps/IronChest_01.png", new Vector3(53f, 1.2f, 0f));
            CreateDecorativeProp(root, "Prop_FloatingPlatform_Caverns", "Tiles_Platforms/FloatingMossPlatform_02.png", new Vector3(115f, 4.0f, 0f));

            WireSceneArtAndParallax(
                root,
                "Backgrounds/LamentCavernsBg_01.png",
                "Backgrounds/LamentCavernsBg_02.png",
                "Backgrounds/LamentCavernsBg_03.png",
                "Backgrounds/LamentCavernsBg_04.png");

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

            GameObject brood = CreateEnemy<CinderBroodmother>(root, "Enemy_CinderBroodmother_Tower", new Vector3(4f, 39.8f, 0f), flying: false, size: new Vector2(1.6f, 2.0f));
            AssignVariantSprites(brood, "Enemies/CinderBroodmother_01.png", "Enemies/CinderBroodmother_02.png");

            GameObject eliteBrute = CreateEnemy<AbyssalBrute>(root, "Enemy_Elite_AbyssalBrute_Tower", new Vector3(-4f, 72.3f, 0f), flying: false, size: new Vector2(1.6f, 2.2f));
            AssignVariantSprites(eliteBrute, "Enemies/AbyssalBrute_01.png", "Enemies/AbyssalBrute_02.png");
            ApplyElite(eliteBrute, EliteAffix.Vampiric, EliteAffix.Frenzied);

            GameObject wispTower = CreateEnemy<WispKamikaze>(root, "Enemy_WispKamikaze_Tower", new Vector3(2f, 74.5f, 0f), flying: true);
            AssignVariantSprites(wispTower, "Enemies/WispKamikaze_01.png", "Enemies/WispKamikaze_02.png", "Enemies/WispKamikaze_03.png", "Enemies/WispKamikaze_04.png");

            GameObject primevalBoss = CreateEnemy<PrimevalEchoBoss>(root, "Boss_PrimevalEcho", new Vector3(1f, 102.5f, 0f), flying: true, size: new Vector2(2.0f, 2.8f));
            AssignSingleSprite(primevalBoss, "Bosses/PrimevalEchoBoss_01.png");

            CreateDecorativeProp(root, "Prop_AshenUrn_Tower", "Props_Traps/AshenUrn_01.png", new Vector3(-6f, 0.2f, 0f));
            CreateDecorativeProp(root, "Prop_RunicKey_Tower", "Props_Traps/RunicSkullKey_01.png", new Vector3(7f, 39.2f, 0f));
            CreateDecorativeProp(root, "Prop_GroundTile_Tower", "Tiles_Platforms/ForestGroundTile_02.png", new Vector3(0f, 104f, 0f));

            WireSceneArtAndParallax(
                root,
                "Backgrounds/JudgmentTowerBg_01.png",
                "Backgrounds/JudgmentTowerBg_02.png",
                "Backgrounds/JudgmentTowerBg_03.png",
                "Backgrounds/JudgmentTowerBg_04.png");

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
            AssignVariantSprites(go, "Props_Traps/RelicPedestal_01.png", "Props_Traps/RelicPedestal_02.png");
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
            AssignVariantSprites(go, "Props_Traps/SoulVial_01.png", "Props_Traps/SoulVial_02.png");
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

        private static void WireProjectilePrefab(string prefabPath, params string[] spritePaths)
        {
            GameObject prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefab == null) return;
            try
            {
                Sprite[] sprites = LoadArtSprites(spritePaths);
                if (sprites.Length > 0)
                {
                    SpriteRenderer sr = prefab.GetComponentInChildren<SpriteRenderer>();
                    if (sr == null) sr = prefab.AddComponent<SpriteRenderer>();
                    sr.sprite = sprites[0];

                    SpriteVariantSelector selector = prefab.GetComponent<SpriteVariantSelector>();
                    if (selector == null) selector = prefab.AddComponent<SpriteVariantSelector>();
                    selector.Configure(sprites);
                }
                PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        private static void WireSceneArtAndParallax(Transform root, params string[] bgRelativePaths)
        {
            PlayerController2D player = Object.FindAnyObjectByType<PlayerController2D>(FindObjectsInactive.Include);
            if (player != null)
            {
                AssignSingleSprite(player.gameObject, "Characters/Lumen_01.png");
                if (player.TryGetComponent<PlayerCombat>(out var combat))
                {
                    combat.ConfigureScytheSprites(LoadArtSprites(
                        "Weapons_Projectiles/CrystalScythe_01.png",
                        "Weapons_Projectiles/CrystalScythe_02.png"));
                }
            }

            NPCGuardian guardian = Object.FindAnyObjectByType<NPCGuardian>(FindObjectsInactive.Include);
            if (guardian != null)
            {
                AssignSingleSprite(guardian.gameObject, "Props_Traps/SkeletalCrow_01.png");
            }

            GreaterShadowBoss greaterBoss = Object.FindAnyObjectByType<GreaterShadowBoss>(FindObjectsInactive.Include);
            if (greaterBoss != null)
            {
                AssignSingleSprite(greaterBoss.gameObject, "Bosses/GreaterShadowBoss_01.png");
            }

            foreach (LesserShadow ls in Object.FindObjectsByType<LesserShadow>(FindObjectsInactive.Include))
            {
                AssignSingleSprite(ls.gameObject, "Enemies/LesserShadow_01.png");
            }

            foreach (Corruptor cor in Object.FindObjectsByType<Corruptor>(FindObjectsInactive.Include))
            {
                AssignSingleSprite(cor.gameObject, "Enemies/Corruptor_01.png");
            }

            foreach (ShadowSentinel sent in Object.FindObjectsByType<ShadowSentinel>(FindObjectsInactive.Include))
            {
                AssignVariantSprites(sent.gameObject, "Enemies/ShadowSentinel_01.png", "Enemies/ShadowSentinel_02.png");
            }

            foreach (BlueLantern lantern in Object.FindObjectsByType<BlueLantern>(FindObjectsInactive.Include))
            {
                AssignVariantSprites(lantern.gameObject, "Props_Traps/BlueLantern_01.png", "Props_Traps/BlueLantern_02.png");
            }

            foreach (MemoryFragment frag in Object.FindObjectsByType<MemoryFragment>(FindObjectsInactive.Include))
            {
                AssignVariantSprites(frag.gameObject,
                    "Props_Traps/MemoryFragment_01.png",
                    "Props_Traps/MemoryFragment_02.png",
                    "Props_Traps/MemoryCrystal_01.png");
            }

            foreach (SealedDoor door in Object.FindObjectsByType<SealedDoor>(FindObjectsInactive.Include))
            {
                AssignVariantSprites(door.gameObject, "Props_Traps/SealedDoor_01.png", "Props_Traps/SealedDoor_02.png");
            }

            foreach (SpikeTrap spike in Object.FindObjectsByType<SpikeTrap>(FindObjectsInactive.Include))
            {
                AssignVariantSprites(spike.gameObject, "Props_Traps/StoneSpikes_01.png", "Props_Traps/StoneSpikes_02.png");
            }

            VFXManager vfx = Object.FindAnyObjectByType<VFXManager>(FindObjectsInactive.Include);
            if (vfx != null)
            {
                vfx.ConfigureArtSprites(LoadArtSprite("VFX/ArcaneBurstVfx_01.png"));
            }

            for (int i = 0; i < bgRelativePaths.Length; i++)
            {
                Sprite bg = LoadArtSprite(bgRelativePaths[i]);
                if (bg == null) continue;

                GameObject bgGo = new GameObject($"Parallax_Art_{i + 1:00}");
                bgGo.transform.SetParent(root, false);
                bgGo.transform.position = new Vector3(0f, 0f, 12f + i * 0.5f);
                bgGo.transform.localScale = new Vector3(2.8f, 1.8f, 1f);

                SpriteRenderer sr = bgGo.AddComponent<SpriteRenderer>();
                sr.sprite = bg;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(180f, 14f);
                sr.sortingOrder = -15 + i;

                ParallaxBackground pb = bgGo.AddComponent<ParallaxBackground>();
                float factorX = 0.85f - i * 0.14f;
                float factorY = 0.35f - i * 0.05f;
                pb.Configure(factorX, factorY, new Vector3(0f, 0f, 12f + i * 0.5f));
            }
        }

        private static void CreateDecorativeProp(Transform root, string name, string relativePath, Vector3 position)
        {
            Sprite sp = LoadArtSprite(relativePath);
            if (sp == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = -2;
        }

        private static void AssignSingleSprite(GameObject go, string relativePath)
        {
            if (go == null) return;
            Sprite sp = LoadArtSprite(relativePath);
            if (sp == null) return;
            SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
        }

        private static void AssignVariantSprites(GameObject go, params string[] relativePaths)
        {
            if (go == null) return;
            Sprite[] sprites = LoadArtSprites(relativePaths);
            if (sprites.Length == 0) return;

            SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprites[0];

            SpriteVariantSelector selector = go.GetComponent<SpriteVariantSelector>();
            if (selector == null) selector = go.AddComponent<SpriteVariantSelector>();
            selector.Configure(sprites);
        }

        private static Sprite LoadArtSprite(string relativePath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtSpritesRoot}/{relativePath}");
        }

        private static Sprite[] LoadArtSprites(params string[] relativePaths)
        {
            var list = new System.Collections.Generic.List<Sprite>(relativePaths.Length);
            for (int i = 0; i < relativePaths.Length; i++)
            {
                Sprite s = LoadArtSprite(relativePaths[i]);
                if (s != null) list.Add(s);
            }
            return list.ToArray();
        }
    }
}
#endif
