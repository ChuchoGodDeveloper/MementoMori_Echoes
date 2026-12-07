using System.Collections;
using UnityEngine;

namespace MementoMori.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class LesserShadow : EnemyBase
    {
        [Header("Comportamiento Sombra Menor")]
        [SerializeField] private float patrolSpeed = 2.5f;
        [SerializeField] private float chaseSpeed = 5.5f;
        [SerializeField] private float detectionRadius = 6f;
        [SerializeField] private float lungeForce = 8f;
        [SerializeField] private float lungeCooldown = 2.5f;
        [SerializeField] private float telegraphDuration = 0.35f;

        [Header("Puntos de Patrulla")]
        [SerializeField] private Transform leftLimit;
        [SerializeField] private Transform rightLimit;

        private Transform playerTransform;
        private bool isMovingRight = true;
        private float lastLungeTime;
        private bool isTelegraphing = false;

        protected override void Awake()
        {
            base.Awake();
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerTransform = player.transform;
        }

        private void Update()
        {
            base.Update();
            if (isDead || isTelegraphing || IsStunned) return;

            if (playerTransform == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerTransform = player.transform;
            }

            float distToPlayer = playerTransform != null ? Vector2.Distance(transform.position, playerTransform.position) : 999f;

            if (distToPlayer <= detectionRadius)
            {
                ChaseAndLunge(distToPlayer);
            }
            else
            {
                Patrol();
            }
        }

        private void Patrol()
        {
            float direction = isMovingRight ? 1f : -1f;
            rb.linearVelocity = new Vector2(direction * patrolSpeed, rb.linearVelocity.y);

            if (leftLimit != null && transform.position.x <= leftLimit.position.x)
            {
                isMovingRight = true;
                Flip();
            }
            else if (rightLimit != null && transform.position.x >= rightLimit.position.x)
            {
                isMovingRight = false;
                Flip();
            }
        }

        private void ChaseAndLunge(float distToPlayer)
        {
            float dirX = playerTransform.position.x > transform.position.x ? 1f : -1f;

            // Orientación hacia el jugador
            if ((dirX > 0 && !isMovingRight) || (dirX < 0 && isMovingRight))
            {
                isMovingRight = dirX > 0;
                Flip();
            }

            // Telegrafía de 0.35s antes de la embestida táctica
            if (distToPlayer < 3f && Time.time >= lastLungeTime + lungeCooldown)
            {
                StartCoroutine(TelegraphAndLungeRoutine(dirX));
            }
            else
            {
                rb.linearVelocity = new Vector2(dirX * chaseSpeed, rb.linearVelocity.y);
            }
        }

        private IEnumerator TelegraphAndLungeRoutine(float dirX)
        {
            isTelegraphing = true;
            if (animator != null) animator.SetBool("IsTelegraphing", true);
            Color originalColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 0.35f, 0.2f, 1f);
            }

            // Pequeño retroceso previo como señal de embestida
            rb.linearVelocity = new Vector2(-dirX * 1.2f, rb.linearVelocity.y);

            yield return new WaitForSeconds(telegraphDuration);

            if (animator != null) animator.SetBool("IsTelegraphing", false);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }

            if (!isDead)
            {
                if (animator != null) animator.SetBool("IsAttacking", true);
                lastLungeTime = Time.time;
                rb.linearVelocity = new Vector2(dirX * lungeForce, 3f);
                yield return new WaitForSeconds(0.28f);
                if (animator != null) animator.SetBool("IsAttacking", false);
            }

            isTelegraphing = false;
        }

        private void Flip()
        {
            transform.Rotate(0f, 180f, 0f);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
        }
    }
}
