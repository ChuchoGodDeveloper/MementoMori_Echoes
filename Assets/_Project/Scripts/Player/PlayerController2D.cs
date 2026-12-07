using System.Collections;
using UnityEngine;
using MementoMori.Core;
using MementoMori.Environment;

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

        private Rigidbody2D rb;
        private Collider2D mainCollider;
        private float horizontalInput;
        private bool isFacingRight = true;
        private float originalGravity = 2.8f;
        private PlayerStats stats;
        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private Vector3 lastSafePosition;
        private bool hasSafePosition = false;

        // Propiedades públicas
        public bool IsDashing => isDashing;
        public bool RecentlyDashed => isDashing || Time.time <= lastDashEndTime + 0.18f;
        public bool IsFacingRight => isFacingRight;
        public int FacingDirection => isFacingRight ? 1 : -1;
        public bool IsGrounded => isGrounded;
        public int ExtraJumpsLeft => extraJumpsLeft;
        public float HorizontalInput => horizontalInput;
        public Vector2 Velocity => rb != null ? rb.linearVelocity : Vector2.zero;
        public bool HasSafePosition => hasSafePosition;
        public Vector3 LastSafePosition => lastSafePosition;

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
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (rb != null)
            {
                if (rb.gravityScale > 0.1f) originalGravity = rb.gravityScale;
                else rb.gravityScale = originalGravity;
            }
            if (extraJumpsLeft < 0) extraJumpsLeft = maxExtraJumps;
        }

        private void Update()
        {
            EnsureComponents();

            if (stats != null && stats.IsDead)
            {
                if (rb != null) rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                return;
            }

            if (isDashing) return;

            // Entrada Horizontal
            float hAxis = 0f;
            try { hAxis = Input.GetAxisRaw("Horizontal"); } catch { }
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) hAxis = 1f;
            else if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) hAxis = -1f;
            horizontalInput = hAxis;

            UpdateGroundStatus();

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
            bool jumpDown = false;
            try { jumpDown = Input.GetButtonDown("Jump"); } catch { }
            jumpDown = jumpDown || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);

            if (jumpDown)
            {
                jumpBufferCounter = jumpBufferTime;
            }
            else if (jumpBufferCounter > 0f)
            {
                jumpBufferCounter -= Time.deltaTime;
            }

            // Procesar Salto o Doble Salto
            if (jumpBufferCounter > 0f)
            {
                if (coyoteTimeCounter > 0f)
                {
                    ExecuteJump();
                    jumpBufferCounter = 0f;
                }
                else if (extraJumpsLeft > 0)
                {
                    extraJumpsLeft--;
                    ExecuteJump();
                    jumpBufferCounter = 0f;
                }
            }

            // Entrada de Dash
            bool dashDown = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) || Input.GetKeyDown(KeyCode.K);
            if (dashDown && canDash)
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
            bool jumpHeld = false;
            try { jumpHeld = Input.GetButton("Jump"); } catch { }
            jumpHeld = jumpHeld || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);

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
            else if (extraJumpsLeft > 0)
            {
                extraJumpsLeft--;
                ExecuteJump();
            }
        }

        public void ResetDoubleJump()
        {
            extraJumpsLeft = maxExtraJumps;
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

        public void TriggerDash()
        {
            EnsureComponents();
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
                extraJumpsLeft = maxExtraJumps;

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
            extraJumpsLeft = maxExtraJumps;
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
