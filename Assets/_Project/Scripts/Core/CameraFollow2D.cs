using UnityEngine;
using MementoMori.Player;
using MementoMori.UI;

namespace MementoMori.Core
{
    public class CameraFollow2D : MonoBehaviour
    {
        public static CameraFollow2D Instance { get; private set; }

        [SerializeField] private Transform target;
        [SerializeField] private float smoothSpeed = 0.14f;
        [SerializeField] private Vector3 offset = new Vector3(0, 1.5f, -10f);
        [SerializeField] private float lookAheadFactor = 1.6f;

        [Header("Límites de Cámara")]
        [SerializeField] private bool useBounds = true;
        [SerializeField] private Vector2 minBounds = new Vector2(-14f, 0f);
        [SerializeField] private Vector2 maxBounds = new Vector2(82f, 10f);

        private Vector3 currentVelocity;
        private PlayerController2D playerController;
        private float shakeTimer = 0f;
        private float shakeMagnitude = 0f;
        private float screenShakeMultiplier = 1f;
        private AccessibilitySettings boundAccessibility;

        public float ScreenShakeMultiplier
        {
            get => boundAccessibility != null ? boundAccessibility.ScreenShakeIntensity : screenShakeMultiplier;
            set => screenShakeMultiplier = Mathf.Clamp(float.IsNaN(value) ? 1f : value, 0f, 1.5f);
        }

        public float ActiveShakeTimer => shakeTimer;
        public float ActiveShakeMagnitude => shakeMagnitude;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetBounds(Vector2 min, Vector2 max)
        {
            minBounds = min;
            maxBounds = max;
            useBounds = true;
        }

        public void BindAccessibility(AccessibilitySettings settings)
        {
            boundAccessibility = settings;
        }

        public void TriggerShake(float duration, float magnitude)
        {
            float mult = ScreenShakeMultiplier;
            if (mult <= 0.001f || duration <= 0f || magnitude <= 0f) return;
            shakeTimer = Mathf.Max(shakeTimer, duration);
            shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude * mult);
        }

        public void TriggerDirectionalShake(float duration, float magnitude, Vector2 direction)
        {
            TriggerShake(duration, magnitude);
        }

        private void Start()
        {
            FindPlayer();
        }

        private void FindPlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
                playerController = player.GetComponent<PlayerController2D>();
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                FindPlayer();
                if (target == null) return;
            }

            float lookAheadX = 0f;
            if (playerController != null)
            {
                lookAheadX = (playerController.IsFacingRight ? 1f : -1f) * lookAheadFactor;
            }

            Vector3 desiredPosition = target.position + offset + new Vector3(lookAheadX, 0f, 0f);
            desiredPosition.z = offset.z;

            if (useBounds)
            {
                desiredPosition.x = Mathf.Clamp(desiredPosition.x, minBounds.x, maxBounds.x);
                desiredPosition.y = Mathf.Clamp(desiredPosition.y, minBounds.y, maxBounds.y);
            }

            Vector3 smoothedPos = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, smoothSpeed);

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                Vector2 offset2D = Random.insideUnitCircle * shakeMagnitude;
                smoothedPos.x += offset2D.x;
                smoothedPos.y += offset2D.y;

                if (useBounds)
                {
                    smoothedPos.x = Mathf.Clamp(smoothedPos.x, minBounds.x, maxBounds.x);
                    smoothedPos.y = Mathf.Clamp(smoothedPos.y, minBounds.y, maxBounds.y);
                }

                if (shakeTimer <= 0f)
                {
                    shakeMagnitude = 0f;
                }
            }

            transform.position = smoothedPos;
        }
    }
}
