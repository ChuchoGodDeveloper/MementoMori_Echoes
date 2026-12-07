using System;
using System.Collections.Generic;
using UnityEngine;
using MementoMori.Enemies;
using MementoMori.Persistence;

namespace MementoMori.Environment
{
    public class AmbushArena : MonoBehaviour
    {
        [Serializable]
        public class WaveData
        {
            public List<GameObject> enemies = new List<GameObject>();
        }

        [Header("Compuertas y Oleadas")]
        [SerializeField] private string arenaId = string.Empty;
        [SerializeField] private List<SealedDoor> gates = new List<SealedDoor>();
        [SerializeField] private List<WaveData> waves = new List<WaveData>();

        private int currentWaveIndex = -1;
        private bool isActive = false;
        private bool isCompleted = false;

        public static AmbushArena ActiveArena { get; private set; }

        public string ArenaId => EnsureArenaId();
        public bool IsActive => isActive;
        public bool IsCompleted => isCompleted;
        public int CurrentWaveIndex => currentWaveIndex;

        public void SetPersistentId(string id) => arenaId = id ?? string.Empty;

        private void Start()
        {
            ApplyPersistedState();
        }

        public void ApplyPersistedState()
        {
            if (GameSaveManager.Instance != null && GameSaveManager.Instance.State.IsArenaCleared(ArenaId))
            {
                isCompleted = true;
                isActive = false;
                foreach (var gate in gates)
                {
                    if (gate != null)
                    {
                        gate.SetRequiredActivations(1);
                        gate.OpenDoor();
                    }
                }
            }
        }

        public int RemainingEnemies
        {
            get
            {
                if (!isActive || isCompleted) return 0;
                int count = 0;
                for (int w = Mathf.Max(0, currentWaveIndex); w < waves.Count; w++)
                {
                    foreach (var go in waves[w].enemies)
                    {
                        if (IsEnemyAlive(go)) count++;
                    }
                }
                return count;
            }
        }

        public void Configure(SealedDoor[] arenaGates, params GameObject[][] waveEnemies)
        {
            gates.Clear();
            if (arenaGates != null) gates.AddRange(arenaGates);

            waves.Clear();
            if (waveEnemies != null)
            {
                foreach (var arr in waveEnemies)
                {
                    WaveData wd = new WaveData();
                    if (arr != null)
                    {
                        foreach (var go in arr)
                        {
                            if (go != null)
                            {
                                go.SetActive(false);
                                wd.enemies.Add(go);
                            }
                        }
                    }
                    waves.Add(wd);
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isActive || isCompleted) return;
            if (other.CompareTag("Player"))
            {
                StartAmbush();
            }
        }

        public void StartAmbush()
        {
            if (isActive || isCompleted) return;
            isActive = true;
            ActiveArena = this;

            foreach (var gate in gates)
            {
                if (gate != null) gate.CloseDoor();
            }

            currentWaveIndex = -1;
            AdvanceWave();
        }

        private void Update()
        {
            if (!isActive || isCompleted) return;
            CheckWaveProgress();
        }

        public void CheckWaveProgress()
        {
            if (!isActive || isCompleted) return;
            if (currentWaveIndex < 0 || currentWaveIndex >= waves.Count)
            {
                CompleteAmbush();
                return;
            }

            foreach (var go in waves[currentWaveIndex].enemies)
            {
                if (IsEnemyAlive(go)) return;
            }

            AdvanceWave();
        }

        private void AdvanceWave()
        {
            currentWaveIndex++;
            if (currentWaveIndex >= waves.Count)
            {
                CompleteAmbush();
                return;
            }

            bool anyAlive = false;
            foreach (var go in waves[currentWaveIndex].enemies)
            {
                if (go != null)
                {
                    go.SetActive(true);
                    anyAlive = true;
                }
            }

            if (!anyAlive)
            {
                AdvanceWave();
            }
        }

        private void CompleteAmbush()
        {
            isActive = false;
            isCompleted = true;
            if (ActiveArena == this) ActiveArena = null;

            if (GameSaveManager.Instance != null)
            {
                GameSaveManager.Instance.State.MarkArenaCleared(ArenaId);
                GameSaveManager.Instance.Save();
            }

            foreach (var gate in gates)
            {
                if (gate != null)
                {
                    gate.SetRequiredActivations(1);
                    gate.OpenDoor();
                }
            }
        }

        private string EnsureArenaId()
        {
            if (!string.IsNullOrWhiteSpace(arenaId)) return arenaId;
            string sceneName = gameObject.scene.IsValid() && !string.IsNullOrEmpty(gameObject.scene.name)
                ? gameObject.scene.name
                : "Runtime";
            arenaId = $"arena_{sceneName}_{Mathf.RoundToInt(transform.position.x * 10f)}_{Mathf.RoundToInt(transform.position.y * 10f)}";
            return arenaId;
        }

        private static bool IsEnemyAlive(GameObject go)
        {
            if (go == null) return false;
            if (go.TryGetComponent<EnemyBase>(out var enemy))
            {
                return !enemy.IsDead;
            }
            return go.activeSelf;
        }
    }
}
