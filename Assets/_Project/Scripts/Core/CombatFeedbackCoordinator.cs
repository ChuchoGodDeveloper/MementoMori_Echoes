using System.Collections;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Enemies;
using MementoMori.Player;
using MementoMori.UI;

namespace MementoMori.Core
{
    /// <summary>
    /// Coordina de forma desacoplada la retroalimentación audiovisual (VFX, Audio, Hitstop, Camera Shake)
    /// y las preferencias de accesibilidad para las mecánicas de combate de Fases 2-6.
    /// </summary>
    public class CombatFeedbackCoordinator : MonoBehaviour
    {
        public const float GuardBreakHitstopDuration = 0.065f;

        private PlayerStats boundStats;
        private PlayerCombat boundCombat;
        private PostureSystem boundPosture;
        private PauseSettingsUIController boundSettings;
        private Coroutine hitstopRoutine;

        public int FeedbackEventsTriggered { get; private set; }
        public float LastHitstopDuration { get; private set; }

        public void Bind(
            PlayerStats stats,
            PlayerCombat combat,
            PauseSettingsUIController settings = null)
        {
            Unbind();

            boundStats = stats;
            boundCombat = combat;
            boundSettings = settings;

            if (boundStats != null)
            {
                boundStats.OnHealStarted += HandleHealStarted;
                boundStats.OnHealCompleted += HandleHealCompleted;
                boundStats.OnHealInterrupted += HandleHealInterrupted;

                boundPosture = boundStats.Posture != null ? boundStats.Posture : boundStats.GetComponent<PostureSystem>();
                if (boundPosture != null)
                {
                    boundPosture.OnPostureBroken += HandlePlayerPostureBroken;
                }
            }

            if (boundCombat != null)
            {
                boundCombat.OnMemoryRendExecuted += HandleMemoryRendExecuted;
            }

            if (boundSettings != null)
            {
                boundSettings.OnSettingsChanged += HandleSettingsChanged;
                ApplyAccessibility(boundSettings.Accessibility);
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }

        public void Unbind()
        {
            if (boundStats != null)
            {
                boundStats.OnHealStarted -= HandleHealStarted;
                boundStats.OnHealCompleted -= HandleHealCompleted;
                boundStats.OnHealInterrupted -= HandleHealInterrupted;
            }

            if (boundPosture != null)
            {
                boundPosture.OnPostureBroken -= HandlePlayerPostureBroken;
            }

            if (boundCombat != null)
            {
                boundCombat.OnMemoryRendExecuted -= HandleMemoryRendExecuted;
            }

            if (boundSettings != null)
            {
                boundSettings.OnSettingsChanged -= HandleSettingsChanged;
            }

            boundStats = null;
            boundCombat = null;
            boundPosture = null;
            boundSettings = null;
        }

        public void ApplyAccessibility(AccessibilitySettings settings)
        {
            if (settings == null) return;
            EnemyBase.HighContrastTelegraphs = settings.HighContrastTelegraphs;
            if (CameraFollow2D.Instance != null)
            {
                CameraFollow2D.Instance.BindAccessibility(settings);
            }
        }

        public void TriggerGuardBreakHitstop(float duration = GuardBreakHitstopDuration)
        {
            LastHitstopDuration = duration;
            FeedbackEventsTriggered++;
            if (!Application.isPlaying) return;

            if (hitstopRoutine != null)
            {
                StopCoroutine(hitstopRoutine);
            }
            hitstopRoutine = StartCoroutine(HitstopCoroutine(duration));
        }

        private void HandleSettingsChanged(PauseSettingsUIController controller)
        {
            if (controller != null)
            {
                ApplyAccessibility(controller.Accessibility);
            }
        }

        private void HandleHealStarted()
        {
            FeedbackEventsTriggered++;
            Vector3 pos = boundStats != null ? boundStats.transform.position : transform.position;
            VFXManager.Instance?.SpawnHealChannelAura(pos);
            AudioManager.Instance?.PlayHealStart();
        }

        private void HandleHealCompleted(float amount)
        {
            FeedbackEventsTriggered++;
            Vector3 pos = boundStats != null ? boundStats.transform.position : transform.position;
            VFXManager.Instance?.SpawnHealCompleteFlash(pos);
            AudioManager.Instance?.PlayHealComplete();
        }

        private void HandleHealInterrupted()
        {
            FeedbackEventsTriggered++;
            Vector3 pos = boundStats != null ? boundStats.transform.position : transform.position;
            VFXManager.Instance?.SpawnHealInterruptScatter(pos);
            AudioManager.Instance?.PlayHealInterrupt();
        }

        private void HandlePlayerPostureBroken()
        {
            Vector3 pos = boundStats != null ? boundStats.transform.position : transform.position;
            VFXManager.Instance?.SpawnPostureBreakSparks(pos);
            AudioManager.Instance?.PlayPostureBreak();
            CameraFollow2D.Instance?.TriggerShake(0.12f, 0.22f);
            TriggerGuardBreakHitstop(GuardBreakHitstopDuration);
        }

        private void HandleMemoryRendExecuted()
        {
            FeedbackEventsTriggered++;
            Vector3 pos = boundCombat != null ? boundCombat.transform.position : transform.position;
            Vector2 dir = Vector2.right;
            if (boundCombat != null && boundCombat.TryGetComponent<PlayerController2D>(out var ctrl))
            {
                dir = ctrl.IsFacingRight ? Vector2.right : Vector2.left;
            }

            VFXManager.Instance?.SpawnMemoryRendWave(pos, dir);
            AudioManager.Instance?.PlayMemoryRend();
            CameraFollow2D.Instance?.TriggerDirectionalShake(0.16f, 0.28f, dir);
        }

        private IEnumerator HitstopCoroutine(float duration)
        {
            float prevScale = Time.timeScale;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = prevScale <= 0f ? 1f : prevScale;
            hitstopRoutine = null;
        }
    }
}
