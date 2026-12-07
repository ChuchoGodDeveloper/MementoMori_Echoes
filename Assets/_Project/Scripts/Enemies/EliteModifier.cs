using System;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Player;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Decorador componible de Ecos Corruptos / Élites con escalado idempotente y afijos tácticos.
    /// </summary>
    public class EliteModifier : MonoBehaviour
    {
        public const float VampiricHealRatio = 0.35f;
        public const float ShadowAegisMitigation = 0.4f;
        public const float ToxicPulseInterval = 2.0f;
        public const float ToxicPulseRadius = 2.2f;
        public const float ToxicPulseDamage = 8f;
        public const float PhaseShiftCooldown = 4.5f;
        public const float PhaseShiftMinDistance = 5.5f;

        private EnemyBase ownerEnemy;
        private bool isElite = false;
        private EliteAffix primaryAffix = EliteAffix.None;
        private EliteAffix secondaryAffix = EliteAffix.None;
        private bool hasShadowAegisActive = false;
        private float toxicPulseTimer = 0f;
        private float phaseShiftCooldownRemaining = 0f;

        public bool IsElite => isElite;
        public EliteAffix PrimaryAffix => primaryAffix;
        public EliteAffix SecondaryAffix => secondaryAffix;
        public bool HasShadowAegisActive => hasShadowAegisActive;
        public float SpeedMultiplier => isElite && HasAffix(EliteAffix.Frenzied) ? 1.25f : 1f;
        public float CooldownMultiplier => isElite && HasAffix(EliteAffix.Frenzied) ? 0.80f : 1f;
        public float ToxicPulseTimer => toxicPulseTimer;
        public float PhaseShiftCooldownRemaining => phaseShiftCooldownRemaining;

        public event Action<EliteModifier> OnEliteActivated;
        public event Action<EliteModifier, float> OnVampiricHeal;
        public event Action<EliteModifier> OnShadowAegisBroken;
        public event Action<EliteModifier, Vector3> OnToxicPulse;
        public event Action<EliteModifier, Vector3> OnPhaseShifted;

        private void Awake()
        {
            ownerEnemy = GetComponent<EnemyBase>();
        }

        public bool HasAffix(EliteAffix affix)
        {
            if (affix == EliteAffix.None) return false;
            return primaryAffix == affix || secondaryAffix == affix;
        }

        public void ApplyElite(
            EliteAffix primary,
            EliteAffix secondary = EliteAffix.None,
            float healthMultiplier = 1.6f,
            float postureMultiplier = 1.5f,
            float damageMultiplier = 1.25f)
        {
            if (ownerEnemy == null) ownerEnemy = GetComponent<EnemyBase>();

            bool wasElite = isElite;
            primaryAffix = primary;
            secondaryAffix = secondary == primary ? EliteAffix.None : secondary;
            isElite = true;
            hasShadowAegisActive = HasAffix(EliteAffix.ShadowAegis);
            toxicPulseTimer = 0f;
            phaseShiftCooldownRemaining = 0f;

            if (!wasElite && ownerEnemy != null)
            {
                ownerEnemy.ApplyStatMultipliers(healthMultiplier, postureMultiplier, damageMultiplier);
            }

            if (ownerEnemy != null && ownerEnemy.TryGetComponent<SpriteRenderer>(out var sr))
            {
                sr.color = new Color(0.85f, 0.55f, 1f, 1f);
            }

            OnEliteActivated?.Invoke(this);
        }

        public void ResetElite()
        {
            isElite = false;
            primaryAffix = EliteAffix.None;
            secondaryAffix = EliteAffix.None;
            hasShadowAegisActive = false;
            toxicPulseTimer = 0f;
            phaseShiftCooldownRemaining = 0f;
        }

        public float ModifyIncomingDamage(DamageContext context)
        {
            if (!isElite || !hasShadowAegisActive) return context.Damage;

            float mitigated = context.Damage * ShadowAegisMitigation;
            if (context.IsMemoryRend || context.BypassesShield || context.PostureDamage >= 40f)
            {
                BreakShadowAegis();
            }
            return mitigated;
        }

        public void BreakShadowAegis()
        {
            if (!hasShadowAegisActive) return;
            hasShadowAegisActive = false;
            OnShadowAegisBroken?.Invoke(this);
        }

        public void OnEliteHitPlayer(float damageDealt)
        {
            if (!isElite || !HasAffix(EliteAffix.Vampiric) || damageDealt <= 0f) return;
            if (ownerEnemy == null) ownerEnemy = GetComponent<EnemyBase>();
            if (ownerEnemy == null || ownerEnemy.IsDead) return;

            float heal = damageDealt * VampiricHealRatio;
            ownerEnemy.Heal(heal);
            OnVampiricHeal?.Invoke(this, heal);
        }

        public void TickEliteAffixes(float deltaTime, Transform target = null)
        {
            if (!isElite || deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            if (ownerEnemy != null && (ownerEnemy.IsDead || ownerEnemy.IsStunned)) return;

            if (HasAffix(EliteAffix.ToxicTrail))
            {
                toxicPulseTimer += deltaTime;
                if (toxicPulseTimer >= ToxicPulseInterval)
                {
                    toxicPulseTimer = 0f;
                    OnToxicPulse?.Invoke(this, transform.position);

                    if (target != null && Vector2.Distance(transform.position, target.position) <= ToxicPulseRadius)
                    {
                        if (target.TryGetComponent<PlayerStats>(out var stats))
                        {
                            Vector2 dir = ((Vector2)target.position - (Vector2)transform.position).normalized;
                            stats.TakeDamage(ToxicPulseDamage, dir, gameObject);
                        }
                    }
                }
            }

            if (HasAffix(EliteAffix.PhaseShift))
            {
                if (phaseShiftCooldownRemaining > 0f)
                {
                    phaseShiftCooldownRemaining = Mathf.Max(0f, phaseShiftCooldownRemaining - deltaTime);
                }

                if (phaseShiftCooldownRemaining <= 0f && target != null)
                {
                    float dist = Vector2.Distance(transform.position, target.position);
                    if (dist >= PhaseShiftMinDistance)
                    {
                        float side = transform.position.x < target.position.x ? -1.8f : 1.8f;
                        Vector3 newPos = new Vector3(target.position.x + side, transform.position.y, transform.position.z);
                        transform.position = newPos;
                        phaseShiftCooldownRemaining = PhaseShiftCooldown;
                        OnPhaseShifted?.Invoke(this, newPos);
                    }
                }
            }
        }
    }
}
