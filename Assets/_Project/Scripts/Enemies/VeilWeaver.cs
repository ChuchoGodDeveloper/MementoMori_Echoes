using System;
using System.Collections.Generic;
using UnityEngine;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Arquetipo SupportBuffer: proyecta un Vínculo de Velo que protege al aliado más cercano.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class VeilWeaver : EnemyBase
    {
        [Header("Tejedor del Velo (Soporte)")]
        [SerializeField] private float moveSpeed = 3.8f;
        [SerializeField] private float detectionRange = 10.0f;
        [SerializeField] private float tetherRadius = 7.5f;
        [SerializeField] private float safeDistanceFromPlayer = 4.5f;

        private Transform playerTransform;
        private EnemyBase protectedAlly;
        private bool initialized = false;

        public EnemyArchetypeRole Role => statsProfile != null ? statsProfile.role : EnemyArchetypeRole.SupportBuffer;
        public float TetherRadius => tetherRadius;
        public EnemyBase ProtectedAlly => protectedAlly;

        public event Action<VeilWeaver, EnemyBase> OnTetherStarted;
        public event Action<VeilWeaver, EnemyBase> OnTetherBroken;

        protected override void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            maxHealth = 55f;
            contactDamage = 10f;
            base.Awake();
            if (statsProfile == null)
            {
                postureSystem?.SetMaxPosture(50f);
            }
            else
            {
                moveSpeed = statsProfile.moveSpeed;
                detectionRange = statsProfile.detectionRange;
            }
        }

        protected override void Update()
        {
            base.Update();
            if (isDead) return;

            if (playerTransform == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerTransform = player.transform;
            }

            eliteModifier?.TickEliteAffixes(Time.deltaTime, playerTransform);

            if (IsGuardBroken)
            {
                BreakTether();
                return;
            }

            UpdateTether();

            if (playerTransform != null && rb != null)
            {
                float dist = Vector2.Distance(transform.position, playerTransform.position);
                if (dist < safeDistanceFromPlayer)
                {
                    float awayDir = transform.position.x >= playerTransform.position.x ? 1f : -1f;
                    float speedMult = eliteModifier != null ? eliteModifier.SpeedMultiplier : 1f;
                    rb.linearVelocity = new Vector2(awayDir * moveSpeed * speedMult, rb.linearVelocity.y);
                }
                else if (dist <= detectionRange)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                }
            }
        }

        public void UpdateTether(IEnumerable<EnemyBase> candidates = null)
        {
            EnsureInitialized();
            if (isDead || IsGuardBroken)
            {
                BreakTether();
                return;
            }

            if (protectedAlly != null)
            {
                float dist = Vector2.Distance(transform.position, protectedAlly.transform.position);
                if (protectedAlly.IsDead || dist > tetherRadius || !protectedAlly.IsExternallyProtected)
                {
                    BreakTether();
                }
                else
                {
                    return;
                }
            }

            IEnumerable<EnemyBase> pool = candidates ?? FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            EnemyBase best = null;
            float bestDist = float.MaxValue;

            foreach (EnemyBase candidate in pool)
            {
                if (candidate == null || candidate == this || candidate is VeilWeaver || candidate.IsDead) continue;
                float d = Vector2.Distance(transform.position, candidate.transform.position);
                if (d <= tetherRadius && d < bestDist)
                {
                    bestDist = d;
                    best = candidate;
                }
            }

            if (best != null)
            {
                ProtectAlly(best);
            }
        }

        public bool ProtectAlly(EnemyBase ally)
        {
            if (ally == null || ally == this || ally is VeilWeaver || ally.IsDead || isDead || IsGuardBroken) return false;
            if (Vector2.Distance(transform.position, ally.transform.position) > tetherRadius) return false;

            if (protectedAlly != null && protectedAlly != ally)
            {
                BreakTether();
            }

            protectedAlly = ally;
            protectedAlly.SetExternalProtection(true);
            protectedAlly.OnExternalProtectionBroken -= HandleAllyProtectionBroken;
            protectedAlly.OnExternalProtectionBroken += HandleAllyProtectionBroken;
            stateMachine.ChangeState(EnemyStateId.Attack);
            OnTetherStarted?.Invoke(this, protectedAlly);
            return true;
        }

        public void BreakTether()
        {
            if (protectedAlly == null) return;
            EnemyBase prev = protectedAlly;
            protectedAlly = null;
            prev.OnExternalProtectionBroken -= HandleAllyProtectionBroken;
            prev.SetExternalProtection(false);
            if (!isDead && !IsGuardBroken)
            {
                stateMachine.ChangeState(EnemyStateId.Patrol);
            }
            OnTetherBroken?.Invoke(this, prev);
        }

        private void HandleAllyProtectionBroken(EnemyBase ally)
        {
            if (ally == protectedAlly)
            {
                BreakTether();
            }
        }

        public override void BreakGuard(float duration = -1f)
        {
            BreakTether();
            base.BreakGuard(duration);
        }

        protected override void Die()
        {
            BreakTether();
            base.Die();
        }

        private void OnDisable()
        {
            BreakTether();
        }
    }
}
