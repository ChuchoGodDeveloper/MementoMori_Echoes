using System.Collections;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Core;
using MementoMori.Player;

namespace MementoMori.Enemies
{
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        [Header("Estadísticas Base")]
        [SerializeField] protected float maxHealth = 50f;
        [SerializeField] protected float currentHealth;
        [SerializeField] protected float contactDamage = 15f;
        [SerializeField] protected float knockbackForce = 3.0f;
        [SerializeField] protected bool applyVerticalKnockback = true;
        [SerializeField] protected SpriteRenderer spriteRenderer;

        protected Rigidbody2D rb;
        protected Animator animator;
        protected bool isDead = false;
        protected float stunTimer = 0f;

        public bool IsDead => isDead;
        public bool IsStunned => stunTimer > 0f;
        public Vector2 Velocity => rb != null ? rb.linearVelocity : Vector2.zero;

        protected virtual void Awake()
        {
            currentHealth = maxHealth;
            rb = GetComponent<Rigidbody2D>();
            animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        protected virtual void Update()
        {
            if (stunTimer > 0f)
            {
                stunTimer -= Time.deltaTime;
                if (stunTimer <= 0f && spriteRenderer != null)
                {
                    spriteRenderer.color = Color.white;
                }
            }
        }

        public virtual void Stun(float duration)
        {
            if (isDead) return;
            stunTimer = Mathf.Max(stunTimer, duration);
            if (rb != null) rb.linearVelocity = Vector2.zero;
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.9f, 0.35f, 1f);
        }

        public virtual void TakeDamage(float amount, Vector2 hitDirection)
        {
            if (isDead) return;

            currentHealth -= amount;

            if (rb != null)
            {
                float kbX = Mathf.Clamp(hitDirection.x * knockbackForce, -3.0f, 3.0f);
                float kbY = applyVerticalKnockback ? 2.2f : 0f;
                rb.linearVelocity = new Vector2(kbX, kbY);
            }

            if (animator != null && currentHealth > 0)
            {
                animator.SetTrigger("Hurt");
            }

            if (Application.isPlaying)
            {
                StartCoroutine(FlashDamageRoutine());
            }

            if (currentHealth <= 0)
            {
                Die();
            }
        }

        protected virtual IEnumerator FlashDamageRoutine()
        {
            if (spriteRenderer != null)
            {
                Color original = spriteRenderer.color;
                spriteRenderer.color = new Color(1f, 0.2f, 0.2f, 1f);
                yield return new WaitForSeconds(0.12f);
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = original;
                }
            }
        }

        protected virtual void Die()
        {
            isDead = true;
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            if (animator != null) animator.SetTrigger("Death");

            CameraFollow2D.Instance?.TriggerShake(0.09f, 0.14f);

            if (Application.isPlaying)
            {
                Destroy(gameObject, 0.2f);
            }
            else
            {
                DestroyImmediate(gameObject);
            }
        }

        protected virtual void OnCollisionEnter2D(Collision2D collision)
        {
            if (isDead || IsStunned) return;

            if (collision.gameObject.CompareTag("Player"))
            {
                Vector2 dir = (collision.transform.position - transform.position).normalized;
                if (collision.gameObject.TryGetComponent<PlayerStats>(out var stats))
                {
                    stats.TakeDamage(contactDamage, dir, gameObject);
                }
                else if (collision.gameObject.TryGetComponent<IDamageable>(out var playerDamageable))
                {
                    playerDamageable.TakeDamage(contactDamage, dir);
                }
            }
        }
    }
}
