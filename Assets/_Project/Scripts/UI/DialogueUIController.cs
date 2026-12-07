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

        public bool IsOpen { get; private set; }
        public float TextSpeedMultiplier { get; set; } = 1.0f;
        public string CurrentSpeaker => runner.CurrentNode != null ? runner.CurrentNode.Speaker : string.Empty;
        public string CurrentText => runner.CurrentNode != null ? runner.CurrentNode.Line : string.Empty;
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

        private void Awake()
        {
            EnsureSubscribed();
        }

        private void OnDestroy()
        {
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

        public void CloseDialogue()
        {
            runner.EndDialogue();
        }

        private void HandleNodeEntered(DialogueNode node)
        {
            IsOpen = true;
            availableChoices.Clear();
            availableChoices.AddRange(runner.GetAvailableChoices(boundState));
            RefreshViews();
            OnNodeDisplayed?.Invoke(node);
        }

        private void HandleDialogueEnded()
        {
            IsOpen = false;
            availableChoices.Clear();
            RefreshViews();
            OnDialogueClosed?.Invoke();
        }

        private void RefreshViews()
        {
            if (panelRoot != null) panelRoot.SetActive(IsOpen);
            if (speakerText != null) speakerText.text = CurrentSpeaker;
            if (lineText != null) lineText.text = CurrentText;
        }
    }
}
