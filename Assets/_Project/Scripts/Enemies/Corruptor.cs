using System.Collections;
using UnityEngine;

namespace MementoMori.Enemies
{
    public class Corruptor : EnemyBase
    {
        [Header("Comportamiento Corruptor (Flotante y Persecución)")]
        [SerializeField] private float fireRate = 2.5f;
        [SerializeField] private float attackRange = 10f;
        [SerializeField] private float chaseRange = 14f;
        [SerializeField] private float chaseSpeed = 2.8f;
        [SerializeField] private float preferredDistance = 5.5f;
        [SerializeField] private float minDistance = 3.5f;
        [SerializeField] private float floatAmplitude = 0.35f;
        [SerializeField] private float floatFrequency = 1.5f;
        [SerializeField] private float telegraphDuration = 0.35f;
        [SerializeField] private GameObject boneSpearPrefab;
        [SerializeField] private Transform firePoint;

        private Transform playerTransform;
        private float baseHeightY;
        private float nextFireTime;
        private bool isTelegraphing = false;

        protected override void Awake()
        {
            base.Awake();
            EnsureInitialized();
            baseHeightY = transform.position.y;
            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.linearDamping = 6f;
            }
        }

        public void EnsureInitialized()
        {
            applyVerticalKnockback = false;
            knockbackForce = 1.8f;
            EnsureModularComponents();
            if (statsProfile != null)
            {
                chaseSpeed = statsProfile.moveSpeed;
                attackRange = statsProfile.attackRange;
                chaseRange = statsProfile.detectionRange;
                telegraphDuration = statsProfile.telegraphDuration;
                fireRate = statsProfile.attackCooldown;
            }
            if (playerTransform == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerTransform = player.transform;
            }
        }

        private void Start()
        {
            EnsureInitialized();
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

            // Persecución activa manteniendo distancia táctica de ataque
            if (dist <= chaseRange && !isTelegraphing)
            {
                stateMachine.ChangeState(EnemyStateId.Chase);
                UpdateChaseMovement(dist);
            }
            else if (rb != null)
            {
                rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, Time.deltaTime * 6f);
            }

            // Orientación hacia el jugador
            if (playerTransform.position.x > transform.position.x)
            {
                facingDirection = 1f;
                transform.rotation = Quaternion.Euler(0, 0, 0);
            }
            else
            {
                facingDirection = -1f;
                transform.rotation = Quaternion.Euler(0, 180, 0);
            }

            // Telegrafía de 0.35s antes de disparar proyectil teledirigido
            if (dist <= attackRange && Time.time >= nextFireTime && !isTelegraphing)
            {
                StartCoroutine(TelegraphAndFireRoutine());
            }
        }

        public void UpdateChaseMovement(float distToPlayer)
        {
            EnsureInitialized();
            if (playerTransform == null) return;

            float dt = Time.deltaTime > 0f ? Time.deltaTime : 0.05f;
            float speedMult = eliteModifier != null ? eliteModifier.SpeedMultiplier : 1f;
            float effectiveSpeed = chaseSpeed * speedMult;
            Vector2 toPlayer = ((Vector2)playerTransform.position - (Vector2)transform.position);
            Vector2 dir = toPlayer.normalized;
            float hoverOffset = Mathf.Sin(Time.time * floatFrequency) * floatAmplitude;
            Vector2 targetVel = new Vector2(0f, hoverOffset);

            if (distToPlayer > preferredDistance)
            {
                // Acercarse a Lúmen manteniendo altura táctica
                targetVel = new Vector2(dir.x * effectiveSpeed, dir.y * effectiveSpeed * 0.6f + hoverOffset * 0.5f);
            }
            else if (distToPlayer < minDistance)
            {
                // Retroceder levemente si Lúmen está encima
                targetVel = new Vector2(-dir.x * effectiveSpeed * 0.7f, hoverOffset);
            }

            if (rb != null)
            {
                rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, targetVel, dt * 5f);
            }
            else
            {
                transform.position += (Vector3)(targetVel * dt);
            }
        }

        private IEnumerator TelegraphAndFireRoutine()
        {
            isTelegraphing = true;
            stateMachine.ChangeState(EnemyStateId.Telegraph);
            float cdMult = eliteModifier != null ? eliteModifier.CooldownMultiplier : 1f;
            nextFireTime = Time.time + (fireRate * cdMult);
            if (animator != null) animator.SetBool("IsTelegraphing", true);

            Color originalColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
            Vector3 originalScale = transform.localScale;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 0.35f, 1f, 1f);
            }
            transform.localScale = originalScale * 1.15f;

            yield return new WaitForSeconds(telegraphDuration);

            if (animator != null) animator.SetBool("IsTelegraphing", false);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }
            transform.localScale = originalScale;

            if (!isDead && !IsGuardBroken)
            {
                stateMachine.ChangeState(EnemyStateId.Attack);
                if (animator != null) animator.SetTrigger("Attack");
                FireBoneSpear();
            }

            isTelegraphing = false;
            if (!isDead && !IsGuardBroken)
            {
                stateMachine.ChangeState(EnemyStateId.Recover);
            }
        }

        public GameObject FireBoneSpear()
        {
            nextFireTime = Time.time + fireRate;

            Vector2 spawnPos = firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;

            if (boneSpearPrefab != null)
            {
                GameObject spear = Instantiate(boneSpearPrefab, spawnPos, Quaternion.identity);
                BoneSpearProjectile projectile = spear.GetComponent<BoneSpearProjectile>();
                if (projectile != null)
                {
                    projectile.Initialize(playerTransform, gameObject);
                }
                return spear;
            }
            else
            {
                GameObject spearObj = new GameObject("BoneSpear_Runtime");
                spearObj.transform.position = spawnPos;

                GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Quad);
                visual.name = "Visual";
                visual.transform.SetParent(spearObj.transform);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localScale = new Vector3(0.6f, 0.2f, 1f);
                Object.DestroyImmediate(visual.GetComponent<Collider>());
                var rend = visual.GetComponent<Renderer>();
                if (rend != null) rend.sharedMaterial.color = new Color(0.9f, 0.85f, 0.6f);

                Rigidbody2D spearRb = spearObj.AddComponent<Rigidbody2D>();
                spearRb.gravityScale = 0f;

                BoxCollider2D col = spearObj.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.6f, 0.2f);
                col.isTrigger = true;

                BoneSpearProjectile proj = spearObj.AddComponent<BoneSpearProjectile>();
                proj.Initialize(playerTransform, gameObject);
                return spearObj;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, attackRange);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, chaseRange);
        }
    }
}
