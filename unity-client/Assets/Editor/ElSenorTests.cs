using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor.Tests
{
    /// <summary>
    /// El Señor de Los Suelos — logic tests WITHOUT opening BorderCorridorScene
    /// (34.8 MB). The nightly state machine is exercised through the pure
    /// static EvaluateLocalFallback (no MonoBehaviour, no clock), the door
    /// keyholder window on a throwaway GameObject with an isolated
    /// temp-directory progression service, and the gold chain / "BLC" pendant
    /// by building a BobbleheadCharacter in EditMode.
    ///
    /// Coverage:
    ///   1. Night timeline (test anchor, PAID): off_stage -&gt; surface_entry -&gt;
    ///      descend -&gt; walk_to_nudo -&gt; wait (incl. last call at 270 s) -&gt;
    ///      walk_to_door -&gt; door_open_window (60 s) -&gt; return -&gt; ascend
    ///      -&gt; surface_departure -&gt; off_stage. UNPAID: after the wait he
    ///      returns straight from El Nudo and the door never opens.
    ///   2. First-night rule: first evaluated night key is the first night;
    ///      00:00–00:09:59 belongs to the previous night's key.
    ///   3. Manhole hash (FNV-1a of "YYYY-MM-DD" mod 4): explicit mapping for
    ///      2026-12-10..13; manhole_juarez_azucenas is never returned.
    ///   4. Surface-entry stuck recovery (&gt; 8 s without progress) and the
    ///      short east-only leg converging on manhole #4.
    ///   5. OpenByKeyholder opens without HasTunnelKey; the keyless player
    ///      cannot close it with ToggleDoor; the 60 s window closes itself.
    ///   6. Payment buys ONE crossing, never the key; per-night flag clears.
    ///   7. Config values (navy polo, gold chain, "BLC", 1.78 m) + Clone.
    ///   8. Pendant TextMesh reads "BLC" and the plate material has _EMISSION.
    ///   9. Test mode: EL_SENOR_TEST_MODE forces the first-night surface walk.
    ///
    /// NOT covered here (verified by running the migrate on Lorenzo's
    /// machine): the runtime spawn in BorderCorridorScene, the 23:50 live
    /// arrival, and the 30 s test-mode anchor set in Start().
    /// </summary>
    public class ElSenorTests
    {
        private static readonly DateTime TestAnchor = new DateTime(2026, 12, 10, 23, 50, 0);

        private ElSenorWorldStateDto EvalAt(double secondsAfterAnchor, bool isFirstNight = true, bool hasPaid = false)
        {
            return ElSenorPeripheralController.EvaluateLocalFallback(
                TestAnchor.AddSeconds(secondsAfterAnchor), isFirstNight, hasPaid, TestAnchor);
        }

        // -----------------------------------------------------------------
        // (a) State-machine transitions via the pure local fallback
        // -----------------------------------------------------------------

        [Test]
        public void ElSenorTimeline_BeforeAnchorIsOffStage()
        {
            ElSenorWorldStateDto dto = EvalAt(-1.0);
            Assert.AreEqual("off_stage", dto.presencePhase);
            Assert.IsFalse(dto.isPresentInScene, "Must not be present before 23:50.");
            Assert.IsFalse(dto.canInteract);
        }

        [Test]
        public void ElSenorTimeline_FirstNightSurfaceEntryWalksNorthThenEast()
        {
            ElSenorWorldStateDto dto = EvalAt(10.0);
            Assert.AreEqual("surface_entry", dto.presencePhase);
            Assert.IsTrue(dto.isPresentInScene);
            Assert.IsFalse(dto.canInteract, "No interaction during the surface walk.");
            // 10 s * 1.2 m/s = 12 m north from (3, -58.5).
            Assert.AreEqual(3.0f, dto.position.x, 0.01f);
            Assert.AreEqual(-46.5f, dto.position.z, 0.05f);
            Assert.AreEqual(0.15f, dto.position.y, 0.01f);
            Assert.AreEqual(1.2f, dto.currentSpeedMps, 0.001f);
            Assert.AreEqual(1f, dto.peripheralFadeFactor, 0.001f, "Fade is 1 once past Z = -55.5.");
        }

        [Test]
        public void ElSenorTimeline_SurfaceEntryFadesInAtSouthEdge()
        {
            ElSenorWorldStateDto atOrigin = EvalAt(0.0);
            Assert.AreEqual("surface_entry", atOrigin.presencePhase);
            Assert.AreEqual(0.02f, atOrigin.peripheralFadeFactor, 0.001f,
                "Fade is 0.02 at the south edge (Z = -58.5), mirroring El Riman.");
        }

        [Test]
        public void ElSenorTimeline_DescendWalkAndWait()
        {
            // Descend: 87.5 + 6 = 93.5 s, halfway down manhole #4
            // (surface (21.5, 0.15, 28) -> underground (21.15, -3.20, 27.02)).
            ElSenorWorldStateDto descend = EvalAt(93.5);
            Assert.AreEqual("descend_manhole", descend.presencePhase);
            Assert.AreEqual(21.325f, descend.position.x, 0.05f);
            Assert.AreEqual(-1.525f, descend.position.y, 0.05f);
            Assert.AreEqual(27.51f, descend.position.z, 0.05f);
            // Ladder heading follows the manhole delta (surface -> underground):
            // (-0.35, -0.98) normalized = (-0.336, -0.942); speed reads 0.
            Assert.AreEqual(-0.336f, descend.forwardHeading.x, 0.01f);
            Assert.AreEqual(-0.942f, descend.forwardHeading.z, 0.01f);
            Assert.AreEqual(0f, descend.currentSpeedMps, 0.001f, "Server reports 0 while on the ladder.");

            // Walk to Nudo: 99.5 + 5.5 = 105 s, 6.6 m along the #4 route
            // (0.98 m to Z=28, then west): x = 21.15 - 5.62 = 15.53.
            ElSenorWorldStateDto walk = EvalAt(105.0);
            Assert.AreEqual("walk_to_nudo", walk.presencePhase);
            Assert.AreEqual(15.53f, walk.position.x, 0.05f);
            Assert.AreEqual(28.0f, walk.position.z, 0.01f);
            Assert.AreEqual(-3.20f, walk.position.y, 0.01f);

            // Wait: 110.44 + 89.56 = 200 s, standing at El Nudo facing east.
            ElSenorWorldStateDto wait = EvalAt(200.0);
            Assert.AreEqual("wait_at_nudo", wait.presencePhase);
            Assert.IsTrue(wait.canInteract);
            Assert.IsTrue(wait.canPay, "Unpaid player can pay during the wait.");
            Assert.IsFalse(wait.isLastCallWindow, "Last call starts at 270 s of waiting.");
            Assert.AreEqual(9.0f, wait.position.x, 0.01f);
            Assert.AreEqual(28.0f, wait.position.z, 0.01f);
            Assert.AreEqual(1.0f, wait.forwardHeading.x, 0.01f);
            Assert.AreEqual(89.56f, wait.waitElapsedSeconds, 0.1f);
            Assert.AreEqual(210.44f, wait.waitRemainingSeconds, 0.1f);
        }

        [Test]
        public void ElSenorTimeline_LastCallStartsAt270SecondsOfWaiting()
        {
            ElSenorWorldStateDto before = EvalAt(375.0); // 264.56 s of waiting
            Assert.IsFalse(before.isLastCallWindow);

            ElSenorWorldStateDto atCall = EvalAt(385.0); // 274.56 s of waiting
            Assert.AreEqual("wait_at_nudo", atCall.presencePhase);
            Assert.IsTrue(atCall.isLastCallWindow, "Last call must be active at >= 270 s of waiting.");
            Assert.AreEqual(274.56f, atCall.waitElapsedSeconds, 0.1f);
        }

        [Test]
        public void ElSenorTimeline_PaidPlayerCannotPayAgain()
        {
            ElSenorWorldStateDto dto = EvalAt(200.0, hasPaid: true);
            Assert.AreEqual("wait_at_nudo", dto.presencePhase);
            Assert.IsTrue(dto.canInteract, "A paid player can still talk.");
            Assert.IsTrue(dto.hasPaidSenor);
            Assert.IsFalse(dto.canPay, "A paid player must not see the Pay button again.");
        }

        [Test]
        public void ElSenorTimeline_DoorWindowReturnAscendDeparture()
        {
            // Paid night only: the door phases exist only when hasPaidSenor.
            // Walk to door: 410.44 + 4.56 = 415 s.
            ElSenorWorldStateDto walkDoor = EvalAt(415.0, hasPaid: true);
            Assert.AreEqual("walk_to_door", walkDoor.presencePhase);
            Assert.IsTrue(walkDoor.canInteract);

            // Door window: 420.44 + 9.56 = 430 s, standing at (20, -3.20, 28.2).
            ElSenorWorldStateDto window = EvalAt(430.0, hasPaid: true);
            Assert.AreEqual("door_open_window", window.presencePhase);
            Assert.IsTrue(window.canInteract);
            Assert.AreEqual(20.0f, window.position.x, 0.01f);
            Assert.AreEqual(28.2f, window.position.z, 0.01f);
            Assert.AreEqual(1.0f, window.forwardHeading.z, 0.01f, "Must face north, toward the door.");
            Assert.AreEqual(50.44f, window.doorWindowRemainingSeconds, 0.1f);

            // Return (480.44–500.55), ascend (500.55–512.55) and surface
            // departure (512.55–600.05), then off_stage.
            Assert.AreEqual("door_close_and_return", EvalAt(490.0, hasPaid: true).presencePhase);
            Assert.AreEqual("ascend_manhole", EvalAt(507.0, hasPaid: true).presencePhase);
            ElSenorWorldStateDto departure = EvalAt(550.0, hasPaid: true);
            Assert.AreEqual("surface_departure", departure.presencePhase);
            Assert.IsTrue(departure.isPresentInScene);
            ElSenorWorldStateDto off = EvalAt(610.0, hasPaid: true);
            Assert.AreEqual("off_stage", off.presencePhase);
            Assert.IsFalse(off.isPresentInScene, "Must despawn after the departure walk.");
        }

        [Test]
        public void ElSenorTimeline_UnpaidPlayerNeverGetsDoorWindow()
        {
            // Unpaid: the wait ends at 410.44 s and he returns straight from
            // El Nudo (return 10.94 s, ascend, departure, off_stage). The door
            // phases have zero duration, exactly like the server.
            ElSenorWorldStateDto returning = EvalAt(415.0);
            Assert.AreEqual("door_close_and_return", returning.presencePhase,
                "Unpaid, there is no walk_to_door phase after the wait.");
            // 4.56 s into the return: 5.47 m EAST from El Nudo along Z = 28,
            // back toward the entry manhole #4 at x = 21.15. The return route
            // is the underground route reversed (El Nudo -> manhole), so x
            // GROWS from 9.0; the earlier "west" reading was a sign error.
            Assert.AreEqual(14.47f, returning.position.x, 0.05f);
            Assert.AreEqual(28.0f, returning.position.z, 0.01f);
            Assert.IsFalse(returning.canInteract, "No interaction while leaving unpaid.");

            Assert.AreEqual("ascend_manhole", EvalAt(425.0).presencePhase);
            Assert.AreEqual("surface_departure", EvalAt(450.0).presencePhase);
            ElSenorWorldStateDto off = EvalAt(530.0);
            Assert.AreEqual("off_stage", off.presencePhase);
            Assert.IsFalse(off.isPresentInScene, "Unpaid night ends earlier (no door trip).");

            // And he never enters walk_to_door / door_open_window unpaid:
            // sample the whole post-wait span.
            for (double t = 411.0; t <= 520.0; t += 7.0)
            {
                string phase = EvalAt(t).presencePhase;
                Assert.AreNotEqual("walk_to_door", phase, $"Unpaid must never walk to the door (t={t}).");
                Assert.AreNotEqual("door_open_window", phase, $"Unpaid must never open the door (t={t}).");
            }
        }

        [Test]
        public void ElSenorTimeline_LaterNightFadesInAtHashedManhole()
        {
            DateTime night2 = new DateTime(2026, 12, 11, 23, 50, 1);
            ElSenorWorldStateDto arrival = ElSenorPeripheralController.EvaluateLocalFallback(
                night2, false, false, null);
            Assert.AreEqual("surface_arrival", arrival.presencePhase, "Later nights fade in, no surface walk.");
            Assert.AreEqual("manhole_gardenias_east", arrival.entryManholeId, "2026-12-11 hashes to gardenias_east.");
            Assert.IsFalse(arrival.isFirstNight);
            Assert.Greater(arrival.peripheralFadeFactor, 0f);
            Assert.Less(arrival.peripheralFadeFactor, 1f);

            ElSenorWorldStateDto descend = ElSenorPeripheralController.EvaluateLocalFallback(
                new DateTime(2026, 12, 11, 23, 50, 9), false, false, null);
            Assert.AreEqual("descend_manhole", descend.presencePhase, "3 s fade + 6 s of the 12 s descent.");
        }

        // -----------------------------------------------------------------
        // First-night rule + manhole hash (e)
        // -----------------------------------------------------------------

        [Test]
        public void ElSenorFirstNight_FirstEvaluatedDateIsFirstNight()
        {
            ElSenorPeripheralController.ResetFallbackNightTrackingForTesting();
            Assert.IsTrue(ElSenorPeripheralController.ResolveIsFirstNight("2026-12-10", false));
            Assert.IsTrue(ElSenorPeripheralController.ResolveIsFirstNight("2026-12-10", false),
                "Same date stays the first night within one process.");
            Assert.IsFalse(ElSenorPeripheralController.ResolveIsFirstNight("2026-12-11", false),
                "A later date is never the first night.");
            ElSenorPeripheralController.ResetFallbackNightTrackingForTesting();
        }

        [Test]
        public void ElSenorNightKey_MidnightBelongsToPreviousNight()
        {
            Assert.AreEqual("2026-12-10", ElSenorPeripheralController.DeriveNightKey(new DateTime(2026, 12, 11, 0, 5, 0)),
                "00:05 still belongs to the previous night.");
            Assert.AreEqual("2026-12-11", ElSenorPeripheralController.DeriveNightKey(new DateTime(2026, 12, 11, 0, 10, 0)),
                "00:10 starts a new night key.");
            Assert.AreEqual("2026-12-11", ElSenorPeripheralController.DeriveNightKey(new DateTime(2026, 12, 11, 23, 55, 0)));

            // A paid visit via #2 on 2026-12-13 runs past midnight: at 00:00:15
            // on 12-14 he is still ascending (615 s after the 23:50 anchor),
            // not off_stage — the fallback must use the night key, not the date.
            ElSenorWorldStateDto dto = ElSenorPeripheralController.EvaluateLocalFallback(
                new DateTime(2026, 12, 14, 0, 0, 15), false, true, null);
            Assert.AreEqual("manhole_mariscal_azucenas", dto.entryManholeId);
            Assert.AreEqual("ascend_manhole", dto.presencePhase);
            Assert.IsTrue(dto.isPresentInScene);
        }

        [Test]
        public void ElSenorManholeHash_Mapping2026_12_10_To_13()
        {
            // FNV-1a 32-bit of the ASCII date, mod 4 — must match the TS server.
            Assert.AreEqual("manhole_mariscal_gardenias", ElSenorPeripheralController.ResolveEntryManholeId("2026-12-10"));
            Assert.AreEqual("manhole_gardenias_east", ElSenorPeripheralController.ResolveEntryManholeId("2026-12-11"));
            Assert.AreEqual("manhole_azucenas_east", ElSenorPeripheralController.ResolveEntryManholeId("2026-12-12"));
            Assert.AreEqual("manhole_mariscal_azucenas", ElSenorPeripheralController.ResolveEntryManholeId("2026-12-13"));
            // Same date -> same manhole (deterministic).
            Assert.AreEqual(
                ElSenorPeripheralController.ResolveEntryManholeId("2026-12-11"),
                ElSenorPeripheralController.ResolveEntryManholeId("2026-12-11"));
        }

        [Test]
        public void ElSenorManholeHash_JuarezAzucenasIsNeverReturned()
        {
            for (int day = 1; day <= 31; day++)
            {
                string date = $"2026-12-{day:00}";
                string manhole = ElSenorPeripheralController.ResolveEntryManholeId(date);
                Assert.AreNotEqual(ElSenorPeripheralController.ExcludedManholeId, manhole,
                    $"Excluded manhole must never be returned ({date}).");
                Assert.Contains(manhole, ElSenorPeripheralController.EntryManholeIdsInHashOrder);
            }
        }

        // -----------------------------------------------------------------
        // Surface-entry stuck recovery
        // -----------------------------------------------------------------

        [Test]
        public void ElSenorStuckRecovery_TriggersOnlyAfter8Seconds()
        {
            Assert.IsFalse(ElSenorPeripheralController.ShouldTriggerSurfaceEntryStuckRecovery(0f));
            Assert.IsFalse(ElSenorPeripheralController.ShouldTriggerSurfaceEntryStuckRecovery(8.0f),
                "Exactly 8 s is not yet stuck (strictly greater).");
            Assert.IsTrue(ElSenorPeripheralController.ShouldTriggerSurfaceEntryStuckRecovery(8.01f));
        }

        [Test]
        public void ElSenorStuckRecovery_ShortLegConvergesOnManhole4()
        {
            Vector3 start = ElSenorPeripheralController.SampleSurfaceEntryPosition(0f, true, out Vector3 heading);
            Assert.AreEqual(3.0f, start.x, 0.01f, "Short leg starts at the recovery point.");
            Assert.AreEqual(0.15f, start.y, 0.01f);
            Assert.AreEqual(28.0f, start.z, 0.01f);
            Assert.AreEqual(1.0f, heading.x, 0.01f, "Short leg heads east.");

            Vector3 end = ElSenorPeripheralController.SampleSurfaceEntryPosition(15.42f, true, out _);
            Assert.AreEqual(21.50f, end.x, 0.01f, "Short leg ends at manhole #4, same as the full walk.");
            Assert.AreEqual(0.15f, end.y, 0.01f);
            Assert.AreEqual(28.0f, end.z, 0.01f);
        }

        // -----------------------------------------------------------------
        // (b) Door keyholder window (no key required, keyless player cannot close)
        // -----------------------------------------------------------------

        private GameObject doorGo;
        private SewerTunnelDoorController door;
        private PlayerProgressionService service;
        private string tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            tempSaveDir = Path.Combine(Path.GetTempPath(), "ElSenorTests_" + Guid.NewGuid().ToString("N"));
            service = new PlayerProgressionService(new LocalProgressionStorage(tempSaveDir));

            doorGo = new GameObject("SewerTunnel_Door_Test_ElSenor");
            door = doorGo.AddComponent<SewerTunnelDoorController>();
            door.SetProgressionServiceForTesting(service);
        }

        [TearDown]
        public void TearDown()
        {
            if (doorGo != null) UnityEngine.Object.DestroyImmediate(doorGo);
            doorGo = null;
            door = null;
            service = null;
            try
            {
                if (!string.IsNullOrEmpty(tempSaveDir) && Directory.Exists(tempSaveDir))
                {
                    Directory.Delete(tempSaveDir, true);
                }
            }
            catch (IOException) { /* temp-dir cleanup is best effort */ }
        }

        [Test]
        public void ElSenorDoor_OpenByKeyholderNeedsNoKey()
        {
            Assert.IsFalse(service.HasTunnelKey, "Test service must start without the key.");
            Assert.IsTrue(door.IsLocked, "Door must be locked for a keyless player.");

            door.OpenByKeyholder();

            Assert.IsTrue(door.IsOpen, "OpenByKeyholder must open the door without the key.");
            Assert.IsTrue(door.IsOpenByKeyholder);
            Assert.AreEqual(60f, door.KeyholderWindowRemainingSeconds, 0.01f);
            Assert.IsFalse(service.HasTunnelKey, "Opening by keyholder must NOT grant the key.");
            Assert.IsFalse(service.IsSewerTunnelDoorOpened,
                "Keyholder open is runtime-only and must NOT persist in progression.");
        }

        [Test]
        public void ElSenorDoor_KeylessPlayerCannotCloseKeyholderDoor()
        {
            door.OpenByKeyholder();
            Assert.IsTrue(door.IsOpen);

            door.ToggleDoor(); // Locked: thunk, no state change.

            Assert.IsTrue(door.IsOpen, "ToggleDoor without the key must NOT close El Señor's door.");
            Assert.IsTrue(door.IsOpenByKeyholder);
        }

        [Test]
        public void ElSenorDoor_WindowClosesItselfAfter60Seconds()
        {
            door.OpenByKeyholder();

            door.TickKeyholderWindow(59.9f);
            Assert.IsTrue(door.IsOpen, "Door must stay open at 59.9 s.");

            door.TickKeyholderWindow(0.2f);
            Assert.IsFalse(door.IsOpen, "Door must close itself once the 60 s window expires.");
            Assert.IsFalse(door.IsOpenByKeyholder);
            Assert.AreEqual(0f, door.KeyholderWindowRemainingSeconds, 0.01f);
        }

        [Test]
        public void ElSenorDoor_CloseByKeyholderNeverClosesPlayerDoor()
        {
            service.RecordTunnelKeyAcquired(autoSave: false);
            door.ToggleDoor();
            Assert.IsTrue(door.IsOpen, "Player with the key opens the door.");
            Assert.IsFalse(door.IsOpenByKeyholder);

            door.CloseByKeyholder();

            Assert.IsTrue(door.IsOpen, "CloseByKeyholder must not close a door the player opened.");
        }

        [Test]
        public void ElSenorDoor_PlayerWithKeyClosingEndsKeyholderWindow()
        {
            service.RecordTunnelKeyAcquired(autoSave: false);
            door.OpenByKeyholder();
            Assert.IsTrue(door.IsOpenByKeyholder);

            door.ToggleDoor(); // Player closes it with the key.

            Assert.IsFalse(door.IsOpen);
            Assert.IsFalse(door.IsOpenByKeyholder, "Player close must cancel the keyholder window.");
            Assert.AreEqual(0f, door.KeyholderWindowRemainingSeconds, 0.01f);
        }

        // -----------------------------------------------------------------
        // Payment: one crossing, never the key
        // -----------------------------------------------------------------

        [Test]
        public void ElSenorPayment_BuysOneCrossingNeverTheKey()
        {
            Assert.IsFalse(service.HasPaidSenor, "HasPaidSenor must start false.");
            Assert.IsFalse(service.HasTunnelKey);

            bool changed = service.RecordSenorPaymentSimulated(autoSave: false);
            Assert.IsTrue(changed, "First payment must report a change.");
            Assert.IsTrue(service.HasPaidSenor);
            Assert.IsFalse(service.HasTunnelKey, "Payment must NEVER grant the tunnel key.");
            Assert.IsTrue(service.HasMilestone(ProgressionIds.MilestoneElSenorPaid),
                "Payment records the milestone:el-senor-paid history.");

            Assert.IsFalse(service.RecordSenorPaymentSimulated(autoSave: false),
                "Paying twice in one night must be idempotent.");
            Assert.IsTrue(service.HasPaidSenor);

            bool cleared = service.ClearSenorPayment(autoSave: false);
            Assert.IsTrue(cleared, "Clearing an existing payment must report a change.");
            Assert.IsFalse(service.HasPaidSenor, "Payment flag clears for the next night.");
            Assert.IsFalse(service.HasTunnelKey);
            Assert.IsTrue(service.HasMilestone(ProgressionIds.MilestoneElSenorPaid),
                "Clearing the nightly flag must keep the permanent milestone history.");
            Assert.IsFalse(service.ClearSenorPayment(autoSave: false),
                "Clearing twice must be idempotent.");
        }

        [Test]
        public void ElSenorPayment_FlagSurvivesDeepClone()
        {
            service.RecordSenorPaymentSimulated(autoSave: false);
            ProgressionSaveData clone = service.CurrentData.DeepClone();
            Assert.IsTrue(clone.evolving.hasPaidSenor, "hasPaidSenor must survive DeepClone.");
            clone.evolving.hasPaidSenor = false;
            Assert.IsTrue(service.HasPaidSenor, "Mutating the clone must not affect the live state.");
        }

        // -----------------------------------------------------------------
        // (c)(d) Config values, Clone, gold chain + "BLC" pendant
        // -----------------------------------------------------------------

        [Test]
        public void ElSenorConfig_ValuesMatchDesign()
        {
            BobbleheadConfig config = BobbleheadConfig.CreateElSenorDeLosSuelosConfig();
            Assert.AreEqual(1.78f, config.totalHeight, 0.001f);
            Assert.AreEqual(new Color(0.08f, 0.14f, 0.38f), config.outerwearColor,
                "Polo must be dark navy (0.08, 0.14, 0.38).");
            Assert.AreEqual(BobbleheadConfig.EL_SENOR_POLO_COLOR, config.outerwearColor);
            Assert.IsTrue(config.hasGoldChain);
            Assert.AreEqual("BLC", config.pendantText);
            Assert.AreEqual(BobbleheadFacialHair.SubtleStubble, config.facialHair, "Light stubble, not a beard.");
            Assert.AreEqual(BobbleheadHeadwearType.None, config.headwear, "No hat.");
            Assert.AreEqual(BobbleheadHairType.CasualShort, config.hairStyle, "Short hair.");
            Assert.AreEqual(BobbleheadBodyPresentation.Masculine, config.bodyPresentation);
        }

        [Test]
        public void ElSenorConfig_CloneCopiesChainFields()
        {
            BobbleheadConfig config = BobbleheadConfig.CreateElSenorDeLosSuelosConfig();
            BobbleheadConfig clone = config.Clone();
            Assert.IsTrue(clone.hasGoldChain, "Clone must copy hasGoldChain.");
            Assert.AreEqual("BLC", clone.pendantText, "Clone must copy pendantText.");
            Assert.AreEqual(config.chainColor, clone.chainColor, "Clone must copy chainColor.");
            Assert.AreEqual(config.outerwearColor, clone.outerwearColor);
        }

        [Test]
        public void ElSenorPendant_TextMeshReadsBLCAndPlateIsEmissive()
        {
            GameObject go = new GameObject("Bobblehead_ElSenor_Test");
            try
            {
                BobbleheadCharacter character = go.AddComponent<BobbleheadCharacter>();
                character.Initialize(BobbleheadConfig.CreateElSenorDeLosSuelosConfig());

                TextMesh[] texts = go.GetComponentsInChildren<TextMesh>(true);
                TextMesh pendantText = null;
                foreach (TextMesh tm in texts)
                {
                    if (tm != null && tm.text == "BLC")
                    {
                        pendantText = tm;
                        break;
                    }
                }
                Assert.IsNotNull(pendantText, "A TextMesh reading \"BLC\" must exist (pendant).");
                Assert.AreEqual(32, pendantText.fontSize);
                Assert.AreEqual(0.02f, pendantText.characterSize, 0.001f);
                Assert.AreEqual(Color.black, pendantText.color, "Pendant text must be black on emissive gold.");

                Transform plate = go.transform.Find("Avatar_Visual_Root/Pelvis/Torso/Gold_Pendant_Plate");
                Assert.IsNotNull(plate, "Gold_Pendant_Plate must exist under Torso.");
                MeshRenderer plateRenderer = plate.GetComponent<MeshRenderer>();
                Assert.IsNotNull(plateRenderer);
                Material plateMat = plateRenderer.sharedMaterial;
                Assert.IsNotNull(plateMat);
                Assert.IsTrue(plateMat.IsKeywordEnabled("_EMISSION"),
                    "Pendant plate material must have _EMISSION enabled (legibility in the dark sewer).");
                Color emission = plateMat.GetColor("_EmissionColor");
                Assert.AreEqual(0.35f, emission.r, 0.01f);
                Assert.AreEqual(0.26f, emission.g, 0.01f);
                Assert.AreEqual(0.05f, emission.b, 0.01f);

                Transform torus = go.transform.Find("Avatar_Visual_Root/Pelvis/Torso/Gold_Chain_Torus");
                Assert.IsNotNull(torus, "Gold_Chain_Torus must exist under Torso.");
                MeshFilter torusFilter = torus.GetComponent<MeshFilter>();
                Assert.IsNotNull(torusFilter);
                Assert.IsNotNull(torusFilter.sharedMesh, "Torus mesh must be generated.");
                Assert.Greater(torusFilter.sharedMesh.vertexCount, 0, "Torus mesh must have vertices.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        // -----------------------------------------------------------------
        // (f) Test mode
        // -----------------------------------------------------------------

        [Test]
        public void ElSenorTestMode_ForcesFirstNightSurfaceWalk()
        {
            Assert.IsTrue(ElSenorPeripheralController.EL_SENOR_TEST_MODE,
                "TEMPORAL test mode must be on (remove before merge).");

            // Test anchor + 5 s with isFirstNight=false passed in: test mode
            // still forces the first-night surface walk.
            ElSenorWorldStateDto testDto = ElSenorPeripheralController.EvaluateLocalFallback(
                TestAnchor.AddSeconds(5.0), false, false, TestAnchor);
            Assert.IsTrue(testDto.testMode);
            Assert.IsTrue(testDto.isFirstNight, "Test mode forces isFirstNight = true.");
            Assert.AreEqual("surface_entry", testDto.presencePhase);

            // Same civil time WITHOUT a test anchor is a later night: fade-in.
            // 1 s into the 3 s surface-arrival fade (at +5 s the fade is done
            // and he is already descending the manhole).
            ElSenorWorldStateDto liveDto = ElSenorPeripheralController.EvaluateLocalFallback(
                new DateTime(2026, 12, 11, 23, 50, 1), false, false, null);
            Assert.IsFalse(liveDto.testMode);
            Assert.AreEqual("surface_arrival", liveDto.presencePhase);
        }
    }
}
