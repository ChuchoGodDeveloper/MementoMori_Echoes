using System.Collections.Generic;
using UnityEngine;
using MementoMori.Core;
using MementoMori.Persistence;

namespace MementoMori.Environment
{
    public class TimedRuneChallenge : MonoBehaviour
    {
        [Header("Runas Cronometradas")]
        [SerializeField] private string challengeId = string.Empty;
        [SerializeField] private TriggerableSwitch initiatorRune;
        [SerializeField] private List<TriggerableSwitch> targetRunes = new List<TriggerableSwitch>();
        [SerializeField] private SealedDoor targetDoor;
        [SerializeField] private float duration = 10f;

        private bool isActive = false;
        private bool isCompleted = false;
        private float remainingTime = 0f;
        private float alertPulseTimer = 0f;

        public static TimedRuneChallenge ActiveChallenge { get; private set; }

        public string ChallengeId => EnsureChallengeId();
        public bool IsActive => isActive;
        public bool IsCompleted => isCompleted;
        public float RemainingTime => remainingTime;
        public float Duration => duration;

        public void SetPersistentId(string id) => challengeId = id ?? string.Empty;

        private void Start()
        {
            ApplyPersistedState();
        }

        public void ApplyPersistedState()
        {
            if (GameSaveManager.Instance != null && GameSaveManager.Instance.State.IsRuneChallengeCompleted(ChallengeId))
            {
                isCompleted = true;
                isActive = false;
                if (targetDoor != null)
                {
                    targetDoor.SetRequiredActivations(1);
                    targetDoor.OpenDoor();
                }
            }
        }

        public void Configure(TriggerableSwitch initiator, TriggerableSwitch[] targets, SealedDoor door, float challengeDuration = 10f)
        {
            initiatorRune = initiator;
            targetRunes.Clear();
            if (targets != null) targetRunes.AddRange(targets);
            targetDoor = door;
            duration = Mathf.Clamp(challengeDuration, 8f, 12f);

            BindEvents();
        }

        private void Awake()
        {
            BindEvents();
        }

        private void BindEvents()
        {
            if (initiatorRune != null)
            {
                initiatorRune.onActivated.RemoveListener(StartChallenge);
                initiatorRune.onActivated.AddListener(StartChallenge);
            }

            foreach (var rune in targetRunes)
            {
                if (rune != null)
                {
                    rune.onActivated.RemoveListener(OnTargetRuneActivated);
                    rune.onActivated.AddListener(OnTargetRuneActivated);
                }
            }
        }

        public void StartChallenge()
        {
            if (isCompleted || isActive) return;

            isActive = true;
            remainingTime = duration;
            alertPulseTimer = 0f;
            ActiveChallenge = this;

            VFXManager.Instance?.SpawnHitSparks(transform.position);
        }

        private void OnTargetRuneActivated()
        {
            if (isCompleted) return;

            if (!isActive)
            {
                // Si se golpea una runa objetivo antes de la iniciadora, se reinicia
                foreach (var rune in targetRunes)
                {
                    if (rune != null) rune.ResetSwitch();
                }
                return;
            }

            foreach (var rune in targetRunes)
            {
                if (rune == null || !rune.IsActivated) return;
            }

            CompleteChallenge();
        }

        private void Update()
        {
            if (!isActive || isCompleted) return;
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (!isActive || isCompleted) return;

            remainingTime -= deltaTime;
            if (remainingTime <= 3f && remainingTime > 0f)
            {
                alertPulseTimer -= deltaTime;
                if (alertPulseTimer <= 0f)
                {
                    alertPulseTimer = 0.6f;
                    VFXManager.Instance?.SpawnHitSparks(transform.position);
                }
            }

            if (remainingTime <= 0f)
            {
                FailAndReset();
            }
        }

        private void CompleteChallenge()
        {
            isActive = false;
            isCompleted = true;
            remainingTime = 0f;
            if (ActiveChallenge == this) ActiveChallenge = null;

            if (GameSaveManager.Instance != null)
            {
                GameSaveManager.Instance.State.MarkRuneChallengeCompleted(ChallengeId);
                GameSaveManager.Instance.Save();
            }

            if (targetDoor != null)
            {
                targetDoor.SetRequiredActivations(1);
                targetDoor.OpenDoor();
            }
        }

        private string EnsureChallengeId()
        {
            if (!string.IsNullOrWhiteSpace(challengeId)) return challengeId;
            string sceneName = gameObject.scene.IsValid() && !string.IsNullOrEmpty(gameObject.scene.name)
                ? gameObject.scene.name
                : "Runtime";
            challengeId = $"rune_{sceneName}_{Mathf.RoundToInt(transform.position.x * 10f)}_{Mathf.RoundToInt(transform.position.y * 10f)}";
            return challengeId;
        }

        private void FailAndReset()
        {
            isActive = false;
            remainingTime = 0f;
            if (ActiveChallenge == this) ActiveChallenge = null;

            if (initiatorRune != null) initiatorRune.ResetSwitch();
            foreach (var rune in targetRunes)
            {
                if (rune != null) rune.ResetSwitch();
            }
        }
    }
}
