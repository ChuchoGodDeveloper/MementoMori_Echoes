using System;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Player;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Minijefe Guardián: El Capitán del Umbral (2 fases, rompe su escudo al entrar en Fase 2).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class ThresholdCaptainBoss : BossBase
    {
        [Header("El Capitán del Umbral")]
        [SerializeField] private float attackDamage = 26f;
        [SerializeField] private float moveSpeed = 3.5f;

        private bool isEnraged = false;
        private bool initialized = false;

        public bool IsEnraged => isEnraged;
        public float SpeedMultiplier => isEnraged ? 1.25f : 1f;
        public float EffectiveMoveSpeed => moveSpeed * SpeedMultiplier;

        public event Action<ThresholdCaptainBoss> OnHalberdComboExecuted;
        public event Action<ThresholdCaptainBoss> OnShieldChargeExecuted;
        public event Action<ThresholdCaptainBoss> OnSeismicLeapExecuted;

        protected override void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            bossId = "boss_threshold_captain";
            bossTitle = "El Capitán del Umbral";
            maxHealth = 220f;
            contactDamage = 20f;
            totalPhases = 2;
            phase2Threshold = 0.50f;
            hasFrontalShield = true;
            base.Awake();
            postureSystem?.SetMaxPosture(120f);
        }

        public override void ResetBoss()
        {
            isEnraged = false;
            hasFrontalShield = true;
            base.ResetBoss();
        }

        protected override void OnEnterPhase(BossPhase newPhase)
        {
            if (newPhase == BossPhase.Phase2)
            {
                hasFrontalShield = false;
                isEnraged = true;
            }
        }

        public void ExecuteHalberdCombo(Transform target = null)
        {
            EnsureInitialized();
            if (isDead || IsGuardBroken) return;
            stateMachine.ChangeState(EnemyStateId.Attack);
            ApplyMeleeHit(target, attackDamage, 2.4f);
            OnHalberdComboExecuted?.Invoke(this);
        }

        public void ExecuteShieldCharge(Transform target = null)
        {
            EnsureInitialized();
            if (isDead || IsGuardBroken) return;
            stateMachine.ChangeState(EnemyStateId.Attack);
            if (rb != null) rb.linearVelocity = new Vector2(facingDirection * 9f * SpeedMultiplier, rb.linearVelocity.y);
            ApplyMeleeHit(target, contactDamage, 2.0f);
            OnShieldChargeExecuted?.Invoke(this);
        }

        public void ExecuteSeismicLeap(Transform target = null)
        {
            EnsureInitialized();
            if (isDead || IsGuardBroken || !isEnraged) return;
            stateMachine.ChangeState(EnemyStateId.Attack);
            ApplyMeleeHit(target, attackDamage * 1.25f, 3.6f);
            OnSeismicLeapExecuted?.Invoke(this);
        }

        private void ApplyMeleeHit(Transform target, float dmg, float range)
        {
            if (target == null) return;
            if (Vector2.Distance(transform.position, target.position) <= range)
            {
                Vector2 dir = ((Vector2)target.position - (Vector2)transform.position).normalized;
                if (target.TryGetComponent<PlayerStats>(out var stats)) stats.TakeDamage(dmg, dir, gameObject);
                else if (target.TryGetComponent<IDamageable>(out var dmgTarget)) dmgTarget.TakeDamage(dmg, dir);
            }
        }
    }
}
