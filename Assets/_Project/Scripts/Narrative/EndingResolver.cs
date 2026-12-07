using MementoMori.Persistence;

namespace MementoMori.Narrative
{
    public enum EndingId
    {
        Ending1_CycleOfOblivion = 0,
        Ending2_DawnOfMemory = 1,
        Ending3_EchoTranscended = 2
    }

    public struct EndingResolutionResult
    {
        public EndingId Ending;
        public string Title;
        public string Epilogue;
        public bool IsUnlocked;
    }

    /// <summary>
    /// Evaluador determinista de los 3 finales posibles de Memento Mori.
    /// </summary>
    public static class EndingResolver
    {
        public const string GreaterShadowBossId = "boss_greater_shadow";
        public const string PrimevalEchoBossId = "boss_primeval_echo";

        public static EndingResolutionResult Resolve(ProgressionState state)
        {
            if (state == null || !state.IsBossDefeated(GreaterShadowBossId))
            {
                return new EndingResolutionResult
                {
                    Ending = EndingId.Ending1_CycleOfOblivion,
                    Title = "Final Pendiente",
                    Epilogue = "La Sombra Mayor aún aguarda en la cima del Torreón del Juicio.",
                    IsUnlocked = false
                };
            }

            // Final 3 (Secreto): Derrotar a La Sombra Mayor + El Eco Primigenio + poseer MemoryRend
            if (state.IsBossDefeated(PrimevalEchoBossId) && state.HasAbility(AbilityId.MemoryRend))
            {
                return new EndingResolutionResult
                {
                    Ending = EndingId.Ending3_EchoTranscended,
                    Title = "Final III: El Eco Trascendido",
                    Epilogue = "Al rasgar el Eco Primigenio, Lúmen unifica luz y sombra, trascendiendo el purgatorio.",
                    IsUnlocked = true
                };
            }

            // Final 2 (Redención): Derrotar a La Sombra Mayor + >= 3 Fragmentos + Verdad del Guardián
            bool hasTruth = state.HasNarrativeFlag(GuardianDialogueFactory.FlagGuardianTruth)
                || state.HasNarrativeFlag("ending_redemption_clue");
            if (state.MemoryFragmentsCount >= 3 && hasTruth)
            {
                return new EndingResolutionResult
                {
                    Ending = EndingId.Ending2_DawnOfMemory,
                    Title = "Final II: El Alba de la Memoria",
                    Epilogue = "Con sus recuerdos restaurados, Lúmen disipa la niebla de la Dimensión Intermedia.",
                    IsUnlocked = true
                };
            }

            // Final 1 (Por defecto): El ciclo continúa
            return new EndingResolutionResult
            {
                Ending = EndingId.Ending1_CycleOfOblivion,
                Title = "Final I: El Ciclo del Olvido",
                Epilogue = "La Sombra Mayor cae, pero sin sus recuerdos intactos Lúmen queda atado al umbral.",
                IsUnlocked = true
            };
        }

        public static bool TryResolveAndRecord(ProgressionState state, out EndingResolutionResult result)
        {
            result = Resolve(state);
            if (!result.IsUnlocked || state == null) return false;

            state.SetNarrativeFlag($"ending_resolved_{result.Ending}");
            return true;
        }
    }
}
