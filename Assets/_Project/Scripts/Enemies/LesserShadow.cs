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
            if (statsProfile != null)
            {
                patrolSpeed = statsProfile.moveSpeed * 0.55f;
                chaseSpeed = statsProfile.moveSpeed;
                detectionRadius = statsProfile.detectionRange;
                telegraphDuration = statsProfile.telegraphDuration;
            }
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerTransform = player.transform;
        }

        protected override void Update()
        {
            base.Update();
            if (isDead || isTelegraphing || IsGuardBroken) return;

            if (playerTransform == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerTransform = player.transform;
            }

            eliteModifier?.TickEliteAffixes(Time.deltaTime, playerTransform);

            float distToPlayer = playerTransform != null ? Vector2.Distance(transform.position, playerTransform.position) : 999f;

            if (distToPlayer <= detectionRadius)
            {
                stateMachine.ChangeState(EnemyStateId.Chase);
                ChaseAndLunge(distToPlayer);
            }
            else
            {
                stateMachine.ChangeState(EnemyStateId.Patrol);
                Patrol();
            }
        }

        private void Patrol()
        {
            float speedMult = eliteModifier != null ? eliteModifier.SpeedMultiplier : 1f;
            float direction = isMovingRight ? 1f : -1f;
            facingDirection = direction;
            rb.linearVelocity = new Vector2(direction * patrolSpeed * speedMult, rb.linearVelocity.y);

            if (leftLimit != null && transform.position.x <= leftLimit.position.x && !isMovingRight)
            {
                isMovingRight = true;
                Flip();
            }
            else if (rightLimit != null && transform.position.x >= rightLimit.position.x && isMovingRight)
            {
                isMovingRight = false;
                Flip();
            }
        }

        private void ChaseAndLunge(float distToPlayer)
        {
            float dirX = playerTransform.position.x > transform.position.x ? 1f : -1f;
            facingDirection = dirX;

            // Orientación hacia el jugador
            if ((dirX > 0 && !isMovingRight) || (dirX < 0 && isMovingRight))
            {
                isMovingRight = dirX > 0;
                Flip();
            }

            float cdMult = eliteModifier != null ? eliteModifier.CooldownMultiplier : 1f;
            float speedMult = eliteModifier != null ? eliteModifier.SpeedMultiplier : 1f;

            // Telegrafía de 0.35s antes de la embestida táctica
            if (distToPlayer < 3f && Time.time >= lastLungeTime + (lungeCooldown * cdMult))
            {
                StartCoroutine(TelegraphAndLungeRoutine(dirX));
            }
            else
            {
                rb.linearVelocity = new Vector2(dirX * chaseSpeed * speedMult, rb.linearVelocity.y);
            }
        }

        private IEnumerator TelegraphAndLungeRoutine(float dirX)
        {
            isTelegraphing = true;
            stateMachine.ChangeState(EnemyStateId.Telegraph);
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

            if (!isDead && !IsGuardBroken)
            {
                stateMachine.ChangeState(EnemyStateId.Attack);
                if (animator != null) animator.SetBool("IsAttacking", true);
                lastLungeTime = Time.time;
                rb.linearVelocity = new Vector2(dirX * lungeForce, 3f);
                yield return new WaitForSeconds(0.28f);
                if (animator != null) animator.SetBool("IsAttacking", false);
            }

            isTelegraphing = false;
            if (!isDead && !IsGuardBroken)
            {
                stateMachine.ChangeState(EnemyStateId.Recover);
            }
        }

        private void Flip()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = !isMovingRight;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
        }
    }
}
