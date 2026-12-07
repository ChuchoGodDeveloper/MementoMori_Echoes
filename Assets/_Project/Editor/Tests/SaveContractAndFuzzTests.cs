using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using MementoMori.Persistence;

namespace MementoMori.Testing
{
    [TestFixture]
    public class SaveContractAndFuzzTests
    {
        private string tempDir;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "MM_FuzzTests_" + Guid.NewGuid().ToString("N"));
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

        // =====================================================================
        // 1. Golden Snapshot Contracts (6 tests)
        // =====================================================================

        [Test]
        public void Contract_V1FullSnapshot_DeserializesAllFields()
        {
            const string json = @"{
                ""schemaVersion"": 1,
                ""lastSavedUtc"": ""2026-12-06T12:00:00.0000000Z"",
                ""currentSceneName"": ""CavernasDelLamento"",
                ""lastLanternId"": ""lantern_cav_01"",
                ""respawnX"": 14.5,
                ""respawnY"": -3.25,
                ""respawnZ"": 0.0,
                ""hasValidRespawnPosition"": true,
                ""memoryFragmentsCount"": 2,
                ""collectedFragmentIds"": [""frag_1"", ""frag_2""],
                ""unlockedAbilities"": [0, 1, 2],
                ""unlockedEchoIds"": [""echo_a""],
                ""equippedEchoIds"": [""echo_a""],
                ""maxEchoSlots"": 3,
                ""activatedLanternIds"": [""lantern_cav_01""],
                ""openedDoorIds"": [""door_1""],
                ""clearedArenaIds"": [""arena_1""],
                ""completedRuneChallengeIds"": [""rune_1""],
                ""defeatedBossIds"": [],
                ""visitedRoomIds"": [""room_1""],
                ""narrativeFlags"": [""met_guardian""],
                ""deathCount"": 4,
                ""playTimeSeconds"": 321.5
            }";

            Assert.IsTrue(SaveSerializer.TryDeserialize(json, out SaveData data, out string err), err);
            Assert.AreEqual(1, data.schemaVersion);
            Assert.AreEqual("CavernasDelLamento", data.currentSceneName);
            Assert.AreEqual("lantern_cav_01", data.lastLanternId);
            Assert.IsTrue(data.hasValidRespawnPosition);
            Assert.AreEqual(2, data.collectedFragmentIds.Count);
            Assert.AreEqual(3, data.unlockedAbilities.Count);
            Assert.AreEqual(4, data.deathCount);
        }

        [Test]
        public void Contract_PartialSnapshot_SanitizesMissingListsAndDefaults()
        {
            const string json = @"{""schemaVersion"":1,""currentSceneName"":""BosqueDelOlvido_Tutorial""}";
            Assert.IsTrue(SaveSerializer.TryDeserialize(json, out SaveData data, out string err), err);
            Assert.AreEqual("BosqueDelOlvido_Tutorial", data.currentSceneName);
            Assert.AreEqual(3, data.maxEchoSlots);
            Assert.IsNotNull(data.collectedFragmentIds);
            Assert.IsNotNull(data.unlockedAbilities);
            Assert.IsNotNull(data.narrativeFlags);
        }

        [Test]
        public void Contract_FutureExtraFields_IgnoredCleanly()
        {
            const string json = @"{""schemaVersion"":1,""futureUnknownField"":""hello"",""futureArray"":[1,2,3],""deathCount"":7}";
            Assert.IsTrue(SaveSerializer.TryDeserialize(json, out SaveData data, out string err), err);
            Assert.AreEqual(7, data.deathCount);
        }

        [Test]
        public void Contract_NullListsInJson_SanitizedToEmptyLists()
        {
            const string json = @"{""schemaVersion"":1,""collectedFragmentIds"":null,""narrativeFlags"":null,""equippedEchoIds"":null}";
            Assert.IsTrue(SaveSerializer.TryDeserialize(json, out SaveData data, out string err), err);
            Assert.IsNotNull(data.collectedFragmentIds);
            Assert.IsNotNull(data.narrativeFlags);
            Assert.IsNotNull(data.equippedEchoIds);
        }

        [Test]
        public void Contract_NegativeAndDecimalCoordinates_Preserved()
        {
            var state = new ProgressionState();
            state.ActivateLantern("lan_neg", "TorreonDelJuicio", -123.456f, 0.0025f, -9.75f);
            string json = SaveSerializer.Serialize(state.ToSaveData());

            Assert.IsTrue(SaveSerializer.TryDeserialize(json, out SaveData data, out _));
            Assert.AreEqual(-123.456f, data.respawnX, 0.001f);
            Assert.AreEqual(0.0025f, data.respawnY, 0.0001f);
            Assert.AreEqual(-9.75f, data.respawnZ, 0.001f);
        }

        [Test]
        public void Contract_Iso8601UtcTimestamp_RoundTripsIntact()
        {
            var state = new ProgressionState();
            state.TouchSavedTimestamp();
            string expectedUtc = state.LastSavedUtc;
            string json = SaveSerializer.Serialize(state.ToSaveData());

            Assert.IsTrue(SaveSerializer.TryDeserialize(json, out SaveData data, out _));
            Assert.AreEqual(expectedUtc, data.lastSavedUtc);
            Assert.IsTrue(DateTime.TryParse(data.lastSavedUtc, out _));
        }

        // =====================================================================
        // 2. JSON Corruption & Fuzzing (25 payloads)
        // =====================================================================

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        [TestCase("{}")]
        [TestCase("[]")]
        [TestCase("null")]
        [TestCase("12345")]
        [TestCase("\"just a string\"")]
        [TestCase("{\"schemaVersion\":")]
        [TestCase("{\"schemaVersion\":1")]
        [TestCase("{\"collectedFragmentIds\":[\"a\"")]
        [TestCase("{\"schemaVersion\":\"abc\"}")]
        [TestCase("{\"schemaVersion\":99999999999999999999}")]
        [TestCase("{\"memoryFragmentsCount\":-50}")]
        [TestCase("{\"playTimeSeconds\":-99.5}")]
        [TestCase("{\"maxEchoSlots\":0}")]
        [TestCase("{\"lastLanternId\":\"\u0000\u0007\"}")]
        [TestCase("AAAA/+/+=")]
        [TestCase("{\"narrativeFlags\":[\"αβγ_🔥_日本語\"]}")]
        [TestCase("{{{{{{{{{{{{{{{{{{{{}")]
        [TestCase("{\"unclosed\":\"abc")]
        [TestCase("{\"a\":true,\"b\":false")]
        [TestCase("[1,2,3]")]
        [TestCase("{\"respawnX\":NaN}")]
        [TestCase("<!--xml-->")]
        public void Fuzz_CorruptOrMalformedJson_NeverThrowsUnhandledException(string payload)
        {
            Assert.DoesNotThrow(() =>
            {
                bool ok = SaveSerializer.TryDeserialize(payload, out SaveData data, out string error);
                if (ok)
                {
                    Assert.IsNotNull(data);
                    Assert.IsNotNull(data.collectedFragmentIds);
                    Assert.GreaterOrEqual(data.memoryFragmentsCount, 0);
                    Assert.GreaterOrEqual(data.playTimeSeconds, 0f);
                    Assert.GreaterOrEqual(data.maxEchoSlots, 1);
                }
                else
                {
                    Assert.IsFalse(string.IsNullOrEmpty(error));
                }
            });
        }

        // =====================================================================
        // 3. Path Traversal & slotKey Security Fuzzing (20 vectors)
        // =====================================================================

        [TestCase("../evil")]
        [TestCase("..\\..\\Windows\\win.ini")]
        [TestCase("/etc/passwd")]
        [TestCase("C:\\temp\\hack")]
        [TestCase("slot/../../escape")]
        [TestCase("CON")]
        [TestCase("NUL")]
        [TestCase("PRN")]
        [TestCase("AUX")]
        [TestCase("COM1")]
        [TestCase("LPT1")]
        [TestCase("...")]
        [TestCase("slot\0name")]
        [TestCase("slot:stream")]
        [TestCase("slot*?")]
        [TestCase("slot<>|")]
        [TestCase("a/b/c/d")]
        [TestCase("..\\.")]
        [TestCase("slot_0.json")]
        [TestCase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
        public void Security_SlotKeyPathTraversal_AlwaysContainedInsideBaseDirectory(string slotKey)
        {
            var storage = new JsonFileSaveStorage(tempDir);
            string fullBase = Path.GetFullPath(tempDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

            string resolvedPrimary = Path.GetFullPath(storage.GetPrimaryPath(slotKey));
            Assert.IsTrue(resolvedPrimary.StartsWith(fullBase, StringComparison.OrdinalIgnoreCase),
                $"Ruta escapó del directorio base: {resolvedPrimary}");

            Assert.DoesNotThrow(() =>
            {
                storage.Write(slotKey, "{\"schemaVersion\":1}");
                string readBack = storage.Read(slotKey);
                Assert.IsNotNull(readBack);
                storage.Delete(slotKey);
            });
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void Security_EmptySlotKey_ThrowsArgumentException(string emptyKey)
        {
            var storage = new JsonFileSaveStorage(tempDir);
            Assert.Throws<ArgumentException>(() => storage.Write(emptyKey, "{}"));
        }

        // =====================================================================
        // 4. Boundary & Property-Based Tests on ProgressionState (25 cases)
        // =====================================================================

        [TestCase(-10f, 0f)]
        [TestCase(0f, 0f)]
        [TestCase(float.NaN, 0f)]
        [TestCase(float.PositiveInfinity, 0f)]
        [TestCase(float.NegativeInfinity, 0f)]
        [TestCase(12.5f, 12.5f)]
        public void Boundary_AddPlayTime_IgnoresInvalidValues(float delta, float expected)
        {
            var state = new ProgressionState();
            state.AddPlayTime(delta);
            Assert.AreEqual(expected, state.PlayTimeSeconds, 0.001f);
        }

        [TestCase(-10, 1)]
        [TestCase(0, 1)]
        [TestCase(1, 1)]
        [TestCase(5, 5)]
        public void Boundary_SetMaxEchoSlots_ClampsAndTrimsEquipped(int requested, int expectedMax)
        {
            var state = new ProgressionState();
            state.UnlockEcho("e1");
            state.UnlockEcho("e2");
            state.UnlockEcho("e3");
            state.EquipEcho("e1");
            state.EquipEcho("e2");
            state.EquipEcho("e3");

            state.SetMaxEchoSlots(requested);
            Assert.AreEqual(expectedMax, state.MaxEchoSlots);
            Assert.LessOrEqual(state.EquippedEchoIds.Count, expectedMax);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void Boundary_InvalidIds_AreRejectedAcrossAllMutators(string badId)
        {
            var state = new ProgressionState();
            Assert.IsFalse(state.CollectFragment(badId));
            Assert.IsFalse(state.UnlockEcho(badId));
            Assert.IsFalse(state.EquipEcho(badId));
            Assert.IsFalse(state.UnequipEcho(badId));
            Assert.IsFalse(state.ActivateLantern(badId, "Scene", 0f, 0f, 0f));
            Assert.IsFalse(state.MarkDoorOpened(badId));
            Assert.IsFalse(state.MarkArenaCleared(badId));
            Assert.IsFalse(state.MarkRuneChallengeCompleted(badId));
            Assert.IsFalse(state.MarkBossDefeated(badId));
            Assert.IsFalse(state.MarkRoomVisited(badId));
            Assert.IsFalse(state.SetNarrativeFlag(badId));
            Assert.IsFalse(state.RemoveNarrativeFlag(badId));
        }

        [Test]
        public void Boundary_NarrativeFlag_CaseSensitiveAndEventCountExact()
        {
            var state = new ProgressionState();
            int events = 0;
            state.OnNarrativeFlagChanged += _ => events++;

            Assert.IsTrue(state.SetNarrativeFlag("flag_A"));
            Assert.IsFalse(state.SetNarrativeFlag("flag_A"));
            Assert.IsTrue(state.SetNarrativeFlag("FLAG_A"));
            Assert.IsTrue(state.RemoveNarrativeFlag("flag_A"));
            Assert.IsFalse(state.RemoveNarrativeFlag("flag_A"));
            Assert.AreEqual(3, events);
        }

        [Test]
        public void Boundary_ActivateLantern_UpdatesRespawnWhenPositionChanges()
        {
            var state = new ProgressionState();
            Assert.IsTrue(state.ActivateLantern("lan_1", "BosqueDelOlvido_Tutorial", 1f, 2f, 3f));
            Assert.IsFalse(state.ActivateLantern("lan_1", "BosqueDelOlvido_Tutorial", 1f, 2f, 3f));
            Assert.IsTrue(state.ActivateLantern("lan_1", "BosqueDelOlvido_Tutorial", 5f, 2f, 3f));
            Assert.AreEqual(5f, state.RespawnX, 0.001f);
        }

        [Test]
        public void PropertyBased_1000RandomOperations_PreserveAllInvariantsAndRoundTrip()
        {
            var rng = new System.Random(1337);
            var state = new ProgressionState();

            for (int i = 0; i < 1000; i++)
            {
                int op = rng.Next(0, 10);
                string id = "id_" + rng.Next(0, 30);
                switch (op)
                {
                    case 0: state.UnlockAbility((AbilityId)rng.Next(0, 6)); break;
                    case 1: state.CollectFragment(id); break;
                    case 2: state.UnlockEcho(id); break;
                    case 3: state.EquipEcho(id); break;
                    case 4: state.UnequipEcho(id); break;
                    case 5: state.SetMaxEchoSlots(rng.Next(1, 6)); break;
                    case 6: state.MarkDoorOpened(id); break;
                    case 7: state.MarkBossDefeated(id); break;
                    case 8: state.SetNarrativeFlag(id); break;
                    case 9: state.RemoveNarrativeFlag(id); break;
                }

                Assert.LessOrEqual(state.EquippedEchoIds.Count, state.MaxEchoSlots);
                Assert.AreEqual(state.CollectedFragmentIds.Count, state.MemoryFragmentsCount);
                foreach (string eq in state.EquippedEchoIds)
                {
                    Assert.IsTrue(state.IsEchoUnlocked(eq), $"Eco equipado {eq} no está desbloqueado");
                }
            }

            string json = SaveSerializer.Serialize(state.ToSaveData());
            Assert.IsTrue(SaveSerializer.TryDeserialize(json, out SaveData dto, out string err), err);
            var restored = new ProgressionState();
            restored.LoadFrom(dto);
            Assert.AreEqual(state.MemoryFragmentsCount, restored.MemoryFragmentsCount);
            Assert.AreEqual(state.EquippedEchoIds.Count, restored.EquippedEchoIds.Count);
            Assert.AreEqual(state.NarrativeFlags.Count, restored.NarrativeFlags.Count);
        }

        // =====================================================================
        // 5. Disk Resilience & Multi-Slot Tests (12 cases)
        // =====================================================================

        [Test]
        public void Disk_MultiSlotIsolation_DoesNotLeakAcrossSlots()
        {
            var storage = new JsonFileSaveStorage(tempDir);
            var go = new GameObject("Mgr");
            var mgr = go.AddComponent<GameSaveManager>();
            mgr.Initialize(storage, "slot_0");

            mgr.State.CollectFragment("frag_slot0");
            Assert.IsTrue(mgr.Save("slot_0"));

            mgr.StartNewGame("slot_1", overwriteDisk: false);
            mgr.State.CollectFragment("frag_slot1");
            Assert.IsTrue(mgr.Save("slot_1"));

            Assert.IsTrue(mgr.LoadOrCreate("slot_0"));
            Assert.IsTrue(mgr.State.HasCollectedFragment("frag_slot0"));
            Assert.IsFalse(mgr.State.HasCollectedFragment("frag_slot1"));

            mgr.DeleteSave("slot_0");
            Assert.IsFalse(mgr.HasSave("slot_0"));
            Assert.IsTrue(mgr.HasSave("slot_1"));
        }

        [Test]
        public void Disk_MultipleOverwrites_LeaveNoTempFilesAndKeepValidBackup()
        {
            var storage = new JsonFileSaveStorage(tempDir);
            for (int i = 1; i <= 5; i++)
            {
                var state = new ProgressionState();
                state.CollectFragment($"frag_{i}");
                storage.Write("slot_0", SaveSerializer.Serialize(state.ToSaveData()));
            }

            Assert.IsTrue(File.Exists(storage.GetPrimaryPath("slot_0")));
            Assert.IsTrue(File.Exists(storage.GetBackupPath("slot_0")));
            Assert.IsFalse(File.Exists(storage.GetTempPath("slot_0")));

            Assert.IsTrue(storage.TryReadBackup("slot_0", out string bak));
            Assert.IsTrue(SaveSerializer.TryDeserialize(bak, out SaveData bakData, out _));
            CollectionAssert.Contains(bakData.collectedFragmentIds, "frag_4");
        }

        [Test]
        public void Disk_MissingPrimaryWithValidBackup_RecoversAutomatically()
        {
            var storage = new JsonFileSaveStorage(tempDir);
            var s1 = new ProgressionState();
            s1.CollectFragment("frag_bak");
            storage.Write("slot_0", SaveSerializer.Serialize(s1.ToSaveData()));

            var s2 = new ProgressionState();
            s2.CollectFragment("frag_new");
            storage.Write("slot_0", SaveSerializer.Serialize(s2.ToSaveData()));

            File.Delete(storage.GetPrimaryPath("slot_0"));
            Assert.IsTrue(storage.Exists("slot_0"));

            var go = new GameObject("Mgr");
            var mgr = go.AddComponent<GameSaveManager>();
            mgr.Initialize(storage, "slot_0");
            Assert.IsTrue(mgr.LoadOrCreate("slot_0"));
            Assert.IsTrue(mgr.State.HasCollectedFragment("frag_bak"));
        }

        [Test]
        public void Disk_EmptyPayloadWrite_ThrowsArgumentException()
        {
            var storage = new JsonFileSaveStorage(tempDir);
            Assert.Throws<ArgumentException>(() => storage.Write("slot_0", ""));
            Assert.Throws<ArgumentException>(() => storage.Write("slot_0", "   "));
        }

        [Test]
        public void InMemoryStorage_SupportsWriteReadExistsDeleteAndClear()
        {
            var mem = new InMemorySaveStorage();
            Assert.IsFalse(mem.Exists("slot_0"));
            mem.Write("slot_0", "{\"schemaVersion\":1}");
            Assert.IsTrue(mem.Exists("slot_0"));
            Assert.IsNotNull(mem.Read("slot_0"));
            mem.Delete("slot_0");
            Assert.IsFalse(mem.Exists("slot_0"));
            mem.Write("slot_1", "{\"schemaVersion\":1}");
            mem.Clear();
            Assert.IsFalse(mem.Exists("slot_1"));
        }
    }
}
