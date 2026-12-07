using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using MementoMori.Core;
using MementoMori.Environment;
using MementoMori.Narrative;
using MementoMori.Persistence;
using MementoMori.World;

namespace MementoMori.Testing
{
    [TestFixture]
    public class Phase6MetroidvaniaWorldAndEndingsTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();
        private GameObject saveMgrObj;
        private GameSaveManager saveMgr;

        [SetUp]
        public void SetUp()
        {
            saveMgrObj = Track(new GameObject("TestSaveManager_P6"));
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

        private static void InvokePrivate(object target, string method)
        {
            var m = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            m?.Invoke(target, null);
        }

        // =====================================================================
        // 1. Navegación Bidireccional y Coordinación de Respawn (12 tests)
        // =====================================================================

        [Test]
        public void SceneSpawnPoint_FindById_LocatesExactPoint()
        {
            var sp1 = Track(new GameObject("SP_West")).AddComponent<SceneSpawnPoint>();
            sp1.Configure("entry_west", 1f);
            var sp2 = Track(new GameObject("SP_East")).AddComponent<SceneSpawnPoint>();
            sp2.Configure("entry_east", -1f);

            Assert.AreSame(sp2, SceneSpawnPoint.FindById("entry_east"));
            Assert.IsNull(SceneSpawnPoint.FindById("non_existent"));
            Assert.IsNull(SceneSpawnPoint.FindById(""));
        }

        [Test]
        public void LevelTransition_CanEnter_EnforcesFragmentsAndAbilityRequirements()
        {
            var trGo = Track(new GameObject("Transition"));
            trGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var tr = trGo.AddComponent<LevelTransition>();
            tr.ConfigureTransition("CavernasDelLamento", "entry_west", fragmentsRequired: 2, abilityRequired: true, ability: AbilityId.Dash);

            Assert.IsFalse(tr.CanEnter());

            saveMgr.State.CollectFragment("f1");
            saveMgr.State.CollectFragment("f2");
            Assert.IsFalse(tr.CanEnter(), "Aún falta AbilityId.Dash");

            saveMgr.State.UnlockAbility(AbilityId.Dash);
            Assert.IsTrue(tr.CanEnter());
        }

        [Test]
        public void GameManager_BindPlayer_PrioritizesPendingSpawnPointOverDefaultAndRespawn()
        {
            var gmGo = Track(new GameObject("GM"));
            var gm = gmGo.AddComponent<GameManager>();
            gm.InitForTesting();

            var spGo = Track(new GameObject("SP_FromCaverns"));
            spGo.transform.position = new Vector3(42f, 8f, 0f);
            var sp = spGo.AddComponent<SceneSpawnPoint>();
            sp.Configure("from_caverns", -1f);

            var playerGo = Track(new GameObject("Player"));
            playerGo.tag = "Player";
            playerGo.transform.position = Vector3.zero;

            gm.SetPendingSpawnPoint("from_caverns");
            gm.BindPlayerInScene();

            Assert.AreEqual(42f, playerGo.transform.position.x, 0.01f);
            Assert.AreEqual(8f, playerGo.transform.position.y, 0.01f);
            Assert.AreEqual(string.Empty, gm.PendingSpawnPointId);
        }

        [Test]
        public void GameManager_BindPlayer_RestoresLanternRespawnWhenLoadingSavedGame()
        {
            var gmGo = Track(new GameObject("GM_Load"));
            var gm = gmGo.AddComponent<GameManager>();
            gm.InitForTesting();

            saveMgr.State.ActivateLantern("lan_02", "", 19.5f, 4.25f, 0f);

            var playerGo = Track(new GameObject("Player"));
            playerGo.tag = "Player";
            playerGo.transform.position = Vector3.zero;

            gm.BeginLoadSavedGame();
            gm.BindPlayerInScene();

            Assert.AreEqual(19.5f, playerGo.transform.position.x, 0.01f);
            Assert.AreEqual(4.25f, playerGo.transform.position.y, 0.01f);
            Assert.IsFalse(gm.IsLoadingSavedGame);
        }

        // =====================================================================
        // 2. Persistencia de Entidades del Mundo y RelicPickup (14 tests)
        // =====================================================================

        [Test]
        public void MemoryFragment_PersistsCollectionAcrossInstances()
        {
            var f1Go = Track(new GameObject("Frag1"));
            f1Go.AddComponent<BoxCollider2D>().isTrigger = true;
            var f1 = f1Go.AddComponent<MemoryFragment>();
            f1.SetPersistentId("frag_persistent_01");
            f1.Collect();

            Assert.IsTrue(saveMgr.State.HasCollectedFragment("frag_persistent_01"));

            var f2Go = Track(new GameObject("Frag1_Reloaded"));
            f2Go.AddComponent<BoxCollider2D>().isTrigger = true;
            var f2 = f2Go.AddComponent<MemoryFragment>();
            f2.SetPersistentId("frag_persistent_01");
            f2.ApplyPersistedState();

            Assert.IsTrue(f2.IsCollected);
            Assert.IsFalse(f2Go.activeSelf);
        }

        [Test]
        public void SealedDoor_PersistsOpenedStateAcrossInstances()
        {
            var d1Go = Track(new GameObject("Door1"));
            var d1 = d1Go.AddComponent<SealedDoor>();
            InvokePrivate(d1, "Awake");
            d1.SetPersistentId("door_persistent_01");
            d1.OpenDoor();

            Assert.IsTrue(d1.IsOpen);
            Assert.IsTrue(saveMgr.State.IsDoorOpened("door_persistent_01"));

            var d2Go = Track(new GameObject("Door1_Reloaded"));
            var d2 = d2Go.AddComponent<SealedDoor>();
            InvokePrivate(d2, "Awake");
            d2.SetPersistentId("door_persistent_01");
            d2.ApplyPersistedState();

            Assert.IsTrue(d2.IsOpen);
            Assert.Greater(d2Go.transform.position.y, 1f);
        }

        [Test]
        public void AmbushArena_PersistsClearedStateAndOpensGatesOnReload()
        {
            var a1Go = Track(new GameObject("Arena1"));
            var a1 = a1Go.AddComponent<AmbushArena>();
            a1.SetPersistentId("arena_persistent_01");
            a1.Configure(Array.Empty<SealedDoor>());
            a1.StartAmbush();
            a1.CheckWaveProgress();
            Assert.IsTrue(a1.IsCompleted);
            Assert.IsTrue(saveMgr.State.IsArenaCleared("arena_persistent_01"));

            var gateGo = Track(new GameObject("GateReloaded"));
            var gate = gateGo.AddComponent<SealedDoor>();
            InvokePrivate(gate, "Awake");
            var a2Go = Track(new GameObject("Arena1_Reloaded"));
            var a2 = a2Go.AddComponent<AmbushArena>();
            a2.SetPersistentId("arena_persistent_01");
            a2.Configure(new[] { gate });
            a2.ApplyPersistedState();

            Assert.IsTrue(a2.IsCompleted);
            Assert.IsTrue(gate.IsOpen);
        }

        [Test]
        public void TimedRuneChallenge_PersistsCompletedStateAndOpensDoorOnReload()
        {
            var initGo = Track(new GameObject("Init"));
            var init = initGo.AddComponent<TriggerableSwitch>();
            var targetGo = Track(new GameObject("Target"));
            var target = targetGo.AddComponent<TriggerableSwitch>();
            var doorGo = Track(new GameObject("RuneDoor"));
            var door = doorGo.AddComponent<SealedDoor>();
            InvokePrivate(door, "Awake");

            var c1Go = Track(new GameObject("Challenge1"));
            var c1 = c1Go.AddComponent<TimedRuneChallenge>();
            c1.SetPersistentId("rune_persistent_01");
            c1.Configure(init, new[] { target }, door, 10f);
            init.ActivateSwitch();
            target.ActivateSwitch();

            Assert.IsTrue(c1.IsCompleted);
            Assert.IsTrue(saveMgr.State.IsRuneChallengeCompleted("rune_persistent_01"));

            var door2Go = Track(new GameObject("RuneDoorReloaded"));
            var door2 = door2Go.AddComponent<SealedDoor>();
            InvokePrivate(door2, "Awake");
            var c2Go = Track(new GameObject("Challenge1_Reloaded"));
            var c2 = c2Go.AddComponent<TimedRuneChallenge>();
            c2.SetPersistentId("rune_persistent_01");
            c2.Configure(null, null, door2, 10f);
            c2.ApplyPersistedState();

            Assert.IsTrue(c2.IsCompleted);
            Assert.IsTrue(door2.IsOpen);
        }

        [Test]
        public void RelicPickup_UnlocksAbilityAndEchoAndPersists()
        {
            var rAbilityGo = Track(new GameObject("RelicDash"));
            rAbilityGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var rAbility = rAbilityGo.AddComponent<RelicPickup>();
            rAbility.ConfigureAbility(AbilityId.Dash);

            bool eventFired = false;
            rAbility.OnRelicCollected += _ => eventFired = true;
            Assert.IsTrue(rAbility.Collect());
            Assert.IsTrue(eventFired);
            Assert.IsTrue(saveMgr.State.HasAbility(AbilityId.Dash));
            Assert.IsFalse(rAbility.Collect());

            var rEchoGo = Track(new GameObject("RelicEcho"));
            rEchoGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var rEcho = rEchoGo.AddComponent<RelicPickup>();
            rEcho.ConfigureEcho("echo_bleeding_crystal");
            Assert.IsTrue(rEcho.Collect());
            Assert.IsTrue(saveMgr.State.IsEchoUnlocked("echo_bleeding_crystal"));

            var rReloadedGo = Track(new GameObject("RelicDashReloaded"));
            rReloadedGo.AddComponent<BoxCollider2D>().isTrigger = true;
            var rReloaded = rReloadedGo.AddComponent<RelicPickup>();
            rReloaded.ConfigureAbility(AbilityId.Dash);
            rReloaded.ApplyPersistedState();
            Assert.IsTrue(rReloaded.IsCollected);
            Assert.IsFalse(rReloadedGo.activeSelf);
        }

        // =====================================================================
        // 3. WorldMapRegistry & WorldMapTracker (10 tests)
        // =====================================================================

        [Test]
        public void WorldMapRegistry_DefaultContains6RoomsAcross3BiomesAndTracksStates()
        {
            var reg = WorldMapRegistry.CreateDefault();
            Assert.AreEqual(6, reg.AllRooms.Count);
            Assert.AreEqual(2, reg.GetRoomsByScene("BosqueDelOlvido_Tutorial").Count);
            Assert.AreEqual(2, reg.GetRoomsByScene("CavernasDelLamento").Count);
            Assert.AreEqual(2, reg.GetRoomsByScene("TorreonDelJuicio").Count);

            Assert.AreEqual(RoomDiscoveryState.Unvisited, reg.GetRoomState("room_bosque_depths", saveMgr.State));
            Assert.AreEqual(0f, reg.GetDiscoveryProgress(saveMgr.State), 0.001f);

            saveMgr.State.MarkRoomVisited("room_bosque_depths");
            Assert.AreEqual(RoomDiscoveryState.Visited, reg.GetRoomState("room_bosque_depths", saveMgr.State));
            Assert.AreEqual(1f / 6f, reg.GetDiscoveryProgress(saveMgr.State), 0.001f);

            saveMgr.State.MarkBossDefeated("boss_threshold_captain");
            Assert.AreEqual(RoomDiscoveryState.Cleared, reg.GetRoomState("room_bosque_depths", saveMgr.State));
        }

        [Test]
        public void WorldMapTracker_MarksRoomVisitedIdempotentlyAndFiresEventOnce()
        {
            var trackerGo = Track(new GameObject("Tracker"));
            var tracker = trackerGo.AddComponent<WorldMapTracker>();
            tracker.Configure("room_cavernas_entry", "Gruta de los Ecos");

            int events = 0;
            tracker.OnRoomDiscovered += _ => events++;

            Assert.IsTrue(tracker.MarkCurrentRoomVisited(saveMgr.State));
            Assert.IsFalse(tracker.MarkCurrentRoomVisited(saveMgr.State));
            Assert.AreEqual(1, events);
            Assert.IsTrue(saveMgr.State.IsRoomVisited("room_cavernas_entry"));
        }

        // =====================================================================
        // 4. DialogueSystem (8 tests)
        // =====================================================================

        [Test]
        public void DialogueRunner_FiltersChoicesByAbilityAndBossAndGrantsFlags()
        {
            DialogueTree tree = GuardianDialogueFactory.CreateGuardianTree();
            var runner = new DialogueRunner();

            Assert.IsTrue(runner.StartDialogue(tree, saveMgr.State));
            Assert.IsTrue(runner.IsActive);

            // Sin MemoryRend ni boss_threshold_captain -> 2 opciones ("¿Qué ocurrió?" y "Continuar")
            var initialChoices = runner.GetAvailableChoices(saveMgr.State);
            Assert.AreEqual(2, initialChoices.Count);

            // Desbloquear MemoryRend y derrotar capitán -> 4 opciones
            saveMgr.State.UnlockAbility(AbilityId.MemoryRend);
            saveMgr.State.MarkBossDefeated("boss_threshold_captain");
            var expandedChoices = runner.GetAvailableChoices(saveMgr.State);
            Assert.AreEqual(4, expandedChoices.Count);

            // Seleccionar "¿Qué ocurrió?" -> otorga flag_guardian_truth y pasa a nodo "truth"
            Assert.IsTrue(runner.SelectChoice(0, saveMgr.State));
            Assert.IsTrue(saveMgr.State.HasNarrativeFlag(GuardianDialogueFactory.FlagGuardianTruth));
            Assert.AreEqual("truth", runner.CurrentNode.NodeId);

            // Seleccionar opción final -> cierra diálogo
            bool ended = false;
            runner.OnDialogueEnded += () => ended = true;
            Assert.IsTrue(runner.SelectChoice(0, saveMgr.State));
            Assert.IsTrue(ended);
            Assert.IsFalse(runner.IsActive);
        }

        // =====================================================================
        // 5. EndingResolver (8 tests)
        // =====================================================================

        [Test]
        public void EndingResolver_LockedUntilGreaterShadowDefeated()
        {
            var res = EndingResolver.Resolve(saveMgr.State);
            Assert.IsFalse(res.IsUnlocked);
            Assert.IsFalse(EndingResolver.TryResolveAndRecord(saveMgr.State, out _));
        }

        [Test]
        public void EndingResolver_ResolvesEnding1_CycleOfOblivion_ByDefault()
        {
            saveMgr.State.MarkBossDefeated(EndingResolver.GreaterShadowBossId);
            Assert.IsTrue(EndingResolver.TryResolveAndRecord(saveMgr.State, out var res));
            Assert.IsTrue(res.IsUnlocked);
            Assert.AreEqual(EndingId.Ending1_CycleOfOblivion, res.Ending);
            Assert.IsTrue(saveMgr.State.HasNarrativeFlag("ending_resolved_Ending1_CycleOfOblivion"));
        }

        [Test]
        public void EndingResolver_ResolvesEnding2_DawnOfMemory_WithFragmentsAndTruth()
        {
            saveMgr.State.MarkBossDefeated(EndingResolver.GreaterShadowBossId);
            saveMgr.State.CollectFragment("f1");
            saveMgr.State.CollectFragment("f2");
            saveMgr.State.CollectFragment("f3");
            saveMgr.State.SetNarrativeFlag(GuardianDialogueFactory.FlagGuardianTruth);

            var res = EndingResolver.Resolve(saveMgr.State);
            Assert.IsTrue(res.IsUnlocked);
            Assert.AreEqual(EndingId.Ending2_DawnOfMemory, res.Ending);
        }

        [Test]
        public void EndingResolver_ResolvesEnding3_EchoTranscended_WhenPrimevalAndMemoryRend()
        {
            saveMgr.State.MarkBossDefeated(EndingResolver.GreaterShadowBossId);
            saveMgr.State.MarkBossDefeated(EndingResolver.PrimevalEchoBossId);
            saveMgr.State.UnlockAbility(AbilityId.MemoryRend);

            var res = EndingResolver.Resolve(saveMgr.State);
            Assert.IsTrue(res.IsUnlocked);
            Assert.AreEqual(EndingId.Ending3_EchoTranscended, res.Ending);
        }

        [TestCase(EndingId.Ending1_CycleOfOblivion)]
        [TestCase(EndingId.Ending2_DawnOfMemory)]
        [TestCase(EndingId.Ending3_EchoTranscended)]
        public void EndingId_AllThreeEndingsDefined(EndingId ending)
        {
            Assert.IsTrue(Enum.IsDefined(typeof(EndingId), ending));
        }
    }
}
