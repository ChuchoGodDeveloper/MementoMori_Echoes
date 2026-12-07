using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MementoMori.Core;
using MementoMori.Narrative;
using MementoMori.Persistence;
using MementoMori.World;

namespace MementoMori.UI
{
    /// <summary>
    /// Controlador de la pantalla de resolución de los 3 finales posibles.
    /// </summary>
    public class EndingScreenController : MonoBehaviour
    {
        [Header("Referencias UGUI Opcionales")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text epilogueText;
        [SerializeField] private Text statsSummaryText;

        public bool IsOpen { get; private set; }
        public EndingResolutionResult ResolvedEnding { get; private set; }
        public int FragmentsCollected { get; private set; }
        public int DefeatedBossesCount { get; private set; }
        public float DiscoveryPercentage { get; private set; }

        public event Action<EndingResolutionResult> OnEndingShown;
        public event Action OnContinueExploringRequested;
        public event Action OnReturnToMainMenuRequested;

        public void BindRuntimeViews(GameObject root, Text title, Text epilogue, Text statsSummary)
        {
            if (root != null) panelRoot = root;
            if (title != null) titleText = title;
            if (epilogue != null) epilogueText = epilogue;
            if (statsSummary != null) statsSummaryText = statsSummary;
            if (panelRoot != null) panelRoot.SetActive(IsOpen);
            RefreshViews();
        }

        public bool ShowEnding(ProgressionState state, WorldMapRegistry registry = null)
        {
            ProgressionState targetState = state ?? (GameSaveManager.Instance != null ? GameSaveManager.Instance.State : null);
            if (targetState == null)
            {
                IsOpen = false;
                RefreshViews();
                return false;
            }

            EndingResolutionResult result = EndingResolver.Resolve(targetState);
            ResolvedEnding = result;
            FragmentsCollected = targetState.MemoryFragmentsCount;
            DefeatedBossesCount = targetState.DefeatedBossIds.Count;
            WorldMapRegistry mapReg = registry ?? WorldMapRegistry.CreateDefault();
            DiscoveryPercentage = mapReg.GetDiscoveryProgress(targetState) * 100f;

            if (!result.IsUnlocked)
            {
                IsOpen = false;
                RefreshViews();
                return false;
            }

            EndingResolver.TryResolveAndRecord(targetState, out _);
            IsOpen = true;
            RefreshViews();
            OnEndingShown?.Invoke(result);
            return true;
        }

        public void ContinueExploringAfterEnding()
        {
            IsOpen = false;
            RefreshViews();
            OnContinueExploringRequested?.Invoke();
        }

        public void ReturnToMainMenu(string mainMenuScene = "MainMenu")
        {
            IsOpen = false;
            RefreshViews();
            OnReturnToMainMenuRequested?.Invoke();
            if (Application.isPlaying && !string.IsNullOrWhiteSpace(mainMenuScene))
            {
                if (GameManager.Instance != null) GameManager.Instance.LoadSceneClean(mainMenuScene);
                else SceneManager.LoadScene(mainMenuScene);
            }
        }

        private void RefreshViews()
        {
            if (panelRoot != null) panelRoot.SetActive(IsOpen);
            if (titleText != null) titleText.text = ResolvedEnding.Title ?? string.Empty;
            if (epilogueText != null) epilogueText.text = ResolvedEnding.Epilogue ?? string.Empty;
            if (statsSummaryText != null)
            {
                statsSummaryText.text = $"Fragmentos: {FragmentsCollected} | Jefes: {DefeatedBossesCount} | Mapa: {DiscoveryPercentage:0}%";
            }
        }
    }
}
