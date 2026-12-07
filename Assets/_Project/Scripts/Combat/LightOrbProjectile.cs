using UnityEngine;
using MementoMori.Environment;

namespace MementoMori.Combat
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class LightOrbProjectile : MonoBehaviour
    {
        [SerializeField] private float speed = 14f;
        [SerializeField] private float damage = 25f;
        [SerializeField] private float lifeTime = 3f;
        [SerializeField] private LayerMask collisionLayers;

        private Rigidbody2D rb;

        public void Initialize(Vector2 direction)
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.linearVelocity = direction.normalized * speed;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            if (Application.isPlaying) Destroy(gameObject, lifeTime);
        }

        private void SafeDestroy()
        {
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            // Dañar enemigo si es IDamageable
            if (collision.TryGetComponent<IDamageable>(out var damageable))
            {
                damageable.TakeDamage(damage, rb.linearVelocity.normalized);
                SafeDestroy();
                return;
            }

            // Activar interruptores lejanos
            if (collision.TryGetComponent<ISwitchTarget>(out var switchTarget))
            {
                switchTarget.ActivateSwitch();
                SafeDestroy();
                return;
            }

            // Si choca con el escenario (suelo/pared)
            if (((1 << collision.gameObject.layer) & collisionLayers) != 0)
            {
                SafeDestroy();
            }
        }
    }
}
