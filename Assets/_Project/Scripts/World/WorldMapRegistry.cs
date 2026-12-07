using System;
using System.Collections.Generic;
using MementoMori.Persistence;

namespace MementoMori.World
{
    public enum RoomDiscoveryState
    {
        Unvisited = 0,
        Visited = 1,
        Cleared = 2
    }

    public enum RoomPointOfInterestType
    {
        BlueLantern = 0,
        Boss = 1,
        AbilitySeal = 2,
        Relic = 3
    }

    public class RoomPointOfInterest
    {
        public string Id { get; }
        public string Label { get; }
        public RoomPointOfInterestType Type { get; }
        public float PositionX { get; }
        public float PositionY { get; }

        public RoomPointOfInterest(string id, string label, RoomPointOfInterestType type, float x, float y)
        {
            Id = id ?? string.Empty;
            Label = label ?? string.Empty;
            Type = type;
            PositionX = x;
            PositionY = y;
        }
    }

    public class RoomMetadata
    {
        public string RoomId { get; }
        public string SceneName { get; }
        public string DisplayName { get; }
        public string ClearBossId { get; }
        public string ClearArenaId { get; }
        public List<RoomPointOfInterest> PointsOfInterest { get; } = new List<RoomPointOfInterest>();

        public RoomMetadata(string roomId, string sceneName, string displayName, string clearBossId = "", string clearArenaId = "")
        {
            RoomId = roomId ?? string.Empty;
            SceneName = sceneName ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            ClearBossId = clearBossId ?? string.Empty;
            ClearArenaId = clearArenaId ?? string.Empty;
        }
    }

    /// <summary>
    /// Registro puro en C# de salas, puntos de interés y estado de descubrimiento del mapa Metroidvania.
    /// </summary>
    public class WorldMapRegistry
    {
        private readonly Dictionary<string, RoomMetadata> roomsById = new Dictionary<string, RoomMetadata>(StringComparer.Ordinal);
        private readonly List<RoomMetadata> orderedRooms = new List<RoomMetadata>();

        public IReadOnlyList<RoomMetadata> AllRooms => orderedRooms;

        public static WorldMapRegistry CreateDefault()
        {
            var reg = new WorldMapRegistry();

            var bosqueEntry = new RoomMetadata("room_bosque_entry", "BosqueDelOlvido_Tutorial", "Claro del Despertar");
            bosqueEntry.PointsOfInterest.Add(new RoomPointOfInterest("poi_bosque_lan1", "Farol del Claro", RoomPointOfInterestType.BlueLantern, 0f, 0f));
            reg.RegisterRoom(bosqueEntry);

            var bosqueDepths = new RoomMetadata("room_bosque_depths", "BosqueDelOlvido_Tutorial", "Espesura del Umbral", clearBossId: "boss_threshold_captain");
            bosqueDepths.PointsOfInterest.Add(new RoomPointOfInterest("poi_bosque_captain", "Capitán del Umbral", RoomPointOfInterestType.Boss, 40f, 0f));
            bosqueDepths.PointsOfInterest.Add(new RoomPointOfInterest("poi_bosque_relic_dash", "Reliquia de Dash", RoomPointOfInterestType.Relic, 35f, 4f));
            reg.RegisterRoom(bosqueDepths);

            var cavernasEntry = new RoomMetadata("room_cavernas_entry", "CavernasDelLamento", "Gruta de los Ecos");
            cavernasEntry.PointsOfInterest.Add(new RoomPointOfInterest("poi_cav_lan1", "Farol de la Gruta", RoomPointOfInterestType.BlueLantern, 0f, 0f));
            reg.RegisterRoom(cavernasEntry);

            var cavernasRuins = new RoomMetadata("room_cavernas_ruins", "CavernasDelLamento", "Santuario de Ceniza", clearBossId: "boss_ash_weaver");
            cavernasRuins.PointsOfInterest.Add(new RoomPointOfInterest("poi_cav_weaver", "Tejedora de Ceniza", RoomPointOfInterestType.Boss, 50f, -10f));
            cavernasRuins.PointsOfInterest.Add(new RoomPointOfInterest("poi_cav_seal", "Sello de Memoria", RoomPointOfInterestType.AbilitySeal, 45f, -5f));
            reg.RegisterRoom(cavernasRuins);

            var torreonAscent = new RoomMetadata("room_torreon_ascent", "TorreonDelJuicio", "Ascenso del Juicio");
            torreonAscent.PointsOfInterest.Add(new RoomPointOfInterest("poi_torreon_lan1", "Farol del Torreón", RoomPointOfInterestType.BlueLantern, 0f, 20f));
            reg.RegisterRoom(torreonAscent);

            var torreonSummit = new RoomMetadata("room_torreon_summit", "TorreonDelJuicio", "Cima del Juicio", clearBossId: "boss_greater_shadow");
            torreonSummit.PointsOfInterest.Add(new RoomPointOfInterest("poi_torreon_boss", "La Sombra Mayor", RoomPointOfInterestType.Boss, 0f, 108f));
            reg.RegisterRoom(torreonSummit);

            return reg;
        }

        public void RegisterRoom(RoomMetadata room)
        {
            if (room == null || string.IsNullOrWhiteSpace(room.RoomId)) return;
            if (!roomsById.ContainsKey(room.RoomId))
            {
                orderedRooms.Add(room);
            }
            roomsById[room.RoomId] = room;
        }

        public RoomMetadata GetRoom(string roomId)
        {
            if (string.IsNullOrWhiteSpace(roomId)) return null;
            return roomsById.TryGetValue(roomId, out var meta) ? meta : null;
        }

        public List<RoomMetadata> GetRoomsByScene(string sceneName)
        {
            var result = new List<RoomMetadata>();
            if (string.IsNullOrWhiteSpace(sceneName)) return result;
            foreach (var r in orderedRooms)
            {
                if (string.Equals(r.SceneName, sceneName, StringComparison.Ordinal))
                {
                    result.Add(r);
                }
            }
            return result;
        }

        public RoomDiscoveryState GetRoomState(string roomId, ProgressionState state)
        {
            if (state == null || string.IsNullOrWhiteSpace(roomId)) return RoomDiscoveryState.Unvisited;
            if (!state.IsRoomVisited(roomId)) return RoomDiscoveryState.Unvisited;

            RoomMetadata meta = GetRoom(roomId);
            if (meta != null)
            {
                if (!string.IsNullOrEmpty(meta.ClearBossId) && state.IsBossDefeated(meta.ClearBossId))
                {
                    return RoomDiscoveryState.Cleared;
                }
                if (!string.IsNullOrEmpty(meta.ClearArenaId) && state.IsArenaCleared(meta.ClearArenaId))
                {
                    return RoomDiscoveryState.Cleared;
                }
            }

            return RoomDiscoveryState.Visited;
        }

        public float GetDiscoveryProgress(ProgressionState state)
        {
            if (orderedRooms.Count == 0 || state == null) return 0f;
            int visited = 0;
            foreach (var r in orderedRooms)
            {
                if (state.IsRoomVisited(r.RoomId)) visited++;
            }
            return (float)visited / orderedRooms.Count;
        }
    }
}
