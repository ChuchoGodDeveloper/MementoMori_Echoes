using System;
using System.IO;
using UnityEngine;

namespace MementoMori.Persistence
{
    /// <summary>
    /// Gestor runtime persistente de guardado/carga en Unity.
    /// Soporta inyección de ISaveStorage para pruebas deterministas y auto-inicialización segura.
    /// </summary>
    public class GameSaveManager : MonoBehaviour
    {
        public const string DefaultSlotKey = "slot_0";

        public static GameSaveManager Instance { get; private set; }

        private ISaveStorage storage;
        private ProgressionState state;
        private string activeSlotKey = DefaultSlotKey;
        private bool isInitialized = false;

        public ProgressionState State
        {
            get
            {
                EnsureInitialized();
                return state;
            }
        }

        public string ActiveSlotKey => activeSlotKey;

        /// <summary>
        /// Obtiene la instancia activa o crea una bajo demanda si la escena se abrió directamente.
        /// </summary>
        public static GameSaveManager GetOrCreate()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<GameSaveManager>();
            if (existing != null)
            {
                existing.EnsureInitialized();
                Instance = existing;
                return existing;
            }

            var go = new GameObject(nameof(GameSaveManager));
            var created = go.AddComponent<GameSaveManager>();
            Instance = created;
            created.EnsureInitialized();
            return created;
        }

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
            }

            EnsureInitialized();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Inyecta un almacenamiento personalizado (ej. InMemorySaveStorage o JsonFileSaveStorage temporal) para pruebas.
        /// </summary>
        public void Initialize(ISaveStorage customStorage, string slotKey = DefaultSlotKey)
        {
            if (Instance == null)
            {
                Instance = this;
            }
            storage = customStorage ?? throw new ArgumentNullException(nameof(customStorage));
            activeSlotKey = string.IsNullOrWhiteSpace(slotKey) ? DefaultSlotKey : slotKey;
            state ??= new ProgressionState();
            isInitialized = true;
        }

        public bool HasSave(string slotKey = DefaultSlotKey)
        {
            EnsureInitialized();
            string resolvedSlot = ResolveSlot(slotKey);
            return storage.Exists(resolvedSlot);
        }

        public bool Save(string slotKey = DefaultSlotKey)
        {
            EnsureInitialized();
            string resolvedSlot = ResolveSlot(slotKey);
            activeSlotKey = resolvedSlot;

            try
            {
                state.TouchSavedTimestamp();
                SaveData dto = state.ToSaveData();
                string json = SaveSerializer.Serialize(dto);
                storage.Write(resolvedSlot, json);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Error al guardar en '{resolvedSlot}': {ex.Message}");
                return false;
            }
        }

        public bool LoadOrCreate(string slotKey = DefaultSlotKey)
        {
            EnsureInitialized();
            string resolvedSlot = ResolveSlot(slotKey);
            activeSlotKey = resolvedSlot;

            if (!storage.Exists(resolvedSlot))
            {
                state.ResetToDefault();
                return false;
            }

            string primaryJson = storage.Read(resolvedSlot);
            if (SaveSerializer.TryDeserialize(primaryJson, out SaveData data, out string primaryError))
            {
                state.LoadFrom(data);
                return true;
            }

            if (storage is IBackupSaveStorage backupStorage
                && backupStorage.TryReadBackup(resolvedSlot, out string backupJson)
                && SaveSerializer.TryDeserialize(backupJson, out SaveData backupData, out string backupError))
            {
                Debug.LogWarning($"[SaveSystem] Guardado principal '{resolvedSlot}' corrupto ({primaryError}). Recuperado desde respaldo .bak.");
                state.LoadFrom(backupData);
                return true;
            }

            Debug.LogWarning($"[SaveSystem] No se pudo cargar '{resolvedSlot}' ni su respaldo ({primaryError}). Se inicializará estado por defecto.");
            state.LoadFrom(SaveData.CreateDefault());
            return false;
        }

        public void StartNewGame(string slotKey = DefaultSlotKey, bool overwriteDisk = true)
        {
            EnsureInitialized();
            string resolvedSlot = ResolveSlot(slotKey);
            activeSlotKey = resolvedSlot;

            state.ResetToDefault();
            if (overwriteDisk)
            {
                Save(resolvedSlot);
            }
        }

        public void DeleteSave(string slotKey = DefaultSlotKey)
        {
            EnsureInitialized();
            string resolvedSlot = ResolveSlot(slotKey);
            storage.Delete(resolvedSlot);
        }

        private void EnsureInitialized()
        {
            if (isInitialized && storage != null && state != null) return;

            string savesDir = Path.Combine(Application.persistentDataPath, "Saves");
            storage ??= new JsonFileSaveStorage(savesDir);
            state ??= new ProgressionState();
            isInitialized = true;
        }

        private string ResolveSlot(string slotKey)
        {
            return string.IsNullOrWhiteSpace(slotKey) ? activeSlotKey : slotKey;
        }
    }
}
