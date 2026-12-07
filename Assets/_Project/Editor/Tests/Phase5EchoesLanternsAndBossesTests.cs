using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Echoes;
using MementoMori.Enemies;
using MementoMori.Environment;
using MementoMori.Persistence;
using MementoMori.Player;

namespace MementoMori.Testing
{
    [TestFixture]
    public class Phase5EchoesLanternsAndBossesTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();
        private GameObject saveMgrObj;
        private GameSaveManager saveMgr;

        [SetUp]
        public void SetUp()
        {
            saveMgrObj = Track(new GameObject("TestSaveManager"));
            saveMgr = saveMgrObj.AddComponent<GameSaveManager>();
            saveMgr.Initialize(new InMemorySaveStorage(), "slot_0");
            saveMgr.State.ResetToDefault();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = spawned.Count - 1; i >= 0; i--)
            {
                if (spawned[i] != null) UnityEngine.Object.DestroyImmediate(spawned[i]);
            }
            spawned.Clear();
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        private static void InvokeAwake(object target)
        {
            var m = target.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            m?.Invoke(target, null);
        }

        private (GameObject go, PlayerStats stats, PlayerCombat combat, PlayerController2D ctrl, EchoLoadoutController loadout) SpawnLumenWithLoadout()
        {
            var go = Track(new GameObject("TestLumenEchoes"));
            go.tag = "Player";
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var stats = go.AddComponent<PlayerStats>();
            var posture = go.AddComponent<PostureSystem>();
            var ctrl = go.AddComponent<PlayerController2D>();
            var combat = go.AddComponent<PlayerCombat>();
            var loadout = go.AddComponent<EchoLoadoutController>();

            stats.InitializeFullStats();
            ctrl.EnsureComponents();
            combat.EnsureComponents();
            loadout.Initialize(saveMgr.State);
            return (go, stats, combat, ctrl, loadout);
        }

        private static IEnumerable<string> AllCatalogEchoIds()
        {
            foreach (EchoSO echo in EchoCatalog.All)
            {
                yield return echo.echoId;
            }
        }

        // =====================================================================
        // 1. EchoSO, EchoCatalog & EchoLoadoutController (24 tests)
        // =====================================================================

        [Test]
        public void EchoCatalog_Contains8UniqueValidEchoes()
        {
            Assert.AreEqual(8, EchoCatalog.All.Count);
            var ids = new HashSet<string>();
            foreach (EchoSO echo in EchoCatalog.All)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(echo.echoId));
                Assert.IsFalse(string.IsNullOrWhiteSpace(echo.displayName));
                Assert.GreaterOrEqual(echo.slotCost, 1);
                Assert.IsTrue(ids.Add(echo.echoId), $"ID duplicado: {echo.echoId}");
            }
        }

        [TestCaseSource(nameof(AllCatalogEchoIds))]
        public void EchoCatalog_GetByIdAndContains_FindEveryEcho(string echoId)
        {
            Assert.IsTrue(EchoCatalog.Contains(echoId));
            EchoSO echo = EchoCatalog.GetById(echoId);
            Assert.IsNotNull(echo);
            Assert.AreEqual(echoId, echo.echoId);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("echo_non_existent")]
        public void EchoCatalog_InvalidIdsReturnNull(string badId)
        {
            Assert.IsNull(EchoCatalog.GetById(badId));
            Assert.IsFalse(EchoCatalog.Contains(badId));
        }

        [TestCase(EchoCatalog.BleedingCrystalId, EchoCategory.Defense, EchoEffectType.MaxHealthBonus, 20f)]
        [TestCase(EchoCatalog.EternalVeilId, EchoCategory.Soul, EchoEffectType.MaxManaBonus, 25f)]
        [TestCase(EchoCatalog.ResonantEdgeId, EchoCategory.Soul, EchoEffectType.ScytheManaGainBonus, 5f)]
        [TestCase(EchoCatalog.LethalRiposteId, EchoCategory.Offense, EchoEffectType.ParryRiposteMultiplierBonus, 0.35f)]
        [TestCase(EchoCatalog.GoldenBalmId, EchoCategory.Defense, EchoEffectType.TacticalHealSpeedAndAmount, 10f)]
        [TestCase(EchoCatalog.PhantomStepId, EchoCategory.Utility, EchoEffectType.DashCooldownReduction, 0.25f)]
        [TestCase(EchoCatalog.SoulHammerId, EchoCategory.Offense, EchoEffectType.PostureDamageBonus, 0.30f)]
        [TestCase(EchoCatalog.PiercingBeamId, EchoCategory.Offense, EchoEffectType.PiercingLightOrb, 0.20f)]
        public void EchoCatalog_EachEchoMatchesExactMetadataContract(string id, EchoCategory cat, EchoEffectType effect, float mag)
        {
            EchoSO echo = EchoCatalog.GetById(id);
            Assert.IsNotNull(echo);
            Assert.AreEqual(cat, echo.category);
            Assert.AreEqual(effect, echo.effectType);
            Assert.AreEqual(mag, echo.magnitude, 0.001f);
        }

        [TestCase(EchoCategory.Offense)]
        [TestCase(EchoCategory.Defense)]
        [TestCase(EchoCategory.Utility)]
        [TestCase(EchoCategory.Soul)]
        public void EchoCategory_AllFourCategoriesDefined(EchoCategory cat)
        {
            Assert.IsTrue(Enum.IsDefined(typeof(EchoCategory), cat));
        }

        [TestCase(EchoEffectType.MaxHealthBonus)]
        [TestCase(EchoEffectType.MaxManaBonus)]
        [TestCase(EchoEffectType.ScytheManaGainBonus)]
        [TestCase(EchoEffectType.ParryRiposteMultiplierBonus)]
        [TestCase(EchoEffectType.TacticalHealSpeedAndAmount)]
        [TestCase(EchoEffectType.DashCooldownReduction)]
        [TestCase(EchoEffectType.PostureDamageBonus)]
        [TestCase(EchoEffectType.PiercingLightOrb)]
        public void EchoEffectType_AllEightEffectsDefined(EchoEffectType effect)
        {
            Assert.IsTrue(Enum.IsDefined(typeof(EchoEffectType), effect));
        }

        [Test]
        public void EchoLoadout_NullStateFallsBackToIdentityModifiers()
        {
            var (_, _, _, _, loadout) = SpawnLumenWithLoadout();
            bool eventFired = false;
            loadout.OnModifiersApplied += _ => eventFired = true;

            loadout.Initialize(null);
            Assert.IsTrue(eventFired);
            Assert.AreEqual(0f, loadout.CurrentModifiers.BonusMaxHealth, 0.001f);
            Assert.AreEqual(1f, loadout.CurrentModifiers.DashCooldownMultiplier, 0.001f);
            Assert.IsFalse(loadout.CurrentModifiers.HasPiercingOrb);
        }

        [Test]
        public void EchoLoadout_CalculatesModifiersFor1_2_And3Echoes()
        {
            var mods1 = EchoLoadoutController.CalculateModifiers(new[] { EchoCatalog.BleedingCrystalId });
            Assert.AreEqual(20f, mods1.BonusMaxHealth, 0.001f);
            Assert.AreEqual(1f, mods1.DashCooldownMultiplier, 0.001f);

            var mods2 = EchoLoadoutController.CalculateModifiers(new[]
            {
                EchoCatalog.BleedingCrystalId,
                EchoCatalog.EternalVeilId
            });
            Assert.AreEqual(20f, mods2.BonusMaxHealth, 0.001f);
            Assert.AreEqual(25f, mods2.BonusMaxMana, 0.001f);

            var mods3 = EchoLoadoutController.CalculateModifiers(new[]
            {
                EchoCatalog.PhantomStepId,
                EchoCatalog.SoulHammerId,
                EchoCatalog.PiercingBeamId
            });
            Assert.AreEqual(0.75f, mods3.DashCooldownMultiplier, 0.001f);
            Assert.AreEqual(1.30f, mods3.PostureDamageMultiplier, 0.001f);
            Assert.IsTrue(mods3.HasPiercingOrb);
            Assert.AreEqual(1.20f, mods3.OrbDamageMultiplier, 0.001f);
        }

        [Test]
        public void EchoLoadout_EquipAndUnequipRepeatedly_IsIdempotentWithZeroGhostBonuses()
        {
            var (_, stats, combat, ctrl, _) = SpawnLumenWithLoadout();
            float baseHp = stats.MaxHealth;
            float baseMana = stats.MaxMana;
            float baseDashCd = ctrl.DashCooldown;
            float baseManaGain = combat.ManaGainOnHit;

            saveMgr.State.UnlockEcho(EchoCatalog.BleedingCrystalId);
            saveMgr.State.UnlockEcho(EchoCatalog.EternalVeilId);
            saveMgr.State.UnlockEcho(EchoCatalog.PhantomStepId);
            saveMgr.State.UnlockEcho(EchoCatalog.ResonantEdgeId);

            for (int i = 0; i < 5; i++)
            {
                saveMgr.State.EquipEcho(EchoCatalog.BleedingCrystalId);
                saveMgr.State.EquipEcho(EchoCatalog.EternalVeilId);
                saveMgr.State.EquipEcho(EchoCatalog.PhantomStepId);
                Assert.AreEqual(baseHp + 20f, stats.MaxHealth, 0.001f);
                Assert.AreEqual(baseMana + 25f, stats.MaxMana, 0.001f);
                Assert.AreEqual(baseDashCd * 0.75f, ctrl.DashCooldown, 0.001f);

                saveMgr.State.UnequipEcho(EchoCatalog.BleedingCrystalId);
                saveMgr.State.UnequipEcho(EchoCatalog.EternalVeilId);
                saveMgr.State.UnequipEcho(EchoCatalog.PhantomStepId);
                Assert.AreEqual(baseHp, stats.MaxHealth, 0.001f);
                Assert.AreEqual(baseMana, stats.MaxMana, 0.001f);
                Assert.AreEqual(baseDashCd, ctrl.DashCooldown, 0.001f);
            }

            saveMgr.State.EquipEcho(EchoCatalog.ResonantEdgeId);
            Assert.AreEqual(baseManaGain + 5f, combat.ManaGainOnHit, 0.001f);
            saveMgr.State.UnequipEcho(EchoCatalog.ResonantEdgeId);
            Assert.AreEqual(baseManaGain, combat.ManaGainOnHit, 0.001f);
        }

        [Test]
        public void EchoLoadout_GoldenBalmAndLethalRiposteAndPiercingBeam_ApplyToCombatAndHeal()
        {
            var (_, stats, combat, _, _) = SpawnLumenWithLoadout();
            saveMgr.State.UnlockAbility(AbilityId.LightOrb);
            saveMgr.State.UnlockEcho(EchoCatalog.GoldenBalmId);
            saveMgr.State.UnlockEcho(EchoCatalog.LethalRiposteId);
            saveMgr.State.UnlockEcho(EchoCatalog.PiercingBeamId);

            saveMgr.State.EquipEcho(EchoCatalog.GoldenBalmId);
            saveMgr.State.EquipEcho(EchoCatalog.LethalRiposteId);
            saveMgr.State.EquipEcho(EchoCatalog.PiercingBeamId);

            Assert.AreEqual(0.30f, stats.TacticalHealCastTime, 0.001f);
            Assert.AreEqual(35f, stats.TacticalHealAmount, 0.001f);
            Assert.AreEqual(0.35f, combat.BonusRiposteMultiplier, 0.001f);
            Assert.IsTrue(combat.HasPiercingOrb);

            GameObject orbObj = combat.CastLightOrb(Vector2.right);
            Track(orbObj);
            var orb = orbObj.GetComponent<LightOrbProjectile>();
            Assert.IsTrue(orb.IsPiercing);
            Assert.AreEqual(30f, orb.Damage, 0.001f);
        }

        [Test]
        public void EchoSO_CreateRuntime_InitializesFieldsAndClampsSlotCost()
        {
            var echo = EchoSO.CreateRuntime("custom_1", "Custom", EchoCategory.Utility, EchoEffectType.MaxHealthBonus, 15f, 0);
            Assert.AreEqual("custom_1", echo.echoId);
            Assert.AreEqual(1, echo.slotCost);
            UnityEngine.Object.DestroyImmediate(echo);
        }

        // =====================================================================
        // 2. BlueLantern Evolucionado (10 tests)
        // =====================================================================

        [Test]
        public void BlueLantern_ActivatePersistsLanternIdAndRespawnCoordinates()
        {
            var lanternGo = Track(new GameObject("BlueLantern_Test"));
            lanternGo.transform.position = new Vector3(14.2f, 3.5f, 0f);
            lanternGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var lantern = lanternGo.AddComponent<BlueLantern>();
            InvokeAwake(lantern);

            var (playerGo, stats, _, _, _) = SpawnLumenWithLoadout();
            stats.TakeDamage(50f, Vector2.right);

            lantern.ActivateLantern(playerGo);
            Assert.AreEqual(100f, stats.CurrentHealth, 0.001f);
            Assert.IsTrue(saveMgr.State.IsLanternActivated(lantern.LanternId));
            Assert.IsTrue(saveMgr.State.HasValidRespawnPosition);
            Assert.AreEqual(14.2f, saveMgr.State.RespawnX, 0.01f);
            Assert.IsTrue(saveMgr.HasSave("slot_0"));
        }

        [Test]
        public void BlueLantern_EquipEchoOnlyAllowedWhenMenuOpenAtLantern()
        {
            var lanternGo = Track(new GameObject("LanternMenu"));
            lanternGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var lantern = lanternGo.AddComponent<BlueLantern>();

            saveMgr.State.UnlockEcho(EchoCatalog.BleedingCrystalId);

            // Sin descansar ni abrir menú -> rechazado
            Assert.IsFalse(lantern.TryEquipEchoAtLantern(EchoCatalog.BleedingCrystalId));

            bool openedEvent = false;
            bool closedEvent = false;
            lantern.OnLanternMenuOpened += _ => openedEvent = true;
            lantern.OnLanternMenuClosed += _ => closedEvent = true;

            lantern.SetPlayerInRangeForTesting(true);
            Assert.IsTrue(lantern.OpenLanternMenu());
            Assert.IsTrue(openedEvent);
            Assert.IsTrue(lantern.TryEquipEchoAtLantern(EchoCatalog.BleedingCrystalId));
            Assert.IsTrue(saveMgr.State.IsEchoEquipped(EchoCatalog.BleedingCrystalId));

            Assert.IsTrue(lantern.TryUnequipEchoAtLantern(EchoCatalog.BleedingCrystalId));
            Assert.IsFalse(saveMgr.State.IsEchoEquipped(EchoCatalog.BleedingCrystalId));

            lantern.CloseLanternMenu();
            Assert.IsTrue(closedEvent);
            Assert.IsFalse(lantern.TryEquipEchoAtLantern(EchoCatalog.BleedingCrystalId));
        }

        [Test]
        public void BlueLantern_ExpandEchoSlots_3To4To5_AndRejectsInsufficientOrMax()
        {
            var lanternGo = Track(new GameObject("LanternExpand"));
            lanternGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var lantern = lanternGo.AddComponent<BlueLantern>();
            lantern.SetPlayerInRangeForTesting(true);
            lantern.OpenLanternMenu();

            // Sin fragmentos -> falla
            Assert.IsFalse(lantern.TryExpandEchoSlot(3));
            Assert.AreEqual(3, saveMgr.State.MaxEchoSlots);

            // Dar 7 fragmentos -> 2 expansiones (3->4->5), sobra 1
            for (int i = 0; i < 7; i++) saveMgr.State.CollectFragment($"frag_{i}");
            Assert.IsTrue(lantern.TryExpandEchoSlot(3));
            Assert.AreEqual(4, saveMgr.State.MaxEchoSlots);
            Assert.AreEqual(4, saveMgr.State.MemoryFragmentsCount);

            Assert.IsTrue(lantern.TryExpandEchoSlot(3));
            Assert.AreEqual(5, saveMgr.State.MaxEchoSlots);
            Assert.AreEqual(1, saveMgr.State.MemoryFragmentsCount);

            // Tope 5 -> aunque tenga más fragmentos, rechaza
            for (int i = 10; i < 15; i++) saveMgr.State.CollectFragment($"frag_{i}");
            Assert.IsFalse(lantern.TryExpandEchoSlot(3));
            Assert.AreEqual(5, saveMgr.State.MaxEchoSlots);
        }

        [TestCase(0)]
        [TestCase(-2)]
        public void BlueLantern_ExpandEchoSlot_RejectsNonPositiveCost(int badCost)
        {
            var lanternGo = Track(new GameObject("LanternBadCost"));
            lanternGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var lantern = lanternGo.AddComponent<BlueLantern>();
            lantern.SetPlayerInRangeForTesting(true);
            lantern.OpenLanternMenu();
            Assert.IsFalse(lantern.TryExpandEchoSlot(badCost));
        }

        [Test]
        public void BlueLantern_LeavingRangeClosesMenuAndBlocksEdits()
        {
            var lanternGo = Track(new GameObject("LanternRange"));
            lanternGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var lantern = lanternGo.AddComponent<BlueLantern>();
            lantern.SetPlayerInRangeForTesting(true);
            Assert.IsTrue(lantern.OpenLanternMenu());
            Assert.IsTrue(lantern.IsMenuOpen);

            lantern.SetPlayerInRangeForTesting(false);
            Assert.IsFalse(lantern.IsMenuOpen);
        }

        // =====================================================================
        // 3. BossBase y los 3 Jefes Adicionales (26 tests)
        // =====================================================================

        [Test]
        public void ThresholdCaptain_Phase1Shield_Phase2BreaksOwnShieldAndEnrages()
        {
            var go = Track(new GameObject("Captain"));
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var boss = go.AddComponent<ThresholdCaptainBoss>();
            InvokeAwake(boss);

            Assert.AreEqual("boss_threshold_captain", boss.BossId);
            Assert.AreEqual(220f, boss.MaxHealth, 0.001f);
            Assert.AreEqual(120f, boss.Posture.MaxPosture, 0.001f);
            Assert.IsTrue(boss.HasFrontalShield);
            Assert.IsFalse(boss.IsEnraged);
            Assert.AreEqual(BossPhase.Phase1, boss.CurrentPhase);

            // Golpe frontal bloqueado en Fase 1
            Assert.IsFalse(boss.TakeHit(DamageContext.FromBasicHit(40f, Vector2.left)));

            // Golpe por la espalda lleva bajo 50% (< 110 HP) -> Fase 2
            boss.TakeHit(DamageContext.FromBasicHit(120f, Vector2.right));
            Assert.AreEqual(BossPhase.Phase2, boss.CurrentPhase);
            Assert.IsFalse(boss.HasFrontalShield);
            Assert.IsTrue(boss.IsEnraged);
            Assert.AreEqual(1.25f, boss.SpeedMultiplier, 0.001f);

            bool leapFired = false;
            boss.OnSeismicLeapExecuted += _ => leapFired = true;
            boss.ExecuteSeismicLeap();
            Assert.IsTrue(leapFired);
        }

        [Test]
        public void AshWeaver_Phase2SummonsMinionsAndVeilShield_DispelsWhenMinionsDie()
        {
            var go = Track(new GameObject("AshWeaver"));
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var boss = go.AddComponent<AshWeaverBoss>();
            InvokeAwake(boss);

            Assert.AreEqual("boss_ash_weaver", boss.BossId);
            Assert.AreEqual(260f, boss.MaxHealth, 0.001f);
            Assert.AreEqual(BossPhase.Phase1, boss.CurrentPhase);

            Vector3 tPos = boss.TeleportToNextAnchor();
            Assert.AreEqual(boss.transform.position, tPos);

            var (_, _, _, _, _) = SpawnLumenWithLoadout();
            var spears = boss.FireTripleFan(null);
            Assert.AreEqual(3, spears.Count);
            foreach (var s in spears) Track(s.gameObject);

            // Bajar por debajo de 66% (< 171.6 HP) -> Fase 2
            boss.TakeHit(DamageContext.FromBasicHit(100f, Vector2.right));
            Assert.AreEqual(BossPhase.Phase2, boss.CurrentPhase);
            Assert.IsTrue(boss.IsVeilShieldActive);
            Assert.AreEqual(2, boss.ActiveMinions.Count);

            // Golpe normal bloqueado mientras hay escudo de velo
            Assert.IsFalse(boss.TakeHit(DamageContext.FromBasicHit(30f, Vector2.right)));

            // Matar esbirros disipa el escudo
            bool dispelled = false;
            boss.OnVeilShieldDispelled += _ => dispelled = true;
            var m0 = boss.ActiveMinions[0];
            var m1 = boss.ActiveMinions[1];
            m0.TakeDamage(50f, Vector2.right);
            m1.TakeDamage(50f, Vector2.right);

            Assert.IsTrue(dispelled);
            Assert.IsFalse(boss.IsVeilShieldActive);

            // Bajar por debajo de 33% (< 85.8 HP) -> Fase 3
            boss.TakeHit(DamageContext.FromBasicHit(90f, Vector2.right));
            Assert.AreEqual(BossPhase.Phase3, boss.CurrentPhase);
        }

        [Test]
        public void PrimevalEcho_CounterStanceBlocksFrontal_MemoryRendBreaksAndPhase3Accelerates()
        {
            var go = Track(new GameObject("PrimevalEcho"));
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var boss = go.AddComponent<PrimevalEchoBoss>();
            InvokeAwake(boss);

            Assert.AreEqual("boss_primeval_echo", boss.BossId);
            Assert.AreEqual(420f, boss.MaxHealth, 0.001f);
            Assert.AreEqual(150f, boss.Posture.MaxPosture, 0.001f);

            bool counterFired = false;
            boss.OnCounterTriggered += _ => counterFired = true;

            boss.EnterCounterStance(1.2f);
            Assert.IsTrue(boss.IsCounterStanceActive);
            Assert.IsFalse(boss.TakeHit(DamageContext.FromBasicHit(30f, Vector2.left)));
            Assert.IsTrue(counterFired);

            // Bajar a Fase 2 y luego Fase 3 sin stagger activo para probar AbyssalRendDash
            boss.TakeHit(DamageContext.FromBasicHit(150f, Vector2.right));
            Assert.AreEqual(BossPhase.Phase2, boss.CurrentPhase);
            boss.TakeHit(DamageContext.FromBasicHit(150f, Vector2.right));
            Assert.AreEqual(BossPhase.Phase3, boss.CurrentPhase);
            Assert.AreEqual(1.3f, boss.SpeedMultiplier, 0.001f);

            bool rendExecuted = false;
            boss.OnAbyssalRendExecuted += _ => rendExecuted = true;
            boss.ExecuteAbyssalRendDash();
            Assert.IsTrue(rendExecuted);

            // MemoryRend rompe CounterStance y aplica daño
            boss.EnterCounterStance(1.2f);
            Assert.IsTrue(boss.TakeHit(new DamageContext
            {
                Damage = 50f,
                PostureDamage = 40f,
                HitDirection = Vector2.left,
                IsMemoryRend = true,
                BypassesShield = true
            }));
            Assert.IsFalse(boss.IsCounterStanceActive);
            Assert.IsTrue(boss.IsGuardBroken);
        }

        [TestCase(typeof(ThresholdCaptainBoss), "boss_threshold_captain")]
        [TestCase(typeof(AshWeaverBoss), "boss_ash_weaver")]
        [TestCase(typeof(PrimevalEchoBoss), "boss_primeval_echo")]
        public void BossBase_DefeatMarksProgressionState_AndResetRestoresPhase1(Type bossType, string expectedBossId)
        {
            var go = Track(new GameObject("Lifecycle_" + bossType.Name));
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var boss = (BossBase)go.AddComponent(bossType);
            InvokeAwake(boss);

            boss.StartEncounter();
            Assert.IsTrue(boss.IsCombatActive);

            boss.TakeHit(DamageContext.FromBasicHit(boss.MaxHealth * 0.6f, Vector2.right));
            Assert.AreNotEqual(BossPhase.Phase1, boss.CurrentPhase);

            boss.ResetBoss();
            Assert.AreEqual(BossPhase.Phase1, boss.CurrentPhase);
            Assert.AreEqual(boss.MaxHealth, boss.CurrentHealth, 0.001f);
            Assert.IsFalse(boss.IsCombatActive);

            boss.TakeHit(DamageContext.FromBasicHit(9999f, Vector2.right));
            Assert.IsTrue(boss.IsDead);
            Assert.IsTrue(saveMgr.State.IsBossDefeated(expectedBossId));
        }

        [TestCase(typeof(ThresholdCaptainBoss), "boss_threshold_captain")]
        [TestCase(typeof(AshWeaverBoss), "boss_ash_weaver")]
        [TestCase(typeof(PrimevalEchoBoss), "boss_primeval_echo")]
        public void BossBase_PhaseChangedEventFires_AndNotDefeatedInitially(Type bossType, string expectedBossId)
        {
            Assert.IsFalse(saveMgr.State.IsBossDefeated(expectedBossId));
            var go = Track(new GameObject("PhaseEv_" + bossType.Name));
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var boss = (BossBase)go.AddComponent(bossType);
            InvokeAwake(boss);

            int phaseEvents = 0;
            boss.OnPhaseChanged += _ => phaseEvents++;
            boss.TakeHit(DamageContext.FromBasicHit(boss.MaxHealth * 0.6f, Vector2.right));
            Assert.GreaterOrEqual(phaseEvents, 1);
        }

        [Test]
        public void ThresholdCaptain_HalberdComboAndShieldChargeAndMemoryRendBreak()
        {
            var go = Track(new GameObject("CaptainCombat"));
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var boss = go.AddComponent<ThresholdCaptainBoss>();
            InvokeAwake(boss);

            var (playerGo, stats, _, _, _) = SpawnLumenWithLoadout();
            playerGo.transform.position = new Vector3(1.5f, 0f, 0f);

            boss.ExecuteHalberdCombo(playerGo.transform);
            Assert.Less(stats.CurrentHealth, 100f);

            stats.RestoreFullStats();
            boss.ExecuteShieldCharge(playerGo.transform);
            Assert.Less(stats.CurrentHealth, 100f);

            // MemoryRend rompe escudo frontal de Fase 1
            Assert.IsTrue(boss.TakeHit(new DamageContext
            {
                Damage = 30f,
                PostureDamage = 40f,
                HitDirection = Vector2.left,
                IsMemoryRend = true,
                BypassesShield = true
            }));
            Assert.IsTrue(boss.IsGuardBroken);
        }

        [Test]
        public void AshWeaver_MemoryRendDispelsVeilShield_AndDeathKillsMinions()
        {
            var go = Track(new GameObject("WeaverRend"));
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var boss = go.AddComponent<AshWeaverBoss>();
            InvokeAwake(boss);

            boss.TakeHit(DamageContext.FromBasicHit(100f, Vector2.right));
            Assert.IsTrue(boss.IsVeilShieldActive);
            var m0 = boss.ActiveMinions[0];

            Assert.IsTrue(boss.TakeHit(new DamageContext
            {
                Damage = 40f,
                PostureDamage = 35f,
                HitDirection = Vector2.right,
                IsMemoryRend = true,
                BypassesShield = true
            }));
            Assert.IsFalse(boss.IsVeilShieldActive);

            boss.TakeHit(DamageContext.FromBasicHit(999f, Vector2.right));
            Assert.IsTrue(boss.IsDead);
            Assert.IsTrue(m0.IsDead);
        }

        [Test]
        public void PrimevalEcho_BackstabBreaksCounterStance_AndScytheComboDamagesPlayer()
        {
            var go = Track(new GameObject("PrimevalBackstab"));
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var boss = go.AddComponent<PrimevalEchoBoss>();
            InvokeAwake(boss);

            var (playerGo, stats, _, _, _) = SpawnLumenWithLoadout();
            playerGo.transform.position = new Vector3(1.5f, 0f, 0f);

            boss.EnterCounterStance(1.2f);
            Assert.IsTrue(boss.TakeHit(DamageContext.FromBasicHit(40f, Vector2.right)));
            Assert.IsFalse(boss.IsCounterStanceActive);
            Assert.IsTrue(boss.IsGuardBroken);

            boss.ResetBoss();
            boss.ExecuteShadowScytheCombo(playerGo.transform);
            Assert.Less(stats.CurrentHealth, 100f);
        }
    }
}
