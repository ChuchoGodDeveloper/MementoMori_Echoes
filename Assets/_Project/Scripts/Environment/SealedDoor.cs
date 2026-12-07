using System.Collections;
using UnityEngine;
using MementoMori.Persistence;

namespace MementoMori.Environment
{
    public class SealedDoor : MonoBehaviour
    {
        [Header("Puerta Sellada")]
        [SerializeField] private string doorId = string.Empty;
        [SerializeField] private float openHeight = 3.5f;
        [SerializeField] private float openSpeed = 2.5f;
        [SerializeField] private int requiredActivations = 1;
        [SerializeField] private bool isOpen = false;

        private int currentActivations = 0;
        private Vector3 closedPos;
        private Vector3 openPos;

        public string DoorId => EnsureDoorId();
        public bool IsOpen => isOpen;
        public int RequiredActivations => requiredActivations;
        public int CurrentActivations => currentActivations;

        public void SetPersistentId(string id) => doorId = id ?? string.Empty;

        private bool positionsInitialized = false;

        private void Awake()
        {
            EnsurePositionsInitialized();
        }

        private void Start()
        {
            ApplyPersistedState();
        }

        private void EnsurePositionsInitialized()
        {
            if (positionsInitialized) return;
            positionsInitialized = true;
            if (isOpen)
            {
                openPos = transform.position;
                closedPos = openPos - Vector3.up * openHeight;
            }
            else
            {
                closedPos = transform.position;
                openPos = closedPos + Vector3.up * openHeight;
            }
        }

        public void ApplyPersistedState()
        {
            EnsurePositionsInitialized();
            if (GameSaveManager.Instance != null && GameSaveManager.Instance.State.IsDoorOpened(DoorId))
            {
                isOpen = true;
                transform.position = openPos;
            }
        }

        public void SetRequiredActivations(int count)
        {
            requiredActivations = Mathf.Max(1, count);
        }

        public void OpenDoor()
        {
            EnsurePositionsInitialized();
            if (isOpen) return;

            currentActivations++;
            if (currentActivations < requiredActivations)
            {
                Debug.Log($"[Memento Mori] Runa activada ({currentActivations}/{requiredActivations}) para {gameObject.name}.");
                return;
            }

            isOpen = true;
            if (GameSaveManager.Instance != null)
            {
                GameSaveManager.Instance.State.MarkDoorOpened(DoorId);
                GameSaveManager.Instance.Save();
            }
            if (Application.isPlaying)
            {
                StopAllCoroutines();
                StartCoroutine(MoveDoorRoutine(openPos));
            }
            else
            {
                transform.position = openPos;
            }
        }

        public void CloseDoor()
        {
            EnsurePositionsInitialized();
            if (!isOpen) return;
            isOpen = false;
            currentActivations = 0;
            if (Application.isPlaying)
            {
                StopAllCoroutines();
                StartCoroutine(MoveDoorRoutine(closedPos));
            }
            else
            {
                transform.position = closedPos;
            }
        }

        private IEnumerator MoveDoorRoutine(Vector3 targetPos)
        {
            while (Vector3.Distance(transform.position, targetPos) > 0.05f)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetPos, openSpeed * Time.deltaTime);
                yield return null;
            }
            transform.position = targetPos;
        }

        private string EnsureDoorId()
        {
            if (!string.IsNullOrWhiteSpace(doorId)) return doorId;
            string sceneName = gameObject.scene.IsValid() && !string.IsNullOrEmpty(gameObject.scene.name)
                ? gameObject.scene.name
                : "Runtime";
            doorId = $"door_{sceneName}_{Mathf.RoundToInt(transform.position.x * 10f)}_{Mathf.RoundToInt(transform.position.y * 10f)}";
            return doorId;
        }
    }
}
