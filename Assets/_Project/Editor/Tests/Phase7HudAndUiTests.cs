using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using MementoMori.Combat;
using MementoMori.Echoes;
using MementoMori.Enemies;
using MementoMori.Environment;
using MementoMori.Narrative;
using MementoMori.Persistence;
using MementoMori.Player;
using MementoMori.UI;
using MementoMori.World;

namespace MementoMori.Testing
{
    [TestFixture]
    public class Phase7HudAndUiTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();
        private GameObject saveMgrObj;
        private GameSaveManager saveMgr;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(PlayerInputReader.ProfilePrefsKey);
            PlayerPrefs.DeleteKey(AccessibilitySettings.ScreenShakeKey);
            PlayerPrefs.DeleteKey(AccessibilitySettings.HighContrastKey);
            PlayerPrefs.DeleteKey(AccessibilitySettings.TextSpeedKey);

            saveMgrObj = Track(new GameObject("TestSaveManager_P7"));
            saveMgr = saveMgrObj.AddComponent<GameSaveManager>();
            saveMgr.Initialize(new InMemorySaveStorage(), "slot_0");
            saveMgr.State.ResetToDefault();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = spawned.Count - 1; i >= 0; i--)
            {
                if (spawned[i] != null) UnityEngine.Object.DestroyImmediate(spawned[i]);
            }
            spawned.Clear();
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        private static void InvokeAwake(object target)
        {
            var m = target.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            m?.Invoke(target, null);
        }

        // =====================================================================
        // 1. GameHudController (12 tests)
        // =====================================================================

        [Test]
        public void GameHud_SyncsHealthManaPostureAndAbilitySnapshots()
        {
            var pGo = Track(new GameObject("PlayerHUD"));
            pGo.AddComponent<BoxCollider2D>();
            pGo.AddComponent<Rigidbody2D>();
            var stats = pGo.AddComponent<PlayerStats>();
            var posture = pGo.AddComponent<PostureSystem>();
            stats.InitializeFullStats();

            var hud = Track(new GameObject("HUD")).AddComponent<GameHudController>();
            hud.Bind(stats, saveMgr.State);

            Assert.AreEqual(1f, hud.Snapshot.HealthNormalized, 0.001f);
            Assert.AreEqual(1f, hud.Snapshot.ManaNormalized, 0.001f);
            Assert.IsTrue(hud.Snapshot.CanTacticalHealIndicator);
            Assert.IsFalse(hud.Snapshot.HasDash);

            stats.TakeDamage(50f, Vector2.right);
            Assert.AreEqual(0.5f, hud.Snapshot.HealthNormalized, 0.001f);

            stats.TryConsumeMana(70f);
            Assert.AreEqual(0.3f, hud.Snapshot.ManaNormalized, 0.001f);
            Assert.IsFalse(hud.Snapshot.CanTacticalHealIndicator);

            posture.AddPostureDamage(100f);
            Assert.AreEqual(1f, hud.Snapshot.PostureNormalized, 0.001f);
            Assert.IsTrue(hud.Snapshot.IsStaggered);

            saveMgr.State.UnlockAbility(AbilityId.Dash);
            saveMgr.State.UnlockAbility(AbilityId.MemoryRend);
            saveMgr.State.CollectFragment("frag_hud");
            Assert.IsTrue(hud.Snapshot.HasDash);
            Assert.IsTrue(hud.Snapshot.HasMemoryRend);
            Assert.AreEqual(1, hud.Snapshot.MemoryFragmentsCount);
            Assert.IsFalse(hud.Snapshot.CanMemoryRendIndicator); // mana = 30 < 35
        }

        [Test]
        public void GameHud_BossBindingTracksHealthPhasesAndUnbind()
        {
            var hud = Track(new GameObject("HUD_Boss")).AddComponent<GameHudController>();
            var bossGo = Track(new GameObject("CaptainHUD"));
            bossGo.AddComponent<BoxCollider2D>();
            bossGo.AddComponent<Rigidbody2D>();
            var boss = bossGo.AddComponent<ThresholdCaptainBoss>();
            InvokeAwake(boss);

            hud.BindBoss(boss);
            Assert.IsTrue(hud.Snapshot.HasActiveBoss);
            Assert.AreEqual("El Capitán del Umbral", hud.Snapshot.BossName);
            Assert.AreEqual(BossPhase.Phase1, hud.Snapshot.BossPhase);
            Assert.AreEqual(1f, hud.Snapshot.BossHealthNormalized, 0.001f);

            boss.TakeHit(DamageContext.FromBasicHit(120f, Vector2.right));
            Assert.AreEqual(BossPhase.Phase2, hud.Snapshot.BossPhase);
            Assert.Less(hud.Snapshot.BossHealthNormalized, 0.5f);

            hud.UnbindBoss();
            Assert.IsFalse(hud.Snapshot.HasActiveBoss);
        }

        [Test]
        public void GameHud_InstantiatedWithoutUguiRefs_DoesNotThrow()
        {
            var hud = Track(new GameObject("HUD_NullSafe")).AddComponent<GameHudController>();
            Assert.DoesNotThrow(() => hud.RefreshSnapshot());
        }

        [TestCase(0f, false, false)]
        [TestCase(34f, false, false)]
        [TestCase(35f, false, true)]
        [TestCase(39f, false, true)]
        [TestCase(40f, true, true)]
        [TestCase(100f, true, true)]
        public void GameHud_ManaThresholds_UpdateHealAndMemoryRendIndicators(float manaRemaining, bool canHeal, bool canRend)
        {
            var pGo = Track(new GameObject("PlayerThresh"));
            pGo.AddComponent<BoxCollider2D>();
            pGo.AddComponent<Rigidbody2D>();
            var stats = pGo.AddComponent<PlayerStats>();
            stats.InitializeFullStats();
            saveMgr.State.UnlockAbility(AbilityId.MemoryRend);

            float toSpend = 100f - manaRemaining;
            if (toSpend > 0f) Assert.IsTrue(stats.TryConsumeMana(toSpend));

            var hud = Track(new GameObject("HUD_Thresh")).AddComponent<GameHudController>();
            hud.Bind(stats, saveMgr.State);

            Assert.AreEqual(canHeal, hud.Snapshot.CanTacticalHealIndicator);
            Assert.AreEqual(canRend, hud.Snapshot.CanMemoryRendIndicator);
        }

        [Test]
        public void GameHud_LegacyBossBinding_AndUguiFieldsUpdateCleanly()
        {
            var hudGo = Track(new GameObject("HUD_UGUI"));
            var hud = hudGo.AddComponent<GameHudController>();

            var bossGo = Track(new GameObject("LegacyBoss"));
            bossGo.AddComponent<BoxCollider2D>();
            bossGo.AddComponent<Rigidbody2D>();
            var boss = bossGo.AddComponent<GreaterShadowBoss>();
            boss.EnsureBossInitialized();

            bool snapshotEvent = false;
            hud.OnSnapshotUpdated += _ => snapshotEvent = true;
            hud.BindLegacyBoss(boss);

            Assert.IsTrue(snapshotEvent);
            Assert.IsTrue(hud.Snapshot.HasActiveBoss);
            Assert.AreEqual("La Sombra Mayor", hud.Snapshot.BossName);
            Assert.AreEqual(1f, hud.Snapshot.BossHealthNormalized, 0.001f);
        }

        // =====================================================================
        // 2. LanternEchoMenuController (12 tests)
        // =====================================================================

        [Test]
        public void LanternMenu_OpensClosesAndListsAll8CatalogEchoes()
        {
            var lanternGo = Track(new GameObject("LanternUI"));
            lanternGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var lantern = lanternGo.AddComponent<BlueLantern>();

            var menu = Track(new GameObject("EchoMenu")).AddComponent<LanternEchoMenuController>();
            menu.BindLantern(lantern, saveMgr.State);

            Assert.IsFalse(menu.IsOpen);
            Assert.AreEqual(8, menu.Entries.Count);
            Assert.AreEqual(0, menu.OccupiedSlots);
            Assert.AreEqual(3, menu.MaxSlots);

            lantern.SetPlayerInRangeForTesting(true);
            lantern.OpenLanternMenu();
            Assert.IsTrue(menu.IsOpen);

            menu.CloseMenu();
            Assert.IsFalse(menu.IsOpen);
        }

        [Test]
        public void LanternMenu_EquipsUnequipsHandlesFullSlotsAndExpands()
        {
            var lanternGo = Track(new GameObject("LanternActions"));
            lanternGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var lantern = lanternGo.AddComponent<BlueLantern>();
            lantern.SetPlayerInRangeForTesting(true);
            lantern.OpenLanternMenu();

            var menu = Track(new GameObject("EchoMenuActions")).AddComponent<LanternEchoMenuController>();
            menu.BindLantern(lantern, saveMgr.State);

            // Bloqueado
            Assert.IsFalse(menu.SelectEquipEcho(EchoCatalog.BleedingCrystalId));
            Assert.AreEqual("Eco no desbloqueado.", menu.StatusMessage);

            // Desbloquear 4 y equipar 3
            saveMgr.State.UnlockEcho(EchoCatalog.BleedingCrystalId);
            saveMgr.State.UnlockEcho(EchoCatalog.EternalVeilId);
            saveMgr.State.UnlockEcho(EchoCatalog.PhantomStepId);
            saveMgr.State.UnlockEcho(EchoCatalog.SoulHammerId);

            Assert.IsTrue(menu.SelectEquipEcho(EchoCatalog.BleedingCrystalId));
            Assert.IsTrue(menu.SelectEquipEcho(EchoCatalog.EternalVeilId));
            Assert.IsTrue(menu.SelectEquipEcho(EchoCatalog.PhantomStepId));
            Assert.AreEqual(3, menu.OccupiedSlots);
            Assert.IsTrue(menu.ModifiersSummary.Contains("+20 Salud"));

            // 4to rechazado por ranuras llenas
            Assert.IsFalse(menu.SelectEquipEcho(EchoCatalog.SoulHammerId));
            Assert.AreEqual("Ranuras llenas.", menu.StatusMessage);

            // Expandir ranura con 3 fragmentos
            Assert.IsFalse(menu.SelectExpandSlot(3));
            Assert.AreEqual("Fragmentos insuficientes.", menu.StatusMessage);

            saveMgr.State.CollectFragment("f1");
            saveMgr.State.CollectFragment("f2");
            saveMgr.State.CollectFragment("f3");
            Assert.IsTrue(menu.SelectExpandSlot(3));
            Assert.AreEqual(4, menu.MaxSlots);
            Assert.AreEqual("Ranura expandida.", menu.StatusMessage);

            // Desequipar
            Assert.IsTrue(menu.SelectUnequipEcho(EchoCatalog.BleedingCrystalId));
            Assert.AreEqual(2, menu.OccupiedSlots);
        }

        [TestCase(EchoCatalog.BleedingCrystalId, "+20 Salud")]
        [TestCase(EchoCatalog.EternalVeilId, "+25 Maná")]
        [TestCase(EchoCatalog.ResonantEdgeId, "+5 Maná/golpe")]
        [TestCase(EchoCatalog.LethalRiposteId, "+0.35x Riposte")]
        [TestCase(EchoCatalog.GoldenBalmId, "+10 Curación")]
        [TestCase(EchoCatalog.PhantomStepId, "Dash CD x0.75")]
        [TestCase(EchoCatalog.SoulHammerId, "Postura x1.30")]
        [TestCase(EchoCatalog.PiercingBeamId, "Orbe perforante")]
        public void LanternMenu_FormatModifiersSummary_FormatsEachEchoEffect(string echoId, string expectedToken)
        {
            var mods = EchoLoadoutController.CalculateModifiers(new[] { echoId });
            string summary = LanternEchoMenuController.FormatModifiersSummary(mods);
            Assert.IsTrue(summary.Contains(expectedToken), $"Resumen '{summary}' no contiene '{expectedToken}'");
        }

        [Test]
        public void LanternMenu_EntryStatusTransitions_LockedToUnlockedToEquipped()
        {
            var lanternGo = Track(new GameObject("LanternStatus"));
            lanternGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var lantern = lanternGo.AddComponent<BlueLantern>();
            lantern.SetPlayerInRangeForTesting(true);
            lantern.OpenLanternMenu();

            var menu = Track(new GameObject("EchoMenuStatus")).AddComponent<LanternEchoMenuController>();
            int refreshes = 0;
            menu.OnMenuRefreshed += _ => refreshes++;
            menu.BindLantern(lantern, saveMgr.State);

            Assert.AreEqual(EchoEntryStatus.Locked, FindEntry(menu, EchoCatalog.BleedingCrystalId).Status);

            saveMgr.State.UnlockEcho(EchoCatalog.BleedingCrystalId);
            Assert.AreEqual(EchoEntryStatus.UnlockedUnequipped, FindEntry(menu, EchoCatalog.BleedingCrystalId).Status);

            menu.SelectEquipEcho(EchoCatalog.BleedingCrystalId);
            Assert.AreEqual(EchoEntryStatus.Equipped, FindEntry(menu, EchoCatalog.BleedingCrystalId).Status);

            menu.SelectUnequipEcho(EchoCatalog.BleedingCrystalId);
            Assert.AreEqual(EchoEntryStatus.UnlockedUnequipped, FindEntry(menu, EchoCatalog.BleedingCrystalId).Status);
            Assert.GreaterOrEqual(refreshes, 3);
        }

        private static EchoMenuEntryViewModel FindEntry(LanternEchoMenuController menu, string echoId)
        {
            foreach (var e in menu.Entries)
            {
                if (e.EchoId == echoId) return e;
            }
            Assert.Fail($"No se encontró entrada {echoId}");
            return null;
        }

        // =====================================================================
        // 3. WorldMapUIController (10 tests)
        // =====================================================================

        [Test]
        public void WorldMapUI_FiltersByBiomeAndTracksDiscoveryPercentage()
        {
            var mapGo = Track(new GameObject("WorldMapUI"));
            var map = mapGo.AddComponent<WorldMapUIController>();
            var reg = WorldMapRegistry.CreateDefault();
            map.Initialize(reg, saveMgr.State);

            Assert.IsFalse(map.IsOpen);
            map.ToggleMap();
            Assert.IsTrue(map.IsOpen);
            Assert.AreEqual(6, map.VisibleRooms.Count);
            Assert.AreEqual(0f, map.DiscoveryPercentage, 0.01f);

            map.SetBiomeFilter(BiomeFilter.CavernasDelLamento);
            Assert.AreEqual(2, map.VisibleRooms.Count);

            map.SetBiomeFilter(BiomeFilter.All);
            saveMgr.State.MarkRoomVisited("room_bosque_depths");
            saveMgr.State.MarkBossDefeated("boss_threshold_captain");
            map.Refresh();

            Assert.AreEqual(100f / 6f, map.DiscoveryPercentage, 0.1f);
            bool foundCleared = false;
            foreach (var r in map.VisibleRooms)
            {
                if (r.RoomId == "room_bosque_depths" && r.State == RoomDiscoveryState.Cleared) foundCleared = true;
            }
            Assert.IsTrue(foundCleared);
            map.CloseMap();
            Assert.IsFalse(map.IsOpen);
        }

        [TestCase(BiomeFilter.All)]
        [TestCase(BiomeFilter.BosqueDelOlvido)]
        [TestCase(BiomeFilter.CavernasDelLamento)]
        [TestCase(BiomeFilter.TorreonDelJuicio)]
        public void WorldMapUI_AllBiomeFiltersWorkAndFireRefreshEvent(BiomeFilter filter)
        {
            var map = Track(new GameObject("MapFilter_" + filter)).AddComponent<WorldMapUIController>();
            map.Initialize(WorldMapRegistry.CreateDefault(), saveMgr.State);
            bool refreshed = false;
            map.OnMapRefreshed += _ => refreshed = true;

            map.SetBiomeFilter(filter);
            Assert.IsTrue(refreshed);
            Assert.AreEqual(filter, map.ActiveFilter);
            Assert.GreaterOrEqual(map.VisibleRooms.Count, 2);
        }

        [TestCase("BosqueDelOlvido_Tutorial", BiomeFilter.BosqueDelOlvido)]
        [TestCase("CavernasDelLamento", BiomeFilter.CavernasDelLamento)]
        [TestCase("TorreonDelJuicio", BiomeFilter.TorreonDelJuicio)]
        [TestCase("Unknown", BiomeFilter.All)]
        public void WorldMapUI_ResolveBiome_MapsSceneNamesCorrectly(string scene, BiomeFilter expected)
        {
            Assert.AreEqual(expected, WorldMapUIController.ResolveBiome(scene));
        }

        // =====================================================================
        // 4. DialogueUIController (8 tests)
        // =====================================================================

        [Test]
        public void DialogueUI_StartsFiltersChoicesGrantsFlagsAndCloses()
        {
            var dlgGo = Track(new GameObject("DialogueUI"));
            var dlg = dlgGo.AddComponent<DialogueUIController>();
            InvokeAwake(dlg);

            bool closedFired = false;
            dlg.OnDialogueClosed += () => closedFired = true;

            DialogueTree tree = GuardianDialogueFactory.CreateGuardianTree();
            Assert.IsTrue(dlg.StartDialogue(tree, saveMgr.State));
            Assert.IsTrue(dlg.IsOpen);
            Assert.AreEqual("El Guardián", dlg.CurrentSpeaker);
            Assert.AreEqual(2, dlg.AvailableChoices.Count);

            // Elegir "¿Qué ocurrió con mi memoria?" -> otorga flag y pasa a nodo truth
            Assert.IsTrue(dlg.ChooseOption(0));
            Assert.IsTrue(saveMgr.State.HasNarrativeFlag(GuardianDialogueFactory.FlagGuardianTruth));
            Assert.AreEqual(1, dlg.AvailableChoices.Count);

            // Elegir opción terminal -> cierra diálogo
            Assert.IsTrue(dlg.ChooseOption(0));
            Assert.IsFalse(dlg.IsOpen);
            Assert.IsTrue(closedFired);
        }

        [Test]
        public void DialogueUI_InvalidTreeReturnsFalseSafely()
        {
            var dlg = Track(new GameObject("DlgNull")).AddComponent<DialogueUIController>();
            InvokeAwake(dlg);
            Assert.IsFalse(dlg.StartDialogue(null, saveMgr.State));
            Assert.IsFalse(dlg.IsOpen);
            Assert.IsFalse(dlg.ChooseOption(0));
        }

        [Test]
        public void DialogueUI_CloseDialogue_FiresEventAndClearsChoices()
        {
            var dlg = Track(new GameObject("DlgClose")).AddComponent<DialogueUIController>();
            InvokeAwake(dlg);
            bool nodeDisplayed = false;
            bool closed = false;
            dlg.OnNodeDisplayed += _ => nodeDisplayed = true;
            dlg.OnDialogueClosed += () => closed = true;

            dlg.StartDialogue(GuardianDialogueFactory.CreateGuardianTree(), saveMgr.State);
            Assert.IsTrue(nodeDisplayed);
            dlg.CloseDialogue();
            Assert.IsTrue(closed);
            Assert.IsFalse(dlg.IsOpen);
            Assert.AreEqual(0, dlg.AvailableChoices.Count);
        }

        // =====================================================================
        // 5. PauseSettingsUIController & AccessibilitySettings (10 tests)
        // =====================================================================

        [TestCase(ControlProfile.KeyboardMouse)]
        [TestCase(ControlProfile.TwoHandedKeyboard)]
        [TestCase(ControlProfile.Gamepad)]
        public void PauseSettings_SwitchesControlProfileAndGeneratesSummary(ControlProfile profile)
        {
            var reader = Track(new GameObject("Reader")).AddComponent<PlayerInputReader>();
            var settings = Track(new GameObject("PauseSettings")).AddComponent<PauseSettingsUIController>();
            InvokeAwake(settings);
            settings.BindInputReader(reader);

            settings.OpenSettings();
            Assert.IsTrue(settings.IsOpen);

            settings.SetControlProfile(profile);
            Assert.AreEqual(profile, settings.ActiveProfile);
            Assert.AreEqual(profile, reader.ActiveProfile);
            Assert.IsFalse(string.IsNullOrWhiteSpace(PauseSettingsUIController.GetControlBindingsSummary(profile)));

            settings.CloseSettings();
            Assert.IsFalse(settings.IsOpen);
        }

        [TestCase(-1f, 0f)]
        [TestCase(0.75f, 0.75f)]
        [TestCase(5f, 1.5f)]
        public void Accessibility_ScreenShakeClampsAndPersists(float input, float expected)
        {
            var settings = Track(new GameObject("AccShake")).AddComponent<PauseSettingsUIController>();
            InvokeAwake(settings);
            settings.SetScreenShakeIntensity(input);
            Assert.AreEqual(expected, settings.Accessibility.ScreenShakeIntensity, 0.001f);

            var reloaded = new AccessibilitySettings();
            reloaded.LoadFromPrefs();
            Assert.AreEqual(expected, reloaded.ScreenShakeIntensity, 0.001f);
        }

        [TestCase(0.1f, 0.5f)]
        [TestCase(1.25f, 1.25f)]
        [TestCase(4.0f, 2.0f)]
        public void Accessibility_TextSpeedClampsAndPersists(float input, float expected)
        {
            var settings = Track(new GameObject("AccText")).AddComponent<PauseSettingsUIController>();
            InvokeAwake(settings);
            settings.SetTextSpeedMultiplier(input);
            settings.SetHighContrastTelegraphs(true);

            var reloaded = new AccessibilitySettings();
            reloaded.LoadFromPrefs();
            Assert.AreEqual(expected, reloaded.TextSpeedMultiplier, 0.001f);
            Assert.IsTrue(reloaded.HighContrastTelegraphs);
        }

        [Test]
        public void Accessibility_ResetDefaults_RestoresBaseValuesAndFiresSettingsEvent()
        {
            var settings = Track(new GameObject("AccReset")).AddComponent<PauseSettingsUIController>();
            InvokeAwake(settings);
            bool changedFired = false;
            settings.OnSettingsChanged += _ => changedFired = true;

            settings.SetScreenShakeIntensity(0.2f);
            settings.SetHighContrastTelegraphs(true);
            settings.SetTextSpeedMultiplier(2.0f);
            Assert.IsTrue(changedFired);

            settings.Accessibility.ResetDefaults();
            Assert.AreEqual(1.0f, settings.Accessibility.ScreenShakeIntensity, 0.001f);
            Assert.IsFalse(settings.Accessibility.HighContrastTelegraphs);
            Assert.AreEqual(1.0f, settings.Accessibility.TextSpeedMultiplier, 0.001f);
        }

        // =====================================================================
        // 6. EndingScreenController (8 tests)
        // =====================================================================

        [Test]
        public void EndingScreen_BlockedWhenBossNotDefeated()
        {
            var endingUi = Track(new GameObject("EndingUI")).AddComponent<EndingScreenController>();
            Assert.IsFalse(endingUi.ShowEnding(saveMgr.State));
            Assert.IsFalse(endingUi.IsOpen);
        }

        [Test]
        public void EndingScreen_ShowsEnding1_Ending2_AndEnding3_WithStatsAndActions()
        {
            var endingUi = Track(new GameObject("EndingUI_All")).AddComponent<EndingScreenController>();

            // Final 1
            saveMgr.State.MarkBossDefeated(EndingResolver.GreaterShadowBossId);
            Assert.IsTrue(endingUi.ShowEnding(saveMgr.State));
            Assert.IsTrue(endingUi.IsOpen);
            Assert.AreEqual(EndingId.Ending1_CycleOfOblivion, endingUi.ResolvedEnding.Ending);

            // Continue exploring
            bool contFired = false;
            endingUi.OnContinueExploringRequested += () => contFired = true;
            endingUi.ContinueExploringAfterEnding();
            Assert.IsFalse(endingUi.IsOpen);
            Assert.IsTrue(contFired);

            // Final 2
            saveMgr.State.CollectFragment("f1");
            saveMgr.State.CollectFragment("f2");
            saveMgr.State.CollectFragment("f3");
            saveMgr.State.SetNarrativeFlag(GuardianDialogueFactory.FlagGuardianTruth);
            Assert.IsTrue(endingUi.ShowEnding(saveMgr.State));
            Assert.AreEqual(EndingId.Ending2_DawnOfMemory, endingUi.ResolvedEnding.Ending);
            Assert.AreEqual(3, endingUi.FragmentsCollected);

            // Final 3
            saveMgr.State.MarkBossDefeated(EndingResolver.PrimevalEchoBossId);
            saveMgr.State.UnlockAbility(AbilityId.MemoryRend);
            Assert.IsTrue(endingUi.ShowEnding(saveMgr.State));
            Assert.AreEqual(EndingId.Ending3_EchoTranscended, endingUi.ResolvedEnding.Ending);
            Assert.AreEqual(2, endingUi.DefeatedBossesCount);

            bool menuFired = false;
            endingUi.OnReturnToMainMenuRequested += () => menuFired = true;
            endingUi.ReturnToMainMenu("MainMenu");
            Assert.IsTrue(menuFired);
            Assert.IsFalse(endingUi.IsOpen);
        }

        [Test]
        public void EndingScreen_CalculatesDiscoveryPercentageAndFiresOnEndingShown()
        {
            var endingUi = Track(new GameObject("EndingUI_Discovery")).AddComponent<EndingScreenController>();
            saveMgr.State.MarkBossDefeated(EndingResolver.GreaterShadowBossId);
            saveMgr.State.MarkRoomVisited("room_bosque_entry");
            saveMgr.State.MarkRoomVisited("room_torreon_summit");

            bool shownFired = false;
            endingUi.OnEndingShown += _ => shownFired = true;
            Assert.IsTrue(endingUi.ShowEnding(saveMgr.State));
            Assert.IsTrue(shownFired);
            Assert.AreEqual(200f / 6f, endingUi.DiscoveryPercentage, 0.1f);
        }
    }
}
