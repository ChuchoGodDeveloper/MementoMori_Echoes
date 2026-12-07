using System.Collections;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Core;
using MementoMori.Player;

namespace MementoMori.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class ShadowSentinel : EnemyBase
    {
        [Header("Centinela Umbrío")]
        [SerializeField] private float patrolSpeed = 1.8f;
        [SerializeField] private float chaseSpeed = 2.8f;
        [SerializeField] private float detectionRange = 8.5f;
        [SerializeField] private float attackRange = 1.85f;
        [SerializeField] private float attackCooldown = 1.7f;
        [SerializeField] private float telegraphDuration = 0.4f;
        [SerializeField] private float guardBreakDuration = 2.0f;

        private Transform playerTransform;
        private float facingDir = 1f;
        private float guardBrokenTimer = 0f;
        private float nextAttackTime = 0f;
        private bool isTelegraphing = false;
        private bool isAttacking = false;
        private bool initialized = false;

        public float FacingDirection => facingDir;
        public bool IsGuardBroken => guardBrokenTimer > 0f || IsStunned;
        public bool IsGuarding => !isDead && !IsGuardBroken && !isAttacking;

        protected override void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            maxHealth = 75f;
            contactDamage = 20f;
            knockbackForce = 2.2f;
            applyVerticalKnockback = false;
            base.Awake();
            if (rb != null)
            {
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            }
        }

        private void Start()
        {
            EnsureInitialized();
            FindPlayer();
        }

        private void FindPlayer()
        {
            if (playerTransform != null) return;
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        public void SetFacingDirection(float dir)
        {
            facingDir = dir >= 0f ? 1f : -1f;
            transform.rotation = facingDir > 0f ? Quaternion.Euler(0f, 0f, 0f) : Quaternion.Euler(0f, 180f, 0f);
        }

        protected override void Update()
        {
            base.Update();
            if (guardBrokenTimer > 0f)
            {
                guardBrokenTimer -= Time.deltaTime;
                if (guardBrokenTimer <= 0f && spriteRenderer != null && !IsStunned)
                {
                    spriteRenderer.color = Color.white;
                }
            }

            if (animator != null)
            {
                animator.SetBool("IsGuarding", IsGuarding);
                animator.SetBool("IsTelegraphing", isTelegraphing);
                animator.SetBool("IsStunned", IsGuardBroken);
            }

            if (isDead || IsGuardBroken)
            {
                if (rb != null && IsGuardBroken) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            FindPlayer();
            if (playerTransform == null) return;

            float dx = playerTransform.position.x - transform.position.x;
            float dist = Vector2.Distance(transform.position, playerTransform.position);

            // Fija orientación al iniciar telegrafía/ataque para permitir que Lúmen haga Dash por la espalda
            if (!isTelegraphing && !isAttacking && Mathf.Abs(dx) > 0.25f)
            {
                SetFacingDirection(dx);
            }

            if (dist <= attackRange && Time.time >= nextAttackTime && !isTelegraphing && !isAttacking)
            {
                StartCoroutine(AttackRoutine());
            }
            else if (dist <= detectionRange && dist > attackRange * 0.85f && !isTelegraphing && !isAttacking)
            {
                if (rb != null)
                {
                    rb.linearVelocity = new Vector2(facingDir * chaseSpeed, rb.linearVelocity.y);
                }
            }
            else if (!isTelegraphing && !isAttacking && rb != null)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
        }

        private IEnumerator AttackRoutine()
        {
            isTelegraphing = true;
            nextAttackTime = Time.time + attackCooldown;
            if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.45f, 0.5f, 1f);

            yield return new WaitForSeconds(telegraphDuration);
            if (isDead || IsGuardBroken)
            {
                isTelegraphing = false;
                yield break;
            }

            isTelegraphing = false;
            isAttacking = true;
            if (animator != null) animator.SetTrigger("Attack");
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            if (rb != null) rb.linearVelocity = new Vector2(facingDir * (chaseSpeed * 1.8f), rb.linearVelocity.y);

            Vector2 hitOrigin = (Vector2)transform.position + new Vector2(facingDir * 0.9f, 0f);
            Collider2D[] hits = Physics2D.OverlapCircleAll(hitOrigin, 1.15f);
            foreach (var col in hits)
            {
                if (col.CompareTag("Player") && col.TryGetComponent<PlayerStats>(out var stats))
                {
                    stats.TakeDamage(contactDamage, new Vector2(facingDir, 0.1f), gameObject);
                }
            }

            yield return new WaitForSeconds(0.28f);
            isAttacking = false;
        }

        public override void Stun(float duration)
        {
            base.Stun(duration);
            guardBrokenTimer = Mathf.Max(duration, guardBreakDuration);
            isTelegraphing = false;
            isAttacking = false;
        }

        public override void TakeDamage(float amount, Vector2 hitDirection)
        {
            EnsureInitialized();
            if (isDead) return;

            bool isFrontal = Mathf.Abs(hitDirection.x) > 0.05f && (hitDirection.x * facingDir < 0f);
            if (IsGuarding && isFrontal)
            {
                // Escudo frontal bloquea ataques de frente: obliga a usar Parry (R) o Dash por la espalda
                if (rb != null)
                {
                    rb.linearVelocity = new Vector2(hitDirection.x * 0.8f, rb.linearVelocity.y);
                }
                VFXManager.Instance?.SpawnHitSparks(transform.position + new Vector3(facingDir * 0.4f, 0f, 0f));
                if (Application.isPlaying)
                {
                    StartCoroutine(FlashShieldBlockRoutine());
                }
                return;
            }

            base.TakeDamage(amount, hitDirection);
        }

        private IEnumerator FlashShieldBlockRoutine()
        {
            if (spriteRenderer != null)
            {
                Color prev = spriteRenderer.color;
                spriteRenderer.color = new Color(0.65f, 0.45f, 1f, 1f);
                yield return new WaitForSeconds(0.1f);
                if (spriteRenderer != null && !IsGuardBroken) spriteRenderer.color = prev;
            }
        }
    }
}
