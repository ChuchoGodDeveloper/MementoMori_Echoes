using System;
using UnityEngine;
using UnityEngine.UI;
using MementoMori.Combat;
using MementoMori.Enemies;
using MementoMori.Persistence;
using MementoMori.Player;

namespace MementoMori.UI
{
    public struct HudSnapshot
    {
        public float CurrentHealth;
        public float MaxHealth;
        public float HealthNormalized;
        public float CurrentMana;
        public float MaxMana;
        public float ManaNormalized;
        public bool CanTacticalHealIndicator;
        public bool IsChannelingHeal;
        public bool CanMemoryRendIndicator;
        public float PostureNormalized;
        public bool IsStaggered;
        public int MemoryFragmentsCount;
        public bool HasDash;
        public bool HasLightOrb;
        public bool HasDoubleJump;
        public bool HasMemoryRend;
        public bool HasActiveBoss;
        public string BossName;
        public BossPhase BossPhase;
        public float BossHealthNormalized;
    }

    /// <summary>
    /// Controlador MVP del HUD de combate, postura, habilidades y jefe activo.
    /// </summary>
    public class GameHudController : MonoBehaviour
    {
        public const float MemoryRendManaThreshold = 35f;

        [Header("Referencias UGUI Opcionales")]
        [SerializeField] private Image healthFillImage;
        [SerializeField] private Image manaFillImage;
        [SerializeField] private Image postureFillImage;
        [SerializeField] private Image bossHealthFillImage;
        [SerializeField] private Text bossNameText;
        [SerializeField] private Text fragmentsText;
        [SerializeField] private GameObject bossBarRoot;

        private PlayerStats playerStats;
        private ProgressionState progressionState;
        private BossBase activeBoss;
        private GreaterShadowBoss legacyBoss;

        public HudSnapshot Snapshot { get; private set; }

        public event Action<HudSnapshot> OnSnapshotUpdated;

        public void BindRuntimeViews(
            Image healthFill,
            Image manaFill,
            Image postureFill,
            Image bossHealthFill,
            Text bossName,
            Text fragments,
            GameObject bossRoot)
        {
            if (healthFill != null) healthFillImage = healthFill;
            if (manaFill != null) manaFillImage = manaFill;
            if (postureFill != null) postureFillImage = postureFill;
            if (bossHealthFill != null) bossHealthFillImage = bossHealthFill;
            if (bossName != null) bossNameText = bossName;
            if (fragments != null) fragmentsText = fragments;
            if (bossRoot != null) bossBarRoot = bossRoot;
            RefreshSnapshot();
        }

        private void Start()
        {
            if (playerStats == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerStats = player.GetComponent<PlayerStats>();
            }
            if (progressionState == null && GameSaveManager.Instance != null)
            {
                progressionState = GameSaveManager.Instance.State;
            }
            SubscribeAll();
            RefreshSnapshot();
        }

        private void OnDestroy()
        {
            UnsubscribeAll();
        }

        public void Bind(PlayerStats stats, ProgressionState state = null)
        {
            UnsubscribePlayerAndState();
            playerStats = stats;
            progressionState = state ?? (GameSaveManager.Instance != null ? GameSaveManager.Instance.State : null);
            SubscribePlayerAndState();
            RefreshSnapshot();
        }

        public void BindBoss(BossBase boss)
        {
            UnbindBoss();
            activeBoss = boss;
            if (activeBoss != null)
            {
                activeBoss.OnDamaged += HandleBossDamaged;
                activeBoss.OnDied += HandleBossDied;
                activeBoss.OnPhaseChanged += HandleBossPhaseChanged;
            }
            RefreshSnapshot();
        }

        public void BindLegacyBoss(GreaterShadowBoss boss)
        {
            UnbindBoss();
            legacyBoss = boss;
            if (legacyBoss != null)
            {
                legacyBoss.OnBossDefeated += HandleLegacyBossDefeated;
            }
            RefreshSnapshot();
        }

        public void UnbindBoss()
        {
            if (activeBoss != null)
            {
                activeBoss.OnDamaged -= HandleBossDamaged;
                activeBoss.OnDied -= HandleBossDied;
                activeBoss.OnPhaseChanged -= HandleBossPhaseChanged;
                activeBoss = null;
            }
            if (legacyBoss != null)
            {
                legacyBoss.OnBossDefeated -= HandleLegacyBossDefeated;
                legacyBoss = null;
            }
            RefreshSnapshot();
        }

        public HudSnapshot RefreshSnapshot()
        {
            var snap = new HudSnapshot();

            if (playerStats != null)
            {
                snap.CurrentHealth = playerStats.CurrentHealth;
                snap.MaxHealth = playerStats.MaxHealth;
                snap.HealthNormalized = playerStats.MaxHealth > 0f ? Mathf.Clamp01(playerStats.CurrentHealth / playerStats.MaxHealth) : 0f;

                snap.CurrentMana = playerStats.CurrentMana;
                snap.MaxMana = playerStats.MaxMana;
                snap.ManaNormalized = playerStats.MaxMana > 0f ? Mathf.Clamp01(playerStats.CurrentMana / playerStats.MaxMana) : 0f;

                snap.CanTacticalHealIndicator = playerStats.CurrentMana >= playerStats.TacticalHealManaCost;
                snap.IsChannelingHeal = playerStats.IsChannelingHeal;

                if (playerStats.Posture != null)
                {
                    snap.PostureNormalized = playerStats.Posture.PostureNormalized;
                    snap.IsStaggered = playerStats.Posture.IsStaggered;
                }
            }

            if (progressionState != null)
            {
                snap.MemoryFragmentsCount = progressionState.MemoryFragmentsCount;
                snap.HasDash = progressionState.HasAbility(AbilityId.Dash);
                snap.HasLightOrb = progressionState.HasAbility(AbilityId.LightOrb);
                snap.HasDoubleJump = progressionState.HasAbility(AbilityId.DoubleJump);
                snap.HasMemoryRend = progressionState.HasAbility(AbilityId.MemoryRend);
            }

            snap.CanMemoryRendIndicator = snap.HasMemoryRend && snap.CurrentMana >= MemoryRendManaThreshold;

            if (activeBoss != null && !activeBoss.IsDead)
            {
                snap.HasActiveBoss = true;
                snap.BossName = activeBoss.BossTitle;
                snap.BossPhase = activeBoss.CurrentPhase;
                snap.BossHealthNormalized = activeBoss.HealthRatio;
            }
            else if (legacyBoss != null && !legacyBoss.IsDead)
            {
                snap.HasActiveBoss = true;
                snap.BossName = legacyBoss.BossTitle;
                snap.BossPhase = legacyBoss.CurrentPhase;
                snap.BossHealthNormalized = legacyBoss.MaxHealth > 0f ? Mathf.Clamp01(legacyBoss.CurrentHealth / legacyBoss.MaxHealth) : 0f;
            }

            Snapshot = snap;
            ApplyToViews(snap);
            OnSnapshotUpdated?.Invoke(snap);
            return snap;
        }

        private void ApplyToViews(HudSnapshot snap)
        {
            if (healthFillImage != null) healthFillImage.fillAmount = snap.HealthNormalized;
            if (manaFillImage != null) manaFillImage.fillAmount = snap.ManaNormalized;
            if (postureFillImage != null) postureFillImage.fillAmount = snap.PostureNormalized;
            if (fragmentsText != null) fragmentsText.text = snap.MemoryFragmentsCount.ToString();
            if (bossBarRoot != null) bossBarRoot.SetActive(snap.HasActiveBoss);
            if (bossHealthFillImage != null) bossHealthFillImage.fillAmount = snap.BossHealthNormalized;
            if (bossNameText != null) bossNameText.text = snap.BossName ?? string.Empty;
        }

        private void SubscribeAll()
        {
            SubscribePlayerAndState();
        }

        private void UnsubscribeAll()
        {
            UnsubscribePlayerAndState();
            UnbindBoss();
        }

        private void SubscribePlayerAndState()
        {
            if (playerStats != null)
            {
                playerStats.OnHealthChanged += HandleStatChanged;
                playerStats.OnManaChanged += HandleStatChanged;
                playerStats.OnHealStarted += RefreshNoArgs;
                playerStats.OnHealCompleted += HandleHealCompleted;
                playerStats.OnHealInterrupted += RefreshNoArgs;
                if (playerStats.Posture != null)
                {
                    playerStats.Posture.OnPostureChanged += HandleStatChanged;
                    playerStats.Posture.OnPostureBroken += RefreshNoArgs;
                    playerStats.Posture.OnPostureRecovered += RefreshNoArgs;
                }
            }

            if (progressionState != null)
            {
                progressionState.OnAbilityUnlocked += HandleAbilityUnlocked;
                progressionState.OnFragmentCollected += HandleFragmentCollected;
                progressionState.OnStateLoaded += RefreshNoArgs;
                progressionState.OnStateReset += RefreshNoArgs;
            }
        }

        private void UnsubscribePlayerAndState()
        {
            if (playerStats != null)
            {
                playerStats.OnHealthChanged -= HandleStatChanged;
                playerStats.OnManaChanged -= HandleStatChanged;
                playerStats.OnHealStarted -= RefreshNoArgs;
                playerStats.OnHealCompleted -= HandleHealCompleted;
                playerStats.OnHealInterrupted -= RefreshNoArgs;
                if (playerStats.Posture != null)
                {
                    playerStats.Posture.OnPostureChanged -= HandleStatChanged;
                    playerStats.Posture.OnPostureBroken -= RefreshNoArgs;
                    playerStats.Posture.OnPostureRecovered -= RefreshNoArgs;
                }
            }

            if (progressionState != null)
            {
                progressionState.OnAbilityUnlocked -= HandleAbilityUnlocked;
                progressionState.OnFragmentCollected -= HandleFragmentCollected;
                progressionState.OnStateLoaded -= RefreshNoArgs;
                progressionState.OnStateReset -= RefreshNoArgs;
            }
        }

        private void RefreshNoArgs() => RefreshSnapshot();
        private void HandleStatChanged(float _, float __) => RefreshSnapshot();
        private void HandleHealCompleted(float _) => RefreshSnapshot();
        private void HandleAbilityUnlocked(AbilityId _) => RefreshSnapshot();
        private void HandleFragmentCollected(string _, int __) => RefreshSnapshot();
        private void HandleBossDamaged(EnemyBase _, float __) => RefreshSnapshot();
        private void HandleBossDied(EnemyBase _) => RefreshSnapshot();
        private void HandleBossPhaseChanged(BossPhase _) => RefreshSnapshot();
        private void HandleLegacyBossDefeated() => RefreshSnapshot();
    }
}
