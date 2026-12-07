using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MementoMori.Combat;
using MementoMori.Persistence;
using MementoMori.Player;

namespace MementoMori.UI
{
    /// <summary>
    /// Construye en runtime un Canvas UGUI oscuro gótico (#0F0F0F / #121212, acentos #A855F7 / #3B82F6)
    /// con los paneles de UI (HUD compacto, Farol, Mapa, Diálogo, Pausa/Controles, Inventario, Manual y Finales).
    /// </summary>
    public class RuntimeUiOverlayBuilder : MonoBehaviour
    {
        public const string OverlayCanvasName = "RuntimeUiOverlayCanvas";
        public const string ManualShownPrefsKey = "MementoMori.ManualShownOnce";

        private static readonly Color PanelBgColor = new Color(0.06f, 0.06f, 0.08f, 0.94f);
        private static readonly Color SubPanelBgColor = new Color(0.08f, 0.08f, 0.11f, 0.95f);
        private static readonly Color PurpleAccent = new Color(0.66f, 0.33f, 0.97f, 1f);
        private static readonly Color BlueAccent = new Color(0.23f, 0.51f, 0.96f, 1f);
        private static readonly Color CrimsonAccent = new Color(0.86f, 0.24f, 0.34f, 1f);
        private static readonly Color GoldAccent = new Color(0.95f, 0.78f, 0.28f, 1f);
        private static readonly Color TextPrimary = new Color(0.94f, 0.95f, 0.98f, 1f);

        private Font cachedFont;
        private GameHudController hudController;
        private LanternEchoMenuController lanternController;
        private WorldMapUIController mapController;
        private DialogueUIController dialogueController;
        private PauseSettingsUIController pauseController;
        private EndingScreenController endingController;
        private InventoryUIController inventoryController;
        private PlayerCombat boundCombat;

        private readonly Dictionary<KeyAction, Text> rebindButtonLabels = new Dictionary<KeyAction, Text>();
        private Text manualBodyText;
        private GameObject statusToastRoot;
        private Text statusToastText;
        private float statusToastTimer;

        public Canvas OverlayCanvas { get; private set; }
        public GameObject HudPanelRoot { get; private set; }
        public GameObject HealthBarRoot { get; private set; }
        public GameObject ManaBarRoot { get; private set; }
        public GameObject BossPanelRoot { get; private set; }
        public Text AbilitiesText { get; private set; }
        public bool IsCompactHudMode { get; private set; }
        public GameObject LanternPanelRoot { get; private set; }
        public GameObject MapPanelRoot { get; private set; }
        public GameObject DialoguePanelRoot { get; private set; }
        public GameObject PausePanelRoot { get; private set; }
        public GameObject PauseControlsSection { get; private set; }
        public GameObject EndingPanelRoot { get; private set; }
        public GameObject InventoryPanelRoot { get; private set; }
        public GameObject CombatManualPanel { get; private set; }
        public bool IsManualOpen { get; private set; }
        public string LastToastMessage { get; private set; } = string.Empty;
        public bool IsBuilt { get; private set; }

        public void BuildOrBind(
            GameHudController hud,
            LanternEchoMenuController lantern,
            WorldMapUIController map,
            DialogueUIController dialogue,
            PauseSettingsUIController pause,
            EndingScreenController ending,
            InventoryUIController inventory = null,
            PlayerCombat combat = null)
        {
            hudController = hud;
            lanternController = lantern;
            mapController = map;
            dialogueController = dialogue;
            pauseController = pause;
            endingController = ending;
            inventoryController = inventory;

            BindCombatEvents(combat);

            if (IsBuilt && OverlayCanvas != null)
            {
                RefreshDynamicControlLabels();
                return;
            }

            cachedFont = ResolveFont();
            GameObject canvasGo = GameObject.Find(OverlayCanvasName);
            if (canvasGo == null)
            {
                canvasGo = new GameObject(OverlayCanvasName);
                canvasGo.transform.SetParent(transform, false);
            }

            OverlayCanvas = canvasGo.GetComponent<Canvas>();
            if (OverlayCanvas == null) OverlayCanvas = canvasGo.AddComponent<Canvas>();
            OverlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            OverlayCanvas.sortingOrder = 50;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            if (canvasGo.GetComponent<GraphicRaycaster>() == null)
            {
                canvasGo.AddComponent<GraphicRaycaster>();
            }

            RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
            BuildHudOverlay(canvasRect);
            BuildStatusToast(canvasRect);
            BuildLanternOverlay(canvasRect);
            BuildMapOverlay(canvasRect);
            BuildDialogueOverlay(canvasRect);
            BuildPauseOverlay(canvasRect);
            BuildInventoryOverlay(canvasRect);
            BuildCombatManualOverlay(canvasRect);
            BuildEndingOverlay(canvasRect);

            if (pauseController != null)
            {
                pauseController.OnSettingsChanged -= HandleSettingsChanged;
                pauseController.OnSettingsChanged += HandleSettingsChanged;
            }

            IsBuilt = true;
            RefreshDynamicControlLabels();

            if (Application.isPlaying && gameObject.scene.IsValid()
                && string.Equals(gameObject.scene.name, "BosqueDelOlvido_Tutorial", StringComparison.Ordinal)
                && PlayerPrefs.GetInt(ManualShownPrefsKey, 0) == 0)
            {
                PlayerPrefs.SetInt(ManualShownPrefsKey, 1);
                PlayerPrefs.Save();
                OpenManual();
            }
        }

        private void OnDestroy()
        {
            if (boundCombat != null)
            {
                boundCombat.OnLockedAbilityAttempted -= HandleLockedAbilityAttempted;
            }
            if (pauseController != null)
            {
                pauseController.OnSettingsChanged -= HandleSettingsChanged;
            }
        }

        public void BindCombatEvents(PlayerCombat combat)
        {
            if (boundCombat != null)
            {
                boundCombat.OnLockedAbilityAttempted -= HandleLockedAbilityAttempted;
            }
            boundCombat = combat;
            if (boundCombat != null)
            {
                boundCombat.OnLockedAbilityAttempted += HandleLockedAbilityAttempted;
            }
        }

        public void ShowToast(string message, float duration = 2.5f)
        {
            LastToastMessage = message ?? string.Empty;
            statusToastTimer = Mathf.Max(0.1f, duration);
            if (statusToastText != null) statusToastText.text = LastToastMessage;
            if (statusToastRoot != null) statusToastRoot.SetActive(!string.IsNullOrEmpty(LastToastMessage));
        }

        public void OpenManual()
        {
            IsManualOpen = true;
            RefreshManualBody();
            if (CombatManualPanel != null) CombatManualPanel.SetActive(true);
        }

        public void CloseManual()
        {
            IsManualOpen = false;
            if (CombatManualPanel != null) CombatManualPanel.SetActive(false);
        }

        public void ToggleManual()
        {
            if (IsManualOpen) CloseManual();
            else OpenManual();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (statusToastTimer > 0f)
            {
                statusToastTimer -= Time.unscaledDeltaTime;
                if (statusToastTimer <= 0f && statusToastRoot != null)
                {
                    statusToastRoot.SetActive(false);
                }
            }

            if (pauseController != null && pauseController.IsListeningForRebind)
            {
                if (TryCaptureAnyPressedKey(out KeyCode captured))
                {
                    pauseController.TryCaptureRebindKey(captured);
                    RefreshDynamicControlLabels();
                    return;
                }
            }

            if (IsManualOpen)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))
                {
                    CloseManual();
                    return;
                }
            }

            CustomKeybindings kb = pauseController?.InputReader?.Keybindings;
            KeyCode mapKey = kb != null ? kb.GetKey(KeyAction.Map) : KeyCode.M;
            KeyCode invKey = kb != null ? kb.GetKey(KeyAction.Inventory) : KeyCode.I;
            KeyCode manualKey = kb != null ? kb.GetKey(KeyAction.Manual) : KeyCode.H;

            if (mapController != null && (Input.GetKeyDown(mapKey) || Input.GetKeyDown(KeyCode.Tab)))
            {
                mapController.ToggleMap();
            }

            if (inventoryController != null && Input.GetKeyDown(invKey))
            {
                inventoryController.ToggleInventory();
            }

            if (Input.GetKeyDown(manualKey))
            {
                ToggleManual();
            }

            if (pauseController != null && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)))
            {
                if (pauseController.IsOpen) pauseController.CloseSettings();
                else pauseController.OpenSettings();
            }

            if (dialogueController != null && dialogueController.IsOpen)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) dialogueController.ChooseOption(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) dialogueController.ChooseOption(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) dialogueController.ChooseOption(2);
                else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) dialogueController.MoveSelection(-1);
                else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) dialogueController.MoveSelection(1);
                else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space))
                {
                    dialogueController.ConfirmSelection();
                }
            }

            if (IsCompactHudMode && HudPanelRoot != null)
            {
                RectTransform rt = HudPanelRoot.GetComponent<RectTransform>();
                if (rt != null)
                {
                    float targetY = ComputeCompactHudAnchoredY();
                    if (Mathf.Abs(rt.anchoredPosition.y - targetY) > 1f)
                    {
                        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, targetY);
                    }
                }
            }
        }

        private static bool TryCaptureAnyPressedKey(out KeyCode key)
        {
            foreach (KeyCode candidate in Enum.GetValues(typeof(KeyCode)))
            {
                if (candidate == KeyCode.None || candidate >= KeyCode.Mouse0) continue;
                if (Input.GetKeyDown(candidate))
                {
                    key = candidate;
                    return true;
                }
            }
            key = KeyCode.None;
            return false;
        }

        private static float ComputeCompactHudAnchoredY()
        {
            float screenH = Mathf.Max(360f, Screen.height);
            float scale = Mathf.Clamp(1080f / screenH, 0.5f, 3f);
            return -Mathf.Max(154f, 154f * scale);
        }

        private void HandleLockedAbilityAttempted(AbilityId ability, string msg)
        {
            ShowToast(msg, 2.8f);
        }

        private void HandleSettingsChanged(PauseSettingsUIController _)
        {
            RefreshDynamicControlLabels();
            inventoryController?.Refresh();
        }

        private void RefreshDynamicControlLabels()
        {
            CustomKeybindings kb = pauseController?.InputReader?.Keybindings ?? new CustomKeybindings();
            foreach (var kv in rebindButtonLabels)
            {
                if (kv.Value == null) continue;
                bool listening = pauseController != null && pauseController.IsListeningForRebind && pauseController.PendingRebindAction == kv.Key;
                kv.Value.text = listening ? "[Pulsa tecla...]" : $"Cambiar ({kb.GetKey(kv.Key)})";
            }
            RefreshManualBody();
        }

        private void RefreshManualBody()
        {
            if (manualBodyText == null) return;
            CustomKeybindings kb = pauseController?.InputReader?.Keybindings ?? new CustomKeybindings();
            manualBodyText.text =
                $"MOVIMIENTO:\n" +
                $"  Izquierda / Derecha: {kb.GetKey(KeyAction.MoveLeft)} / {kb.GetKey(KeyAction.MoveRight)} (o Flechas)\n" +
                $"  Saltar: {kb.GetKey(KeyAction.Jump)} / W / Flecha Arriba\n" +
                $"COMBATE INICIAL:\n" +
                $"  Guadaña de Cristal: {kb.GetKey(KeyAction.Scythe)} o Clic Izq (combo 3 cortes)\n" +
                $"  Parry Táctico: {kb.GetKey(KeyAction.Parry)} (refleja y aturde; Riposte x2)\n" +
                $"  Curación Táctica: {kb.GetKey(KeyAction.TacticalHeal)} (40 Maná -> +25 Salud)\n" +
                $"  Postura: Al llenarse, el enemigo entra en Aturdimiento\n" +
                $"MENÚS: Inventario [{kb.GetKey(KeyAction.Inventory)}]  |  Mapa [{kb.GetKey(KeyAction.Map)}]  |  Manual [{kb.GetKey(KeyAction.Manual)}]  |  Pausa [Esc]";
        }

        private void BuildHudOverlay(RectTransform parent)
        {
            bool hasLegacyHud = FindAnyObjectByType<GameHUD>(FindObjectsInactive.Exclude) != null;
            IsCompactHudMode = hasLegacyHud;

            Vector2 hudPos = hasLegacyHud ? new Vector2(20f, ComputeCompactHudAnchoredY()) : new Vector2(20f, -20f);
            Vector2 hudSize = hasLegacyHud ? new Vector2(380f, 64f) : new Vector2(380f, 140f);

            HudPanelRoot = CreatePanel(parent, "RuntimeHUD_Panel", new Vector2(0f, 1f), new Vector2(0f, 1f), hudPos, hudSize, new Color(0.05f, 0.05f, 0.07f, 0.78f), PurpleAccent);
            RectTransform rootRect = HudPanelRoot.GetComponent<RectTransform>();

            Image healthFill = CreateBar(rootRect, "HealthBar", new Vector2(14f, -12f), new Vector2(320f, 16f), CrimsonAccent);
            Image manaFill = CreateBar(rootRect, "ManaBar", new Vector2(14f, -34f), new Vector2(280f, 14f), BlueAccent);
            HealthBarRoot = healthFill.transform.parent.gameObject;
            ManaBarRoot = manaFill.transform.parent.gameObject;

            float postureY = hasLegacyHud ? -10f : -56f;
            Image postureFill = CreateBar(rootRect, "PostureBar", new Vector2(14f, postureY), new Vector2(260f, 12f), GoldAccent);

            float abilitiesY = hasLegacyHud ? -28f : -78f;
            AbilitiesText = CreateText(rootRect, "AbilitiesText", "Habilidades: --", new Vector2(14f, abilitiesY), new Vector2(352f, 26f), 13, TextAnchor.MiddleLeft);

            Text fragmentsText = CreateText(rootRect, "FragmentsText", "Fragmentos: 0", new Vector2(14f, -108f), new Vector2(340f, 24f), 14, TextAnchor.MiddleLeft);

            if (hasLegacyHud)
            {
                HealthBarRoot.SetActive(false);
                ManaBarRoot.SetActive(false);
                fragmentsText.gameObject.SetActive(false);
            }

            BossPanelRoot = CreatePanel(parent, "RuntimeBoss_Panel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(620f, 58f), PanelBgColor, PurpleAccent);
            RectTransform bossRect = BossPanelRoot.GetComponent<RectTransform>();
            Text bossName = CreateText(bossRect, "BossNameText", "Jefe", new Vector2(16f, -6f), new Vector2(588f, 22f), 16, TextAnchor.MiddleCenter);
            Image bossFill = CreateBar(bossRect, "BossHealthBar", new Vector2(24f, -34f), new Vector2(572f, 14f), CrimsonAccent);
            BossPanelRoot.SetActive(false);

            hudController?.BindRuntimeViews(healthFill, manaFill, postureFill, bossFill, bossName, fragmentsText, BossPanelRoot, AbilitiesText);
        }

        private void BuildStatusToast(RectTransform parent)
        {
            statusToastRoot = CreatePanel(parent, "StatusToast_Panel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(560f, 42f), PanelBgColor, GoldAccent);
            statusToastText = CreateText(statusToastRoot.GetComponent<RectTransform>(), "ToastText", "", new Vector2(16f, -6f), new Vector2(528f, 30f), 15, TextAnchor.MiddleCenter);
            statusToastRoot.SetActive(false);
        }

        private void BuildLanternOverlay(RectTransform parent)
        {
            LanternPanelRoot = CreateCenteredPanel(parent, "LanternEchoMenu_Panel", new Vector2(680f, 440f), BlueAccent);
            RectTransform rect = LanternPanelRoot.GetComponent<RectTransform>();

            CreateText(rect, "Title", "FAROL AZUL — ECOS DE MEMORIA", new Vector2(20f, -16f), new Vector2(640f, 34f), 20, TextAnchor.MiddleCenter);
            Text slotsHeader = CreateText(rect, "SlotsHeader", "Ranuras: 0/3", new Vector2(24f, -62f), new Vector2(632f, 28f), 16, TextAnchor.MiddleLeft);
            Text modifiersSummary = CreateText(rect, "ModifiersSummary", "Sin Ecos equipados.", new Vector2(24f, -100f), new Vector2(632f, 180f), 15, TextAnchor.UpperLeft);
            Text statusMsg = CreateText(rect, "StatusMessage", "", new Vector2(24f, -300f), new Vector2(632f, 30f), 15, TextAnchor.MiddleLeft);

            CreateButton(rect, "Btn_ExpandSlot", "Expandir Ranura", new Vector2(24f, -360f), new Vector2(190f, 42f), PurpleAccent, () => lanternController?.SelectExpandSlot());
            CreateButton(rect, "Btn_ToggleFirstEcho", "Equipar/Quitar Eco", new Vector2(236f, -360f), new Vector2(208f, 42f), BlueAccent, () =>
            {
                if (lanternController == null || lanternController.Entries.Count == 0) return;
                var first = lanternController.Entries[0];
                if (first.Status == EchoEntryStatus.Equipped) lanternController.SelectUnequipEcho(first.EchoId);
                else lanternController.SelectEquipEcho(first.EchoId);
            });
            CreateButton(rect, "Btn_CloseLantern", "Cerrar", new Vector2(466f, -360f), new Vector2(190f, 42f), CrimsonAccent, () => lanternController?.CloseMenu());

            lanternController?.BindRuntimeViews(LanternPanelRoot, slotsHeader, modifiersSummary, statusMsg);
        }

        private void BuildMapOverlay(RectTransform parent)
        {
            MapPanelRoot = CreateCenteredPanel(parent, "WorldMap_Panel", new Vector2(760f, 480f), PurpleAccent);
            RectTransform rect = MapPanelRoot.GetComponent<RectTransform>();

            CreateText(rect, "Title", "MAPA DE LA DIMENSIÓN INTERMEDIA", new Vector2(20f, -16f), new Vector2(720f, 34f), 20, TextAnchor.MiddleCenter);
            Text pctText = CreateText(rect, "DiscoveryPct", "0%", new Vector2(24f, -60f), new Vector2(712f, 30f), 18, TextAnchor.MiddleCenter);

            CreateButton(rect, "Btn_All", "Todos", new Vector2(24f, -408f), new Vector2(130f, 40f), PurpleAccent, () => mapController?.SetBiomeFilter(BiomeFilter.All));
            CreateButton(rect, "Btn_Forest", "Bosque", new Vector2(168f, -408f), new Vector2(130f, 40f), BlueAccent, () => mapController?.SetBiomeFilter(BiomeFilter.BosqueDelOlvido));
            CreateButton(rect, "Btn_Caverns", "Cavernas", new Vector2(312f, -408f), new Vector2(130f, 40f), BlueAccent, () => mapController?.SetBiomeFilter(BiomeFilter.CavernasDelLamento));
            CreateButton(rect, "Btn_Tower", "Torreón", new Vector2(456f, -408f), new Vector2(130f, 40f), BlueAccent, () => mapController?.SetBiomeFilter(BiomeFilter.TorreonDelJuicio));
            CreateButton(rect, "Btn_CloseMap", "Cerrar", new Vector2(600f, -408f), new Vector2(136f, 40f), CrimsonAccent, () => mapController?.CloseMap());

            mapController?.BindRuntimeViews(MapPanelRoot, pctText);
        }

        private void BuildDialogueOverlay(RectTransform parent)
        {
            Color dialogueBg = new Color(0.05f, 0.05f, 0.08f, 0.90f);
            DialoguePanelRoot = CreatePanel(parent, "Dialogue_Panel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(880f, 224f), dialogueBg, PurpleAccent);
            RectTransform rect = DialoguePanelRoot.GetComponent<RectTransform>();

            Text speakerText = CreateText(rect, "SpeakerText", "El Guardián", new Vector2(24f, -14f), new Vector2(832f, 28f), 18, TextAnchor.MiddleLeft);
            speakerText.color = GoldAccent;
            Text lineText = CreateText(rect, "LineText", "", new Vector2(24f, -48f), new Vector2(832f, 108f), 16, TextAnchor.UpperLeft);

            Button btn1 = CreateButton(rect, "Btn_Choice1", "", new Vector2(24f, -170f), new Vector2(260f, 38f), BlueAccent, () => dialogueController?.ChooseOption(0));
            Button btn2 = CreateButton(rect, "Btn_Choice2", "", new Vector2(308f, -170f), new Vector2(260f, 38f), PurpleAccent, () => dialogueController?.ChooseOption(1));
            Button btn3 = CreateButton(rect, "Btn_Choice3", "", new Vector2(592f, -170f), new Vector2(260f, 38f), CrimsonAccent, () =>
            {
                if (dialogueController != null && dialogueController.AvailableChoices.Count >= 3)
                    dialogueController.ChooseOption(2);
                else
                    dialogueController?.CloseDialogue();
            });

            Text continueHint = CreateText(rect, "ContinueHint", "Presiona [F] para continuar", new Vector2(24f, -172f), new Vector2(832f, 32f), 14, TextAnchor.MiddleRight);
            continueHint.color = GoldAccent;

            dialogueController?.BindRuntimeViews(DialoguePanelRoot, speakerText, lineText);
            dialogueController?.BindChoiceViews(
                new[] { btn1, btn2, btn3 },
                new[]
                {
                    btn1.GetComponentInChildren<Text>(),
                    btn2.GetComponentInChildren<Text>(),
                    btn3.GetComponentInChildren<Text>()
                },
                continueHint);
        }

        private void BuildPauseOverlay(RectTransform parent)
        {
            PausePanelRoot = CreateCenteredPanel(parent, "PauseSettings_Panel", new Vector2(760f, 580f), PurpleAccent);
            RectTransform rect = PausePanelRoot.GetComponent<RectTransform>();

            CreateText(rect, "Title", "PAUSA, CONTROLES Y ACCESIBILIDAD", new Vector2(20f, -14f), new Vector2(720f, 32f), 20, TextAnchor.MiddleCenter);
            Text bindingsSummary = CreateText(rect, "BindingsSummary", "Perfil activo", new Vector2(24f, -52f), new Vector2(712f, 54f), 14, TextAnchor.UpperLeft);

            CreateButton(rect, "Btn_KM", "Teclado+Ratón", new Vector2(24f, -112f), new Vector2(224f, 36f), BlueAccent, () => pauseController?.SetControlProfile(ControlProfile.KeyboardMouse));
            CreateButton(rect, "Btn_2H", "Solo Teclado", new Vector2(268f, -112f), new Vector2(224f, 36f), BlueAccent, () => pauseController?.SetControlProfile(ControlProfile.TwoHandedKeyboard));
            CreateButton(rect, "Btn_Pad", "Mando", new Vector2(512f, -112f), new Vector2(224f, 36f), BlueAccent, () => pauseController?.SetControlProfile(ControlProfile.Gamepad));

            CreateButton(rect, "Btn_Contrast", "Alto Contraste", new Vector2(24f, -156f), new Vector2(224f, 36f), PurpleAccent, () =>
            {
                if (pauseController != null) pauseController.SetHighContrastTelegraphs(!pauseController.Accessibility.HighContrastTelegraphs);
            });
            CreateButton(rect, "Btn_Shake", "Vibración 0% / 100%", new Vector2(268f, -156f), new Vector2(224f, 36f), PurpleAccent, () =>
            {
                if (pauseController == null) return;
                float next = pauseController.Accessibility.ScreenShakeIntensity > 0.05f ? 0f : 1f;
                pauseController.SetScreenShakeIntensity(next);
            });
            CreateButton(rect, "Btn_ToggleControls", "Controles", new Vector2(512f, -156f), new Vector2(224f, 36f), GoldAccent, () =>
            {
                if (PauseControlsSection != null) PauseControlsSection.SetActive(!PauseControlsSection.activeSelf);
            });

            PauseControlsSection = CreatePanel(rect, "PauseControls_Section", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -202f), new Vector2(712f, 260f), SubPanelBgColor, BlueAccent);
            RectTransform ctrlRect = PauseControlsSection.GetComponent<RectTransform>();
            rebindButtonLabels.Clear();

            (KeyAction action, string label)[] rows =
            {
                (KeyAction.MoveLeft, "Mover Izq"),
                (KeyAction.MoveRight, "Mover Der"),
                (KeyAction.Jump, "Saltar"),
                (KeyAction.Scythe, "Guadaña"),
                (KeyAction.Parry, "Parry"),
                (KeyAction.Dash, "Dash"),
                (KeyAction.LightOrb, "Orbe de Luz"),
                (KeyAction.TacticalHeal, "Curación"),
                (KeyAction.MemoryRend, "Desgarro"),
                (KeyAction.Interact, "Interactuar")
            };

            for (int i = 0; i < rows.Length; i++)
            {
                int col = i / 5;
                int row = i % 5;
                float x = 12f + col * 352f;
                float y = -12f - row * 40f;
                KeyAction action = rows[i].action;

                CreateText(ctrlRect, $"Lbl_{action}", rows[i].label, new Vector2(x, y), new Vector2(130f, 32f), 13, TextAnchor.MiddleLeft);
                Button btn = CreateButton(ctrlRect, $"Btn_Rebind_{action}", "Cambiar", new Vector2(x + 136f, y), new Vector2(198f, 32f), PurpleAccent, () =>
                {
                    pauseController?.BeginRebind(action);
                    RefreshDynamicControlLabels();
                });
                rebindButtonLabels[action] = btn.GetComponentInChildren<Text>();
            }

            CreateButton(ctrlRect, "Btn_ResetKeys", "Restaurar por defecto", new Vector2(240f, -218f), new Vector2(232f, 34f), GoldAccent, () =>
            {
                pauseController?.RestoreDefaultKeybindings();
                RefreshDynamicControlLabels();
            });

            CreateButton(rect, "Btn_OpenInventory", "Inventario [I]", new Vector2(24f, -482f), new Vector2(224f, 40f), BlueAccent, () => inventoryController?.OpenInventory());
            CreateButton(rect, "Btn_OpenManual", "Manual [H]", new Vector2(268f, -482f), new Vector2(224f, 40f), PurpleAccent, OpenManual);
            CreateButton(rect, "Btn_ClosePause", "Reanudar", new Vector2(512f, -482f), new Vector2(224f, 40f), CrimsonAccent, () => pauseController?.CloseSettings());

            pauseController?.BindRuntimeViews(PausePanelRoot, bindingsSummary);
        }

        private void BuildInventoryOverlay(RectTransform parent)
        {
            InventoryPanelRoot = CreateCenteredPanel(parent, "Inventory_Panel", new Vector2(780f, 520f), BlueAccent);
            RectTransform rect = InventoryPanelRoot.GetComponent<RectTransform>();

            CreateText(rect, "Title", "INVENTARIO Y ESTADO DE LÚMEN", new Vector2(20f, -16f), new Vector2(740f, 34f), 20, TextAnchor.MiddleCenter);
            Text abilities = CreateText(rect, "InventoryAbilities", "", new Vector2(24f, -62f), new Vector2(360f, 320f), 14, TextAnchor.UpperLeft);
            Text echoes = CreateText(rect, "InventoryEchoes", "", new Vector2(396f, -62f), new Vector2(360f, 320f), 14, TextAnchor.UpperLeft);
            Text progress = CreateText(rect, "InventoryProgress", "", new Vector2(24f, -400f), new Vector2(732f, 40f), 15, TextAnchor.MiddleLeft);

            CreateButton(rect, "Btn_CloseInventory", "Cerrar [I]", new Vector2(290f, -456f), new Vector2(200f, 42f), CrimsonAccent, () => inventoryController?.CloseInventory());

            inventoryController?.BindRuntimeViews(InventoryPanelRoot, abilities, echoes, progress);
        }

        private void BuildCombatManualOverlay(RectTransform parent)
        {
            CombatManualPanel = CreateCenteredPanel(parent, "CombatManual_Panel", new Vector2(740f, 470f), GoldAccent);
            RectTransform rect = CombatManualPanel.GetComponent<RectTransform>();

            CreateText(rect, "Title", "MANUAL DE COMBATE Y EXPLORACIÓN", new Vector2(20f, -16f), new Vector2(700f, 34f), 20, TextAnchor.MiddleCenter);
            manualBodyText = CreateText(rect, "ManualBody", "", new Vector2(24f, -64f), new Vector2(692f, 320f), 15, TextAnchor.UpperLeft);
            CreateButton(rect, "Btn_StartManual", "Comenzar [Espacio]", new Vector2(250f, -404f), new Vector2(240f, 44f), PurpleAccent, CloseManual);

            RefreshManualBody();
            CombatManualPanel.SetActive(false);
        }

        private void BuildEndingOverlay(RectTransform parent)
        {
            EndingPanelRoot = CreateCenteredPanel(parent, "EndingScreen_Panel", new Vector2(720f, 440f), GoldAccent);
            RectTransform rect = EndingPanelRoot.GetComponent<RectTransform>();

            Text title = CreateText(rect, "EndingTitle", "FINAL", new Vector2(24f, -20f), new Vector2(672f, 38f), 22, TextAnchor.MiddleCenter);
            Text epilogue = CreateText(rect, "EndingEpilogue", "", new Vector2(24f, -72f), new Vector2(672f, 180f), 16, TextAnchor.UpperCenter);
            Text stats = CreateText(rect, "EndingStats", "", new Vector2(24f, -270f), new Vector2(672f, 64f), 15, TextAnchor.MiddleCenter);

            CreateButton(rect, "Btn_Continue", "Seguir Explorando", new Vector2(96f, -360f), new Vector2(240f, 44f), BlueAccent, () => endingController?.ContinueExploringAfterEnding());
            CreateButton(rect, "Btn_MainMenu", "Menú Principal", new Vector2(384f, -360f), new Vector2(240f, 44f), PurpleAccent, () => endingController?.ReturnToMainMenu());

            endingController?.BindRuntimeViews(EndingPanelRoot, title, epilogue, stats);
        }

        private GameObject CreateCenteredPanel(RectTransform parent, string name, Vector2 size, Color borderColor)
        {
            return CreatePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, PanelBgColor, borderColor);
        }

        private GameObject CreatePanel(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color bgColor, Color borderColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2((anchorMin.x + anchorMax.x) * 0.5f, (anchorMin.y + anchorMax.y) * 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            bg.color = bgColor;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(2f, -2f);

            return go;
        }

        private Image CreateBar(RectTransform parent, string name, Vector2 anchoredPos, Vector2 size, Color fillColor)
        {
            GameObject bgGo = new GameObject(name + "_BG");
            bgGo.transform.SetParent(parent, false);
            RectTransform bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 1f);
            bgRt.anchorMax = new Vector2(0f, 1f);
            bgRt.pivot = new Vector2(0f, 1f);
            bgRt.anchoredPosition = anchoredPos;
            bgRt.sizeDelta = size;
            bgGo.AddComponent<Image>().color = SubPanelBgColor;

            GameObject fillGo = new GameObject(name + "_Fill");
            fillGo.transform.SetParent(bgRt, false);
            RectTransform fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            Image fillImg = fillGo.AddComponent<Image>();
            fillImg.color = fillColor;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 1f;
            return fillImg;
        }

        private Text CreateText(RectTransform parent, string name, string content, Vector2 anchoredPos, Vector2 size, int fontSize, TextAnchor alignment)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Text txt = go.AddComponent<Text>();
            txt.font = cachedFont;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = TextPrimary;
            txt.text = content;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            return txt;
        }

        private Button CreateButton(RectTransform parent, string name, string label, Vector2 anchoredPos, Vector2 size, Color accentColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = SubPanelBgColor;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = accentColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            Text txt = CreateText(rt, "Label", label, Vector2.zero, size, 14, TextAnchor.MiddleCenter);
            RectTransform txtRt = txt.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            return btn;
        }

        private static Font ResolveFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return font;
        }
    }
}
