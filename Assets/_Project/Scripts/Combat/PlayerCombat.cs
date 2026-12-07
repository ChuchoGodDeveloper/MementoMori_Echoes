using System;
using UnityEngine;
using MementoMori.Player;
using MementoMori.Environment;
using MementoMori.Core;
using MementoMori.Persistence;

namespace MementoMori.Combat
{
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Guadaña de Cristal (Combo Rápido 3 Cortes)")]
        [SerializeField] private float scytheDamage = 25f;
        [SerializeField] private float scytheRange = 1.6f;
        [SerializeField] private float scytheCooldown = 0.13f;
        [SerializeField] private float finisherCooldown = 0.21f;
        [SerializeField] private float comboResetWindow = 0.75f;
        [SerializeField] private float attackBufferTime = 0.22f;
        [SerializeField] private float manaGainOnHit = 15f;
        [SerializeField] private Transform attackPoint;
        [SerializeField] private LayerMask enemyLayers;
        [SerializeField] private Sprite[] scytheSlashSprites;

        public Sprite[] ScytheSlashSprites => scytheSlashSprites;

        public void ConfigureScytheSprites(params Sprite[] sprites)
        {
            scytheSlashSprites = sprites;
        }

        private float lastAttackTime = -10f;
        private float currentAttackCooldown = 0.13f;
        private float attackBufferCounter = 0f;
        private int comboStep = 0;

        [Header("Orbe de Luz (Proyectil Místico)")]
        [SerializeField] private GameObject lightOrbPrefab;
        [SerializeField] private Transform firePoint;
        [SerializeField] private float orbManaCost = 20f;
        [SerializeField] private float orbCooldown = 0.22f;
        private float lastOrbTime = -10f;

        [Header("Parry Táctico (Reflejo, Aturdimiento y Riposte)")]
        [SerializeField] private float parryWindow = 0.25f;
        [SerializeField] private float parryCooldown = 0.50f;
        [SerializeField] private float parryManaReward = 25f;
        private float parryTimer = 0f;
        private float lastParryTime = -10f;
        private float parryRiposteTimer = 0f;

        [Header("Desgarro de Memoria (AbilityId.MemoryRend)")]
        [SerializeField] private float memoryRendManaCost = 35f;
        [SerializeField] private float memoryRendCooldown = 1.2f;
        [SerializeField] private float memoryRendDamage = 45f;
        [SerializeField] private float memoryRendRange = 2.6f;
        [SerializeField] private float memoryRendPostureDamage = 40f;
        private float lastMemoryRendTime = -10f;

        [Header("Progresión")]
        [SerializeField] private bool enforceAbilityProgression = true;

        private PlayerController2D controller;
        private PlayerStats stats;
        private PlayerInputReader inputReader;
        private SpriteRenderer spriteRenderer;
        private bool isHitstopActive = false;
        private float baseManaGainOnHit = -1f;
        private float bonusRiposteMultiplier = 0f;
        private float postureDamageMultiplier = 1f;
        private bool hasPiercingOrb = false;
        private float orbDamageMultiplier = 1f;

        public event Action OnMemoryRendExecuted;
        public event Action<AbilityId, string> OnLockedAbilityAttempted;

        public bool EnforceAbilityProgression { get => enforceAbilityProgression; set => enforceAbilityProgression = value; }
        public float ScytheDamage => scytheDamage;
        public float ManaGainOnHit => manaGainOnHit;
        public float BonusRiposteMultiplier => bonusRiposteMultiplier;
        public float PostureDamageMultiplier => postureDamageMultiplier;
        public bool HasPiercingOrb => hasPiercingOrb;
        public float OrbDamageMultiplier => orbDamageMultiplier;
        public GameObject LastScytheVisualSpawned { get; private set; }

        public void ApplyEchoModifiers(
            float bonusScytheManaGain,
            float extraRiposteMultiplier,
            float postureMultiplier,
            bool piercingOrb,
            float orbDmgMultiplier)
        {
            if (baseManaGainOnHit < 0f) baseManaGainOnHit = manaGainOnHit;
            manaGainOnHit = Mathf.Max(0f, baseManaGainOnHit + bonusScytheManaGain);
            bonusRiposteMultiplier = Mathf.Max(0f, extraRiposteMultiplier);
            postureDamageMultiplier = Mathf.Max(0.1f, postureMultiplier);
            hasPiercingOrb = piercingOrb;
            orbDamageMultiplier = Mathf.Max(0.1f, orbDmgMultiplier);
        }
        public float OrbManaCost => orbManaCost;
        public float MemoryRendManaCost => memoryRendManaCost;
        public float MemoryRendCooldown => memoryRendCooldown;
        public int ComboStep => comboStep;
        public bool IsHitstopActive => isHitstopActive;
        public bool IsParrying => parryTimer > 0f;
        public bool HasParryRiposte => parryRiposteTimer > 0f;
        public float ScytheCooldown => scytheCooldown;

        public bool IsAbilityUnlocked(AbilityId ability)
        {
            if (ability == AbilityId.Scythe) return true;
            if (!enforceAbilityProgression || GameSaveManager.Instance == null) return true;
            return GameSaveManager.Instance.State.HasAbility(ability);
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
            if (controller == null) controller = GetComponent<PlayerController2D>();
            if (stats == null) stats = GetComponent<PlayerStats>();
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (stats != null) stats.InitStats();
        }

        private void Update()
        {
            StepCombatInput(Time.deltaTime);
        }

        public bool StepCombatInput(float deltaTime)
        {
            EnsureComponents();

            if ((stats != null && (stats.IsDead || stats.IsChannelingHeal))
                || (controller != null && controller.IsStaggered)
                || MementoMori.UI.DialogueUIController.IsAnyDialogueOpen) return false;

            // Actualizar ventana de Parry y Riposte
            if (parryRiposteTimer > 0f)
            {
                parryRiposteTimer -= deltaTime;
            }
            if (parryTimer > 0f)
            {
                parryTimer -= deltaTime;
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = parryTimer > 0f ? new Color(0.45f, 0.95f, 1f, 1f) : Color.white;
                }
            }

            // Resetear combo si pasó demasiado tiempo
            if (comboStep > 0 && Time.time > lastAttackTime + comboResetWindow)
            {
                comboStep = 0;
            }

            PlayerInputFrame frame = ReadCurrentInputFrame();
            bool executedScythe = false;

            // Input de Parry (puede cancelar ataque o dash)
            bool parryPressed = inputReader != null ? inputReader.ConsumeParryPressed() : frame.ParryPressed;
            if (parryPressed && Time.time >= lastParryTime + parryCooldown && IsAbilityUnlocked(AbilityId.Parry))
            {
                if (controller != null && controller.IsDashing) controller.EndDashEarly();
                TriggerParry();
            }

            // Input buffering para combo fluido de 3 cortes o Dash-Strike
            bool scythePressed = inputReader != null ? inputReader.ConsumeScythePressed() : frame.ScythePressed;
            if (scythePressed && IsAbilityUnlocked(AbilityId.Scythe))
            {
                attackBufferCounter = attackBufferTime;
            }
            else if (attackBufferCounter > 0f)
            {
                attackBufferCounter -= deltaTime;
            }

            if (attackBufferCounter > 0f && Time.time >= lastAttackTime + currentAttackCooldown)
            {
                attackBufferCounter = 0f;
                if (controller != null && controller.IsDashing)
                {
                    controller.EndDashEarly();
                }
                PerformScytheSlash();
                executedScythe = true;
            }

            // Orbe de Luz direccional - puede encadenarse tras corte
            bool orbPressed = inputReader != null ? inputReader.ConsumeLightOrbPressed() : frame.LightOrbPressed;
            if (orbPressed && Time.time >= lastOrbTime + orbCooldown)
            {
                if (controller != null && controller.IsDashing) controller.EndDashEarly();
                CastLightOrb();
            }

            // Desgarro de Memoria (AbilityId.MemoryRend)
            bool rendPressed = inputReader != null ? inputReader.ConsumeMemoryRendPressed() : frame.MemoryRendPressed;
            if (rendPressed)
            {
                if (controller != null && controller.IsDashing) controller.EndDashEarly();
                PerformMemoryRend();
            }

            return executedScythe;
        }

        private PlayerInputFrame ReadCurrentInputFrame()
        {
            if (inputReader != null)
            {
                return inputReader.ReadFrame();
            }

            return PlayerInputReader.EvaluateProfileKeys(
                ControlProfile.KeyboardMouse,
                Input.GetKey,
                Input.GetKeyDown,
                Input.GetMouseButtonDown,
                0f,
                0f,
                false,
                false,
                false);
        }

        private void SpawnScytheSpriteArc(Vector2 origin, int facing)
        {
            if (scytheSlashSprites == null || scytheSlashSprites.Length == 0) return;
            Sprite chosen = scytheSlashSprites[comboStep % scytheSlashSprites.Length];
            if (chosen == null) return;

            GameObject slashGo = new GameObject("ScytheSlash_Visual");
            slashGo.transform.position = new Vector3(origin.x, origin.y, 0f);
            slashGo.transform.localScale = new Vector3(facing * 1.4f, 1.4f, 1f);
            slashGo.transform.rotation = Quaternion.Euler(0f, 0f, facing * 28f);
            SpriteRenderer sr = slashGo.AddComponent<SpriteRenderer>();
            sr.sprite = chosen;
            sr.color = Color.white;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = 6;
            LastScytheVisualSpawned = slashGo;
            if (Application.isPlaying)
            {
                StartCoroutine(AnimateScytheArcRoutine(slashGo.transform, facing, 0.20f));
                Destroy(slashGo, 0.20f);
            }
        }

        private System.Collections.IEnumerator AnimateScytheArcRoutine(Transform arcTransform, int facing, float duration)
        {
            float elapsed = 0f;
            float startAngle = facing * 34f;
            float endAngle = -facing * 42f;
            while (arcTransform != null && elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                arcTransform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(startAngle, endAngle, t));
                yield return null;
            }
        }

        public void TriggerParry()
        {
            EnsureComponents();
            lastParryTime = Time.time;
            parryTimer = parryWindow;
            AudioManager.Instance?.PlayScytheSlash();
        }

        public void OnParrySuccess(GameObject attacker)
        {
            EnsureComponents();
            parryTimer = 0f;
            parryRiposteTimer = 1.0f;
            lastParryTime = Time.time - parryCooldown;
            lastAttackTime = Time.time - scytheCooldown;
            lastOrbTime = Time.time - orbCooldown;
            currentAttackCooldown = scytheCooldown;
            if (spriteRenderer != null) spriteRenderer.color = Color.white;

            if (stats != null)
            {
                stats.AddMana(parryManaReward);
                stats.Posture?.ReducePosture(30f);
            }

            if (attacker != null)
            {
                if (attacker.TryGetComponent<MementoMori.Enemies.EnemyBase>(out var enemy))
                {
                    enemy.Stun(1.0f);
                }
                if (attacker.TryGetComponent<PostureSystem>(out var enemyPosture))
                {
                    enemyPosture.AddPostureDamage(45f);
                }
            }

            VFXManager.Instance?.SpawnHitSparks(transform.position);
            AudioManager.Instance?.PlayCheckpointOrFragment();
            CameraFollow2D.Instance?.TriggerShake(0.12f, 0.2f);
            TriggerHitstop(0.06f);
        }

        public void CancelAttack()
        {
            attackBufferCounter = 0f;
            currentAttackCooldown = scytheCooldown;
            lastAttackTime = Time.time - scytheCooldown;
        }

        public bool PerformScytheSlash()
        {
            EnsureComponents();
            lastAttackTime = Time.time;

            comboStep = (comboStep % 3) + 1;
            currentAttackCooldown = (comboStep == 3) ? finisherCooldown : scytheCooldown;

            bool isDashStrike = controller != null && controller.RecentlyDashed;
            float damageMultiplier = (comboStep == 3) ? 1.35f : (isDashStrike ? 1.25f : 1f);
            if (parryRiposteTimer > 0f)
            {
                damageMultiplier *= (1.5f + bonusRiposteMultiplier);
                parryRiposteTimer = 0f;
            }
            float activeRange = (comboStep == 3 || isDashStrike) ? scytheRange * 1.18f : scytheRange;

            PlayerInputFrame frame = ReadCurrentInputFrame();
            bool attackDown = frame.DownHeld && controller != null && !controller.IsGrounded;
            bool attackUp = frame.UpHeld;

            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null)
            {
                if (attackDown) anim.SetTrigger("AttackDown");
                else if (attackUp) anim.SetTrigger("AttackUp");
                else anim.SetTrigger("AttackH");
            }
            AudioManager.Instance?.PlayScytheSlash();

            int facing = controller != null ? controller.FacingDirection : 1;
            Vector2 slashDir = new Vector2(facing, 0f);
            Vector2 origin = (Vector2)transform.position + slashDir * 1.0f;

            if (attackDown)
            {
                origin = (Vector2)transform.position + Vector2.down * 0.9f;
                slashDir = Vector2.down;
            }
            else if (attackUp)
            {
                origin = (Vector2)transform.position + Vector2.up * 1.1f;
                slashDir = Vector2.up;
            }
            else if (attackPoint != null)
            {
                origin = (Vector2)transform.position + new Vector2(Mathf.Abs(attackPoint.localPosition.x) * facing, attackPoint.localPosition.y);
            }

            VFXManager.Instance?.SpawnSlashTrail(origin, slashDir);
            SpawnScytheSpriteArc(origin, facing);
            if (TryGetComponent<ProceduralSpriteAnimator>(out var procAnim))
            {
                procAnim.TriggerAttackLunge(facing);
            }

            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, activeRange);
            bool hitAnyTarget = false;

            foreach (var col in hits)
            {
                if (col == null || col.gameObject == gameObject) continue;

                if (col.TryGetComponent<IDamageable>(out var target))
                {
                    Vector2 hitDir = (col.transform.position - transform.position).normalized;
                    target.TakeDamage(scytheDamage * damageMultiplier, hitDir);
                    VFXManager.Instance?.SpawnHitSparks(col.transform.position);
                    hitAnyTarget = true;
                }

                if (col == null) continue;

                if (col.TryGetComponent<ISwitchTarget>(out var sw))
                {
                    sw.ActivateSwitch();
                    hitAnyTarget = true;
                }
            }

            if (attackDown && hitAnyTarget && controller != null)
            {
                controller.PogoBounce(13f);
            }

            if (hitAnyTarget)
            {
                if (stats != null) stats.AddMana(manaGainOnHit);
                lastOrbTime = Mathf.Min(lastOrbTime, Time.time - orbCooldown);
                AudioManager.Instance?.PlayHit();
                VFXManager.Instance?.SpawnHitSparks(origin);
                CameraFollow2D.Instance?.TriggerShake(0.07f, 0.1f);
                TriggerHitstop(0.045f);
            }

            return hitAnyTarget;
        }

        public Vector2 GetAimDirection()
        {
            EnsureComponents();
            PlayerInputFrame frame = ReadCurrentInputFrame();
            if (frame.UpHeld)
            {
                return Vector2.up;
            }
            if (frame.DownHeld && controller != null && !controller.IsGrounded)
            {
                return Vector2.down;
            }
            int facing = controller != null ? controller.FacingDirection : 1;
            return new Vector2(facing, 0f);
        }

        public GameObject CastLightOrb(Vector2? directionOverride = null)
        {
            EnsureComponents();
            if (!IsAbilityUnlocked(AbilityId.LightOrb))
            {
                OnLockedAbilityAttempted?.Invoke(AbilityId.LightOrb, "Orbe de Luz sellado — Encuentra su Reliquia en las Cavernas");
                return null;
            }
            if (stats == null || !stats.TryConsumeMana(orbManaCost))
            {
                return null;
            }

            lastOrbTime = Time.time;
            lastAttackTime = Time.time - scytheCooldown;
            currentAttackCooldown = scytheCooldown;
            AudioManager.Instance?.PlayLightOrb();

            Animator anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetTrigger("CastOrb");

            Vector2 direction = (directionOverride ?? GetAimDirection()).normalized;
            Vector3 offset = firePoint != null
                ? new Vector3(Mathf.Abs(firePoint.localPosition.x) * direction.x, firePoint.localPosition.y + direction.y * 0.7f, 0f)
                : (Vector3)(direction * 0.9f);
            Vector2 spawnPos = transform.position + offset;

            if (lightOrbPrefab != null)
            {
                GameObject orbObj = Instantiate(lightOrbPrefab, spawnPos, Quaternion.identity);
                LightOrbProjectile orb = orbObj.GetComponent<LightOrbProjectile>();
                if (orb != null)
                {
                    orb.ConfigureModifiers(hasPiercingOrb, orbDamageMultiplier);
                    orb.Initialize(direction);
                }
                return orbObj;
            }
            else
            {
                GameObject orbObj = CreateCleanRuntimeOrb(spawnPos, direction);
                if (orbObj != null && orbObj.TryGetComponent<LightOrbProjectile>(out var orb))
                {
                    orb.ConfigureModifiers(hasPiercingOrb, orbDamageMultiplier);
                }
                return orbObj;
            }
        }

        public bool CanPerformMemoryRend()
        {
            EnsureComponents();
            if (!IsAbilityUnlocked(AbilityId.MemoryRend)) return false;
            if (stats == null || stats.IsDead || stats.IsChannelingHeal) return false;
            if (Time.time < lastMemoryRendTime + memoryRendCooldown) return false;
            return stats.CurrentMana >= memoryRendManaCost;
        }

        public bool PerformMemoryRend()
        {
            if (!CanPerformMemoryRend()) return false;
            if (!stats.TryConsumeMana(memoryRendManaCost)) return false;

            lastMemoryRendTime = Time.time;
            int facing = controller != null ? controller.FacingDirection : 1;
            Vector2 dir = new Vector2(facing, 0f);
            Vector2 origin = (Vector2)transform.position + dir * (memoryRendRange * 0.5f);

            VFXManager.Instance?.SpawnSlashTrail(origin, dir);
            AudioManager.Instance?.PlayScytheSlash();
            CameraFollow2D.Instance?.TriggerShake(0.11f, 0.18f);

            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, memoryRendRange * 0.55f);
            foreach (var col in hits)
            {
                if (col == null || col.gameObject == gameObject) continue;

                Vector2 hitDir = (col.transform.position - transform.position).normalized;
                if (col.TryGetComponent<MementoMori.Enemies.EnemyBase>(out var enemy))
                {
                    enemy.TakeHit(new MementoMori.Enemies.DamageContext
                    {
                        Damage = memoryRendDamage,
                        PostureDamage = memoryRendPostureDamage * postureDamageMultiplier,
                        HitDirection = hitDir,
                        IsMemoryRend = true,
                        BypassesShield = true
                    });
                    if (!enemy.IsDead)
                    {
                        enemy.Stun(0.8f);
                    }
                    continue;
                }

                if (col.TryGetComponent<PostureSystem>(out var targetPosture))
                {
                    targetPosture.AddPostureDamage(memoryRendPostureDamage);
                }

                if (col.TryGetComponent<IDamageable>(out var target))
                {
                    target.TakeDamage(memoryRendDamage, hitDir);
                }
            }

            OnMemoryRendExecuted?.Invoke();
            return true;
        }

        public GameObject CreateCleanRuntimeOrb(Vector2 spawnPos, Vector2 direction)
        {
            GameObject orbObj = new GameObject("LightOrb_Projectile");
            orbObj.transform.position = spawnPos;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Quad);
            visual.name = "Visual";
            visual.transform.SetParent(orbObj.transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = Vector3.one * 0.45f;
            DestroyImmediate(visual.GetComponent<Collider>());
            var rend = visual.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial.color = new Color(0.2f, 0.85f, 1f, 1f);

            Rigidbody2D orbRb = orbObj.AddComponent<Rigidbody2D>();
            orbRb.gravityScale = 0f;

            CircleCollider2D col = orbObj.AddComponent<CircleCollider2D>();
            col.radius = 0.25f;
            col.isTrigger = true;

            LightOrbProjectile orb = orbObj.AddComponent<LightOrbProjectile>();
            orb.Initialize(direction);

            return orbObj;
        }

        public void TriggerHitstop(float duration = 0.045f)
        {
            if (isHitstopActive) return;

            if (Application.isPlaying)
            {
                StartCoroutine(HitstopRoutine(duration));
            }
            else
            {
                Time.timeScale = 1f;
                isHitstopActive = false;
            }
        }

        public void ResetHitstop()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            isHitstopActive = false;
        }

        private System.Collections.IEnumerator HitstopRoutine(float duration)
        {
            isHitstopActive = true;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = 1f;
            isHitstopActive = false;
        }

        private void OnDisable()
        {
            if (isHitstopActive || Time.timeScale != 1f)
            {
                Time.timeScale = 1f;
                isHitstopActive = false;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Vector2 origin = attackPoint != null ? (Vector2)attackPoint.position : (Vector2)transform.position + Vector2.right;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(origin, scytheRange);
        }
    }
}
