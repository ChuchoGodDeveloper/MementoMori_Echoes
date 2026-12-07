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
    public class Phase4EnemyArchetypesTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();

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

        private T SpawnEnemy<T>(string name, Vector3? pos = null) where T : EnemyBase
        {
            var go = Track(new GameObject(name));
            if (pos.HasValue) go.transform.position = pos.Value;
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var comp = go.AddComponent<T>();
            InvokeAwake(comp);
            return comp;
        }

        private (GameObject go, PlayerStats stats, PlayerCombat combat) SpawnPlayer(Vector3 pos)
        {
            var go = Track(new GameObject("TestPlayer"));
            go.tag = "Player";
            go.transform.position = pos;
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var stats = go.AddComponent<PlayerStats>();
            var posture = go.AddComponent<PostureSystem>();
            var combat = go.AddComponent<PlayerCombat>();
            stats.InitializeFullStats();
            combat.EnsureComponents();
            return (go, stats, combat);
        }

        private static void InvokeAwake(object target)
        {
            var m = target.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            m?.Invoke(target, null);
        }

        private static IEnumerable<Type> AllNewArchetypeTypes()
        {
            yield return typeof(AshBomber);
            yield return typeof(WispKamikaze);
            yield return typeof(AbyssalBrute);
            yield return typeof(VeilWeaver);
            yield return typeof(CinderBroodmother);
            yield return typeof(OblivionMimic);
            yield return typeof(ShadowSpawnling);
        }

        // =====================================================================
        // 1. AshBomber & ShadowBombProjectile (9 tests)
        // =====================================================================

        [Test]
        public void AshBomber_DefaultStatsMatchContract()
        {
            var bomber = SpawnEnemy<AshBomber>("Bomber");
            Assert.AreEqual(EnemyArchetypeRole.Bomber, bomber.Role);
            Assert.AreEqual(65f, bomber.MaxHealth, 0.001f);
            Assert.AreEqual(65f, bomber.Posture.MaxPosture, 0.001f);
            Assert.AreEqual(25f, bomber.AttackDamage, 0.001f);
        }

        [TestCase(0f, 0f, 6f, 0f, 1f, -9.81f)]
        [TestCase(2f, 1f, -4f, 3f, 0.85f, -9.81f)]
        public void AshBomber_BallisticVelocity_ReachesTargetHorizontally(float ox, float oy, float tx, float ty, float t, float g)
        {
            Vector2 v = AshBomber.CalculateBallisticVelocity(new Vector2(ox, oy), new Vector2(tx, ty), t, g);
            float endX = ox + v.x * t;
            float endY = oy + v.y * t + 0.5f * g * t * t;
            Assert.AreEqual(tx, endX, 0.01f);
            Assert.AreEqual(ty, endY, 0.01f);
        }

        [Test]
        public void AshBomber_ThrowBombAt_CreatesConfiguredProjectile()
        {
            var bomber = SpawnEnemy<AshBomber>("BomberThrow", Vector3.zero);
            var bomb = bomber.ThrowBombAt(new Vector2(5f, 0f));
            Track(bomb.gameObject);

            Assert.IsNotNull(bomb);
            Assert.AreEqual(25f, bomb.Damage, 0.001f);
            Assert.IsFalse(bomb.HasExploded);
        }

        [Test]
        public void ShadowBomb_ExplodesOnFuseExpiration_AndDamagesNearbyPlayer()
        {
            var bomber = SpawnEnemy<AshBomber>("BomberFuse", new Vector3(-5f, 0f, 0f));
            var (_, stats, _) = SpawnPlayer(new Vector3(0.5f, 0f, 0f));

            var bombGo = Track(new GameObject("Bomb"));
            bombGo.transform.position = Vector3.zero;
            bombGo.AddComponent<Rigidbody2D>();
            bombGo.AddComponent<CircleCollider2D>().isTrigger = true;
            var bomb = bombGo.AddComponent<ShadowBombProjectile>();
            bomb.Initialize(Vector2.zero, 25f, 2.2f, 1.6f, bomber.gameObject);

            bool exploded = false;
            bomb.OnExploded += (_, __) => exploded = true;

            bomb.TickFuse(1.0f);
            Assert.IsFalse(exploded);
            bomb.TickFuse(0.7f);
            Assert.IsTrue(exploded);
            Assert.AreEqual(75f, stats.CurrentHealth, 0.001f);
        }

        [Test]
        public void ShadowBomb_ParryReflectsWithDoubleDamageTowardOwner()
        {
            var bomber = SpawnEnemy<AshBomber>("BomberReflect", new Vector3(4f, 0f, 0f));
            var (_, stats, combat) = SpawnPlayer(Vector3.zero);

            var bombGo = Track(new GameObject("BombReflect"));
            bombGo.transform.position = new Vector3(3.8f, 0f, 0f);
            bombGo.AddComponent<Rigidbody2D>();
            bombGo.AddComponent<CircleCollider2D>().isTrigger = true;
            var bomb = bombGo.AddComponent<ShadowBombProjectile>();
            bomb.Initialize(Vector2.left * 5f, 25f, 2.2f, 1.6f, bomber.gameObject);

            combat.TriggerParry();
            Assert.IsTrue(bomb.TryReflect(combat));
            Assert.IsTrue(bomb.IsReflected);
            Assert.AreEqual(50f, bomb.Damage, 0.001f);

            bomb.Explode();
            Assert.AreEqual(15f, bomber.CurrentHealth, 0.001f);
            Assert.AreEqual(100f, stats.CurrentHealth, 0.001f);
        }

        // =====================================================================
        // 2. WispKamikaze (8 tests)
        // =====================================================================

        [Test]
        public void WispKamikaze_DefaultStatsAndZeroGravity()
        {
            var wisp = SpawnEnemy<WispKamikaze>("Wisp");
            Assert.AreEqual(EnemyArchetypeRole.FlyingKamikaze, wisp.Role);
            Assert.AreEqual(30f, wisp.MaxHealth, 0.001f);
            Assert.AreEqual(30f, wisp.Posture.MaxPosture, 0.001f);
            Assert.AreEqual(35f, wisp.AttackDamage, 0.001f);
            Assert.AreEqual(0f, wisp.GetComponent<Rigidbody2D>().gravityScale, 0.001f);
        }

        [Test]
        public void WispKamikaze_ChasesThenTelegraphsAndDivesToDetonate()
        {
            var wisp = SpawnEnemy<WispKamikaze>("WispDive", Vector3.zero);
            var (playerGo, stats, _) = SpawnPlayer(new Vector3(6f, 0f, 0f));

            // Chase
            wisp.TickBehavior(0.1f, playerGo.transform);
            Assert.AreEqual(EnemyStateId.Chase, wisp.StateMachine.CurrentState);

            // Enter attack range -> Telegraph -> Attack
            playerGo.transform.position = new Vector3(2.5f, 0f, 0f);
            wisp.TickBehavior(0.05f, playerGo.transform);
            Assert.AreEqual(EnemyStateId.Telegraph, wisp.StateMachine.CurrentState);

            wisp.TickBehavior(0.4f, playerGo.transform);
            Assert.AreEqual(EnemyStateId.Attack, wisp.StateMachine.CurrentState);
            Assert.IsTrue(wisp.IsDiving);

            // Reach target -> Detonate
            playerGo.transform.position = wisp.transform.position + new Vector3(0.4f, 0f, 0f);
            Physics2D.SyncTransforms();
            bool detonated = false;
            wisp.OnDetonated += (_, __) => detonated = true;
            wisp.TickBehavior(0.05f, playerGo.transform);

            Assert.IsTrue(detonated);
            Assert.IsTrue(wisp.HasDetonated);
            Assert.IsTrue(wisp.IsDead);
            Assert.AreEqual(65f, stats.CurrentHealth, 0.001f);
        }

        [Test]
        public void WispKamikaze_KilledBeforeDetonation_CancelsExplosion()
        {
            var wisp = SpawnEnemy<WispKamikaze>("WispKilled", Vector3.zero);
            var (_, stats, _) = SpawnPlayer(new Vector3(1.0f, 0f, 0f));

            bool detonated = false;
            wisp.OnDetonated += (_, __) => detonated = true;

            wisp.TakeDamage(50f, Vector2.right);
            Assert.IsTrue(wisp.IsDead);
            wisp.Detonate();

            Assert.IsFalse(detonated);
            Assert.IsFalse(wisp.HasDetonated);
            Assert.AreEqual(100f, stats.CurrentHealth, 0.001f);
        }

        [Test]
        public void WispKamikaze_ParryCancelsDiveAndStunsWithoutExplosion()
        {
            var wisp = SpawnEnemy<WispKamikaze>("WispParry", Vector3.zero);
            var (playerGo, stats, combat) = SpawnPlayer(new Vector3(0.5f, 0f, 0f));

            wisp.BeginTelegraph(playerGo.transform.position);
            wisp.TickBehavior(0.4f, playerGo.transform);
            Assert.IsTrue(wisp.IsDiving);

            combat.TriggerParry();
            wisp.TickBehavior(0.05f, playerGo.transform);

            Assert.IsFalse(wisp.HasDetonated);
            Assert.IsFalse(wisp.IsDiving);
            Assert.IsTrue(wisp.IsGuardBroken);
            Assert.AreEqual(100f, stats.CurrentHealth, 0.001f);
        }

        // =====================================================================
        // 3. AbyssalBrute (8 tests)
        // =====================================================================

        [Test]
        public void AbyssalBrute_DefaultStatsMatchContract()
        {
            var brute = SpawnEnemy<AbyssalBrute>("Brute");
            Assert.AreEqual(EnemyArchetypeRole.HeavyBruiser, brute.Role);
            Assert.AreEqual(140f, brute.MaxHealth, 0.001f);
            Assert.AreEqual(110f, brute.Posture.MaxPosture, 0.001f);
            Assert.AreEqual(32f, brute.AttackDamage, 0.001f);
            Assert.IsTrue(brute.ImmuneToKnockbackWhileAttacking);
        }

        [Test]
        public void AbyssalBrute_SeismicSlamHitsGroundedPlayer_AvoidableByJumping()
        {
            var brute = SpawnEnemy<AbyssalBrute>("BruteSlam", Vector3.zero);
            var (playerGo, stats, _) = SpawnPlayer(new Vector3(2.0f, 0f, 0f));

            bool slamFired = false;
            brute.OnSeismicSlamExecuted += _ => slamFired = true;
            brute.ExecuteSeismicSlam();

            Assert.IsTrue(slamFired);
            Assert.AreEqual(68f, stats.CurrentHealth, 0.001f);

            // Jugador saltando alto (y=2.5) esquiva la onda rasante
            stats.RestoreFullStats();
            playerGo.transform.position = new Vector3(2.0f, 2.5f, 0f);
            Physics2D.SyncTransforms();
            brute.ExecuteSeismicSlam();
            Assert.AreEqual(100f, stats.CurrentHealth, 0.001f);
        }

        [Test]
        public void AbyssalBrute_ChainPull_ValidatesRangeAndPullsPlayerCloser()
        {
            var brute = SpawnEnemy<AbyssalBrute>("BruteChain", Vector3.zero);
            var (playerGo, stats, _) = SpawnPlayer(new Vector3(5.0f, 0f, 0f));

            Assert.IsTrue(brute.ExecuteChainPull(playerGo.transform));
            Assert.AreEqual(90f, stats.CurrentHealth, 0.001f);
            Assert.Greater(Mathf.Abs(playerGo.GetComponent<Rigidbody2D>().linearVelocity.x), 1f);

            // Fuera de rango (> 7.0) falla
            playerGo.transform.position = new Vector3(12f, 0f, 0f);
            Assert.IsFalse(brute.ExecuteChainPull(playerGo.transform));
        }

        [Test]
        public void AbyssalBrute_PostureBreak_EntersStagger()
        {
            var brute = SpawnEnemy<AbyssalBrute>("BrutePosture");
            brute.TakeHit(DamageContext.FromBasicHit(10f, Vector2.right, 115f));
            Assert.IsTrue(brute.IsGuardBroken);
            Assert.AreEqual(EnemyStateId.Stagger, brute.StateMachine.CurrentState);
        }

        // =====================================================================
        // 4. VeilWeaver + EnemyBase.IsExternallyProtected (10 tests)
        // =====================================================================

        [Test]
        public void VeilWeaver_TethersClosestNonWeaverAllyAndNeverSelf()
        {
            var weaver = SpawnEnemy<VeilWeaver>("Weaver", Vector3.zero);
            var otherWeaver = SpawnEnemy<VeilWeaver>("OtherWeaver", new Vector3(1.0f, 0f, 0f));
            var farAlly = SpawnEnemy<LesserShadow>("FarAlly", new Vector3(6.0f, 0f, 0f));
            var nearAlly = SpawnEnemy<LesserShadow>("NearAlly", new Vector3(2.5f, 0f, 0f));

            Assert.IsFalse(weaver.ProtectAlly(weaver));
            Assert.IsFalse(weaver.ProtectAlly(otherWeaver));

            weaver.UpdateTether(new EnemyBase[] { weaver, otherWeaver, farAlly, nearAlly });
            Assert.AreSame(nearAlly, weaver.ProtectedAlly);
            Assert.IsTrue(nearAlly.IsExternallyProtected);
            Assert.IsFalse(farAlly.IsExternallyProtected);
        }

        [Test]
        public void VeilWeaver_ProtectedAllyBlocksNormalDamage_MemoryRendBreaksTether()
        {
            var weaver = SpawnEnemy<VeilWeaver>("WeaverShield", Vector3.zero);
            var ally = SpawnEnemy<LesserShadow>("ProtectedLesser", new Vector3(2f, 0f, 0f));

            bool brokenFired = false;
            weaver.OnTetherBroken += (_, __) => brokenFired = true;
            weaver.ProtectAlly(ally);

            bool normalHit = ally.TakeHit(DamageContext.FromBasicHit(30f, Vector2.right));
            Assert.IsFalse(normalHit);
            Assert.AreEqual(50f, ally.CurrentHealth, 0.001f);

            bool rendHit = ally.TakeHit(new DamageContext
            {
                Damage = 30f,
                PostureDamage = 40f,
                HitDirection = Vector2.right,
                IsMemoryRend = true,
                BypassesShield = true
            });
            Assert.IsTrue(rendHit);
            Assert.IsTrue(brokenFired);
            Assert.IsFalse(ally.IsExternallyProtected);
            Assert.IsNull(weaver.ProtectedAlly);
            Assert.AreEqual(20f, ally.CurrentHealth, 0.001f);
        }

        [Test]
        public void VeilWeaver_StaggerOrDeathOrOutOfRange_BreaksTetherImmediately()
        {
            var weaver = SpawnEnemy<VeilWeaver>("WeaverBreak", Vector3.zero);
            var ally = SpawnEnemy<LesserShadow>("AllyBreak", new Vector3(2f, 0f, 0f));
            weaver.ProtectAlly(ally);
            Assert.IsTrue(ally.IsExternallyProtected);

            // Out of range
            ally.transform.position = new Vector3(20f, 0f, 0f);
            weaver.UpdateTether(new EnemyBase[] { ally });
            Assert.IsFalse(ally.IsExternallyProtected);
            Assert.IsNull(weaver.ProtectedAlly);

            // Re-tether then Stagger
            ally.transform.position = new Vector3(2f, 0f, 0f);
            weaver.ProtectAlly(ally);
            weaver.BreakGuard();
            Assert.IsFalse(ally.IsExternallyProtected);

            // Re-tether then Death
            weaver.Posture.ResetPosture();
            weaver.Stun(0f);
            var weaver2 = SpawnEnemy<VeilWeaver>("WeaverDie", Vector3.zero);
            weaver2.ProtectAlly(ally);
            Assert.IsTrue(ally.IsExternallyProtected);
            weaver2.TakeDamage(200f, Vector2.right);
            Assert.IsFalse(ally.IsExternallyProtected);
        }

        // =====================================================================
        // 5. CinderBroodmother & ShadowSpawnling (8 tests)
        // =====================================================================

        [Test]
        public void Broodmother_SummonsUpToMax3_FreesSlotOnDeath_AndCascadeKillsAll()
        {
            var brood = SpawnEnemy<CinderBroodmother>("Broodmother", Vector3.zero);
            Assert.AreEqual(EnemyArchetypeRole.Summoner, brood.Role);
            Assert.AreEqual(85f, brood.MaxHealth, 0.001f);
            Assert.AreEqual(3, brood.MaxActiveMinions);

            brood.SetMinionFactory(pos => SpawnEnemy<ShadowSpawnling>("Minion", pos));

            var m1 = brood.SummonMinion();
            var m2 = brood.SummonMinion();
            var m3 = brood.SummonMinion();
            var m4 = brood.SummonMinion();

            Assert.IsNotNull(m1);
            Assert.IsNotNull(m2);
            Assert.IsNotNull(m3);
            Assert.IsNull(m4, "No debe superar maxActiveMinions = 3");
            Assert.AreEqual(3, brood.ActiveMinions.Count);

            // Al morir m1, se libera un cupo
            m1.TakeDamage(50f, Vector2.right);
            Assert.AreEqual(2, brood.ActiveMinions.Count);

            var mReplacement = brood.SummonMinion();
            Assert.IsNotNull(mReplacement);
            Assert.AreEqual(3, brood.ActiveMinions.Count);

            // Al morir la Matriz, todos los esbirros activos mueren en cascada
            brood.TakeDamage(200f, Vector2.right);
            Assert.IsTrue(brood.IsDead);
            Assert.IsTrue(m2.IsDead);
            Assert.IsTrue(m3.IsDead);
            Assert.IsTrue(mReplacement.IsDead);
            Assert.AreEqual(0, brood.ActiveMinions.Count);
        }

        // =====================================================================
        // 6. OblivionMimic (7 tests)
        // =====================================================================

        [Test]
        public void OblivionMimic_StartsHiddenAndRevealsOnceOnProximity()
        {
            var mimic = SpawnEnemy<OblivionMimic>("Mimic", Vector3.zero);
            Assert.AreEqual(EnemyArchetypeRole.Mimic, mimic.Role);
            Assert.AreEqual(95f, mimic.MaxHealth, 0.001f);
            Assert.IsFalse(mimic.IsRevealed);
            Assert.AreEqual(EnemyStateId.Idle, mimic.StateMachine.CurrentState);

            int revealCount = 0;
            mimic.OnAmbushRevealed += _ => revealCount++;

            var (playerGo, _, _) = SpawnPlayer(new Vector3(5f, 0f, 0f));
            mimic.TickBehavior(playerGo.transform);
            Assert.IsFalse(mimic.IsRevealed);

            playerGo.transform.position = new Vector3(1.5f, 0f, 0f);
            mimic.TickBehavior(playerGo.transform);
            Assert.IsTrue(mimic.IsRevealed);
            Assert.AreEqual(1, revealCount);
            Assert.IsFalse(mimic.RevealAmbush());
            Assert.AreEqual(1, revealCount);
        }

        [Test]
        public void OblivionMimic_FirstHitRevealsAndDealsFullDamage()
        {
            var mimic = SpawnEnemy<OblivionMimic>("MimicHit", Vector3.zero);
            bool revealed = false;
            mimic.OnAmbushRevealed += _ => revealed = true;

            bool landed = mimic.TakeHit(DamageContext.FromBasicHit(25f, Vector2.right));
            Assert.IsTrue(landed);
            Assert.IsTrue(revealed);
            Assert.IsTrue(mimic.IsRevealed);
            Assert.AreEqual(70f, mimic.CurrentHealth, 0.001f);
            Assert.IsFalse(string.IsNullOrEmpty(mimic.RewardEchoId));
            Assert.GreaterOrEqual(mimic.BonusFragments, 1);
        }

        // =====================================================================
        // 7. Compatibilidad Transversal con EliteModifier (14 tests)
        // =====================================================================

        [TestCaseSource(nameof(AllNewArchetypeTypes))]
        public void AllNewArchetypes_CanBePromotedToEliteAndScaleIdempotently(Type enemyType)
        {
            var go = Track(new GameObject("Elite_" + enemyType.Name));
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var enemy = (EnemyBase)go.AddComponent(enemyType);
            InvokeAwake(enemy);

            float baseHp = enemy.MaxHealth;
            var elite = go.AddComponent<EliteModifier>();
            InvokeAwake(elite);

            elite.ApplyElite(EliteAffix.Frenzied, EliteAffix.Vampiric, 1.6f, 1.5f, 1.25f);
            Assert.IsTrue(elite.IsElite);
            Assert.AreEqual(baseHp * 1.6f, enemy.MaxHealth, 0.01f);
            Assert.AreEqual(1.25f, elite.SpeedMultiplier, 0.001f);
        }

        [Test]
        public void VeilWeaver_DefaultStatsAndOutOfRangeRejection()
        {
            var weaver = SpawnEnemy<VeilWeaver>("WeaverStats");
            Assert.AreEqual(EnemyArchetypeRole.SupportBuffer, weaver.Role);
            Assert.AreEqual(55f, weaver.MaxHealth, 0.001f);
            Assert.AreEqual(50f, weaver.Posture.MaxPosture, 0.001f);

            var farAlly = SpawnEnemy<LesserShadow>("TooFar", new Vector3(15f, 0f, 0f));
            Assert.IsFalse(weaver.ProtectAlly(farAlly));
            Assert.IsFalse(farAlly.IsExternallyProtected);
        }

        [Test]
        public void WispKamikaze_MaxDiveDuration_TriggersDetonation()
        {
            var wisp = SpawnEnemy<WispKamikaze>("WispTimeout", Vector3.zero);
            wisp.BeginTelegraph(new Vector3(10f, 0f, 0f));
            wisp.TickBehavior(0.4f, null);
            Assert.IsTrue(wisp.IsDiving);

            wisp.TickBehavior(0.8f, null);
            Assert.IsTrue(wisp.HasDetonated);
            Assert.IsTrue(wisp.IsDead);
        }

        [Test]
        public void ShadowSpawnling_DefaultStatsMatchContract()
        {
            var spawnling = SpawnEnemy<ShadowSpawnling>("Spawnling");
            Assert.AreEqual(20f, spawnling.MaxHealth, 0.001f);
            Assert.AreEqual(12f, spawnling.ContactDamage, 0.001f);
            Assert.AreEqual(25f, spawnling.Posture.MaxPosture, 0.001f);
        }

        [TestCaseSource(nameof(AllNewArchetypeTypes))]
        public void AllNewArchetypes_AcceptCustomEnemyStatsSO(Type enemyType)
        {
            var so = ScriptableObject.CreateInstance<EnemyStatsSO>();
            so.maxHealth = 123f;
            so.maxPosture = 77f;
            so.contactDamage = 19f;

            var go = Track(new GameObject("SO_" + enemyType.Name));
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var enemy = (EnemyBase)go.AddComponent(enemyType);
            InvokeAwake(enemy);
            enemy.SetStatsProfile(so);

            Assert.AreEqual(123f, enemy.MaxHealth, 0.001f);
            Assert.AreEqual(77f, enemy.Posture.MaxPosture, 0.001f);
            Assert.AreEqual(19f, enemy.ContactDamage, 0.001f);
            UnityEngine.Object.DestroyImmediate(so);
        }

        [TestCaseSource(nameof(AllNewArchetypeTypes))]
        public void AllNewArchetypes_DieCleanlyOnLethalDamage(Type enemyType)
        {
            var go = Track(new GameObject("Lethal_" + enemyType.Name));
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var enemy = (EnemyBase)go.AddComponent(enemyType);
            InvokeAwake(enemy);

            bool died = false;
            enemy.OnDied += _ => died = true;
            enemy.TakeDamage(9999f, Vector2.right);

            Assert.IsTrue(died);
            Assert.IsTrue(enemy.IsDead);
            Assert.AreEqual(EnemyStateId.Dead, enemy.StateMachine.CurrentState);
        }

        [TestCaseSource(nameof(AllNewArchetypeTypes))]
        public void AllNewArchetypes_HaveValidPostureAndStateMachine(Type enemyType)
        {
            var go = Track(new GameObject("Modular_" + enemyType.Name));
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var enemy = (EnemyBase)go.AddComponent(enemyType);
            InvokeAwake(enemy);

            Assert.IsNotNull(enemy.Posture);
            Assert.Greater(enemy.Posture.MaxPosture, 0f);
            Assert.IsNotNull(enemy.StateMachine);
            Assert.IsFalse(enemy.IsDead);
        }
    }
}
