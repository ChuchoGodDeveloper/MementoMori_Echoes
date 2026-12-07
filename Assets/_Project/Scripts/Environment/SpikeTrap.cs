using UnityEngine;
using MementoMori.Combat;

namespace MementoMori.Environment
{
    [RequireComponent(typeof(Collider2D))]
    public class SpikeTrap : MonoBehaviour, IDamageable
    {
        [Header("Trampa de Pinchos")]
        [SerializeField] private float damage = 20f;
        [SerializeField] private float damageCooldown = 0.7f;
        private float nextDamageTime = 0f;

        private void OnTriggerStay2D(Collider2D collision)
        {
            TryDamagePlayer(collision.gameObject);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            TryDamagePlayer(collision.gameObject);
        }

        private void TryDamagePlayer(GameObject target)
        {
            if (Time.time < nextDamageTime) return;
            if (!target.CompareTag("Player")) return;

            if (target.TryGetComponent<IDamageable>(out var damageable))
            {
                nextDamageTime = Time.time + damageCooldown;
                Vector2 dir = (target.transform.position - transform.position).normalized;
                if (dir.y < 0.2f) dir = new Vector2(dir.x, 0.7f).normalized;
                damageable.TakeDamage(damage, dir);
            }
        }

        // Permite hacer Pogo Jump sobre los pinchos al golpear hacia abajo con la Guadaña
        public void TakeDamage(float amount, Vector2 hitDirection)
        {
            // Los pinchos son indestructibles, pero registran el impacto para el rebote táctico
        }
    }
}
