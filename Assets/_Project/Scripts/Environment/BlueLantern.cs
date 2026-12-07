using UnityEngine;
using MementoMori.Player;
using MementoMori.Core;

namespace MementoMori.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class BlueLantern : MonoBehaviour
    {
        [Header("Farol Azul (Punto de Descanso)")]
        [SerializeField] private Color litColor = new Color(0.2f, 0.7f, 1f, 1f);
        [SerializeField] private SpriteRenderer flameRenderer;
        [SerializeField] private bool isActivated = false;

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                ActivateLantern(collision.gameObject);
            }
        }

        private void ActivateLantern(GameObject player)
        {
            if (player.TryGetComponent<PlayerStats>(out var stats))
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

            // Registrar nuevo checkpoint en GameManager
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetTrigger("Ignite");
            AudioManager.Instance?.PlayCheckpointOrFragment();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetCheckpoint(transform.position);
            }
        }
    }
}
