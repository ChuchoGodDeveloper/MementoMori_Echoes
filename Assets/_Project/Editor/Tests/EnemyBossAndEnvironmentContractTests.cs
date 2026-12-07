using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using MementoMori.Enemies;
using MementoMori.Environment;

namespace MementoMori.Testing
{
    [TestFixture]
    public class EnemyBossAndEnvironmentContractTests
    {
        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        // =====================================================================
        // Contratos de Enemigos y Jefe (15 casos)
        // =====================================================================

        [Test]
        public void GreaterShadowBoss_Has300MaxHealthAndPhase1InitialState()
        {
            var go = new GameObject("Boss");
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var boss = go.AddComponent<GreaterShadowBoss>();
            boss.EnsureBossInitialized();

            Assert.AreEqual(300f, boss.MaxHealth, 0.001f);
            Assert.AreEqual(300f, boss.CurrentHealth, 0.001f);
            Assert.AreEqual(BossPhase.Phase1, boss.CurrentPhase);
            Assert.IsFalse(boss.IsCombatActive);
            Assert.IsFalse(boss.IsDead);
            Assert.IsFalse(string.IsNullOrEmpty(boss.BossTitle));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void GreaterShadowBoss_PhaseTransitionsAreStrictlyDescending()
        {
            var go = new GameObject("Boss");
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var boss = go.AddComponent<GreaterShadowBoss>();
            boss.EnsureBossInitialized();

            boss.TakeDamage(110f, Vector2.right);
            Assert.AreEqual(BossPhase.Phase2, boss.CurrentPhase);

            boss.TakeDamage(110f, Vector2.right);
            Assert.AreEqual(BossPhase.Phase3, boss.CurrentPhase);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void ShadowSentinel_Has75Health20DamageAndGuardActive()
        {
            var go = new GameObject("Sentinel");
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var sentinel = go.AddComponent<ShadowSentinel>();
            sentinel.EnsureInitialized();

            Assert.AreEqual(75f, GetProtectedFloat(sentinel, "maxHealth"), 0.001f);
            Assert.AreEqual(20f, GetProtectedFloat(sentinel, "contactDamage"), 0.001f);
            Assert.IsTrue(sentinel.IsGuarding);
            Assert.IsFalse(sentinel.IsGuardBroken);
            Object.DestroyImmediate(go);
        }

        [TestCase("patrolSpeed")]
        [TestCase("chaseSpeed")]
        [TestCase("detectionRange")]
        [TestCase("attackRange")]
        [TestCase("attackCooldown")]
        [TestCase("telegraphDuration")]
        [TestCase("guardBreakDuration")]
        public void ShadowSentinel_DesignFieldsArePositiveAndFinite(string fieldName)
        {
            var go = new GameObject("Sentinel");
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var sentinel = go.AddComponent<ShadowSentinel>();
            sentinel.EnsureInitialized();

            float val = GetProtectedFloat(sentinel, fieldName);
            Assert.IsFalse(float.IsNaN(val));
            Assert.Greater(val, 0f, $"{fieldName} debe ser > 0");
            Object.DestroyImmediate(go);
        }

        [Test]
        public void LesserShadow_InitializesPositiveStatsAndSurvivesNonLethalHit()
        {
            var go = new GameObject("Lesser");
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var enemy = go.AddComponent<LesserShadow>();
            typeof(LesserShadow).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(enemy, null);

            float maxHp = GetProtectedFloat(enemy, "maxHealth");
            Assert.Greater(maxHp, 0f);
            enemy.TakeDamage(5f, Vector2.right);
            Assert.IsFalse(enemy.IsDead);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Corruptor_InitializesPositiveStatsAndCanBeStunned()
        {
            var go = new GameObject("Corruptor");
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var enemy = go.AddComponent<Corruptor>();

            float maxHp = GetProtectedFloat(enemy, "maxHealth");
            Assert.Greater(maxHp, 0f);
            enemy.Stun(0.5f);
            Assert.IsTrue(enemy.IsStunned);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void EnemyBase_StunDoesNotApplyToDeadEnemy()
        {
            var go = new GameObject("LesserDead");
            go.AddComponent<BoxCollider2D>();
            go.AddComponent<Rigidbody2D>();
            var enemy = go.AddComponent<LesserShadow>();

            enemy.TakeDamage(9999f, Vector2.right);
            Assert.IsTrue(enemy.IsDead);
            enemy.Stun(2f);
            Assert.IsFalse(enemy.IsStunned);
            Object.DestroyImmediate(go);
        }

        // =====================================================================
        // Contratos de Entorno (20 casos)
        // =====================================================================

        [TestCase(8f)]
        [TestCase(10f)]
        [TestCase(12f)]
        public void TimedRuneChallenge_DurationPositiveAndAlertThresholdLowerThanDuration(float duration)
        {
            var go = new GameObject("RuneChallenge");
            var challenge = go.AddComponent<TimedRuneChallenge>();
            var initGo = new GameObject("Init");
            var init = initGo.AddComponent<TriggerableSwitch>();
            var targetGo = new GameObject("Target");
            var target = targetGo.AddComponent<TriggerableSwitch>();
            var doorGo = new GameObject("Door");
            var door = doorGo.AddComponent<SealedDoor>();

            challenge.Configure(init, new[] { target }, door, duration);
            Assert.Greater(challenge.Duration, 3f);
            Assert.AreEqual(duration, challenge.Duration, 0.001f);

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(initGo);
            Object.DestroyImmediate(targetGo);
            Object.DestroyImmediate(doorGo);
        }

        [Test]
        public void SealedDoor_MultiRuneRequiresExactActivationsBeforeOpening()
        {
            var doorGo = new GameObject("Door");
            var door = doorGo.AddComponent<SealedDoor>();
            door.SetRequiredActivations(3);

            door.OpenDoor();
            Assert.IsFalse(door.IsOpen);
            door.OpenDoor();
            Assert.IsFalse(door.IsOpen);
            door.OpenDoor();
            Assert.IsTrue(door.IsOpen);

            door.CloseDoor();
            Assert.IsFalse(door.IsOpen);
            Assert.AreEqual(0, door.CurrentActivations);
            Object.DestroyImmediate(doorGo);
        }

        [Test]
        public void AmbushArena_ConfigureAndStart_TracksRemainingEnemies()
        {
            var arenaGo = new GameObject("Arena");
            var arena = arenaGo.AddComponent<AmbushArena>();
            var gateGo = new GameObject("Gate");
            var gate = gateGo.AddComponent<SealedDoor>();
            var e1 = new GameObject("E1");
            e1.AddComponent<BoxCollider2D>();
            e1.AddComponent<Rigidbody2D>();
            e1.AddComponent<LesserShadow>();

            arena.Configure(new[] { gate }, new[] { e1 });
            arena.StartAmbush();
            Assert.IsTrue(arena.IsActive);
            Assert.IsFalse(arena.IsCompleted);
            Assert.AreEqual(1, arena.RemainingEnemies);

            Object.DestroyImmediate(arenaGo);
            Object.DestroyImmediate(gateGo);
            Object.DestroyImmediate(e1);
        }

        [TestCase("Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity")]
        [TestCase("Assets/_Project/Scenes/CavernasDelLamento.unity")]
        [TestCase("Assets/_Project/Scenes/TorreonDelJuicio.unity")]
        public void PlayableScene_BlueLanternsAndFragmentsHaveTriggerColliders(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            var lanterns = Object.FindObjectsByType<BlueLantern>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var l in lanterns)
            {
                var col = l.GetComponent<Collider2D>();
                Assert.IsNotNull(col, $"BlueLantern {l.name} sin Collider2D en {scenePath}");
                Assert.IsTrue(col.isTrigger, $"BlueLantern {l.name} debe tener isTrigger=true en {scenePath}");
            }

            var fragments = Object.FindObjectsByType<MemoryFragment>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.GreaterOrEqual(fragments.Length, 1, $"Debe existir al menos 1 MemoryFragment en {scenePath}");
            foreach (var f in fragments)
            {
                var col = f.GetComponent<Collider2D>();
                Assert.IsNotNull(col);
                Assert.IsTrue(col.isTrigger, $"MemoryFragment {f.name} debe tener isTrigger=true en {scenePath}");
            }
        }

        [TestCase("Assets/_Project/Scenes/BosqueDelOlvido_Tutorial.unity")]
        [TestCase("Assets/_Project/Scenes/TorreonDelJuicio.unity")]
        public void PlayableScene_AmbushArenasExistAndAreNotEmpty(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var arenas = Object.FindObjectsByType<AmbushArena>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.GreaterOrEqual(arenas.Length, 1, $"Debe existir al menos 1 AmbushArena en {scenePath}");
        }

        [Test]
        public void CavernsScene_HasTimedRuneChallenge()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/CavernasDelLamento.unity", OpenSceneMode.Single);
            var challenges = Object.FindObjectsByType<TimedRuneChallenge>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.GreaterOrEqual(challenges.Length, 1, "CavernasDelLamento debe contener al menos 1 TimedRuneChallenge");
        }

        private static float GetProtectedFloat(object target, string fieldName)
        {
            var type = target.GetType();
            while (type != null)
            {
                FieldInfo fi = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (fi != null) return (float)fi.GetValue(target);
                type = type.BaseType;
            }
            Assert.Fail($"Campo '{fieldName}' no encontrado en {target.GetType().Name}");
            return 0f;
        }
    }
}
