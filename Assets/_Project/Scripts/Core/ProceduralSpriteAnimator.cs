using UnityEngine;
using MementoMori.Enemies;
using MementoMori.Player;

namespace MementoMori.Core
{
    /// <summary>
    /// Animación procedural por código para sprites pixel art (Idle, Correr, Salto/Aterrizaje,
    /// Dash, Ataque y Daño) sin modificar SpriteRenderer.sprite ni reactivar Animators legacy.
    /// </summary>
    [DisallowMultipleComponent]
    public class ProceduralSpriteAnimator : MonoBehaviour
    {
        [Header("Parámetros Procedurales")]
        [SerializeField] private float idleBreathSpeed = 2.4f;
        [SerializeField] private float idleBreathAmplitude = 0.035f;
        [SerializeField] private float runBounceSpeed = 12f;
        [SerializeField] private float runBounceAmplitude = 0.045f;
        [SerializeField] private float runTiltDegrees = 6f;

        private SpriteRenderer spriteRenderer;
        private Rigidbody2D rb;
        private PlayerController2D playerController;
        private PlayerStats playerStats;
        private EnemyBase enemyBase;

        private Vector3 baseScale = Vector3.one;
        private Quaternion baseRotation = Quaternion.identity;
        private Vector2 currentScaleMult = Vector2.one;
        private float currentTiltZ = 0f;
        private bool wasGrounded = true;
        private float attackTimer = 0f;
        private int attackFacing = 1;
        private float damageFlashTimer = 0f;
        private float dashAfterimageTimer = 0f;
        private float lastKnownPlayerHp = -1f;
        private Color baseColor = Color.white;
        private bool initialized = false;

        private void Awake()
        {
            Initialize();
        }

        private void OnEnable()
        {
            Initialize();
            if (enemyBase != null)
            {
                enemyBase.OnDamaged -= HandleEnemyDamaged;
                enemyBase.OnDamaged += HandleEnemyDamaged;
            }
            if (playerStats != null)
            {
                lastKnownPlayerHp = playerStats.CurrentHealth;
                playerStats.OnHealthChanged -= HandlePlayerHealthChanged;
                playerStats.OnHealthChanged += HandlePlayerHealthChanged;
            }
        }

        private void OnDisable()
        {
            if (enemyBase != null)
            {
                enemyBase.OnDamaged -= HandleEnemyDamaged;
            }
            if (playerStats != null)
            {
                playerStats.OnHealthChanged -= HandlePlayerHealthChanged;
            }
            if (initialized)
            {
                transform.localScale = baseScale;
                transform.localRotation = baseRotation;
                if (spriteRenderer != null) spriteRenderer.color = baseColor;
            }
        }

        public void Initialize()
        {
            if (initialized) return;
            initialized = true;

            baseScale = transform.localScale;
            if (Mathf.Abs(baseScale.x) < 0.01f) baseScale.x = 1f;
            if (Mathf.Abs(baseScale.y) < 0.01f) baseScale.y = 1f;
            if (Mathf.Abs(baseScale.z) < 0.01f) baseScale.z = 1f;
            baseRotation = transform.localRotation;

            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) baseColor = spriteRenderer.color;
            rb = GetComponent<Rigidbody2D>();
            playerController = GetComponent<PlayerController2D>();
            playerStats = GetComponent<PlayerStats>();
            enemyBase = GetComponent<EnemyBase>();

            wasGrounded = playerController != null ? playerController.IsGrounded : true;
        }

        public void TriggerAttackLunge(int facing)
        {
            Initialize();
            attackFacing = facing >= 0 ? 1 : -1;
            attackTimer = 0.14f;
            currentScaleMult = new Vector2(1.14f, 0.90f);
            currentTiltZ = -attackFacing * 14f;
        }

        public void TriggerDamageFlash()
        {
            Initialize();
            damageFlashTimer = 0.15f;
        }

        public void TriggerJumpStretch()
        {
            Initialize();
            currentScaleMult = new Vector2(0.86f, 1.16f);
        }

        public void TriggerLandSquash()
        {
            Initialize();
            currentScaleMult = new Vector2(1.18f, 0.82f);
        }

        private void HandleEnemyDamaged(EnemyBase _, float __)
        {
            TriggerDamageFlash();
        }

        private void HandlePlayerHealthChanged(float current, float max)
        {
            if (lastKnownPlayerHp >= 0f && current < lastKnownPlayerHp - 0.01f)
            {
                TriggerDamageFlash();
            }
            lastKnownPlayerHp = current;
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            Initialize();

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector2 vel = rb != null ? rb.linearVelocity : Vector2.zero;
            bool isPlayer = playerController != null;
            bool isGrounded = isPlayer ? playerController.IsGrounded : Mathf.Abs(vel.y) < 0.15f;
            bool isDashing = isPlayer && playerController.IsDashing;

            if (isPlayer)
            {
                if (wasGrounded && !isGrounded && vel.y > 0.5f)
                {
                    TriggerJumpStretch();
                }
                else if (!wasGrounded && isGrounded)
                {
                    TriggerLandSquash();
                }
            }
            wasGrounded = isGrounded;

            // Flip limpio para enemigos/jefes que no usan PlayerController2D.Flip()
            if (!isPlayer && spriteRenderer != null && Mathf.Abs(vel.x) > 0.15f)
            {
                spriteRenderer.flipX = vel.x < 0f;
            }

            Vector2 targetScale = Vector2.one;
            float targetTilt = 0f;

            if (isDashing)
            {
                targetScale = new Vector2(1.24f, 0.80f);
                targetTilt = -playerController.FacingDirection * 10f;
                dashAfterimageTimer -= dt;
                if (dashAfterimageTimer <= 0f)
                {
                    dashAfterimageTimer = 0.045f;
                    VFXManager.Instance?.SpawnDashAfterimage(transform.position);
                }
            }
            else if (attackTimer > 0f)
            {
                attackTimer -= dt;
                targetScale = new Vector2(1.10f, 0.94f);
                targetTilt = -attackFacing * 12f;
            }
            else if (Mathf.Abs(vel.x) > 0.25f && isGrounded)
            {
                float bounce = Mathf.Abs(Mathf.Sin(Time.time * runBounceSpeed)) * runBounceAmplitude;
                targetScale = new Vector2(1f - bounce * 0.4f, 1f + bounce);
                targetTilt = -Mathf.Sign(vel.x) * runTiltDegrees;
            }
            else if (!isGrounded)
            {
                float stretch = Mathf.Clamp(Mathf.Abs(vel.y) * 0.012f, 0f, 0.12f);
                targetScale = vel.y >= 0f
                    ? new Vector2(1f - stretch * 0.6f, 1f + stretch)
                    : new Vector2(1f + stretch * 0.5f, 1f - stretch * 0.7f);
            }
            else
            {
                float breath = Mathf.Sin(Time.time * idleBreathSpeed) * idleBreathAmplitude;
                targetScale = new Vector2(1f - breath * 0.35f, 1f + breath);
            }

            currentScaleMult = Vector2.Lerp(currentScaleMult, targetScale, Mathf.Clamp01(dt * 14f));
            currentTiltZ = Mathf.Lerp(currentTiltZ, targetTilt, Mathf.Clamp01(dt * 16f));

            transform.localScale = new Vector3(
                baseScale.x * currentScaleMult.x,
                baseScale.y * currentScaleMult.y,
                baseScale.z);
            transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, currentTiltZ);

            if (spriteRenderer != null)
            {
                if (damageFlashTimer > 0f)
                {
                    damageFlashTimer -= dt;
                    spriteRenderer.color = damageFlashTimer > 0.075f
                        ? new Color(1f, 0.28f, 0.28f, 1f)
                        : Color.white;
                }
                else if (isDashing)
                {
                    spriteRenderer.color = new Color(0.55f, 0.95f, 1f, 1f);
                }
                else if (playerController == null || (GetComponent<MementoMori.Combat.PlayerCombat>() == null || !GetComponent<MementoMori.Combat.PlayerCombat>().IsParrying))
                {
                    spriteRenderer.color = baseColor;
                }
            }
        }
    }
}
