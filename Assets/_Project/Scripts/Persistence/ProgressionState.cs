using System;
using System.Collections.Generic;

namespace MementoMori.Persistence
{
    /// <summary>
    /// Modelo de dominio en memoria para el progreso del jugador.
    /// Administra colecciones O(1), idempotencia y eventos desacoplados de Unity.
    /// </summary>
    public class ProgressionState
    {
        private readonly HashSet<AbilityId> unlockedAbilities = new HashSet<AbilityId>();
        private readonly HashSet<string> collectedFragmentIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> unlockedEchoIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> equippedEchoIds = new List<string>();
        private readonly HashSet<string> activatedLanternIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> openedDoorIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> clearedArenaIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> completedRuneChallengeIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> defeatedBossIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> visitedRoomIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> narrativeFlags = new HashSet<string>(StringComparer.Ordinal);

        public int SchemaVersion { get; private set; } = SaveData.CurrentSchemaVersion;
        public string LastSavedUtc { get; private set; } = string.Empty;
        public string CurrentSceneName { get; private set; } = string.Empty;
        public string LastLanternId { get; private set; } = string.Empty;
        public float RespawnX { get; private set; }
        public float RespawnY { get; private set; }
        public float RespawnZ { get; private set; }
        public bool HasValidRespawnPosition { get; private set; }
        public int MemoryFragmentsCount { get; private set; }
        public int MaxEchoSlots { get; private set; } = SaveData.DefaultMaxEchoSlots;
        public int DeathCount { get; private set; }
        public float PlayTimeSeconds { get; private set; }

        public IReadOnlyCollection<AbilityId> UnlockedAbilities => unlockedAbilities;
        public IReadOnlyCollection<string> CollectedFragmentIds => collectedFragmentIds;
        public IReadOnlyCollection<string> UnlockedEchoIds => unlockedEchoIds;
        public IReadOnlyList<string> EquippedEchoIds => equippedEchoIds;
        public IReadOnlyCollection<string> ActivatedLanternIds => activatedLanternIds;
        public IReadOnlyCollection<string> OpenedDoorIds => openedDoorIds;
        public IReadOnlyCollection<string> ClearedArenaIds => clearedArenaIds;
        public IReadOnlyCollection<string> CompletedRuneChallengeIds => completedRuneChallengeIds;
        public IReadOnlyCollection<string> DefeatedBossIds => defeatedBossIds;
        public IReadOnlyCollection<string> VisitedRoomIds => visitedRoomIds;
        public IReadOnlyCollection<string> NarrativeFlags => narrativeFlags;

        public event Action<AbilityId> OnAbilityUnlocked;
        public event Action<string, int> OnFragmentCollected;
        public event Action OnEchoLoadoutChanged;
        public event Action<string> OnBossDefeated;
        public event Action<string> OnNarrativeFlagChanged;
        public event Action OnStateLoaded;
        public event Action OnStateReset;

        public ProgressionState()
        {
            ApplySaveData(SaveData.CreateDefault());
        }

        public void LoadFrom(SaveData data)
        {
            SaveData source = data ?? SaveData.CreateDefault();
            source.Sanitize();
            ApplySaveData(source);
            OnStateLoaded?.Invoke();
        }

        public SaveData ToSaveData()
        {
            var data = new SaveData
            {
                schemaVersion = SchemaVersion,
                lastSavedUtc = string.IsNullOrWhiteSpace(LastSavedUtc) ? DateTime.UtcNow.ToString("O") : LastSavedUtc,
                currentSceneName = CurrentSceneName ?? string.Empty,
                lastLanternId = LastLanternId ?? string.Empty,
                respawnX = RespawnX,
                respawnY = RespawnY,
                respawnZ = RespawnZ,
                hasValidRespawnPosition = HasValidRespawnPosition,
                memoryFragmentsCount = MemoryFragmentsCount,
                maxEchoSlots = MaxEchoSlots,
                deathCount = DeathCount,
                playTimeSeconds = PlayTimeSeconds,
                collectedFragmentIds = new List<string>(collectedFragmentIds),
                unlockedAbilities = new List<int>(unlockedAbilities.Count),
                unlockedEchoIds = new List<string>(unlockedEchoIds),
                equippedEchoIds = new List<string>(equippedEchoIds),
                activatedLanternIds = new List<string>(activatedLanternIds),
                openedDoorIds = new List<string>(openedDoorIds),
                clearedArenaIds = new List<string>(clearedArenaIds),
                completedRuneChallengeIds = new List<string>(completedRuneChallengeIds),
                defeatedBossIds = new List<string>(defeatedBossIds),
                visitedRoomIds = new List<string>(visitedRoomIds),
                narrativeFlags = new List<string>(narrativeFlags)
            };

            foreach (AbilityId ability in unlockedAbilities)
            {
                data.unlockedAbilities.Add((int)ability);
            }

            data.Sanitize();
            return data;
        }

        public void TouchSavedTimestamp()
        {
            LastSavedUtc = DateTime.UtcNow.ToString("O");
        }

        public void SetCurrentScene(string sceneName)
        {
            CurrentSceneName = sceneName ?? string.Empty;
        }

        public bool HasAbility(AbilityId ability) => unlockedAbilities.Contains(ability);

        public bool UnlockAbility(AbilityId ability)
        {
            if (!unlockedAbilities.Add(ability)) return false;
            OnAbilityUnlocked?.Invoke(ability);
            return true;
        }

        public bool HasCollectedFragment(string id) =>
            !string.IsNullOrWhiteSpace(id) && collectedFragmentIds.Contains(id);

        public bool CollectFragment(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            if (!collectedFragmentIds.Add(id)) return false;

            MemoryFragmentsCount++;
            OnFragmentCollected?.Invoke(id, MemoryFragmentsCount);
            return true;
        }

        public bool SpendMemoryFragments(int amount)
        {
            if (amount <= 0 || MemoryFragmentsCount < amount) return false;
            MemoryFragmentsCount -= amount;
            return true;
        }

        public bool IsEchoUnlocked(string echoId) =>
            !string.IsNullOrWhiteSpace(echoId) && unlockedEchoIds.Contains(echoId);

        public bool UnlockEcho(string echoId)
        {
            if (string.IsNullOrWhiteSpace(echoId)) return false;
            if (!unlockedEchoIds.Add(echoId)) return false;

            OnEchoLoadoutChanged?.Invoke();
            return true;
        }

        public bool IsEchoEquipped(string echoId) =>
            !string.IsNullOrWhiteSpace(echoId) && equippedEchoIds.Contains(echoId);

        public bool EquipEcho(string echoId)
        {
            if (string.IsNullOrWhiteSpace(echoId)) return false;
            if (!unlockedEchoIds.Contains(echoId)) return false;
            if (equippedEchoIds.Contains(echoId)) return false;
            if (equippedEchoIds.Count >= MaxEchoSlots) return false;

            equippedEchoIds.Add(echoId);
            OnEchoLoadoutChanged?.Invoke();
            return true;
        }

        public bool UnequipEcho(string echoId)
        {
            if (string.IsNullOrWhiteSpace(echoId)) return false;
            if (!equippedEchoIds.Remove(echoId)) return false;

            OnEchoLoadoutChanged?.Invoke();
            return true;
        }

        public bool SetMaxEchoSlots(int slots)
        {
            int clamped = Math.Max(1, slots);
            if (MaxEchoSlots == clamped) return false;

            MaxEchoSlots = clamped;
            while (equippedEchoIds.Count > MaxEchoSlots)
            {
                equippedEchoIds.RemoveAt(equippedEchoIds.Count - 1);
            }

            OnEchoLoadoutChanged?.Invoke();
            return true;
        }

        public bool ActivateLantern(string lanternId, string sceneName, float x, float y, float z)
        {
            if (string.IsNullOrWhiteSpace(lanternId)) return false;

            string normalizedScene = sceneName ?? string.Empty;
            bool newlyActivated = activatedLanternIds.Add(lanternId);
            bool respawnChanged = !HasValidRespawnPosition
                || !string.Equals(LastLanternId, lanternId, StringComparison.Ordinal)
                || !string.Equals(CurrentSceneName, normalizedScene, StringComparison.Ordinal)
                || Math.Abs(RespawnX - x) > 0.0001f
                || Math.Abs(RespawnY - y) > 0.0001f
                || Math.Abs(RespawnZ - z) > 0.0001f;

            if (!newlyActivated && !respawnChanged) return false;

            LastLanternId = lanternId;
            CurrentSceneName = normalizedScene;
            RespawnX = x;
            RespawnY = y;
            RespawnZ = z;
            HasValidRespawnPosition = true;
            return true;
        }

        public bool IsLanternActivated(string id) =>
            !string.IsNullOrWhiteSpace(id) && activatedLanternIds.Contains(id);

        public bool MarkDoorOpened(string doorId) =>
            !string.IsNullOrWhiteSpace(doorId) && openedDoorIds.Add(doorId);

        public bool IsDoorOpened(string id) =>
            !string.IsNullOrWhiteSpace(id) && openedDoorIds.Contains(id);

        public bool MarkArenaCleared(string arenaId) =>
            !string.IsNullOrWhiteSpace(arenaId) && clearedArenaIds.Add(arenaId);

        public bool IsArenaCleared(string id) =>
            !string.IsNullOrWhiteSpace(id) && clearedArenaIds.Contains(id);

        public bool MarkRuneChallengeCompleted(string challengeId) =>
            !string.IsNullOrWhiteSpace(challengeId) && completedRuneChallengeIds.Add(challengeId);

        public bool IsRuneChallengeCompleted(string id) =>
            !string.IsNullOrWhiteSpace(id) && completedRuneChallengeIds.Contains(id);

        public bool MarkBossDefeated(string bossId)
        {
            if (string.IsNullOrWhiteSpace(bossId)) return false;
            if (!defeatedBossIds.Add(bossId)) return false;

            OnBossDefeated?.Invoke(bossId);
            return true;
        }

        public bool IsBossDefeated(string id) =>
            !string.IsNullOrWhiteSpace(id) && defeatedBossIds.Contains(id);

        public bool MarkRoomVisited(string roomId) =>
            !string.IsNullOrWhiteSpace(roomId) && visitedRoomIds.Add(roomId);

        public bool IsRoomVisited(string id) =>
            !string.IsNullOrWhiteSpace(id) && visitedRoomIds.Contains(id);

        public bool SetNarrativeFlag(string flag)
        {
            if (string.IsNullOrWhiteSpace(flag)) return false;
            if (!narrativeFlags.Add(flag)) return false;

            OnNarrativeFlagChanged?.Invoke(flag);
            return true;
        }

        public bool HasNarrativeFlag(string flag) =>
            !string.IsNullOrWhiteSpace(flag) && narrativeFlags.Contains(flag);

        public bool RemoveNarrativeFlag(string flag)
        {
            if (string.IsNullOrWhiteSpace(flag)) return false;
            if (!narrativeFlags.Remove(flag)) return false;

            OnNarrativeFlagChanged?.Invoke(flag);
            return true;
        }

        public void IncrementDeathCount()
        {
            DeathCount++;
        }

        public void AddPlayTime(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds)) return;
            PlayTimeSeconds += deltaSeconds;
        }

        public void ResetToDefault()
        {
            ApplySaveData(SaveData.CreateDefault());
            OnStateReset?.Invoke();
        }

        private void ApplySaveData(SaveData source)
        {
            SchemaVersion = source.schemaVersion;
            LastSavedUtc = source.lastSavedUtc ?? string.Empty;
            CurrentSceneName = source.currentSceneName ?? string.Empty;
            LastLanternId = source.lastLanternId ?? string.Empty;
            RespawnX = source.respawnX;
            RespawnY = source.respawnY;
            RespawnZ = source.respawnZ;
            HasValidRespawnPosition = source.hasValidRespawnPosition;
            MaxEchoSlots = Math.Max(1, source.maxEchoSlots);
            DeathCount = Math.Max(0, source.deathCount);
            PlayTimeSeconds = Math.Max(0f, source.playTimeSeconds);

            unlockedAbilities.Clear();
            foreach (int rawAbility in source.unlockedAbilities)
            {
                if (Enum.IsDefined(typeof(AbilityId), rawAbility))
                {
                    unlockedAbilities.Add((AbilityId)rawAbility);
                }
            }

            CopyValidStrings(source.collectedFragmentIds, collectedFragmentIds);
            MemoryFragmentsCount = Math.Max(source.memoryFragmentsCount, collectedFragmentIds.Count);

            CopyValidStrings(source.unlockedEchoIds, unlockedEchoIds);

            equippedEchoIds.Clear();
            foreach (string echoId in source.equippedEchoIds)
            {
                if (!string.IsNullOrWhiteSpace(echoId)
                    && unlockedEchoIds.Contains(echoId)
                    && !equippedEchoIds.Contains(echoId)
                    && equippedEchoIds.Count < MaxEchoSlots)
                {
                    equippedEchoIds.Add(echoId);
                }
            }

            CopyValidStrings(source.activatedLanternIds, activatedLanternIds);
            CopyValidStrings(source.openedDoorIds, openedDoorIds);
            CopyValidStrings(source.clearedArenaIds, clearedArenaIds);
            CopyValidStrings(source.completedRuneChallengeIds, completedRuneChallengeIds);
            CopyValidStrings(source.defeatedBossIds, defeatedBossIds);
            CopyValidStrings(source.visitedRoomIds, visitedRoomIds);
            CopyValidStrings(source.narrativeFlags, narrativeFlags);
        }

        private static void CopyValidStrings(List<string> source, HashSet<string> target)
        {
            target.Clear();
            if (source == null) return;
            foreach (string item in source)
            {
                if (!string.IsNullOrWhiteSpace(item))
                {
                    target.Add(item);
                }
            }
        }
    }
}
