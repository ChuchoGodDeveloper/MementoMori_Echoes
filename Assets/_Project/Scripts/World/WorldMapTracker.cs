using System;
using UnityEngine;
using MementoMori.Persistence;

namespace MementoMori.World
{
    /// <summary>
    /// Componente de escena que registra salas visitadas en ProgressionState.
    /// </summary>
    public class WorldMapTracker : MonoBehaviour
    {
        [SerializeField] private string roomId = "room_bosque_entry";
        [SerializeField] private string displayName = "Claro del Despertar";
        [SerializeField] private bool markOnTriggerEnter = true;

        public string RoomId => roomId;
        public string DisplayName => displayName;

        public event Action<string> OnRoomDiscovered;

        public void Configure(string id, string roomDisplayName = "")
        {
            roomId = id ?? string.Empty;
            if (!string.IsNullOrEmpty(roomDisplayName)) displayName = roomDisplayName;
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (markOnTriggerEnter && collision.CompareTag("Player"))
            {
                MarkCurrentRoomVisited();
            }
        }

        public bool MarkCurrentRoomVisited(ProgressionState overrideState = null)
        {
            if (string.IsNullOrWhiteSpace(roomId)) return false;
            ProgressionState targetState = overrideState ?? (GameSaveManager.Instance != null ? GameSaveManager.Instance.State : null);
            if (targetState == null) return false;

            bool newlyVisited = targetState.MarkRoomVisited(roomId);
            if (newlyVisited)
            {
                if (overrideState == null && GameSaveManager.Instance != null)
                {
                    GameSaveManager.Instance.Save();
                }
                OnRoomDiscovered?.Invoke(roomId);
            }
            return newlyVisited;
        }
    }
}
