using UnityEngine;
using UnityEngine.SceneManagement;
using MementoMori.Core;
using MementoMori.Persistence;

namespace MementoMori.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class LevelTransition : MonoBehaviour
    {
        [Header("Transición de Nivel")]
        [SerializeField] private string targetSceneName = "CavernasDelLamento";
        [SerializeField] private string targetSpawnPointId = string.Empty;
        [SerializeField] private int requiredFragments = 1;
        [SerializeField] private bool requiresAbility = false;
        [SerializeField] private AbilityId requiredAbility = AbilityId.Dash;
        [SerializeField] private string lockedMessage = "Necesitas recolectar el Fragmento de Memoria para disipar el sello.";
        [SerializeField] private string unavailableMessage = "Esta zona aún se encuentra sellada (Próximamente).";

        private bool playerInRange = false;
        private bool sceneMissing = false;

        public string TargetSceneName => targetSceneName;
        public string TargetSpawnPointId => targetSpawnPointId;
        public int RequiredFragments => requiredFragments;
        public bool RequiresAbility => requiresAbility;
        public AbilityId RequiredAbility => requiredAbility;

        public void ConfigureTransition(
            string sceneName,
            string spawnId = "",
            int fragmentsRequired = 0,
            bool abilityRequired = false,
            AbilityId ability = AbilityId.Dash)
        {
            targetSceneName = sceneName ?? string.Empty;
            targetSpawnPointId = spawnId ?? string.Empty;
            requiredFragments = Mathf.Max(0, fragmentsRequired);
            requiresAbility = abilityRequired;
            requiredAbility = ability;
        }

        public bool CanEnter()
        {
            int fragments = GameManager.Instance != null ? GameManager.Instance.MemoryFragments : int.MaxValue;
            if (GameSaveManager.Instance != null)
            {
                fragments = Mathf.Max(
                    GameSaveManager.Instance.State.MemoryFragmentsCount,
                    GameManager.Instance != null ? GameManager.Instance.MemoryFragments : 0);
                if (requiresAbility && !GameSaveManager.Instance.State.HasAbility(requiredAbility))
                {
                    return false;
                }
            }

            if (GameManager.Instance == null && GameSaveManager.Instance == null) return true;
            return fragments >= requiredFragments;
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                playerInRange = true;
                if (CanEnter())
                {
                    LoadTargetScene();
                }
            }
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                playerInRange = false;
                sceneMissing = false;
            }
        }

        public void LoadTargetScene()
        {
            if (!Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                sceneMissing = true;
                Debug.Log($"[Memento Mori] La escena '{targetSceneName}' aún no está construida en el Build.");
                return;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetPendingSpawnPoint(targetSpawnPointId);
            }
            if (GameSaveManager.Instance != null)
            {
                GameSaveManager.Instance.State.SetCurrentScene(targetSceneName);
                GameSaveManager.Instance.Save();
            }

            Debug.Log($"[Memento Mori] Transicionando hacia: {targetSceneName}...");
            SceneManager.LoadScene(targetSceneName);
        }

        private void OnGUI()
        {
            if (!playerInRange) return;

            if (!CanEnter() || sceneMissing)
            {
                GUIStyle warningStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                warningStyle.normal.textColor = new Color(1f, 0.8f, 0.2f);

                string msg = !CanEnter() ? lockedMessage : unavailableMessage;
                Rect rect = new Rect((Screen.width - 540) / 2, Screen.height - 120, 540, 45);
                GUI.Box(rect, msg, warningStyle);
            }
        }
    }
}
