using System.Collections;
using UnityEngine;

namespace MementoMori.Environment
{
    public class SealedDoor : MonoBehaviour
    {
        [Header("Puerta Sellada")]
        [SerializeField] private float openHeight = 3.5f;
        [SerializeField] private float openSpeed = 2.5f;
        [SerializeField] private int requiredActivations = 1;
        [SerializeField] private bool isOpen = false;

        private int currentActivations = 0;
        private Vector3 closedPos;
        private Vector3 openPos;

        public bool IsOpen => isOpen;
        public int RequiredActivations => requiredActivations;
        public int CurrentActivations => currentActivations;

        private void Awake()
        {
            closedPos = transform.position;
            openPos = closedPos + Vector3.up * openHeight;
        }

        public void SetRequiredActivations(int count)
        {
            requiredActivations = Mathf.Max(1, count);
        }

        public void OpenDoor()
        {
            if (isOpen) return;

            currentActivations++;
            if (currentActivations < requiredActivations)
            {
                Debug.Log($"[Memento Mori] Runa activada ({currentActivations}/{requiredActivations}) para {gameObject.name}.");
                return;
            }

            isOpen = true;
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
    }
}
