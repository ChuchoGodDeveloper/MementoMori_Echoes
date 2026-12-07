using System;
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

        [Header("Arquitectura Modular (SO / Postura)")]
        [SerializeField] protected EnemyStatsSO statsProfile;
        [SerializeField] protected bool hasFrontalShield = false;
        [SerializeField] protected float staggerDuration = 1.2f;
        [SerializeField] protected float knockbackResistance = 0f;

        protected Rigidbody2D rb;
        protected Animator animator;
        protected PostureSystem postureSystem;
        protected EliteModifier eliteModifier;
        protected readonly EnemyStateMachine stateMachine = new EnemyStateMachine();

        protected float facingDirection = 1f;
        protected bool isDead = false;
        protected bool isGuardBroken = false;
        protected bool isExternallyProtected = false;
        protected float stunTimer = 0f;
        private bool modularInitialized = false;

        public event Action<EnemyBase, float> OnDamaged;
        public event Action<EnemyBase> OnDied;
        public event Action<EnemyBase> OnGuardBroken;
        public event Action<EnemyBase> OnExternalProtectionBroken;

        public bool IsDead => isDead;
        public bool IsStunned => stunTimer > 0f;
        public Vector2 Velocity => rb != null ? rb.linearVelocity : Vector2.zero;
        public EnemyStatsSO StatsProfile => statsProfile;
        public EnemyStateMachine StateMachine => stateMachine;
        public PostureSystem Posture => postureSystem;
        public EliteModifier Elite => eliteModifier;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public float ContactDamage => contactDamage;
        public bool HasFrontalShield => hasFrontalShield;
        public virtual bool IsGuardBroken => isGuardBroken || IsStunned || stateMachine.CurrentState == EnemyStateId.Stagger;
        public bool IsExternallyProtected => isExternallyProtected;
        public float FacingDirection => facingDirection;

        public void SetExternalProtection(bool protectedState)
        {
            isExternallyProtected = protectedState;
        }

        protected virtual void Awake()
        {
            ApplyStatsProfileIfPresent();
            currentHealth = maxHealth;
            EnsureModularComponents();
            stateMachine.ResetStateMachine(EnemyStateId.Patrol);
        }

        public void SetStatsProfile(EnemyStatsSO profile, bool reapply = true)
        {
            statsProfile = profile;
            if (reapply && statsProfile != null)
            {
                ApplyStatsProfileIfPresent();
                currentHealth = maxHealth;
            }
        }

        protected void ApplyStatsProfileIfPresent()
        {
            if (statsProfile == null) return;
            statsProfile.ValidateAndClamp();
            maxHealth = statsProfile.maxHealth;
            contactDamage = statsProfile.contactDamage;
            staggerDuration = statsProfile.staggerDuration;
            knockbackResistance = statsProfile.knockbackResistance;
            hasFrontalShield = statsProfile.hasFrontalShield;

            EnsureModularComponents();
            if (postureSystem != null)
            {
                postureSystem.SetMaxPosture(statsProfile.maxPosture);
            }
        }

        public void EnsureModularComponents()
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (eliteModifier == null) eliteModifier = GetComponent<EliteModifier>();

            if (postureSystem == null)
            {
                postureSystem = GetComponent<PostureSystem>();
                if (postureSystem == null)
                {
                    postureSystem = gameObject.AddComponent<PostureSystem>();
                }
            }

            if (!modularInitialized && postureSystem != null)
            {
                modularInitialized = true;
                postureSystem.OnPostureBroken -= HandlePostureBroken;
                postureSystem.OnPostureBroken += HandlePostureBroken;
                postureSystem.OnPostureRecovered -= HandlePostureRecovered;
                postureSystem.OnPostureRecovered += HandlePostureRecovered;
            }
        }

        public static bool HighContrastTelegraphs { get; set; } = false;

        protected virtual void OnDestroy()
        {
            if (postureSystem != null)
            {
                postureSystem.OnPostureBroken -= HandlePostureBroken;
                postureSystem.OnPostureRecovered -= HandlePostureRecovered;
            }
        }

        protected virtual void Update()
        {
            stateMachine.Tick(Time.deltaTime);

            if (stunTimer > 0f)
            {
                stunTimer -= Time.deltaTime;
                if (stunTimer <= 0f && spriteRenderer != null)
                {
                    spriteRenderer.color = Color.white;
                }
            }
        }

        public void ApplyStatMultipliers(float healthMultiplier, float postureMultiplier, float damageMultiplier)
        {
            EnsureModularComponents();
            if (healthMultiplier > 0f && !float.IsNaN(healthMultiplier))
            {
                maxHealth *= healthMultiplier;
                currentHealth = maxHealth;
            }
            if (damageMultiplier > 0f && !float.IsNaN(damageMultiplier))
            {
                contactDamage *= damageMultiplier;
            }
            if (postureSystem != null && postureMultiplier > 0f && !float.IsNaN(postureMultiplier))
            {
                postureSystem.SetMaxPosture(postureSystem.MaxPosture * postureMultiplier);
            }
        }

        public void Heal(float amount)
        {
            if (isDead || amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount)) return;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        }

        public virtual void Stun(float duration)
        {
            if (isDead) return;
            stunTimer = Mathf.Max(stunTimer, duration);
            if (rb != null) rb.linearVelocity = Vector2.zero;
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.9f, 0.35f, 1f);
        }

        public virtual void BreakGuard(float duration = -1f)
        {
            if (isDead) return;
            isGuardBroken = true;
            float dur = duration > 0f ? duration : staggerDuration;
            Stun(dur);
            stateMachine.ChangeState(EnemyStateId.Stagger);
            Core.VFXManager.Instance?.SpawnPostureBreakSparks(transform.position);
            Core.AudioManager.Instance?.PlayPostureBreak();
            Core.CameraFollow2D.Instance?.TriggerShake(0.12f, 0.22f);
            OnGuardBroken?.Invoke(this);
        }

        public Color GetTelegraphColor()
        {
            return HighContrastTelegraphs
                ? new Color(1f, 0.25f, 0.95f, 1f)
                : new Color(1f, 0.72f, 0.35f, 1f);
        }

        public float GetTelegraphScaleMultiplier()
        {
            return HighContrastTelegraphs ? 1.12f : 1.0f;
        }

        public void ApplyTelegraphVisual(bool active)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null) return;
            if (active)
            {
                spriteRenderer.color = GetTelegraphColor();
            }
            else if (eliteModifier != null && eliteModifier.IsElite)
            {
                spriteRenderer.color = new Color(0.85f, 0.55f, 1f, 1f);
            }
            else
            {
                spriteRenderer.color = Color.white;
            }
        }

        private void HandlePostureBroken()
        {
            if (isDead) return;
            eliteModifier?.BreakShadowAegis();
            BreakGuard(staggerDuration);
        }

        private void HandlePostureRecovered()
        {
            isGuardBroken = false;
            if (!isDead && stateMachine.CurrentState == EnemyStateId.Stagger)
            {
                stateMachine.ChangeState(EnemyStateId.Chase);
            }
        }

        public virtual void TakeDamage(float amount, Vector2 hitDirection)
        {
            TakeHit(DamageContext.FromBasicHit(amount, hitDirection));
        }

        public virtual bool TakeHit(DamageContext context)
        {
            EnsureModularComponents();
            if (isDead) return false;

            if (isExternallyProtected)
            {
                if (!context.IsMemoryRend)
                {
                    VFXManager.Instance?.SpawnHitSparks(transform.position);
                    return false;
                }

                isExternallyProtected = false;
                OnExternalProtectionBroken?.Invoke(this);
            }

            bool isFrontal = Mathf.Abs(context.HitDirection.x) > 0.05f && (context.HitDirection.x * facingDirection < 0f);
            bool shieldActive = hasFrontalShield && !IsGuardBroken;

            if (shieldActive && isFrontal && !context.BypassesShield && !context.IsMemoryRend)
            {
                if (postureSystem != null && context.PostureDamage > 0f)
                {
                    postureSystem.AddPostureDamage(context.PostureDamage * 0.4f);
                }

                if (rb != null)
                {
                    rb.linearVelocity = new Vector2(context.HitDirection.x * 0.8f, rb.linearVelocity.y);
                }
                VFXManager.Instance?.SpawnHitSparks(transform.position + new Vector3(facingDirection * 0.4f, 0f, 0f));
                return false;
            }

            if (shieldActive && isFrontal && (context.IsMemoryRend || context.BypassesShield))
            {
                BreakGuard(staggerDuration);
            }

            float effectiveDamage = eliteModifier != null && eliteModifier.IsElite
                ? eliteModifier.ModifyIncomingDamage(context)
                : context.Damage;

            currentHealth -= effectiveDamage;
            OnDamaged?.Invoke(this, effectiveDamage);

            if (postureSystem != null && context.PostureDamage > 0f)
            {
                postureSystem.AddPostureDamage(context.PostureDamage);
            }

            if (rb != null)
            {
                float kbScale = 1f - Mathf.Clamp01(knockbackResistance);
                float kbX = Mathf.Clamp(context.HitDirection.x * knockbackForce * kbScale, -3.0f, 3.0f);
                float kbY = applyVerticalKnockback ? 2.2f * kbScale : 0f;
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

            return true;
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
            if (isDead) return;
            isDead = true;
            stateMachine.ChangeState(EnemyStateId.Dead);
            OnDied?.Invoke(this);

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
                    eliteModifier?.OnEliteHitPlayer(contactDamage);
                }
                else if (collision.gameObject.TryGetComponent<IDamageable>(out var playerDamageable))
                {
                    playerDamageable.TakeDamage(contactDamage, dir);
                    eliteModifier?.OnEliteHitPlayer(contactDamage);
                }
            }
        }
    }
}
