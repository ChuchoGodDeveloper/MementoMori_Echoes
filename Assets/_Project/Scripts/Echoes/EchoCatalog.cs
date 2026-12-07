using System;
using System.Collections.Generic;

namespace MementoMori.Echoes
{
    /// <summary>
    /// Catálogo central de los 8 Ecos predefinidos del juego.
    /// </summary>
    public static class EchoCatalog
    {
        public const string BleedingCrystalId = "echo_bleeding_crystal";
        public const string EternalVeilId = "echo_eternal_veil";
        public const string ResonantEdgeId = "echo_resonant_edge";
        public const string LethalRiposteId = "echo_lethal_riposte";
        public const string GoldenBalmId = "echo_golden_balm";
        public const string PhantomStepId = "echo_phantom_step";
        public const string SoulHammerId = "echo_soul_hammer";
        public const string PiercingBeamId = "echo_piercing_beam";

        private static List<EchoSO> cachedAll;
        private static Dictionary<string, EchoSO> cachedById;

        public static IReadOnlyList<EchoSO> All
        {
            get
            {
                EnsureInitialized();
                return cachedAll;
            }
        }

        public static EchoSO GetById(string echoId)
        {
            if (string.IsNullOrWhiteSpace(echoId)) return null;
            EnsureInitialized();
            return cachedById.TryGetValue(echoId, out EchoSO so) ? so : null;
        }

        public static bool Contains(string echoId) => GetById(echoId) != null;

        private static void EnsureInitialized()
        {
            if (cachedAll != null && cachedAll.Count > 0 && cachedAll[0] != null && cachedById != null) return;

            cachedAll = new List<EchoSO>
            {
                EchoSO.CreateRuntime(BleedingCrystalId, "Eco del Cristal Sangrante", EchoCategory.Defense, EchoEffectType.MaxHealthBonus, 20f, 1, "+20 Salud máxima."),
                EchoSO.CreateRuntime(EternalVeilId, "Eco del Velo Eterno", EchoCategory.Soul, EchoEffectType.MaxManaBonus, 25f, 1, "+25 Maná máximo."),
                EchoSO.CreateRuntime(ResonantEdgeId, "Eco del Filo Resonante", EchoCategory.Soul, EchoEffectType.ScytheManaGainBonus, 5f, 1, "+5 Maná extra al golpear con guadaña."),
                EchoSO.CreateRuntime(LethalRiposteId, "Eco del Riposte Letal", EchoCategory.Offense, EchoEffectType.ParryRiposteMultiplierBonus, 0.35f, 1, "+0.35x daño adicional en Riposte tras Parry."),
                EchoSO.CreateRuntime(GoldenBalmId, "Eco del Bálsamo Áureo", EchoCategory.Defense, EchoEffectType.TacticalHealSpeedAndAmount, 10f, 1, "-0.15s canalización y +10 Curación Táctica."),
                EchoSO.CreateRuntime(PhantomStepId, "Eco del Paso Fantasma", EchoCategory.Utility, EchoEffectType.DashCooldownReduction, 0.25f, 1, "-25% enfriamiento de Dash."),
                EchoSO.CreateRuntime(SoulHammerId, "Eco del Martillo de Alma", EchoCategory.Offense, EchoEffectType.PostureDamageBonus, 0.30f, 1, "+30% daño de postura infligido."),
                EchoSO.CreateRuntime(PiercingBeamId, "Eco del Haz Perforante", EchoCategory.Offense, EchoEffectType.PiercingLightOrb, 0.20f, 1, "Orbe de Luz perfora enemigos y gana +20% daño.")
            };

            cachedById = new Dictionary<string, EchoSO>(StringComparer.Ordinal);
            foreach (EchoSO echo in cachedAll)
            {
                cachedById[echo.echoId] = echo;
            }
        }
    }
}
