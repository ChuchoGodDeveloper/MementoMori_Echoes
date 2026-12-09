using System;
using UnityEngine;
using UnityEngine.UI;
using MementoMori.Player;

namespace MementoMori.UI
{
    /// <summary>
    /// Preferencias de accesibilidad persistidas en PlayerPrefs.
    /// </summary>
    public class AccessibilitySettings
    {
        public const string ScreenShakeKey = "MementoMori.Accessibility.ScreenShake";
        public const string HighContrastKey = "MementoMori.Accessibility.HighContrastTelegraphs";
        public const string TextSpeedKey = "MementoMori.Accessibility.TextSpeed";

        private float screenShakeIntensity = 1.0f;
        private bool highContrastTelegraphs = false;
        private float textSpeedMultiplier = 1.0f;

        public float ScreenShakeIntensity
        {
            get => screenShakeIntensity;
            set => screenShakeIntensity = Mathf.Clamp(float.IsNaN(value) ? 1.0f : value, 0f, 1.5f);
        }

        public bool HighContrastTelegraphs
        {
            get => highContrastTelegraphs;
            set => highContrastTelegraphs = value;
        }

        public float TextSpeedMultiplier
        {
            get => textSpeedMultiplier;
            set => textSpeedMultiplier = Mathf.Clamp(float.IsNaN(value) ? 1.0f : value, 0.5f, 2.0f);
        }

        public void LoadFromPrefs()
        {
            ScreenShakeIntensity = PlayerPrefs.GetFloat(ScreenShakeKey, 1.0f);
            HighContrastTelegraphs = PlayerPrefs.GetInt(HighContrastKey, 0) == 1;
            TextSpeedMultiplier = PlayerPrefs.GetFloat(TextSpeedKey, 1.0f);
        }

        public void SaveToPrefs()
        {
            PlayerPrefs.SetFloat(ScreenShakeKey, screenShakeIntensity);
            PlayerPrefs.SetInt(HighContrastKey, highContrastTelegraphs ? 1 : 0);
            PlayerPrefs.SetFloat(TextSpeedKey, textSpeedMultiplier);
            PlayerPrefs.Save();
        }

        public void ResetDefaults()
        {
            ScreenShakeIntensity = 1.0f;
            HighContrastTelegraphs = false;
            TextSpeedMultiplier = 1.0f;
        }
    }

    /// <summary>
    /// Controlador de Pausa, Perfiles de Control y Accesibilidad.
    /// </summary>
    public class PauseSettingsUIController : MonoBehaviour
    {
        [Header("Referencias UGUI Opcionales")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text bindingsSummaryText;

        private PlayerInputReader inputReader;

        public AccessibilitySettings Accessibility { get; } = new AccessibilitySettings();
        public PlayerInputReader InputReader => inputReader;
        public ControlProfile ActiveProfile => inputReader != null ? inputReader.ActiveProfile : ControlProfile.KeyboardMouse;
        public bool IsOpen { get; private set; }
        public bool IsListeningForRebind { get; private set; }
        public KeyAction PendingRebindAction { get; private set; }

        public event Action<PauseSettingsUIController> OnSettingsChanged;

        public void BindRuntimeViews(GameObject root, Text bindingsSummary)
        {
            if (root != null) panelRoot = root;
            if (bindingsSummary != null) bindingsSummaryText = bindingsSummary;
            if (panelRoot != null) panelRoot.SetActive(IsOpen);
            RefreshViews();
        }

        private void Awake()
        {
            Accessibility.LoadFromPrefs();
            if (inputReader == null) inputReader = FindAnyObjectByType<PlayerInputReader>();
        }

        public void BindInputReader(PlayerInputReader reader)
        {
            inputReader = reader;
            RefreshViews();
        }

        public void OpenSettings()
        {
            IsOpen = true;
            if (Application.isPlaying && Core.GameManager.Instance != null && !Core.GameManager.Instance.IsPaused)
            {
                Core.GameManager.Instance.SetPaused(true);
            }
            RefreshViews();
        }

        public void CloseSettings()
        {
            IsListeningForRebind = false;
            IsOpen = false;
            if (Application.isPlaying && Core.GameManager.Instance != null && Core.GameManager.Instance.IsPaused)
            {
                Core.GameManager.Instance.SetPaused(false);
            }
            RefreshViews();
        }

        public void BeginRebind(KeyAction action)
        {
            PendingRebindAction = action;
            IsListeningForRebind = true;
            RefreshViews();
            OnSettingsChanged?.Invoke(this);
        }

        public bool TryCaptureRebindKey(KeyCode key)
        {
            if (!IsListeningForRebind || key == KeyCode.None) return false;
            IsListeningForRebind = false;
            if (key != KeyCode.Escape && inputReader != null)
            {
                inputReader.Keybindings.SetKey(PendingRebindAction, key, persist: true);
            }
            RefreshViews();
            OnSettingsChanged?.Invoke(this);
            return true;
        }

        public void RestoreDefaultKeybindings()
        {
            IsListeningForRebind = false;
            inputReader?.ResetKeybindingsToDefault(persist: true);
            RefreshViews();
            OnSettingsChanged?.Invoke(this);
        }

        public void SetControlProfile(ControlProfile profile)
        {
            if (inputReader != null)
            {
                inputReader.SetProfile(profile, persist: true);
            }
            RefreshViews();
            OnSettingsChanged?.Invoke(this);
        }

        public void SetScreenShakeIntensity(float value)
        {
            Accessibility.ScreenShakeIntensity = value;
            Accessibility.SaveToPrefs();
            OnSettingsChanged?.Invoke(this);
        }

        public void SetHighContrastTelegraphs(bool enabled)
        {
            Accessibility.HighContrastTelegraphs = enabled;
            Accessibility.SaveToPrefs();
            OnSettingsChanged?.Invoke(this);
        }

        public void SetTextSpeedMultiplier(float value)
        {
            Accessibility.TextSpeedMultiplier = value;
            Accessibility.SaveToPrefs();
            OnSettingsChanged?.Invoke(this);
        }

        public static string GetControlBindingsSummary(ControlProfile profile)
        {
            switch (profile)
            {
                case ControlProfile.TwoHandedKeyboard:
                    return "Mover: A/D | Saltar: Espacio | Guadaña: J | Dash: K | Orbe: L | Parry: I | Curación: U | Desgarro: O | Interactuar: F/Enter";
                case ControlProfile.Gamepad:
                    return "Mover: Stick Izq | Saltar: A/X | Dash: B/O | Guadaña: X/Cuadrado | Orbe: Y/Triángulo | Curación: LB/L1 | Parry: RB/R1 | Desgarro: RT/R2";
                case ControlProfile.KeyboardMouse:
                default:
                    return "Mover: WASD/Flechas | Saltar: Espacio/W | Dash: Shift/K | Guadaña: Q/Clic Izq | Orbe: E/Clic Der | Parry: R | Curación: C/V | Desgarro: X | Interactuar: F/Enter";
            }
        }

        private void RefreshViews()
        {
            if (panelRoot != null) panelRoot.SetActive(IsOpen);
            if (bindingsSummaryText != null) bindingsSummaryText.text = GetControlBindingsSummary(ActiveProfile);
        }
    }
}
