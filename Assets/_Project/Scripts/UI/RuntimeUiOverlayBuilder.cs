using UnityEngine;
using UnityEngine.UI;
using MementoMori.Player;

namespace MementoMori.UI
{
    /// <summary>
    /// Construye en runtime un Canvas UGUI oscuro gótico (#0F0F0F / #121212, acentos #A855F7 / #3B82F6)
    /// con los 6 paneles de UI y sus botones interactivos, enlazándolos a los controladores MVP.
    /// </summary>
    public class RuntimeUiOverlayBuilder : MonoBehaviour
    {
        public const string OverlayCanvasName = "RuntimeUiOverlayCanvas";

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

        public Canvas OverlayCanvas { get; private set; }
        public GameObject HudPanelRoot { get; private set; }
        public GameObject LanternPanelRoot { get; private set; }
        public GameObject MapPanelRoot { get; private set; }
        public GameObject DialoguePanelRoot { get; private set; }
        public GameObject PausePanelRoot { get; private set; }
        public GameObject EndingPanelRoot { get; private set; }
        public bool IsBuilt { get; private set; }

        public void BuildOrBind(
            GameHudController hud,
            LanternEchoMenuController lantern,
            WorldMapUIController map,
            DialogueUIController dialogue,
            PauseSettingsUIController pause,
            EndingScreenController ending)
        {
            hudController = hud;
            lanternController = lantern;
            mapController = map;
            dialogueController = dialogue;
            pauseController = pause;
            endingController = ending;

            if (IsBuilt && OverlayCanvas != null)
            {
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
            BuildLanternOverlay(canvasRect);
            BuildMapOverlay(canvasRect);
            BuildDialogueOverlay(canvasRect);
            BuildPauseOverlay(canvasRect);
            BuildEndingOverlay(canvasRect);

            IsBuilt = true;
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (mapController != null && (Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Tab)))
            {
                mapController.ToggleMap();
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
            }
        }

        private void BuildHudOverlay(RectTransform parent)
        {
            HudPanelRoot = CreatePanel(parent, "RuntimeHUD_Panel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(380f, 120f), new Color(0.05f, 0.05f, 0.07f, 0.72f), PurpleAccent);
            RectTransform rootRect = HudPanelRoot.GetComponent<RectTransform>();

            Image healthFill = CreateBar(rootRect, "HealthBar", new Vector2(14f, -14f), new Vector2(320f, 16f), CrimsonAccent);
            Image manaFill = CreateBar(rootRect, "ManaBar", new Vector2(14f, -38f), new Vector2(280f, 14f), BlueAccent);
            Image postureFill = CreateBar(rootRect, "PostureBar", new Vector2(14f, -60f), new Vector2(240f, 12f), GoldAccent);
            Text fragmentsText = CreateText(rootRect, "FragmentsText", "Fragmentos: 0", new Vector2(14f, -82f), new Vector2(340f, 26f), 16, TextAnchor.MiddleLeft);

            GameObject bossRoot = CreatePanel(parent, "RuntimeBoss_Panel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(620f, 58f), PanelBgColor, PurpleAccent);
            RectTransform bossRect = bossRoot.GetComponent<RectTransform>();
            Text bossName = CreateText(bossRect, "BossNameText", "Jefe", new Vector2(16f, -6f), new Vector2(588f, 22f), 16, TextAnchor.MiddleCenter);
            Image bossFill = CreateBar(bossRect, "BossHealthBar", new Vector2(24f, -34f), new Vector2(572f, 14f), CrimsonAccent);
            bossRoot.SetActive(false);

            hudController?.BindRuntimeViews(healthFill, manaFill, postureFill, bossFill, bossName, fragmentsText, bossRoot);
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
            DialoguePanelRoot = CreatePanel(parent, "Dialogue_Panel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(880f, 230f), PanelBgColor, PurpleAccent);
            RectTransform rect = DialoguePanelRoot.GetComponent<RectTransform>();

            Text speakerText = CreateText(rect, "SpeakerText", "El Guardián", new Vector2(24f, -14f), new Vector2(832f, 28f), 18, TextAnchor.MiddleLeft);
            Text lineText = CreateText(rect, "LineText", "", new Vector2(24f, -48f), new Vector2(832f, 108f), 16, TextAnchor.UpperLeft);

            CreateButton(rect, "Btn_Choice1", "[1] Opción 1", new Vector2(24f, -172f), new Vector2(260f, 38f), BlueAccent, () => dialogueController?.ChooseOption(0));
            CreateButton(rect, "Btn_Choice2", "[2] Opción 2", new Vector2(308f, -172f), new Vector2(260f, 38f), PurpleAccent, () => dialogueController?.ChooseOption(1));
            CreateButton(rect, "Btn_Choice3", "[3] Cerrar", new Vector2(592f, -172f), new Vector2(260f, 38f), CrimsonAccent, () =>
            {
                if (dialogueController != null && dialogueController.AvailableChoices.Count >= 3)
                    dialogueController.ChooseOption(2);
                else
                    dialogueController?.CloseDialogue();
            });

            dialogueController?.BindRuntimeViews(DialoguePanelRoot, speakerText, lineText);
        }

        private void BuildPauseOverlay(RectTransform parent)
        {
            PausePanelRoot = CreateCenteredPanel(parent, "PauseSettings_Panel", new Vector2(660f, 420f), PurpleAccent);
            RectTransform rect = PausePanelRoot.GetComponent<RectTransform>();

            CreateText(rect, "Title", "PAUSA Y ACCESIBILIDAD", new Vector2(20f, -16f), new Vector2(620f, 34f), 20, TextAnchor.MiddleCenter);
            Text bindingsSummary = CreateText(rect, "BindingsSummary", "Perfil activo", new Vector2(24f, -64f), new Vector2(612f, 140f), 16, TextAnchor.UpperLeft);

            CreateButton(rect, "Btn_KM", "Teclado+Ratón", new Vector2(24f, -230f), new Vector2(190f, 40f), BlueAccent, () => pauseController?.SetControlProfile(ControlProfile.KeyboardMouse));
            CreateButton(rect, "Btn_2H", "Solo Teclado", new Vector2(235f, -230f), new Vector2(190f, 40f), BlueAccent, () => pauseController?.SetControlProfile(ControlProfile.TwoHandedKeyboard));
            CreateButton(rect, "Btn_Pad", "Mando", new Vector2(446f, -230f), new Vector2(190f, 40f), BlueAccent, () => pauseController?.SetControlProfile(ControlProfile.Gamepad));

            CreateButton(rect, "Btn_Contrast", "Alto Contraste", new Vector2(24f, -288f), new Vector2(296f, 40f), PurpleAccent, () =>
            {
                if (pauseController != null) pauseController.SetHighContrastTelegraphs(!pauseController.Accessibility.HighContrastTelegraphs);
            });
            CreateButton(rect, "Btn_Shake", "Vibración 0% / 100%", new Vector2(340f, -288f), new Vector2(296f, 40f), PurpleAccent, () =>
            {
                if (pauseController == null) return;
                float next = pauseController.Accessibility.ScreenShakeIntensity > 0.05f ? 0f : 1f;
                pauseController.SetScreenShakeIntensity(next);
            });
            CreateButton(rect, "Btn_ClosePause", "Reanudar", new Vector2(235f, -352f), new Vector2(190f, 42f), CrimsonAccent, () => pauseController?.CloseSettings());

            pauseController?.BindRuntimeViews(PausePanelRoot, bindingsSummary);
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

            Text txt = CreateText(rt, "Label", label, Vector2.zero, size, 15, TextAnchor.MiddleCenter);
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
