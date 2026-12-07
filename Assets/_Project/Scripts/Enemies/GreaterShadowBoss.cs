using System;
using System.Collections;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Core;
using MementoMori.Player;

namespace MementoMori.Enemies
{
    public enum BossPhase
    {
        Phase1 = 1,
        Phase2 = 2,
        Phase3 = 3
    }

    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class GreaterShadowBoss : EnemyBase
    {
        [Header("Estadísticas del Jefe")]
        [SerializeField] private string bossTitle = "La Sombra Mayor";
        [SerializeField] private float telegraphDuration = 0.45f;
        [SerializeField] private float swipeSpeed = 13f;
        [SerializeField] private float abyssalSlamSpeed = 22f;

        [Header("Arena y Límites")]
        [SerializeField] private GameObject[] arenaBarriers;
        [SerializeField] private GameObject[] phase2MistZones;
        [SerializeField] private Collider2D arenaTriggerCollider;
        [SerializeField] private Vector2 arenaMinXMaxX = new Vector2(-10.5f, 10.5f);
        [SerializeField] private float arenaFloorY = 107.5f;

        [Header("Cámara de Arena")]
        [SerializeField] private Vector2 arenaCamMin = new Vector2(-2f, 107f);
        [SerializeField] private Vector2 arenaCamMax = new Vector2(2f, 110f);
        [SerializeField] private Vector2 defaultCamMin = new Vector2(-8f, 0f);
        [SerializeField] private Vector2 defaultCamMax = new Vector2(8f, 114f);

        private BossPhase currentPhase = BossPhase.Phase1;
        private bool isCombatActive = false;
        private bool isExecutingAttack = false;
        private bool bossInitialized = false;
        private int attackToggle = 0;

        private Vector3 initialPosition;
        private Transform playerTransform;
        private PlayerStats playerStats;
        private Coroutine combatCoroutine;
        private Coroutine defeatHitstopCoroutine;

        public event Action OnBossDefeated;

        public string BossTitle => bossTitle;
        public BossPhase CurrentPhase => currentPhase;
        public bool IsCombatActive => isCombatActive;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;

        protected override void Awake()
        {
            EnsureBossInitialized();
            base.Awake();
            initialPosition = transform.position;
            SetArenaObjectsActive(arenaBarriers, false);
            SetArenaObjectsActive(phase2MistZones, false);
        }

        public void EnsureBossInitialized()
        {
            if (bossInitialized) return;
            bossInitialized = true;
            maxHealth = 300f;
            currentHealth = maxHealth;
            contactDamage = 20f;
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void Start()
        {
            BindPlayer();
            if (GameManager.Instance != null)
            {
                OnBossDefeated -= GameManager.Instance.MarkBossDefeated;
                OnBossDefeated += GameManager.Instance.MarkBossDefeated;
            }
        }

        private void OnDestroy()
        {
            if (playerStats != null)
            {
                playerStats.OnPlayerDied -= HandlePlayerDied;
            }
            if (GameManager.Instance != null)
            {
                OnBossDefeated -= GameManager.Instance.MarkBossDefeated;
            }
        }

        private void BindPlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerTransform = player.transform;
                playerStats = player.GetComponent<PlayerStats>();
                if (playerStats != null)
                {
                    playerStats.OnPlayerDied -= HandlePlayerDied;
                    playerStats.OnPlayerDied += HandlePlayerDied;
                }
            }
        }

        public void ConfigureArena(
            GameObject[] barriers,
            GameObject[] mistZones,
            Collider2D triggerCol,
            Vector2 camMin,
            Vector2 camMax,
            Vector2 origCamMin,
            Vector2 origCamMax,
            float customArenaFloorY = -9999f)
        {
            EnsureBossInitialized();
            arenaBarriers = barriers;
            phase2MistZones = mistZones;
            arenaTriggerCollider = triggerCol;
            arenaCamMin = camMin;
            arenaCamMax = camMax;
            defaultCamMin = origCamMin;
            defaultCamMax = origCamMax;
            if (customArenaFloorY > -9000f) arenaFloorY = customArenaFloorY;

            SetArenaObjectsActive(arenaBarriers, false);
            SetArenaObjectsActive(phase2MistZones, false);
        }

        public void StartCombat()
        {
            if (isDead || isCombatActive) return;

            BindPlayer();
            isCombatActive = true;
            currentPhase = BossPhase.Phase1;
            SetArenaObjectsActive(arenaBarriers, true);
            SetArenaObjectsActive(phase2MistZones, false);

            if (CameraFollow2D.Instance != null)
            {
                CameraFollow2D.Instance.SetBounds(arenaCamMin, arenaCamMax);
            }

            if (Application.isPlaying)
            {
                if (combatCoroutine != null) StopCoroutine(combatCoroutine);
                combatCoroutine = StartCoroutine(CombatLoopRoutine());
            }
        }

        public void ResetBoss()
        {
            if (isDead) return;

            if (combatCoroutine != null)
            {
                StopCoroutine(combatCoroutine);
                combatCoroutine = null;
            }

            isCombatActive = false;
            isExecutingAttack = false;
            currentPhase = BossPhase.Phase1;
            currentHealth = maxHealth;
            attackToggle = 0;

            transform.position = initialPosition;
            transform.localScale = Vector3.one;
            if (rb != null)
            {
                rb.gravityScale = 3f;
                rb.linearVelocity = Vector2.zero;
            }
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.white;
            }

            SetArenaObjectsActive(arenaBarriers, false);
            SetArenaObjectsActive(phase2MistZones, false);

            if (arenaTriggerCollider != null)
            {
                arenaTriggerCollider.enabled = true;
            }

            if (CameraFollow2D.Instance != null)
            {
                CameraFollow2D.Instance.SetBounds(defaultCamMin, defaultCamMax);
            }
        }

        private void HandlePlayerDied()
        {
            if (isCombatActive && !isDead)
            {
                ResetBoss();
            }
        }

        public override void TakeDamage(float amount, Vector2 hitDirection)
        {
            EnsureBossInitialized();
            if (isDead) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);

            if (Application.isPlaying)
            {
                StartCoroutine(FlashDamageRoutine());
            }

            EvaluatePhaseTransition();

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        private void EvaluatePhaseTransition()
        {
            float ratio = currentHealth / maxHealth;

            if (ratio <= 0.33f && currentPhase != BossPhase.Phase3)
            {
                EnterPhase3();
            }
            else if (ratio <= 0.66f && ratio > 0.33f && currentPhase == BossPhase.Phase1)
            {
                EnterPhase2();
            }
        }

        private void EnterPhase2()
        {
            currentPhase = BossPhase.Phase2;
            SetArenaObjectsActive(phase2MistZones, true);
            EmitTransitionPulse();
        }

        private void EnterPhase3()
        {
            currentPhase = BossPhase.Phase3;
            SetArenaObjectsActive(phase2MistZones, true);
            EmitTransitionPulse();
        }

        private void EmitTransitionPulse()
        {
            CameraFollow2D.Instance?.TriggerShake(0.22f, 0.28f);

            if (playerTransform != null)
            {
                Vector2 pushDir = (playerTransform.position - transform.position).normalized;
                if (Mathf.Abs(pushDir.x) < 0.2f) pushDir.x = 1f;
                Rigidbody2D playerRb = playerTransform.GetComponent<Rigidbody2D>();
                if (playerRb != null)
                {
                    playerRb.linearVelocity = new Vector2(Mathf.Sign(pushDir.x) * 11f, 6f);
                }
            }
        }

        private IEnumerator CombatLoopRoutine()
        {
            yield return new WaitForSeconds(0.6f);

            while (isCombatActive && !isDead)
            {
                int attacksInChain = (currentPhase >= BossPhase.Phase2) ? 2 : 1;
                float recovery = (currentPhase == BossPhase.Phase1) ? 1.2f : 0.85f;

                for (int i = 0; i < attacksInChain; i++)
                {
                    if (!isCombatActive || isDead) yield break;

                    yield return ExecuteNextAttackRoutine();
                    if (i < attacksInChain - 1)
                    {
                        yield return new WaitForSeconds(0.3f);
                    }
                }

                yield return new WaitForSeconds(recovery);
            }
        }

        private IEnumerator ExecuteNextAttackRoutine()
        {
            isExecutingAttack = true;
            float speedMult = (currentPhase == BossPhase.Phase3) ? 1.25f : 1f;
            int projectileCount = (currentPhase == BossPhase.Phase3) ? 6 : 4;

            int patternCount = (currentPhase == BossPhase.Phase3) ? 3 : 2;
            int choice = attackToggle % patternCount;
            attackToggle++;

            if (animator != null) animator.SetBool("IsAttacking", true);

            if (choice == 0)
            {
                yield return ClawSwipeRoutine(speedMult);
            }
            else if (choice == 1)
            {
                yield return ProjectileRainRoutine(projectileCount, speedMult);
            }
            else
            {
                yield return AbyssalSlamRoutine(speedMult);
            }

            if (animator != null) animator.SetBool("IsAttacking", false);
            isExecutingAttack = false;
        }

        private IEnumerator ClawSwipeRoutine(float speedMult)
        {
            float dirX = 1f;
            if (playerTransform != null)
            {
                dirX = playerTransform.position.x >= transform.position.x ? 1f : -1f;
            }

            yield return TelegraphRoutine(new Color(1f, 0.25f, 0.2f, 1f), new Vector3(1.18f, 0.9f, 1f));
            if (!isCombatActive || isDead) yield break;

            float timer = 0f;
            float duration = 0.7f / speedMult;
            while (timer < duration && !isDead && isCombatActive)
            {
                rb.linearVelocity = new Vector2(dirX * swipeSpeed * speedMult, rb.linearVelocity.y);
                float clampedX = Mathf.Clamp(transform.position.x, arenaMinXMaxX.x, arenaMinXMaxX.y);
                if (Mathf.Abs(transform.position.x - clampedX) > 0.01f)
                {
                    transform.position = new Vector3(clampedX, transform.position.y, transform.position.z);
                    break;
                }
                timer += Time.deltaTime;
                yield return null;
            }

            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        private IEnumerator ProjectileRainRoutine(int count, float speedMult)
        {
            // Advertencia visual previa en el cielo de la arena
            GameObject[] warnings = new GameObject[count];
            float[] spawnXs = new float[count];
            float minX = arenaMinXMaxX.x + 1.5f;
            float maxX = arenaMinXMaxX.y - 1.5f;

            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? (float)i / (count - 1) : 0.5f;
                spawnXs[i] = Mathf.Lerp(minX, maxX, t) + UnityEngine.Random.Range(-0.6f, 0.6f);

                GameObject warn = GameObject.CreatePrimitive(PrimitiveType.Quad);
                warn.name = "RainWarning";
                warn.transform.position = new Vector3(spawnXs[i], arenaFloorY + 6.5f, 0f);
                warn.transform.localScale = new Vector3(0.45f, 1.5f, 1f);
                DestroyImmediate(warn.GetComponent<Collider>());
                Renderer r = warn.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial.color = new Color(0.95f, 0.2f, 0.4f, 0.7f);
                warnings[i] = warn;
            }

            yield return TelegraphRoutine(new Color(0.85f, 0.2f, 1f, 1f), new Vector3(1.1f, 1.15f, 1f));

            foreach (var w in warnings)
            {
                if (w != null) Destroy(w);
            }

            if (!isCombatActive || isDead) yield break;

            for (int i = 0; i < count; i++)
            {
                SpawnDarkRainProjectile(new Vector3(spawnXs[i], arenaFloorY + 7.5f, 0f), 10.5f * speedMult);
            }
        }

        private IEnumerator AbyssalSlamRoutine(float speedMult)
        {
            yield return TelegraphRoutine(new Color(1f, 0.1f, 0.1f, 1f), new Vector3(1.25f, 0.85f, 1f));
            if (!isCombatActive || isDead) yield break;

            // Salto hacia arriba sobre Lúmen
            float targetX = playerTransform != null ? Mathf.Clamp(playerTransform.position.x, arenaMinXMaxX.x, arenaMinXMaxX.y) : transform.position.x;
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;

            float ascendTime = 0.35f / speedMult;
            Vector3 startPos = transform.position;
            Vector3 apexPos = new Vector3(targetX, arenaFloorY + 7f, 0f);
            float t = 0f;

            while (t < ascendTime && !isDead && isCombatActive)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(startPos, apexPos, t / ascendTime);
                yield return null;
            }

            yield return new WaitForSeconds(0.15f);

            // Caída Abisal vertical
            rb.linearVelocity = Vector2.down * (abyssalSlamSpeed * speedMult);
            float slamTimer = 0f;
            while (transform.position.y > arenaFloorY + 0.1f && slamTimer < 0.8f && !isDead)
            {
                slamTimer += Time.deltaTime;
                yield return null;
            }

            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = 3f;
            CameraFollow2D.Instance?.TriggerShake(0.2f, 0.3f);
        }

        private IEnumerator TelegraphRoutine(Color alertColor, Vector3 alertScale)
        {
            if (animator != null) animator.SetBool("IsTelegraphing", true);
            Color originalColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
            Vector3 originalScale = transform.localScale;

            if (spriteRenderer != null) spriteRenderer.color = alertColor;
            transform.localScale = alertScale;

            yield return new WaitForSeconds(telegraphDuration);

            if (animator != null) animator.SetBool("IsTelegraphing", false);
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
            transform.localScale = originalScale;
        }

        private void SpawnDarkRainProjectile(Vector3 pos, float fallSpeed)
        {
            GameObject projObj = new GameObject("DarkRain_Projectile");
            projObj.transform.position = pos;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Quad);
            visual.name = "Visual";
            visual.transform.SetParent(projObj.transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = new Vector3(0.4f, 0.9f, 1f);
            DestroyImmediate(visual.GetComponent<Collider>());
            Renderer r = visual.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial.color = new Color(0.5f, 0.1f, 0.65f, 1f);

            Rigidbody2D projRb = projObj.AddComponent<Rigidbody2D>();
            projRb.gravityScale = 0f;

            BoxCollider2D col = projObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.4f, 0.9f);
            col.isTrigger = true;

            DarkRainProjectile proj = projObj.AddComponent<DarkRainProjectile>();
            proj.Initialize(fallSpeed);
        }

        protected override void Die()
        {
            if (isDead) return;
            isDead = true;
            isCombatActive = false;

            if (combatCoroutine != null)
            {
                StopCoroutine(combatCoroutine);
                combatCoroutine = null;
            }

            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
            if (rb != null) rb.linearVelocity = Vector2.zero;

            // Limpiar arena (barreras, nieblas y cámara)
            SetArenaObjectsActive(arenaBarriers, false);
            SetArenaObjectsActive(phase2MistZones, false);
            if (CameraFollow2D.Instance != null)
            {
                CameraFollow2D.Instance.SetBounds(defaultCamMin, defaultCamMax);
                CameraFollow2D.Instance.TriggerShake(0.35f, 0.4f);
            }

            // Notificar victoria
            AudioManager.Instance?.PlayBossDefeated();
            OnBossDefeated?.Invoke();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.MarkBossDefeated();
            }

            if (Application.isPlaying)
            {
                StartCoroutine(DefeatHitstopAndDestroyRoutine());
            }
            else
            {
                Time.timeScale = 1f;
                DestroyImmediate(gameObject);
            }
        }

        private IEnumerator DefeatHitstopAndDestroyRoutine()
        {
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(0.15f);
            Time.timeScale = 1f;
            Destroy(gameObject, 0.25f);
        }

        private static void SetArenaObjectsActive(GameObject[] objects, bool active)
        {
            if (objects == null) return;
            foreach (var obj in objects)
            {
                if (obj != null) obj.SetActive(active);
            }
        }
    }
}
