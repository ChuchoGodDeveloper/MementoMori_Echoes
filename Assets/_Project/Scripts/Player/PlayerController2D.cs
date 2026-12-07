using System.Collections;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Core;
using MementoMori.Environment;
using MementoMori.Persistence;

namespace MementoMori.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Movimiento Horizontal")]
        [SerializeField] private float moveSpeed = 6.0f;
        [SerializeField] private float acceleration = 42f;
        [SerializeField] private float deceleration = 45f;

        [Header("Salto")]
        [SerializeField] private float jumpForce = 13.0f;
        [SerializeField] private float fallMultiplier = 2.4f;
        [SerializeField] private float lowJumpMultiplier = 2.0f;
        [SerializeField] private int maxExtraJumps = 1;
        private int extraJumpsLeft = 1;

        [Header("Game Feel (Coyote & Buffer)")]
        [SerializeField] private float coyoteTime = 0.18f;
        private float coyoteTimeCounter = 0f;
        [SerializeField] private float jumpBufferTime = 0.18f;
        private float jumpBufferCounter = 0f;

        [Header("Dash Aéreo / Esquive")]
        [SerializeField] private float dashSpeed = 16.0f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private float dashCooldown = 0.38f;
        private bool canDash = true;
        private bool isDashing = false;
        private float lastDashEndTime = -10f;

        [Header("Detección de Suelo")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.7f, 0.2f);
        [SerializeField] private LayerMask groundLayer;
        private bool isGrounded = false;

        [Header("Progresión y Entrada")]
        [SerializeField] private bool enforceAbilityProgression = true;

        private Rigidbody2D rb;
        private Collider2D mainCollider;
        private float horizontalInput;
        private bool isFacingRight = true;
        private float originalGravity = 2.8f;
        private PlayerStats stats;
        private PlayerInputReader inputReader;
        private PostureSystem posture;
        private ProgressionState subscribedProgression;
        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private Vector3 lastSafePosition;
        private bool hasSafePosition = false;

        // Propiedades públicas
        public bool EnforceAbilityProgression { get => enforceAbilityProgression; set => enforceAbilityProgression = value; }
        public bool IsStaggered => posture != null && posture.IsStaggered;
        public bool IsDashing => isDashing;
        public bool RecentlyDashed => isDashing || Time.time <= lastDashEndTime + 0.18f;
        public bool IsFacingRight => isFacingRight;
        public int FacingDirection => isFacingRight ? 1 : -1;
        public bool IsGrounded => isGrounded;
        public int ExtraJumpsLeft => IsAbilityUnlocked(AbilityId.DoubleJump) ? extraJumpsLeft : 0;
        public float HorizontalInput => horizontalInput;
        public Vector2 Velocity => rb != null ? rb.linearVelocity : Vector2.zero;
        public bool HasSafePosition => hasSafePosition;
        public Vector3 LastSafePosition => lastSafePosition;

        public bool IsAbilityUnlocked(AbilityId ability)
        {
            if (!enforceAbilityProgression || GameSaveManager.Instance == null) return true;
            return GameSaveManager.Instance.State.HasAbility(ability);
        }

        private void OnEnable()
        {
            SubscribeProgression();
        }

        private void OnDisable()
        {
            UnsubscribeProgression();
        }

        private void SubscribeProgression()
        {
            if (GameSaveManager.Instance == null) return;
            var state = GameSaveManager.Instance.State;
            if (subscribedProgression == state) return;
            UnsubscribeProgression();
            subscribedProgression = state;
            subscribedProgression.OnAbilityUnlocked += HandleAbilityUnlocked;
        }

        private void UnsubscribeProgression()
        {
            if (subscribedProgression != null)
            {
                subscribedProgression.OnAbilityUnlocked -= HandleAbilityUnlocked;
                subscribedProgression = null;
            }
        }

        private void HandleAbilityUnlocked(AbilityId ability)
        {
            if (ability == AbilityId.DoubleJump)
            {
                extraJumpsLeft = maxExtraJumps;
            }
        }

        private void Awake()
        {
            EnsureComponents();
        }

        private void Start()
        {
            EnsureComponents();
        }

        public void EnsureComponents()
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (mainCollider == null) mainCollider = GetComponent<Collider2D>();
            if (stats == null) stats = GetComponent<PlayerStats>();
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (posture == null) posture = GetComponent<PostureSystem>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            SubscribeProgression();

            if (rb != null)
            {
                if (rb.gravityScale > 0.1f) originalGravity = rb.gravityScale;
                else rb.gravityScale = originalGravity;
            }
            if (!IsAbilityUnlocked(AbilityId.DoubleJump))
            {
                extraJumpsLeft = 0;
            }
            else if (extraJumpsLeft < 0)
            {
                extraJumpsLeft = maxExtraJumps;
            }
        }

        private void Update()
        {
            StepInputAndMovement(Time.deltaTime);
        }

        public void StepInputAndMovement(float deltaTime)
        {
            EnsureComponents();

            if ((stats != null && (stats.IsDead || stats.IsChannelingHeal)) || IsStaggered || MementoMori.UI.DialogueUIController.IsAnyDialogueOpen)
            {
                horizontalInput = 0f;
                if (rb != null) rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                return;
            }

            if (isDashing) return;

            PlayerInputFrame frame = ReadCurrentInputFrame();
            horizontalInput = frame.MoveHorizontal;

            UpdateGroundStatus();

            bool healPressed = inputReader != null ? inputReader.ConsumeTacticalHealPressed() : frame.TacticalHealPressed;
            if (healPressed && stats != null)
            {
                stats.TryStartTacticalHeal(isGrounded, isDashing, IsStaggered);
            }

            // Red de seguridad si cae fuera del mapa
            if (transform.position.y < -15f && hasSafePosition)
            {
                if (stats != null) stats.TakeDamage(20f, Vector2.up);
                if (stats == null || !stats.IsDead) ReturnToSafeGround();
            }

            // Actualizar parámetros de animación
            if (animator != null)
            {
                animator.SetFloat("Speed", Mathf.Abs(horizontalInput));
                animator.SetFloat("VelocityY", rb != null ? rb.linearVelocity.y : 0f);
                animator.SetBool("IsGrounded", isGrounded);
                animator.SetBool("IsDashing", isDashing);
                animator.SetBool("IsDead", stats != null && stats.IsDead);
            }

            // Entrada de Salto
            bool jumpPressed = inputReader != null ? inputReader.ConsumeJumpPressed() : frame.JumpPressed;
            if (jumpPressed)
            {
                jumpBufferCounter = jumpBufferTime;
            }
            else if (jumpBufferCounter > 0f)
            {
                jumpBufferCounter -= deltaTime;
            }

            // Procesar Salto o Doble Salto
            if (jumpBufferCounter > 0f)
            {
                if (coyoteTimeCounter > 0f)
                {
                    ExecuteJump();
                    jumpBufferCounter = 0f;
                }
                else if (extraJumpsLeft > 0 && IsAbilityUnlocked(AbilityId.DoubleJump))
                {
                    extraJumpsLeft--;
                    ExecuteJump();
                    jumpBufferCounter = 0f;
                }
            }

            // Entrada de Dash
            bool dashPressed = inputReader != null ? inputReader.ConsumeDashPressed() : frame.DashPressed;
            if (dashPressed && canDash && IsAbilityUnlocked(AbilityId.Dash))
            {
                StartCoroutine(PerformDash());
            }

            // Orientación
            if (horizontalInput > 0.05f && !isFacingRight)
            {
                Flip();
            }
            else if (horizontalInput < -0.05f && isFacingRight)
            {
                Flip();
            }
        }

        private PlayerInputFrame ReadCurrentInputFrame()
        {
            if (inputReader != null)
            {
                return inputReader.ReadFrame();
            }

            float axisH = 0f;
            bool jumpDown = false;
            bool jumpHeld = false;
            try { axisH = Input.GetAxisRaw("Horizontal"); } catch (System.ArgumentException) { }
            try { jumpDown = Input.GetButtonDown("Jump"); } catch (System.ArgumentException) { }
            try { jumpHeld = Input.GetButton("Jump"); } catch (System.ArgumentException) { }

            return PlayerInputReader.EvaluateProfileKeys(
                ControlProfile.KeyboardMouse,
                Input.GetKey,
                Input.GetKeyDown,
                Input.GetMouseButtonDown,
                axisH,
                0f,
                jumpDown,
                jumpHeld,
                false);
        }

        private void FixedUpdate()
        {
            EnsureComponents();

            if (stats != null && stats.IsDead) return;
            if (isDashing) return;

            UpdateGroundStatus();

            // Red de seguridad si cae fuera del mapa
            if (transform.position.y < -15f && hasSafePosition)
            {
                if (stats != null) stats.TakeDamage(20f, Vector2.up);
                if (stats == null || !stats.IsDead) ReturnToSafeGround();
            }
            ApplyMovement();
            ApplyVariableGravity();
        }

        private void ApplyMovement()
        {
            if (rb == null) return;
            float targetSpeed = horizontalInput * moveSpeed;
            float speedDiff = targetSpeed - rb.linearVelocity.x;
            float accelRate = (Mathf.Abs(targetSpeed) > 0.01f) ? acceleration : deceleration;
            float movement = speedDiff * accelRate * Time.fixedDeltaTime;

            rb.linearVelocity = new Vector2(rb.linearVelocity.x + movement, rb.linearVelocity.y);
        }

        private void ApplyVariableGravity()
        {
            if (rb == null) return;
            bool jumpHeld = inputReader != null
                ? inputReader.CurrentFrame.JumpHeld
                : ReadCurrentInputFrame().JumpHeld;

            if (rb.linearVelocity.y < -0.1f)
            {
                rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1) * Time.fixedDeltaTime;
            }
            else if (rb.linearVelocity.y > 0.1f && !jumpHeld)
            {
                rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (lowJumpMultiplier - 1) * Time.fixedDeltaTime;
            }
        }

        public void ExecuteJump()
        {
            EnsureComponents();
            if (rb != null)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            }
            coyoteTimeCounter = 0f;
            AudioManager.Instance?.PlayJump();
            VFXManager.Instance?.SpawnDust(transform.position + Vector3.down * 0.6f);
        }

        public void TriggerJump()
        {
            EnsureComponents();
            if (coyoteTimeCounter > 0f)
            {
                ExecuteJump();
            }
            else if (extraJumpsLeft > 0 && IsAbilityUnlocked(AbilityId.DoubleJump))
            {
                extraJumpsLeft--;
                ExecuteJump();
            }
        }

        public void ResetDoubleJump()
        {
            extraJumpsLeft = IsAbilityUnlocked(AbilityId.DoubleJump) ? maxExtraJumps : 0;
        }

        public void PogoBounce(float force = 13f)
        {
            EnsureComponents();
            if (rb != null)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
            }
            ResetDoubleJump();
            CameraFollow2D.Instance?.TriggerShake(0.08f, 0.12f);
        }

        private float baseDashCooldown = -1f;

        public float DashCooldown => dashCooldown;

        public void ApplyEchoModifiers(float dashCooldownMultiplier)
        {
            if (baseDashCooldown < 0f) baseDashCooldown = dashCooldown;
            dashCooldown = Mathf.Max(0.05f, baseDashCooldown * Mathf.Clamp(dashCooldownMultiplier, 0.25f, 2f));
        }

        public void TriggerDash()
        {
            EnsureComponents();
            if (!IsAbilityUnlocked(AbilityId.Dash)) return;
            if (canDash && !isDashing)
            {
                StartCoroutine(PerformDash());
            }
        }

        public void SetMoveInput(float input)
        {
            horizontalInput = Mathf.Clamp(input, -1f, 1f);
        }

        public void CheckGroundNow()
        {
            EnsureComponents();
            UpdateGroundStatus();

            // Red de seguridad si cae fuera del mapa
            if (transform.position.y < -15f && hasSafePosition)
            {
                if (stats != null) stats.TakeDamage(20f, Vector2.up);
                if (stats == null || !stats.IsDead) ReturnToSafeGround();
            }
        }

        private IEnumerator PerformDash()
        {
            canDash = false;
            isDashing = true;
            GetComponent<MementoMori.Combat.PlayerCombat>()?.CancelAttack();
            stats?.GrantDodgeInvulnerability(dashDuration + 0.04f);
            AudioManager.Instance?.PlayDash();
            VFXManager.Instance?.SpawnDashAfterimage(transform.position);

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            bool ignoredEnemyCollision = enemyLayer >= 0 && gameObject.layer != enemyLayer;
            if (ignoredEnemyCollision)
            {
                Physics2D.IgnoreLayerCollision(gameObject.layer, enemyLayer, true);
            }

            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 0.65f;
                spriteRenderer.color = c;
            }

            if (rb != null)
            {
                rb.gravityScale = 0f;
                float direction = isFacingRight ? 1f : -1f;
                if (Mathf.Abs(horizontalInput) > 0.1f)
                {
                    direction = Mathf.Sign(horizontalInput);
                }

                rb.linearVelocity = new Vector2(direction * dashSpeed, 0f);
            }

            yield return new WaitForSeconds(dashDuration);

            if (ignoredEnemyCollision)
            {
                Physics2D.IgnoreLayerCollision(gameObject.layer, enemyLayer, false);
            }
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1f;
                spriteRenderer.color = c;
            }
            if (rb != null) rb.gravityScale = originalGravity;
            isDashing = false;
            lastDashEndTime = Time.time;

            yield return new WaitForSeconds(dashCooldown);
            canDash = true;
        }

        public void EndDashEarly()
        {
            if (!isDashing) return;
            isDashing = false;
            lastDashEndTime = Time.time;
            if (rb != null) rb.gravityScale = originalGravity;
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0 && gameObject.layer != enemyLayer)
            {
                Physics2D.IgnoreLayerCollision(gameObject.layer, enemyLayer, false);
            }
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1f;
                spriteRenderer.color = c;
            }
        }

        public void UpdateGroundStatus()
        {
            Collider2D groundCol = DetectGroundCollider();
            isGrounded = groundCol != null;

            if (isGrounded)
            {
                coyoteTimeCounter = coyoteTime;
                extraJumpsLeft = IsAbilityUnlocked(AbilityId.DoubleJump) ? maxExtraJumps : 0;

                if (!isDashing && groundCol.GetComponent<MovingPlatform>() == null)
                {
                    lastSafePosition = transform.position;
                    hasSafePosition = true;
                }
            }
            else
            {
                float dt = Time.deltaTime > 0f ? Time.deltaTime : Time.fixedDeltaTime;
                if (dt <= 0f) dt = 0.02f;
                coyoteTimeCounter -= dt;
            }
        }

        public void ReturnToSafeGround()
        {
            EnsureComponents();
            if (hasSafePosition)
            {
                transform.position = lastSafePosition + Vector3.up * 0.25f;
            }
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
            extraJumpsLeft = IsAbilityUnlocked(AbilityId.DoubleJump) ? maxExtraJumps : 0;
            isDashing = false;
        }

        private Collider2D DetectGroundCollider()
        {
            Vector2 checkOrigin;
            Vector2 boxSize;

            if (groundCheck != null)
            {
                checkOrigin = groundCheck.position;
                boxSize = groundCheckSize;
            }
            else if (mainCollider != null)
            {
                Vector2 center = rb != null ? rb.position : (Vector2)transform.position;
                float halfHeight = mainCollider.bounds.extents.y;
                checkOrigin = new Vector2(center.x, center.y - halfHeight + 0.05f);
                boxSize = new Vector2(mainCollider.bounds.size.x * 0.85f, 0.2f);
            }
            else
            {
                Vector2 center = rb != null ? rb.position : (Vector2)transform.position;
                checkOrigin = center + Vector2.down * 0.6f;
                boxSize = groundCheckSize;
            }

            RaycastHit2D[] hits = Physics2D.BoxCastAll(checkOrigin, boxSize, 0f, Vector2.down, 0.18f);
            foreach (var hit in hits)
            {
                if (hit.collider != null && hit.collider.gameObject != gameObject && !hit.collider.isTrigger)
                {
                    return hit.collider;
                }
            }

            return null;
        }

        public void SetFacingDirection(int direction)
        {
            EnsureComponents();
            bool shouldFaceRight = direction >= 0;
            if (isFacingRight != shouldFaceRight)
            {
                Flip();
            }
        }

        private void Flip()
        {
            isFacingRight = !isFacingRight;
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = !isFacingRight;
            }
            else
            {
                transform.Rotate(0f, 180f, 0f);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (mainCollider != null)
            {
                Bounds b = mainCollider.bounds;
                Vector2 checkOrigin = new Vector2(b.center.x, b.min.y + 0.05f);
                Vector2 boxSize = new Vector2(b.size.x * 0.85f, 0.2f);
                Gizmos.color = isGrounded ? Color.green : Color.red;
                Gizmos.DrawWireCube(checkOrigin + Vector2.down * 0.1f, boxSize);
            }
        }
    }
}
