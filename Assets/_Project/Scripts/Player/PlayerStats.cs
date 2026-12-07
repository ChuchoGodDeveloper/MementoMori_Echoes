using System;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Core;

namespace MementoMori.Player
{
    public class PlayerStats : MonoBehaviour, IDamageable
    {
        [Header("Núcleo de Memoria (Salud)")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth = 100f;
        [SerializeField] private float invulnerabilityDuration = 1.0f;
        private float invulnerabilityTimer = 0f;
        private float dodgeInvulnTimer = 0f;

        [Header("Energía de Maná")]
        [SerializeField] private float maxMana = 100f;
        [SerializeField] private float currentMana = 100f;

        [Header("Curación Táctica")]
        [SerializeField] private float tacticalHealManaCost = 40f;
        [SerializeField] private float tacticalHealAmount = 25f;
        [SerializeField] private float tacticalHealCastTime = 0.45f;
        [SerializeField] private float tacticalHealCooldown = 0.8f;
        private bool statsInitialized = false;
        private bool isChannelingHeal = false;
        private float healChannelTimer = 0f;
        private float healCooldownTimer = 0f;
        private PostureSystem posture;

        [Header("Feedback Visual")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        public event Action<float, float> OnHealthChanged;
        public event Action<float, float> OnManaChanged;
        public event Action OnPlayerDied;
        public event Action OnHealStarted;
        public event Action<float> OnHealCompleted;
        public event Action OnHealInterrupted;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public float CurrentMana => currentMana;
        public float MaxMana => maxMana;
        public bool IsDead => currentHealth <= 0;
        public bool IsDodgeInvulnerable => dodgeInvulnTimer > 0f;
        public bool IsChannelingHeal => isChannelingHeal;
        public float TacticalHealManaCost => tacticalHealManaCost;
        public float TacticalHealAmount => tacticalHealAmount;
        public float TacticalHealCastTime => tacticalHealCastTime;
        public float TacticalHealCooldown => tacticalHealCooldown;
        public PostureSystem Posture => posture;

        public void GrantDodgeInvulnerability(float duration)
        {
            dodgeInvulnTimer = Mathf.Max(dodgeInvulnTimer, duration);
        }

        private void Awake()
        {
            InitializeFullStats();
        }

        public void InitializeFullStats()
        {
            statsInitialized = true;
            currentHealth = maxHealth;
            currentMana = maxMana;
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
            if (posture == null)
            {
                posture = GetComponent<PostureSystem>();
            }
        }

        public void InitStats()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
            if (posture == null)
            {
                posture = GetComponent<PostureSystem>();
            }
            if (!statsInitialized)
            {
                statsInitialized = true;
                if (currentHealth <= 0f) currentHealth = maxHealth;
                if (currentMana <= 0f) currentMana = maxMana;
            }
        }

        private void Start()
        {
            InitStats();
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnManaChanged?.Invoke(currentMana, maxMana);
        }

        private void Update()
        {
            TickTacticalHeal(Time.deltaTime);

            if (dodgeInvulnTimer > 0f)
            {
                dodgeInvulnTimer -= Time.deltaTime;
            }

            if (invulnerabilityTimer > 0f)
            {
                invulnerabilityTimer -= Time.deltaTime;
                if (spriteRenderer != null)
                {
                    float alpha = Mathf.PingPong(Time.time * 12f, 1f) > 0.5f ? 0.4f : 1f;
                    Color c = spriteRenderer.color;
                    c.a = alpha;
                    spriteRenderer.color = c;
                }
            }
            else if (spriteRenderer != null && spriteRenderer.color.a < 1f)
            {
                Color c = spriteRenderer.color;
                c.a = 1f;
                spriteRenderer.color = c;
            }
        }

        public void TakeDamage(float amount, Vector2 hitDirection)
        {
            TakeDamage(amount, hitDirection, null);
        }

        public void TakeDamage(float amount, Vector2 hitDirection, GameObject attacker)
        {
            InitStats();
            if (IsDead) return;

            // Si Lúmen está en ventana activa de Parry, anula el daño y contraataca
            PlayerCombat combat = GetComponent<PlayerCombat>();
            if (combat != null && combat.IsParrying)
            {
                combat.OnParrySuccess(attacker);
                return;
            }

            if (invulnerabilityTimer > 0f || dodgeInvulnTimer > 0f) return;

            InterruptTacticalHeal();

            currentHealth = Mathf.Max(0, currentHealth - amount);
            invulnerabilityTimer = invulnerabilityDuration;

            // Retroceso (knockback)
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = new Vector2(hitDirection.x * 6f, 5f);
            }

            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            AudioManager.Instance?.PlayDamage();
            CameraFollow2D.Instance?.TriggerShake(0.14f, 0.22f);

            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null)
            {
                if (currentHealth <= 0) anim.SetBool("IsDead", true);
                else anim.SetTrigger("Hurt");
            }

            if (currentHealth <= 0)
            {
                Die();
            }
        }

        private float baseMaxHealth = -1f;
        private float baseMaxMana = -1f;
        private float baseTacticalHealCastTime = -1f;
        private float baseTacticalHealAmount = -1f;

        public void ApplyEchoModifiers(float bonusMaxHealth, float bonusMaxMana, float healCastTimeReduction, float bonusHealAmount)
        {
            if (baseMaxHealth < 0f) baseMaxHealth = maxHealth;
            if (baseMaxMana < 0f) baseMaxMana = maxMana;
            if (baseTacticalHealCastTime < 0f) baseTacticalHealCastTime = tacticalHealCastTime;
            if (baseTacticalHealAmount < 0f) baseTacticalHealAmount = tacticalHealAmount;

            maxHealth = Mathf.Max(1f, baseMaxHealth + bonusMaxHealth);
            maxMana = Mathf.Max(1f, baseMaxMana + bonusMaxMana);
            currentHealth = Mathf.Min(currentHealth, maxHealth);
            currentMana = Mathf.Min(currentMana, maxMana);

            tacticalHealCastTime = Mathf.Max(0.1f, baseTacticalHealCastTime - healCastTimeReduction);
            tacticalHealAmount = Mathf.Max(1f, baseTacticalHealAmount + bonusHealAmount);

            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnManaChanged?.Invoke(currentMana, maxMana);
        }

        public void RestoreFullStats()
        {
            statsInitialized = true;
            isChannelingHeal = false;
            healChannelTimer = 0f;
            healCooldownTimer = 0f;
            invulnerabilityTimer = 0f;
            dodgeInvulnTimer = 0f;
            currentHealth = maxHealth;
            currentMana = maxMana;
            posture?.ResetPosture();
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetBool("IsDead", false);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnManaChanged?.Invoke(currentMana, maxMana);
        }

        public bool CanStartTacticalHeal(bool isGrounded, bool isDashing, bool isStaggered = false)
        {
            InitStats();
            if (IsDead || isChannelingHeal || healCooldownTimer > 0f) return false;
            if (!isGrounded || isDashing || isStaggered) return false;
            if (currentHealth >= maxHealth) return false;
            return currentMana >= tacticalHealManaCost;
        }

        public bool TryStartTacticalHeal(bool isGrounded, bool isDashing, bool isStaggered = false)
        {
            if (!CanStartTacticalHeal(isGrounded, isDashing, isStaggered)) return false;

            isChannelingHeal = true;
            healChannelTimer = tacticalHealCastTime;
            OnHealStarted?.Invoke();
            return true;
        }

        public void TickTacticalHeal(float deltaTime)
        {
            if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;

            if (healCooldownTimer > 0f)
            {
                healCooldownTimer = Mathf.Max(0f, healCooldownTimer - deltaTime);
            }

            if (!isChannelingHeal) return;

            healChannelTimer -= deltaTime;
            if (healChannelTimer <= 0f)
            {
                isChannelingHeal = false;
                healChannelTimer = 0f;
                healCooldownTimer = tacticalHealCooldown;

                if (currentMana < tacticalHealManaCost || IsDead)
                {
                    OnHealInterrupted?.Invoke();
                    return;
                }

                currentMana = Mathf.Max(0f, currentMana - tacticalHealManaCost);
                OnManaChanged?.Invoke(currentMana, maxMana);

                float prevHealth = currentHealth;
                currentHealth = Mathf.Min(maxHealth, currentHealth + tacticalHealAmount);
                float healed = currentHealth - prevHealth;
                OnHealthChanged?.Invoke(currentHealth, maxHealth);
                OnHealCompleted?.Invoke(healed);
            }
        }

        public void InterruptTacticalHeal()
        {
            if (!isChannelingHeal) return;
            isChannelingHeal = false;
            healChannelTimer = 0f;
            healCooldownTimer = tacticalHealCooldown;
            OnHealInterrupted?.Invoke();
        }

        public void AddMana(float amount)
        {
            InitStats();
            currentMana = Mathf.Min(maxMana, currentMana + amount);
            OnManaChanged?.Invoke(currentMana, maxMana);
        }

        public bool TryConsumeMana(float amount)
        {
            InitStats();
            if (currentMana >= amount)
            {
                currentMana -= amount;
                OnManaChanged?.Invoke(currentMana, maxMana);
                return true;
            }
            return false;
        }

        private void Die()
        {
            OnPlayerDied?.Invoke();
        }
    }
}
