using System;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Player;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Arquetipo Mimic: inicia oculto como cofre en Idle y embosca al acercarse o recibir daño.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class OblivionMimic : EnemyBase
    {
        [Header("Cofre del Olvido (Mímico)")]
        [SerializeField] private float attackDamage = 28f;
        [SerializeField] private float moveSpeed = 5.8f;
        [SerializeField] private float ambushTriggerRange = 2.2f;
        [SerializeField] private float attackRange = 1.9f;
        [SerializeField] private float telegraphDuration = 0.28f;
        [SerializeField] private float attackCooldown = 0.95f;
        [SerializeField] private string rewardEchoId = "echo_mimic_fang";
        [SerializeField] private int bonusFragments = 1;
        [SerializeField] private Sprite lurkingSprite;
        [SerializeField] private Sprite attackSprite;

        public void ConfigureMimicSprites(Sprite lurking, Sprite attack)
        {
            lurkingSprite = lurking;
            attackSprite = attack;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = isRevealed && attackSprite != null ? attackSprite : lurkingSprite;
            }
        }

        private Transform playerTransform;
        private bool isRevealed = false;
        private float nextAttackTime = 0f;
        private bool initialized = false;

        public EnemyArchetypeRole Role => statsProfile != null ? statsProfile.role : EnemyArchetypeRole.Mimic;
        public float AttackDamage => attackDamage;
        public bool IsRevealed => isRevealed;
        public float AmbushTriggerRange => ambushTriggerRange;
        public string RewardEchoId => rewardEchoId;
        public int BonusFragments => bonusFragments;

        public event Action<OblivionMimic> OnAmbushRevealed;

        protected override void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            maxHealth = 95f;
            contactDamage = 20f;
            base.Awake();
            stateMachine.ResetStateMachine(EnemyStateId.Idle);
            if (statsProfile == null)
            {
                postureSystem?.SetMaxPosture(70f);
            }
            else
            {
                attackDamage = statsProfile.attackDamage;
                moveSpeed = statsProfile.moveSpeed;
                attackRange = statsProfile.attackRange;
                telegraphDuration = statsProfile.telegraphDuration;
                attackCooldown = statsProfile.attackCooldown;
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
            }

            TickBehavior(playerTransform);
        }

        public void TickBehavior(Transform target)
        {
            EnsureInitialized();
            if (isDead || IsGuardBroken || target == null) return;

            float dist = Vector2.Distance(transform.position, target.position);
            if (!isRevealed)
            {
                if (dist <= ambushTriggerRange)
                {
                    RevealAmbush();
                }
                return;
            }

            eliteModifier?.TickEliteAffixes(Time.deltaTime, target);

            float dx = target.position.x - transform.position.x;
            facingDirection = dx >= 0f ? 1f : -1f;
            float speedMult = eliteModifier != null ? eliteModifier.SpeedMultiplier : 1f;
            float cdMult = eliteModifier != null ? eliteModifier.CooldownMultiplier : 1f;

            if (dist <= attackRange && Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + (attackCooldown * cdMult);
                stateMachine.ChangeState(EnemyStateId.Attack);
                if (target.TryGetComponent<PlayerStats>(out var stats))
                {
                    stats.TakeDamage(attackDamage, new Vector2(facingDirection, 0.15f), gameObject);
                }
                else if (target.TryGetComponent<IDamageable>(out var dmg))
                {
                    dmg.TakeDamage(attackDamage, new Vector2(facingDirection, 0.15f));
                }
            }
            else if (rb != null)
            {
                stateMachine.ChangeState(EnemyStateId.Chase);
                rb.linearVelocity = new Vector2(facingDirection * moveSpeed * speedMult, rb.linearVelocity.y);
            }
        }

        public bool RevealAmbush()
        {
            if (isRevealed || isDead) return false;
            isRevealed = true;
            if (spriteRenderer != null && attackSprite != null)
            {
                spriteRenderer.sprite = attackSprite;
            }
            stateMachine.ChangeState(EnemyStateId.Chase);
            OnAmbushRevealed?.Invoke(this);
            return true;
        }

        public override bool TakeHit(DamageContext context)
        {
            EnsureInitialized();
            bool landed = base.TakeHit(context);
            if (landed && !isRevealed && !isDead)
            {
                RevealAmbush();
            }
            return landed;
        }
    }
}
