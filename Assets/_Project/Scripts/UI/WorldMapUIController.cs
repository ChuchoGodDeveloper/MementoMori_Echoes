using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MementoMori.Persistence;
using MementoMori.World;

namespace MementoMori.UI
{
    public enum BiomeFilter
    {
        All = 0,
        BosqueDelOlvido = 1,
        CavernasDelLamento = 2,
        TorreonDelJuicio = 3
    }

    public class MapRoomViewModel
    {
        public string RoomId { get; set; }
        public string DisplayName { get; set; }
        public string SceneName { get; set; }
        public BiomeFilter Biome { get; set; }
        public RoomDiscoveryState State { get; set; }
        public Vector2 GridPosition { get; set; }
        public IReadOnlyList<RoomPointOfInterest> PointsOfInterest { get; set; }
    }

    /// <summary>
    /// Controlador de la pantalla de Mapa del Mundo consumiendo WorldMapRegistry y ProgressionState.
    /// </summary>
    public class WorldMapUIController : MonoBehaviour
    {
        [Header("Referencias UGUI Opcionales")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text discoveryPercentageText;

        private WorldMapRegistry registry;
        private ProgressionState progressionState;
        private readonly List<MapRoomViewModel> visibleRooms = new List<MapRoomViewModel>();

        public bool IsOpen { get; private set; }
        public BiomeFilter ActiveFilter { get; private set; } = BiomeFilter.All;
        public float DiscoveryPercentage { get; private set; }
        public IReadOnlyList<MapRoomViewModel> VisibleRooms => visibleRooms;

        public event Action<WorldMapUIController> OnMapRefreshed;

        public void BindRuntimeViews(GameObject root, Text discoveryPct)
        {
            if (root != null) panelRoot = root;
            if (discoveryPct != null) discoveryPercentageText = discoveryPct;
            if (panelRoot != null) panelRoot.SetActive(IsOpen);
            Refresh();
        }

        private void Awake()
        {
            if (registry == null) registry = WorldMapRegistry.CreateDefault();
            if (progressionState == null && GameSaveManager.Instance != null)
            {
                progressionState = GameSaveManager.Instance.State;
            }
        }

        public void Initialize(WorldMapRegistry mapRegistry, ProgressionState state)
        {
            registry = mapRegistry ?? WorldMapRegistry.CreateDefault();
            progressionState = state ?? (GameSaveManager.Instance != null ? GameSaveManager.Instance.State : null);
            Refresh();
        }

        public void OpenMap()
        {
            IsOpen = true;
            Refresh();
        }

        public void CloseMap()
        {
            IsOpen = false;
            Refresh();
        }

        public void ToggleMap()
        {
            IsOpen = !IsOpen;
            Refresh();
        }

        public void SetBiomeFilter(BiomeFilter filter)
        {
            ActiveFilter = filter;
            Refresh();
        }

        public void Refresh()
        {
            if (registry == null) registry = WorldMapRegistry.CreateDefault();
            visibleRooms.Clear();

            DiscoveryPercentage = registry.GetDiscoveryProgress(progressionState) * 100f;

            for (int i = 0; i < registry.AllRooms.Count; i++)
            {
                RoomMetadata meta = registry.AllRooms[i];
                BiomeFilter biome = ResolveBiome(meta.SceneName);
                if (ActiveFilter != BiomeFilter.All && biome != ActiveFilter) continue;

                visibleRooms.Add(new MapRoomViewModel
                {
                    RoomId = meta.RoomId,
                    DisplayName = meta.DisplayName,
                    SceneName = meta.SceneName,
                    Biome = biome,
                    State = registry.GetRoomState(meta.RoomId, progressionState),
                    GridPosition = new Vector2((i % 2) * 180f, -((int)biome - 1) * 120f),
                    PointsOfInterest = meta.PointsOfInterest
                });
            }

            if (panelRoot != null) panelRoot.SetActive(IsOpen);
            if (discoveryPercentageText != null) discoveryPercentageText.text = $"{DiscoveryPercentage:0}%";

            OnMapRefreshed?.Invoke(this);
        }

        public static BiomeFilter ResolveBiome(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return BiomeFilter.All;
            if (sceneName.IndexOf("Bosque", StringComparison.OrdinalIgnoreCase) >= 0) return BiomeFilter.BosqueDelOlvido;
            if (sceneName.IndexOf("Cavernas", StringComparison.OrdinalIgnoreCase) >= 0) return BiomeFilter.CavernasDelLamento;
            if (sceneName.IndexOf("Torreon", StringComparison.OrdinalIgnoreCase) >= 0) return BiomeFilter.TorreonDelJuicio;
            return BiomeFilter.All;
        }
    }
}
