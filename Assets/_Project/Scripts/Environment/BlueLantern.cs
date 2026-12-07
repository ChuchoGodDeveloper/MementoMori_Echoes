using System;
using UnityEngine;
using MementoMori.Core;
using MementoMori.Persistence;
using MementoMori.Player;

namespace MementoMori.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class BlueLantern : MonoBehaviour
    {
        public const int MaxAllowedEchoSlots = 5;

        [Header("Farol Azul (Punto de Descanso)")]
        [SerializeField] private Color litColor = new Color(0.2f, 0.7f, 1f, 1f);
        [SerializeField] private SpriteRenderer flameRenderer;
        [SerializeField] private bool isActivated = false;

        [Header("Persistencia y Gestión de Ecos")]
        [SerializeField] private string lanternId = string.Empty;
        [SerializeField] private bool isSanctuaryLantern = true;

        private bool playerInRange = false;
        private bool isMenuOpen = false;

        public string LanternId => EnsureLanternId();
        public bool IsActivated => isActivated;
        public bool IsSanctuaryLantern => isSanctuaryLantern;
        public bool IsPlayerInRange => playerInRange;
        public bool IsMenuOpen => isMenuOpen;

        public event Action<BlueLantern> OnLanternMenuOpened;
        public event Action<BlueLantern> OnLanternMenuClosed;

        private void Awake()
        {
            EnsureLanternId();
        }

        private void Update()
        {
            if (!playerInRange || !isSanctuaryLantern) return;

            bool interact = false;
            try { interact = Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return); }
            catch (ArgumentException) { }

            if (interact)
            {
                if (isMenuOpen) CloseLanternMenu();
                else OpenLanternMenu();
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                playerInRange = true;
                ActivateLantern(collision.gameObject);
            }
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                playerInRange = false;
                CloseLanternMenu();
            }
        }

        public void SetPlayerInRangeForTesting(bool inRange)
        {
            playerInRange = inRange;
            if (!inRange)
            {
                CloseLanternMenu();
            }
        }

        public void ActivateLantern(GameObject player)
        {
            if (player != null && player.TryGetComponent<PlayerStats>(out var stats))
            {
                stats.RestoreFullStats();
            }

            if (!isActivated)
            {
                isActivated = true;
                if (flameRenderer != null)
                {
                    flameRenderer.color = litColor;
                }
            }

            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetTrigger("Ignite");
            AudioManager.Instance?.PlayCheckpointOrFragment();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetCheckpoint(transform.position);
            }

            if (GameSaveManager.Instance != null)
            {
                string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : string.Empty;
                GameSaveManager.Instance.State.ActivateLantern(
                    LanternId,
                    sceneName,
                    transform.position.x,
                    transform.position.y,
                    transform.position.z);
                GameSaveManager.Instance.Save();
            }
        }

        public bool OpenLanternMenu()
        {
            if (!isSanctuaryLantern || !playerInRange || isMenuOpen) return false;
            isMenuOpen = true;
            OnLanternMenuOpened?.Invoke(this);
            return true;
        }

        public void CloseLanternMenu()
        {
            if (!isMenuOpen) return;
            isMenuOpen = false;
            OnLanternMenuClosed?.Invoke(this);
        }

        public bool TryEquipEchoAtLantern(string echoId)
        {
            if (!isMenuOpen || GameSaveManager.Instance == null) return false;
            if (!GameSaveManager.Instance.State.EquipEcho(echoId)) return false;
            GameSaveManager.Instance.Save();
            return true;
        }

        public bool TryUnequipEchoAtLantern(string echoId)
        {
            if (!isMenuOpen || GameSaveManager.Instance == null) return false;
            if (!GameSaveManager.Instance.State.UnequipEcho(echoId)) return false;
            GameSaveManager.Instance.Save();
            return true;
        }

        public bool TryExpandEchoSlot(int fragmentCost = 3)
        {
            if (!isMenuOpen || GameSaveManager.Instance == null || fragmentCost <= 0) return false;
            var state = GameSaveManager.Instance.State;
            if (state.MaxEchoSlots >= MaxAllowedEchoSlots) return false;
            if (!state.SpendMemoryFragments(fragmentCost)) return false;

            state.SetMaxEchoSlots(state.MaxEchoSlots + 1);
            GameSaveManager.Instance.Save();
            return true;
        }

        private string EnsureLanternId()
        {
            if (!string.IsNullOrWhiteSpace(lanternId)) return lanternId;
            string sceneName = gameObject.scene.IsValid() && !string.IsNullOrEmpty(gameObject.scene.name)
                ? gameObject.scene.name
                : "Runtime";
            lanternId = $"lantern_{sceneName}_{Mathf.RoundToInt(transform.position.x * 10f)}_{Mathf.RoundToInt(transform.position.y * 10f)}";
            return lanternId;
        }
    }
}
