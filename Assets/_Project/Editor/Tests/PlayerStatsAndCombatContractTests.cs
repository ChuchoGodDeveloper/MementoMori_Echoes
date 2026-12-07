using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Player;

namespace MementoMori.Testing
{
    [TestFixture]
    public class PlayerStatsAndCombatContractTests
    {
        private GameObject playerObj;
        private PlayerStats stats;
        private PlayerController2D controller;
        private PlayerCombat combat;

        [SetUp]
        public void SetUp()
        {
            playerObj = new GameObject("TestLumen");
            playerObj.tag = "Player";
            playerObj.AddComponent<BoxCollider2D>();
            playerObj.AddComponent<Rigidbody2D>();
            stats = playerObj.AddComponent<PlayerStats>();
            controller = playerObj.AddComponent<PlayerController2D>();
            combat = playerObj.AddComponent<PlayerCombat>();
            stats.InitStats();
            controller.EnsureComponents();
            combat.EnsureComponents();
        }

        [TearDown]
        public void TearDown()
        {
            if (playerObj != null)
            {
                Object.DestroyImmediate(playerObj);
            }
        }

        // =====================================================================
        // Salud y Daño (16 casos)
        // =====================================================================

        [TestCase(0f, 100f)]
        [TestCase(1f, 99f)]
        [TestCase(20f, 80f)]
        [TestCase(50f, 50f)]
        [TestCase(99f, 1f)]
        [TestCase(100f, 0f)]
        [TestCase(250f, 0f)]
        public void Health_TakeDamage_ClampsCorrectly(float damage, float expectedHealth)
        {
            stats.TakeDamage(damage, Vector2.right);
            Assert.AreEqual(expectedHealth, stats.CurrentHealth, 0.001f);
            Assert.AreEqual(expectedHealth <= 0f, stats.IsDead);
        }

        [TestCase(15f)]
        [TestCase(40f)]
        [TestCase(100f)]
        public void Health_PostHitInvulnerability_BlocksImmediateSecondHit(float secondDamage)
        {
            stats.TakeDamage(10f, Vector2.right);
            float afterFirst = stats.CurrentHealth;
            stats.TakeDamage(secondDamage, Vector2.right);
            Assert.AreEqual(afterFirst, stats.CurrentHealth, 0.001f);
        }

        [TestCase(0.05f)]
        [TestCase(0.25f)]
        [TestCase(1.0f)]
        public void Health_DodgeInvulnerability_BlocksDamage(float duration)
        {
            stats.GrantDodgeInvulnerability(duration);
            Assert.IsTrue(stats.IsDodgeInvulnerable);
            stats.TakeDamage(50f, Vector2.left);
            Assert.AreEqual(100f, stats.CurrentHealth, 0.001f);
        }

        [Test]
        public void Health_RestoreFullStats_ResetsHealthAndManaFromZero()
        {
            stats.TakeDamage(100f, Vector2.right);
            Assert.IsTrue(stats.IsDead);
            stats.TryConsumeMana(100f);

            stats.RestoreFullStats();
            Assert.IsFalse(stats.IsDead);
            Assert.AreEqual(stats.MaxHealth, stats.CurrentHealth, 0.001f);
            Assert.AreEqual(stats.MaxMana, stats.CurrentMana, 0.001f);
        }

        [Test]
        public void Health_OnPlayerDied_FiresOnceWhenReachingZero()
        {
            int diedCount = 0;
            stats.OnPlayerDied += () => diedCount++;
            stats.TakeDamage(100f, Vector2.right);
            stats.TakeDamage(50f, Vector2.right);
            Assert.AreEqual(1, diedCount);
        }

        [Test]
        public void Health_OnHealthChanged_FiresWithCurrentAndMax()
        {
            float reportedCur = -1f;
            float reportedMax = -1f;
            stats.OnHealthChanged += (c, m) => { reportedCur = c; reportedMax = m; };
            stats.TakeDamage(30f, Vector2.right);
            Assert.AreEqual(70f, reportedCur, 0.001f);
            Assert.AreEqual(100f, reportedMax, 0.001f);
        }

        // =====================================================================
        // Maná (15 casos)
        // =====================================================================

        [TestCase(20f, true, 80f)]
        [TestCase(100f, true, 0f)]
        [TestCase(100.1f, false, 100f)]
        [TestCase(150f, false, 100f)]
        public void Mana_TryConsumeMana_ValidatesAvailability(float cost, bool expectedOk, float expectedRemaining)
        {
            bool ok = stats.TryConsumeMana(cost);
            Assert.AreEqual(expectedOk, ok);
            Assert.AreEqual(expectedRemaining, stats.CurrentMana, 0.001f);
        }

        [TestCase(15f, 35f)]
        [TestCase(25f, 45f)]
        [TestCase(500f, 100f)]
        public void Mana_AddMana_ClampsToMaxMana(float gain, float expected)
        {
            Assert.IsTrue(stats.TryConsumeMana(80f));
            stats.AddMana(gain);
            Assert.AreEqual(expected, stats.CurrentMana, 0.001f);
        }

        [Test]
        public void Mana_MultipleConsumptionsNearZero_RejectsOverSpend()
        {
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(stats.TryConsumeMana(20f));
            }
            Assert.AreEqual(20f, stats.CurrentMana, 0.001f);
            Assert.IsFalse(stats.TryConsumeMana(25f));
            Assert.AreEqual(20f, stats.CurrentMana, 0.001f);
        }

        [Test]
        public void Mana_OnManaChanged_FiresOnConsumeAndGain()
        {
            int events = 0;
            stats.OnManaChanged += (_, __) => events++;
            stats.TryConsumeMana(20f);
            stats.AddMana(15f);
            Assert.AreEqual(2, events);
        }

        // =====================================================================
        // Contratos Numéricos de Diseño de Lúmen (19 casos)
        // =====================================================================

        [Test]
        public void DesignContract_BaseStatsAre100HealthAnd100Mana()
        {
            Assert.AreEqual(100f, stats.MaxHealth, 0.001f);
            Assert.AreEqual(100f, stats.MaxMana, 0.001f);
        }

        [TestCase("moveSpeed", 0.1f)]
        [TestCase("jumpForce", 1.0f)]
        [TestCase("coyoteTime", 0.01f)]
        [TestCase("jumpBufferTime", 0.01f)]
        [TestCase("dashSpeed", 1.0f)]
        [TestCase("dashDuration", 0.01f)]
        [TestCase("dashCooldown", 0.01f)]
        public void DesignContract_ControllerMovementParametersArePositive(string fieldName, float minExpected)
        {
            float val = GetPrivateFloat(controller, fieldName);
            Assert.IsFalse(float.IsNaN(val));
            Assert.GreaterOrEqual(val, minExpected, $"{fieldName} debe ser >= {minExpected}");
        }

        [Test]
        public void DesignContract_DashSpeedExceedsMoveSpeed_AndCooldownExceedsDuration()
        {
            float moveSpeed = GetPrivateFloat(controller, "moveSpeed");
            float dashSpeed = GetPrivateFloat(controller, "dashSpeed");
            float dashDuration = GetPrivateFloat(controller, "dashDuration");
            float dashCooldown = GetPrivateFloat(controller, "dashCooldown");

            Assert.Greater(dashSpeed, moveSpeed);
            Assert.Greater(dashCooldown, dashDuration);
        }

        [TestCase("scytheDamage", 1f)]
        [TestCase("scytheRange", 0.5f)]
        [TestCase("scytheCooldown", 0.05f)]
        [TestCase("finisherCooldown", 0.05f)]
        [TestCase("manaGainOnHit", 1f)]
        [TestCase("orbManaCost", 1f)]
        [TestCase("parryWindow", 0.05f)]
        [TestCase("parryCooldown", 0.1f)]
        [TestCase("parryManaReward", 1f)]
        public void DesignContract_CombatParametersArePositiveAndValid(string fieldName, float minExpected)
        {
            float val = GetPrivateFloat(combat, fieldName);
            Assert.IsFalse(float.IsNaN(val));
            Assert.GreaterOrEqual(val, minExpected, $"{fieldName} debe ser >= {minExpected}");
        }

        [Test]
        public void DesignContract_ParryGrantsRiposteWindowAndManaReward()
        {
            Assert.IsTrue(stats.TryConsumeMana(50f));
            combat.OnParrySuccess(null);
            Assert.IsTrue(combat.HasParryRiposte);
            Assert.Greater(stats.CurrentMana, 50f);
        }

        private static float GetPrivateFloat(object target, string fieldName)
        {
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(fi, $"Campo '{fieldName}' no encontrado en {target.GetType().Name}");
            return (float)fi.GetValue(target);
        }
    }
}
