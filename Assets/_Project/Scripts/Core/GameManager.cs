using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using MementoMori.Environment;
using MementoMori.Persistence;
using MementoMori.Player;

namespace MementoMori.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Checkpoint y Respawn")]
        [SerializeField] private Vector3 currentCheckpoint;
        [SerializeField] private float respawnDelay = 1.2f;

        [Header("Progreso")]
        [SerializeField] private int memoryFragmentsCollected = 0;
        [SerializeField] private bool isBossDefeated = false;

        private GameObject activePlayer;

        public int MemoryFragments => memoryFragmentsCollected;
        public bool IsBossDefeated => isBossDefeated;
        public bool IsPaused { get; private set; }
        public string PendingSpawnPointId { get; private set; } = string.Empty;
        public bool IsLoadingSavedGame { get; private set; } = false;

        public event Action OnGameVictory;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
                SceneManager.sceneLoaded += OnSceneLoaded;
            }

            BindPlayerInScene();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        public void InitForTesting()
        {
            Instance = this;
            ResetNewGame();
        }

        public void ResetNewGame()
        {
            memoryFragmentsCollected = 0;
            isBossDefeated = false;
            IsPaused = false;
            PendingSpawnPointId = string.Empty;
            IsLoadingSavedGame = false;
            Time.timeScale = 1f;
        }

        public void SetPendingSpawnPoint(string spawnId)
        {
            PendingSpawnPointId = spawnId ?? string.Empty;
        }

        public void BeginLoadSavedGame()
        {
            IsLoadingSavedGame = true;
            PendingSpawnPointId = string.Empty;
        }

        public void SyncFromSaveState()
        {
            if (GameSaveManager.Instance == null) return;
            var state = GameSaveManager.Instance.State;
            memoryFragmentsCollected = state.MemoryFragmentsCount;
            isBossDefeated = state.IsBossDefeated("boss_greater_shadow");
        }

        public bool LoadSavedGame(string fallbackScene = "BosqueDelOlvido_Tutorial")
        {
            var saveMgr = GameSaveManager.GetOrCreate();
            bool loaded = saveMgr.LoadOrCreate();
            SyncFromSaveState();
            BeginLoadSavedGame();
            string targetScene = string.IsNullOrWhiteSpace(saveMgr.State.CurrentSceneName)
                ? fallbackScene
                : saveMgr.State.CurrentSceneName;
            LoadSceneClean(targetScene);
            return loaded;
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
        }

        public void TogglePause()
        {
            SetPaused(!IsPaused);
        }

        public void LoadSceneClean(string sceneName)
        {
            SetPaused(false);
            SceneManager.LoadScene(sceneName);
        }

        public void RespawnAtCheckpointNow()
        {
            SetPaused(false);
            if (activePlayer == null) activePlayer = GameObject.FindGameObjectWithTag("Player");
            if (activePlayer != null)
            {
                activePlayer.transform.position = currentCheckpoint;
                if (activePlayer.TryGetComponent<PlayerStats>(out var stats))
                {
                    stats.RestoreFullStats();
                }
                if (activePlayer.TryGetComponent<Rigidbody2D>(out var rb))
                {
                    rb.linearVelocity = Vector2.zero;
                }
            }
        }

        public void MarkBossDefeated()
        {
            if (isBossDefeated) return;
            isBossDefeated = true;
            OnGameVictory?.Invoke();
            Debug.Log("[Memento Mori] ¡VICTORIA! La Sombra Mayor ha sido derrotada.");
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SetPaused(false);
            BindPlayerInScene();
        }

        public void BindPlayerInScene()
        {
            activePlayer = GameObject.FindGameObjectWithTag("Player");
            if (activePlayer != null)
            {
                if (!string.IsNullOrEmpty(PendingSpawnPointId))
                {
                    SceneSpawnPoint sp = SceneSpawnPoint.FindById(PendingSpawnPointId);
                    if (sp != null)
                    {
                        activePlayer.transform.position = sp.transform.position;
                        if (activePlayer.TryGetComponent<PlayerController2D>(out var ctrl))
                        {
                            ctrl.SetFacingDirection(sp.FacingDirection >= 0f ? 1 : -1);
                        }
                    }
                    PendingSpawnPointId = string.Empty;
                }
                else if (IsLoadingSavedGame && GameSaveManager.Instance != null)
                {
                    var state = GameSaveManager.Instance.State;
                    string activeScene = activePlayer.scene.IsValid() ? activePlayer.scene.name : string.Empty;
                    if (state.HasValidRespawnPosition && (string.IsNullOrEmpty(state.CurrentSceneName) || state.CurrentSceneName == activeScene))
                    {
                        activePlayer.transform.position = new Vector3(state.RespawnX, state.RespawnY, state.RespawnZ);
                    }
                    IsLoadingSavedGame = false;
                }

                currentCheckpoint = activePlayer.transform.position;
                SubscribePlayerDeath(activePlayer);
            }
        }

        public void SetCheckpoint(Vector3 newCheckpoint)
        {
            currentCheckpoint = newCheckpoint + Vector3.up * 0.5f;
        }

        public void CollectFragment()
        {
            memoryFragmentsCollected++;
        }

        private void SubscribePlayerDeath(GameObject player)
        {
            if (player.TryGetComponent<PlayerStats>(out var stats))
            {
                stats.OnPlayerDied -= HandlePlayerDeath;
                stats.OnPlayerDied += HandlePlayerDeath;
            }
        }

        private void HandlePlayerDeath()
        {
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(respawnDelay);
            RespawnAtCheckpointNow();
        }
    }
}
