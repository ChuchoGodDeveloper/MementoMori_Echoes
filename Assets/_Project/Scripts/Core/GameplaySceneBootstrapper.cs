using UnityEngine;
using MementoMori.Combat;
using MementoMori.Echoes;
using MementoMori.Enemies;
using MementoMori.Environment;
using MementoMori.Narrative;
using MementoMori.Persistence;
using MementoMori.Player;
using MementoMori.UI;
using MementoMori.World;

namespace MementoMori.Core
{
    /// <summary>
    /// Enlaza automáticamente los sistemas de jugador, persistencia, mapa, jefes y los 6 controladores UI en escenas jugables.
    /// </summary>
    public class GameplaySceneBootstrapper : MonoBehaviour
    {
        private bool isBootstrapped = false;
        private GreaterShadowBoss boundGreaterBoss;
        private EndingScreenController endingController;

        public PlayerInputReader InputReader { get; private set; }
        public EchoLoadoutController EchoLoadout { get; private set; }
        public WorldMapTracker MapTracker { get; private set; }
        public GameHudController HudController { get; private set; }
        public LanternEchoMenuController LanternMenuController { get; private set; }
        public WorldMapUIController WorldMapController { get; private set; }
        public DialogueUIController DialogueController { get; private set; }
        public PauseSettingsUIController PauseSettingsController { get; private set; }
        public InventoryUIController InventoryController { get; private set; }
        public EndingScreenController EndingController => endingController;
        public CombatFeedbackCoordinator FeedbackCoordinator { get; private set; }
        public RuntimeUiOverlayBuilder UiOverlayBuilder { get; private set; }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void Start()
        {
            EnsureInitialized();
        }

        private void OnDestroy()
        {
            if (boundGreaterBoss != null)
            {
                boundGreaterBoss.OnBossDefeated -= HandleGreaterBossDefeated;
            }
        }

        public void EnsureInitialized()
        {
            if (isBootstrapped) return;

            PlayerController2D playerCtrl = FindAnyObjectByType<PlayerController2D>(FindObjectsInactive.Include);
            if (playerCtrl == null) return;

            isBootstrapped = true;

            GameSaveManager saveManager = GameSaveManager.GetOrCreate();
            ProgressionState state = saveManager.State;
            state.UnlockAbility(AbilityId.Scythe);
            state.UnlockAbility(AbilityId.Parry);
            GameObject playerGo = playerCtrl.gameObject;

            InputReader = GetOrAdd<PlayerInputReader>(playerGo);
            EchoLoadout = GetOrAdd<EchoLoadoutController>(playerGo);
            EchoLoadout.Initialize(state, EchoCatalog.GetById);

            if (playerGo.GetComponent<PostureSystem>() == null)
            {
                playerGo.AddComponent<PostureSystem>();
            }

            PlayerStats stats = playerGo.GetComponent<PlayerStats>();
            stats?.InitStats();
            playerCtrl.EnsureComponents();
            PlayerCombat combat = playerGo.GetComponent<PlayerCombat>();
            combat?.EnsureComponents();

            MapTracker = GetOrAdd<WorldMapTracker>(gameObject);
            string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : string.Empty;
            var registry = WorldMapRegistry.CreateDefault();
            var sceneRooms = registry.GetRoomsByScene(sceneName);
            if (sceneRooms.Count > 0)
            {
                MapTracker.Configure(sceneRooms[0].RoomId, sceneRooms[0].DisplayName);
                MapTracker.MarkCurrentRoomVisited(state);
            }

            HudController = FindOrAddUiController<GameHudController>();
            HudController.Bind(stats, state);

            LanternMenuController = FindOrAddUiController<LanternEchoMenuController>();
            BlueLantern firstLantern = FindAnyObjectByType<BlueLantern>(FindObjectsInactive.Include);
            if (firstLantern != null)
            {
                LanternMenuController.BindLantern(firstLantern, state, EchoLoadout);
            }

            WorldMapController = FindOrAddUiController<WorldMapUIController>();
            WorldMapController.Initialize(registry, state);

            DialogueController = FindOrAddUiController<DialogueUIController>();

            PauseSettingsController = FindOrAddUiController<PauseSettingsUIController>();
            PauseSettingsController.BindInputReader(InputReader);

            InventoryController = FindOrAddUiController<InventoryUIController>();
            InventoryController.Initialize(state, InputReader, registry);

            endingController = FindOrAddUiController<EndingScreenController>();

            DialogueController.TextSpeedMultiplier = PauseSettingsController.Accessibility.TextSpeedMultiplier;

            UiOverlayBuilder = GetOrAdd<RuntimeUiOverlayBuilder>(gameObject);
            UiOverlayBuilder.BuildOrBind(
                HudController,
                LanternMenuController,
                WorldMapController,
                DialogueController,
                PauseSettingsController,
                endingController,
                InventoryController,
                combat);

            FeedbackCoordinator = GetOrAdd<CombatFeedbackCoordinator>(gameObject);
            FeedbackCoordinator.Bind(stats, combat, PauseSettingsController);

            BossBase modularBoss = FindAnyObjectByType<BossBase>(FindObjectsInactive.Include);
            if (modularBoss != null)
            {
                HudController.BindBoss(modularBoss);
            }

            boundGreaterBoss = FindAnyObjectByType<GreaterShadowBoss>(FindObjectsInactive.Include);
            if (boundGreaterBoss != null)
            {
                if (modularBoss == null)
                {
                    HudController.BindLegacyBoss(boundGreaterBoss);
                }
                boundGreaterBoss.OnBossDefeated -= HandleGreaterBossDefeated;
                boundGreaterBoss.OnBossDefeated += HandleGreaterBossDefeated;
            }
        }

        private void HandleGreaterBossDefeated()
        {
            if (GameSaveManager.Instance != null)
            {
                GameSaveManager.Instance.State.MarkBossDefeated(EndingResolver.GreaterShadowBossId);
                GameSaveManager.Instance.Save();
                if (endingController != null && !endingController.IsOpen)
                {
                    endingController.ShowEnding(GameSaveManager.Instance.State);
                }
            }
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            T comp = target.GetComponent<T>();
            return comp != null ? comp : target.AddComponent<T>();
        }

        private T FindOrAddUiController<T>() where T : Component
        {
            T existing = FindAnyObjectByType<T>(FindObjectsInactive.Include);
            return existing != null ? existing : gameObject.AddComponent<T>();
        }
    }
}
