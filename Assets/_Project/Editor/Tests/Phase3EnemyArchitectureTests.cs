using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Enemies;
using MementoMori.Player;

namespace MementoMori.Testing
{
    [TestFixture]
    public class Phase3EnemyArchitectureTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();
        private EnemyStatsSO createdSo;

        [TearDown]
        public void TearDown()
        {
            foreach (var go in spawned)
            {
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }
            spawned.Clear();
            if (createdSo != null)
            {
                UnityEngine.Object.DestroyImmediate(createdSo);
                createdSo = null;
            }
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        private T SpawnEnemy<T>(string name) where T : EnemyBase
        {
            var go = Track(new GameObject(name));
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var comp = go.AddComponent<T>();
            InvokeAwake(comp);
            return comp;
        }

        private static void InvokeAwake(object target)
        {
            var m = target.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            m?.Invoke(target, null);
        }

        // =====================================================================
        // 1. EnemyStatsSO & EnemyArchetypeRole (12 tests)
        // =====================================================================

        [Test]
        public void StatsSO_ValidateAndClamp_SanitizesNegativesAndNaN()
        {
            createdSo = ScriptableObject.CreateInstance<EnemyStatsSO>();
            createdSo.maxHealth = -50f;
            createdSo.maxPosture = float.NaN;
            createdSo.contactDamage = -10f;
            createdSo.attackDamage = float.NegativeInfinity;
            createdSo.moveSpeed = -5f;
            createdSo.staggerDuration = 0f;
            createdSo.knockbackResistance = 2.5f;
            createdSo.enemyId = null;

            createdSo.ValidateAndClamp();

            Assert.GreaterOrEqual(createdSo.maxHealth, 1f);
            Assert.GreaterOrEqual(createdSo.maxPosture, 1f);
            Assert.GreaterOrEqual(createdSo.contactDamage, 0f);
            Assert.GreaterOrEqual(createdSo.attackDamage, 0f);
            Assert.GreaterOrEqual(createdSo.moveSpeed, 0f);
            Assert.GreaterOrEqual(createdSo.staggerDuration, 0.1f);
            Assert.AreEqual(1f, createdSo.knockbackResistance, 0.001f);
            Assert.IsNotNull(createdSo.enemyId);
        }

        [TestCase(EnemyArchetypeRole.MeleeSkirmisher)]
        [TestCase(EnemyArchetypeRole.RangedCaster)]
        [TestCase(EnemyArchetypeRole.ShieldBearer)]
        [TestCase(EnemyArchetypeRole.Bomber)]
        [TestCase(EnemyArchetypeRole.FlyingKamikaze)]
        [TestCase(EnemyArchetypeRole.HeavyBruiser)]
        [TestCase(EnemyArchetypeRole.SupportBuffer)]
        [TestCase(EnemyArchetypeRole.Summoner)]
        [TestCase(EnemyArchetypeRole.Mimic)]
        public void ArchetypeRole_AllNineRolesAreDefined(EnemyArchetypeRole role)
        {
            Assert.IsTrue(Enum.IsDefined(typeof(EnemyArchetypeRole), role));
        }

        [TestCase(EliteAffix.None)]
        [TestCase(EliteAffix.Vampiric)]
        [TestCase(EliteAffix.ShadowAegis)]
        [TestCase(EliteAffix.ToxicTrail)]
        [TestCase(EliteAffix.PhaseShift)]
        [TestCase(EliteAffix.Frenzied)]
        public void EliteAffix_AllSixAffixesAreDefined(EliteAffix affix)
        {
            Assert.IsTrue(Enum.IsDefined(typeof(EliteAffix), affix));
        }

        [TestCase(EnemyStateId.Idle)]
        [TestCase(EnemyStateId.Patrol)]
        [TestCase(EnemyStateId.Chase)]
        [TestCase(EnemyStateId.Telegraph)]
        [TestCase(EnemyStateId.Attack)]
        [TestCase(EnemyStateId.Recover)]
        [TestCase(EnemyStateId.Stagger)]
        [TestCase(EnemyStateId.Dead)]
        public void EnemyStateId_AllEightStatesAreDefined(EnemyStateId stateId)
        {
            Assert.IsTrue(Enum.IsDefined(typeof(EnemyStateId), stateId));
        }

        [Test]
        public void EnemyBase_KnockbackResistance_ScalesHorizontalVelocity()
        {
            createdSo = ScriptableObject.CreateInstance<EnemyStatsSO>();
            createdSo.maxHealth = 100f;
            createdSo.knockbackResistance = 1.0f;

            var enemy = SpawnEnemy<LesserShadow>("ResistEnemy");
            enemy.SetStatsProfile(createdSo);
            enemy.TakeDamage(10f, Vector2.right);

            Assert.AreEqual(0f, enemy.Velocity.x, 0.001f);
        }

        [Test]
        public void EnemyBase_WithoutStatsSO_UsesValidFallbackDefaults()
        {
            var enemy = SpawnEnemy<LesserShadow>("FallbackLesser");
            Assert.IsNull(enemy.StatsProfile);
            Assert.AreEqual(50f, enemy.MaxHealth, 0.001f);
            Assert.AreEqual(50f, enemy.CurrentHealth, 0.001f);
            Assert.IsNotNull(enemy.Posture);
        }

        [Test]
        public void EnemyBase_WithStatsSO_AppliesProfileValuesAndPosture()
        {
            createdSo = ScriptableObject.CreateInstance<EnemyStatsSO>();
            createdSo.maxHealth = 120f;
            createdSo.maxPosture = 90f;
            createdSo.contactDamage = 28f;
            createdSo.hasFrontalShield = true;

            var enemy = SpawnEnemy<LesserShadow>("ProfileLesser");
            enemy.SetStatsProfile(createdSo);

            Assert.AreEqual(120f, enemy.MaxHealth, 0.001f);
            Assert.AreEqual(120f, enemy.CurrentHealth, 0.001f);
            Assert.AreEqual(28f, enemy.ContactDamage, 0.001f);
            Assert.AreEqual(90f, enemy.Posture.MaxPosture, 0.001f);
            Assert.IsTrue(enemy.HasFrontalShield);
        }

        // =====================================================================
        // 2. EnemyStateMachine (10 tests)
        // =====================================================================

        [Test]
        public void StateMachine_TransitionsTrackPreviousStateAndResetElapsedTime()
        {
            var sm = new EnemyStateMachine();
            var transitions = new List<(EnemyStateId from, EnemyStateId to)>();
            sm.OnStateChanged += (f, t) => transitions.Add((f, t));

            Assert.AreEqual(EnemyStateId.Idle, sm.CurrentState);
            sm.Tick(1.5f);
            Assert.AreEqual(1.5f, sm.StateElapsedTime, 0.001f);

            Assert.IsTrue(sm.ChangeState(EnemyStateId.Patrol));
            Assert.AreEqual(0f, sm.StateElapsedTime, 0.001f);
            Assert.IsFalse(sm.ChangeState(EnemyStateId.Patrol));

            Assert.IsTrue(sm.ChangeState(EnemyStateId.Chase));
            Assert.IsTrue(sm.ChangeState(EnemyStateId.Telegraph));
            Assert.IsTrue(sm.ChangeState(EnemyStateId.Attack));
            Assert.IsTrue(sm.ChangeState(EnemyStateId.Recover));
            Assert.AreEqual(5, transitions.Count);
        }

        [Test]
        public void StateMachine_DeadBlocksAllTransitionsUntilReset()
        {
            var sm = new EnemyStateMachine();
            sm.ChangeState(EnemyStateId.Chase);
            Assert.IsTrue(sm.ChangeState(EnemyStateId.Dead));

            Assert.IsFalse(sm.ChangeState(EnemyStateId.Patrol));
            Assert.IsFalse(sm.ChangeState(EnemyStateId.Stagger));
            Assert.IsFalse(sm.ChangeState(EnemyStateId.Chase));
            Assert.AreEqual(EnemyStateId.Dead, sm.CurrentState);

            sm.ResetStateMachine(EnemyStateId.Idle);
            Assert.AreEqual(EnemyStateId.Idle, sm.CurrentState);
            Assert.IsTrue(sm.ChangeState(EnemyStateId.Patrol));
        }

        [TestCase(-1f)]
        [TestCase(0f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void StateMachine_IgnoresInvalidDeltaTime(float badDt)
        {
            var sm = new EnemyStateMachine();
            sm.Tick(badDt);
            Assert.AreEqual(0f, sm.StateElapsedTime, 0.001f);
        }

        // =====================================================================
        // 3. PostureSystem, Escudo Frontal y MemoryRend (12 tests)
        // =====================================================================

        [Test]
        public void Sentinel_FrontalHitBlocked_BackstabDealsFullDamage()
        {
            var sentinel = SpawnEnemy<ShadowSentinel>("SentinelShield");
            sentinel.SetFacingDirection(1f); // mirando a la derecha

            // Golpe frontal viene hacia la izquierda (-1)
            bool frontalLanded = sentinel.TakeHit(DamageContext.FromBasicHit(25f, Vector2.left));
            Assert.IsFalse(frontalLanded);
            Assert.AreEqual(75f, sentinel.CurrentHealth, 0.001f);

            // Golpe por la espalda viene hacia la derecha (+1)
            bool backLanded = sentinel.TakeHit(DamageContext.FromBasicHit(25f, Vector2.right));
            Assert.IsTrue(backLanded);
            Assert.AreEqual(50f, sentinel.CurrentHealth, 0.001f);
        }

        [Test]
        public void Sentinel_MemoryRend_PiercesFrontalShieldAndBreaksGuard()
        {
            var sentinel = SpawnEnemy<ShadowSentinel>("SentinelMemoryRend");
            sentinel.SetFacingDirection(1f);

            bool guardBrokenEvent = false;
            sentinel.OnGuardBroken += _ => guardBrokenEvent = true;

            bool landed = sentinel.TakeHit(new DamageContext
            {
                Damage = 30f,
                PostureDamage = 40f,
                HitDirection = Vector2.left,
                IsMemoryRend = true,
                BypassesShield = true
            });

            Assert.IsTrue(landed);
            Assert.IsTrue(guardBrokenEvent);
            Assert.IsTrue(sentinel.IsGuardBroken);
            Assert.AreEqual(45f, sentinel.CurrentHealth, 0.001f);
            Assert.AreEqual(EnemyStateId.Stagger, sentinel.StateMachine.CurrentState);
        }

        [Test]
        public void EnemyBase_AccumulatedPostureDamage_TransitionsToStaggerAndRecovers()
        {
            var enemy = SpawnEnemy<LesserShadow>("PostureEnemy");
            enemy.Posture.SetMaxPosture(100f);

            enemy.TakeHit(DamageContext.FromBasicHit(5f, Vector2.right, 60f));
            Assert.AreEqual(EnemyStateId.Patrol, enemy.StateMachine.CurrentState);

            enemy.TakeHit(DamageContext.FromBasicHit(5f, Vector2.right, 50f));
            Assert.AreEqual(EnemyStateId.Stagger, enemy.StateMachine.CurrentState);
            Assert.IsTrue(enemy.IsGuardBroken);

            enemy.Posture.TickRecovery(enemy.Posture.StaggerDuration + 0.1f);
            Assert.IsFalse(enemy.Posture.IsStaggered);
            Assert.AreEqual(EnemyStateId.Chase, enemy.StateMachine.CurrentState);
        }

        [Test]
        public void EnemyBase_OnDamagedAndOnDiedEventsFireProperly()
        {
            var enemy = SpawnEnemy<LesserShadow>("EventEnemy");
            float dmgReported = 0f;
            bool diedReported = false;
            enemy.OnDamaged += (_, d) => dmgReported += d;
            enemy.OnDied += _ => diedReported = true;

            enemy.TakeDamage(20f, Vector2.right);
            Assert.AreEqual(20f, dmgReported, 0.001f);
            Assert.IsFalse(diedReported);

            enemy.TakeDamage(100f, Vector2.right);
            Assert.IsTrue(diedReported);
            Assert.AreEqual(EnemyStateId.Dead, enemy.StateMachine.CurrentState);
        }

        // =====================================================================
        // 4. EliteModifier & EliteAffix (14 tests)
        // =====================================================================

        [Test]
        public void Elite_ApplyElite_ScalesStatsIdempotently()
        {
            var enemy = SpawnEnemy<LesserShadow>("EliteLesser");
            var elite = enemy.gameObject.AddComponent<EliteModifier>();
            InvokeAwake(elite);

            bool activatedFired = false;
            elite.OnEliteActivated += _ => activatedFired = true;

            elite.ApplyElite(EliteAffix.Frenzied, EliteAffix.Vampiric, 1.6f, 1.5f, 1.25f);
            Assert.IsTrue(activatedFired);
            Assert.IsTrue(elite.IsElite);
            Assert.AreEqual(80f, enemy.MaxHealth, 0.001f);
            Assert.AreEqual(18.75f, enemy.ContactDamage, 0.001f);
            Assert.AreEqual(150f, enemy.Posture.MaxPosture, 0.001f);

            // Segunda llamada no debe multiplicar exponencialmente
            elite.ApplyElite(EliteAffix.Frenzied, EliteAffix.Vampiric, 1.6f, 1.5f, 1.25f);
            Assert.AreEqual(80f, enemy.MaxHealth, 0.001f);
        }

        [Test]
        public void Elite_Frenzied_IncreasesSpeedAndReducesCooldown()
        {
            var enemy = SpawnEnemy<LesserShadow>("FrenziedEnemy");
            var elite = enemy.gameObject.AddComponent<EliteModifier>();
            InvokeAwake(elite);

            Assert.AreEqual(1f, elite.SpeedMultiplier, 0.001f);
            Assert.AreEqual(1f, elite.CooldownMultiplier, 0.001f);

            elite.ApplyElite(EliteAffix.Frenzied);
            Assert.AreEqual(1.25f, elite.SpeedMultiplier, 0.001f);
            Assert.AreEqual(0.80f, elite.CooldownMultiplier, 0.001f);
        }

        [Test]
        public void Elite_Vampiric_HealsOnHitWithoutExceedingMaxHealth()
        {
            var enemy = SpawnEnemy<LesserShadow>("VampiricEnemy");
            var elite = enemy.gameObject.AddComponent<EliteModifier>();
            InvokeAwake(elite);
            elite.ApplyElite(EliteAffix.Vampiric);

            enemy.TakeDamage(30f, Vector2.right);
            float afterDmg = enemy.CurrentHealth;

            float healedAmount = 0f;
            elite.OnVampiricHeal += (_, h) => healedAmount = h;
            elite.OnEliteHitPlayer(20f);

            Assert.Greater(healedAmount, 0f);
            Assert.Greater(enemy.CurrentHealth, afterDmg);
            Assert.LessOrEqual(enemy.CurrentHealth, enemy.MaxHealth);

            // Curar estando lleno no excede maxHealth
            enemy.Heal(999f);
            Assert.AreEqual(enemy.MaxHealth, enemy.CurrentHealth, 0.001f);
        }

        [Test]
        public void Elite_ShadowAegis_MitigatesDamageUntilBroken()
        {
            var enemy = SpawnEnemy<LesserShadow>("AegisEnemy");
            var elite = enemy.gameObject.AddComponent<EliteModifier>();
            InvokeAwake(elite);
            elite.ApplyElite(EliteAffix.ShadowAegis);

            Assert.IsTrue(elite.HasShadowAegisActive);
            float before = enemy.CurrentHealth;
            enemy.TakeHit(DamageContext.FromBasicHit(20f, Vector2.right, 10f));
            float dealtWithAegis = before - enemy.CurrentHealth;
            Assert.AreEqual(20f * EliteModifier.ShadowAegisMitigation, dealtWithAegis, 0.001f);
            Assert.IsTrue(elite.HasShadowAegisActive);

            // Romper con golpe de postura alta / MemoryRend
            bool brokenEvent = false;
            elite.OnShadowAegisBroken += _ => brokenEvent = true;
            enemy.TakeHit(new DamageContext { Damage = 20f, PostureDamage = 45f, HitDirection = Vector2.right, IsMemoryRend = true });
            Assert.IsTrue(brokenEvent);
            Assert.IsFalse(elite.HasShadowAegisActive);
        }

        [Test]
        public void Elite_ToxicTrail_PulsesDeterministicallyAndDamagesNearbyPlayer()
        {
            var enemy = SpawnEnemy<LesserShadow>("ToxicEnemy");
            var elite = enemy.gameObject.AddComponent<EliteModifier>();
            InvokeAwake(elite);
            elite.ApplyElite(EliteAffix.ToxicTrail);

            var playerGo = Track(new GameObject("PlayerTarget"));
            playerGo.tag = "Player";
            playerGo.transform.position = new Vector3(1.0f, 0f, 0f);
            var stats = playerGo.AddComponent<PlayerStats>();
            stats.InitializeFullStats();

            int pulses = 0;
            elite.OnToxicPulse += (_, __) => pulses++;

            elite.TickEliteAffixes(1.0f, playerGo.transform);
            Assert.AreEqual(0, pulses);

            elite.TickEliteAffixes(1.1f, playerGo.transform);
            Assert.AreEqual(1, pulses);
            Assert.Less(stats.CurrentHealth, 100f);
        }

        [Test]
        public void Elite_PhaseShift_TeleportsNearDistantPlayerAndRespectsCooldown()
        {
            var enemy = SpawnEnemy<LesserShadow>("PhaseEnemy");
            enemy.transform.position = Vector3.zero;
            var elite = enemy.gameObject.AddComponent<EliteModifier>();
            InvokeAwake(elite);
            elite.ApplyElite(EliteAffix.PhaseShift);

            var playerGo = Track(new GameObject("DistantPlayer"));
            playerGo.transform.position = new Vector3(10f, 0f, 0f);

            int shifts = 0;
            elite.OnPhaseShifted += (_, __) => shifts++;

            elite.TickEliteAffixes(0.1f, playerGo.transform);
            Assert.AreEqual(1, shifts);
            Assert.Less(Vector2.Distance(enemy.transform.position, playerGo.transform.position), 3f);
            Assert.Greater(elite.PhaseShiftCooldownRemaining, 0f);

            // No vuelve a teletransportarse durante cooldown
            playerGo.transform.position = new Vector3(25f, 0f, 0f);
            elite.TickEliteAffixes(1.0f, playerGo.transform);
            Assert.AreEqual(1, shifts);
        }

        // =====================================================================
        // 5. No regresión de LesserShadow, Corruptor y ShadowSentinel (5 tests)
        // =====================================================================

        [Test]
        public void Migration_Corruptor_PreservesZeroGravityAndEliteCompatibility()
        {
            var corruptor = SpawnEnemy<Corruptor>("MigratedCorruptor");
            corruptor.EnsureInitialized();
            var rb = corruptor.GetComponent<Rigidbody2D>();
            Assert.AreEqual(0f, rb.gravityScale, 0.001f);

            var elite = corruptor.gameObject.AddComponent<EliteModifier>();
            InvokeAwake(elite);
            elite.ApplyElite(EliteAffix.Frenzied);
            Assert.AreEqual(80f, corruptor.MaxHealth, 0.001f);
        }

        [Test]
        public void Migration_ShadowSentinel_Preserves75HpAnd20Damage()
        {
            var sentinel = SpawnEnemy<ShadowSentinel>("MigratedSentinel");
            Assert.AreEqual(75f, sentinel.MaxHealth, 0.001f);
            Assert.AreEqual(20f, sentinel.ContactDamage, 0.001f);
            Assert.IsTrue(sentinel.HasFrontalShield);
        }

        [Test]
        public void Migration_LesserShadow_AcceptsStatsSOAndPreservesPatrolState()
        {
            createdSo = ScriptableObject.CreateInstance<EnemyStatsSO>();
            createdSo.maxHealth = 85f;
            createdSo.moveSpeed = 6f;
            createdSo.detectionRange = 9f;

            var lesser = SpawnEnemy<LesserShadow>("SO_Lesser");
            lesser.SetStatsProfile(createdSo);
            Assert.AreEqual(85f, lesser.MaxHealth, 0.001f);
            Assert.AreEqual(EnemyStateId.Patrol, lesser.StateMachine.CurrentState);
        }

        [Test]
        public void Elite_ResetElite_ClearsAffixesAndAegis()
        {
            var enemy = SpawnEnemy<LesserShadow>("ResetEliteEnemy");
            var elite = enemy.gameObject.AddComponent<EliteModifier>();
            InvokeAwake(elite);
            elite.ApplyElite(EliteAffix.ShadowAegis, EliteAffix.Frenzied);
            Assert.IsTrue(elite.IsElite);
            Assert.IsTrue(elite.HasShadowAegisActive);

            elite.ResetElite();
            Assert.IsFalse(elite.IsElite);
            Assert.IsFalse(elite.HasShadowAegisActive);
            Assert.AreEqual(EliteAffix.None, elite.PrimaryAffix);
            Assert.AreEqual(1f, elite.SpeedMultiplier, 0.001f);
        }
    }
}
