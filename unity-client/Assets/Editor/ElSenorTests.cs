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
    ///   9. Test mode: EL_SENOR_TEST_MODE defaults to false for production;
    ///      explicit testAnchorLocal forces the first-night surface walk.
    ///
    /// NOT covered here (verified by running the migrate on Lorenzo's
    /// machine): the runtime spawn in BorderCorridorScene, the 23:50 live
    /// arrival, and the 30 s test-mode anchor set in Start().
    /// </summary>
    public class ElSenorTests
    {
        private static readonly DateTime TestAnchor = new DateTime(2026, 12, 10, 23, 50, 0);
        private const int FirstNightManholeIndex = 2; // manhole_gardenias_east

        private struct TimelineOffsets
        {
            public double SurfaceWalkSeconds;
            public double WalkToNudoSeconds;
            public double DoorWalkSeconds;
            public double ReturnSeconds;
            public double SurfaceEnd;
            public double DescendEnd;
            public double WalkEnd;
            public double WaitEnd;
            public double DoorWalkEnd;
            public double DoorWindowEnd;
            public double ReturnEnd;
            public double AscendEnd;
            public double DepartEnd;
        }

        private static float PolylineLength(Vector3[] waypoints)
        {
            float total = 0f;
            for (int i = 0; i < waypoints.Length - 1; i++)
            {
                total += Vector3.Distance(waypoints[i], waypoints[i + 1]);
            }
            return total;
        }

        private static TimelineOffsets ComputeTimelineOffsets(int entryIndex, bool isFirstNight, bool hasPaid)
        {
            double v = ElSenorPeripheralController.WalkSpeedMps;
            double surfaceWalk = PolylineLength(ElSenorPeripheralController.FirstNightSurfaceRoute) / v;
            double walkToNudo = PolylineLength(ElSenorPeripheralController.UndergroundRoutesToNudo[entryIndex]) / v;
            double doorWalk = PolylineLength(ElSenorPeripheralController.DoorApproachRoute) / v;
            double returnWalk = PolylineLength(ElSenorPeripheralController.BuildDoorReturnRoute(entryIndex, hasPaid)) / v;
            double surfaceDur = isFirstNight ? surfaceWalk : ElSenorPeripheralController.SurfaceArrivalFadeSeconds;
            double departDur = isFirstNight ? surfaceWalk : ElSenorPeripheralController.SurfaceDepartureFadeSeconds;

            double tSurfaceEnd = surfaceDur;
            double tDescendEnd = tSurfaceEnd + ElSenorPeripheralController.DescendAscendSeconds;
            double tWalkEnd = tDescendEnd + walkToNudo;
            double tWaitEnd = tWalkEnd + ElSenorPeripheralController.WaitSeconds;
            double tDoorWalkEnd = hasPaid ? tWaitEnd + doorWalk : tWaitEnd;
            double tDoorWindowEnd = hasPaid ? tDoorWalkEnd + ElSenorPeripheralController.DoorWindowSeconds : tWaitEnd;
            double tReturnEnd = tDoorWindowEnd + returnWalk;
            double tAscendEnd = tReturnEnd + ElSenorPeripheralController.DescendAscendSeconds;
            double tDepartEnd = tAscendEnd + departDur;

            return new TimelineOffsets
            {
                SurfaceWalkSeconds = surfaceWalk,
                WalkToNudoSeconds = walkToNudo,
                DoorWalkSeconds = doorWalk,
                ReturnSeconds = returnWalk,
                SurfaceEnd = tSurfaceEnd,
                DescendEnd = tDescendEnd,
                WalkEnd = tWalkEnd,
                WaitEnd = tWaitEnd,
                DoorWalkEnd = tDoorWalkEnd,
                DoorWindowEnd = tDoorWindowEnd,
                ReturnEnd = tReturnEnd,
                AscendEnd = tAscendEnd,
                DepartEnd = tDepartEnd
            };
        }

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
        public void ElSenorTimeline_FirstNightSurfaceEntryWalksSidewalksClearOfArch4Fence()
        {
            TimelineOffsets offsets = ComputeTimelineOffsets(FirstNightManholeIndex, isFirstNight: true, hasPaid: false);
            double sampleSec = Math.Min(10.0, offsets.SurfaceWalkSeconds * 0.25);
            ElSenorWorldStateDto dto = EvalAt(sampleSec);
            Assert.AreEqual("surface_entry", dto.presencePhase);
            Assert.IsTrue(dto.isPresentInScene);
            Assert.IsFalse(dto.canInteract, "No interaction during the surface walk.");
            float expectedZ = ElSenorPeripheralController.FirstNightSurfaceEntry.z + (float)(sampleSec * ElSenorPeripheralController.WalkSpeedMps);
            Assert.AreEqual(ElSenorPeripheralController.FirstNightSurfaceEntry.x, dto.position.x, 0.01f);
            Assert.AreEqual(expectedZ, dto.position.z, 0.05f);
            Assert.AreEqual(0.20f, dto.position.y, 0.01f);
            Assert.AreEqual(ElSenorPeripheralController.WalkSpeedMps, dto.currentSpeedMps, 0.001f);
            Assert.AreEqual(1f, dto.peripheralFadeFactor, 0.001f, "Fade is 1 once 3 m past south entry.");

            // Verify every point along the entire surface route stays strictly clear of:
            // - Bollard_EastAzucenas_Corner_1..3 (outermost at (8.78, -28.44))
            // - Arch4_Diagonal_Closure_Barriers (runs from (6.95, 24.50) to (8.00, 40.80))
            // - Carlos NPC at (10.50, 0.00)
            Vector2 cornerBollard3 = new Vector2(8.78f, -28.44f);
            for (double t = 0.0; t <= offsets.SurfaceWalkSeconds - 0.1; t += 1.0)
            {
                ElSenorWorldStateDto sample = EvalAt(t);
                Assert.GreaterOrEqual(sample.position.x, 9.64f,
                    $"Surface route must stay on unobstructed East Sidewalk (X >= 9.65), clear of corner bollards and Arch 4 fence (t={t}).");
                float distToBollard = Vector2.Distance(new Vector2(sample.position.x, sample.position.z), cornerBollard3);
                Assert.GreaterOrEqual(distToBollard, 0.80f,
                    $"Surface route must clear Bollard_EastAzucenas_Corner_3 by >= 0.80 m (t={t}).");
                if (sample.position.z > 23.5f)
                {
                    Assert.GreaterOrEqual(sample.position.x, 21.40f,
                        $"Must stay on Calle Gardenias South Sidewalk until opposite Manhole #4 (t={t}).");
                }
            }
        }

        [Test]
        public void ElSenorTimeline_SurfaceEntryFadesInAtSouthEdge()
        {
            ElSenorWorldStateDto atOrigin = EvalAt(0.0);
            Assert.AreEqual("surface_entry", atOrigin.presencePhase);
            Assert.AreEqual(0.02f, atOrigin.peripheralFadeFactor, 0.001f,
                "Fade is 0.02 at the south edge (FirstNightSurfaceEntry), mirroring El Riman.");
        }

        [Test]
        public void ElSenorTimeline_DescendWalkAndWaitOnCircularPlatform()
        {
            TimelineOffsets offsets = ComputeTimelineOffsets(FirstNightManholeIndex, isFirstNight: true, hasPaid: false);

            // Descend: ~68.75% through descent — climbing down real iron ladder inside brick chimney.
            ElSenorWorldStateDto descend = EvalAt(offsets.SurfaceEnd + ElSenorPeripheralController.DescendAscendSeconds * 0.6875);
            Assert.AreEqual("descend_manhole", descend.presencePhase);
            Assert.AreEqual(21.15f, descend.position.x, 0.05f, "Must climb inside Manhole #4 hollow brick chimney X.");
            Assert.AreEqual(-1.83f, descend.position.y, 0.12f);
            Assert.AreEqual(26.91f, descend.position.z, 0.05f, "Must climb inside Manhole #4 hollow brick chimney Z.");
            Assert.AreEqual(-1.0f, descend.forwardHeading.z, 0.05f, "Must face South toward the wall-bolted iron ladder rungs.");
            Assert.AreEqual(0f, descend.currentSpeedMps, 0.001f, "Server reports 0 while on the ladder.");

            // Walk to La Cisterna: 6.25 s into walk_to_nudo, walking west on dry South walkway.
            ElSenorWorldStateDto walk = EvalAt(offsets.DescendEnd + 6.25);
            Assert.AreEqual("walk_to_nudo", walk.presencePhase);
            Assert.AreEqual(13.65f, walk.position.x, 0.10f);
            Assert.AreEqual(26.90f, walk.position.z, 0.10f);
            Assert.AreEqual(-3.20f, walk.position.y, 0.01f);

            // Wait: 26.01 s into wait_at_nudo, standing on the La Cisterna circular platform (2.15, -6.08, 28.00) facing SW.
            double waitElapsed = 26.01;
            ElSenorWorldStateDto wait = EvalAt(offsets.WalkEnd + waitElapsed);
            Assert.AreEqual("wait_at_nudo", wait.presencePhase);
            Assert.IsTrue(wait.canInteract);
            Assert.IsTrue(wait.canPay, "Unpaid player can pay during the wait.");
            Assert.IsFalse(wait.isLastCallWindow, "Last call starts at 45 s of waiting.");
            Assert.AreEqual(2.15f, wait.position.x, 0.01f);
            Assert.AreEqual(-6.08f, wait.position.y, 0.01f, "Must wait on the lower circular platform at Y = -6.08.");
            Assert.AreEqual(28.0f, wait.position.z, 0.01f);
            Assert.Less(wait.forwardHeading.x, -0.5f, "Must face SW toward the staircase.");
            Assert.Less(wait.forwardHeading.z, -0.5f, "Must face SW toward the staircase.");
            Assert.AreEqual((float)waitElapsed, wait.waitElapsedSeconds, 0.15f);
            Assert.AreEqual((float)(ElSenorPeripheralController.WaitSeconds - waitElapsed), wait.waitRemainingSeconds, 0.15f);
        }

        [Test]
        public void ElSenorTimeline_LastCallStartsAtLastCallThreshold()
        {
            TimelineOffsets offsets = ComputeTimelineOffsets(FirstNightManholeIndex, isFirstNight: true, hasPaid: false);
            double beforeThreshold = ElSenorPeripheralController.LastCallAtWaitSeconds - 3.99;
            double afterThreshold = ElSenorPeripheralController.LastCallAtWaitSeconds + 6.01;

            ElSenorWorldStateDto before = EvalAt(offsets.WalkEnd + beforeThreshold);
            Assert.IsFalse(before.isLastCallWindow);

            ElSenorWorldStateDto atCall = EvalAt(offsets.WalkEnd + afterThreshold);
            Assert.AreEqual("wait_at_nudo", atCall.presencePhase);
            Assert.IsTrue(atCall.isLastCallWindow, "Last call must be active at >= 45 s of waiting.");
            Assert.AreEqual((float)afterThreshold, atCall.waitElapsedSeconds, 0.15f);
        }

        [Test]
        public void ElSenorTimeline_PaidPlayerCannotPayAgain()
        {
            TimelineOffsets offsets = ComputeTimelineOffsets(FirstNightManholeIndex, isFirstNight: true, hasPaid: true);
            ElSenorWorldStateDto dto = EvalAt(offsets.WalkEnd + 26.01, hasPaid: true);
            Assert.AreEqual("wait_at_nudo", dto.presencePhase);
            Assert.IsTrue(dto.canInteract, "A paid player can still talk.");
            Assert.IsTrue(dto.hasPaidSenor);
            Assert.IsFalse(dto.canPay, "A paid player must not see the Pay button again.");
        }

        [Test]
        public void ElSenorTimeline_DoorWindowReturnAscendDeparture()
        {
            // Paid night only: the door phases exist only when hasPaidSenor.
            TimelineOffsets offsets = ComputeTimelineOffsets(FirstNightManholeIndex, isFirstNight: true, hasPaid: true);

            // Walk to door: climbs SW stairs + balcony to door.
            ElSenorWorldStateDto walkDoor = EvalAt(offsets.WaitEnd + offsets.DoorWalkSeconds * 0.35, hasPaid: true);
            Assert.AreEqual("walk_to_door", walkDoor.presencePhase);
            Assert.IsTrue(walkDoor.canInteract);

            // Door window: standing on dry North walkway at (20, -3.20, 28.95).
            double windowElapsed = 9.23;
            ElSenorWorldStateDto window = EvalAt(offsets.DoorWalkEnd + windowElapsed, hasPaid: true);
            Assert.AreEqual("door_open_window", window.presencePhase);
            Assert.IsTrue(window.canInteract);
            Assert.AreEqual(20.0f, window.position.x, 0.01f);
            Assert.AreEqual(28.95f, window.position.z, 0.01f);
            Assert.AreEqual(1.0f, window.forwardHeading.z, 0.01f, "Must face north, toward the door.");
            Assert.AreEqual((float)(ElSenorPeripheralController.DoorWindowSeconds - windowElapsed), window.doorWindowRemainingSeconds, 0.15f);

            // Return, ascend, surface departure, off_stage.
            Assert.AreEqual("door_close_and_return", EvalAt(offsets.DoorWindowEnd + offsets.ReturnSeconds * 0.40, hasPaid: true).presencePhase);
            ElSenorWorldStateDto ascend = EvalAt(offsets.ReturnEnd + ElSenorPeripheralController.DescendAscendSeconds * 0.45, hasPaid: true);
            Assert.AreEqual("ascend_manhole", ascend.presencePhase);
            Assert.AreEqual(21.15f, ascend.position.x, 0.05f, "Must ascend inside Manhole #4 brick chimney, not through vault ceiling.");
            Assert.AreEqual(26.91f, ascend.position.z, 0.05f);
            Assert.AreEqual(-1.0f, ascend.forwardHeading.z, 0.05f, "Must face South toward the iron ladder rungs while climbing up.");
            ElSenorWorldStateDto departure = EvalAt(offsets.AscendEnd + offsets.SurfaceWalkSeconds * 0.40, hasPaid: true);
            Assert.AreEqual("surface_departure", departure.presencePhase);
            Assert.IsTrue(departure.isPresentInScene);
            ElSenorWorldStateDto off = EvalAt(offsets.DepartEnd + 18.0, hasPaid: true);
            Assert.AreEqual("off_stage", off.presencePhase);
            Assert.IsFalse(off.isPresentInScene, "Must despawn after the departure walk.");
        }

        [Test]
        public void ElSenorTimeline_UnpaidPlayerNeverGetsDoorWindow()
        {
            // Unpaid: wait ends at WaitEnd; returns up the SW stairs and back along dry walkways.
            TimelineOffsets offsets = ComputeTimelineOffsets(FirstNightManholeIndex, isFirstNight: true, hasPaid: false);

            ElSenorWorldStateDto returning = EvalAt(offsets.WaitEnd + 6.0);
            Assert.AreEqual("door_close_and_return", returning.presencePhase,
                "Unpaid, there is no walk_to_door phase after the wait.");
            Assert.Greater(returning.position.y, -6.0f,
                "Unpaid return must climb up the SW staircase from the circular platform.");
            Assert.IsFalse(returning.canInteract, "No interaction while leaving unpaid.");

            Assert.AreEqual("ascend_manhole", EvalAt(offsets.ReturnEnd + ElSenorPeripheralController.DescendAscendSeconds * 0.30).presencePhase);
            Assert.AreEqual("surface_departure", EvalAt(offsets.AscendEnd + offsets.SurfaceWalkSeconds * 0.40).presencePhase);
            ElSenorWorldStateDto off = EvalAt(offsets.DepartEnd + 12.0);
            Assert.AreEqual("off_stage", off.presencePhase);
            Assert.IsFalse(off.isPresentInScene, "Unpaid night ends earlier (no door trip).");

            // And he never enters walk_to_door / door_open_window unpaid:
            for (double t = offsets.WaitEnd + 0.5; t <= offsets.DepartEnd + 5.0; t += 7.0)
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

            // After midnight (00:00:40 on 12-14), the fallback must still resolve the previous
            // night's key (2026-12-13 -> manhole_mariscal_azucenas); with WaitSeconds = 60 s
            // the visit finishes 240 s earlier (around 23:56:40), so at 00:00:40 he is off_stage.
            ElSenorWorldStateDto afterMidnight = ElSenorPeripheralController.EvaluateLocalFallback(
                new DateTime(2026, 12, 14, 0, 0, 40), false, true, null);
            Assert.AreEqual("manhole_mariscal_azucenas", afterMidnight.entryManholeId);
            Assert.AreEqual("off_stage", afterMidnight.presencePhase);

            // At 23:56:40 (400 s after the 23:50 anchor, 240 s earlier than the 5-min wait),
            // the paid visit via #2 on 2026-12-13 is actively ascending.
            ElSenorWorldStateDto dto = ElSenorPeripheralController.EvaluateLocalFallback(
                new DateTime(2026, 12, 13, 23, 56, 40), false, true, null);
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
            Assert.AreEqual(9.65f, start.x, 0.01f, "Short leg starts at the SE Gardenias sidewalk recovery point.");
            Assert.AreEqual(0.20f, start.y, 0.01f);
            Assert.AreEqual(23.10f, start.z, 0.01f);
            Assert.Greater(heading.x, 0.95f, "Short leg heads east along Calle Gardenias South Sidewalk.");

            Vector3 end = ElSenorPeripheralController.SampleSurfaceEntryPosition(16.0f, true, out _);
            Assert.AreEqual(21.50f, end.x, 0.01f, "Short leg ends at Manhole #4 rim, same as the full walk.");
            Assert.AreEqual(0.05f, end.y, 0.01f);
            Assert.AreEqual(27.55f, end.z, 0.01f);
        }

        [Test]
        public void ElSenorManholeTransit_OpensDescendsClosesAndReversesOnAscent()
        {
            Vector3 surface = new Vector3(21.50f, 0.15f, 28.00f);
            Vector3 shaftClimb = new Vector3(21.15f, -3.20f, 26.91f);
            Vector3 ladderHeading = Vector3.back;
            Vector3 underground = new Vector3(21.15f, -3.20f, 27.02f);

            // Descend stage 1 (opening lid on street rim)
            ElSenorPeripheralController.EvaluateManholeTransit(surface, shaftClimb, ladderHeading, underground, 0.08f, false,
                out Vector3 pOpen, out _, out float lidOpening, out bool climbingOpen, out bool undergroundOpen);
            Assert.Greater(pOpen.y, -0.05f, "Must stand at street rim while sliding lid open.");
            Assert.Greater(lidOpening, 0.3f);
            Assert.Less(lidOpening, 0.8f);
            Assert.IsFalse(climbingOpen);
            Assert.IsFalse(undergroundOpen);

            // Descend stage 2-3 (climbing down through open street manhole while lid is fully open)
            ElSenorPeripheralController.EvaluateManholeTransit(surface, shaftClimb, ladderHeading, underground, 0.30f, false,
                out Vector3 pStreetMid, out _, out float lidOpenMid, out bool climbingMid, out bool undergroundMid);
            Assert.Less(pStreetMid.y, -0.5f, "Must descend into the street manhole before closing lid.");
            Assert.AreEqual(1f, lidOpenMid, 0.01f, "Lid must stay open while climbing down street shaft.");
            Assert.IsTrue(climbingMid);
            Assert.IsFalse(undergroundMid);

            // Descend stage 4 (closing lid overhead below street slab)
            ElSenorPeripheralController.EvaluateManholeTransit(surface, shaftClimb, ladderHeading, underground, 0.43f, false,
                out _, out _, out float lidClosing, out _, out _);
            Assert.Less(lidClosing, 0.8f);
            Assert.Greater(lidClosing, 0.2f);

            // Descend stage 5 (climbing rung-by-rung DOWN the real iron ladder inside hollow brick chimney)
            ElSenorPeripheralController.EvaluateManholeTransit(surface, shaftClimb, ladderHeading, underground, 0.70f, false,
                out Vector3 pLadder, out Vector3 hLadder, out float lidClosedLadder, out bool climbingLadder, out bool undergroundLadder);
            Assert.AreEqual(0f, lidClosedLadder, 0.001f, "Street lid must be shut while climbing underground ladder.");
            Assert.AreEqual(21.15f, pLadder.x, 0.01f, "Must stay centered inside hollow circular brick chimney X.");
            Assert.AreEqual(26.91f, pLadder.z, 0.01f, "Must stay centered inside hollow circular brick chimney Z.");
            Assert.AreEqual(-1f, hLadder.z, 0.01f, "Must face the wall-bolted iron ladder rungs.");
            Assert.IsTrue(climbingLadder, "Ladder-climbing animation must be active inside brick chimney.");
            Assert.IsTrue(undergroundLadder);

            // Descend end (standing on sewer walkway at Y = -3.20)
            ElSenorPeripheralController.EvaluateManholeTransit(surface, shaftClimb, ladderHeading, underground, 1.0f, false,
                out Vector3 pEnd, out _, out float lidClosedEnd, out _, out _);
            Assert.AreEqual(0f, lidClosedEnd, 0.001f);
            Assert.AreEqual(-3.20f, pEnd.y, 0.01f);

            // Ascend mirror reverse: climbs straight UP inside hollow brick chimney first (ascP = 0.30),
            // then climbs out through open street manhole (ascP = 0.70), then shuts lid (ascP = 1.0).
            ElSenorPeripheralController.EvaluateManholeTransit(surface, shaftClimb, ladderHeading, underground, 0.30f, true,
                out Vector3 pAscChimney, out Vector3 hAscChimney, out float ascLidStillClosed, out bool ascClimbing, out bool ascUnderground);
            Assert.AreEqual(21.15f, pAscChimney.x, 0.01f, "Ascent must climb inside real hollow brick chimney, never through vault ceiling.");
            Assert.AreEqual(26.91f, pAscChimney.z, 0.01f);
            Assert.AreEqual(-1f, hAscChimney.z, 0.01f);
            Assert.AreEqual(0f, ascLidStillClosed, 0.001f);
            Assert.IsTrue(ascClimbing);
            Assert.IsTrue(ascUnderground);

            ElSenorPeripheralController.EvaluateManholeTransit(surface, shaftClimb, ladderHeading, underground, 0.70f, true,
                out Vector3 pAscStreet, out _, out float ascLidOpen, out _, out bool ascOnStreet);
            Assert.AreEqual(1f, ascLidOpen, 0.01f, "Lid must be open while climbing out onto street.");
            Assert.Less(pAscStreet.y, 0f);
            Assert.IsFalse(ascOnStreet);

            ElSenorPeripheralController.EvaluateManholeTransit(surface, shaftClimb, ladderHeading, underground, 1.0f, true,
                out Vector3 pAscEnd, out _, out float ascLidClosed, out _, out _);
            Assert.AreEqual(0f, ascLidClosed, 0.001f, "Lid must be closed again after exiting.");
            Assert.Greater(pAscEnd.y, -0.05f);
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

            bool changed = service.RecordSenorPaymentSimulated(autoSave: true);
            Assert.IsTrue(changed, "First payment must report a change.");
            Assert.IsTrue(service.HasPaidSenor);
            Assert.IsFalse(service.HasTunnelKey, "Payment must NEVER grant the tunnel key.");
            Assert.IsFalse(service.HasMilestone(ProgressionIds.MilestoneElSenorPaid),
                "Payment is strictly per-crossing, never a completed mission or permanent milestone.");

            Assert.IsFalse(service.RecordSenorPaymentSimulated(autoSave: false),
                "Paying twice in one night must be idempotent.");
            Assert.IsTrue(service.HasPaidSenor);

            // Reloading progression on a new session must NEVER carry over a prior crossing payment.
            service.SaveNow();
            service.ReloadFromDisk();
            Assert.IsFalse(service.HasPaidSenor,
                "Reloading progression must reset HasPaidSenor so every new crossing requires a fresh payment.");

            service.RecordSenorPaymentSimulated(autoSave: false);
            bool cleared = service.ClearSenorPayment(autoSave: false);
            Assert.IsTrue(cleared, "Clearing an existing payment must report a change.");
            Assert.IsFalse(service.HasPaidSenor, "Payment flag clears for the next night.");
            Assert.IsFalse(service.HasTunnelKey);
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
            Assert.AreEqual(BobbleheadFacialHair.None, config.facialHair, "Clean-shaven, no beard/stubble.");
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
                Assert.AreEqual(180f, Mathf.Repeat(pendantText.transform.localEulerAngles.y, 360f), 0.5f,
                    "Pendant TextMesh must be rotated 180 deg around Y so \"BLC\" reads left-to-right from the front (not mirrored).");

                MeshRenderer pendantTextRenderer = pendantText.GetComponent<MeshRenderer>();
                Assert.IsNotNull(pendantTextRenderer);
                Assert.IsNotNull(pendantTextRenderer.sharedMaterial);
                Assert.AreNotEqual("GUI/Text Shader", pendantTextRenderer.sharedMaterial.shader.name,
                    "Pendant text must not use GUI/Text Shader (which ignores depth and bleeds through the torso).");

                Transform plate = go.transform.Find("Avatar_Visual_Root/Pelvis/Torso/Gold_Pendant_Plate");
                Assert.IsNotNull(plate, "Gold_Pendant_Plate must exist under Torso.");
                Assert.Greater(plate.localPosition.z, 0.205f,
                    "Gold_Pendant_Plate must sit proud of the chest contour so it never clips into the torso.");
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

                Transform strand = go.transform.Find("Avatar_Visual_Root/Pelvis/Torso/Gold_Chain_Strand");
                Assert.IsNotNull(strand, "Continuous Gold_Chain_Strand must connect the collar torus to the pendant.");
                Assert.Greater(strand.GetComponent<MeshFilter>().sharedMesh.vertexCount, 0);

                // Clean-shaven: no Stubble or Beard child under Head.
                Assert.IsNull(go.transform.Find("Avatar_Visual_Root/Pelvis/Torso/Neck/Head_Hinge/Head/Stubble"),
                    "El Señor must be clean-shaven (no Stubble mesh).");

                // Eyes: monotonic Z layering & matte/satin smoothness so side angles never turn an eye solid white.
                Transform eyeL = go.transform.Find("Avatar_Visual_Root/Pelvis/Torso/Neck/Head_Hinge/Head/Eye_L");
                Assert.IsNotNull(eyeL);
                Transform irisL = eyeL.Find("Iris");
                Assert.IsNotNull(irisL);
                Assert.Greater(irisL.localPosition.z, 0.005f, "Iris base must sit strictly in front of sclera peak.");
                Material irisMat = irisL.GetComponent<MeshRenderer>().sharedMaterial;
                if (irisMat != null && irisMat.HasProperty("_Smoothness"))
                {
                    Assert.LessOrEqual(irisMat.GetFloat("_Smoothness"), 0.25f,
                        "Iris smoothness must stay matte/satin to prevent flashlight specular white-out at oblique angles.");
                }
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
            Assert.IsFalse(ElSenorPeripheralController.EL_SENOR_TEST_MODE,
                "Production default: EL_SENOR_TEST_MODE must be off so live arrival uses 23:50:00 local time.");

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

        [Test]
        public void ElSenorManholeTransit_HeadClearsAsphaltBeforeLidCloses()
        {
            Vector3 surface = ElSenorPeripheralController.EntryManholeSurfacePositions[2];
            Vector3 shaft = ElSenorPeripheralController.EntryManholeShaftClimbPositions[2];
            Vector3 heading = ElSenorPeripheralController.EntryManholeLadderFaceHeadings[2];
            Vector3 underground = ElSenorPeripheralController.EntryManholeUndergroundPositions[2];

            ElSenorPeripheralController.EvaluateManholeTransit(
                surface, shaft, heading, underground, 0.38f, false,
                out Vector3 pAtCloseStart, out _, out float lidAtCloseStart, out _, out _);
            Assert.LessOrEqual(pAtCloseStart.y, -2.15f,
                "El Senor feet must be <= -2.15 m before lid starts closing so his ~1.92 m Bobblehead clears asphalt.");
            Assert.AreEqual(1f, lidAtCloseStart, 0.01f);
        }

        [Test]
        public void ManholeSurfacePrompt_OptionA_RequiresLookingTowardCover()
        {
            var manholeGo = new GameObject("TestManhole_OptionA");
            var lidGo = new GameObject("Manhole_LidPivot");
            lidGo.transform.SetParent(manholeGo.transform, false);
            var camGo = new GameObject("TestCam");
            try
            {
                var m = manholeGo.AddComponent<SewerManholeInteractable>();
                m.lidPivot = lidGo.transform;
                m.interactionRadius = 1.0f;
                manholeGo.transform.position = new Vector3(0f, 0.004f, 0f);

                // Player standing 0.5m north looking straight ahead north (back turned to lid!)
                Vector3 playerPos = new Vector3(0f, 0f, 0.5f);
                camGo.transform.position = new Vector3(0f, 1.60f, 0.5f);
                camGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                Assert.IsFalse(m.IsPlayerNearSurfaceForPlayer(playerPos, camGo.transform),
                    "Prompt must NOT show when lid is behind player looking straight ahead.");

                // Player standing 0.1m away looking straight ahead at horizon (lid invisible under feet!)
                playerPos = new Vector3(0f, 0f, -0.1f);
                camGo.transform.position = new Vector3(0f, 1.60f, -0.1f);
                camGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                Assert.IsFalse(m.IsPlayerNearSurfaceForPlayer(playerPos, camGo.transform),
                    "Prompt must NOT show when staring horizontally past lid with lid invisible below feet.");

                // Player standing 1.25m south actively looking down at the cover
                playerPos = new Vector3(0f, 0f, -1.25f);
                camGo.transform.position = new Vector3(0f, 1.60f, -1.25f);
                camGo.transform.LookAt(lidGo.transform.position);
                Assert.IsTrue(m.IsPlayerNearSurfaceForPlayer(playerPos, camGo.transform),
                    "Prompt SHOULD show within 1.45 m when actively looking down directly at the manhole cover.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(manholeGo);
            }
        }

        [Test]
        public void BorderCorridorScene_ManholesAndEastParkingGates_MatchSpecs()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/BorderCorridorScene.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            string[] manholeNames =
            {
                "Manhole_01_Juarez_Azucenas",
                "Manhole_02_Mariscal_Azucenas",
                "Manhole_03_Mariscal_Gardenias",
                "Manhole_04_Gardenias_East",
                "Manhole_05_Azucenas_East"
            };
            var allManholes = UnityEngine.Object.FindObjectsByType<SewerManholeInteractable>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            int verifiedManholes = 0;
            foreach (var m in allManholes)
            {
                if (Array.IndexOf(manholeNames, m.gameObject.name) < 0) continue;
                Assert.AreEqual(1.0f, m.interactionRadius, 0.001f, $"{m.gameObject.name} radius must be 1.0 m.");
                Transform pit = m.transform.Find("Manhole_DarkPitOpening");
                Assert.IsNotNull(pit, $"{m.gameObject.name} must contain Manhole_DarkPitOpening.");
                var mr = pit.GetComponent<MeshRenderer>();
                Assert.IsNotNull(mr);
                Assert.IsNotNull(mr.sharedMaterial);
                Assert.AreEqual("Sewer_ManholePitVoid", mr.sharedMaterial.name,
                    $"{m.gameObject.name} pit must use unlit pitch-black Sewer_ManholePitVoid material.");
                verifiedManholes++;
            }
            Assert.AreEqual(5, verifiedManholes, "All 5 BorderCorridorScene surface manholes must be present and verified.");

            // Verify East Bridge Offices parking double gates & World Core weekday schedule binding
            GameObject southGo = GameObject.Find("EastParking_MainGate_SouthPivot");
            GameObject northGo = GameObject.Find("EastParking_MainGate_NorthPivot");
            Assert.IsNotNull(southGo, "EastParking_MainGate_SouthPivot must exist.");
            Assert.IsNotNull(northGo, "EastParking_MainGate_NorthPivot must exist.");

            var southCtrl = southGo.GetComponent<StorefrontDoorScheduleController>();
            var northCtrl = northGo.GetComponent<StorefrontDoorScheduleController>();
            Assert.IsNotNull(southCtrl);
            Assert.IsNotNull(northCtrl);
            Assert.AreEqual("government:bridge-east-offices-parking", southCtrl.linkedBusinessId);
            Assert.AreEqual("government:bridge-east-offices-parking", northCtrl.linkedBusinessId);

            // Confirm both gate leaves swing INWARD (westward, decreasing world X) when OPEN
            float sHingeX = southGo.transform.position.x;
            float nHingeX = northGo.transform.position.x;
            float sPrevYaw = southCtrl.CurrentLocalYaw;
            float nPrevYaw = northCtrl.CurrentLocalYaw;
            try
            {
                southCtrl.SetClosedImmediate(false);
                northCtrl.SetClosedImmediate(false);
                Vector3 sOpenTip = southGo.transform.TransformPoint(new Vector3(0f, 1f, 2f));
                Vector3 nOpenTip = northGo.transform.TransformPoint(new Vector3(0f, 1f, 2f));
                Assert.Less(sOpenTip.x, sHingeX - 0.5f, "South parking gate leaf must swing INWARD (westward).");
                Assert.Less(nOpenTip.x, nHingeX - 0.5f, "North parking gate leaf must swing INWARD (westward).");
            }
            finally
            {
                southCtrl.SetClosedImmediate(Mathf.Approximately(sPrevYaw, southCtrl.closedLocalYaw));
                northCtrl.SetClosedImmediate(Mathf.Approximately(nPrevYaw, northCtrl.closedLocalYaw));
            }
        }

        [Test]
        public void ElSenorLastCallBubble_HiddenWhenCameraIsOnSurface()
        {
            Assert.IsFalse(ElSenorPeripheralController.ShouldRenderLastCallBubble(
                isLastCallWindow: true, isPresent: true, occludedAcrossVault: false,
                isDialogueOpen: false, isPlayerInTunnel: false, cameraWorldY: 1.80f),
                "El Senor's last-call bubble must NEVER render on the surface.");
            Assert.IsFalse(ElSenorPeripheralController.ShouldRenderLastCallBubble(
                isLastCallWindow: true, isPresent: true, occludedAcrossVault: false,
                isDialogueOpen: false, isPlayerInTunnel: true, cameraWorldY: -3.20f),
                "El Senor's last-call bubble must not render inside the clandestine tunnel.");
            Assert.IsTrue(ElSenorPeripheralController.ShouldRenderLastCallBubble(
                isLastCallWindow: true, isPresent: true, occludedAcrossVault: false,
                isDialogueOpen: false, isPlayerInTunnel: false, cameraWorldY: -3.20f),
                "El Senor's last-call bubble should render underground during the last-call window.");
        }

        [Test]
        public void ChihuasInnerBlackDoors_WiredToOneMinuteOffsetSchedule_AndMainDoorDoesNotHoldOpen()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/BorderCorridorScene.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject outerN = GameObject.Find("EsqChihuas_DoorLeaf_N_Pivot");
            Assert.IsNotNull(outerN, "EsqChihuas_DoorLeaf_N_Pivot must exist.");
            var outerCtrl = outerN.GetComponent<StorefrontDoorScheduleController>();
            Assert.IsNotNull(outerCtrl);
            Assert.AreEqual("restaurant:la-esquina-de-chihuas", outerCtrl.linkedBusinessId);
            Assert.IsFalse(outerCtrl.protectPlayerInteriorExit,
                "Outer glass door must close at 02:00 even if player is inside (exit only via Salon 2 emergency door).");

            GameObject blackS = GameObject.Find("CH_Entry_BlackDoorLeaf_S_Pivot");
            GameObject blackN = GameObject.Find("CH_Entry_BlackDoorLeaf_N_Pivot");
            Assert.IsNotNull(blackS, "CH_Entry_BlackDoorLeaf_S_Pivot must exist.");
            Assert.IsNotNull(blackN, "CH_Entry_BlackDoorLeaf_N_Pivot must exist.");

            var blackSCtrl = blackS.GetComponent<StorefrontDoorScheduleController>();
            var blackNCtrl = blackN.GetComponent<StorefrontDoorScheduleController>();
            Assert.IsNotNull(blackSCtrl);
            Assert.IsNotNull(blackNCtrl);
            Assert.AreEqual("restaurant:la-esquina-de-chihuas-inner-doors", blackSCtrl.linkedBusinessId);
            Assert.AreEqual("restaurant:la-esquina-de-chihuas-inner-doors", blackNCtrl.linkedBusinessId);
            Assert.AreEqual(88.0f, blackSCtrl.openLocalYaw, 0.01f);
            Assert.AreEqual(-88.0f, blackNCtrl.openLocalYaw, 0.01f);
            Assert.AreEqual(0.0f, blackSCtrl.closedLocalYaw, 0.01f);
            Assert.AreEqual(0.0f, blackNCtrl.closedLocalYaw, 0.01f);
        }

        [Test]
        public void SecretKeypadDoor_AutoClosesWhenClear_AndRefusesCloseWhenInsideOrObstructing()
        {
            var go = new GameObject("TestSecretDoor_AutoClose");
            try
            {
                var ctrl = go.AddComponent<SecretKeypadDoorController>();
                ctrl.SetProgressionServiceForTesting(service);
                ctrl.enableAutoClose = true;
                ctrl.autoCloseDelaySeconds = 6.0f;
                ctrl.allowInteriorSafetyBypass = true;
                ctrl.interiorThresholdX = -12.06f;

                Assert.IsTrue(ctrl.TrySubmitCode(ctrl.activeAccessCode));
                // Fully open door
                for (int i = 0; i < 30; i++) ctrl.StepDoorForVerification(0.05f, new Vector3(-12.50f, 0.20f, -12.00f));
                Assert.IsTrue(ctrl.IsOpen);
                Assert.AreEqual(1.0f, ctrl.OpenProgress, 0.01f);

                // Inside room: manual close refused and auto-close paused even after > 10s
                Vector3 insidePos = new Vector3(-12.50f, 0.20f, -12.00f);
                Assert.IsTrue(ctrl.IsPlayerInsideOrObstructingDoorway(insidePos));
                Assert.IsFalse(ctrl.CanManuallyCloseDoor(insidePos));
                for (int i = 0; i < 20; i++) ctrl.StepDoorForVerification(0.6f, insidePos);
                Assert.IsTrue(ctrl.IsOpen, "Door must NEVER auto-close while player is inside room.");

                // Standing in doorway threshold (X = -11.75): manual close refused and auto-close paused
                Vector3 thresholdPos = new Vector3(-11.75f, 0.20f, -12.00f);
                Assert.IsTrue(ctrl.IsPlayerInsideOrObstructingDoorway(thresholdPos));
                Assert.IsFalse(ctrl.CanManuallyCloseDoor(thresholdPos));
                for (int i = 0; i < 20; i++) ctrl.StepDoorForVerification(0.6f, thresholdPos);
                Assert.IsTrue(ctrl.IsOpen, "Door must NEVER auto-close while player body obstructs doorway threshold.");

                // Outside and clear (X = -11.10): manual close allowed, and auto-close triggers after 6.0s
                Vector3 outsidePos = new Vector3(-11.10f, 0.20f, -12.00f);
                Assert.IsFalse(ctrl.IsPlayerInsideOrObstructingDoorway(outsidePos));
                Assert.IsTrue(ctrl.CanManuallyCloseDoor(outsidePos));
                for (int i = 0; i < 10; i++) ctrl.StepDoorForVerification(0.5f, outsidePos); // 5.0s
                Assert.IsTrue(ctrl.IsOpen, "Door should still be open before 6.0s delay.");
                ctrl.StepDoorForVerification(1.2f, outsidePos); // 6.2s
                Assert.IsFalse(ctrl.IsOpen, "Door must auto-close and relock after 6.0s once player is clear.");
                Assert.IsFalse(ctrl.IsUnlocked, "Door must relock on auto-close.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void EstebanDoorman_MountDismountArc_NeverClipsBarstool()
        {
            Vector3 seatPos = new Vector3(-11.58f, 0.20f, -18.44f);
            Vector3 standOffset = new Vector3(0.42f, 0f, 0f);
            Vector3 frontStandPos = seatPos + standOffset;

            Assert.AreEqual(0f, EstebanChihuasDoormanController.ComputeSeatedLiftFactor(0f), 0.001f);
            Assert.AreEqual(0f, EstebanChihuasDoormanController.ComputeSeatSlideBackFactor(0f), 0.001f);
            Assert.AreEqual(1f, EstebanChihuasDoormanController.ComputeSeatedLiftFactor(1f), 0.001f);
            Assert.AreEqual(1f, EstebanChihuasDoormanController.ComputeSeatSlideBackFactor(1f), 0.001f);

            for (int i = 0; i <= 100; i++)
            {
                float b = i / 100f;
                float lift = EstebanChihuasDoormanController.ComputeSeatedLiftFactor(b);
                float slide = EstebanChihuasDoormanController.ComputeSeatSlideBackFactor(b);
                Vector3 pos = Vector3.Lerp(frontStandPos, seatPos, slide);
                float distToSeat = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(seatPos.x, seatPos.z));

                // Any frame inside the stool footprint (< 0.38 m from center) must ALREADY have hips lifted cleanly above cushion.
                if (distToSeat < 0.38f)
                {
                    Assert.GreaterOrEqual(lift, 0.72f,
                        $"At sitBlend={b:F2} (dist={distToSeat:F3}m), hips must already be lifted >= 0.72 (got {lift:F2}).");
                }
            }
        }
    }
}
