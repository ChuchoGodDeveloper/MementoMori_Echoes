using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Arquetipo Summoner: invoca hasta maxActiveMinions esbirros y los elimina en cascada al morir.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class CinderBroodmother : EnemyBase
    {
        [Header("Matriz de Ceniza (Invocador)")]
        [SerializeField] private float moveSpeed = 2.4f;
        [SerializeField] private float detectionRange = 9.0f;
        [SerializeField] private float summonCooldown = 3.5f;
        [SerializeField] private float telegraphDuration = 0.5f;
        [SerializeField] private int maxActiveMinions = 3;
        [SerializeField] private ShadowSpawnling minionPrefab;

        private readonly List<ShadowSpawnling> activeMinions = new List<ShadowSpawnling>();
        private Func<Vector3, ShadowSpawnling> minionFactory;
        private Transform playerTransform;
        private float nextSummonTime = 0f;
        private bool isTelegraphing = false;
        private bool initialized = false;

        public EnemyArchetypeRole Role => statsProfile != null ? statsProfile.role : EnemyArchetypeRole.Summoner;
        public int MaxActiveMinions => maxActiveMinions;
        public IReadOnlyList<ShadowSpawnling> ActiveMinions => activeMinions;

        public event Action<CinderBroodmother, ShadowSpawnling> OnMinionSummoned;

        protected override void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            maxHealth = 85f;
            contactDamage = 12f;
            base.Awake();
            if (statsProfile == null)
            {
                postureSystem?.SetMaxPosture(60f);
            }
            else
            {
                moveSpeed = statsProfile.moveSpeed;
                detectionRange = statsProfile.detectionRange;
                summonCooldown = statsProfile.attackCooldown;
                telegraphDuration = statsProfile.telegraphDuration;
            }
        }

        public void SetMinionFactory(Func<Vector3, ShadowSpawnling> factory)
        {
            minionFactory = factory;
        }

        protected override void Update()
        {
            base.Update();
            CleanupDeadMinions();
            if (isDead || IsGuardBroken) return;

            if (playerTransform == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerTransform = player.transform;
                if (playerTransform == null) return;
            }

            eliteModifier?.TickEliteAffixes(Time.deltaTime, playerTransform);

            float dist = Vector2.Distance(transform.position, playerTransform.position);
            if (dist <= detectionRange && !isTelegraphing)
            {
                float cdMult = eliteModifier != null ? eliteModifier.CooldownMultiplier : 1f;
                if (activeMinions.Count < maxActiveMinions && Time.time >= nextSummonTime)
                {
                    nextSummonTime = Time.time + (summonCooldown * cdMult);
                    StartCoroutine(SummonRoutine());
                }
                else if (rb != null)
                {
                    float away = transform.position.x >= playerTransform.position.x ? 1f : -1f;
                    float speedMult = eliteModifier != null ? eliteModifier.SpeedMultiplier : 1f;
                    rb.linearVelocity = new Vector2(away * (moveSpeed * 0.5f * speedMult), rb.linearVelocity.y);
                }
            }
        }

        private IEnumerator SummonRoutine()
        {
            isTelegraphing = true;
            stateMachine.ChangeState(EnemyStateId.Telegraph);
            yield return new WaitForSeconds(telegraphDuration);

            if (!isDead && !IsGuardBroken)
            {
                stateMachine.ChangeState(EnemyStateId.Attack);
                SummonMinion();
                stateMachine.ChangeState(EnemyStateId.Recover);
            }
            isTelegraphing = false;
        }

        public ShadowSpawnling SummonMinion()
        {
            EnsureInitialized();
            CleanupDeadMinions();
            if (isDead || activeMinions.Count >= maxActiveMinions) return null;

            Vector3 spawnPos = transform.position + new Vector3(facingDirection * 1.2f, 0.1f, 0f);
            ShadowSpawnling minion;

            if (minionFactory != null)
            {
                minion = minionFactory(spawnPos);
            }
            else if (minionPrefab != null)
            {
                minion = Instantiate(minionPrefab, spawnPos, Quaternion.identity);
            }
            else
            {
                var go = new GameObject("ShadowSpawnling_Runtime");
                go.transform.position = spawnPos;
                go.AddComponent<BoxCollider2D>();
                go.AddComponent<Rigidbody2D>();
                minion = go.AddComponent<ShadowSpawnling>();
                minion.EnsureInitialized();
            }

            if (minion != null)
            {
                minion.OnDied += HandleMinionDied;
                activeMinions.Add(minion);
                OnMinionSummoned?.Invoke(this, minion);
            }

            return minion;
        }

        public void CleanupDeadMinions()
        {
            for (int i = activeMinions.Count - 1; i >= 0; i--)
            {
                if (activeMinions[i] == null || activeMinions[i].IsDead)
                {
                    activeMinions.RemoveAt(i);
                }
            }
        }

        public void KillAllMinions()
        {
            for (int i = activeMinions.Count - 1; i >= 0; i--)
            {
                var minion = activeMinions[i];
                if (minion != null && !minion.IsDead)
                {
                    minion.OnDied -= HandleMinionDied;
                    minion.ForceKillFromMaster();
                }
            }
            activeMinions.Clear();
        }

        private void HandleMinionDied(EnemyBase deadMinion)
        {
            if (deadMinion is ShadowSpawnling spawnling)
            {
                spawnling.OnDied -= HandleMinionDied;
                activeMinions.Remove(spawnling);
            }
        }

        protected override void Die()
        {
            KillAllMinions();
            base.Die();
        }
    }
}
