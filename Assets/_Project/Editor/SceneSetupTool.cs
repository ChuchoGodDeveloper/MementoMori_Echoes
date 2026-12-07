#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MementoMori.Player;
using MementoMori.Combat;
using MementoMori.Enemies;
using MementoMori.Environment;
using MementoMori.Core;
using MementoMori.UI;

namespace MementoMori.EditorTools
{
    public static class SceneSetupTool
    {
        private const string ANIMS_PATH = "Assets/_Project/Animations";
        private const string SPRITES_PATH = "Assets/_Project/Sprites";
        private const string PREFABS_PATH = "Assets/_Project/Prefabs";

        private const string SCENE_MENU = "Assets/_Project/Scenes/MainMenu.unity";
        private const string SCENE_FOREST = "Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity";
        private const string SCENE_CAVERNS = "Assets/_Project/Scenes/CavernasDelLamento.unity";
        private const string SCENE_TOWER = "Assets/_Project/Scenes/TorreonDelJuicio.unity";

        [MenuItem("Memento Mori/Generar Todos los Niveles (Menú + Bosque + Cavernas + Torreón)")]
        public static void CreateAllScenes()
        {
            CreateMainMenuScene();
            CreateForestScene();
            CreateCavernsScene();
            CreateTowerScene();

            EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(SCENE_MENU, true),
                new EditorBuildSettingsScene(SCENE_FOREST, true),
                new EditorBuildSettingsScene(SCENE_CAVERNS, true),
                new EditorBuildSettingsScene(SCENE_TOWER, true)
            };

            WorldPopulationBuilder.PopulateAllScenes();
            EditorSceneManager.OpenScene(SCENE_MENU);
            Debug.Log("[Memento Mori] ¡Ciclo completo (MainMenu [0] + Bosque + Cavernas + Torreón) registrado en Build Settings!");
        }

        public static void CreateMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject cameraObj = new GameObject("Main Camera");
            cameraObj.tag = "MainCamera";
            Camera cam = cameraObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.backgroundColor = new Color(0.03f, 0.04f, 0.07f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cameraObj.transform.position = new Vector3(0f, 0f, -10f);
            cameraObj.AddComponent<AudioListener>();

            GameObject gmObj = new GameObject("GameManager");
            gmObj.AddComponent<GameManager>();
            gmObj.AddComponent<AudioManager>();

            GameObject menuObj = new GameObject("MainMenuController");
            menuObj.AddComponent<MainMenuController>();

            EditorSceneManager.SaveScene(scene, SCENE_MENU);
        }

        [MenuItem("Memento Mori/Generar Escena de Prueba (Bosque del Olvido)")]
        public static void CreateInitialScene()
        {
            CreateAllScenes();
        }

        public static void CreateForestScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GetLayers(out int groundLayer, out int playerLayer, out int enemyLayer, out int interactableLayer);

            SetupCoreAndCamera(new Vector3(-16f, 1.5f, -10f), new Color(0.04f, 0.05f, 0.08f), new Vector2(-14f, -8f), new Vector2(212f, 14f), new Color(0.35f, 0.85f, 1f, 0.45f));
            CreateParallaxLayer("bg_forest.png", new Vector2(300f, 46f), 0.35f, 0.2f);
            Sprite tileSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/Environment/platform_tile.png");

            // ZONA 1: CLARO DEL DESPERTAR (x: -22 a 12)
            CreateSpritePlatform("Floor_Awakening", new Vector3(-5f, -1f, 0), new Vector2(34f, 1f), tileSprite, groundLayer);
            CreateSpritePlatform("Wall_Left", new Vector3(-22f, 4f, 0), new Vector2(1f, 14f), tileSprite, groundLayer);
            CreateLantern("BlueLantern_Start", new Vector3(-18f, 0.1f, 0), interactableLayer);
            CreateGuardian(new Vector3(-13f, 0.35f, 0), interactableLayer);

            CreateSpritePlatform("Plat_Practice_1", new Vector3(-4f, 1.4f, 0), new Vector2(4f, 0.5f), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Practice_2", new Vector3(2f, 3.0f, 0), new Vector2(4f, 0.5f), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Practice_3", new Vector3(8f, 4.4f, 0), new Vector2(3.5f, 0.5f), tileSprite, groundLayer);
            CreateLesserShadow("LesserShadow_Intro", new Vector3(4f, 0.2f, 0), enemyLayer);

            // ZONA 2: SENDA DE LA NIEBLA (x: 12 a 46)
            CreateToxicMist("ToxicMist_Forest_1", new Vector3(30f, -4.0f, 0), new Vector2(42f, 2f));
            CreateSpritePlatform("Floor_Mist_Island_1", new Vector3(17f, 0f, 0), new Vector2(7f, 1f), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Mist_Mid_1", new Vector3(24f, 2.0f, 0), new Vector2(3.5f, 0.5f), tileSprite, groundLayer);
            CreateSpritePlatform("Floor_Mist_Island_2", new Vector3(31f, 0.5f, 0), new Vector2(8f, 1f), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Mist_High", new Vector3(37f, 2.8f, 0), new Vector2(4f, 0.5f), tileSprite, groundLayer);
            CreateSpritePlatform("Floor_Mist_Island_3", new Vector3(43f, 1.0f, 0), new Vector2(7f, 1f), tileSprite, groundLayer);

            CreateSpritePlatform("Plat_Forest_Secret_1", new Vector3(27.5f, 4.4f, 0), new Vector2(3.2f, 0.5f), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Forest_Secret_2", new Vector3(30.5f, 5.8f, 0), new Vector2(3.2f, 0.5f), tileSprite, groundLayer);
            CreateCorruptor("Corruptor_Forest_Secret", new Vector3(34.5f, 7.2f, 0), enemyLayer);
            CreateMemoryFragment("MemoryFragment_Forest_Secret", new Vector3(37f, 4.1f, 0), "Recuerdo de las Raíces", interactableLayer);

            CreateLesserShadow("LesserShadow_Mist_1", new Vector3(17f, 0.8f, 0), enemyLayer);
            CreateLesserShadow("LesserShadow_Mist_2", new Vector3(31f, 1.3f, 0), enemyLayer);
            CreateCorruptor("Corruptor_Mist_1", new Vector3(26f, 4.5f, 0), enemyLayer);

            // ZONA 3: RUINAS DEL ECO Y SUBTERRÁNEO (x: 46 a 102)
            CreateSpritePlatform("Floor_Ruins", new Vector3(57f, 0.5f, 0), new Vector2(22f, 1f), tileSprite, groundLayer);
            CreateLantern("BlueLantern_Ruins", new Vector3(49f, 1.6f, 0), interactableLayer);
            CreateSpritePlatform("Plat_Ruins_1", new Vector3(55f, 2.6f, 0), new Vector2(4.5f, 0.5f), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Ruins_2", new Vector3(62f, 4.4f, 0), new Vector2(4f, 0.5f), tileSprite, groundLayer);
            CreateLesserShadow("LesserShadow_Ruins_1", new Vector3(58f, 1.3f, 0), enemyLayer);
            CreateCorruptor("Corruptor_Ruins_1", new Vector3(60f, 6.2f, 0), enemyLayer);

            CreateSpritePlatform("Floor_Ruins_Lower", new Vector3(85f, -2.5f, 0), new Vector2(34f, 1f), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Ruins_Mid_1", new Vector3(76f, 1.2f, 0), new Vector2(4f, 0.5f), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Ruins_Mid_2", new Vector3(85f, 2.4f, 0), new Vector2(4f, 0.5f), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Ruins_Exit_1", new Vector3(98f, 0.0f, 0), new Vector2(4.5f, 0.5f), tileSprite, groundLayer);

            SealedDoor midDoor = CreateSealedDoor("SealedDoor_Forest_Mid", new Vector3(92f, -0.2f, 0), tileSprite, groundLayer);
            midDoor.SetRequiredActivations(2);
            CreateRuneSwitch("RuneSwitch_Forest_Mid1", new Vector3(76f, 2.4f, 0), midDoor, interactableLayer);
            CreateRuneSwitch("RuneSwitch_Forest_Mid2", new Vector3(85f, 3.6f, 0), midDoor, interactableLayer);
            CreateLesserShadow("LesserShadow_Ruins_Sub", new Vector3(80f, -1.2f, 0), enemyLayer);
            CreateCorruptor("Corruptor_Ruins_Sub", new Vector3(88f, 3.0f, 0), enemyLayer);
            CreateMemoryFragment("MemoryFragment_Forest_Under", new Vector3(95f, -0.8f, 0), "Recuerdo Subterráneo", interactableLayer);

            // ZONA 4: BOSQUE PROFUNDO Y SANTUARIO DEL UMBRAL (x: 102 a 155)
            CreateSpritePlatform("Floor_DeepForest_1", new Vector3(115f, 0.5f, 0), new Vector2(26f, 1f), tileSprite, groundLayer);
            CreateLantern("BlueLantern_DeepForest", new Vector3(106f, 1.6f, 0), interactableLayer);
            CreateLesserShadow("LesserShadow_Deep_1", new Vector3(114f, 1.3f, 0), enemyLayer);
            CreateLesserShadow("LesserShadow_Deep_2", new Vector3(122f, 1.3f, 0), enemyLayer);

            CreateToxicMist("ToxicMist_Forest_2", new Vector3(134f, -3.5f, 0), new Vector2(18f, 2f));
            CreateSpritePlatform("Plat_Deep_1", new Vector3(131f, 2.0f, 0), new Vector2(3.5f, 0.5f), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Deep_2", new Vector3(136.5f, 3.4f, 0), new Vector2(3.5f, 0.5f), tileSprite, groundLayer);
            CreateCorruptor("Corruptor_Deep_1", new Vector3(134f, 5.5f, 0), enemyLayer);

            CreateSpritePlatform("Floor_Sanctuary_End", new Vector3(147f, 0.5f, 0), new Vector2(16f, 1f), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Rune_Pillar", new Vector3(141f, 3.6f, 0), new Vector2(3.5f, 0.5f), tileSprite, groundLayer);
            SealedDoor door = CreateSealedDoor("SealedDoor_Forest", new Vector3(146f, 2.4f, 0), tileSprite, groundLayer);
            CreateRuneSwitch("RuneSwitch_Forest", new Vector3(141f, 4.8f, 0), door, interactableLayer);
            CreateMemoryFragment("MemoryFragment_Awakening", new Vector3(149f, 2.0f, 0), "Recuerdo del Despertar", interactableLayer);

            // ZONA 5: RUINAS SUBTERRÁNEAS (BUCLE METROIDVANIA: EMBOSCADA + 2 RUNAS CRONOMETRADAS, x: 155 a 220)
            CreateSpritePlatform("Floor_Forest_UpperGate", new Vector3(170f, 0.5f, 0), new Vector2(22f, 1f), tileSprite, groundLayer);
            SealedDoor forestAmbushGate = CreateSealedDoor("SealedDoor_Forest_Ambush", new Vector3(176f, 2.4f, 0), tileSprite, groundLayer);

            // Desvío subterráneo bajo la compuerta cerrada
            CreateSpritePlatform("Plat_Forest_SubDrop_1", new Vector3(157f, -2.5f, 0), new Vector2(4f, 0.5f), tileSprite, groundLayer);
            CreateSpritePlatform("Floor_Forest_SubAmbush", new Vector3(174f, -6.0f, 0), new Vector2(30f, 1f), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Forest_SubClimb_1", new Vector3(183.5f, -3.0f, 0), new Vector2(3.5f, 0.5f), tileSprite, groundLayer);
            CreateSpritePlatform("Floor_Forest_RuinsOut", new Vector3(204f, 0.5f, 0), new Vector2(32f, 1f), tileSprite, groundLayer);

            SealedDoor subExitDoor = CreateSealedDoor("SealedDoor_Forest_SubExit", new Vector3(189f, -4.1f, 0), tileSprite, groundLayer);
            subExitDoor.OpenDoor(); // Abierta hasta iniciar la emboscada

            GameObject fW1_1 = CreateLesserShadowObj("LesserShadow_Forest_Ambush_1", new Vector3(168f, -4.8f, 0), enemyLayer);
            GameObject fW1_2 = CreateLesserShadowObj("LesserShadow_Forest_Ambush_2", new Vector3(180f, -4.8f, 0), enemyLayer);
            GameObject fW2_1 = CreateShadowSentinel("ShadowSentinel_Forest_Ambush", new Vector3(177f, -4.5f, 0), enemyLayer);
            GameObject fW2_2 = CreateCorruptorObj("Corruptor_Forest_Ambush", new Vector3(172f, -2.5f, 0), enemyLayer);
            CreateAmbushArena("AmbushArena_Forest_Ruins", new Vector3(174f, -4.0f, 0), new Vector2(18f, 4f), interactableLayer,
                new SealedDoor[] { forestAmbushGate, subExitDoor },
                new GameObject[] { fW1_1, fW1_2 },
                new GameObject[] { fW2_1, fW2_2 });

            CreateLantern("BlueLantern_Forest_RuinsEnd", new Vector3(191f, 1.6f, 0), interactableLayer);

            // Desafío de 2 Runas Cronometradas (10s) antes del Portal
            SealedDoor forestFinalDoor = CreateSealedDoor("SealedDoor_Forest_Final", new Vector3(211f, 2.4f, 0), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Forest_Timed_1", new Vector3(202f, 3.0f, 0), new Vector2(3.5f, 0.5f), tileSprite, groundLayer);
            CreateSpritePlatform("Plat_Forest_Timed_2", new Vector3(207.5f, 4.4f, 0), new Vector2(3.5f, 0.5f), tileSprite, groundLayer);
            TriggerableSwitch fInit = CreateRuneSwitchObj("RuneSwitch_Forest_TimedInit", new Vector3(195f, 1.8f, 0), null, interactableLayer);
            TriggerableSwitch fTgt1 = CreateRuneSwitchObj("RuneSwitch_Forest_Timed1", new Vector3(202f, 4.2f, 0), null, interactableLayer);
            TriggerableSwitch fTgt2 = CreateRuneSwitchObj("RuneSwitch_Forest_Timed2", new Vector3(207.5f, 5.6f, 0), null, interactableLayer);
            CreateTimedRuneChallenge("TimedRuneChallenge_Forest", new Vector3(195f, 2.2f, 0), fInit, new[] { fTgt1, fTgt2 }, forestFinalDoor, 10f);

            CreatePortal("Portal_To_Caverns", new Vector3(216f, 2.2f, 0), "CavernasDelLamento", 1, new Color(0.35f, 0.15f, 0.55f, 0.85f), tileSprite, interactableLayer);
            CreateSpritePlatform("Wall_Right", new Vector3(220f, 4f, 0), new Vector2(1f, 16f), tileSprite, groundLayer);

            CreatePlayer(new Vector3(-18f, 0.4f, 0), playerLayer);

            EditorSceneManager.SaveScene(scene, SCENE_FOREST);
        }

        public static void CreateCavernsScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GetLayers(out int groundLayer, out int playerLayer, out int enemyLayer, out int interactableLayer);

            SetupCoreAndCamera(new Vector3(-8f, 1.5f, -10f), new Color(0.05f, 0.03f, 0.09f), new Vector2(-8f, -9f), new Vector2(226f, 14f), new Color(0.65f, 0.4f, 1f, 0.45f));
            CreateParallaxLayer("bg_caverns.png", new Vector2(310f, 48f), 0.35f, 0.2f);
            Sprite cavernTile = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/Environment/cavern_tile.png");
            Sprite spikeSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/Environment/spikes.png");

            // ZONA 1: ENTRADA DE LAS CAVERNAS (x: -14 a 14)
            CreateSpritePlatform("Floor_Cavern_Entry", new Vector3(0f, -1f, 0), new Vector2(28f, 1f), cavernTile, groundLayer);
            CreateSpritePlatform("Wall_Cavern_Left", new Vector3(-14f, 4f, 0), new Vector2(1f, 14f), cavernTile, groundLayer);
            CreateLantern("BlueLantern_Cavern_1", new Vector3(-10f, 0.1f, 0), interactableLayer);
            CreateSpikeTrap("Spikes_Entry_1", new Vector3(-1f, -0.2f, 0), new Vector2(3f, 0.6f), spikeSprite, groundLayer);
            CreateSpritePlatform("Plat_Cavern_1", new Vector3(-1f, 2.0f, 0), new Vector2(3f, 0.5f), cavernTile, groundLayer);
            CreateLesserShadow("LesserShadow_Cavern_1", new Vector3(8f, 0.2f, 0), enemyLayer);

            // ZONA 2: DESFILADERO DE PRECISIÓN (x: 14 a 52)
            CreateToxicMist("ToxicMist_Cavern_Abyss", new Vector3(35f, -5.0f, 0), new Vector2(56f, 2f));
            CreateMovingPlatform("MovingPlat_1", new Vector3(19f, 0.5f, 0), new Vector2(3.5f, 0.5f), new Vector3(5f, 0f, 0f), 1.4f, cavernTile, groundLayer);
            CreateSpritePlatform("Island_Cavern_Mid", new Vector3(31f, 1.2f, 0), new Vector2(6f, 1f), cavernTile, groundLayer);
            CreateSpikeTrap("Spikes_Island_Mid", new Vector3(31f, 2.0f, 0), new Vector2(2f, 0.6f), spikeSprite, groundLayer);
            CreateCorruptor("Corruptor_Cavern_1", new Vector3(26f, 4.2f, 0), enemyLayer);

            CreateMovingPlatform("MovingPlat_Vertical", new Vector3(39f, 1.5f, 0), new Vector2(3.5f, 0.5f), new Vector3(0f, 3.0f, 0f), 1.3f, cavernTile, groundLayer);
            CreateSpritePlatform("Plat_High_Bridge", new Vector3(46f, 4.2f, 0), new Vector2(7f, 0.6f), cavernTile, groundLayer);
            CreateCorruptor("Corruptor_Cavern_2", new Vector3(47f, 6.8f, 0), enemyLayer);

            // ZONA 3: CÁMARA DE LOS PINCHOS Y DESFILADERO SINCRONIZADO (x: 52 a 127)
            CreateSpritePlatform("Floor_Spikes_Chamber", new Vector3(65f, 0f, 0), new Vector2(26f, 1f), cavernTile, groundLayer);
            CreateLantern("BlueLantern_Cavern_2", new Vector3(54f, 1.1f, 0), interactableLayer);
            CreateSpikeTrap("Spikes_Chamber_1", new Vector3(63f, 0.8f, 0), new Vector2(6f, 0.6f), spikeSprite, groundLayer);
            CreateSpritePlatform("Plat_Precision_A", new Vector3(61f, 2.5f, 0), new Vector2(2.4f, 0.4f), cavernTile, groundLayer);
            CreateSpritePlatform("Plat_Precision_B", new Vector3(66f, 3.3f, 0), new Vector2(2.4f, 0.4f), cavernTile, groundLayer);
            CreateSpritePlatform("Plat_Cavern_Secret_1", new Vector3(69f, 5.1f, 0), new Vector2(3.2f, 0.4f), cavernTile, groundLayer);
            CreateMemoryFragment("MemoryFragment_Cavern_Secret", new Vector3(69f, 6.4f, 0), "Recuerdo del Abismo", interactableLayer);
            CreateLesserShadow("LesserShadow_Cavern_2", new Vector3(72f, 1.0f, 0), enemyLayer);

            CreateToxicMist("ToxicMist_Cavern_Abyss_2", new Vector3(96f, -5.0f, 0), new Vector2(42f, 2f));
            CreateMovingPlatform("MovingPlat_Sync_1", new Vector3(82f, 1.0f, 0), new Vector2(3.5f, 0.5f), new Vector3(5f, 0f, 0f), 1.4f, cavernTile, groundLayer);
            CreateSpritePlatform("Island_Cavern_Sync", new Vector3(94f, 1.6f, 0), new Vector2(6f, 1f), cavernTile, groundLayer);
            CreateSpikeTrap("Spikes_Sync", new Vector3(94f, 2.4f, 0), new Vector2(2f, 0.6f), spikeSprite, groundLayer);
            CreateCorruptor("Corruptor_Sync_1", new Vector3(94f, 5.0f, 0), enemyLayer);
            CreateMovingPlatform("MovingPlat_Sync_2", new Vector3(101f, 1.6f, 0), new Vector2(3.5f, 0.5f), new Vector3(5f, 1.5f, 0f), 1.4f, cavernTile, groundLayer);

            CreateSpritePlatform("Floor_Cavern_Mid_3", new Vector3(118f, 0.5f, 0), new Vector2(18f, 1f), cavernTile, groundLayer);
            CreateLantern("BlueLantern_Cavern_3", new Vector3(114f, 1.6f, 0), interactableLayer);
            CreateLesserShadow("LesserShadow_Cavern_3", new Vector3(121f, 1.3f, 0), enemyLayer);

            // ZONA 4: CÁMARA DEL SELLO DE TRIPLE RUNA (x: 127 a 165)
            CreateSpritePlatform("Floor_Cavern_End", new Vector3(146f, 0.5f, 0), new Vector2(38f, 1f), cavernTile, groundLayer);
            CreateSpritePlatform("Plat_Cavern_Rune_1", new Vector3(132f, 3.0f, 0), new Vector2(3f, 0.5f), cavernTile, groundLayer);
            CreateSpritePlatform("Plat_Cavern_Rune_2", new Vector3(139f, 4.8f, 0), new Vector2(3f, 0.5f), cavernTile, groundLayer);
            CreateSpritePlatform("Plat_Cavern_Rune_3", new Vector3(146f, 3.2f, 0), new Vector2(3f, 0.5f), cavernTile, groundLayer);

            SealedDoor cavernDoor = CreateSealedDoor("SealedDoor_Caverns", new Vector3(152f, 2.5f, 0), cavernTile, groundLayer);
            cavernDoor.SetRequiredActivations(3);
            CreateRuneSwitch("RuneSwitch_Caverns_1", new Vector3(132f, 4.2f, 0), cavernDoor, interactableLayer);
            CreateRuneSwitch("RuneSwitch_Caverns_2", new Vector3(139f, 6.0f, 0), cavernDoor, interactableLayer);
            CreateRuneSwitch("RuneSwitch_Caverns_3", new Vector3(146f, 4.4f, 0), cavernDoor, interactableLayer);
            CreateCorruptor("Corruptor_Cavern_Gate", new Vector3(142f, 7.2f, 0), enemyLayer);
            CreateLantern("BlueLantern_Cavern_4", new Vector3(159f, 1.6f, 0), interactableLayer);

            // ZONA 5: GALERÍA INFERIOR DE CRISTALES (CENTINELAS + 3 RUNAS CRONOMETRADAS, x: 165 a 235)
            CreateSpritePlatform("Floor_Cavern_UpperGate", new Vector3(183f, 0.5f, 0), new Vector2(28f, 1f), cavernTile, groundLayer);
            SealedDoor crystalLoopDoor = CreateSealedDoor("SealedDoor_Cavern_CrystalLoop", new Vector3(195f, 2.4f, 0), cavernTile, groundLayer);

            CreateToxicMist("ToxicMist_Cavern_CrystalAbyss", new Vector3(186f, -8.5f, 0), new Vector2(48f, 2f));
            CreateSpritePlatform("Plat_Crystal_Drop", new Vector3(166f, -2.5f, 0), new Vector2(4f, 0.5f), cavernTile, groundLayer);
            CreateSpritePlatform("Floor_Crystal_Gallery_1", new Vector3(172f, -5.5f, 0), new Vector2(10f, 1f), cavernTile, groundLayer);
            CreateShadowSentinel("ShadowSentinel_Cavern_1", new Vector3(174f, -4.2f, 0), enemyLayer);

            CreateMovingPlatform("MovingPlat_Crystal_1", new Vector3(180f, -4.5f, 0), new Vector2(3.5f, 0.5f), new Vector3(4f, 0.8f, 0f), 1.4f, cavernTile, groundLayer);
            CreateSpritePlatform("Island_Crystal_Mid", new Vector3(188f, -3.5f, 0), new Vector2(6f, 1f), cavernTile, groundLayer);
            CreateMovingPlatform("MovingPlat_Crystal_2", new Vector3(194f, -3.2f, 0), new Vector2(3.5f, 0.5f), new Vector3(4f, 1.2f, 0f), 1.4f, cavernTile, groundLayer);
            CreateSpritePlatform("Floor_Crystal_Gallery_2", new Vector3(204f, -2.0f, 0), new Vector2(10f, 1f), cavernTile, groundLayer);
            CreateShadowSentinel("ShadowSentinel_Cavern_2", new Vector3(205f, -0.7f, 0), enemyLayer);

            CreateSpritePlatform("Plat_Crystal_Climb_1", new Vector3(209f, 0.2f, 0), new Vector2(4f, 0.5f), cavernTile, groundLayer);
            CreateSpritePlatform("Floor_Cavern_Portal", new Vector3(222f, 0.5f, 0), new Vector2(24f, 1f), cavernTile, groundLayer);

            // Desafío de 3 Runas Cronometradas (12s) en la galería inferior
            TriggerableSwitch cInit = CreateRuneSwitchObj("RuneSwitch_Crystal_TimedInit", new Vector3(169f, -4.2f, 0), null, interactableLayer);
            TriggerableSwitch cTgt1 = CreateRuneSwitchObj("RuneSwitch_Crystal_Timed1", new Vector3(179f, -2.2f, 0), null, interactableLayer);
            TriggerableSwitch cTgt2 = CreateRuneSwitchObj("RuneSwitch_Crystal_Timed2", new Vector3(188f, -1.2f, 0), null, interactableLayer);
            TriggerableSwitch cTgt3 = CreateRuneSwitchObj("RuneSwitch_Crystal_Timed3", new Vector3(198f, -1.0f, 0), null, interactableLayer);
            CreateTimedRuneChallenge("TimedRuneChallenge_Caverns", new Vector3(169f, -4.0f, 0), cInit, new[] { cTgt1, cTgt2, cTgt3 }, crystalLoopDoor, 12f);

            CreateMemoryFragment("MemoryFragment_Lament", new Vector3(222f, 2.0f, 0), "Recuerdo del Lamento", interactableLayer);
            CreatePortal("Portal_To_Tower", new Vector3(229f, 2.3f, 0), "TorreonDelJuicio", 1, new Color(0.75f, 0.2f, 0.25f, 0.85f), cavernTile, interactableLayer);
            CreateSpritePlatform("Wall_Cavern_Right", new Vector3(235f, 4f, 0), new Vector2(1f, 16f), cavernTile, groundLayer);

            CreatePlayer(new Vector3(-10f, 0.4f, 0), playerLayer);

            EditorSceneManager.SaveScene(scene, SCENE_CAVERNS);
        }

        public static void CreateTowerScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GetLayers(out int groundLayer, out int playerLayer, out int enemyLayer, out int interactableLayer);

            SetupCoreAndCamera(new Vector3(-8f, 2f, -10f), new Color(0.03f, 0.03f, 0.06f), new Vector2(-8f, 0f), new Vector2(8f, 114f), new Color(0.85f, 0.35f, 0.55f, 0.4f));
            CreateParallaxLayer("bg_tower.png", new Vector2(60f, 145f), 0.25f, 0.35f);
            Sprite towerTile = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/Environment/cavern_tile.png");
            Sprite spikeSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/Environment/spikes.png");

            // BASE DEL TORREÓN (Y = 0) + MUROS LATERALES
            CreateSpritePlatform("Floor_Tower_Base", new Vector3(0f, -1f, 0), new Vector2(30f, 1f), towerTile, groundLayer);
            CreateSpritePlatform("Wall_Tower_Left", new Vector3(-16f, 56f, 0), new Vector2(1f, 126f), towerTile, groundLayer);
            CreateSpritePlatform("Wall_Tower_Right", new Vector3(16f, 56f, 0), new Vector2(1f, 126f), towerTile, groundLayer);
            CreateToxicMist("ToxicMist_Tower_Abyss", new Vector3(0f, -4.5f, 0), new Vector2(34f, 2f));
            CreateLantern("BlueLantern_Tower_Base", new Vector3(-10f, 0.1f, 0), interactableLayer);

            // TRAMO 1 (Y = 0 a Y = 24): ASCENSO TÁCTICO INICIAL
            CreateSpritePlatform("Plat_T1_1", new Vector3(-4f, 2.0f, 0), new Vector2(4f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T1_2", new Vector3(3f, 4.6f, 0), new Vector2(4f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T1_3", new Vector3(9.5f, 7.2f, 0), new Vector2(4f, 0.5f), towerTile, groundLayer);
            CreateLesserShadow("LesserShadow_T1", new Vector3(9.5f, 8.0f, 0), enemyLayer);

            CreateMovingPlatform("MovingPlat_T1", new Vector3(4f, 9.8f, 0), new Vector2(3.5f, 0.5f), new Vector3(-6f, 0f, 0f), 1.4f, towerTile, groundLayer);
            CreateSpritePlatform("Plat_T1_4", new Vector3(-6f, 12.4f, 0), new Vector2(4.5f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T1_5", new Vector3(-11f, 15.0f, 0), new Vector2(4f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T1_6", new Vector3(-4f, 17.6f, 0), new Vector2(4.5f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T1_7", new Vector3(5.5f, 20.2f, 0), new Vector2(4.5f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T1_Top", new Vector3(0f, 23.0f, 0), new Vector2(8f, 0.5f), towerTile, groundLayer);
            CreateCorruptor("Corruptor_T1", new Vector3(5f, 24.5f, 0), enemyLayer);

            // TRAMO 2 (Y = 23 a Y = 38): PINCHOS, POGO Y CHECKPOINT INTERMEDIO
            CreateSpritePlatform("Plat_T2_1", new Vector3(7f, 25.6f, 0), new Vector2(5f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T2_SpikeBridge", new Vector3(0f, 28.2f, 0), new Vector2(6f, 0.5f), towerTile, groundLayer);
            CreateSpikeTrap("Spikes_T2_1", new Vector3(0f, 28.8f, 0), new Vector2(3.5f, 0.6f), spikeSprite, groundLayer);

            CreateSpritePlatform("Plat_T2_2", new Vector3(-7.5f, 30.8f, 0), new Vector2(4.5f, 0.5f), towerTile, groundLayer);
            CreateLesserShadow("LesserShadow_T2", new Vector3(-7.5f, 31.6f, 0), enemyLayer);

            CreateSpritePlatform("Plat_T2_Secret", new Vector3(-12.5f, 33.2f, 0), new Vector2(3.5f, 0.5f), towerTile, groundLayer);
            CreateMemoryFragment("MemoryFragment_Tower_Secret", new Vector3(-12.5f, 34.5f, 0), "Recuerdo de la Ascensión", interactableLayer);
            CreateCorruptor("Corruptor_T2_Secret", new Vector3(-12.5f, 36.4f, 0), enemyLayer);

            CreateMovingPlatform("MovingPlat_T2_Vert", new Vector3(-3.8f, 31.4f, 0), new Vector2(2.4f, 0.5f), new Vector3(0f, 4.0f, 0f), 1.3f, towerTile, groundLayer);
            CreateSpritePlatform("Floor_Tower_Mid", new Vector3(7f, 37.5f, 0), new Vector2(10f, 1f), towerTile, groundLayer);
            CreateLantern("BlueLantern_Tower_Mid", new Vector3(9f, 38.6f, 0), interactableLayer);

            // TRAMO 3 (Y = 38 a Y = 70): ASCENSO TÉCNICO AL VACÍO
            CreateSpritePlatform("Plat_T3_1", new Vector3(1f, 40.5f, 0), new Vector2(4f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T3_2", new Vector3(-6f, 43.1f, 0), new Vector2(4f, 0.5f), towerTile, groundLayer);
            CreateSpikeTrap("Spikes_T3_1", new Vector3(-6f, 43.7f, 0), new Vector2(1.5f, 0.6f), spikeSprite, groundLayer);
            CreateSpritePlatform("Plat_T3_3", new Vector3(-11f, 45.7f, 0), new Vector2(4f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T3_4", new Vector3(-4f, 48.3f, 0), new Vector2(4f, 0.5f), towerTile, groundLayer);
            CreateMovingPlatform("MovingPlat_T3", new Vector3(2f, 50.9f, 0), new Vector2(3.5f, 0.5f), new Vector3(5f, 0f, 0f), 1.4f, towerTile, groundLayer);
            CreateSpritePlatform("Plat_T3_5", new Vector3(10f, 53.5f, 0), new Vector2(4f, 0.5f), towerTile, groundLayer);
            CreateCorruptor("Corruptor_T3_1", new Vector3(5f, 55.2f, 0), enemyLayer);

            CreateSpritePlatform("Plat_T3_6", new Vector3(3f, 56.1f, 0), new Vector2(4f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T3_7", new Vector3(-4f, 58.7f, 0), new Vector2(4.5f, 0.5f), towerTile, groundLayer);
            CreateLesserShadow("LesserShadow_T3", new Vector3(-4f, 59.5f, 0), enemyLayer);
            CreateMovingPlatform("MovingPlat_T3_Vert", new Vector3(-0.4f, 59.5f, 0), new Vector2(2.4f, 0.5f), new Vector3(0f, 4.0f, 0f), 1.3f, towerTile, groundLayer);
            CreateSpritePlatform("Plat_T3_8", new Vector3(4.5f, 64.0f, 0), new Vector2(3.5f, 0.5f), towerTile, groundLayer);
            CreateCorruptor("Corruptor_T3_2", new Vector3(3f, 66.0f, 0), enemyLayer);
            CreateSpritePlatform("Plat_T3_9", new Vector3(9.0f, 66.5f, 0), new Vector2(3.5f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T3_10", new Vector3(13.0f, 68.8f, 0), new Vector2(3.5f, 0.5f), towerTile, groundLayer);

            // SALA DE EMBOSCADA 1 (Y = 70) + CHECKPOINT 3
            CreateSpritePlatform("Floor_Tower_Ambush1", new Vector3(-2f, 70.0f, 0), new Vector2(18f, 1f), towerTile, groundLayer);
            CreateLantern("BlueLantern_Tower_High", new Vector3(-8f, 71.1f, 0), interactableLayer);
            SealedDoor towerGate1 = CreateSealedDoor("SealedDoor_Tower_Gate1", new Vector3(5.5f, 72.0f, 0), towerTile, groundLayer);
            towerGate1.OpenDoor();
            GameObject t1W1_1 = CreateLesserShadowObj("LesserShadow_TowerA1_1", new Vector3(-4f, 71.2f, 0), enemyLayer);
            GameObject t1W1_2 = CreateLesserShadowObj("LesserShadow_TowerA1_2", new Vector3(2f, 71.2f, 0), enemyLayer);
            GameObject t1W2_1 = CreateShadowSentinel("ShadowSentinel_TowerA1", new Vector3(0f, 71.5f, 0), enemyLayer);
            GameObject t1W2_2 = CreateCorruptorObj("Corruptor_TowerA1", new Vector3(-5f, 73.5f, 0), enemyLayer);
            CreateAmbushArena("AmbushArena_Tower_1", new Vector3(-2f, 72.0f, 0), new Vector2(12f, 4f), interactableLayer,
                new SealedDoor[] { towerGate1 },
                new GameObject[] { t1W1_1, t1W1_2 },
                new GameObject[] { t1W2_1, t1W2_2 });

            // TRAMO 4 (Y = 70 a Y = 88): ASCENSO HASTA SEGUNDA EMBOSCADA
            CreateSpritePlatform("Plat_T4_1", new Vector3(9.5f, 73.0f, 0), new Vector2(4.5f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T4_2", new Vector3(2f, 75.8f, 0), new Vector2(4.5f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T4_3", new Vector3(-6f, 78.6f, 0), new Vector2(4.5f, 0.5f), towerTile, groundLayer);
            CreateSpikeTrap("Spikes_T4_1", new Vector3(-6f, 79.2f, 0), new Vector2(1.5f, 0.6f), spikeSprite, groundLayer);
            CreateMovingPlatform("MovingPlat_T4", new Vector3(0f, 81.4f, 0), new Vector2(3.5f, 0.5f), new Vector3(5f, 0f, 0f), 1.4f, towerTile, groundLayer);
            CreateSpritePlatform("Plat_T4_4", new Vector3(12.25f, 84.2f, 0), new Vector2(4f, 0.5f), towerTile, groundLayer);
            CreateCorruptor("Corruptor_T4_1", new Vector3(3f, 86.2f, 0), enemyLayer);

            // SALA DE EMBOSCADA 2 (Y = 88)
            CreateSpritePlatform("Floor_Tower_Ambush2", new Vector3(-1f, 88.0f, 0), new Vector2(20f, 1f), towerTile, groundLayer);
            SealedDoor towerGate2 = CreateSealedDoor("SealedDoor_Tower_Gate2", new Vector3(-8.5f, 90.0f, 0), towerTile, groundLayer);
            towerGate2.OpenDoor();
            GameObject t2W1_1 = CreateShadowSentinel("ShadowSentinel_TowerA2_1", new Vector3(-3f, 89.5f, 0), enemyLayer);
            GameObject t2W1_2 = CreateCorruptorObj("Corruptor_TowerA2_1", new Vector3(4f, 91.5f, 0), enemyLayer);
            GameObject t2W2_1 = CreateShadowSentinel("ShadowSentinel_TowerA2_2", new Vector3(-2f, 89.5f, 0), enemyLayer);
            GameObject t2W2_2 = CreateShadowSentinel("ShadowSentinel_TowerA2_3", new Vector3(5f, 89.5f, 0), enemyLayer);
            CreateAmbushArena("AmbushArena_Tower_2", new Vector3(0f, 90.0f, 0), new Vector2(14f, 4f), interactableLayer,
                new SealedDoor[] { towerGate2 },
                new GameObject[] { t2W1_1, t2W1_2 },
                new GameObject[] { t2W2_1, t2W2_2 });

            CreateSpritePlatform("Plat_T4_5", new Vector3(-9.5f, 91.0f, 0), new Vector2(4.5f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_T4_6", new Vector3(-4.5f, 94.0f, 0), new Vector2(4.5f, 0.5f), towerTile, groundLayer);
            CreateMovingPlatform("MovingPlat_T4_Vert", new Vector3(-0.25f, 95.0f, 0), new Vector2(3.5f, 0.5f), new Vector3(0f, 4.0f, 0f), 1.3f, towerTile, groundLayer);

            // ANTESALA SEGURA (Y = 100) + ARENA SUPERIOR DEL JEFE (Y = 108) - Sin voladizos
            CreateSpritePlatform("Floor_Tower_Antechamber", new Vector3(4.5f, 100.0f, 0), new Vector2(6f, 1f), towerTile, groundLayer);
            CreateLantern("BlueLantern_Tower_PreBoss", new Vector3(3.5f, 101.1f, 0), interactableLayer);

            CreateSpritePlatform("Plat_PreBoss_Step_1", new Vector3(11.0f, 102.0f, 0), new Vector2(3f, 0.5f), towerTile, groundLayer);
            CreateSpritePlatform("Plat_PreBoss_Step_2", new Vector3(14.25f, 104.0f, 0), new Vector2(2.5f, 0.5f), towerTile, groundLayer);

            CreateSpritePlatform("Floor_Boss_Arena", new Vector3(0f, 105.5f, 0), new Vector2(20f, 1f), towerTile, groundLayer);
            CreateBossArenaSetup(towerTile, groundLayer, enemyLayer, interactableLayer);

            CreatePlayer(new Vector3(-10f, 0.4f, 0), playerLayer);

            EditorSceneManager.SaveScene(scene, SCENE_TOWER);
        }

        private static void CreateBossArenaSetup(Sprite towerTile, int groundLayer, int enemyLayer, int interactableLayer)
        {
            GameObject barrierL = CreateArenaBarrier("BossBarrier_Left", new Vector3(-10.5f, 110.5f, 0), new Vector2(1f, 9f), towerTile, groundLayer);
            GameObject barrierR = CreateArenaBarrier("BossBarrier_Right", new Vector3(10.5f, 110.5f, 0), new Vector2(1f, 9f), towerTile, groundLayer);

            GameObject mistL = CreateArenaMist("BossMist_Left", new Vector3(-9f, 106.4f, 0), new Vector2(2f, 0.8f));
            GameObject mistR = CreateArenaMist("BossMist_Right", new Vector3(9f, 106.4f, 0), new Vector2(2f, 0.8f));

            GameObject bossObj = new GameObject("LaSombraMayor");
            bossObj.tag = "Enemy";
            bossObj.layer = enemyLayer;
            bossObj.transform.position = new Vector3(6f, 107.6f, 0);

            SpriteRenderer bossSr = bossObj.AddComponent<SpriteRenderer>();
            bossSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/Characters/Enemies/boss_idle.png");
            bossSr.sortingOrder = 5;
            Animator bossAnim = bossObj.AddComponent<Animator>();
            bossAnim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{ANIMS_PATH}/GreaterShadow_Controller.controller");
            AttachGlowHalo(bossObj, new Color(0.95f, 0.15f, 0.3f, 0.5f), 2.4f, Vector3.zero, 4);

            BoxCollider2D bossCol = bossObj.AddComponent<BoxCollider2D>();
            bossCol.size = new Vector2(1.6f, 1.8f);

            Rigidbody2D bossRb = bossObj.AddComponent<Rigidbody2D>();
            bossRb.gravityScale = 3f;
            bossRb.constraints = RigidbodyConstraints2D.FreezeRotation;

            GreaterShadowBoss boss = bossObj.AddComponent<GreaterShadowBoss>();

            GameObject triggerObj = new GameObject("BossArenaTrigger");
            triggerObj.layer = interactableLayer;
            triggerObj.transform.position = new Vector3(0f, 107.5f, 0);
            BoxCollider2D triggerCol = triggerObj.AddComponent<BoxCollider2D>();
            triggerCol.size = new Vector2(16f, 3f);
            triggerCol.isTrigger = true;
            BossArenaTrigger arenaTrigger = triggerObj.AddComponent<BossArenaTrigger>();
            arenaTrigger.SetBoss(boss);

            boss.ConfigureArena(
                new GameObject[] { barrierL, barrierR },
                new GameObject[] { mistL, mistR },
                triggerCol,
                new Vector2(-2f, 107f),
                new Vector2(2f, 110f),
                new Vector2(-8f, 0f),
                new Vector2(8f, 114f),
                107.5f
            );
        }

        private static GameObject CreateArenaBarrier(string name, Vector3 pos, Vector2 size, Sprite sprite, int layer)
        {
            GameObject b = new GameObject(name);
            b.layer = layer;
            b.transform.position = pos;
            SpriteRenderer sr = b.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = new Color(0.75f, 0.2f, 0.35f, 0.85f);
            sr.sortingOrder = 2;
            BoxCollider2D col = b.AddComponent<BoxCollider2D>();
            col.size = size;
            b.SetActive(false);
            return b;
        }

        private static GameObject CreateArenaMist(string name, Vector3 pos, Vector2 size)
        {
            GameObject m = new GameObject(name);
            m.transform.position = pos;
            Sprite mistSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/Environment/toxic_mist.png");
            SpriteRenderer sr = m.AddComponent<SpriteRenderer>();
            if (mistSprite != null)
            {
                sr.sprite = mistSprite;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = size;
            }
            sr.sortingOrder = 6;
            BoxCollider2D col = m.AddComponent<BoxCollider2D>();
            col.size = new Vector2(size.x, size.y * 0.8f);
            col.isTrigger = true;
            m.AddComponent<ToxicMist>();
            m.SetActive(false);
            return m;
        }

        private static void GetLayers(out int groundLayer, out int playerLayer, out int enemyLayer, out int interactableLayer)
        {
            EnsureTagExists("Player");
            EnsureTagExists("Enemy");
            EnsureTagExists("Checkpoint");
            EnsureTagExists("Interactable");

            groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 0;
            playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer < 0) playerLayer = 0;
            enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer < 0) enemyLayer = 0;
            interactableLayer = LayerMask.NameToLayer("Interactable");
            if (interactableLayer < 0) interactableLayer = 0;
        }

        private static void EnsureTagExists(string tagName)
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName) return;
            }
            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
            tagManager.ApplyModifiedProperties();
        }

        private static void SetupCoreAndCamera(Vector3 camPos, Color bgColor, Vector2 minBounds, Vector2 maxBounds, Color ambientMoteColor)
        {
            GameObject cameraObj = new GameObject("Main Camera");
            cameraObj.tag = "MainCamera";
            Camera cam = cameraObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.backgroundColor = bgColor;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cameraObj.transform.position = camPos;
            cameraObj.AddComponent<AudioListener>();
            CameraFollow2D camFollow = cameraObj.AddComponent<CameraFollow2D>();
            camFollow.SetBounds(minBounds, maxBounds);

            GameObject gmObj = new GameObject("GameManager");
            gmObj.AddComponent<GameManager>();
            gmObj.AddComponent<AudioManager>();
            VFXManager vfx = gmObj.AddComponent<VFXManager>();
            vfx.SetAmbientColor(ambientMoteColor);

            // GameHUD en su propio GameObject para que no sea destruido por el singleton de GameManager al cambiar de escena
            GameObject hudObj = new GameObject("GameHUD");
            hudObj.AddComponent<GameHUD>();
        }

        private static void CreateParallaxLayer(string bgSpriteName, Vector2 size, float factorX, float factorY)
        {
            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/Environment/{bgSpriteName}");
            GameObject bgObj = new GameObject($"Parallax_{bgSpriteName}");
            bgObj.transform.position = new Vector3(0f, 0f, 10f);

            SpriteRenderer sr = bgObj.AddComponent<SpriteRenderer>();
            if (bgSprite != null)
            {
                sr.sprite = bgSprite;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = size;
            }
            sr.sortingOrder = -10;

            ParallaxBackground pb = bgObj.AddComponent<ParallaxBackground>();
            pb.Configure(factorX, factorY, new Vector3(0f, 0f, 10f));
        }

        private static void AttachGlowHalo(GameObject parent, Color color, float scale, Vector3 localOffset, int sortingOrder)
        {
            Sprite haloSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/VFX/glow_halo.png");
            if (haloSprite == null || parent == null) return;

            GameObject halo = new GameObject("GlowHalo");
            halo.transform.SetParent(parent.transform);
            halo.transform.localPosition = localOffset;
            halo.transform.localScale = Vector3.one * scale;
            SpriteRenderer hsr = halo.AddComponent<SpriteRenderer>();
            hsr.sprite = haloSprite;
            hsr.color = color;
            hsr.sortingOrder = sortingOrder;
        }

        private static void CreateSpritePlatform(string name, Vector3 pos, Vector2 size, Sprite sprite, int layer)
        {
            GameObject plat = new GameObject(name);
            plat.layer = layer;
            plat.transform.position = pos;

            SpriteRenderer sr = plat.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = 1;

            BoxCollider2D bc = plat.AddComponent<BoxCollider2D>();
            bc.size = size;
        }

        private static void CreateMovingPlatform(string name, Vector3 pos, Vector2 size, Vector3 offset, float speed, Sprite sprite, int layer)
        {
            GameObject plat = new GameObject(name);
            plat.layer = layer;
            plat.transform.position = pos;

            SpriteRenderer sr = plat.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = new Color(0.8f, 0.7f, 1f);
            sr.sortingOrder = 1;

            BoxCollider2D bc = plat.AddComponent<BoxCollider2D>();
            bc.size = size;

            MovingPlatform mp = plat.AddComponent<MovingPlatform>();
            mp.Configure(offset, speed);
        }

        private static void CreateSpikeTrap(string name, Vector3 pos, Vector2 size, Sprite sprite, int layer)
        {
            GameObject spikeObj = new GameObject(name);
            spikeObj.layer = layer;
            spikeObj.transform.position = pos;

            SpriteRenderer sr = spikeObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = 2;

            BoxCollider2D bc = spikeObj.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(size.x * 0.9f, size.y * 0.7f);
            bc.isTrigger = true;

            spikeObj.AddComponent<SpikeTrap>();
        }

        private static void CreateLantern(string name, Vector3 pos, int layer)
        {
            GameObject lanternObj = new GameObject(name);
            lanternObj.tag = "Checkpoint";
            lanternObj.layer = layer;
            lanternObj.transform.position = pos;
            SpriteRenderer lanternSr = lanternObj.AddComponent<SpriteRenderer>();
            lanternSr.sortingOrder = 3;
            Animator lanternAnim = lanternObj.AddComponent<Animator>();
            lanternAnim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{ANIMS_PATH}/BlueLantern_Controller.controller");
            BoxCollider2D lanternCol = lanternObj.AddComponent<BoxCollider2D>();
            lanternCol.size = new Vector2(1f, 1.6f);
            lanternCol.isTrigger = true;
            lanternObj.AddComponent<BlueLantern>();
            AttachGlowHalo(lanternObj, new Color(0.2f, 0.85f, 1f, 0.45f), 1.5f, new Vector3(0f, 0.2f, 0f), 2);
        }

        private static void CreateGuardian(Vector3 pos, int layer)
        {
            GameObject guardianObj = new GameObject("NPC_Guardian");
            guardianObj.tag = "Interactable";
            guardianObj.layer = layer;
            guardianObj.transform.position = pos;
            SpriteRenderer guardianSr = guardianObj.AddComponent<SpriteRenderer>();
            guardianSr.sortingOrder = 3;
            Animator guardianAnim = guardianObj.AddComponent<Animator>();
            guardianAnim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{ANIMS_PATH}/Guardian_Controller.controller");
            BoxCollider2D guardianCol = guardianObj.AddComponent<BoxCollider2D>();
            guardianCol.size = new Vector2(2f, 2.5f);
            guardianCol.isTrigger = true;
            guardianObj.AddComponent<NPCGuardian>();
        }

        private static SealedDoor CreateSealedDoor(string name, Vector3 pos, Sprite tileSprite, int layer)
        {
            GameObject doorObj = new GameObject(name);
            doorObj.layer = layer;
            doorObj.transform.position = pos;
            SpriteRenderer doorSr = doorObj.AddComponent<SpriteRenderer>();
            doorSr.sprite = tileSprite;
            doorSr.drawMode = SpriteDrawMode.Tiled;
            doorSr.size = new Vector2(0.9f, 3.6f);
            doorSr.color = new Color(0.75f, 0.4f, 0.3f);
            doorSr.sortingOrder = 2;
            BoxCollider2D doorCol = doorObj.AddComponent<BoxCollider2D>();
            doorCol.size = new Vector2(0.9f, 3.6f);
            return doorObj.AddComponent<SealedDoor>();
        }

        private static void CreateRuneSwitch(string name, Vector3 pos, SealedDoor targetDoor, int layer)
        {
            GameObject switchObj = new GameObject(name);
            switchObj.layer = layer;
            switchObj.transform.position = pos;
            SpriteRenderer swSr = switchObj.AddComponent<SpriteRenderer>();
            swSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/Environment/rune_switch_idle.png");
            swSr.sortingOrder = 3;
            Animator swAnim = switchObj.AddComponent<Animator>();
            swAnim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{ANIMS_PATH}/RuneSwitch_Controller.controller");
            CircleCollider2D switchCol = switchObj.AddComponent<CircleCollider2D>();
            switchCol.radius = 0.55f;
            switchCol.isTrigger = true;
            TriggerableSwitch runeSwitch = switchObj.AddComponent<TriggerableSwitch>();
            if (runeSwitch.onActivated == null)
            {
                runeSwitch.onActivated = new UnityEngine.Events.UnityEvent();
            }
            if (targetDoor != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(runeSwitch.onActivated, targetDoor.OpenDoor);
            }
        }

        private static void CreateMemoryFragment(string name, Vector3 pos, string loreTitle, int layer)
        {
            GameObject fragObj = new GameObject(name);
            fragObj.tag = "Interactable";
            fragObj.layer = layer;
            fragObj.transform.position = pos;
            SpriteRenderer fragSr = fragObj.AddComponent<SpriteRenderer>();
            fragSr.sortingOrder = 4;
            Animator fragAnim = fragObj.AddComponent<Animator>();
            fragAnim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{ANIMS_PATH}/MemoryFragment_Controller.controller");
            CircleCollider2D fragCol = fragObj.AddComponent<CircleCollider2D>();
            fragCol.radius = 0.6f;
            fragCol.isTrigger = true;
            MemoryFragment mf = fragObj.AddComponent<MemoryFragment>();
            AttachGlowHalo(fragObj, new Color(0.4f, 0.9f, 1f, 0.55f), 1.3f, Vector3.zero, 3);

            SerializedObject so = new SerializedObject(mf);
            SerializedProperty prop = so.FindProperty("fragmentLore");
            if (prop != null)
            {
                prop.stringValue = loreTitle;
                so.ApplyModifiedProperties();
            }
        }

        private static void CreatePortal(string name, Vector3 pos, string targetScene, int reqFragments, Color tint, Sprite tileSprite, int layer)
        {
            GameObject portal = new GameObject(name);
            portal.layer = layer;
            portal.transform.position = pos;
            SpriteRenderer sr = portal.AddComponent<SpriteRenderer>();
            sr.sprite = tileSprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(1.5f, 3.6f);
            sr.color = tint;
            sr.sortingOrder = 2;
            BoxCollider2D col = portal.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.5f, 3.6f);
            col.isTrigger = true;
            LevelTransition lt = portal.AddComponent<LevelTransition>();

            SerializedObject so = new SerializedObject(lt);
            so.FindProperty("targetSceneName").stringValue = targetScene;
            so.FindProperty("requiredFragments").intValue = reqFragments;
            so.ApplyModifiedProperties();
        }

        private static void CreatePlayer(Vector3 pos, int layer)
        {
            GameObject playerObj = new GameObject("Lumen");
            playerObj.tag = "Player";
            playerObj.layer = layer;
            playerObj.transform.position = pos;

            SpriteRenderer playerSr = playerObj.AddComponent<SpriteRenderer>();
            playerSr.sortingOrder = 5;

            Animator playerAnim = playerObj.AddComponent<Animator>();
            playerAnim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{ANIMS_PATH}/Lumen_Controller.controller");

            CapsuleCollider2D playerCol = playerObj.AddComponent<CapsuleCollider2D>();
            playerCol.size = new Vector2(0.65f, 1.0f);
            playerCol.offset = new Vector2(0f, 0f);

            Rigidbody2D playerRb = playerObj.AddComponent<Rigidbody2D>();
            playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            playerRb.constraints = RigidbodyConstraints2D.FreezeRotation;
            playerRb.gravityScale = 2.8f;

            playerObj.AddComponent<PlayerStats>();
            playerObj.AddComponent<PlayerController2D>();
            PlayerCombat combat = playerObj.AddComponent<PlayerCombat>();
            AttachGlowHalo(playerObj, new Color(0.3f, 0.9f, 1f, 0.4f), 0.95f, new Vector3(0f, 0.1f, 0f), 4);

            SerializedObject soCombat = new SerializedObject(combat);
            SerializedProperty orbProp = soCombat.FindProperty("lightOrbPrefab");
            if (orbProp != null)
            {
                orbProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFABS_PATH}/LightOrb.prefab");
                soCombat.ApplyModifiedProperties();
            }
        }

        private static void CreateLesserShadow(string name, Vector3 pos, int layer)
        {
            GameObject enemyObj = new GameObject(name);
            enemyObj.tag = "Enemy";
            enemyObj.layer = layer;
            enemyObj.transform.position = pos;

            SpriteRenderer enemySr = enemyObj.AddComponent<SpriteRenderer>();
            enemySr.sortingOrder = 4;

            Animator enemyAnim = enemyObj.AddComponent<Animator>();
            enemyAnim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{ANIMS_PATH}/LesserShadow_Controller.controller");

            BoxCollider2D enemyCol = enemyObj.AddComponent<BoxCollider2D>();
            enemyCol.size = new Vector2(0.85f, 0.65f);

            Rigidbody2D enemyRb = enemyObj.AddComponent<Rigidbody2D>();
            enemyRb.constraints = RigidbodyConstraints2D.FreezeRotation;
            enemyRb.gravityScale = 3f;
            enemyObj.AddComponent<LesserShadow>();
        }

        private static void CreateCorruptor(string name, Vector3 pos, int layer)
        {
            GameObject corruptorObj = new GameObject(name);
            corruptorObj.tag = "Enemy";
            corruptorObj.layer = layer;
            corruptorObj.transform.position = pos;

            SpriteRenderer corruptorSr = corruptorObj.AddComponent<SpriteRenderer>();
            corruptorSr.sortingOrder = 4;

            Animator corruptorAnim = corruptorObj.AddComponent<Animator>();
            corruptorAnim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{ANIMS_PATH}/Corruptor_Controller.controller");

            CircleCollider2D corruptorCol = corruptorObj.AddComponent<CircleCollider2D>();
            corruptorCol.radius = 0.42f;

            Rigidbody2D corruptorRb = corruptorObj.AddComponent<Rigidbody2D>();
            corruptorRb.gravityScale = 0f;
            corruptorRb.constraints = RigidbodyConstraints2D.FreezeRotation;
            Corruptor corruptorComp = corruptorObj.AddComponent<Corruptor>();

            SerializedObject soCorruptor = new SerializedObject(corruptorComp);
            SerializedProperty spearProp = soCorruptor.FindProperty("boneSpearPrefab");
            if (spearProp != null)
            {
                spearProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFABS_PATH}/BoneSpear.prefab");
                soCorruptor.ApplyModifiedProperties();
            }
            return;
        }

        private static GameObject CreateLesserShadowObj(string name, Vector3 pos, int layer)
        {
            CreateLesserShadow(name, pos, layer);
            return GameObject.Find(name);
        }

        private static GameObject CreateCorruptorObj(string name, Vector3 pos, int layer)
        {
            CreateCorruptor(name, pos, layer);
            return GameObject.Find(name);
        }

        private static GameObject CreateShadowSentinel(string name, Vector3 pos, int layer)
        {
            GameObject sentinelObj = new GameObject(name);
            sentinelObj.tag = "Enemy";
            sentinelObj.layer = layer;
            sentinelObj.transform.position = pos;

            SpriteRenderer sr = sentinelObj.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/Characters/Enemies/sentinel_patrol.png");
            sr.sortingOrder = 4;

            Animator anim = sentinelObj.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{ANIMS_PATH}/ShadowSentinel_Controller.controller");

            BoxCollider2D col = sentinelObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.85f, 1.05f);

            Rigidbody2D rb = sentinelObj.AddComponent<Rigidbody2D>();
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.gravityScale = 3f;
            sentinelObj.AddComponent<ShadowSentinel>();
            return sentinelObj;
        }

        private static AmbushArena CreateAmbushArena(string name, Vector3 triggerPos, Vector2 triggerSize, int interactableLayer, SealedDoor[] gates, params GameObject[][] waves)
        {
            GameObject arenaObj = new GameObject(name);
            arenaObj.layer = interactableLayer;
            arenaObj.transform.position = triggerPos;
            BoxCollider2D col = arenaObj.AddComponent<BoxCollider2D>();
            col.size = triggerSize;
            col.isTrigger = true;
            AmbushArena arena = arenaObj.AddComponent<AmbushArena>();
            arena.Configure(gates, waves);
            return arena;
        }

        private static TriggerableSwitch CreateRuneSwitchObj(string name, Vector3 pos, SealedDoor targetDoor, int layer)
        {
            CreateRuneSwitch(name, pos, targetDoor, layer);
            return GameObject.Find(name)?.GetComponent<TriggerableSwitch>();
        }

        private static TimedRuneChallenge CreateTimedRuneChallenge(string name, Vector3 pos, TriggerableSwitch initiator, TriggerableSwitch[] targets, SealedDoor door, float duration)
        {
            GameObject challengeObj = new GameObject(name);
            challengeObj.transform.position = pos;
            TimedRuneChallenge challenge = challengeObj.AddComponent<TimedRuneChallenge>();
            challenge.Configure(initiator, targets, door, duration);
            return challenge;
        }

        private static void CreateToxicMist(string name, Vector3 pos, Vector2 size)
        {
            GameObject mistObj = new GameObject(name);
            mistObj.transform.position = pos;

            Sprite mistSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/Environment/toxic_mist.png");
            SpriteRenderer sr = mistObj.AddComponent<SpriteRenderer>();
            if (mistSprite != null)
            {
                sr.sprite = mistSprite;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = size;
            }
            sr.sortingOrder = 6;

            BoxCollider2D mistCol = mistObj.AddComponent<BoxCollider2D>();
            mistCol.size = new Vector2(size.x, size.y * 0.7f);
            mistCol.isTrigger = true;
            mistObj.AddComponent<ToxicMist>();
            ToxicMistSurface surface = mistObj.AddComponent<ToxicMistSurface>();
            surface.ApplySurfaceVisual();
        }
    }
}
#endif
