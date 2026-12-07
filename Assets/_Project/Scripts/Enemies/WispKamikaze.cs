using System;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Core;
using MementoMori.Player;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Arquetipo FlyingKamikaze: persigue en vuelo y embiste para detonar; el Parry o muerte previa cancela la explosión.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class WispKamikaze : EnemyBase
    {
        [Header("Espectro Ígneo Suicida")]
        [SerializeField] private float attackDamage = 35f;
        [SerializeField] private float moveSpeed = 6.2f;
        [SerializeField] private float detectionRange = 8.5f;
        [SerializeField] private float attackRange = 3.5f;
        [SerializeField] private float telegraphDuration = 0.35f;
        [SerializeField] private float diveSpeed = 12.5f;
        [SerializeField] private float blastRadius = 2.0f;
        [SerializeField] private float maxDiveDuration = 0.75f;

        private Transform playerTransform;
        private Vector2 diveDirection = Vector2.right;
        private float telegraphTimer = 0f;
        private float diveTimer = 0f;
        private bool isDiving = false;
        private bool hasDetonated = false;
        private bool initialized = false;

        public EnemyArchetypeRole Role => statsProfile != null ? statsProfile.role : EnemyArchetypeRole.FlyingKamikaze;
        public float AttackDamage => attackDamage;
        public float BlastRadius => blastRadius;
        public bool IsDiving => isDiving;
        public bool HasDetonated => hasDetonated;

        public event Action<WispKamikaze, Vector3> OnDetonated;

        protected override void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            maxHealth = 30f;
            contactDamage = 15f;
            applyVerticalKnockback = false;
            base.Awake();
            if (rb != null)
            {
                rb.gravityScale = 0f;
            }
            if (statsProfile == null)
            {
                postureSystem?.SetMaxPosture(30f);
            }
            else
            {
                attackDamage = statsProfile.attackDamage;
                moveSpeed = statsProfile.moveSpeed;
                detectionRange = statsProfile.detectionRange;
                attackRange = statsProfile.attackRange;
                telegraphDuration = statsProfile.telegraphDuration;
            }
        }

        protected override void Update()
        {
            base.Update();
            if (isDead || hasDetonated || IsGuardBroken) return;

            if (playerTransform == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerTransform = player.transform;
            }

            eliteModifier?.TickEliteAffixes(Time.deltaTime, playerTransform);
            TickBehavior(Time.deltaTime, playerTransform);
        }

        public void TickBehavior(float deltaTime, Transform target)
        {
            EnsureInitialized();
            if (isDead || hasDetonated || IsGuardBroken || deltaTime <= 0f) return;

            if (stateMachine.CurrentState == EnemyStateId.Telegraph)
            {
                telegraphTimer -= deltaTime;
                if (rb != null) rb.linearVelocity = Vector2.zero;
                if (telegraphTimer <= 0f)
                {
                    StartDive();
                }
                return;
            }

            if (isDiving)
            {
                diveTimer += deltaTime;
                if (rb != null)
                {
                    rb.linearVelocity = diveDirection * diveSpeed;
                }
                else
                {
                    transform.position += (Vector3)(diveDirection * (diveSpeed * deltaTime));
                }

                if (target != null && Vector2.Distance(transform.position, target.position) <= 0.85f)
                {
                    TryDetonateAgainstTarget(target.gameObject);
                    return;
                }

                if (diveTimer >= maxDiveDuration)
                {
                    Detonate();
                }
                return;
            }

            if (target == null) return;

            float dist = Vector2.Distance(transform.position, target.position);
            if (dist <= attackRange)
            {
                BeginTelegraph(target.position);
            }
            else if (dist <= detectionRange)
            {
                stateMachine.ChangeState(EnemyStateId.Chase);
                float speedMult = eliteModifier != null ? eliteModifier.SpeedMultiplier : 1f;
                Vector2 dir = ((Vector2)target.position - (Vector2)transform.position).normalized;
                facingDirection = dir.x >= 0f ? 1f : -1f;
                if (rb != null)
                {
                    rb.linearVelocity = dir * (moveSpeed * speedMult);
                }
                else
                {
                    transform.position += (Vector3)(dir * (moveSpeed * speedMult * deltaTime));
                }
            }
        }

        public void BeginTelegraph(Vector3 targetPos)
        {
            EnsureInitialized();
            if (isDead || hasDetonated) return;
            Vector2 dir = ((Vector2)targetPos - (Vector2)transform.position).normalized;
            diveDirection = dir.sqrMagnitude > 0.001f ? dir : Vector2.right;
            facingDirection = diveDirection.x >= 0f ? 1f : -1f;
            telegraphTimer = telegraphDuration;
            stateMachine.ChangeState(EnemyStateId.Telegraph);
        }

        private void StartDive()
        {
            isDiving = true;
            diveTimer = 0f;
            stateMachine.ChangeState(EnemyStateId.Attack);
        }

        private void TryDetonateAgainstTarget(GameObject targetObj)
        {
            if (targetObj != null && targetObj.TryGetComponent<PlayerCombat>(out var combat) && combat.IsParrying)
            {
                combat.OnParrySuccess(gameObject);
                CancelDiveAndStun();
                return;
            }
            Detonate();
        }

        public void CancelDiveAndStun(float stunDur = 1.2f)
        {
            isDiving = false;
            diveTimer = 0f;
            BreakGuard(stunDur);
        }

        public void Detonate()
        {
            if (isDead || hasDetonated || IsGuardBroken) return;
            hasDetonated = true;
            isDiving = false;

            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, blastRadius);
            foreach (var col in hits)
            {
                if (col == null || col.gameObject == gameObject) continue;
                if (col.CompareTag("Player"))
                {
                    Vector2 dir = ((Vector2)col.transform.position - (Vector2)transform.position).normalized;
                    if (col.TryGetComponent<PlayerStats>(out var stats))
                    {
                        stats.TakeDamage(attackDamage, dir, gameObject);
                    }
                    else if (col.TryGetComponent<IDamageable>(out var dmg))
                    {
                        dmg.TakeDamage(attackDamage, dir);
                    }
                }
            }

            VFXManager.Instance?.SpawnShadowExplosion(transform.position, blastRadius);
            AudioManager.Instance?.PlayExplosion();
            CameraFollow2D.Instance?.TriggerShake(0.12f, 0.22f);
            OnDetonated?.Invoke(this, transform.position);
            Die();
        }

        public override void Stun(float duration)
        {
            isDiving = false;
            base.Stun(duration);
        }

        protected override void OnCollisionEnter2D(Collision2D collision)
        {
            if (isDead || hasDetonated || IsGuardBroken) return;
            if (collision.gameObject.CompareTag("Player"))
            {
                TryDetonateAgainstTarget(collision.gameObject);
            }
            else if (isDiving && !collision.collider.isTrigger)
            {
                Detonate();
            }
        }
    }
}
