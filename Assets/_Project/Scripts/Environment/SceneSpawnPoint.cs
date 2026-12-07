using UnityEngine;

namespace MementoMori.Environment
{
    /// <summary>
    /// Punto de aparición nombrado dentro de una escena para transiciones bidireccionales.
    /// </summary>
    public class SceneSpawnPoint : MonoBehaviour
    {
        [SerializeField] private string spawnPointId = "entry_default";
        [SerializeField] private float facingDirection = 1f;

        public string SpawnPointId => spawnPointId;
        public float FacingDirection => facingDirection >= 0f ? 1f : -1f;

        public void Configure(string id, float facing = 1f)
        {
            spawnPointId = id ?? string.Empty;
            facingDirection = facing >= 0f ? 1f : -1f;
        }

        public static SceneSpawnPoint FindById(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            var points = FindObjectsByType<SceneSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var pt in points)
            {
                if (pt != null && string.Equals(pt.spawnPointId, id, System.StringComparison.Ordinal))
                {
                    return pt;
                }
            }
            return null;
        }
    }
}
