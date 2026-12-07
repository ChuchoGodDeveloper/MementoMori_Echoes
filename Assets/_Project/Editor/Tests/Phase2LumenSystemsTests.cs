using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Enemies;
using MementoMori.Persistence;
using MementoMori.Player;

namespace MementoMori.Testing
{
    [TestFixture]
    public class Phase2LumenSystemsTests
    {
        private GameObject playerObj;
        private PlayerStats stats;
        private PlayerController2D controller;
        private PlayerCombat combat;
        private PlayerInputReader inputReader;
        private PostureSystem posture;
        private GameObject saveMgrObj;
        private GameSaveManager saveMgr;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(PlayerInputReader.ProfilePrefsKey);

            saveMgrObj = new GameObject("TestSaveManager");
            saveMgr = saveMgrObj.AddComponent<GameSaveManager>();
            saveMgr.Initialize(new InMemorySaveStorage(), "slot_0");
            saveMgr.State.ResetToDefault();

            playerObj = new GameObject("TestLumenPhase2");
            playerObj.tag = "Player";
            playerObj.AddComponent<BoxCollider2D>();
            playerObj.AddComponent<Rigidbody2D>();
            stats = playerObj.AddComponent<PlayerStats>();
            posture = playerObj.AddComponent<PostureSystem>();
            inputReader = playerObj.AddComponent<PlayerInputReader>();
            controller = playerObj.AddComponent<PlayerController2D>();
            combat = playerObj.AddComponent<PlayerCombat>();

            stats.InitializeFullStats();
            controller.EnsureComponents();
            combat.EnsureComponents();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(PlayerInputReader.ProfilePrefsKey);
            if (playerObj != null) Object.DestroyImmediate(playerObj);
            if (saveMgrObj != null) Object.DestroyImmediate(saveMgrObj);
        }

        // =====================================================================
        // 1. Progresión de Habilidades (AbilityId) (12 tests)
        // =====================================================================

        [Test]
        public void Progression_StartingState_HasScytheAndParryOnly()
        {
            Assert.IsTrue(controller.IsAbilityUnlocked(AbilityId.Scythe));
            Assert.IsTrue(controller.IsAbilityUnlocked(AbilityId.Parry));
            Assert.IsFalse(controller.IsAbilityUnlocked(AbilityId.Dash));
            Assert.IsFalse(controller.IsAbilityUnlocked(AbilityId.LightOrb));
            Assert.IsFalse(controller.IsAbilityUnlocked(AbilityId.DoubleJump));
            Assert.IsFalse(controller.IsAbilityUnlocked(AbilityId.MemoryRend));
        }

        [Test]
        public void Progression_DashBlockedUntilUnlocked_ThenExecutes()
        {
            controller.TriggerDash();
            Assert.IsFalse(controller.IsDashing, "Dash no debe ejecutarse antes de desbloquear AbilityId.Dash");

            saveMgr.State.UnlockAbility(AbilityId.Dash);
            controller.TriggerDash();
            Assert.IsTrue(controller.IsDashing, "Dash debe ejecutarse tras desbloquear AbilityId.Dash");
        }

        [Test]
        public void Progression_LightOrbBlockedUntilUnlocked_DoesNotConsumeMana()
        {
            GameObject lockedOrb = combat.CastLightOrb(Vector2.right);
            Assert.IsNull(lockedOrb);
            Assert.AreEqual(100f, stats.CurrentMana, 0.001f);

            saveMgr.State.UnlockAbility(AbilityId.LightOrb);
            GameObject unlockedOrb = combat.CastLightOrb(Vector2.right);
            Assert.IsNotNull(unlockedOrb);
            Assert.AreEqual(80f, stats.CurrentMana, 0.001f);
            Object.DestroyImmediate(unlockedOrb);
        }

        [Test]
        public void Progression_DoubleJumpBlockedUntilUnlocked_UpdatesDynamicallyOnEvent()
        {
            Assert.AreEqual(0, controller.ExtraJumpsLeft);
            controller.ResetDoubleJump();
            Assert.AreEqual(0, controller.ExtraJumpsLeft);

            saveMgr.State.UnlockAbility(AbilityId.DoubleJump);
            Assert.AreEqual(1, controller.ExtraJumpsLeft);
        }

        [Test]
        public void Progression_PogoWorksWithoutDoubleJump_AndRechargesDoubleJumpOnlyWhenUnlocked()
        {
            controller.PogoBounce(13f);
            Assert.AreEqual(13f, controller.Velocity.y, 0.01f);
            Assert.AreEqual(0, controller.ExtraJumpsLeft);

            saveMgr.State.UnlockAbility(AbilityId.DoubleJump);
            controller.TriggerJump(); // consume extra jump
            Assert.AreEqual(0, controller.ExtraJumpsLeft);

            controller.PogoBounce(13f);
            Assert.AreEqual(1, controller.ExtraJumpsLeft);
        }

        [Test]
        public void Progression_MemoryRendBlockedUntilUnlocked_ThenConsumes35ManaAndHitsTarget()
        {
            Assert.IsFalse(combat.PerformMemoryRend());
            Assert.AreEqual(100f, stats.CurrentMana, 0.001f);

            saveMgr.State.UnlockAbility(AbilityId.MemoryRend);

            var enemyObj = new GameObject("TargetDummy");
            enemyObj.transform.position = new Vector3(1.2f, 0f, 0f);
            enemyObj.AddComponent<BoxCollider2D>();
            enemyObj.AddComponent<Rigidbody2D>();
            var enemy = enemyObj.AddComponent<LesserShadow>();
            var enemyPosture = enemyObj.AddComponent<PostureSystem>();

            bool executedEvent = false;
            combat.OnMemoryRendExecuted += () => executedEvent = true;

            Assert.IsTrue(combat.PerformMemoryRend());
            Assert.IsTrue(executedEvent);
            Assert.AreEqual(65f, stats.CurrentMana, 0.001f);
            Assert.Greater(enemyPosture.CurrentPosture, 0f);

            // Cooldown debe impedir segundo uso inmediato
            Assert.IsFalse(combat.PerformMemoryRend());
            Object.DestroyImmediate(enemyObj);
        }

        [Test]
        public void Progression_CanBypassWhenEnforceAbilityProgressionIsFalse()
        {
            controller.EnforceAbilityProgression = false;
            combat.EnforceAbilityProgression = false;

            Assert.IsTrue(controller.IsAbilityUnlocked(AbilityId.Dash));
            Assert.IsTrue(combat.IsAbilityUnlocked(AbilityId.LightOrb));
            Assert.IsTrue(combat.IsAbilityUnlocked(AbilityId.MemoryRend));
        }

        // =====================================================================
        // 2. Economía de Maná y Curación Táctica (13 tests)
        // =====================================================================

        [Test]
        public void ManaFix_SpendingAllManaToZero_StaysAtZeroOnSubsequentInitStats()
        {
            Assert.IsTrue(stats.TryConsumeMana(100f));
            Assert.AreEqual(0f, stats.CurrentMana, 0.001f);

            stats.InitStats();
            Assert.AreEqual(0f, stats.CurrentMana, 0.001f, "Gastar todo el maná a 0 no debe rellenarlo gratis");
            Assert.IsFalse(stats.TryConsumeMana(1f));
        }

        [Test]
        public void TacticalHeal_Spends40ManaAndHeals25HealthAfterCastTime()
        {
            stats.TakeDamage(50f, Vector2.right);
            Assert.AreEqual(50f, stats.CurrentHealth, 0.001f);

            bool started = false;
            float completedAmount = 0f;
            stats.OnHealStarted += () => started = true;
            stats.OnHealCompleted += amt => completedAmount = amt;

            Assert.IsTrue(stats.TryStartTacticalHeal(isGrounded: true, isDashing: false));
            Assert.IsTrue(started);
            Assert.IsTrue(stats.IsChannelingHeal);

            // Mitad de canalización: aún no cura
            stats.TickTacticalHeal(0.20f);
            Assert.IsTrue(stats.IsChannelingHeal);
            Assert.AreEqual(50f, stats.CurrentHealth, 0.001f);

            // Completa 0.45s
            stats.TickTacticalHeal(0.26f);
            Assert.IsFalse(stats.IsChannelingHeal);
            Assert.AreEqual(25f, completedAmount, 0.001f);
            Assert.AreEqual(75f, stats.CurrentHealth, 0.001f);
            Assert.AreEqual(60f, stats.CurrentMana, 0.001f);
        }

        [Test]
        public void TacticalHeal_ClampsAtMaxHealth()
        {
            stats.TakeDamage(10f, Vector2.right);
            Assert.IsTrue(stats.TryStartTacticalHeal(true, false));
            stats.TickTacticalHeal(0.50f);
            Assert.AreEqual(100f, stats.CurrentHealth, 0.001f);
        }

        [Test]
        public void TacticalHeal_FailsWhenAtFullHealth()
        {
            Assert.IsFalse(stats.TryStartTacticalHeal(true, false));
        }

        [Test]
        public void TacticalHeal_FailsWhenManaBelow40()
        {
            stats.TakeDamage(40f, Vector2.right);
            Assert.IsTrue(stats.TryConsumeMana(65f));
            Assert.AreEqual(35f, stats.CurrentMana, 0.001f);
            Assert.IsFalse(stats.TryStartTacticalHeal(true, false));
        }

        [Test]
        public void TacticalHeal_FailsWhenAirborneDashingOrStaggered()
        {
            stats.TakeDamage(40f, Vector2.right);
            Assert.IsFalse(stats.TryStartTacticalHeal(isGrounded: false, isDashing: false));
            Assert.IsFalse(stats.TryStartTacticalHeal(isGrounded: true, isDashing: true));
            Assert.IsFalse(stats.TryStartTacticalHeal(isGrounded: true, isDashing: false, isStaggered: true));
        }

        [Test]
        public void TacticalHeal_FailsDuringCooldown_ThenSucceedsAfterCooldown()
        {
            stats.TakeDamage(60f, Vector2.right);
            Assert.IsTrue(stats.TryStartTacticalHeal(true, false));
            stats.TickTacticalHeal(0.50f);

            // En cooldown (0.8s)
            Assert.IsFalse(stats.TryStartTacticalHeal(true, false));
            stats.TickTacticalHeal(0.85f);
            Assert.IsTrue(stats.TryStartTacticalHeal(true, false));
        }

        [Test]
        public void TacticalHeal_InterruptedByDamageWithoutHealingOrSpendingMana()
        {
            stats.TakeDamage(40f, Vector2.right);
            // Esperar a que pase la invulnerabilidad post-golpe
            var invField = typeof(PlayerStats).GetField("invulnerabilityTimer",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            invField.SetValue(stats, 0f);

            bool interrupted = false;
            bool completed = false;
            stats.OnHealInterrupted += () => interrupted = true;
            stats.OnHealCompleted += _ => completed = true;

            Assert.IsTrue(stats.TryStartTacticalHeal(true, false));
            stats.TickTacticalHeal(0.20f);
            stats.TakeDamage(10f, Vector2.left);

            Assert.IsTrue(interrupted);
            Assert.IsFalse(completed);
            Assert.IsFalse(stats.IsChannelingHeal);
            Assert.AreEqual(50f, stats.CurrentHealth, 0.001f);
            Assert.AreEqual(100f, stats.CurrentMana, 0.001f);
        }

        // =====================================================================
        // 3. Sistema Modular de Postura (PostureSystem) (12 tests)
        // =====================================================================

        [Test]
        public void Posture_StartsAtZeroAndAccumulatesToMax_FiresOnPostureBroken()
        {
            int brokenCount = 0;
            posture.OnPostureBroken += () => brokenCount++;

            Assert.AreEqual(0f, posture.CurrentPosture, 0.001f);
            posture.AddPostureDamage(60f);
            Assert.AreEqual(60f, posture.CurrentPosture, 0.001f);
            Assert.IsFalse(posture.IsStaggered);

            posture.AddPostureDamage(50f);
            Assert.AreEqual(100f, posture.CurrentPosture, 0.001f);
            Assert.IsTrue(posture.IsStaggered);
            Assert.AreEqual(1, brokenCount);
        }

        [Test]
        public void Posture_RecoversAfterStaggerDuration_AndFiresOnPostureRecovered()
        {
            bool recovered = false;
            posture.OnPostureRecovered += () => recovered = true;

            posture.AddPostureDamage(100f);
            Assert.IsTrue(posture.IsStaggered);

            posture.TickRecovery(1.0f);
            Assert.IsTrue(posture.IsStaggered);
            Assert.IsFalse(recovered);

            posture.TickRecovery(0.6f);
            Assert.IsFalse(posture.IsStaggered);
            Assert.AreEqual(0f, posture.CurrentPosture, 0.001f);
            Assert.IsTrue(recovered);
        }

        [Test]
        public void Posture_RecoversGraduallyAfterRecoveryDelay()
        {
            posture.AddPostureDamage(50f);
            posture.TickRecovery(1.5f);
            Assert.AreEqual(50f, posture.CurrentPosture, 0.001f, "No debe recuperar antes de recoveryDelay (2.2s)");

            posture.TickRecovery(1.0f); // total 2.5s -> 0.3s de recuperación o al menos empieza en tick siguiente
            posture.TickRecovery(1.0f);
            Assert.Less(posture.CurrentPosture, 50f);
        }

        [Test]
        public void Posture_ParrySuccessReducesLumenPostureAndDamagesEnemyPosture()
        {
            posture.AddPostureDamage(50f);

            var enemyObj = new GameObject("Attacker");
            var enemyPosture = enemyObj.AddComponent<PostureSystem>();

            combat.OnParrySuccess(enemyObj);

            Assert.Less(posture.CurrentPosture, 50f);
            Assert.Greater(enemyPosture.CurrentPosture, 0f);
            Object.DestroyImmediate(enemyObj);
        }

        [TestCase(-10f)]
        [TestCase(0f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Posture_IgnoresInvalidPostureDamageValues(float badAmount)
        {
            posture.AddPostureDamage(badAmount);
            Assert.AreEqual(0f, posture.CurrentPosture, 0.001f);
            Assert.IsFalse(posture.IsStaggered);
        }

        [Test]
        public void Posture_ResetPosture_ClearsStateAndStagger()
        {
            posture.AddPostureDamage(100f);
            Assert.IsTrue(posture.IsStaggered);
            posture.ResetPosture();
            Assert.IsFalse(posture.IsStaggered);
            Assert.AreEqual(0f, posture.CurrentPosture, 0.001f);
        }

        // =====================================================================
        // 4. Perfiles de Control (PlayerInputReader & ControlProfile) (12 tests)
        // =====================================================================

        [Test]
        public void Input_SetProfile_FiresEventAndPersistsInPlayerPrefs()
        {
            ControlProfile observed = ControlProfile.KeyboardMouse;
            inputReader.OnProfileChanged += p => observed = p;

            inputReader.SetProfile(ControlProfile.TwoHandedKeyboard, persist: true);
            Assert.AreEqual(ControlProfile.TwoHandedKeyboard, inputReader.ActiveProfile);
            Assert.AreEqual(ControlProfile.TwoHandedKeyboard, observed);
            Assert.AreEqual((int)ControlProfile.TwoHandedKeyboard, PlayerPrefs.GetInt(PlayerInputReader.ProfilePrefsKey));
        }

        [Test]
        public void Input_InjectedFrame_OverridesHardwarePolling()
        {
            var injected = new PlayerInputFrame
            {
                MoveHorizontal = -1f,
                JumpPressed = true,
                TacticalHealPressed = true,
                MemoryRendPressed = true
            };
            inputReader.SetInjectedFrame(injected);

            PlayerInputFrame read = inputReader.ReadFrame();
            Assert.AreEqual(-1f, read.MoveHorizontal, 0.001f);
            Assert.IsTrue(read.JumpPressed);
            Assert.IsTrue(read.TacticalHealPressed);
            Assert.IsTrue(read.MemoryRendPressed);
        }

        [TestCase(KeyCode.Q, "Scythe")]
        [TestCase(KeyCode.E, "LightOrb")]
        [TestCase(KeyCode.R, "Parry")]
        [TestCase(KeyCode.LeftShift, "Dash")]
        [TestCase(KeyCode.C, "Heal")]
        [TestCase(KeyCode.X, "MemoryRend")]
        public void Input_KeyboardMouseProfile_MapsExpectedKeys(KeyCode key, string actionName)
        {
            var frame = PlayerInputReader.EvaluateProfileKeys(
                ControlProfile.KeyboardMouse,
                k => false,
                k => k == key,
                _ => false,
                0f, 0f, false, false, false);

            AssertActionTriggered(frame, actionName);
        }

        [TestCase(KeyCode.J, "Scythe")]
        [TestCase(KeyCode.K, "Dash")]
        [TestCase(KeyCode.L, "LightOrb")]
        [TestCase(KeyCode.I, "Parry")]
        [TestCase(KeyCode.U, "Heal")]
        [TestCase(KeyCode.O, "MemoryRend")]
        public void Input_TwoHandedKeyboardProfile_MapsExpectedKeys(KeyCode key, string actionName)
        {
            var frame = PlayerInputReader.EvaluateProfileKeys(
                ControlProfile.TwoHandedKeyboard,
                k => false,
                k => k == key,
                _ => false,
                0f, 0f, false, false, false);

            AssertActionTriggered(frame, actionName);
        }

        [TestCase(KeyCode.JoystickButton0, "Jump")]
        [TestCase(KeyCode.JoystickButton1, "Dash")]
        [TestCase(KeyCode.JoystickButton2, "Scythe")]
        [TestCase(KeyCode.JoystickButton3, "LightOrb")]
        [TestCase(KeyCode.JoystickButton4, "Heal")]
        [TestCase(KeyCode.JoystickButton5, "Parry")]
        public void Input_GamepadProfile_MapsExpectedButtons(KeyCode button, string actionName)
        {
            var frame = PlayerInputReader.EvaluateProfileKeys(
                ControlProfile.Gamepad,
                k => false,
                k => k == button,
                _ => false,
                0f, 0f, false, false, false);

            AssertActionTriggered(frame, actionName);
        }

        private static void AssertActionTriggered(PlayerInputFrame frame, string actionName)
        {
            switch (actionName)
            {
                case "Jump": Assert.IsTrue(frame.JumpPressed); break;
                case "Dash": Assert.IsTrue(frame.DashPressed); break;
                case "Scythe": Assert.IsTrue(frame.ScythePressed); break;
                case "LightOrb": Assert.IsTrue(frame.LightOrbPressed); break;
                case "Parry": Assert.IsTrue(frame.ParryPressed); break;
                case "Heal": Assert.IsTrue(frame.TacticalHealPressed); break;
                case "MemoryRend": Assert.IsTrue(frame.MemoryRendPressed); break;
                default: Assert.Fail($"Acción desconocida: {actionName}"); break;
            }
        }
    }
}
