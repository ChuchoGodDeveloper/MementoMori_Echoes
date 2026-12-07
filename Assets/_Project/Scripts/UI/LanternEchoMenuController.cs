using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using MementoMori.Echoes;
using MementoMori.Environment;
using MementoMori.Persistence;

namespace MementoMori.UI
{
    public enum EchoEntryStatus
    {
        Locked = 0,
        UnlockedUnequipped = 1,
        Equipped = 2
    }

    public class EchoMenuEntryViewModel
    {
        public string EchoId { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public EchoCategory Category { get; set; }
        public int SlotCost { get; set; }
        public EchoEntryStatus Status { get; set; }
    }

    /// <summary>
    /// Controlador del menú de gestión de Ecos en reposo junto a un Farol Azul.
    /// </summary>
    public class LanternEchoMenuController : MonoBehaviour
    {
        [Header("Referencias UGUI Opcionales")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text slotsHeaderText;
        [SerializeField] private Text modifiersSummaryText;
        [SerializeField] private Text statusMessageText;

        private BlueLantern boundLantern;
        private ProgressionState boundState;
        private EchoLoadoutController boundLoadout;
        private readonly List<EchoMenuEntryViewModel> entries = new List<EchoMenuEntryViewModel>();

        public bool IsOpen { get; private set; }
        public int OccupiedSlots { get; private set; }
        public int MaxSlots { get; private set; }
        public string StatusMessage { get; private set; } = string.Empty;
        public string ModifiersSummary { get; private set; } = string.Empty;
        public IReadOnlyList<EchoMenuEntryViewModel> Entries => entries;

        public event Action<LanternEchoMenuController> OnMenuRefreshed;

        public void BindRuntimeViews(GameObject root, Text slotsHeader, Text modifiersSummary, Text statusMessage)
        {
            if (root != null) panelRoot = root;
            if (slotsHeader != null) slotsHeaderText = slotsHeader;
            if (modifiersSummary != null) modifiersSummaryText = modifiersSummary;
            if (statusMessage != null) statusMessageText = statusMessage;
            if (panelRoot != null) panelRoot.SetActive(IsOpen);
            Refresh();
        }

        private void OnDestroy()
        {
            UnbindLantern();
        }

        public void BindLantern(BlueLantern lantern, ProgressionState state = null, EchoLoadoutController loadout = null)
        {
            UnbindLantern();
            boundLantern = lantern;
            boundState = state ?? (GameSaveManager.Instance != null ? GameSaveManager.Instance.State : null);
            boundLoadout = loadout;

            if (boundLantern != null)
            {
                boundLantern.OnLanternMenuOpened += HandleLanternOpened;
                boundLantern.OnLanternMenuClosed += HandleLanternClosed;
                IsOpen = boundLantern.IsMenuOpen;
            }

            if (boundState != null)
            {
                boundState.OnEchoLoadoutChanged += Refresh;
            }

            Refresh();
        }

        public void UnbindLantern()
        {
            if (boundLantern != null)
            {
                boundLantern.OnLanternMenuOpened -= HandleLanternOpened;
                boundLantern.OnLanternMenuClosed -= HandleLanternClosed;
                boundLantern = null;
            }
            if (boundState != null)
            {
                boundState.OnEchoLoadoutChanged -= Refresh;
            }
        }

        public bool SelectEquipEcho(string echoId)
        {
            if (boundLantern == null || boundState == null)
            {
                SetStatus("Sin farol o estado activo.");
                return false;
            }
            if (!boundState.IsEchoUnlocked(echoId))
            {
                SetStatus("Eco no desbloqueado.");
                return false;
            }
            if (boundState.EquippedEchoIds.Count >= boundState.MaxEchoSlots)
            {
                SetStatus("Ranuras llenas.");
                return false;
            }
            if (!boundLantern.TryEquipEchoAtLantern(echoId))
            {
                SetStatus("No se pudo equipar el Eco.");
                return false;
            }

            SetStatus("Eco equipado.");
            Refresh();
            return true;
        }

        public bool SelectUnequipEcho(string echoId)
        {
            if (boundLantern == null || !boundLantern.TryUnequipEchoAtLantern(echoId))
            {
                SetStatus("No se pudo desequipar el Eco.");
                return false;
            }

            SetStatus("Eco desequipado.");
            Refresh();
            return true;
        }

        public bool SelectExpandSlot(int fragmentCost = 3)
        {
            if (boundLantern == null || boundState == null)
            {
                SetStatus("Sin farol activo.");
                return false;
            }
            if (boundState.MaxEchoSlots >= BlueLantern.MaxAllowedEchoSlots)
            {
                SetStatus("Ranuras al máximo.");
                return false;
            }
            if (boundState.MemoryFragmentsCount < fragmentCost)
            {
                SetStatus("Fragmentos insuficientes.");
                return false;
            }
            if (!boundLantern.TryExpandEchoSlot(fragmentCost))
            {
                SetStatus("No se pudo expandir.");
                return false;
            }

            SetStatus("Ranura expandida.");
            Refresh();
            return true;
        }

        public void CloseMenu()
        {
            if (boundLantern != null && boundLantern.IsMenuOpen)
            {
                boundLantern.CloseLanternMenu();
            }
            else
            {
                IsOpen = false;
                Refresh();
            }
        }

        public void Refresh()
        {
            entries.Clear();
            if (boundState != null)
            {
                OccupiedSlots = boundState.EquippedEchoIds.Count;
                MaxSlots = boundState.MaxEchoSlots;

                foreach (EchoSO echo in EchoCatalog.All)
                {
                    EchoEntryStatus status = EchoEntryStatus.Locked;
                    if (boundState.IsEchoEquipped(echo.echoId)) status = EchoEntryStatus.Equipped;
                    else if (boundState.IsEchoUnlocked(echo.echoId)) status = EchoEntryStatus.UnlockedUnequipped;

                    entries.Add(new EchoMenuEntryViewModel
                    {
                        EchoId = echo.echoId,
                        DisplayName = echo.displayName,
                        Description = echo.description,
                        Category = echo.category,
                        SlotCost = echo.slotCost,
                        Status = status
                    });
                }

                ActiveEchoModifiers mods = boundLoadout != null
                    ? boundLoadout.CurrentModifiers
                    : EchoLoadoutController.CalculateModifiers(boundState.EquippedEchoIds);
                ModifiersSummary = FormatModifiersSummary(mods);
            }
            else
            {
                OccupiedSlots = 0;
                MaxSlots = 3;
                ModifiersSummary = "Sin bonos activos";
            }

            if (panelRoot != null) panelRoot.SetActive(IsOpen);
            if (slotsHeaderText != null) slotsHeaderText.text = $"Ranuras: {OccupiedSlots}/{MaxSlots}";
            if (modifiersSummaryText != null) modifiersSummaryText.text = ModifiersSummary;
            if (statusMessageText != null) statusMessageText.text = StatusMessage;

            OnMenuRefreshed?.Invoke(this);
        }

        private void HandleLanternOpened(BlueLantern _)
        {
            IsOpen = true;
            SetStatus(string.Empty);
            Refresh();
        }

        private void HandleLanternClosed(BlueLantern _)
        {
            IsOpen = false;
            Refresh();
        }

        private void SetStatus(string msg)
        {
            StatusMessage = msg ?? string.Empty;
            if (statusMessageText != null) statusMessageText.text = StatusMessage;
        }

        public static string FormatModifiersSummary(ActiveEchoModifiers mods)
        {
            var sb = new StringBuilder();
            if (mods.BonusMaxHealth > 0f) sb.Append($"+{mods.BonusMaxHealth:0} Salud; ");
            if (mods.BonusMaxMana > 0f) sb.Append($"+{mods.BonusMaxMana:0} Maná; ");
            if (mods.BonusScytheManaGain > 0f) sb.Append($"+{mods.BonusScytheManaGain:0} Maná/golpe; ");
            if (mods.BonusRiposteMultiplier > 0f) sb.Append($"+{mods.BonusRiposteMultiplier:0.00}x Riposte; ");
            if (mods.BonusHealAmount > 0f) sb.Append($"+{mods.BonusHealAmount:0} Curación; ");
            if (mods.DashCooldownMultiplier < 0.99f) sb.Append($"Dash CD x{mods.DashCooldownMultiplier:0.00}; ");
            if (mods.PostureDamageMultiplier > 1.01f) sb.Append($"Postura x{mods.PostureDamageMultiplier:0.00}; ");
            if (mods.HasPiercingOrb) sb.Append($"Orbe perforante (+{(mods.OrbDamageMultiplier - 1f) * 100f:0}%); ");

            return sb.Length > 0 ? sb.ToString().TrimEnd() : "Sin bonos activos";
        }
    }
}
