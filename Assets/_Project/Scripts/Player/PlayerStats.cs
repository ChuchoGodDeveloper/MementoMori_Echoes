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

        [Header("Feedback Visual")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        public event Action<float, float> OnHealthChanged;
        public event Action<float, float> OnManaChanged;
        public event Action OnPlayerDied;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public float CurrentMana => currentMana;
        public float MaxMana => maxMana;
        public bool IsDead => currentHealth <= 0;
        public bool IsDodgeInvulnerable => dodgeInvulnTimer > 0f;

        public void GrantDodgeInvulnerability(float duration)
        {
            dodgeInvulnTimer = Mathf.Max(dodgeInvulnTimer, duration);
        }

        private void Awake()
        {
            InitStats();
        }

        public void InitStats()
        {
            if (currentHealth <= 0f) currentHealth = maxHealth;
            if (currentMana <= 0f) currentMana = maxMana;
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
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

        public void RestoreFullStats()
        {
            currentHealth = maxHealth;
            currentMana = maxMana;
            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetBool("IsDead", false);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnManaChanged?.Invoke(currentMana, maxMana);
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
