using System;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Player;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Jefe Secreto Final Alternativo: El Eco Primigenio (espejo oscuro de Lúmen, 3 fases).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class PrimevalEchoBoss : BossBase
    {
        [Header("El Eco Primigenio")]
        [SerializeField] private float scytheDamage = 28f;
        [SerializeField] private float counterDamage = 32f;
        [SerializeField] private float abyssalRendDamage = 36f;

        private bool isCounterStanceActive = false;
        private float counterStanceTimer = 0f;
        private bool initialized = false;

        public bool IsCounterStanceActive => isCounterStanceActive;
        public float CounterDamage => counterDamage;
        public float SpeedMultiplier => currentPhase == BossPhase.Phase3 ? 1.3f : 1.0f;

        public event Action<PrimevalEchoBoss> OnCounterTriggered;
        public event Action<PrimevalEchoBoss> OnAbyssalRendExecuted;

        protected override void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            bossId = "boss_primeval_echo";
            bossTitle = "El Eco Primigenio";
            maxHealth = 420f;
            contactDamage = 25f;
            totalPhases = 3;
            phase2Threshold = 0.66f;
            phase3Threshold = 0.33f;
            base.Awake();
            postureSystem?.SetMaxPosture(150f);
        }

        public override void ResetBoss()
        {
            isCounterStanceActive = false;
            counterStanceTimer = 0f;
            base.ResetBoss();
        }

        protected override void Update()
        {
            base.Update();
            if (isCounterStanceActive)
            {
                counterStanceTimer -= Time.deltaTime;
                if (counterStanceTimer <= 0f)
                {
                    isCounterStanceActive = false;
                }
            }
        }

        public void EnterCounterStance(float duration = 1.2f)
        {
            EnsureInitialized();
            if (isDead || IsGuardBroken) return;
            isCounterStanceActive = true;
            counterStanceTimer = Mathf.Max(0.1f, duration);
            stateMachine.ChangeState(EnemyStateId.Telegraph);
        }

        public override bool TakeHit(DamageContext context)
        {
            EnsureInitialized();
            if (isDead) return false;

            if (isCounterStanceActive)
            {
                bool isFrontal = Mathf.Abs(context.HitDirection.x) > 0.05f && (context.HitDirection.x * facingDirection < 0f);
                if (isFrontal && !context.IsMemoryRend && !context.BypassesShield)
                {
                    isCounterStanceActive = false;
                    OnCounterTriggered?.Invoke(this);
                    return false;
                }

                // MemoryRend o golpe por la espalda rompe la postura espejo
                isCounterStanceActive = false;
                BreakGuard(staggerDuration);
            }

            return base.TakeHit(context);
        }

        public void ExecuteShadowScytheCombo(Transform target = null)
        {
            EnsureInitialized();
            if (isDead || IsGuardBroken) return;
            stateMachine.ChangeState(EnemyStateId.Attack);
            if (target != null && Vector2.Distance(transform.position, target.position) <= 2.5f)
            {
                Vector2 dir = ((Vector2)target.position - (Vector2)transform.position).normalized;
                if (target.TryGetComponent<PlayerStats>(out var stats)) stats.TakeDamage(scytheDamage, dir, gameObject);
                else if (target.TryGetComponent<IDamageable>(out var dmg)) dmg.TakeDamage(scytheDamage, dir);
            }
        }

        public void ExecuteAbyssalRendDash(Transform target = null)
        {
            EnsureInitialized();
            if (isDead || IsGuardBroken) return;
            stateMachine.ChangeState(EnemyStateId.Attack);
            if (rb != null) rb.linearVelocity = new Vector2(facingDirection * 14f * SpeedMultiplier, 0f);
            if (target != null && Vector2.Distance(transform.position, target.position) <= 3.5f)
            {
                Vector2 dir = new Vector2(facingDirection, 0.1f);
                if (target.TryGetComponent<PlayerStats>(out var stats)) stats.TakeDamage(abyssalRendDamage, dir, gameObject);
                else if (target.TryGetComponent<IDamageable>(out var dmg)) dmg.TakeDamage(abyssalRendDamage, dir);
            }
            OnAbyssalRendExecuted?.Invoke(this);
        }
    }
}
