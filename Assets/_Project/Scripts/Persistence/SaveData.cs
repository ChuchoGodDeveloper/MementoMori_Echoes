using System;
using System.Collections.Generic;

namespace MementoMori.Persistence
{
    /// <summary>
    /// DTO serializable para UnityEngine.JsonUtility.
    /// Utiliza List&lt;T&gt; en lugar de HashSet/Dictionary para garantizar compatibilidad total.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentSchemaVersion = 1;
        public const int DefaultMaxEchoSlots = 3;

        public int schemaVersion = CurrentSchemaVersion;
        public string lastSavedUtc = string.Empty;
        public string currentSceneName = string.Empty;
        public string lastLanternId = string.Empty;

        public float respawnX;
        public float respawnY;
        public float respawnZ;
        public bool hasValidRespawnPosition;

        public int memoryFragmentsCount;
        public List<string> collectedFragmentIds = new List<string>();

        public List<int> unlockedAbilities = new List<int>();
        public List<string> unlockedEchoIds = new List<string>();
        public List<string> equippedEchoIds = new List<string>();
        public int maxEchoSlots = DefaultMaxEchoSlots;

        public List<string> activatedLanternIds = new List<string>();
        public List<string> openedDoorIds = new List<string>();
        public List<string> clearedArenaIds = new List<string>();
        public List<string> completedRuneChallengeIds = new List<string>();
        public List<string> defeatedBossIds = new List<string>();
        public List<string> visitedRoomIds = new List<string>();
        public List<string> narrativeFlags = new List<string>();

        public int deathCount;
        public float playTimeSeconds;

        public static SaveData CreateDefault()
        {
            var data = new SaveData
            {
                schemaVersion = CurrentSchemaVersion,
                lastSavedUtc = string.Empty,
                currentSceneName = string.Empty,
                lastLanternId = string.Empty,
                respawnX = 0f,
                respawnY = 0f,
                respawnZ = 0f,
                hasValidRespawnPosition = false,
                memoryFragmentsCount = 0,
                maxEchoSlots = DefaultMaxEchoSlots,
                deathCount = 0,
                playTimeSeconds = 0f,
                collectedFragmentIds = new List<string>(),
                unlockedAbilities = new List<int>
                {
                    (int)AbilityId.Scythe,
                    (int)AbilityId.Parry
                },
                unlockedEchoIds = new List<string>(),
                equippedEchoIds = new List<string>(),
                activatedLanternIds = new List<string>(),
                openedDoorIds = new List<string>(),
                clearedArenaIds = new List<string>(),
                completedRuneChallengeIds = new List<string>(),
                defeatedBossIds = new List<string>(),
                visitedRoomIds = new List<string>(),
                narrativeFlags = new List<string>()
            };
            return data;
        }

        /// <summary>
        /// Garantiza que ninguna lista o cadena quede en null tras deserializar archivos parciales o antiguos.
        /// </summary>
        public void Sanitize()
        {
            if (schemaVersion <= 0) schemaVersion = CurrentSchemaVersion;
            if (maxEchoSlots <= 0) maxEchoSlots = DefaultMaxEchoSlots;
            if (memoryFragmentsCount < 0) memoryFragmentsCount = 0;
            if (deathCount < 0) deathCount = 0;
            if (playTimeSeconds < 0f || float.IsNaN(playTimeSeconds) || float.IsInfinity(playTimeSeconds))
            {
                playTimeSeconds = 0f;
            }

            lastSavedUtc ??= string.Empty;
            currentSceneName ??= string.Empty;
            lastLanternId ??= string.Empty;

            collectedFragmentIds ??= new List<string>();
            unlockedAbilities ??= new List<int>();
            unlockedEchoIds ??= new List<string>();
            equippedEchoIds ??= new List<string>();
            activatedLanternIds ??= new List<string>();
            openedDoorIds ??= new List<string>();
            clearedArenaIds ??= new List<string>();
            completedRuneChallengeIds ??= new List<string>();
            defeatedBossIds ??= new List<string>();
            visitedRoomIds ??= new List<string>();
            narrativeFlags ??= new List<string>();
        }
    }
}
