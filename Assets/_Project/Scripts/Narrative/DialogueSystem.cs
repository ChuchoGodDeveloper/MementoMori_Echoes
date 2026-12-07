using System;
using System.Collections.Generic;
using MementoMori.Persistence;

namespace MementoMori.Narrative
{
    public class DialogueChoice
    {
        public string Text { get; set; } = string.Empty;
        public string NextNodeId { get; set; } = string.Empty;
        public AbilityId? RequiredAbility { get; set; }
        public string RequiredFlag { get; set; } = string.Empty;
        public string RequiredBossId { get; set; } = string.Empty;
        public string GrantFlag { get; set; } = string.Empty;

        public bool IsAvailable(ProgressionState state)
        {
            if (RequiredAbility.HasValue && (state == null || !state.HasAbility(RequiredAbility.Value)))
            {
                return false;
            }
            if (!string.IsNullOrWhiteSpace(RequiredFlag) && (state == null || !state.HasNarrativeFlag(RequiredFlag)))
            {
                return false;
            }
            if (!string.IsNullOrWhiteSpace(RequiredBossId) && (state == null || !state.IsBossDefeated(RequiredBossId)))
            {
                return false;
            }
            return true;
        }
    }

    public class DialogueNode
    {
        public string NodeId { get; set; } = string.Empty;
        public string Speaker { get; set; } = string.Empty;
        public string Line { get; set; } = string.Empty;
        public List<DialogueChoice> Choices { get; } = new List<DialogueChoice>();
    }

    public class DialogueTree
    {
        private readonly Dictionary<string, DialogueNode> nodes = new Dictionary<string, DialogueNode>(StringComparer.Ordinal);

        public string EntryNodeId { get; set; } = string.Empty;

        public void AddNode(DialogueNode node)
        {
            if (node == null || string.IsNullOrWhiteSpace(node.NodeId)) return;
            nodes[node.NodeId] = node;
            if (string.IsNullOrEmpty(EntryNodeId)) EntryNodeId = node.NodeId;
        }

        public DialogueNode GetNode(string nodeId)
        {
            if (string.IsNullOrWhiteSpace(nodeId)) return null;
            return nodes.TryGetValue(nodeId, out var node) ? node : null;
        }
    }

    /// <summary>
    /// Motor puro en C# para diálogos ramificados condicionados por ProgressionState.
    /// </summary>
    public class DialogueRunner
    {
        private DialogueTree activeTree;
        public DialogueNode CurrentNode { get; private set; }
        public bool IsActive => CurrentNode != null;

        public event Action<DialogueNode> OnNodeEntered;
        public event Action OnDialogueEnded;

        public bool StartDialogue(DialogueTree tree, ProgressionState state = null)
        {
            if (tree == null || string.IsNullOrEmpty(tree.EntryNodeId)) return false;
            DialogueNode entry = tree.GetNode(tree.EntryNodeId);
            if (entry == null) return false;

            activeTree = tree;
            CurrentNode = entry;
            OnNodeEntered?.Invoke(CurrentNode);
            return true;
        }

        public List<DialogueChoice> GetAvailableChoices(ProgressionState state)
        {
            var available = new List<DialogueChoice>();
            if (CurrentNode == null) return available;

            foreach (var choice in CurrentNode.Choices)
            {
                if (choice != null && choice.IsAvailable(state))
                {
                    available.Add(choice);
                }
            }
            return available;
        }

        public bool SelectChoice(int availableIndex, ProgressionState state)
        {
            if (CurrentNode == null || activeTree == null) return false;
            var available = GetAvailableChoices(state);
            if (availableIndex < 0 || availableIndex >= available.Count) return false;

            DialogueChoice chosen = available[availableIndex];
            if (!string.IsNullOrWhiteSpace(chosen.GrantFlag) && state != null)
            {
                state.SetNarrativeFlag(chosen.GrantFlag);
            }

            if (string.IsNullOrWhiteSpace(chosen.NextNodeId))
            {
                EndDialogue();
                return true;
            }

            DialogueNode next = activeTree.GetNode(chosen.NextNodeId);
            if (next == null)
            {
                EndDialogue();
                return true;
            }

            CurrentNode = next;
            OnNodeEntered?.Invoke(CurrentNode);
            return true;
        }

        public void EndDialogue()
        {
            if (CurrentNode == null) return;
            CurrentNode = null;
            activeTree = null;
            OnDialogueEnded?.Invoke();
        }
    }

    public static class GuardianDialogueFactory
    {
        public const string FlagGuardianTruth = "flag_guardian_truth";
        public const string FlagSeekPrimeval = "flag_seek_primeval";

        public static DialogueTree CreateGuardianTree()
        {
            var tree = new DialogueTree { EntryNodeId = "intro" };

            var intro = new DialogueNode
            {
                NodeId = "intro",
                Speaker = "El Guardián",
                Line = "Despierta, Lúmen. La Dimensión Intermedia conserva los ecos de todo lo que olvidaste."
            };
            intro.Choices.Add(new DialogueChoice
            {
                Text = "¿Qué ocurrió con mi memoria?",
                NextNodeId = "truth",
                GrantFlag = FlagGuardianTruth
            });
            intro.Choices.Add(new DialogueChoice
            {
                Text = "[Desgarro de Memoria] Percibo un Eco Primigenio oculto en las ruinas.",
                NextNodeId = "primeval_hint",
                RequiredAbility = AbilityId.MemoryRend,
                GrantFlag = FlagSeekPrimeval
            });
            intro.Choices.Add(new DialogueChoice
            {
                Text = "He vencido al Capitán del Umbral.",
                NextNodeId = "captain_ack",
                RequiredBossId = "boss_threshold_captain"
            });
            intro.Choices.Add(new DialogueChoice
            {
                Text = "Continuar mi camino.",
                NextNodeId = string.Empty
            });

            var truth = new DialogueNode
            {
                NodeId = "truth",
                Speaker = "El Guardián",
                Line = "Reúne los Fragmentos de Memoria para recordar quién eras antes de caer al Torreón."
            };
            truth.Choices.Add(new DialogueChoice { Text = "No olvidaré.", NextNodeId = string.Empty });

            var primevalHint = new DialogueNode
            {
                NodeId = "primeval_hint",
                Speaker = "El Guardián",
                Line = "Solo quien rasga el velo del recuerdo puede enfrentar a su propio Eco Primigenio."
            };
            primevalHint.Choices.Add(new DialogueChoice { Text = "Lo enfrentaré.", NextNodeId = string.Empty });

            var captainAck = new DialogueNode
            {
                NodeId = "captain_ack",
                Speaker = "El Guardián",
                Line = "El guardián del bosque ha caído. Las Cavernas del Lamento ahora se abren ante ti."
            };
            captainAck.Choices.Add(new DialogueChoice { Text = "Seguir adelante.", NextNodeId = string.Empty });

            tree.AddNode(intro);
            tree.AddNode(truth);
            tree.AddNode(primevalHint);
            tree.AddNode(captainAck);
            return tree;
        }
    }
}
