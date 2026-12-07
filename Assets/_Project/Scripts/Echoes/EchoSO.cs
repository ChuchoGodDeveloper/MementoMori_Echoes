using UnityEngine;

namespace MementoMori.Echoes
{
    [CreateAssetMenu(fileName = "EchoDefinition", menuName = "Memento Mori/Echoes/Echo Definition")]
    public class EchoSO : ScriptableObject
    {
        public string echoId = string.Empty;
        public string displayName = string.Empty;
        [TextArea] public string description = string.Empty;
        public EchoCategory category = EchoCategory.Offense;
        public EchoEffectType effectType = EchoEffectType.MaxHealthBonus;
        public float magnitude = 0f;
        public int slotCost = 1;

        public static EchoSO CreateRuntime(
            string id,
            string name,
            EchoCategory cat,
            EchoEffectType effect,
            float mag,
            int cost = 1,
            string desc = "")
        {
            var so = CreateInstance<EchoSO>();
            so.hideFlags = HideFlags.HideAndDontSave;
            so.echoId = id ?? string.Empty;
            so.displayName = name ?? string.Empty;
            so.description = desc ?? string.Empty;
            so.category = cat;
            so.effectType = effect;
            so.magnitude = mag;
            so.slotCost = Mathf.Max(1, cost);
            return so;
        }
    }
}
