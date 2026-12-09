#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MementoMori.Environment;

namespace MementoMori.EditorTools
{
    /// <summary>
    /// Configura los sprites ambientales propios de cada escenario y decora
    /// de forma idempotente CavernasDelLamento (Escenario 2) y TorreonDelJuicio (Escenario 3)
    /// manteniendo cada escena 100% separada visualmente y sin tocar gameplay.
    /// </summary>
    public static class EnvironmentArtBuilder
    {
        private const string EnvSpritesPath = "Assets/_Project/Sprites/Environment";
        private const string VfxSpritesPath = "Assets/_Project/Sprites/VFX";
        private const string SceneForest = "Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity";
        private const string SceneCaverns = "Assets/_Project/Scenes/CavernasDelLamento.unity";
        private const string SceneTower = "Assets/_Project/Scenes/TorreonDelJuicio.unity";

        private const string ForestArtRoot = "EnvironmentArt_Bosque";
        private const string CavernsArtRoot = "EnvironmentArt_Cavernas";
        private const string TowerArtRoot = "EnvironmentArt_Torreon";

        [MenuItem("Memento Mori/World/Decorate Caverns & Tower Visuals")]
        public static void DecorateCavernsAndTower()
        {
            ConfigureEnvironmentSprites();
            FixForestPlatformsAndDoors();
            DecorateCavernsScene();
            DecorateTowerScene();
            Debug.Log("[EnvironmentArtBuilder] Escenario 1 (bloques/puerta), Escenario 2 (Cavernas) y Escenario 3 (Torreón) actualizados.");
        }

        private static void ConfigureEnvironmentSprites()
        {
            string[] spriteNames =
            {
                "bg_caverns.png",
                "bg_caverns_mid.png",
                "cavern_wall_tile.png",
                "cavern_pillar.png",
                "cavern_arch.png",
                "cavern_crystal_cluster.png",
                "cavern_stalactite.png",
                "tower_tile.png",
                "tower_wall_tile.png",
                "bg_tower.png",
                "bg_tower_mid.png",
                "tower_pillar.png",
                "tower_arch.png",
                "tower_banner.png",
                "tower_brazier.png",
                "tower_chain.png",
                "platform_rim_pixel.png",
                "forest_wall_tile.png"
            };

            AssetDatabase.Refresh();
            foreach (string fileName in spriteNames)
            {
                string path = $"{EnvSpritesPath}/{fileName}";
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (!Mathf.Approximately(importer.spritePixelsToUnits, 24f))
                {
                    importer.spritePixelsToUnits = 24f;
                    changed = true;
                }
                if (importer.filterMode != FilterMode.Point)
                {
                    importer.filterMode = FilterMode.Point;
                    changed = true;
                }

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteMeshType != SpriteMeshType.FullRect)
                {
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
            AssetDatabase.Refresh();
        }

        private static void FixForestPlatformsAndDoors()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneForest, OpenSceneMode.Single);
            Transform root = ResetArtRoot(scene, ForestArtRoot);

            GameObject subExit = GameObject.Find("SealedDoor_Forest_SubExit");
            if (subExit != null && subExit.transform.position.sqrMagnitude < 0.1f)
            {
                subExit.transform.position = new Vector3(189f, 0.4f, 0f);
                EditorUtility.SetDirty(subExit);
            }

            // Quitar franjas repetidas y solapamiento visual en Wall_Left / Wall_Right del Bosque
            Sprite forestWallTile = LoadEnv("forest_wall_tile.png");
            if (forestWallTile != null)
            {
                foreach (string wallName in new[] { "Wall_Left", "Wall_Right" })
                {
                    GameObject wall = GameObject.Find(wallName);
                    if (wall != null && wall.TryGetComponent(out SpriteRenderer wsr))
                    {
                        wsr.sprite = forestWallTile;
                        wsr.sortingOrder = 0;
                        EditorUtility.SetDirty(wsr);
                    }
                }
            }

            Sprite halo = AssetDatabase.LoadAssetAtPath<Sprite>($"{VfxSpritesPath}/glow_halo.png");
            EnhancePlatformsAndMovingPaths(root, halo, new Color(0.28f, 0.92f, 0.96f, 0.95f), new Color(0.45f, 0.9f, 1f, 0.95f));
            EditorSceneManager.SaveScene(scene);
        }

        private static void DecorateCavernsScene()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneCaverns, OpenSceneMode.Single);
            Transform root = ResetArtRoot(scene, CavernsArtRoot);

            Sprite cavernWallTile = LoadEnv("cavern_wall_tile.png");
            Sprite midBg = LoadEnv("bg_caverns_mid.png");
            Sprite pillar = LoadEnv("cavern_pillar.png");
            Sprite arch = LoadEnv("cavern_arch.png");
            Sprite crystal = LoadEnv("cavern_crystal_cluster.png");
            Sprite stalactite = LoadEnv("cavern_stalactite.png");
            Sprite halo = AssetDatabase.LoadAssetAtPath<Sprite>($"{VfxSpritesPath}/glow_halo.png");

            // Quitar franjas repetidas en muros verticales laterales
            if (cavernWallTile != null)
            {
                foreach (string wallName in new[] { "Wall_Cavern_Left", "Wall_Cavern_Right" })
                {
                    GameObject wall = GameObject.Find(wallName);
                    if (wall != null && wall.TryGetComponent(out SpriteRenderer wsr))
                    {
                        wsr.sprite = cavernWallTile;
                        EditorUtility.SetDirty(wsr);
                    }
                }
            }

            CreateParallaxProp(root, "Parallax_bg_caverns_mid", midBg, new Vector2(320f, 48f), 0.55f, 0.35f, new Vector3(0f, 0f, 6f), -8, new Color(0.9f, 0.85f, 1f, 0.85f));
            EnhancePlatformsAndMovingPaths(root, halo, new Color(0.72f, 0.45f, 1f, 0.95f), new Color(0.45f, 0.9f, 1f, 0.95f));

            float[] pillarXs = { -1f, 31f, 46f, 65f, 94f, 118f, 172f, 188f, 204f };
            float[] pillarTopYs = { 1.75f, 0.7f, 3.9f, -0.5f, 1.1f, 0f, -6.0f, -4.0f, -2.5f };
            for (int i = 0; i < pillarXs.Length; i++)
            {
                float height = 10f;
                CreateTiledProp(root, $"Cavern_SupportPillar_{i + 1}", pillar, new Vector3(pillarXs[i], pillarTopYs[i] - height * 0.5f, 0f), new Vector2(2f, height), -2, new Color(0.75f, 0.7f, 0.9f, 0.9f));
            }

            CreateProp(root, "Cavern_Arch_SealedDoor1", arch, new Vector3(152f, 2.7f, 0f), new Vector3(1.25f, 1.25f, 1f), -3, Color.white);
            CreateProp(root, "Cavern_Arch_CrystalLoop", arch, new Vector3(195f, 2.6f, 0f), new Vector3(1.25f, 1.25f, 1f), -3, Color.white);
            CreateProp(root, "Cavern_Arch_Portal", arch, new Vector3(229f, 2.8f, 0f), new Vector3(1.4f, 1.4f, 1f), -3, new Color(0.95f, 0.8f, 1f, 1f));

            for (int x = -6; x <= 228; x += 18)
            {
                float scale = 0.8f + (Mathf.Abs(x) % 5) * 0.12f;
                CreateProp(root, $"Cavern_Stalactite_{x}", stalactite, new Vector3(x, 10.5f, 0f), new Vector3(scale, scale, 1f), -2, new Color(0.8f, 0.75f, 0.95f, 0.85f));
            }

            Vector3[] crystalPositions =
            {
                new Vector3(-11.8f, 0.3f, 0f),
                new Vector3(52.5f, 1.3f, 0f),
                new Vector3(69f, 5.7f, 0f),
                new Vector3(112.5f, 1.8f, 0f),
                new Vector3(157.5f, 1.8f, 0f),
                new Vector3(169.5f, -4.4f, 0f),
                new Vector3(175.5f, -4.4f, 0f),
                new Vector3(187f, -2.4f, 0f),
                new Vector3(201f, -0.9f, 0f),
                new Vector3(220f, 1.8f, 0f)
            };
            for (int i = 0; i < crystalPositions.Length; i++)
            {
                CreateProp(root, $"Cavern_Crystal_{i + 1}", crystal, crystalPositions[i], Vector3.one * 0.9f, -1, Color.white);
                CreateGlow(root, $"Cavern_CrystalGlow_{i + 1}", halo, crystalPositions[i], new Color(0.65f, 0.35f, 1f, 0.3f), 2.4f, -4);
            }

            Vector3[] lanternPositions =
            {
                new Vector3(-10f, 0.6f, 0f),
                new Vector3(54f, 1.6f, 0f),
                new Vector3(114f, 2.1f, 0f),
                new Vector3(159f, 2.1f, 0f)
            };
            for (int i = 0; i < lanternPositions.Length; i++)
            {
                CreateGlow(root, $"Cavern_LanternGlow_{i + 1}", halo, lanternPositions[i], new Color(0.25f, 0.85f, 1f, 0.36f), 3.6f, -4);
            }

            CreateGlow(root, "Cavern_MistGlow_1", halo, new Vector3(35f, -4.0f, 0f), new Color(0.2f, 0.9f, 0.5f, 0.22f), 14f, -4);
            CreateGlow(root, "Cavern_MistGlow_2", halo, new Vector3(96f, -4.0f, 0f), new Color(0.2f, 0.9f, 0.5f, 0.22f), 12f, -4);
            CreateGlow(root, "Cavern_MistGlow_3", halo, new Vector3(186f, -7.5f, 0f), new Color(0.2f, 0.9f, 0.5f, 0.24f), 14f, -4);

            EditorSceneManager.SaveScene(scene);
        }

        private static void DecorateTowerScene()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneTower, OpenSceneMode.Single);
            Transform root = ResetArtRoot(scene, TowerArtRoot);

            Sprite towerTile = LoadEnv("tower_tile.png");
            Sprite towerWallTile = LoadEnv("tower_wall_tile.png");
            Sprite cavernTile = LoadEnv("cavern_tile.png");
            Sprite midBg = LoadEnv("bg_tower_mid.png");
            Sprite pillar = LoadEnv("tower_pillar.png");
            Sprite arch = LoadEnv("tower_arch.png");
            Sprite banner = LoadEnv("tower_banner.png");
            Sprite brazier = LoadEnv("tower_brazier.png");
            Sprite chain = LoadEnv("tower_chain.png");
            Sprite halo = AssetDatabase.LoadAssetAtPath<Sprite>($"{VfxSpritesPath}/glow_halo.png");

            // Reubicar puertas de emboscada que venían en (0,0,0) a sus salas reales (Y=76.5 y Y=94.5)
            GameObject gate1 = GameObject.Find("SealedDoor_Tower_Gate1");
            if (gate1 != null && gate1.transform.position.sqrMagnitude < 0.1f)
            {
                gate1.transform.position = new Vector3(5.5f, 76.5f, 0f);
                EditorUtility.SetDirty(gate1);
            }
            GameObject gate2 = GameObject.Find("SealedDoor_Tower_Gate2");
            if (gate2 != null && gate2.transform.position.sqrMagnitude < 0.1f)
            {
                gate2.transform.position = new Vector3(-8.5f, 94.5f, 0f);
                EditorUtility.SetDirty(gate2);
            }

            // Reemplazar completamente cavern_tile por los sprites propios del Torreón
            if (towerTile != null)
            {
                foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (sr.sprite == cavernTile)
                    {
                        bool isWall = sr.name.StartsWith("Wall_Tower_");
                        sr.sprite = (isWall && towerWallTile != null) ? towerWallTile : towerTile;
                        EditorUtility.SetDirty(sr);
                    }
                }
            }

            CreateParallaxProp(root, "Parallax_bg_tower_mid", midBg, new Vector2(64f, 150f), 0.45f, 0.5f, new Vector3(0f, 0f, 6f), -8, new Color(0.95f, 0.88f, 0.92f, 0.85f));
            EnhancePlatformsAndMovingPaths(root, halo, new Color(0.92f, 0.35f, 0.52f, 0.95f), new Color(1f, 0.78f, 0.4f, 0.95f));

            CreateProp(root, "Tower_Arch_Base", arch, new Vector3(-10f, 1.5f, 0f), new Vector3(1.3f, 1.3f, 1f), -3, Color.white);
            CreateProp(root, "Tower_Arch_Mid", arch, new Vector3(9f, 39.5f, 0f), new Vector3(1.2f, 1.2f, 1f), -3, Color.white);
            CreateProp(root, "Tower_Arch_Ambush1", arch, new Vector3(5.5f, 72.2f, 0f), new Vector3(1.25f, 1.25f, 1f), -3, Color.white);
            CreateProp(root, "Tower_Arch_Ambush2", arch, new Vector3(-8.5f, 90.2f, 0f), new Vector3(1.25f, 1.25f, 1f), -3, Color.white);
            CreateProp(root, "Tower_Arch_BossLeft", arch, new Vector3(-9.5f, 108.5f, 0f), new Vector3(1.4f, 1.4f, 1f), -3, new Color(1f, 0.85f, 0.9f, 1f));
            CreateProp(root, "Tower_Arch_BossRight", arch, new Vector3(9.5f, 108.5f, 0f), new Vector3(1.4f, 1.4f, 1f), -3, new Color(1f, 0.85f, 0.9f, 1f));

            Vector3[] pillarBases =
            {
                new Vector3(0f, 20f, 0f),
                new Vector3(7f, 34f, 0f),
                new Vector3(-2f, 66.5f, 0f),
                new Vector3(-1f, 84.5f, 0f),
                new Vector3(4.5f, 96.5f, 0f),
                new Vector3(-7f, 102f, 0f),
                new Vector3(7f, 102f, 0f)
            };
            for (int i = 0; i < pillarBases.Length; i++)
            {
                CreateTiledProp(root, $"Tower_SupportPillar_{i + 1}", pillar, pillarBases[i], new Vector2(2f, 6f), -2, new Color(0.85f, 0.78f, 0.85f, 0.9f));
            }

            Vector3[] bannerPositions =
            {
                new Vector3(-12.5f, 2.2f, 0f),
                new Vector3(11.5f, 40.2f, 0f),
                new Vector3(-10f, 73.2f, 0f),
                new Vector3(7f, 91.2f, 0f),
                new Vector3(-6f, 109.5f, 0f),
                new Vector3(6f, 109.5f, 0f)
            };
            for (int i = 0; i < bannerPositions.Length; i++)
            {
                CreateProp(root, $"Tower_Banner_{i + 1}", banner, bannerPositions[i], Vector3.one * 0.95f, -2, Color.white);
            }

            Vector3[] brazierPositions =
            {
                new Vector3(-7f, 0.3f, 0f),
                new Vector3(4f, 38.8f, 0f),
                new Vector3(-5f, 71.3f, 0f),
                new Vector3(4f, 89.3f, 0f),
                new Vector3(1.5f, 101.3f, 0f),
                new Vector3(-5f, 106.8f, 0f),
                new Vector3(5f, 106.8f, 0f)
            };
            for (int i = 0; i < brazierPositions.Length; i++)
            {
                CreateProp(root, $"Tower_Brazier_{i + 1}", brazier, brazierPositions[i], Vector3.one * 0.85f, -1, Color.white);
                CreateGlow(root, $"Tower_BrazierGlow_{i + 1}", halo, brazierPositions[i] + new Vector3(0f, 0.4f, 0f), new Color(1f, 0.35f, 0.25f, 0.35f), 2.8f, -4);
            }

            Vector3[] chainPositions =
            {
                new Vector3(-13f, 18f, 0f),
                new Vector3(13f, 28f, 0f),
                new Vector3(-13f, 52f, 0f),
                new Vector3(13f, 62f, 0f),
                new Vector3(-13f, 80f, 0f),
                new Vector3(13f, 96f, 0f)
            };
            for (int i = 0; i < chainPositions.Length; i++)
            {
                CreateTiledProp(root, $"Tower_Chain_{i + 1}", chain, chainPositions[i], new Vector2(1f, 10f), -2, new Color(0.8f, 0.75f, 0.85f, 0.75f));
            }

            Vector3[] lanternPositions =
            {
                new Vector3(-10f, 0.6f, 0f),
                new Vector3(9f, 39.1f, 0f),
                new Vector3(-8f, 71.6f, 0f),
                new Vector3(3.5f, 101.6f, 0f)
            };
            for (int i = 0; i < lanternPositions.Length; i++)
            {
                CreateGlow(root, $"Tower_LanternGlow_{i + 1}", halo, lanternPositions[i], new Color(0.25f, 0.85f, 1f, 0.36f), 3.6f, -4);
            }

            CreateGlow(root, "Tower_BossCrimsonAura", halo, new Vector3(0f, 108.5f, 0f), new Color(0.9f, 0.15f, 0.3f, 0.28f), 9f, -5);

            EditorSceneManager.SaveScene(scene);
        }

        private static void EnhancePlatformsAndMovingPaths(Transform artRoot, Sprite halo, Color staticRimColor, Color movingRimColor)
        {
            Sprite pixelSprite = LoadEnv("platform_rim_pixel.png");
            if (pixelSprite == null) return;

            foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (sr == null) continue;
                // Limpiar si antes se puso por error sobre pinchos o trampas
                bool isSpike = sr.GetComponent<SpikeTrap>() != null || sr.name.StartsWith("Spikes_");
                if (isSpike)
                {
                    Transform badRim = sr.transform.Find("PlatformTopRim");
                    if (badRim != null) Object.DestroyImmediate(badRim.gameObject);
                    continue;
                }

                if (sr.gameObject.layer != LayerMask.NameToLayer("Ground")) continue;
                bool isMoving = sr.GetComponent<MovingPlatform>() != null;
                if (!isMoving && (!sr.name.StartsWith("Plat_") || sr.size.y > 0.75f)) continue;
                if (sr.size.x < 1.2f) continue;

                Transform oldRim = sr.transform.Find("PlatformTopRim");
                if (oldRim != null) Object.DestroyImmediate(oldRim.gameObject);

                GameObject rim = new GameObject("PlatformTopRim");
                rim.transform.SetParent(sr.transform, false);
                rim.transform.localPosition = new Vector3(0f, sr.size.y * 0.5f - 0.04f, 0f);
                SpriteRenderer rimSr = rim.AddComponent<SpriteRenderer>();
                rimSr.sprite = pixelSprite;
                rimSr.drawMode = SpriteDrawMode.Tiled;
                rimSr.size = new Vector2(sr.size.x, 0.18f);
                rimSr.color = isMoving ? movingRimColor : staticRimColor;
                rimSr.sortingOrder = sr.sortingOrder + 1;

                if (isMoving)
                {
                    sr.color = new Color(0.95f, 0.9f, 1f, 1f);
                    if (halo != null)
                    {
                        Transform oldGlow = sr.transform.Find("MovingPlatformGlow");
                        if (oldGlow != null) Object.DestroyImmediate(oldGlow.gameObject);
                        GameObject glow = new GameObject("MovingPlatformGlow");
                        glow.transform.SetParent(sr.transform, false);
                        glow.transform.localScale = new Vector3(sr.size.x * 1.1f, 1.4f, 1f);
                        SpriteRenderer gsr = glow.AddComponent<SpriteRenderer>();
                        gsr.sprite = halo;
                        gsr.color = new Color(movingRimColor.r, movingRimColor.g, movingRimColor.b, 0.25f);
                        gsr.sortingOrder = sr.sortingOrder - 1;
                    }

                    SerializedObject so = new SerializedObject(sr.GetComponent<MovingPlatform>());
                    SerializedProperty offsetProp = so.FindProperty("moveOffset");
                    if (offsetProp != null)
                    {
                        Vector3 start = sr.transform.position;
                        Vector3 end = start + offsetProp.vector3Value;
                        int dots = 6;
                        for (int i = 0; i <= dots; i++)
                        {
                            float t = i / (float)dots;
                            Vector3 p = Vector3.Lerp(start, end, t);
                            GameObject dot = new GameObject($"{sr.name}_PathDot_{i}");
                            dot.transform.SetParent(artRoot, false);
                            dot.transform.position = p;
                            dot.transform.localScale = Vector3.one * 0.16f;
                            SpriteRenderer dsr = dot.AddComponent<SpriteRenderer>();
                            dsr.sprite = pixelSprite;
                            dsr.color = new Color(movingRimColor.r, movingRimColor.g, movingRimColor.b, 0.45f);
                            dsr.sortingOrder = -1;
                        }
                    }
                }
            }
        }

        private static Transform ResetArtRoot(Scene scene, string rootName)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == rootName)
                {
                    Object.DestroyImmediate(go);
                }
            }
            GameObject root = new GameObject(rootName);
            return root.transform;
        }

        private static Sprite LoadEnv(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{EnvSpritesPath}/{fileName}");
        }

        private static void CreateProp(Transform parent, string name, Sprite sprite, Vector3 pos, Vector3 scale, int sortingOrder, Color color)
        {
            if (sprite == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
        }

        private static void CreateTiledProp(Transform parent, string name, Sprite sprite, Vector3 pos, Vector2 size, int sortingOrder, Color color)
        {
            if (sprite == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
        }

        private static void CreateParallaxProp(Transform parent, string name, Sprite sprite, Vector2 size, float factorX, float factorY, Vector3 offset, int sortingOrder, Color color)
        {
            if (sprite == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = offset;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            ParallaxBackground pb = go.AddComponent<ParallaxBackground>();
            pb.Configure(factorX, factorY, offset);
        }

        private static void CreateGlow(Transform parent, string name, Sprite haloSprite, Vector3 pos, Color color, float scale, int sortingOrder)
        {
            if (haloSprite == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = haloSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
        }
    }
}
#endif
