using UnityEngine;
using MementoMori.Combat;

namespace MementoMori.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class BoneSpearProjectile : MonoBehaviour
    {
        [SerializeField] private float speed = 7f;
        [SerializeField] private float damage = 18f;
        [SerializeField] private float homingDuration = 1.2f;
        [SerializeField] private float lifeTime = 4f;

        private Transform target;
        private GameObject owner;
        private Rigidbody2D rb;
        private float spawnTime;
        private bool isReflected = false;

        public bool IsReflected => isReflected;
        public float Damage => damage;

        public void Initialize(Transform targetTransform, GameObject ownerObj = null)
        {
            target = targetTransform;
            owner = ownerObj;
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            spawnTime = Time.time;
            if (Application.isPlaying) Destroy(gameObject, lifeTime);
        }

        private void FixedUpdate()
        {
            if (rb == null || isReflected) return;

            if (target != null && Time.time < spawnTime + homingDuration)
            {
                Vector2 direction = ((Vector2)target.position - rb.position).normalized;
                rb.linearVelocity = direction * speed;

                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                rb.rotation = angle;
            }
        }

        public bool TryReflect(PlayerCombat playerCombat)
        {
            if (isReflected || playerCombat == null || !playerCombat.IsParrying) return false;

            isReflected = true;
            damage *= 2f;

            Vector2 toOwner = owner != null ? ((Vector2)owner.transform.position - (Vector2)transform.position) : Vector2.zero;
            Vector2 reflectDir = toOwner.sqrMagnitude > 0.001f
                ? toOwner.normalized
                : (rb != null && rb.linearVelocity.sqrMagnitude > 0.01f ? -rb.linearVelocity.normalized : Vector2.right);

            if (rb != null)
            {
                rb.linearVelocity = reflectDir * (speed * 1.6f);
                rb.rotation = Mathf.Atan2(reflectDir.y, reflectDir.x) * Mathf.Rad2Deg;
            }

            playerCombat.OnParrySuccess(owner);
            return true;
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (!isReflected && collision.CompareTag("Player"))
            {
                if (collision.TryGetComponent<PlayerCombat>(out var combat) && TryReflect(combat))
                {
                    return;
                }

                if (collision.TryGetComponent<IDamageable>(out var playerDamageable))
                {
                    playerDamageable.TakeDamage(damage, rb != null ? rb.linearVelocity.normalized : Vector2.left);
                    SafeDestroy();
                }
            }
            else if (isReflected && collision.CompareTag("Enemy") && collision.TryGetComponent<IDamageable>(out var enemyDamageable))
            {
                enemyDamageable.TakeDamage(damage, rb != null ? rb.linearVelocity.normalized : Vector2.right);
                SafeDestroy();
            }
            else if (collision.gameObject.layer == LayerMask.NameToLayer("Ground") && !collision.isTrigger)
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
