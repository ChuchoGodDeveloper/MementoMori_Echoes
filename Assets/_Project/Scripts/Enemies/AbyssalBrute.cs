using System;
using System.Collections;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Core;
using MementoMori.Player;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Arquetipo HeavyBruiser: tanque pesado con Golpe Sísmico rasante y Tirón de Cadenas.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class AbyssalBrute : EnemyBase
    {
        [Header("Coloso Abisal")]
        [SerializeField] private float attackDamage = 32f;
        [SerializeField] private float moveSpeed = 2.6f;
        [SerializeField] private float detectionRange = 7.5f;
        [SerializeField] private float attackRange = 2.6f;
        [SerializeField] private float telegraphDuration = 0.55f;
        [SerializeField] private float attackCooldown = 1.6f;
        [SerializeField] private float shockwaveRange = 4.2f;
        [SerializeField] private float shockwavePostureDamage = 45f;
        [SerializeField] private float chainMinRange = 3.5f;
        [SerializeField] private float chainMaxRange = 7.0f;
        [SerializeField] private float chainPullCooldown = 4.5f;
        [SerializeField] private float chainPullDamage = 10f;
        [SerializeField] private bool immuneToKnockbackWhileAttacking = true;

        private Transform playerTransform;
        private float nextAttackTime = 0f;
        private float nextChainTime = 0f;
        private bool isAttacking = false;
        private bool initialized = false;

        public EnemyArchetypeRole Role => statsProfile != null ? statsProfile.role : EnemyArchetypeRole.HeavyBruiser;
        public float AttackDamage => attackDamage;
        public bool IsAttacking => isAttacking;
        public bool ImmuneToKnockbackWhileAttacking => immuneToKnockbackWhileAttacking;

        public event Action<AbyssalBrute> OnSeismicSlamExecuted;
        public event Action<AbyssalBrute, Transform> OnChainPullExecuted;

        protected override void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            maxHealth = 140f;
            contactDamage = 22f;
            knockbackResistance = 0.85f;
            applyVerticalKnockback = false;
            base.Awake();
            if (statsProfile == null)
            {
                postureSystem?.SetMaxPosture(110f);
            }
            else
            {
                attackDamage = statsProfile.attackDamage;
                moveSpeed = statsProfile.moveSpeed;
                detectionRange = statsProfile.detectionRange;
                attackRange = statsProfile.attackRange;
                telegraphDuration = statsProfile.telegraphDuration;
                attackCooldown = statsProfile.attackCooldown;
                immuneToKnockbackWhileAttacking = statsProfile.immuneToKnockbackWhileAttacking;
            }
        }

        protected override void Update()
        {
            base.Update();
            if (isDead || IsGuardBroken) return;

            if (playerTransform == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerTransform = player.transform;
                if (playerTransform == null) return;
            }

            eliteModifier?.TickEliteAffixes(Time.deltaTime, playerTransform);
            if (isAttacking) return;

            float dist = Vector2.Distance(transform.position, playerTransform.position);
            float dx = playerTransform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.1f)
            {
                facingDirection = dx >= 0f ? 1f : -1f;
                transform.rotation = facingDirection > 0f ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
            }

            float cdMult = eliteModifier != null ? eliteModifier.CooldownMultiplier : 1f;
            float speedMult = eliteModifier != null ? eliteModifier.SpeedMultiplier : 1f;

            if (dist <= attackRange && Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + (attackCooldown * cdMult);
                StartCoroutine(SeismicSlamRoutine());
            }
            else if (dist >= chainMinRange && dist <= chainMaxRange && Time.time >= nextChainTime)
            {
                nextChainTime = Time.time + (chainPullCooldown * cdMult);
                StartCoroutine(ChainPullRoutine(playerTransform));
            }
            else if (dist <= detectionRange && rb != null)
            {
                stateMachine.ChangeState(EnemyStateId.Chase);
                rb.linearVelocity = new Vector2(facingDirection * moveSpeed * speedMult, rb.linearVelocity.y);
            }
        }

        private IEnumerator SeismicSlamRoutine()
        {
            isAttacking = true;
            stateMachine.ChangeState(EnemyStateId.Telegraph);
            if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            yield return new WaitForSeconds(telegraphDuration);

            if (!isDead && !IsGuardBroken)
            {
                stateMachine.ChangeState(EnemyStateId.Attack);
                ExecuteSeismicSlam();
                stateMachine.ChangeState(EnemyStateId.Recover);
            }
            isAttacking = false;
        }

        private IEnumerator ChainPullRoutine(Transform target)
        {
            isAttacking = true;
            stateMachine.ChangeState(EnemyStateId.Telegraph);
            if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            yield return new WaitForSeconds(telegraphDuration * 0.7f);

            if (!isDead && !IsGuardBroken)
            {
                stateMachine.ChangeState(EnemyStateId.Attack);
                ExecuteChainPull(target);
                stateMachine.ChangeState(EnemyStateId.Recover);
            }
            isAttacking = false;
        }

        public void ExecuteSeismicSlam()
        {
            EnsureInitialized();
            if (isDead || IsGuardBroken) return;

            Vector2 center = (Vector2)transform.position + new Vector2(facingDirection * (shockwaveRange * 0.4f), -0.35f);
            Vector2 boxSize = new Vector2(shockwaveRange, 0.9f);
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, boxSize, 0f);
            foreach (var col in hits)
            {
                if (col == null || !col.CompareTag("Player")) continue;
                Vector2 dir = new Vector2(facingDirection, 0.2f);
                if (col.TryGetComponent<PlayerStats>(out var stats))
                {
                    stats.TakeDamage(attackDamage, dir, gameObject);
                    stats.Posture?.AddPostureDamage(shockwavePostureDamage);
                }
                else if (col.TryGetComponent<IDamageable>(out var dmg))
                {
                    dmg.TakeDamage(attackDamage, dir);
                }
            }

            CameraFollow2D.Instance?.TriggerShake(0.14f, 0.24f);
            OnSeismicSlamExecuted?.Invoke(this);
        }

        public bool ExecuteChainPull(Transform target)
        {
            EnsureInitialized();
            if (isDead || IsGuardBroken || target == null) return false;

            float dist = Vector2.Distance(transform.position, target.position);
            if (dist < chainMinRange || dist > chainMaxRange) return false;

            Vector2 pullDir = ((Vector2)transform.position - (Vector2)target.position).normalized;
            if (target.TryGetComponent<PlayerStats>(out var stats))
            {
                stats.TakeDamage(chainPullDamage, pullDir, gameObject);
            }
            else if (target.TryGetComponent<IDamageable>(out var dmg))
            {
                dmg.TakeDamage(chainPullDamage, pullDir);
            }

            if (target.TryGetComponent<Rigidbody2D>(out var targetRb))
            {
                targetRb.linearVelocity = new Vector2(pullDir.x * 10f, 1.5f);
            }
            else
            {
                target.position = Vector3.MoveTowards(target.position, transform.position, 2.5f);
            }

            OnChainPullExecuted?.Invoke(this, target);
            return true;
        }

        public override bool TakeHit(DamageContext context)
        {
            float savedRes = knockbackResistance;
            if (isAttacking && immuneToKnockbackWhileAttacking)
            {
                knockbackResistance = 1f;
            }
            bool result = base.TakeHit(context);
            knockbackResistance = savedRes;
            return result;
        }
    }
}
