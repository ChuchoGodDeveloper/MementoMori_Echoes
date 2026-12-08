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
            AssignVariantSprites(wisp, 4, "Enemies/WispKamikaze_01.png", "Enemies/WispKamikaze_02.png", "Enemies/WispKamikaze_03.png", "Enemies/WispKamikaze_04.png");

            GameObject mimic = CreateEnemy<OblivionMimic>(root, "Enemy_OblivionMimic_Forest", new Vector3(47f, 2.5f, 0f), flying: false);
            AssignSingleSprite(mimic, 4, "Enemies/OblivionMimic_01.png");
            if (mimic.TryGetComponent<OblivionMimic>(out var mimicComp))
            {
                mimicComp.ConfigureMimicSprites(
                    LoadArtSprite("Enemies/OblivionMimic_01.png"),
                    LoadArtSprite("Enemies/OblivionMimic_02.png"));
                SetSortingOrder(mimic, 4);
            }

            GameObject eliteSentinel = CreateEnemy<ShadowSentinel>(root, "Enemy_Elite_ShadowSentinel_Forest", new Vector3(104f, 2.5f, 0f), flying: false);
            AssignVariantSprites(eliteSentinel, 4, "Enemies/ShadowSentinel_01.png", "Enemies/ShadowSentinel_02.png");
            ApplyElite(eliteSentinel, EliteAffix.Frenzied, EliteAffix.ShadowAegis);

            GameObject captain = CreateEnemy<ThresholdCaptainBoss>(root, "Boss_ThresholdCaptain", new Vector3(108f, 2.8f, 0f), flying: false, size: new Vector2(1.8f, 2.6f));
            AssignSingleSprite(captain, 4, "Bosses/ThresholdCaptainBoss_01.png");

            GameObject obelisk = CreateDecorativeProp(root, "Prop_RuneObelisk_Forest", "Props_Traps/RuneObelisk_01.png", new Vector3(-12f, 2f, 0f), 2);
            SnapToFloorBelow(obelisk);
            GameObject barrel = CreateDecorativeProp(root, "Prop_MossyBarrel_Forest", "Props_Traps/MossyBarrel_01.png", new Vector3(-16f, 2f, 0f), 2);
            SnapToFloorBelow(barrel);

            UpgradeToxicMistVisuals();
            WireSceneArtAndParallax(
                root,
                useVariantGround: false,
                "Backgrounds/ForestRuinsBg_01.png",
                "Backgrounds/ForestRuinsBg_02.png",
                "Backgrounds/ForestRuinsBg_03.png",
                "Backgrounds/ForestRuinsBg_04.png");

            RepairMisplacedOpenDoor("SealedDoor_Forest_SubExit", pos => pos.x < 100f, new Vector3(189f, -0.6f, 0f));

            SnapAllExpansionGroundedObjects(root);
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
            AssignVariantSprites(bomber, 4, "Enemies/WingedHarbinger_01.png", "Enemies/WingedHarbinger_02.png");

            GameObject eliteWeaver = CreateEnemy<VeilWeaver>(root, "Enemy_Elite_VeilWeaver_Caverns", new Vector3(112f, 2.5f, 0f), flying: false);
            AssignVariantSprites(eliteWeaver, 4, "Enemies/VeilWeaver_01.png", "Enemies/VeilWeaver_02.png");
            ApplyElite(eliteWeaver, EliteAffix.PhaseShift, EliteAffix.ToxicTrail);

            GameObject brute = CreateEnemy<AbyssalBrute>(root, "Enemy_AbyssalBrute_Caverns", new Vector3(118f, 2.5f, 0f), flying: false, size: new Vector2(1.6f, 2.2f));
            AssignVariantSprites(brute, 4, "Enemies/AbyssalBrute_01.png", "Enemies/AbyssalBrute_02.png");

            GameObject ashBoss = CreateEnemy<AshWeaverBoss>(root, "Boss_AshWeaver", new Vector3(152f, 3.8f, 0f), flying: true, size: new Vector2(2.0f, 2.6f));
            AssignSingleSprite(ashBoss, 4, "Bosses/AshWeaverBoss_01.png");

            GameObject obeliskC = CreateDecorativeProp(root, "Prop_RuneObelisk_Caverns", "Props_Traps/RuneObelisk_02.png", new Vector3(-6f, 2f, 0f), 2);
            SnapToFloorBelow(obeliskC);
            GameObject chestC = CreateDecorativeProp(root, "Prop_IronChest_Caverns", "Props_Traps/IronChest_01.png", new Vector3(53f, 3f, 0f), 2);
            SnapToFloorBelow(chestC);

            UpgradeToxicMistVisuals();
            WireSceneArtAndParallax(
                root,
                useVariantGround: true,
                "Backgrounds/LamentCavernsBg_01.png",
                "Backgrounds/LamentCavernsBg_02.png",
                "Backgrounds/LamentCavernsBg_03.png",
                "Backgrounds/LamentCavernsBg_04.png");

            SnapAllExpansionGroundedObjects(root);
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
            AssignVariantSprites(brood, 4, "Enemies/CinderBroodmother_01.png", "Enemies/CinderBroodmother_02.png");

            GameObject eliteBrute = CreateEnemy<AbyssalBrute>(root, "Enemy_Elite_AbyssalBrute_Tower", new Vector3(-4f, 72.3f, 0f), flying: false, size: new Vector2(1.6f, 2.2f));
            AssignVariantSprites(eliteBrute, 4, "Enemies/AbyssalBrute_01.png", "Enemies/AbyssalBrute_02.png");
            ApplyElite(eliteBrute, EliteAffix.Vampiric, EliteAffix.Frenzied);

            GameObject wispTower = CreateEnemy<WispKamikaze>(root, "Enemy_WispKamikaze_Tower", new Vector3(2f, 74.5f, 0f), flying: true);
            AssignVariantSprites(wispTower, 4, "Enemies/WispKamikaze_01.png", "Enemies/WispKamikaze_02.png", "Enemies/WispKamikaze_03.png", "Enemies/WispKamikaze_04.png");

            GameObject primevalBoss = CreateEnemy<PrimevalEchoBoss>(root, "Boss_PrimevalEcho", new Vector3(1f, 102.5f, 0f), flying: true, size: new Vector2(2.0f, 2.8f));
            AssignSingleSprite(primevalBoss, 4, "Bosses/PrimevalEchoBoss_01.png");

            GameObject urnT = CreateDecorativeProp(root, "Prop_AshenUrn_Tower", "Props_Traps/AshenUrn_01.png", new Vector3(-6f, 2f, 0f), 2);
            SnapToFloorBelow(urnT);
            GameObject keyT = CreateDecorativeProp(root, "Prop_RunicKey_Tower", "Props_Traps/RunicSkullKey_01.png", new Vector3(7f, 40f, 0f), 3);
            SnapToFloorBelow(keyT);

            RepairMisplacedOpenDoor("SealedDoor_Tower_Gate1", pos => pos.y < 76.5f, new Vector3(5.5f, 77.5f, 0f));
            RepairMisplacedOpenDoor("SealedDoor_Tower_Gate2", pos => pos.y < 98.5f, new Vector3(-8.5f, 99.0f, 0f));

            UpgradeToxicMistVisuals();
            WireSceneArtAndParallax(
                root,
                useVariantGround: true,
                "Backgrounds/JudgmentTowerBg_01.png",
                "Backgrounds/JudgmentTowerBg_02.png",
                "Backgrounds/JudgmentTowerBg_03.png",
                "Backgrounds/JudgmentTowerBg_04.png");

            SnapAllExpansionGroundedObjects(root);
            EditorSceneManager.SaveScene(scene);
        }

        private static void UpgradeToxicMistVisuals()
        {
            // Collect all horizontal Floor_* bounds (excluding Subsoil_* and narrow islands inside pits)
            var floorBounds = new System.Collections.Generic.List<Bounds>();
            foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
            {
                if (sr == null) continue;
                if (sr.gameObject.name.StartsWith("Floor_", System.StringComparison.OrdinalIgnoreCase) && sr.bounds.size.x >= 8f)
                {
                    floorBounds.Add(sr.bounds);
                }
            }

            ToxicMist[] mists = Object.FindObjectsByType<ToxicMist>(FindObjectsInactive.Include);
            foreach (ToxicMist mist in mists)
            {
                if (mist == null) continue;

                SpriteRenderer mistSr = mist.GetComponent<SpriteRenderer>();
                BoxCollider2D mistCol = mist.GetComponent<BoxCollider2D>();
                float rawWidth = mistSr != null
                    ? Mathf.Abs(mistSr.size.x * mist.transform.lossyScale.x)
                    : (mistCol != null ? Mathf.Abs(mistCol.size.x * mist.transform.lossyScale.x) : 12f);
                float rawHeight = mistSr != null
                    ? Mathf.Clamp(Mathf.Abs(mistSr.size.y * mist.transform.lossyScale.y), 1.2f, 2.4f)
                    : 1.8f;

                float centerX = mist.transform.position.x;
                float leftWallX = float.NegativeInfinity;
                float rightWallX = float.PositiveInfinity;
                float minFlankFloorTopY = float.PositiveInfinity;

                foreach (Bounds fb in floorBounds)
                {
                    // Skip floors that sit high above or directly over/under a wide abyss without flanking it
                    if (fb.max.y < mist.transform.position.y - 1f) continue;

                    if (fb.max.x <= centerX && fb.max.x > leftWallX)
                    {
                        leftWallX = fb.max.x;
                        minFlankFloorTopY = Mathf.Min(minFlankFloorTopY, fb.max.y);
                    }
                    if (fb.min.x >= centerX && fb.min.x < rightWallX)
                    {
                        rightWallX = fb.min.x;
                        minFlankFloorTopY = Mathf.Min(minFlankFloorTopY, fb.max.y);
                    }
                }

                float finalX = centerX;
                float finalWidth = Mathf.Clamp(rawWidth, 4f, 60f);
                if (!float.IsNegativeInfinity(leftWallX) && !float.IsPositiveInfinity(rightWallX) && rightWallX > leftWallX + 1.5f)
                {
                    finalX = (leftWallX + rightWallX) * 0.5f;
                    finalWidth = Mathf.Max(2f, (rightWallX - leftWallX) - 0.1f);
                }

                float finalY = mist.transform.position.y;
                if (!float.IsPositiveInfinity(minFlankFloorTopY) && finalY + rawHeight * 0.5f > minFlankFloorTopY - 0.2f)
                {
                    finalY = minFlankFloorTopY - 0.2f - rawHeight * 0.5f;
                }

                mist.transform.position = new Vector3(finalX, finalY, mist.transform.position.z);
                mist.transform.localScale = Vector3.one;

                if (mistCol != null)
                {
                    mistCol.isTrigger = true;
                    mistCol.offset = Vector2.zero;
                    mistCol.size = new Vector2(finalWidth, rawHeight * 0.78f);
                }

                ToxicMistSurface oldSurface = mist.GetComponent<ToxicMistSurface>();
                if (oldSurface != null)
                {
                    Object.DestroyImmediate(oldSurface);
                }

                AcidPoolVisual acidVisual = mist.GetComponent<AcidPoolVisual>();
                if (acidVisual == null)
                {
                    acidVisual = mist.gameObject.AddComponent<AcidPoolVisual>();
                }
                acidVisual.Configure(new Vector2(finalWidth, rawHeight), -2);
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
            AssignVariantSprites(go, 3, "Props_Traps/RelicPedestal_01.png", "Props_Traps/RelicPedestal_02.png");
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
            AssignVariantSprites(go, 3, "Props_Traps/SoulVial_01.png", "Props_Traps/SoulVial_02.png");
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
                    sr.sortingLayerName = "Default";
                    sr.sortingOrder = 6;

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

        private static void WireSceneArtAndParallax(Transform root, bool useVariantGround, params string[] bgRelativePaths)
        {
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = new Color(0.05f, 0.06f, 0.09f, 1f);
            }

            // Replace old ground/platform sprites (platform_tile, cavern_tile) with Art/Sprites tiles
            // Keep vertical walls with uniform dark obsidian stone instead of repeated moss grass strips.
            Sprite groundTile = LoadArtSprite(useVariantGround ? "Tiles_Platforms/ForestGroundTile_02.png" : "Tiles_Platforms/ForestGroundTile_01.png");
            Sprite platTile = LoadArtSprite(useVariantGround ? "Tiles_Platforms/FloatingMossPlatform_02.png" : "Tiles_Platforms/FloatingMossPlatform_01.png");
            Sprite obsidianWallSprite = GetOrCreateObsidianStoneSprite();
            Sprite stoneWallDark = LoadArtSprite("Tiles_Platforms/StoneWall_Dark.png");
            int wallGroundLayer = LayerMask.NameToLayer("Ground");
            foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
            {
                if (sr == null || sr.sprite == null) continue;
                string sName = sr.sprite.name;
                bool isLeftBoundaryWall = sr.gameObject.name.Equals("Wall_Left", System.StringComparison.OrdinalIgnoreCase)
                    || sr.gameObject.name.Equals("Wall_Cavern_Left", System.StringComparison.OrdinalIgnoreCase)
                    || sr.gameObject.name.Equals("Wall_Tower_Left", System.StringComparison.OrdinalIgnoreCase);

                if (isLeftBoundaryWall || sName == "platform_tile" || sName == "cavern_tile" ||
                    sName.StartsWith("ForestGroundTile") || sName.StartsWith("FloatingMossPlatform"))
                {
                    bool isVerticalWall = sr.gameObject.name.IndexOf("Wall", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || sr.size.y > sr.size.x * 1.5f;
                    sr.sortingLayerName = "Default";
                    sr.sortingOrder = 0;

                    if (isLeftBoundaryWall && stoneWallDark != null)
                    {
                        float currentWidth = sr.drawMode == SpriteDrawMode.Tiled ? sr.size.x : sr.bounds.size.x;
                        float innerRightX = sr.transform.position.x + currentWidth * 0.5f;
                        const float expandedWidth = 10.0f;

                        sr.sprite = stoneWallDark;
                        sr.drawMode = SpriteDrawMode.Tiled;
                        sr.tileMode = SpriteTileMode.Continuous;
                        sr.color = Color.white;
                        sr.size = new Vector2(expandedWidth, sr.size.y);
                        sr.transform.position = new Vector3(innerRightX - expandedWidth * 0.5f, sr.transform.position.y, sr.transform.position.z);

                        if (wallGroundLayer >= 0) sr.gameObject.layer = wallGroundLayer;
                        if (sr.TryGetComponent<BoxCollider2D>(out var wallCol))
                        {
                            wallCol.isTrigger = false;
                            wallCol.offset = Vector2.zero;
                            wallCol.size = sr.size;
                        }
                    }
                    else if (isVerticalWall)
                    {
                        if (obsidianWallSprite != null)
                        {
                            sr.sprite = obsidianWallSprite;
                            sr.drawMode = SpriteDrawMode.Tiled;
                            sr.color = Color.white;
                        }
                    }
                    else
                    {
                        bool isThinPlatform = !sr.gameObject.name.StartsWith("Floor", System.StringComparison.OrdinalIgnoreCase)
                            && sr.size.y < 1.5f;
                        Sprite replacement = isThinPlatform ? platTile : groundTile;
                        if (replacement != null)
                        {
                            sr.sprite = replacement;
                            sr.drawMode = SpriteDrawMode.Tiled;
                            if (sr.TryGetComponent<BoxCollider2D>(out var boxCol))
                            {
                                sr.size = new Vector2(
                                    Mathf.Max(sr.size.x, boxCol.size.x),
                                    Mathf.Max(sr.size.y, boxCol.size.y));
                            }
                            sr.color = Color.white;
                            sr.sortingOrder = 0;
                            Debug.Log($"[PlatformAudit] {sr.gameObject.name}: sprite={sr.sprite.name}, drawMode={sr.drawMode}, size={sr.size}, scale={sr.transform.localScale}, order={sr.sortingOrder}, tex={(sr.sprite.texture != null ? sr.sprite.texture.name : "null")}");
                        }
                    }
                }
            }

            // Remove legacy procedural parallax backgrounds
            foreach (ParallaxBackground oldBg in Object.FindObjectsByType<ParallaxBackground>(FindObjectsInactive.Include))
            {
                if (oldBg != null && oldBg.gameObject.name.StartsWith("Parallax_bg_", System.StringComparison.OrdinalIgnoreCase))
                {
                    Object.DestroyImmediate(oldBg.gameObject);
                }
            }

            PlayerController2D player = Object.FindAnyObjectByType<PlayerController2D>(FindObjectsInactive.Include);
            if (player != null)
            {
                AssignSingleSprite(player.gameObject, 5, "Characters/Lumen_01.png");
                EnsureProceduralAnimator(player.gameObject);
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
                AssignSingleSprite(guardian.gameObject, 3, "Props_Traps/SkeletalCrow_01.png");
                SnapToFloorBelow(guardian.gameObject);
            }

            GreaterShadowBoss greaterBoss = Object.FindAnyObjectByType<GreaterShadowBoss>(FindObjectsInactive.Include);
            if (greaterBoss != null)
            {
                AssignSingleSprite(greaterBoss.gameObject, 4, "Bosses/GreaterShadowBoss_01.png");
            }

            foreach (LesserShadow ls in Object.FindObjectsByType<LesserShadow>(FindObjectsInactive.Include))
            {
                AssignSingleSprite(ls.gameObject, 4, "Enemies/LesserShadow_01.png");
            }

            foreach (Corruptor cor in Object.FindObjectsByType<Corruptor>(FindObjectsInactive.Include))
            {
                AssignSingleSprite(cor.gameObject, 4, "Enemies/Corruptor_01.png");
            }

            foreach (ShadowSentinel sent in Object.FindObjectsByType<ShadowSentinel>(FindObjectsInactive.Include))
            {
                AssignVariantSprites(sent.gameObject, 4, "Enemies/ShadowSentinel_01.png", "Enemies/ShadowSentinel_02.png");
            }

            foreach (BlueLantern lantern in Object.FindObjectsByType<BlueLantern>(FindObjectsInactive.Include))
            {
                AssignVariantSprites(lantern.gameObject, 3, "Props_Traps/BlueLantern_01.png", "Props_Traps/BlueLantern_02.png");
                SnapToFloorBelow(lantern.gameObject);
            }

            foreach (MemoryFragment frag in Object.FindObjectsByType<MemoryFragment>(FindObjectsInactive.Include))
            {
                AssignVariantSprites(frag.gameObject, 3,
                    "Props_Traps/MemoryFragment_01.png",
                    "Props_Traps/MemoryFragment_02.png",
                    "Props_Traps/MemoryCrystal_01.png");
            }

            foreach (SealedDoor door in Object.FindObjectsByType<SealedDoor>(FindObjectsInactive.Include))
            {
                AssignVariantSprites(door.gameObject, 2, "Props_Traps/SealedDoor_01.png", "Props_Traps/SealedDoor_02.png");
                if (!door.IsOpen)
                {
                    SnapToFloorBelow(door.gameObject);
                }
            }

            foreach (SpikeTrap spike in Object.FindObjectsByType<SpikeTrap>(FindObjectsInactive.Include))
            {
                AssignVariantSprites(spike.gameObject, 2, "Props_Traps/StoneSpikes_01.png", "Props_Traps/StoneSpikes_02.png");
            }

            VFXManager vfx = Object.FindAnyObjectByType<VFXManager>(FindObjectsInactive.Include);
            if (vfx != null)
            {
                vfx.ConfigureArtSprites(LoadArtSprite("VFX/ArcaneBurstVfx_01.png"));
            }

            foreach (EnemyBase enemy in Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include))
            {
                EnsureProceduralAnimator(enemy.gameObject);
            }

            // Remove any leftover debug/placeholder objects
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t == null) continue;
                string n = t.gameObject.name;
                if (n.IndexOf("Placeholder", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("TestBox", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || (n.IndexOf("Debug", System.StringComparison.OrdinalIgnoreCase) >= 0 && t.GetComponent<SpriteRenderer>() != null))
                {
                    Object.DestroyImmediate(t.gameObject);
                }
            }

            // Add dark solid subsoil fill + solid BoxCollider2D below every horizontal Floor_*
            // while respecting any playable route/collectible/enemy/acid underneath.
            Sprite subsoilTile = LoadArtSprite("Tiles_Platforms/ObsidianWall_01.png");
            int groundLayer = LayerMask.NameToLayer("Ground");
            PhysicsMaterial2D zeroFrictionMat = GetOrCreateZeroFrictionMaterial();

            float levelMinX = float.PositiveInfinity;
            float levelMaxX = float.NegativeInfinity;
            float lowestFloorY = float.PositiveInfinity;

            var lowerObstacleBounds = new System.Collections.Generic.List<(Bounds bounds, bool isAcid)>();
            foreach (ToxicMist mist in Object.FindObjectsByType<ToxicMist>(FindObjectsInactive.Include))
            {
                if (mist == null) continue;
                SpriteRenderer msr = mist.GetComponent<SpriteRenderer>();
                if (msr == null) continue;
                Vector2 half = msr.size * 0.5f;
                lowerObstacleBounds.Add((new Bounds(mist.transform.position, new Vector3(half.x * 2f, half.y * 2f, 0.2f)), true));
            }
            foreach (SpriteRenderer srCheck in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
            {
                if (srCheck == null) continue;
                string gName = srCheck.gameObject.name;
                if (gName.StartsWith("Floor_", System.StringComparison.OrdinalIgnoreCase)
                    || gName.StartsWith("Plat_", System.StringComparison.OrdinalIgnoreCase)
                    || gName.StartsWith("MovingPlat", System.StringComparison.OrdinalIgnoreCase))
                {
                    lowerObstacleBounds.Add((srCheck.bounds, false));
                }
            }
            foreach (EnemyBase en in Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include))
            {
                if (en != null) lowerObstacleBounds.Add((new Bounds(en.transform.position, new Vector3(1.5f, 1.8f, 0.2f)), false));
            }
            foreach (RelicPickup rp in Object.FindObjectsByType<RelicPickup>(FindObjectsInactive.Include))
            {
                if (rp != null) lowerObstacleBounds.Add((new Bounds(rp.transform.position, new Vector3(1.5f, 1.5f, 0.2f)), false));
            }
            foreach (MemoryFragment mf in Object.FindObjectsByType<MemoryFragment>(FindObjectsInactive.Include))
            {
                if (mf != null) lowerObstacleBounds.Add((new Bounds(mf.transform.position, new Vector3(1.5f, 1.5f, 0.2f)), false));
            }
            foreach (BlueLantern bl in Object.FindObjectsByType<BlueLantern>(FindObjectsInactive.Include))
            {
                if (bl != null) lowerObstacleBounds.Add((new Bounds(bl.transform.position, new Vector3(1.5f, 1.8f, 0.2f)), false));
            }

            if (subsoilTile != null)
            {
                foreach (SpriteRenderer floorSr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
                {
                    if (floorSr == null || !floorSr.gameObject.name.StartsWith("Floor_", System.StringComparison.OrdinalIgnoreCase)) continue;
                    Bounds fb = floorSr.bounds;
                    if (fb.size.x < 1f) continue;

                    levelMinX = Mathf.Min(levelMinX, fb.min.x);
                    levelMaxX = Mathf.Max(levelMaxX, fb.max.x);
                    lowestFloorY = Mathf.Min(lowestFloorY, fb.min.y);

                    float subMinX = fb.min.x;
                    float subMaxX = fb.max.x;
                    float fillDepth = 14f;
                    foreach (var entry in lowerObstacleBounds)
                    {
                        Bounds b = entry.bounds;
                        if (Vector2.Distance(b.center, fb.center) < 0.1f && Mathf.Abs(b.size.x - fb.size.x) < 0.1f) continue;
                        float overlapMin = Mathf.Max(subMinX, b.min.x);
                        float overlapMax = Mathf.Min(subMaxX, b.max.x);
                        float overlapWidth = overlapMax - overlapMin;
                        if (overlapWidth > 0.1f && b.max.y < fb.min.y)
                        {
                            // If a lower route only clips <= 1.5u at one edge (e.g., Floor_Forest_RuinsOut over Floor_Forest_SubAmbush),
                            // trim that edge of Subsoil so the rest of the floor stays sealed down to -14u.
                            if (!entry.isAcid && overlapWidth <= 1.5f && (subMaxX - subMinX) > 4f)
                            {
                                if (Mathf.Abs(overlapMin - subMinX) < 0.25f) subMinX = overlapMax + 0.05f;
                                else if (Mathf.Abs(overlapMax - subMaxX) < 0.25f) subMaxX = overlapMin - 0.05f;
                                continue;
                            }
                            float clearance = entry.isAcid ? 0.25f : 5.0f;
                            float allowed = (fb.min.y - b.max.y) - clearance;
                            fillDepth = Mathf.Min(fillDepth, Mathf.Max(0f, allowed));
                        }
                    }
                    float subWidth = subMaxX - subMinX;
                    if (fillDepth < 0.25f || subWidth < 0.5f) continue;

                    GameObject subGo = new GameObject($"Subsoil_{floorSr.gameObject.name}");
                    subGo.transform.SetParent(root, false);
                    if (groundLayer >= 0) subGo.layer = groundLayer;
                    subGo.transform.position = new Vector3((subMinX + subMaxX) * 0.5f, fb.min.y - fillDepth * 0.5f, 0f);
                    SpriteRenderer subSr = subGo.AddComponent<SpriteRenderer>();
                    subSr.sprite = subsoilTile;
                    subSr.drawMode = SpriteDrawMode.Tiled;
                    subSr.size = new Vector2(subWidth, fillDepth);
                    subSr.color = new Color(0.20f, 0.18f, 0.23f, 1f);
                    subSr.sortingLayerName = "Default";
                    subSr.sortingOrder = -1;

                    BoxCollider2D subCol = subGo.AddComponent<BoxCollider2D>();
                    subCol.isTrigger = false;
                    subCol.offset = Vector2.zero;
                    subCol.size = subSr.size;
                    if (zeroFrictionMat != null) subCol.sharedMaterial = zeroFrictionMat;
                }
            }

            if (!float.IsPositiveInfinity(levelMinX) && !float.IsPositiveInfinity(lowestFloorY))
            {
                GameObject killGo = new GameObject("FallKillZone_VoidSafety");
                killGo.transform.SetParent(root, false);
                float spanWidth = Mathf.Max(40f, (levelMaxX - levelMinX) + 48f);
                killGo.transform.position = new Vector3((levelMinX + levelMaxX) * 0.5f, lowestFloorY - 7.5f, 0f);
                BoxCollider2D killCol = killGo.AddComponent<BoxCollider2D>();
                killCol.isTrigger = true;
                killCol.size = new Vector2(spanWidth, 4f);
                killGo.AddComponent<FallKillZone>();
            }

            bool isVerticalTower = string.Equals(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "TorreonDelJuicio", System.StringComparison.Ordinal);
            Vector2 parallaxSize = isVerticalTower ? new Vector2(220f, 90f) : new Vector2(360f, 22f);

            for (int i = 0; i < bgRelativePaths.Length; i++)
            {
                Sprite bg = LoadArtSprite(bgRelativePaths[i]);
                if (bg == null) continue;

                GameObject bgGo = new GameObject($"Parallax_Art_{i + 1:00}");
                bgGo.transform.SetParent(root, false);
                float zPos = 18f - i * 1.5f;
                bgGo.transform.position = new Vector3(0f, 1.5f, zPos);
                bgGo.transform.localScale = new Vector3(1.6f, 1.6f, 1f);

                SpriteRenderer sr = bgGo.AddComponent<SpriteRenderer>();
                sr.sprite = bg;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = parallaxSize;
                sr.sortingLayerName = "Default";
                sr.sortingOrder = -50 + i * 8;

                ParallaxBackground pb = bgGo.AddComponent<ParallaxBackground>();
                float factorX = 0.88f - i * 0.14f;
                float factorY = 0.35f - i * 0.05f;
                pb.Configure(factorX, factorY, new Vector3(0f, 1.5f, zPos));
            }

            Sprite[] validGroundTiles = useVariantGround
                ? LoadArtSprites("Tiles_Platforms/ForestGroundTile_01.png", "Tiles_Platforms/ForestGroundTile_02.png")
                : LoadArtSprites("Tiles_Platforms/ForestGroundTile_01.png");
            Sprite validPlatTile = LoadArtSprite("Tiles_Platforms/FloatingMossPlatform_01.png");
            AuditAndRepairSolidColliders(
                validGroundTiles != null && validGroundTiles.Length > 0 ? validGroundTiles[0] : null,
                validPlatTile);
        }

        private static void AuditAndRepairSolidColliders(Sprite fallbackFloorTile, Sprite fallbackPlatTile)
        {
            Physics2D.SyncTransforms();
            Collider2D[] allCols = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude);
            foreach (Collider2D col in allCols)
            {
                if (col == null || !col.enabled || col.isTrigger) continue;
                GameObject go = col.gameObject;
                if (go.GetComponent<PlayerController2D>() != null || go.GetComponent<EnemyBase>() != null) continue;
                if (go.name == "Wall_Left" || go.name == "Wall_Right" || go.name.StartsWith("Ceiling", System.StringComparison.OrdinalIgnoreCase)) continue;

                SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
                bool hasVisibleSr = sr != null && sr.enabled && sr.sprite != null && sr.color.a > 0.05f;
                if (!hasVisibleSr)
                {
                    Debug.LogWarning($"[ColliderAudit][Caso A] Solid collider without visible sprite: {go.name} pos={go.transform.position} size={col.bounds.size}");
                    bool isPlatform = go.name.StartsWith("Plat_", System.StringComparison.OrdinalIgnoreCase)
                        || go.name.StartsWith("Floor_", System.StringComparison.OrdinalIgnoreCase)
                        || go.name.StartsWith("MovingPlat_", System.StringComparison.OrdinalIgnoreCase);
                    if (isPlatform)
                    {
                        if (sr == null) sr = go.AddComponent<SpriteRenderer>();
                        bool isFloor = go.name.StartsWith("Floor_", System.StringComparison.OrdinalIgnoreCase);
                        sr.sprite = isFloor ? fallbackFloorTile : fallbackPlatTile;
                        sr.drawMode = SpriteDrawMode.Tiled;
                        sr.size = col.bounds.size;
                        sr.color = Color.white;
                        sr.enabled = true;
                        sr.sortingLayerName = "Default";
                        sr.sortingOrder = 0;
                    }
                    else
                    {
                        col.enabled = false;
                        continue;
                    }
                }

                if (col is BoxCollider2D box && sr != null && sr.sprite != null)
                {
                    Bounds cb = box.bounds;
                    Bounds sb = sr.bounds;
                    bool misaligned = cb.max.y > sb.max.y + 0.15f
                        || Mathf.Abs(cb.size.x - sb.size.x) > 0.25f
                        || Mathf.Abs(cb.size.y - sb.size.y) > 0.25f
                        || Mathf.Abs(cb.center.x - sb.center.x) > 0.15f
                        || Mathf.Abs(cb.center.y - sb.center.y) > 0.15f;
                    if (misaligned)
                    {
                        Vector3 lossy = go.transform.lossyScale;
                        float sx = Mathf.Max(0.001f, Mathf.Abs(lossy.x));
                        float sy = Mathf.Max(0.001f, Mathf.Abs(lossy.y));
                        Vector3 localCenter = go.transform.InverseTransformPoint(sb.center);
                        box.offset = new Vector2(localCenter.x, localCenter.y);
                        box.size = new Vector2(sb.size.x / sx, sb.size.y / sy);
                        Physics2D.SyncTransforms();
                        Debug.Log($"[ColliderAudit][Caso B] Resynced BoxCollider2D on {go.name} to SpriteRenderer bounds={sb}.");
                    }
                }
            }
        }

        private static GameObject CreateDecorativeProp(Transform root, string name, string relativePath, Vector3 position, int sortingOrder)
        {
            Sprite sp = LoadArtSprite(relativePath);
            if (sp == null) return null;
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static PhysicsMaterial2D GetOrCreateZeroFrictionMaterial()
        {
            const string folder = "Assets/_Project/Physics";
            const string path = folder + "/SubsoilNoFriction.physicsMaterial2D";
            PhysicsMaterial2D existing = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Physics");
            }
            var mat = new PhysicsMaterial2D("SubsoilNoFriction")
            {
                friction = 0f,
                bounciness = 0f
            };
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static void EnsureProceduralAnimator(GameObject go)
        {
            if (go == null) return;
            if (go.GetComponent<ProceduralSpriteAnimator>() == null)
            {
                go.AddComponent<ProceduralSpriteAnimator>();
            }
        }

        private static void RepairMisplacedOpenDoor(string doorName, System.Predicate<Vector3> isMisplaced, Vector3 expectedOpenPos)
        {
            GameObject doorGo = GameObject.Find(doorName);
            if (doorGo != null && isMisplaced(doorGo.transform.position))
            {
                doorGo.transform.position = expectedOpenPos;
            }
        }

        private static void SnapAllExpansionGroundedObjects(Transform root)
        {
            if (root == null) return;
            foreach (RelicPickup relic in root.GetComponentsInChildren<RelicPickup>(true))
            {
                SnapToFloorBelow(relic.gameObject);
            }
            foreach (EnemyBase enemy in root.GetComponentsInChildren<EnemyBase>(true))
            {
                Rigidbody2D rb = enemy.GetComponent<Rigidbody2D>();
                if (rb != null && rb.gravityScale <= 0.01f) continue;
                SnapToFloorBelow(enemy.gameObject);
            }
        }

        public static bool SnapToFloorBelow(GameObject go, float maxDrop = 16f)
        {
            if (go == null) return false;

            Physics2D.SyncTransforms();
            Vector3 pos = go.transform.position;
            float bestFloorY = float.NegativeInfinity;

            Collider2D[] allCols = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude);
            foreach (Collider2D col in allCols)
            {
                if (col == null || col.isTrigger) continue;
                if (col.gameObject == go || col.transform.IsChildOf(go.transform)) continue;
                if (col.GetComponent<EnemyBase>() != null ||
                    col.GetComponent<PlayerController2D>() != null ||
                    col.GetComponent<BlueLantern>() != null ||
                    col.GetComponent<SealedDoor>() != null ||
                    col.GetComponent<SpikeTrap>() != null ||
                    col.GetComponent<ToxicMist>() != null ||
                    col.GetComponent<RelicPickup>() != null)
                {
                    continue;
                }

                Bounds b = col.bounds;
                if (pos.x >= b.min.x - 0.25f && pos.x <= b.max.x + 0.25f)
                {
                    if (b.max.y <= pos.y + 1.5f && (pos.y - b.max.y) <= maxDrop)
                    {
                        if (b.max.y > bestFloorY)
                        {
                            bestFloorY = b.max.y;
                        }
                    }
                }
            }

            if (float.IsNegativeInfinity(bestFloorY))
            {
                return false;
            }

            // SpriteImportConfigurator places the pivot on the opaque base pixels, so align transform.position.y directly to floorY.
            go.transform.position = new Vector3(pos.x, bestFloorY, pos.z);
            Physics2D.SyncTransforms();
            return true;
        }

        private static void AssignSingleSprite(GameObject go, int sortingOrder, string relativePath)
        {
            if (go == null) return;
            Sprite sp = LoadArtSprite(relativePath);
            if (sp == null) return;
            DisableLegacyAnimators(go);
            SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = sortingOrder;
        }

        private static void AssignVariantSprites(GameObject go, int sortingOrder, params string[] relativePaths)
        {
            if (go == null) return;
            Sprite[] sprites = LoadArtSprites(relativePaths);
            if (sprites.Length == 0) return;

            DisableLegacyAnimators(go);
            SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprites[0];
            sr.sortingLayerName = "Default";
            sr.sortingOrder = sortingOrder;

            SpriteVariantSelector selector = go.GetComponent<SpriteVariantSelector>();
            if (selector == null) selector = go.AddComponent<SpriteVariantSelector>();
            selector.Configure(sprites);
        }

        private static void SetSortingOrder(GameObject go, int sortingOrder)
        {
            if (go == null) return;
            SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingLayerName = "Default";
                sr.sortingOrder = sortingOrder;
            }
        }

        private static Sprite GetOrCreateObsidianStoneSprite()
        {
            const string obsidianPath = "Assets/Art/Sprites/Tiles_Platforms/ObsidianWall_01.png";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(obsidianPath);
            if (existing != null) return existing;

            Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            Color baseCol = new Color(0.075f, 0.082f, 0.110f, 1f);
            Color veinCol = new Color(0.110f, 0.120f, 0.160f, 1f);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    bool vein = ((x + y * 2) % 13 == 0) || ((x * 3 + y) % 17 == 0);
                    tex.SetPixel(x, y, vein ? veinCol : baseCol);
                }
            }
            tex.Apply();

            string fullPath = System.IO.Path.GetFullPath(obsidianPath);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath));
            System.IO.File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(obsidianPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(obsidianPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.spritePixelsPerUnit = 32f;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(obsidianPath);
        }

        private static void DisableLegacyAnimators(GameObject go)
        {
            if (go == null) return;
            foreach (Animator anim in go.GetComponentsInChildren<Animator>(true))
            {
                if (anim != null) anim.enabled = false;
            }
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
