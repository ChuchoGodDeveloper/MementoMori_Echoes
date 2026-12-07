using UnityEngine;
using MementoMori.Core;
using MementoMori.Persistence;

namespace MementoMori.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class MemoryFragment : MonoBehaviour
    {
        [Header("Fragmento de Memoria")]
        [SerializeField] private string fragmentId = string.Empty;
        [SerializeField] private float floatAmplitude = 0.25f;
        [SerializeField] private float floatSpeed = 2f;
        [SerializeField] private string fragmentLore = "Recuerdo del Despertar";
        [SerializeField] private bool isCollected = false;

        private Vector3 startPos;

        public string FragmentId => EnsureFragmentId();
        public bool IsCollected => isCollected;

        public void SetPersistentId(string id) => fragmentId = id ?? string.Empty;

        private void Start()
        {
            startPos = transform.position;
            ApplyPersistedState();
        }

        public void ApplyPersistedState()
        {
            if (GameSaveManager.Instance != null && GameSaveManager.Instance.State.HasCollectedFragment(FragmentId))
            {
                isCollected = true;
                gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (isCollected) return;

            // Flotación suave
            float newY = startPos.y + Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
            transform.position = new Vector3(startPos.x, newY, startPos.z);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (isCollected) return;

            if (collision.CompareTag("Player"))
            {
                Collect();
            }
        }

        public void Collect()
        {
            if (isCollected) return;
            isCollected = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.CollectFragment();
            }
            if (GameSaveManager.Instance != null)
            {
                GameSaveManager.Instance.State.CollectFragment(FragmentId);
                GameSaveManager.Instance.Save();
            }
            AudioManager.Instance?.PlayCheckpointOrFragment();

            Debug.Log($"[Memento Mori] ¡Fragmento de Memoria recolectado: {fragmentLore}!");

            // Ocultar colisionador y sprite
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = false;

            if (Application.isPlaying) Destroy(gameObject, 0.5f);
        }

        private string EnsureFragmentId()
        {
            if (!string.IsNullOrWhiteSpace(fragmentId)) return fragmentId;
            string sceneName = gameObject.scene.IsValid() && !string.IsNullOrEmpty(gameObject.scene.name)
                ? gameObject.scene.name
                : "Runtime";
            fragmentId = $"frag_{sceneName}_{Mathf.RoundToInt(transform.position.x * 10f)}_{Mathf.RoundToInt(transform.position.y * 10f)}";
            return fragmentId;
        }
    }
}
