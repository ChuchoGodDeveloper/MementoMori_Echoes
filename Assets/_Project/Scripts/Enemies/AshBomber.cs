using System.Collections;
using UnityEngine;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Arquetipo Bomber: mantiene distancia media y lanza bombas parabólicas ShadowBombProjectile.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class AshBomber : EnemyBase
    {
        [Header("Bombardero de Ceniza")]
        [SerializeField] private float attackDamage = 25f;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float detectionRange = 9.0f;
        [SerializeField] private float attackRange = 7.5f;
        [SerializeField] private float retreatDistance = 2.5f;
        [SerializeField] private float telegraphDuration = 0.45f;
        [SerializeField] private float attackCooldown = 1.8f;
        [SerializeField] private float bombFlightTime = 0.85f;
        [SerializeField] private ShadowBombProjectile bombPrefab;
        [SerializeField] private Transform throwPoint;

        private Transform playerTransform;
        private float nextAttackTime = 0f;
        private bool isTelegraphing = false;
        private bool initialized = false;

        public EnemyArchetypeRole Role => statsProfile != null ? statsProfile.role : EnemyArchetypeRole.Bomber;
        public float AttackDamage => attackDamage;

        protected override void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            maxHealth = 65f;
            contactDamage = 15f;
            base.Awake();
            if (statsProfile == null)
            {
                postureSystem?.SetMaxPosture(65f);
            }
            else
            {
                attackDamage = statsProfile.attackDamage;
                moveSpeed = statsProfile.moveSpeed;
                detectionRange = statsProfile.detectionRange;
                attackRange = statsProfile.attackRange;
                telegraphDuration = statsProfile.telegraphDuration;
                attackCooldown = statsProfile.attackCooldown;
            }
        }

        protected override void Update()
        {
            base.Update();
            if (isDead || IsGuardBroken) return;

            if (playerTransform == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerTransform = player.transform;
                if (playerTransform == null) return;
            }

            eliteModifier?.TickEliteAffixes(Time.deltaTime, playerTransform);

            float dist = Vector2.Distance(transform.position, playerTransform.position);
            float dx = playerTransform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.1f)
            {
                facingDirection = dx >= 0f ? 1f : -1f;
                transform.rotation = facingDirection > 0f ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
            }

            if (dist <= detectionRange && !isTelegraphing)
            {
                float speedMult = eliteModifier != null ? eliteModifier.SpeedMultiplier : 1f;
                if (dist < retreatDistance && rb != null)
                {
                    stateMachine.ChangeState(EnemyStateId.Chase);
                    rb.linearVelocity = new Vector2(-facingDirection * moveSpeed * 0.75f * speedMult, rb.linearVelocity.y);
                }
                else if (dist > attackRange && rb != null)
                {
                    stateMachine.ChangeState(EnemyStateId.Chase);
                    rb.linearVelocity = new Vector2(facingDirection * moveSpeed * speedMult, rb.linearVelocity.y);
                }
                else if (rb != null)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                }

                float cdMult = eliteModifier != null ? eliteModifier.CooldownMultiplier : 1f;
                if (dist <= attackRange && Time.time >= nextAttackTime)
                {
                    nextAttackTime = Time.time + (attackCooldown * cdMult);
                    StartCoroutine(TelegraphAndThrowRoutine(playerTransform.position));
                }
            }
        }

        private IEnumerator TelegraphAndThrowRoutine(Vector3 targetPos)
        {
            isTelegraphing = true;
            stateMachine.ChangeState(EnemyStateId.Telegraph);
            yield return new WaitForSeconds(telegraphDuration);

            if (!isDead && !IsGuardBroken)
            {
                stateMachine.ChangeState(EnemyStateId.Attack);
                Vector3 aimPos = playerTransform != null ? playerTransform.position : targetPos;
                ThrowBombAt(aimPos);
                stateMachine.ChangeState(EnemyStateId.Recover);
            }
            isTelegraphing = false;
        }

        public ShadowBombProjectile ThrowBombAt(Vector2 targetPosition)
        {
            EnsureInitialized();
            Vector2 origin = throwPoint != null ? (Vector2)throwPoint.position : (Vector2)transform.position + Vector2.up * 0.5f;
            float gravityY = Physics2D.gravity.y != 0f ? Physics2D.gravity.y : -9.81f;
            Vector2 velocity = CalculateBallisticVelocity(origin, targetPosition, bombFlightTime, gravityY);

            ShadowBombProjectile bomb;
            if (bombPrefab != null)
            {
                bomb = Instantiate(bombPrefab, origin, Quaternion.identity);
            }
            else
            {
                var go = new GameObject("ShadowBomb_Runtime");
                go.transform.position = origin;
                var bombRb = go.AddComponent<Rigidbody2D>();
                bombRb.gravityScale = 1f;
                var col = go.AddComponent<CircleCollider2D>();
                col.radius = 0.25f;
                col.isTrigger = true;
                bomb = go.AddComponent<ShadowBombProjectile>();
            }

            bomb.Initialize(velocity, attackDamage, 2.2f, 1.6f, gameObject);
            return bomb;
        }

        public static Vector2 CalculateBallisticVelocity(Vector2 origin, Vector2 target, float flightTime, float gravityY)
        {
            float t = Mathf.Max(0.15f, flightTime);
            float vx = (target.x - origin.x) / t;
            float vy = (target.y - origin.y - 0.5f * gravityY * t * t) / t;
            return new Vector2(vx, vy);
        }
    }
}
