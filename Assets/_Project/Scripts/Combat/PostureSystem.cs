using System;
using UnityEngine;

namespace MementoMori.Combat
{
    /// <summary>
    /// Sistema modular de Postura reutilizable para Lúmen, enemigos y jefes.
    /// </summary>
    public class PostureSystem : MonoBehaviour
    {
        [Header("Configuración de Postura")]
        [SerializeField] private float maxPosture = 100f;
        [SerializeField] private float currentPosture = 0f;
        [SerializeField] private float recoveryDelay = 2.2f;
        [SerializeField] private float recoveryRate = 22f;
        [SerializeField] private float staggerDuration = 1.5f;

        private float timeSinceLastHit = 0f;
        private float staggerTimer = 0f;

        public float MaxPosture => maxPosture;
        public float CurrentPosture => currentPosture;
        public float RecoveryDelay => recoveryDelay;
        public float RecoveryRate => recoveryRate;
        public float StaggerDuration => staggerDuration;
        public bool IsStaggered { get; private set; }
        public float PostureNormalized => maxPosture > 0f ? Mathf.Clamp01(currentPosture / maxPosture) : 0f;

        public event Action<float, float> OnPostureChanged;
        public event Action OnPostureBroken;
        public event Action OnPostureRecovered;

        private void Update()
        {
            TickRecovery(Time.deltaTime);
        }

        public void AddPostureDamage(float amount)
        {
            if (amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount)) return;
            if (IsStaggered) return;

            timeSinceLastHit = 0f;
            currentPosture = Mathf.Min(maxPosture, currentPosture + amount);
            OnPostureChanged?.Invoke(currentPosture, maxPosture);

            if (currentPosture >= maxPosture)
            {
                IsStaggered = true;
                staggerTimer = staggerDuration;
                OnPostureBroken?.Invoke();
            }
        }

        public void ReducePosture(float amount)
        {
            if (amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount)) return;
            if (currentPosture <= 0f) return;

            currentPosture = Mathf.Max(0f, currentPosture - amount);
            OnPostureChanged?.Invoke(currentPosture, maxPosture);
        }

        public void ResetPosture()
        {
            currentPosture = 0f;
            IsStaggered = false;
            staggerTimer = 0f;
            timeSinceLastHit = 0f;
            OnPostureChanged?.Invoke(currentPosture, maxPosture);
        }

        public void SetMaxPosture(float newMax)
        {
            if (float.IsNaN(newMax) || float.IsInfinity(newMax)) return;
            maxPosture = Mathf.Max(1f, newMax);
            currentPosture = Mathf.Min(currentPosture, maxPosture);
            OnPostureChanged?.Invoke(currentPosture, maxPosture);
        }

        public void TickRecovery(float deltaTime)
        {
            if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;

            if (IsStaggered)
            {
                staggerTimer -= deltaTime;
                if (staggerTimer <= 0f)
                {
                    staggerTimer = 0f;
                    IsStaggered = false;
                    currentPosture = 0f;
                    timeSinceLastHit = 0f;
                    OnPostureChanged?.Invoke(currentPosture, maxPosture);
                    OnPostureRecovered?.Invoke();
                }
                return;
            }

            if (currentPosture <= 0f) return;

            timeSinceLastHit += deltaTime;
            if (timeSinceLastHit >= recoveryDelay)
            {
                currentPosture = Mathf.Max(0f, currentPosture - recoveryRate * deltaTime);
                OnPostureChanged?.Invoke(currentPosture, maxPosture);
            }
        }
    }
}
