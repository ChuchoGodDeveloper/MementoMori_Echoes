using System;
using UnityEngine;
using MementoMori.Core;
using MementoMori.Persistence;

namespace MementoMori.Environment
{
    public enum RelicType
    {
        Ability = 0,
        Echo = 1
    }

    /// <summary>
    /// Reliquia coleccionable persistente que desbloquea una Habilidad o un Eco en ProgressionState.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class RelicPickup : MonoBehaviour
    {
        [SerializeField] private string relicId = string.Empty;
        [SerializeField] private RelicType relicType = RelicType.Ability;
        [SerializeField] private AbilityId grantedAbility = AbilityId.Dash;
        [SerializeField] private string grantedEchoId = string.Empty;

        private bool isCollected = false;

        public string RelicId => EnsureRelicId();
        public RelicType Type => relicType;
        public AbilityId GrantedAbility => grantedAbility;
        public string GrantedEchoId => grantedEchoId;
        public bool IsCollected => isCollected;

        public event Action<RelicPickup> OnRelicCollected;

        public void ConfigureAbility(AbilityId ability, string id = "")
        {
            relicType = RelicType.Ability;
            grantedAbility = ability;
            if (!string.IsNullOrWhiteSpace(id)) relicId = id;
        }

        public void ConfigureEcho(string echoId, string id = "")
        {
            relicType = RelicType.Echo;
            grantedEchoId = echoId ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(id)) relicId = id;
        }

        private void Start()
        {
            ApplyPersistedState();
        }

        public void ApplyPersistedState()
        {
            if (GameSaveManager.Instance == null) return;
            var state = GameSaveManager.Instance.State;
            bool alreadyUnlocked = relicType == RelicType.Ability
                ? state.HasAbility(grantedAbility)
                : state.IsEchoUnlocked(grantedEchoId);

            if (alreadyUnlocked)
            {
                isCollected = true;
                gameObject.SetActive(false);
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (!isCollected && collision.CompareTag("Player"))
            {
                Collect();
            }
        }

        public bool Collect()
        {
            if (isCollected) return false;
            isCollected = true;

            if (GameSaveManager.Instance != null)
            {
                var state = GameSaveManager.Instance.State;
                if (relicType == RelicType.Ability)
                {
                    state.UnlockAbility(grantedAbility);
                }
                else if (!string.IsNullOrWhiteSpace(grantedEchoId))
                {
                    state.UnlockEcho(grantedEchoId);
                }
                GameSaveManager.Instance.Save();
            }

            AudioManager.Instance?.PlayCheckpointOrFragment();
            OnRelicCollected?.Invoke(this);

            if (Application.isPlaying)
            {
                gameObject.SetActive(false);
            }
            return true;
        }

        private string EnsureRelicId()
        {
            if (!string.IsNullOrWhiteSpace(relicId)) return relicId;
            string suffix = relicType == RelicType.Ability ? grantedAbility.ToString() : grantedEchoId;
            relicId = $"relic_{suffix}";
            return relicId;
        }
    }
}
