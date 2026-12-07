using System;
using System.Diagnostics;
using System.Text;
using NUnit.Framework;
using MementoMori.Persistence;

namespace MementoMori.Testing
{
    [TestFixture]
    public class PerformanceAndMemoryBudgetTests
    {
        [Test]
        public void Benchmark_10000_Lookups_Under50MsAndZeroGcAlloc()
        {
            var state = new ProgressionState();
            state.UnlockAbility(AbilityId.Dash);
            state.MarkDoorOpened("door_01");
            state.CollectFragment("frag_01");
            state.MarkBossDefeated("boss_01");
            state.SetNarrativeFlag("flag_01");

            // Warm-up
            for (int i = 0; i < 200; i++)
            {
                _ = state.HasAbility(AbilityId.Dash);
                _ = state.IsDoorOpened("door_01");
                _ = state.HasCollectedFragment("frag_01");
                _ = state.IsBossDefeated("boss_01");
                _ = state.HasNarrativeFlag("flag_01");
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long beforeBytes = GC.GetAllocatedBytesForCurrentThread();

            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 10000; i++)
            {
                _ = state.HasAbility(AbilityId.Dash);
                _ = state.IsDoorOpened("door_01");
                _ = state.HasCollectedFragment("frag_01");
                _ = state.IsBossDefeated("boss_01");
                _ = state.HasNarrativeFlag("flag_01");
            }
            sw.Stop();

            long afterBytes = GC.GetAllocatedBytesForCurrentThread();
            long allocated = afterBytes - beforeBytes;

            Assert.Less(sw.ElapsedMilliseconds, 50, $"Consultas excedieron 50 ms: {sw.ElapsedMilliseconds} ms");
            Assert.AreEqual(0, allocated, $"Se detectó asignación de GC en bucle caliente: {allocated} bytes");
        }

        [Test]
        public void Benchmark_500_FullRoundTrips_Under500Ms()
        {
            var state = new ProgressionState();
            for (int i = 0; i < 20; i++)
            {
                state.CollectFragment($"frag_{i}");
                state.MarkDoorOpened($"door_{i}");
                state.MarkRoomVisited($"room_{i}");
            }
            state.UnlockEcho("echo_1");
            state.EquipEcho("echo_1");

            // Warm-up
            for (int i = 0; i < 10; i++)
            {
                string j = SaveSerializer.Serialize(state.ToSaveData());
                SaveSerializer.TryDeserialize(j, out SaveData d, out _);
                state.LoadFrom(d);
            }

            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 500; i++)
            {
                string j = SaveSerializer.Serialize(state.ToSaveData());
                Assert.IsTrue(SaveSerializer.TryDeserialize(j, out SaveData d, out _));
                state.LoadFrom(d);
            }
            sw.Stop();

            Assert.Less(sw.ElapsedMilliseconds, 500, $"500 round-trips tardaron {sw.ElapsedMilliseconds} ms");
        }

        [Test]
        public void Scalability_MassiveState_SerializesWithin256KbAnd100Ms()
        {
            var state = new ProgressionState();
            for (int i = 0; i < 1000; i++) state.MarkRoomVisited($"room_{i:D4}");
            for (int i = 0; i < 500; i++) state.MarkDoorOpened($"door_{i:D4}");
            for (int i = 0; i < 500; i++) state.SetNarrativeFlag($"flag_{i:D4}");
            for (int i = 0; i < 200; i++) state.CollectFragment($"frag_{i:D4}");
            for (int i = 0; i < 50; i++) state.UnlockEcho($"echo_{i:D3}");

            // Warm-up
            _ = SaveSerializer.Serialize(state.ToSaveData());

            var sw = Stopwatch.StartNew();
            string json = SaveSerializer.Serialize(state.ToSaveData());
            bool ok = SaveSerializer.TryDeserialize(json, out SaveData dto, out string err);
            var restored = new ProgressionState();
            restored.LoadFrom(dto);
            sw.Stop();

            int payloadBytes = Encoding.UTF8.GetByteCount(json);
            Assert.IsTrue(ok, err);
            Assert.AreEqual(1000, restored.VisitedRoomIds.Count);
            Assert.AreEqual(500, restored.OpenedDoorIds.Count);
            Assert.AreEqual(500, restored.NarrativeFlags.Count);
            Assert.AreEqual(200, restored.MemoryFragmentsCount);
            Assert.Less(payloadBytes, 256 * 1024, $"Payload JSON excedió 256 KB: {payloadBytes} bytes");
            Assert.Less(sw.ElapsedMilliseconds, 100, $"Serialización/deserialización masiva tardó {sw.ElapsedMilliseconds} ms");
        }
    }
}
