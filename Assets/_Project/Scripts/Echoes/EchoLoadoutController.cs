using System;
using System.Collections.Generic;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Persistence;
using MementoMori.Player;

namespace MementoMori.Echoes
{
    public struct ActiveEchoModifiers
    {
        public float BonusMaxHealth;
        public float BonusMaxMana;
        public float BonusScytheManaGain;
        public float BonusRiposteMultiplier;
        public float HealCastTimeReduction;
        public float BonusHealAmount;
        public float DashCooldownMultiplier;
        public float PostureDamageMultiplier;
        public bool HasPiercingOrb;
        public float OrbDamageMultiplier;

        public static ActiveEchoModifiers Identity => new ActiveEchoModifiers
        {
            DashCooldownMultiplier = 1f,
            PostureDamageMultiplier = 1f,
            OrbDamageMultiplier = 1f
        };
    }

    /// <summary>
    /// Motor runtime que calcula y aplica de forma idempotente los bonos de Ecos equipados.
    /// </summary>
    public class EchoLoadoutController : MonoBehaviour
    {
        private ProgressionState boundState;
        private PlayerStats playerStats;
        private PlayerCombat playerCombat;
        private PlayerController2D playerController;
        private Func<string, EchoSO> customResolver;

        public ActiveEchoModifiers CurrentModifiers { get; private set; } = ActiveEchoModifiers.Identity;

        public event Action<ActiveEchoModifiers> OnModifiersApplied;

        private void Awake()
        {
            ResolveComponents();
            if (GameSaveManager.Instance != null)
            {
                Initialize(GameSaveManager.Instance.State);
            }
        }

        private void OnEnable()
        {
            if (boundState == null && GameSaveManager.Instance != null)
            {
                Initialize(GameSaveManager.Instance.State);
            }
            else
            {
                SubscribeState();
            }
        }

        private void OnDisable()
        {
            UnsubscribeState();
        }

        public void Initialize(ProgressionState state, Func<string, EchoSO> resolver = null)
        {
            UnsubscribeState();
            boundState = state;
            customResolver = resolver;
            ResolveComponents();
            SubscribeState();
            ApplyLoadout();
        }

        public void ApplyLoadout()
        {
            ResolveComponents();
            CurrentModifiers = boundState != null
                ? CalculateModifiers(boundState.EquippedEchoIds, customResolver)
                : ActiveEchoModifiers.Identity;

            playerStats?.ApplyEchoModifiers(
                CurrentModifiers.BonusMaxHealth,
                CurrentModifiers.BonusMaxMana,
                CurrentModifiers.HealCastTimeReduction,
                CurrentModifiers.BonusHealAmount);

            playerCombat?.ApplyEchoModifiers(
                CurrentModifiers.BonusScytheManaGain,
                CurrentModifiers.BonusRiposteMultiplier,
                CurrentModifiers.PostureDamageMultiplier,
                CurrentModifiers.HasPiercingOrb,
                CurrentModifiers.OrbDamageMultiplier);

            playerController?.ApplyEchoModifiers(CurrentModifiers.DashCooldownMultiplier);

            OnModifiersApplied?.Invoke(CurrentModifiers);
        }

        public static ActiveEchoModifiers CalculateModifiers(IEnumerable<string> equippedIds, Func<string, EchoSO> resolver = null)
        {
            ActiveEchoModifiers mods = ActiveEchoModifiers.Identity;
            if (equippedIds == null) return mods;

            Func<string, EchoSO> lookup = resolver ?? EchoCatalog.GetById;
            foreach (string id in equippedIds)
            {
                EchoSO echo = lookup(id);
                if (echo == null) continue;

                switch (echo.effectType)
                {
                    case EchoEffectType.MaxHealthBonus:
                        mods.BonusMaxHealth += echo.magnitude;
                        break;
                    case EchoEffectType.MaxManaBonus:
                        mods.BonusMaxMana += echo.magnitude;
                        break;
                    case EchoEffectType.ScytheManaGainBonus:
                        mods.BonusScytheManaGain += echo.magnitude;
                        break;
                    case EchoEffectType.ParryRiposteMultiplierBonus:
                        mods.BonusRiposteMultiplier += echo.magnitude;
                        break;
                    case EchoEffectType.TacticalHealSpeedAndAmount:
                        mods.HealCastTimeReduction += 0.15f;
                        mods.BonusHealAmount += echo.magnitude;
                        break;
                    case EchoEffectType.DashCooldownReduction:
                        mods.DashCooldownMultiplier *= Mathf.Clamp01(1f - echo.magnitude);
                        break;
                    case EchoEffectType.PostureDamageBonus:
                        mods.PostureDamageMultiplier += echo.magnitude;
                        break;
                    case EchoEffectType.PiercingLightOrb:
                        mods.HasPiercingOrb = true;
                        mods.OrbDamageMultiplier += echo.magnitude;
                        break;
                }
            }

            mods.DashCooldownMultiplier = Mathf.Max(0.25f, mods.DashCooldownMultiplier);
            return mods;
        }

        private void ResolveComponents()
        {
            if (playerStats == null) playerStats = GetComponent<PlayerStats>();
            if (playerCombat == null) playerCombat = GetComponent<PlayerCombat>();
            if (playerController == null) playerController = GetComponent<PlayerController2D>();
        }

        private void SubscribeState()
        {
            if (boundState == null) return;
            boundState.OnEchoLoadoutChanged -= ApplyLoadout;
            boundState.OnEchoLoadoutChanged += ApplyLoadout;
            boundState.OnStateLoaded -= ApplyLoadout;
            boundState.OnStateLoaded += ApplyLoadout;
            boundState.OnStateReset -= ApplyLoadout;
            boundState.OnStateReset += ApplyLoadout;
        }

        private void UnsubscribeState()
        {
            if (boundState == null) return;
            boundState.OnEchoLoadoutChanged -= ApplyLoadout;
            boundState.OnStateLoaded -= ApplyLoadout;
            boundState.OnStateReset -= ApplyLoadout;
        }
    }
}
