using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using MementoMori.Echoes;
using MementoMori.Persistence;
using MementoMori.Player;
using MementoMori.World;

namespace MementoMori.UI
{
    /// <summary>
    /// Controlador del menú de Inventario y Estado del Personaje (Tecla I):
    /// Habilidades/Reliquias, Ecos y Ranuras, Fragmentos de Memoria y Progreso.
    /// </summary>
    public class InventoryUIController : MonoBehaviour
    {
        [Header("Referencias UGUI Opcionales")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text abilitiesText;
        [SerializeField] private Text echoesText;
        [SerializeField] private Text progressText;

        private ProgressionState progressionState;
        private PlayerInputReader inputReader;
        private WorldMapRegistry mapRegistry;

        public bool IsOpen { get; private set; }
        public string AbilitiesSummary { get; private set; } = string.Empty;
        public string EchoesSummary { get; private set; } = string.Empty;
        public string ProgressSummary { get; private set; } = string.Empty;

        public event Action<InventoryUIController> OnInventoryRefreshed;

        public void Initialize(ProgressionState state, PlayerInputReader reader = null, WorldMapRegistry registry = null)
        {
            progressionState = state ?? (GameSaveManager.Instance != null ? GameSaveManager.Instance.State : null);
            inputReader = reader != null ? reader : FindAnyObjectByType<PlayerInputReader>();
            mapRegistry = registry ?? WorldMapRegistry.CreateDefault();
            Refresh();
        }

        public void BindRuntimeViews(GameObject root, Text abilities, Text echoes, Text progress)
        {
            if (root != null) panelRoot = root;
            if (abilities != null) abilitiesText = abilities;
            if (echoes != null) echoesText = echoes;
            if (progress != null) progressText = progress;
            if (panelRoot != null) panelRoot.SetActive(IsOpen);
            Refresh();
        }

        public void OpenInventory()
        {
            IsOpen = true;
            Refresh();
        }

        public void CloseInventory()
        {
            IsOpen = false;
            Refresh();
        }

        public void ToggleInventory()
        {
            IsOpen = !IsOpen;
            Refresh();
        }

        public void Refresh()
        {
            ProgressionState state = progressionState ?? (GameSaveManager.Instance != null ? GameSaveManager.Instance.State : null);
            CustomKeybindings kb = inputReader != null ? inputReader.Keybindings : new CustomKeybindings();
            WorldMapRegistry registry = mapRegistry ?? WorldMapRegistry.CreateDefault();

            var ab = new StringBuilder();
            ab.AppendLine("HABILIDADES Y RELIQUIAS:");
            AppendAbility(ab, state, AbilityId.Scythe, "Guadaña de Cristal", kb.GetKey(KeyAction.Scythe).ToString(), "Bosque del Olvido");
            AppendAbility(ab, state, AbilityId.Parry, "Parry Táctico", kb.GetKey(KeyAction.Parry).ToString(), "Bosque del Olvido");
            AppendAbility(ab, state, AbilityId.Dash, "Dash Etéreo", kb.GetKey(KeyAction.Dash).ToString(), "Bosque del Olvido");
            AppendAbility(ab, state, AbilityId.LightOrb, "Orbe de Luz", kb.GetKey(KeyAction.LightOrb).ToString(), "Bosque / Cavernas");
            AppendAbility(ab, state, AbilityId.DoubleJump, "Doble Salto", kb.GetKey(KeyAction.Jump).ToString(), "Cavernas del Lamento");
            AppendAbility(ab, state, AbilityId.MemoryRend, "Desgarro de Memoria", kb.GetKey(KeyAction.MemoryRend).ToString(), "Torreón del Juicio");
            AbilitiesSummary = ab.ToString().TrimEnd();

            var ec = new StringBuilder();
            int equippedCount = state != null ? state.EquippedEchoIds.Count : 0;
            int maxSlots = state != null ? state.MaxEchoSlots : SaveData.DefaultMaxEchoSlots;
            ec.AppendLine($"ECOS Y RANURAS: {equippedCount} / {maxSlots}");
            if (state != null && state.UnlockedEchoIds.Count > 0)
            {
                foreach (string id in state.UnlockedEchoIds)
                {
                    EchoSO echo = EchoCatalog.GetById(id);
                    string title = echo != null ? echo.displayName : id;
                    bool isEquipped = false;
                    for (int i = 0; i < state.EquippedEchoIds.Count; i++)
                    {
                        if (state.EquippedEchoIds[i] == id)
                        {
                            isEquipped = true;
                            break;
                        }
                    }
                    ec.AppendLine($"  - {title} {(isEquipped ? "[EQUIPADO]" : "[DESBLOQUEADO]")}");
                }
            }
            else
            {
                ec.AppendLine("  - Ningún Eco desbloqueado todavía.");
            }
            ec.Append("Descansa en un Farol Azul para equipar o cambiar Ecos");
            EchoesSummary = ec.ToString();

            int fragments = state != null ? state.MemoryFragmentsCount : 0;
            int bosses = state != null ? state.DefeatedBossIds.Count : 0;
            float exploration = registry.GetDiscoveryProgress(state) * 100f;
            ProgressSummary = $"PROGRESO: Fragmentos de Memoria: {fragments}  |  Jefes derrotados: {bosses}  |  Exploración: {exploration:0}%";

            if (panelRoot != null) panelRoot.SetActive(IsOpen);
            if (abilitiesText != null) abilitiesText.text = AbilitiesSummary;
            if (echoesText != null) echoesText.text = EchoesSummary;
            if (progressText != null) progressText.text = ProgressSummary;

            OnInventoryRefreshed?.Invoke(this);
        }

        private static void AppendAbility(StringBuilder sb, ProgressionState state, AbilityId id, string label, string keyLabel, string hintBiome)
        {
            bool active = state != null && state.HasAbility(id);
            sb.AppendLine(active
                ? $"  [ACTIVA] {label} ({keyLabel})"
                : $"  [SELLADA] {label} — Pista: {hintBiome}");
        }
    }
}
