using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using MementoMori.Persistence;

namespace MementoMori.Testing
{
    [TestFixture]
    public class SaveSystemTests
    {
        private string tempDir;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "MementoMori_SaveTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (GameSaveManager.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(GameSaveManager.Instance.gameObject);
            }

            if (!string.IsNullOrEmpty(tempDir) && Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void CreateDefault_InitializesBaseAbilitiesSchemaSlotsAndNonNullLists()
        {
            SaveData data = SaveData.CreateDefault();

            Assert.IsNotNull(data);
            Assert.AreEqual(1, data.schemaVersion);
            Assert.AreEqual(3, data.maxEchoSlots);
            Assert.AreEqual(0, data.memoryFragmentsCount);
            Assert.AreEqual(0, data.deathCount);
            Assert.AreEqual(0f, data.playTimeSeconds);
            Assert.IsFalse(data.hasValidRespawnPosition);

            Assert.IsNotNull(data.collectedFragmentIds);
            Assert.IsNotNull(data.unlockedAbilities);
            Assert.IsNotNull(data.unlockedEchoIds);
            Assert.IsNotNull(data.equippedEchoIds);
            Assert.IsNotNull(data.activatedLanternIds);
            Assert.IsNotNull(data.openedDoorIds);
            Assert.IsNotNull(data.clearedArenaIds);
            Assert.IsNotNull(data.completedRuneChallengeIds);
            Assert.IsNotNull(data.defeatedBossIds);
            Assert.IsNotNull(data.visitedRoomIds);
            Assert.IsNotNull(data.narrativeFlags);

            CollectionAssert.Contains(data.unlockedAbilities, (int)AbilityId.Scythe);
            CollectionAssert.Contains(data.unlockedAbilities, (int)AbilityId.Parry);
            Assert.AreEqual(2, data.unlockedAbilities.Count);
        }

        [Test]
        public void RoundTrip_ProgressionStateToJsonAndBack_PreservesAllFieldsAndFlags()
        {
            var original = new ProgressionState();
            original.UnlockAbility(AbilityId.Dash);
            original.UnlockAbility(AbilityId.DoubleJump);
            original.UnlockAbility(AbilityId.MemoryRend);
            original.CollectFragment("frag_bosque_01");
            original.CollectFragment("frag_cavernas_02");
            original.UnlockEcho("echo_vampiric_edge");
            original.UnlockEcho("echo_crystal_focus");
            original.SetMaxEchoSlots(4);
            original.EquipEcho("echo_vampiric_edge");
            original.EquipEcho("echo_crystal_focus");
            original.ActivateLantern("lantern_bosque_02", "BosqueDelOlvido_Tutorial", 12.5f, 3.25f, -1.5f);
            original.MarkDoorOpened("door_cavernas_shortcut");
            original.MarkArenaCleared("arena_bosque_east");
            original.MarkRuneChallengeCompleted("rune_timer_01");
            original.MarkBossDefeated("boss_greater_shadow");
            original.MarkRoomVisited("room_bosque_entry");
            original.MarkRoomVisited("room_torreon_summit");
            original.SetNarrativeFlag("ending_redemption_clue");
            original.IncrementDeathCount();
            original.IncrementDeathCount();
            original.AddPlayTime(142.5f);
            original.TouchSavedTimestamp();

            SaveData dto = original.ToSaveData();
            string json = SaveSerializer.Serialize(dto);

            bool ok = SaveSerializer.TryDeserialize(json, out SaveData deserializedDto, out string error);
            Assert.IsTrue(ok, error);
            Assert.IsNotNull(deserializedDto);

            var restored = new ProgressionState();
            bool loadedEventFired = false;
            restored.OnStateLoaded += () => loadedEventFired = true;
            restored.LoadFrom(deserializedDto);

            Assert.IsTrue(loadedEventFired);
            Assert.AreEqual(original.SchemaVersion, restored.SchemaVersion);
            Assert.AreEqual(original.LastSavedUtc, restored.LastSavedUtc);
            Assert.AreEqual("BosqueDelOlvido_Tutorial", restored.CurrentSceneName);
            Assert.AreEqual("lantern_bosque_02", restored.LastLanternId);
            Assert.AreEqual(12.5f, restored.RespawnX, 0.001f);
            Assert.AreEqual(3.25f, restored.RespawnY, 0.001f);
            Assert.AreEqual(-1.5f, restored.RespawnZ, 0.001f);
            Assert.IsTrue(restored.HasValidRespawnPosition);

            Assert.AreEqual(2, restored.MemoryFragmentsCount);
            Assert.IsTrue(restored.HasCollectedFragment("frag_bosque_01"));
            Assert.IsTrue(restored.HasCollectedFragment("frag_cavernas_02"));

            Assert.IsTrue(restored.HasAbility(AbilityId.Scythe));
            Assert.IsTrue(restored.HasAbility(AbilityId.Parry));
            Assert.IsTrue(restored.HasAbility(AbilityId.Dash));
            Assert.IsTrue(restored.HasAbility(AbilityId.DoubleJump));
            Assert.IsTrue(restored.HasAbility(AbilityId.MemoryRend));
            Assert.IsFalse(restored.HasAbility(AbilityId.LightOrb));

            Assert.AreEqual(4, restored.MaxEchoSlots);
            Assert.IsTrue(restored.IsEchoUnlocked("echo_vampiric_edge"));
            Assert.IsTrue(restored.IsEchoEquipped("echo_vampiric_edge"));
            Assert.IsTrue(restored.IsEchoEquipped("echo_crystal_focus"));

            Assert.IsTrue(restored.IsLanternActivated("lantern_bosque_02"));
            Assert.IsTrue(restored.IsDoorOpened("door_cavernas_shortcut"));
            Assert.IsTrue(restored.IsArenaCleared("arena_bosque_east"));
            Assert.IsTrue(restored.IsRuneChallengeCompleted("rune_timer_01"));
            Assert.IsTrue(restored.IsBossDefeated("boss_greater_shadow"));
            Assert.IsTrue(restored.IsRoomVisited("room_bosque_entry"));
            Assert.IsTrue(restored.IsRoomVisited("room_torreon_summit"));
            Assert.IsTrue(restored.HasNarrativeFlag("ending_redemption_clue"));

            Assert.AreEqual(2, restored.DeathCount);
            Assert.AreEqual(142.5f, restored.PlayTimeSeconds, 0.001f);
        }

        [Test]
        public void Idempotency_DuplicateOperationsDoNotDuplicateStateOrEvents()
        {
            var state = new ProgressionState();
            int fragmentEvents = 0;
            int bossEvents = 0;
            int abilityEvents = 0;

            state.OnFragmentCollected += (id, total) => fragmentEvents++;
            state.OnBossDefeated += id => bossEvents++;
            state.OnAbilityUnlocked += id => abilityEvents++;

            Assert.IsTrue(state.CollectFragment("frag_01"));
            Assert.IsFalse(state.CollectFragment("frag_01"));
            Assert.IsFalse(state.CollectFragment("   "));
            Assert.AreEqual(1, state.MemoryFragmentsCount);
            Assert.AreEqual(1, fragmentEvents);

            Assert.IsTrue(state.MarkDoorOpened("door_01"));
            Assert.IsFalse(state.MarkDoorOpened("door_01"));
            Assert.AreEqual(1, state.OpenedDoorIds.Count);

            Assert.IsTrue(state.MarkBossDefeated("boss_01"));
            Assert.IsFalse(state.MarkBossDefeated("boss_01"));
            Assert.AreEqual(1, state.DefeatedBossIds.Count);
            Assert.AreEqual(1, bossEvents);

            Assert.IsTrue(state.UnlockAbility(AbilityId.Dash));
            Assert.IsFalse(state.UnlockAbility(AbilityId.Dash));
            Assert.AreEqual(1, abilityEvents);
        }

        [Test]
        public void EchoSystem_ValidatesUnlockedDuplicatesAndMaxSlots()
        {
            var state = new ProgressionState();

            Assert.IsFalse(state.EquipEcho("echo_locked"));
            Assert.AreEqual(0, state.EquippedEchoIds.Count);

            Assert.IsTrue(state.UnlockEcho("echo_1"));
            Assert.IsTrue(state.UnlockEcho("echo_2"));
            Assert.IsTrue(state.UnlockEcho("echo_3"));
            Assert.IsTrue(state.UnlockEcho("echo_4"));

            Assert.IsTrue(state.EquipEcho("echo_1"));
            Assert.IsFalse(state.EquipEcho("echo_1"));
            Assert.IsTrue(state.EquipEcho("echo_2"));
            Assert.IsTrue(state.EquipEcho("echo_3"));

            Assert.IsFalse(state.EquipEcho("echo_4"));
            Assert.AreEqual(3, state.EquippedEchoIds.Count);

            Assert.IsTrue(state.UnequipEcho("echo_2"));
            Assert.IsFalse(state.UnequipEcho("echo_2"));
            Assert.IsTrue(state.EquipEcho("echo_4"));
            Assert.AreEqual(3, state.EquippedEchoIds.Count);
            Assert.IsTrue(state.IsEchoEquipped("echo_4"));
        }

        [Test]
        public void JsonFileSaveStorage_AtomicWriteBackupAndCorruptionRecovery()
        {
            var storage = new JsonFileSaveStorage(tempDir);
            var go = new GameObject("TestSaveManager");
            var manager = go.AddComponent<GameSaveManager>();
            manager.Initialize(storage, "slot_0");

            manager.State.CollectFragment("frag_first");
            manager.State.UnlockAbility(AbilityId.Dash);
            Assert.IsTrue(manager.Save("slot_0"));

            string primaryPath = storage.GetPrimaryPath("slot_0");
            string backupPath = storage.GetBackupPath("slot_0");
            string tempPath = storage.GetTempPath("slot_0");

            Assert.IsTrue(File.Exists(primaryPath));
            Assert.IsFalse(File.Exists(tempPath));
            Assert.IsFalse(File.Exists(backupPath));

            manager.State.CollectFragment("frag_second");
            Assert.IsTrue(manager.Save("slot_0"));
            Assert.IsTrue(File.Exists(backupPath));
            Assert.IsFalse(File.Exists(tempPath));

            // Corromper el archivo principal (.json) y verificar recuperación desde .bak
            File.WriteAllText(primaryPath, "{ CORRUPT_JSON !!!");

            manager.State.ResetToDefault();
            bool recovered = manager.LoadOrCreate("slot_0");
            Assert.IsTrue(recovered);
            Assert.IsTrue(manager.State.HasCollectedFragment("frag_first"));
            Assert.IsTrue(manager.State.HasAbility(AbilityId.Dash));

            // Corromper ambos (.json y .bak) y verificar inicialización limpia por defecto sin crashear
            File.WriteAllText(backupPath, "NOT_JSON_EITHER");
            bool fallbackResult = manager.LoadOrCreate("slot_0");
            Assert.IsFalse(fallbackResult);
            Assert.AreEqual(0, manager.State.MemoryFragmentsCount);
            Assert.IsTrue(manager.State.HasAbility(AbilityId.Scythe));
            Assert.IsTrue(manager.State.HasAbility(AbilityId.Parry));
        }

        [Test]
        public void StartNewGame_ResetsInMemoryStateAndFiresOnStateReset()
        {
            var inMemory = new InMemorySaveStorage();
            var go = new GameObject("TestSaveManager_NewGame");
            var manager = go.AddComponent<GameSaveManager>();
            manager.Initialize(inMemory, "slot_0");

            manager.State.CollectFragment("frag_01");
            manager.State.UnlockAbility(AbilityId.LightOrb);
            manager.State.SetNarrativeFlag("flag_test");
            manager.Save("slot_0");

            bool resetFired = false;
            manager.State.OnStateReset += () => resetFired = true;

            manager.StartNewGame("slot_0", overwriteDisk: true);

            Assert.IsTrue(resetFired);
            Assert.AreEqual(0, manager.State.MemoryFragmentsCount);
            Assert.IsFalse(manager.State.HasAbility(AbilityId.LightOrb));
            Assert.IsFalse(manager.State.HasNarrativeFlag("flag_test"));
            Assert.IsTrue(manager.State.HasAbility(AbilityId.Scythe));
            Assert.IsTrue(manager.State.HasAbility(AbilityId.Parry));
            Assert.IsTrue(manager.HasSave("slot_0"));
        }

        [Test]
        public void SaveSerializer_SanitizesPartialJsonWithoutCrashing()
        {
            string partialJson = "{\"schemaVersion\":0,\"memoryFragmentsCount\":5}";
            bool ok = SaveSerializer.TryDeserialize(partialJson, out SaveData data, out string error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual(1, data.schemaVersion);
            Assert.AreEqual(3, data.maxEchoSlots);
            Assert.AreEqual(5, data.memoryFragmentsCount);
            Assert.IsNotNull(data.collectedFragmentIds);
            Assert.IsNotNull(data.narrativeFlags);
        }
    }
}
