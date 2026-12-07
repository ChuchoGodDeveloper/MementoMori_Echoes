using System.Collections.Generic;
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
        private bool isPiercing = false;
        private readonly HashSet<Collider2D> piercedTargets = new HashSet<Collider2D>();

        public bool IsPiercing => isPiercing;
        public float Damage => damage;

        public void ConfigureModifiers(bool piercing, float damageMultiplier = 1f)
        {
            isPiercing = piercing;
            damage = Mathf.Max(1f, damage * Mathf.Max(0.1f, damageMultiplier));
        }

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
                if (isPiercing && !piercedTargets.Add(collision)) return;
                damageable.TakeDamage(damage, rb.linearVelocity.normalized);
                if (!isPiercing) SafeDestroy();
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
