using System;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Core;
using MementoMori.Player;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Proyectil parabólico con mecha y soporte de reflejo por Parry (2x daño).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class ShadowBombProjectile : MonoBehaviour
    {
        [SerializeField] private float fuseDuration = 1.6f;
        [SerializeField] private float explosionRadius = 2.2f;
        [SerializeField] private float damage = 25f;
        [SerializeField] private float postureDamage = 25f;

        private GameObject owner;
        private Rigidbody2D rb;
        private float elapsedFuse = 0f;
        private bool isReflected = false;
        private bool hasExploded = false;

        public bool IsReflected => isReflected;
        public bool HasExploded => hasExploded;
        public float Damage => damage;
        public float ExplosionRadius => explosionRadius;
        public float FuseDuration => fuseDuration;

        public event Action<ShadowBombProjectile, Vector3> OnExploded;

        public void Initialize(Vector2 initialVelocity, float bombDamage, float radius = 2.2f, float fuse = 1.6f, GameObject ownerObj = null)
        {
            damage = Mathf.Max(0f, bombDamage);
            explosionRadius = Mathf.Max(0.2f, radius);
            fuseDuration = Mathf.Max(0.1f, fuse);
            owner = ownerObj;
            elapsedFuse = 0f;
            isReflected = false;
            hasExploded = false;

            rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.gravityScale = 1f;
                rb.linearVelocity = initialVelocity;
            }
        }

        private void Update()
        {
            TickFuse(Time.deltaTime);
        }

        public void TickFuse(float deltaTime)
        {
            if (hasExploded || deltaTime <= 0f || float.IsNaN(deltaTime)) return;
            elapsedFuse += deltaTime;
            if (elapsedFuse >= fuseDuration)
            {
                Explode();
            }
        }

        public bool TryReflect(PlayerCombat playerCombat)
        {
            if (isReflected || hasExploded || playerCombat == null || !playerCombat.IsParrying) return false;

            isReflected = true;
            damage *= 2f;
            elapsedFuse = 0f;

            Vector2 toOwner = owner != null ? ((Vector2)owner.transform.position - (Vector2)transform.position) : Vector2.right;
            Vector2 dir = toOwner.sqrMagnitude > 0.001f ? toOwner.normalized : Vector2.right;
            if (rb != null)
            {
                rb.linearVelocity = dir * 11f + Vector2.up * 3f;
            }

            playerCombat.OnParrySuccess(owner);
            return true;
        }

        public void Explode()
        {
            if (hasExploded) return;
            hasExploded = true;

            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);
            foreach (var col in hits)
            {
                if (col == null || col.gameObject == gameObject) continue;
                Vector2 dir = ((Vector2)col.transform.position - (Vector2)transform.position).normalized;
                if (dir.sqrMagnitude < 0.001f) dir = Vector2.up;

                if (!isReflected && col.CompareTag("Player"))
                {
                    if (col.TryGetComponent<PlayerCombat>(out var combat) && TryReflect(combat))
                    {
                        hasExploded = false;
                        return;
                    }

                    if (col.TryGetComponent<PlayerStats>(out var stats))
                    {
                        stats.TakeDamage(damage, dir, owner != null ? owner : gameObject);
                        stats.Posture?.AddPostureDamage(postureDamage);
                    }
                    else if (col.TryGetComponent<IDamageable>(out var playerDmg))
                    {
                        playerDmg.TakeDamage(damage, dir);
                    }
                }
                else if (isReflected && col.TryGetComponent<EnemyBase>(out var enemy))
                {
                    enemy.TakeHit(new DamageContext
                    {
                        Damage = damage,
                        PostureDamage = postureDamage * 1.5f,
                        HitDirection = dir,
                        IsParryRiposte = true,
                        IsMemoryRend = false,
                        BypassesShield = true
                    });
                }
            }

            VFXManager.Instance?.SpawnShadowExplosion(transform.position, explosionRadius);
            AudioManager.Instance?.PlayExplosion();
            CameraFollow2D.Instance?.TriggerShake(0.1f, 0.16f);
            OnExploded?.Invoke(this, transform.position);

            if (Application.isPlaying)
            {
                Destroy(gameObject);
            }
            else
            {
                DestroyImmediate(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (hasExploded || collision == null) return;
            if (owner != null && collision.gameObject == owner && !isReflected) return;

            if (!isReflected && collision.CompareTag("Player"))
            {
                if (collision.TryGetComponent<PlayerCombat>(out var combat) && TryReflect(combat))
                {
                    return;
                }
                Explode();
            }
            else if (isReflected && collision.GetComponent<EnemyBase>() != null)
            {
                Explode();
            }
            else if (!collision.isTrigger && collision.gameObject.layer == LayerMask.NameToLayer("Ground"))
            {
                Explode();
            }
        }
    }
}
