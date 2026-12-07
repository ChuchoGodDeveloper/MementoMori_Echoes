using System;
using UnityEngine;
using MementoMori.Persistence;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Clase base modular para jefes multifase con integración de Postura, DamageContext y persistencia.
    /// </summary>
    public abstract class BossBase : EnemyBase
    {
        [Header("Configuración de Jefe")]
        [SerializeField] protected string bossId = "boss_generic";
        [SerializeField] protected string bossTitle = "Jefe";
        [SerializeField] protected float phase2Threshold = 0.66f;
        [SerializeField] protected float phase3Threshold = 0.33f;
        [SerializeField] protected int totalPhases = 3;

        protected BossPhase currentPhase = BossPhase.Phase1;
        protected bool isCombatActive = false;
        protected Vector3 initialPosition;

        public string BossId => bossId;
        public string BossTitle => bossTitle;
        public BossPhase CurrentPhase => currentPhase;
        public bool IsCombatActive => isCombatActive;
        public float HealthRatio => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

        public event Action<BossPhase> OnPhaseChanged;
        public event Action<string> OnBossDefeatedWithId;

        protected override void Awake()
        {
            base.Awake();
            initialPosition = transform.position;
            stateMachine.ResetStateMachine(EnemyStateId.Idle);
        }

        public virtual void StartEncounter()
        {
            if (isDead || isCombatActive) return;
            isCombatActive = true;
            stateMachine.ChangeState(EnemyStateId.Chase);
        }

        public virtual void ResetBoss()
        {
            isDead = false;
            isGuardBroken = false;
            isExternallyProtected = false;
            stunTimer = 0f;
            isCombatActive = false;
            currentHealth = maxHealth;
            currentPhase = BossPhase.Phase1;
            transform.position = initialPosition;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            postureSystem?.ResetPosture();
            stateMachine.ResetStateMachine(EnemyStateId.Idle);
        }

        public override bool TakeHit(DamageContext context)
        {
            bool landed = base.TakeHit(context);
            if (landed && !isDead)
            {
                EvaluatePhaseTransition();
            }
            return landed;
        }

        protected virtual void EvaluatePhaseTransition()
        {
            float ratio = HealthRatio;
            if (totalPhases >= 3 && currentPhase != BossPhase.Phase3 && ratio <= phase3Threshold)
            {
                currentPhase = BossPhase.Phase3;
                OnEnterPhase(BossPhase.Phase3);
                OnPhaseChanged?.Invoke(BossPhase.Phase3);
            }
            else if (currentPhase == BossPhase.Phase1 && ratio <= phase2Threshold)
            {
                currentPhase = BossPhase.Phase2;
                OnEnterPhase(BossPhase.Phase2);
                OnPhaseChanged?.Invoke(BossPhase.Phase2);
            }
        }

        protected virtual void OnEnterPhase(BossPhase newPhase) { }

        protected override void Die()
        {
            if (isDead) return;
            if (GameSaveManager.Instance != null && !string.IsNullOrWhiteSpace(bossId))
            {
                GameSaveManager.Instance.State.MarkBossDefeated(bossId);
                GameSaveManager.Instance.Save();
            }
            OnBossDefeatedWithId?.Invoke(bossId);
            base.Die();
        }
    }
}
