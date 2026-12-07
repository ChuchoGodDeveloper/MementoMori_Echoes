using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MementoMori.Narrative;
using MementoMori.Persistence;

namespace MementoMori.UI
{
    /// <summary>
    /// Controlador UI de diálogos ramificados sobre DialogueRunner.
    /// </summary>
    public class DialogueUIController : MonoBehaviour
    {
        [Header("Referencias UGUI Opcionales")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text speakerText;
        [SerializeField] private Text lineText;

        private readonly DialogueRunner runner = new DialogueRunner();
        private ProgressionState boundState;
        private readonly List<DialogueChoice> availableChoices = new List<DialogueChoice>();
        private bool eventsSubscribed = false;

        private Button[] choiceButtons = Array.Empty<Button>();
        private Text[] choiceLabels = Array.Empty<Text>();
        private Text continueHintText;
        private int selectedChoiceIndex = 0;
        private int revealedCharCount = 0;
        private float typewriterTimer = 0f;
        private const float BaseCharsPerSecond = 55f;

        public static bool IsAnyDialogueOpen { get; private set; }

        public bool IsOpen { get; private set; }
        public float TextSpeedMultiplier { get; set; } = 1.0f;
        public string CurrentSpeaker => runner.CurrentNode != null ? runner.CurrentNode.Speaker : string.Empty;
        public string CurrentText => runner.CurrentNode != null ? runner.CurrentNode.Line : string.Empty;
        public string DisplayedText { get; private set; } = string.Empty;
        public bool IsTyping => IsOpen && revealedCharCount < CurrentText.Length;
        public int SelectedChoiceIndex => selectedChoiceIndex;
        public IReadOnlyList<DialogueChoice> AvailableChoices => availableChoices;

        public event Action<DialogueNode> OnNodeDisplayed;
        public event Action OnDialogueClosed;

        public void BindRuntimeViews(GameObject root, Text speaker, Text line)
        {
            if (root != null) panelRoot = root;
            if (speaker != null) speakerText = speaker;
            if (line != null) lineText = line;
            if (panelRoot != null) panelRoot.SetActive(IsOpen);
            RefreshViews();
        }

        public void BindChoiceViews(Button[] buttons, Text[] labels, Text continueHint)
        {
            choiceButtons = buttons ?? Array.Empty<Button>();
            choiceLabels = labels ?? Array.Empty<Text>();
            continueHintText = continueHint;
            RefreshViews();
        }

        private void Awake()
        {
            EnsureSubscribed();
        }

        private void Update()
        {
            if (!Application.isPlaying || !IsOpen || !IsTyping) return;

            typewriterTimer += Time.unscaledDeltaTime * BaseCharsPerSecond * Mathf.Max(0.25f, TextSpeedMultiplier);
            int targetCount = Mathf.Min(CurrentText.Length, Mathf.FloorToInt(typewriterTimer));
            if (targetCount > revealedCharCount)
            {
                revealedCharCount = targetCount;
                DisplayedText = CurrentText.Substring(0, revealedCharCount);
                if (lineText != null) lineText.text = DisplayedText;
            }
        }

        private void OnDestroy()
        {
            if (IsOpen) IsAnyDialogueOpen = false;
            if (eventsSubscribed)
            {
                runner.OnNodeEntered -= HandleNodeEntered;
                runner.OnDialogueEnded -= HandleDialogueEnded;
                eventsSubscribed = false;
            }
        }

        private void EnsureSubscribed()
        {
            if (eventsSubscribed) return;
            runner.OnNodeEntered += HandleNodeEntered;
            runner.OnDialogueEnded += HandleDialogueEnded;
            eventsSubscribed = true;
        }

        public bool StartDialogue(DialogueTree tree, ProgressionState state = null)
        {
            EnsureSubscribed();
            boundState = state ?? (GameSaveManager.Instance != null ? GameSaveManager.Instance.State : null);
            bool started = runner.StartDialogue(tree, boundState);
            if (!started)
            {
                IsOpen = false;
                RefreshViews();
                return false;
            }
            return true;
        }

        public bool ChooseOption(int index)
        {
            if (!IsOpen) return false;
            return runner.SelectChoice(index, boundState);
        }

        public void RevealAll()
        {
            if (!IsOpen) return;
            revealedCharCount = CurrentText.Length;
            DisplayedText = CurrentText;
            if (lineText != null) lineText.text = DisplayedText;
        }

        public void MoveSelection(int delta)
        {
            if (!IsOpen || availableChoices.Count == 0) return;
            selectedChoiceIndex = (selectedChoiceIndex + delta + availableChoices.Count) % availableChoices.Count;
            RefreshChoiceViews();
        }

        public bool ConfirmSelection()
        {
            if (!IsOpen) return false;
            if (IsTyping)
            {
                RevealAll();
                return true;
            }
            if (availableChoices.Count > 0)
            {
                int idx = Mathf.Clamp(selectedChoiceIndex, 0, availableChoices.Count - 1);
                return ChooseOption(idx);
            }
            CloseDialogue();
            return true;
        }

        public bool AdvanceOrClose()
        {
            if (!IsOpen) return false;
            if (IsTyping)
            {
                RevealAll();
                return true;
            }
            if (availableChoices.Count == 0)
            {
                CloseDialogue();
                return true;
            }
            return false;
        }

        public void CloseDialogue()
        {
            runner.EndDialogue();
        }

        private void HandleNodeEntered(DialogueNode node)
        {
            IsOpen = true;
            IsAnyDialogueOpen = true;
            availableChoices.Clear();
            availableChoices.AddRange(runner.GetAvailableChoices(boundState));
            selectedChoiceIndex = 0;
            typewriterTimer = 0f;
            if (Application.isPlaying)
            {
                revealedCharCount = 0;
                DisplayedText = string.Empty;
            }
            else
            {
                revealedCharCount = CurrentText.Length;
                DisplayedText = CurrentText;
            }
            RefreshViews();
            OnNodeDisplayed?.Invoke(node);
        }

        private void HandleDialogueEnded()
        {
            IsOpen = false;
            IsAnyDialogueOpen = false;
            availableChoices.Clear();
            selectedChoiceIndex = 0;
            revealedCharCount = 0;
            DisplayedText = string.Empty;
            RefreshViews();
            OnDialogueClosed?.Invoke();
        }

        private void RefreshViews()
        {
            if (panelRoot != null) panelRoot.SetActive(IsOpen);
            if (speakerText != null) speakerText.text = CurrentSpeaker;
            if (lineText != null) lineText.text = DisplayedText;
            RefreshChoiceViews();
        }

        private void RefreshChoiceViews()
        {
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                Button btn = choiceButtons[i];
                if (btn == null) continue;
                bool hasChoice = IsOpen && i < availableChoices.Count;
                btn.gameObject.SetActive(hasChoice);
                if (hasChoice && i < choiceLabels.Length && choiceLabels[i] != null)
                {
                    string prefix = i == selectedChoiceIndex ? "> " : string.Empty;
                    choiceLabels[i].text = $"{prefix}[{i + 1}] {availableChoices[i].Text}";
                    choiceLabels[i].color = i == selectedChoiceIndex
                        ? new Color(1f, 0.92f, 0.55f, 1f)
                        : new Color(0.94f, 0.95f, 0.98f, 1f);
                }
            }

            if (continueHintText != null)
            {
                bool showContinue = IsOpen && availableChoices.Count == 0;
                continueHintText.gameObject.SetActive(showContinue);
                if (showContinue)
                {
                    continueHintText.text = "Presiona [F] para continuar";
                }
            }
        }
    }
}
