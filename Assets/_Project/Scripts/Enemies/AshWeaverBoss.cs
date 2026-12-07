using System;
using System.Collections.Generic;
using UnityEngine;

namespace MementoMori.Enemies
{
    /// <summary>
    /// Jefa de Invocación y Proyectiles: La Tejedora de Ceniza (3 fases).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class AshWeaverBoss : BossBase
    {
        [Header("La Tejedora de Ceniza")]
        [SerializeField] private Vector3[] arenaAnchors =
        {
            new Vector3(-6f, 2f, 0f),
            new Vector3(0f, 3.5f, 0f),
            new Vector3(6f, 2f, 0f)
        };
        [SerializeField] private int maxPhase2Minions = 2;

        private readonly List<ShadowSpawnling> activeMinions = new List<ShadowSpawnling>();
        private int currentAnchorIndex = 0;
        private bool initialized = false;

        public IReadOnlyList<ShadowSpawnling> ActiveMinions => activeMinions;
        public bool IsVeilShieldActive => isExternallyProtected;

        public event Action<AshWeaverBoss, Vector3> OnTeleported;
        public event Action<AshWeaverBoss> OnTripleFanFired;
        public event Action<AshWeaverBoss> OnVeilShieldDispelled;

        protected override void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            bossId = "boss_ash_weaver";
            bossTitle = "La Tejedora de Ceniza";
            maxHealth = 260f;
            contactDamage = 18f;
            totalPhases = 3;
            phase2Threshold = 0.66f;
            phase3Threshold = 0.33f;
            base.Awake();
            postureSystem?.SetMaxPosture(100f);
        }

        public override void ResetBoss()
        {
            KillAllMinions();
            base.ResetBoss();
        }

        protected override void OnEnterPhase(BossPhase newPhase)
        {
            if (newPhase == BossPhase.Phase2)
            {
                SummonWeaverMinions();
            }
        }

        public Vector3 TeleportToNextAnchor()
        {
            EnsureInitialized();
            if (arenaAnchors == null || arenaAnchors.Length == 0) return transform.position;
            currentAnchorIndex = (currentAnchorIndex + 1) % arenaAnchors.Length;
            transform.position = arenaAnchors[currentAnchorIndex];
            OnTeleported?.Invoke(this, transform.position);
            return transform.position;
        }

        public List<BoneSpearProjectile> FireTripleFan(Transform target)
        {
            EnsureInitialized();
            var list = new List<BoneSpearProjectile>(3);
            for (int i = -1; i <= 1; i++)
            {
                var go = new GameObject($"WeaverSpear_{i + 1}");
                go.transform.position = transform.position + new Vector3(i * 0.6f, 0f, 0f);
                go.AddComponent<Rigidbody2D>().gravityScale = 0f;
                go.AddComponent<BoxCollider2D>().isTrigger = true;
                var spear = go.AddComponent<BoneSpearProjectile>();
                spear.Initialize(target, gameObject);
                list.Add(spear);
            }
            OnTripleFanFired?.Invoke(this);
            return list;
        }

        public void SummonWeaverMinions()
        {
            EnsureInitialized();
            CleanupDeadMinions();
            while (activeMinions.Count < maxPhase2Minions)
            {
                var go = new GameObject($"WeaverSpawnling_{activeMinions.Count}");
                go.transform.position = transform.position + new Vector3((activeMinions.Count == 0 ? -1.5f : 1.5f), -0.5f, 0f);
                go.AddComponent<BoxCollider2D>();
                go.AddComponent<Rigidbody2D>();
                var minion = go.AddComponent<ShadowSpawnling>();
                minion.EnsureInitialized();
                minion.OnDied += HandleMinionDied;
                activeMinions.Add(minion);
            }

            SetExternalProtection(true);
        }

        private void HandleMinionDied(EnemyBase dead)
        {
            if (dead is ShadowSpawnling sp)
            {
                sp.OnDied -= HandleMinionDied;
                activeMinions.Remove(sp);
            }
            CleanupDeadMinions();
            if (activeMinions.Count == 0 && isExternallyProtected)
            {
                SetExternalProtection(false);
                OnVeilShieldDispelled?.Invoke(this);
            }
        }

        private void CleanupDeadMinions()
        {
            for (int i = activeMinions.Count - 1; i >= 0; i--)
            {
                if (activeMinions[i] == null || activeMinions[i].IsDead)
                {
                    activeMinions.RemoveAt(i);
                }
            }
        }

        private void KillAllMinions()
        {
            for (int i = activeMinions.Count - 1; i >= 0; i--)
            {
                if (activeMinions[i] != null && !activeMinions[i].IsDead)
                {
                    activeMinions[i].OnDied -= HandleMinionDied;
                    activeMinions[i].ForceKillFromMaster();
                }
            }
            activeMinions.Clear();
        }

        protected override void Die()
        {
            KillAllMinions();
            base.Die();
        }
    }
}
