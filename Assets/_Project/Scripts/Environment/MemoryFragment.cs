using UnityEngine;
using MementoMori.Core;

namespace MementoMori.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class MemoryFragment : MonoBehaviour
    {
        [Header("Fragmento de Memoria")]
        [SerializeField] private float floatAmplitude = 0.25f;
        [SerializeField] private float floatSpeed = 2f;
        [SerializeField] private string fragmentLore = "Recuerdo del Despertar";
        [SerializeField] private bool isCollected = false;

        private Vector3 startPos;

        private void Start()
        {
            startPos = transform.position;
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

        private void Collect()
        {
            isCollected = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.CollectFragment();
            }
            AudioManager.Instance?.PlayCheckpointOrFragment();

            Debug.Log($"[Memento Mori] ¡Fragmento de Memoria recolectado: {fragmentLore}!");

            // Ocultar colisionador y sprite
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = false;

            Destroy(gameObject, 0.5f);
        }
    }
}
