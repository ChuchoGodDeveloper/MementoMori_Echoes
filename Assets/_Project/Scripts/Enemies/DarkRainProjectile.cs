using UnityEngine;
using MementoMori.Combat;

namespace MementoMori.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class DarkRainProjectile : MonoBehaviour
    {
        [SerializeField] private float fallSpeed = 11f;
        [SerializeField] private float damage = 15f;
        [SerializeField] private float lifeTime = 3.5f;

        private Rigidbody2D rb;

        public void Initialize(float speedOverride = 11f)
        {
            fallSpeed = speedOverride;
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.down * fallSpeed;
            if (Application.isPlaying) Destroy(gameObject, lifeTime);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                if (collision.TryGetComponent<PlayerCombat>(out var combat) && combat.IsParrying)
                {
                    combat.OnParrySuccess(null);
                    SafeDestroy();
                    return;
                }

                if (collision.TryGetComponent<IDamageable>(out var playerDamageable))
                {
                    playerDamageable.TakeDamage(damage, Vector2.down);
                    SafeDestroy();
                    return;
                }
            }

            if (collision.gameObject.layer == LayerMask.NameToLayer("Ground") && !collision.isTrigger)
            {
                SafeDestroy();
            }
        }

        private void SafeDestroy()
        {
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }
}
