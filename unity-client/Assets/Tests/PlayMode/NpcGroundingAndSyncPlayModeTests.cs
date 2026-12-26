#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.World;
using Debug = UnityEngine.Debug;

namespace MyVirtualCommunity.PlayMode.Tests
{
    /// <summary>
    /// Verifies:
    /// 1. Zero-allocation steady-state grounding in NpcGroundingUtility using Physics.RaycastNonAlloc
    ///    with dynamic buffer expansion on saturation (no silent truncation, buffer reused).
    /// 2. Independent per-authority temporal synchronization across World Core and LocalFallback
    ///    on all 3 human locomotion controllers (NpcWaypointMovementController,
    ///    ElRimanPeripheralController, ElSenorPeripheralController).
    /// </summary>
    public class NpcGroundingAndSyncPlayModeTests
    {
        [UnityTest]
        public IEnumerator GroundingUtility_ExpandsOnSaturation_ReusesBuffer_AndZeroGcAllocSteadyState()
        {
            var created = new List<GameObject>();
            const float testX = 250f;
            const float testZ = 250f;

            try
            {
                // Place 1 walkable floor at Y = 0.0 and 11 excluded overhead colliders above it (12 total > capacity 4)
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "Test_WalkableFloor_Sat";
                floor.transform.position = new Vector3(testX, -0.5f, testZ);
                floor.transform.localScale = new Vector3(4f, 1f, 4f);
                created.Add(floor);

                for (int i = 0; i < 11; i++)
                {
                    var canopy = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    canopy.name = $"Test_Canopy_{i}";
                    canopy.transform.position = new Vector3(testX, 0.3f + i * 0.05f, testZ);
                    canopy.transform.localScale = new Vector3(4f, 0.02f, 4f);
                    created.Add(canopy);
                }

                yield return new WaitForFixedUpdate();

                // Force tiny initial capacity (4) so saturation MUST trigger multiple expansions
                NpcGroundingUtility.ResetForTests(initialCapacity: 4);
                var probePos = new Vector3(testX, 0.25f, testZ);
                var first = NpcGroundingUtility.ResolveGroundedSurface(probePos);

                Assert.IsTrue(first.foundSurface, "Saturated raycast must NEVER lose the bottom walkable floor.");
                Assert.AreEqual(0.0f, first.surfaceY, 0.01f, "Must resolve the true floor below 11 excluded canopies.");
                Assert.AreEqual("Test_WalkableFloor_Sat", first.GetColliderName());
                Assert.GreaterOrEqual(NpcGroundingUtility.CurrentBufferCapacity, 16,
                    "Buffer must expand beyond the 12 hits so hitCount < buffer.Length.");
                int expansionsAfterFirst = NpcGroundingUtility.BufferExpansionCount;
                Assert.Greater(expansionsAfterFirst, 0);

                // Subsequent queries MUST reuse expanded buffer (no additional expansions!)
                for (int i = 0; i < 50; i++)
                {
                    var res = NpcGroundingUtility.ResolveGroundedSurface(probePos);
                    Assert.IsTrue(res.foundSurface);
                    Assert.AreEqual(0.0f, res.surfaceY, 0.01f);
                }
                Assert.AreEqual(expansionsAfterFirst, NpcGroundingUtility.BufferExpansionCount,
                    "Expanded buffer must be reused without reallocating on subsequent calls.");

                // Warm up cache/JIT before entering the dedicated measurement frame
                for (int i = 0; i < 64; i++)
                {
                    NpcGroundingUtility.ResolveGroundedSurfaceY(probePos);
                }

                yield return null;

                const int queryCount = 1200;
                float sumY = 0f;
                int validCount = 0;
                long managedBefore = 0L;
                long managedAfter = 0L;
                var samples = new List<ProfilerRecorderSample>(16);

                using (var gcRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 16))
                {
                    // Flush StartNew overhead into a separate frame before measuring
                    yield return null;
                    int samplesBefore = gcRecorder.Count;

                    // Dedicated pure steady-state frame: ZERO logs, assertions, delegates, or string ops inside managedBefore..managedAfter.
                    managedBefore = GC.GetTotalMemory(false);
                    for (int i = 0; i < queryCount; i++)
                    {
                        float y = NpcGroundingUtility.ResolveGroundedSurfaceY(probePos);
                        sumY += y;
                        validCount += (Mathf.Abs(y) <= 0.01f) ? 1 : 0;
                    }
                    managedAfter = GC.GetTotalMemory(false);

                    // Also enforce Unity's official native scoped GC-allocation constraint over 1,200 queries.
                    TestDelegate scopedLoop = () =>
                    {
                        for (int i = 0; i < queryCount; i++)
                        {
                            NpcGroundingUtility.ResolveGroundedSurfaceY(probePos);
                        }
                    };
                    Assert.That(scopedLoop, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());

                    // Yield so Unity closes the measured frame and publishes its ProfilerRecorder sample
                    yield return null;

                    if (!gcRecorder.Valid || gcRecorder.Count == 0)
                    {
                        Assert.Inconclusive("ProfilerRecorder 'GC Allocated In Frame' is unavailable or produced 0 samples in this Unity runtime.");
                    }

                    gcRecorder.CopyTo(samples);
                    int measuredIdx = samplesBefore < samples.Count ? samplesBefore : samples.Count - 1;
                    long measuredFrameGcBytes = samples[measuredIdx].Value;
                    long baselineFrameGcBytes = samples[0].Value;
                    long managedDelta = managedAfter - managedBefore;

                    var sampleText = new System.Text.StringBuilder();
                    for (int s = 0; s < samples.Count; s++)
                    {
                        if (s > 0) sampleText.Append(',');
                        sampleText.Append(samples[s].Value);
                    }
                    Debug.Log($"[NpcGroundingPerf] {queryCount} steady-state queries | cap={NpcGroundingUtility.CurrentBufferCapacity} | expansions={NpcGroundingUtility.BufferExpansionCount} | overflow={NpcGroundingUtility.ExceptionalOverflowFallbackCount} | samplesBefore={samplesBefore} | sampleCount={samples.Count} | samples=[{sampleText}] | baselineFrameGcBytes={baselineFrameGcBytes} | measuredIdx={measuredIdx} | wholeFrameGcBytes={measuredFrameGcBytes} | scopedDeltaBytes={managedDelta} | nativeConstraint=0B");

                    Assert.AreEqual(queryCount, validCount, "Every steady-state query must resolve Y = 0.00.");
                    Assert.AreEqual(0.0f, sumY / queryCount, 0.01f);
                    Assert.AreEqual(0L, managedDelta, $"Steady-state grounding loop allocated {managedDelta} managed bytes (expected 0).");
                }
            }
            finally
            {
                foreach (var go in created)
                {
                    if (go != null) UnityEngine.Object.Destroy(go);
                }
                NpcGroundingUtility.ResetForTests();
            }
        }

        [UnityTest]
        public IEnumerator GroundingUtility_MultiNpcSteadyStateLoad_ZeroGcAllocAndTiming()
        {
            var created = new List<GameObject>();
            var probes = new Vector3[9];
            try
            {
                for (int i = 0; i < 9; i++)
                {
                    float x = 320f + i * 3.0f;
                    float z = 320f;
                    var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    floor.name = $"Test_MultiNpcFloor_{i}";
                    floor.transform.position = new Vector3(x, -0.5f, z);
                    floor.transform.localScale = new Vector3(2.5f, 1f, 4f);
                    created.Add(floor);
                    probes[i] = new Vector3(x, 0.20f, z);
                }

                yield return new WaitForFixedUpdate();
                NpcGroundingUtility.ResetForTests();

                // Warm up all 9 positions
                for (int r = 0; r < 16; r++)
                {
                    for (int i = 0; i < 9; i++)
                    {
                        NpcGroundingUtility.ResolveGroundedSurfaceY(probes[i]);
                    }
                }

                yield return null;

                const int rounds = 120; // 9 * 120 = 1,080 queries in one dedicated frame
                int totalQueries = probes.Length * rounds;
                float sumY = 0f;
                int validCount = 0;
                long managedBefore = 0L;
                long managedAfter = 0L;
                long elapsedTicks = 0L;
                var samples = new List<ProfilerRecorderSample>(16);

                using (var gcRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 16))
                {
                    yield return null;
                    int samplesBefore = gcRecorder.Count;

                    long t0 = Stopwatch.GetTimestamp();
                    managedBefore = GC.GetTotalMemory(false);
                    for (int r = 0; r < rounds; r++)
                    {
                        for (int i = 0; i < probes.Length; i++)
                        {
                            float y = NpcGroundingUtility.ResolveGroundedSurfaceY(probes[i]);
                            sumY += y;
                            validCount += (Mathf.Abs(y) <= 0.01f) ? 1 : 0;
                        }
                    }
                    managedAfter = GC.GetTotalMemory(false);
                    elapsedTicks = Stopwatch.GetTimestamp() - t0;

                    TestDelegate scopedLoadLoop = () =>
                    {
                        for (int r = 0; r < rounds; r++)
                        {
                            for (int i = 0; i < probes.Length; i++)
                            {
                                NpcGroundingUtility.ResolveGroundedSurfaceY(probes[i]);
                            }
                        }
                    };
                    Assert.That(scopedLoadLoop, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());

                    yield return null;

                    if (!gcRecorder.Valid || gcRecorder.Count == 0)
                    {
                        Assert.Inconclusive("ProfilerRecorder 'GC Allocated In Frame' is unavailable or produced 0 samples.");
                    }

                    gcRecorder.CopyTo(samples);
                    int measuredIdx = samplesBefore < samples.Count ? samplesBefore : samples.Count - 1;
                    long measuredFrameGcBytes = samples[measuredIdx].Value;
                    long baselineFrameGcBytes = samples[0].Value;
                    long managedDelta = managedAfter - managedBefore;
                    double elapsedMs = elapsedTicks * 1000.0 / Stopwatch.Frequency;
                    double usPerQuery = elapsedMs * 1000.0 / totalQueries;

                    Debug.Log($"[NpcGroundingPerf] 9-NPC load ({totalQueries} queries) | elapsedMs={elapsedMs:F3} | usPerQuery={usPerQuery:F3} | cap={NpcGroundingUtility.CurrentBufferCapacity} | expansions={NpcGroundingUtility.BufferExpansionCount} | baselineFrameGcBytes={baselineFrameGcBytes} | wholeFrameGcBytes={measuredFrameGcBytes} | scopedDeltaBytes={managedDelta} | nativeConstraint=0B");

                    Assert.AreEqual(totalQueries, validCount);
                    Assert.AreEqual(0.0f, sumY / totalQueries, 0.01f);
                    Assert.AreEqual(0L, managedDelta);
                }
            }
            finally
            {
                foreach (var go in created)
                {
                    if (go != null) UnityEngine.Object.Destroy(go);
                }
                NpcGroundingUtility.ResetForTests();
            }
        }

        [UnityTest]
        public IEnumerator AuthorityCoordinator_AllTenMatrixScenarios_DirectUnit()
        {
            var coord = new NpcAuthorityClockCoordinator();

            // 1. World Core advances normally
            Assert.AreEqual(SnapshotAcceptResult.Accepted,
                coord.EvaluateAndAccept(NpcSnapshotAuthority.WorldCore, "2026-11-04T17:00:00.000Z", requireTimestamp: true));
            Assert.AreEqual(SnapshotAcceptResult.Accepted,
                coord.EvaluateAndAccept(NpcSnapshotAuthority.WorldCore, "2026-11-04T17:00:01.000Z", requireTimestamp: true));

            // 2. Older World Core snapshot rejected
            Assert.AreEqual(SnapshotAcceptResult.RejectedStaleTimestamp,
                coord.EvaluateAndAccept(NpcSnapshotAuthority.WorldCore, "2026-11-04T16:59:59.000Z", requireTimestamp: true));

            // 3. Duplicate timestamp is idempotent (not fresh acceptance)
            var dupRes = coord.EvaluateAndAccept(NpcSnapshotAuthority.WorldCore, "2026-11-04T17:00:01.000Z", requireTimestamp: true);
            Assert.AreEqual(SnapshotAcceptResult.DuplicateTimestamp, dupRes);
            Assert.IsFalse(NpcAuthorityClockCoordinator.IsFreshAcceptance(dupRes));

            // 4. Invalid and missing timestamps rejected when requireTimestamp = true
            Assert.AreEqual(SnapshotAcceptResult.RejectedInvalidTimestamp,
                coord.EvaluateAndAccept(NpcSnapshotAuthority.WorldCore, "invalid-ts", requireTimestamp: true));
            Assert.AreEqual(SnapshotAcceptResult.RejectedMissingTimestamp,
                coord.EvaluateAndAccept(NpcSnapshotAuthority.WorldCore, "", requireTimestamp: true));

            // 5. Server offline -> LocalFallback advances on its own wall-clock watermark (far in the future)
            DateTime wcWatermarkBeforeFallback = coord.LastWorldCoreWatermarkUtc;
            Assert.AreEqual(SnapshotAcceptResult.Accepted,
                coord.EvaluateAndAccept(NpcSnapshotAuthority.LocalFallback, "2026-12-26T01:00:00.000Z", requireTimestamp: true));
            Assert.AreEqual(NpcSnapshotAuthority.LocalFallback, coord.ActiveAuthority);

            // 6. Paused World Core clock: fallback does NOT contaminate World Core watermark
            Assert.AreEqual(wcWatermarkBeforeFallback, coord.LastWorldCoreWatermarkUtc);

            // 7 & 8. World Core recovers with scaled/paused timestamp EARLIER than LocalFallback (2026-11-04 < 2026-12-26)
            var recoverRes = coord.EvaluateAndAccept(NpcSnapshotAuthority.WorldCore, "2026-11-04T17:00:02.000Z", requireTimestamp: true);
            Assert.AreEqual(SnapshotAcceptResult.Accepted, recoverRes);
            Assert.AreEqual(NpcSnapshotAuthority.WorldCore, coord.ActiveAuthority);

            // 10. Strict idempotency: older OR identical same-authority timestamp MUST NOT become AcceptedForcedResync
            Assert.AreEqual(SnapshotAcceptResult.RejectedStaleTimestamp,
                coord.EvaluateAndAccept(NpcSnapshotAuthority.WorldCore, "2026-11-04T17:00:00.000Z", forceResync: true, requireTimestamp: true));
            Assert.AreEqual(SnapshotAcceptResult.DuplicateTimestamp,
                coord.EvaluateAndAccept(NpcSnapshotAuthority.WorldCore, "2026-11-04T17:00:02.000Z", forceResync: true, requireTimestamp: true));
            Assert.AreEqual(SnapshotAcceptResult.AcceptedForcedResync,
                coord.EvaluateAndAccept(NpcSnapshotAuthority.WorldCore, "2026-11-04T17:00:03.000Z", forceResync: true, requireTimestamp: true));

            // Availability tracking accepts DuplicateTimestamp without advancing watermark, and rejects stale/invalid/missing
            DateTime wmBeforeDupAvail = coord.LastWorldCoreWatermarkUtc;
            coord.RecordWorldCoreAvailability(SnapshotAcceptResult.DuplicateTimestamp, 100.0);
            Assert.AreEqual(wmBeforeDupAvail, coord.LastWorldCoreWatermarkUtc);
            Assert.IsTrue(coord.IsWorldCoreAvailable(102.0, 3.5));
            Assert.IsFalse(coord.IsWorldCoreAvailable(104.0, 3.5));
            coord.RecordWorldCoreAvailability(SnapshotAcceptResult.RejectedStaleTimestamp, 104.0);
            coord.RecordWorldCoreAvailability(SnapshotAcceptResult.RejectedInvalidTimestamp, 104.0);
            coord.RecordWorldCoreAvailability(SnapshotAcceptResult.RejectedMissingTimestamp, 104.0);
            Assert.IsFalse(coord.IsWorldCoreAvailable(104.0, 3.5));

            // Timezone normalization parity (+00:00 vs -07:00 representing same UTC instant)
            Assert.AreEqual(SnapshotAcceptResult.DuplicateTimestamp,
                coord.EvaluateAndAccept(NpcSnapshotAuthority.WorldCore, "2026-11-04T10:00:03.000-07:00", requireTimestamp: true));

            yield return null;
        }

        [UnityTest]
        public IEnumerator AllThreeControllers_PausedWorldCoreAvailability_DuplicateIdempotency_AndReconnectWithoutSnap()
        {
            var host = new GameObject("PausedTest_MoverHost");
            var mover = host.AddComponent<NpcWaypointMovementController>();
            var npcGo = new GameObject("PausedTest_Npc");
            var pt = npcGo.AddComponent<InteractionPoint>();
            pt.characterId = "paused-test-npc";
            pt.category = InteractionCategory.StorefrontAttendant;
            var bob = npcGo.AddComponent<BobbleheadCharacter>();
            bob.Initialize(BobbleheadConfig.CreatePlayerConfig());
            var anim = npcGo.AddComponent<NpcAnimationController>();
            anim.Bind(pt, bob, bob.VisualRoot);

            var rimanGo = new GameObject("PausedTest_ElRiman");
            var rimanBob = rimanGo.AddComponent<BobbleheadCharacter>();
            rimanBob.Initialize(BobbleheadConfig.CreateElRimanConfig());
            var rimanAnim = rimanGo.AddComponent<NpcAnimationController>();
            var rimanPt = rimanGo.AddComponent<InteractionPoint>();
            rimanPt.characterId = ElRimanRuntimeSpawner.CharacterId;
            rimanPt.category = InteractionCategory.PeripheralResident;
            rimanAnim.Bind(rimanPt, rimanBob, rimanBob.VisualRoot);
            var rimanCtrl = rimanGo.AddComponent<ElRimanPeripheralController>();

            var senorGo = new GameObject("PausedTest_ElSenor");
            var senorBob = senorGo.AddComponent<BobbleheadCharacter>();
            senorBob.Initialize(BobbleheadConfig.CreateElSenorDeLosSuelosConfig());
            var senorAnim = senorGo.AddComponent<NpcAnimationController>();
            var senorPt = senorGo.AddComponent<InteractionPoint>();
            senorPt.characterId = ElSenorRuntimeSpawner.CharacterId;
            senorPt.category = InteractionCategory.PeripheralResident;
            senorAnim.Bind(senorPt, senorBob, senorBob.VisualRoot);
            var senorCtrl = senorGo.AddComponent<ElSenorPeripheralController>();

            try
            {
                mover.DiscoverSceneReferences();

                // --- A. El Riman: paused World Core clock, duplicate+forceResync, offline fallback, paused reconnect, later advance ---
                Assert.AreEqual(SnapshotAcceptResult.Accepted, rimanCtrl.ApplyAuthoritativeStateDetailed(
                    MakeRimanDto("2026-11-04T15:59:30.000Z", -40f),
                    authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Vector3 rimanInitialPos = rimanGo.transform.position;
                Assert.IsTrue(rimanCtrl.IsWorldCoreAvailableNow);

                // Paused clock keeps returning T1 with forceResync=true and dto.forceResync=true -> ALWAYS DuplicateTimestamp, NO snap, NO fallback
                Assert.AreEqual(SnapshotAcceptResult.DuplicateTimestamp, rimanCtrl.ApplyAuthoritativeStateDetailed(
                    MakeRimanDto("2026-11-04T15:59:30.000Z", -99f, forceResync: true),
                    forceResync: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(rimanInitialPos.z, rimanGo.transform.position.z, 0.001f, "Duplicate+forceResync must NOT snap El Riman.");
                Assert.IsTrue(rimanCtrl.IsWorldCoreAvailableNow);
                Assert.IsFalse(rimanCtrl.TryApplyLocalFallbackIfWorldCoreUnavailable(new DateTime(2026, 12, 26, 2, 0, 0, DateTimeKind.Utc)),
                    "Paused World Core still responding validly must NOT trigger LocalFallback.");
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, rimanCtrl.ActiveAuthority);

                // Simulate real server silence > 3.5s -> LocalFallback activates and moves presentation
                rimanCtrl.SimulateServerSilenceSecondsForTesting(4.5f);
                Assert.IsFalse(rimanCtrl.IsWorldCoreAvailableNow);
                Assert.IsTrue(rimanCtrl.TryApplyLocalFallbackIfWorldCoreUnavailable(new DateTime(2026, 12, 26, 2, 0, 0, DateTimeKind.Utc)));
                Assert.AreEqual(NpcSnapshotAuthority.LocalFallback, rimanCtrl.ActiveAuthority);
                Vector3 rimanDuringFallback = rimanGo.transform.position;

                // World Core reconnects STILL paused on T1 -> reclaims availability & authority WITHOUT re-applying duplicate state!
                Assert.AreEqual(SnapshotAcceptResult.DuplicateTimestamp, rimanCtrl.ApplyAuthoritativeStateDetailed(
                    MakeRimanDto("2026-11-04T15:59:30.000Z", -40f, forceResync: true),
                    forceResync: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.IsTrue(rimanCtrl.IsWorldCoreAvailableNow);
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, rimanCtrl.ActiveAuthority);
                Assert.AreEqual(rimanDuringFallback.z, rimanGo.transform.position.z, 0.001f,
                    "Paused World Core reconnect must NOT snap NPC back to duplicate T1 state.");
                Assert.IsFalse(rimanCtrl.TryApplyLocalFallbackIfWorldCoreUnavailable(new DateTime(2026, 12, 26, 2, 0, 5, DateTimeKind.Utc)));

                // World Core resumes advancing to T2 < LocalFallback wall-clock -> ACCEPTED!
                Assert.AreEqual(SnapshotAcceptResult.Accepted, rimanCtrl.ApplyAuthoritativeStateDetailed(
                    MakeRimanDto("2026-11-04T15:59:35.000Z", -36f),
                    authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, rimanCtrl.ActiveAuthority);

                // Stale + missing + invalid do NOT refresh availability
                rimanCtrl.SimulateServerSilenceSecondsForTesting(4.5f);
                Assert.AreEqual(SnapshotAcceptResult.RejectedStaleTimestamp, rimanCtrl.ApplyAuthoritativeStateDetailed(
                    MakeRimanDto("2026-11-04T15:59:20.000Z", -55f, forceResync: true),
                    forceResync: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(SnapshotAcceptResult.RejectedMissingTimestamp, rimanCtrl.ApplyAuthoritativeStateDetailed(
                    MakeRimanDto("", -55f, forceResync: true),
                    forceResync: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(SnapshotAcceptResult.RejectedInvalidTimestamp, rimanCtrl.ApplyAuthoritativeStateDetailed(
                    MakeRimanDto("bad-iso", -55f, forceResync: true),
                    forceResync: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.IsFalse(rimanCtrl.IsWorldCoreAvailableNow);

                // --- B. El Señor: same strict availability/idempotency contract ---
                Assert.AreEqual(SnapshotAcceptResult.Accepted, senorCtrl.ApplyAuthoritativeStateDetailed(
                    MakeSenorDto("2026-11-05T06:50:10.000Z", -48f),
                    authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Vector3 senorInitialPos = senorGo.transform.position;
                Assert.AreEqual(SnapshotAcceptResult.DuplicateTimestamp, senorCtrl.ApplyAuthoritativeStateDetailed(
                    MakeSenorDto("2026-11-05T06:50:10.000Z", -12f, forceResync: true),
                    forceResync: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(senorInitialPos.z, senorGo.transform.position.z, 0.001f);
                Assert.IsTrue(senorCtrl.IsWorldCoreAvailableNow);
                Assert.IsFalse(senorCtrl.TryApplyLocalFallbackIfWorldCoreUnavailable(new DateTime(2026, 12, 26, 2, 0, 0, DateTimeKind.Utc)));

                senorCtrl.SimulateServerSilenceSecondsForTesting(4.5f);
                Assert.IsFalse(senorCtrl.IsWorldCoreAvailableNow);
                Assert.IsTrue(senorCtrl.TryApplyLocalFallbackIfWorldCoreUnavailable(new DateTime(2026, 12, 26, 2, 0, 0, DateTimeKind.Utc)));
                Assert.AreEqual(NpcSnapshotAuthority.LocalFallback, senorCtrl.ActiveAuthority);
                Vector3 senorDuringFallback = senorGo.transform.position;

                Assert.AreEqual(SnapshotAcceptResult.DuplicateTimestamp, senorCtrl.ApplyAuthoritativeStateDetailed(
                    MakeSenorDto("2026-11-05T06:50:10.000Z", -48f, forceResync: true),
                    forceResync: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.IsTrue(senorCtrl.IsWorldCoreAvailableNow);
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, senorCtrl.ActiveAuthority);
                Assert.AreEqual(senorDuringFallback.z, senorGo.transform.position.z, 0.001f);
                Assert.AreEqual(SnapshotAcceptResult.Accepted, senorCtrl.ApplyAuthoritativeStateDetailed(
                    MakeSenorDto("2026-11-05T06:50:18.000Z", -40f),
                    authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));

                // --- C. NpcWaypointMovementController: paused World Core keeps roster Fresh without re-applying duplicates ---
                Assert.IsTrue(mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                {
                    success = true,
                    evaluatedAt = "2026-11-04T17:00:00.000Z",
                    npcsList = new[] { MakeNpcDto("paused-test-npc", 5f, "2026-11-04T17:00:00.000Z", false) }
                }, snapImmediately: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                // Simulate 25s elapsed (legitimate forward lead extrapolation happens here),
                // then capture position immediately before the duplicate HTTP response arrives.
                mover.StepVisualMovement(25f);
                float npcPosBeforeDup = npcGo.transform.position.z;
                Assert.IsTrue(mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                {
                    success = true,
                    evaluatedAt = "2026-11-04T17:00:00.000Z",
                    npcsList = new[] { MakeNpcDto("paused-test-npc", 99f, "2026-11-04T17:00:00.000Z", true) }
                }, snapImmediately: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(AuthoritativeMovementState.Fresh, mover.movementAuthorityState);
                Assert.AreEqual(0f, mover.timeSinceLastSnapshot, 0.001f);
                Assert.AreEqual(npcPosBeforeDup, npcGo.transform.position.z, 0.001f, "Duplicate roster+snapImmediately must NOT re-apply positions.");

                // Real silence > 30s -> transitions legitimately to Stale
                mover.SimulateServerSilenceSecondsForTesting(31f);
                Assert.AreEqual(AuthoritativeMovementState.Stale, mover.movementAuthorityState);
                Assert.IsFalse(mover.IsWorldCoreAvailableNow);

                // Reconnect still paused on T1 -> Fresh/available again, NO snap to old duplicate payload
                Assert.IsTrue(mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                {
                    success = true,
                    evaluatedAt = "2026-11-04T17:00:00.000Z",
                    npcsList = new[] { MakeNpcDto("paused-test-npc", 99f, "2026-11-04T17:00:00.000Z", true) }
                }, snapImmediately: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(AuthoritativeMovementState.Fresh, mover.movementAuthorityState);
                Assert.AreEqual(npcPosBeforeDup, npcGo.transform.position.z, 0.001f);

                // Duplicate single-NPC snapshot with forceResync=true is also idempotent
                Assert.IsTrue(mover.ApplySingleNpcSnapshot(
                    MakeNpcDto("paused-test-npc", 88f, "2026-11-04T17:00:00.000Z", true),
                    snapImmediately: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(npcPosBeforeDup, npcGo.transform.position.z, 0.001f);

                yield return null;
            }
            finally
            {
                UnityEngine.Object.Destroy(npcGo);
                UnityEngine.Object.Destroy(host);
                UnityEngine.Object.Destroy(rimanGo);
                UnityEngine.Object.Destroy(senorGo);
            }
        }

        [UnityTest]
        public IEnumerator AllThreeControllers_IndependentAuthorityRecovery_AndStaleGuards()
        {
            // --- 1. NpcWaypointMovementController ---
            var host = new GameObject("SyncTest_MoverHost");
            var mover = host.AddComponent<NpcWaypointMovementController>();
            var npcGo = new GameObject("SyncTest_Npc");
            var pt = npcGo.AddComponent<InteractionPoint>();
            pt.characterId = "sync-test-npc";
            pt.category = InteractionCategory.StorefrontAttendant;
            var bob = npcGo.AddComponent<BobbleheadCharacter>();
            bob.Initialize(BobbleheadConfig.CreatePlayerConfig());
            var anim = npcGo.AddComponent<NpcAnimationController>();
            anim.Bind(pt, bob, bob.VisualRoot);

            // --- 2. ElRimanPeripheralController ---
            var rimanGo = new GameObject("SyncTest_ElRiman");
            var rimanBob = rimanGo.AddComponent<BobbleheadCharacter>();
            rimanBob.Initialize(BobbleheadConfig.CreateElRimanConfig());
            var rimanAnim = rimanGo.AddComponent<NpcAnimationController>();
            var rimanPt = rimanGo.AddComponent<InteractionPoint>();
            rimanPt.characterId = ElRimanRuntimeSpawner.CharacterId;
            rimanPt.category = InteractionCategory.PeripheralResident;
            rimanAnim.Bind(rimanPt, rimanBob, rimanBob.VisualRoot);
            var rimanCtrl = rimanGo.AddComponent<ElRimanPeripheralController>();

            // --- 3. ElSenorPeripheralController ---
            var senorGo = new GameObject("SyncTest_ElSenor");
            var senorBob = senorGo.AddComponent<BobbleheadCharacter>();
            senorBob.Initialize(BobbleheadConfig.CreateElSenorDeLosSuelosConfig());
            var senorAnim = senorGo.AddComponent<NpcAnimationController>();
            var senorPt = senorGo.AddComponent<InteractionPoint>();
            senorPt.characterId = ElSenorRuntimeSpawner.CharacterId;
            senorPt.category = InteractionCategory.PeripheralResident;
            senorAnim.Bind(senorPt, senorBob, senorBob.VisualRoot);
            var senorCtrl = senorGo.AddComponent<ElSenorPeripheralController>();

            try
            {
                mover.DiscoverSceneReferences();

                // Waypoint Controller: World Core at 2026-11-04 -> LocalFallback at 2026-12-26 -> World Core recovers at 2026-11-04T17:00:05Z
                Assert.IsTrue(mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                {
                    success = true,
                    evaluatedAt = "2026-11-04T17:00:00.000Z",
                    npcsList = new[] { MakeNpcDto("sync-test-npc", 0f, "2026-11-04T17:00:00.000Z", false) }
                }, snapImmediately: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, mover.ActiveAuthority);

                Assert.IsTrue(mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                {
                    success = true,
                    evaluatedAt = "2026-12-26T02:00:00.000Z",
                    npcsList = new[] { MakeNpcDto("sync-test-npc", 1f, "2026-12-26T02:00:00.000Z", false) }
                }, snapImmediately: false, authority: NpcSnapshotAuthority.LocalFallback, requireTimestamp: true));
                Assert.AreEqual(NpcSnapshotAuthority.LocalFallback, mover.ActiveAuthority);

                // Server recovers with simulated timestamp EARLIER than LocalFallback -> ACCEPTED!
                Assert.IsTrue(mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                {
                    success = true,
                    evaluatedAt = "2026-11-04T17:00:05.000Z",
                    npcsList = new[] { MakeNpcDto("sync-test-npc", 2f, "2026-11-04T17:00:05.000Z", false) }
                }, snapImmediately: false, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, mover.ActiveAuthority);

                // Missing / stale / forced-stale World Core MUST be rejected without resetting freshness
                mover.timeSinceLastSnapshot = 7.5f;
                Assert.IsFalse(mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                {
                    success = true,
                    evaluatedAt = "",
                    npcsList = new[] { MakeNpcDto("sync-test-npc", 3f, "", false) }
                }, snapImmediately: false, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(1, mover.RejectedMissingSnapshotCount);
                Assert.AreEqual(7.5f, mover.timeSinceLastSnapshot, 0.001f);

                Assert.IsFalse(mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                {
                    success = true,
                    evaluatedAt = "2026-11-04T17:00:01.000Z",
                    npcsList = new[] { MakeNpcDto("sync-test-npc", 3f, "2026-11-04T17:00:01.000Z", true) }
                }, snapImmediately: false, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(1, mover.RejectedStaleSnapshotCount);
                Assert.AreEqual(7.5f, mover.timeSinceLastSnapshot, 0.001f);

                // El Riman: World Core (2026-11-04) -> LocalFallback (2026-12-26) -> World Core recovers (2026-11-04T16:00:05Z)
                Assert.AreEqual(SnapshotAcceptResult.Accepted, rimanCtrl.ApplyAuthoritativeStateDetailed(
                    MakeRimanDto("2026-11-04T15:59:30.000Z", -40f),
                    authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                rimanCtrl.ApplyDeterministicLocalClockFallback(new DateTime(2026, 12, 26, 2, 0, 0, DateTimeKind.Utc), forceResync: false);
                Assert.AreEqual(NpcSnapshotAuthority.LocalFallback, rimanCtrl.ActiveAuthority);
                Assert.AreEqual(SnapshotAcceptResult.Accepted, rimanCtrl.ApplyAuthoritativeStateDetailed(
                    MakeRimanDto("2026-11-04T15:59:35.000Z", -36f),
                    authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, rimanCtrl.ActiveAuthority);
                Assert.AreEqual(SnapshotAcceptResult.RejectedStaleTimestamp, rimanCtrl.ApplyAuthoritativeStateDetailed(
                    MakeRimanDto("2026-11-04T15:59:10.000Z", -50f, forceResync: true),
                    authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));

                // El Señor: World Core (2026-11-05) -> LocalFallback (2026-12-26) -> World Core recovers (2026-11-05T06:50:20Z)
                Assert.AreEqual(SnapshotAcceptResult.Accepted, senorCtrl.ApplyAuthoritativeStateDetailed(
                    MakeSenorDto("2026-11-05T06:50:10.000Z", -48f),
                    authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                senorCtrl.ApplyDeterministicLocalClockFallback(new DateTime(2026, 12, 26, 2, 0, 0, DateTimeKind.Utc), forceResync: false);
                Assert.AreEqual(NpcSnapshotAuthority.LocalFallback, senorCtrl.ActiveAuthority);
                Assert.AreEqual(SnapshotAcceptResult.Accepted, senorCtrl.ApplyAuthoritativeStateDetailed(
                    MakeSenorDto("2026-11-05T06:50:20.000Z", -38f),
                    authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, senorCtrl.ActiveAuthority);
                Assert.AreEqual(SnapshotAcceptResult.RejectedStaleTimestamp, senorCtrl.ApplyAuthoritativeStateDetailed(
                    MakeSenorDto("2026-11-05T06:50:01.000Z", -55f, forceResync: true),
                    authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));

                yield return null;
            }
            finally
            {
                UnityEngine.Object.Destroy(npcGo);
                UnityEngine.Object.Destroy(host);
                UnityEngine.Object.Destroy(rimanGo);
                UnityEngine.Object.Destroy(senorGo);
            }
        }

        private static NpcMovementSnapshotDto MakeNpcDto(string id, float z, string evalAt, bool forceResync)
        {
            return new NpcMovementSnapshotDto
            {
                npcId = id,
                movementState = "moving",
                currentSpeedMps = 1.05f,
                maxCatchUpSpeedMps = 1.31f,
                evaluatedAt = evalAt,
                forceResync = forceResync,
                position = new Vector3Dto { x = 0f, y = 0f, z = z },
                forwardHeading = new HeadingDto { x = 0f, z = 1f },
                activeSegmentEndPosition = new Vector3Dto { x = 0f, y = 0f, z = 20f }
            };
        }

        private static ElRimanWorldStateDto MakeRimanDto(string evalAt, float z, bool forceResync = false)
        {
            return new ElRimanWorldStateDto
            {
                npcId = ElRimanRuntimeSpawner.CharacterId,
                presencePhase = "inbound_walk",
                isPresentInScene = true,
                canInteract = true,
                movementState = "moving",
                activityState = "available",
                currentSpeedMps = 0.7277f,
                maxCatchUpSpeedMps = 0.91f,
                evaluatedAt = evalAt,
                forceResync = forceResync,
                position = new Vector3Dto { x = -8.85f, y = 0.2f, z = z },
                forwardHeading = new HeadingDto { x = 0f, z = 1f },
                activeSegmentEndPosition = new Vector3Dto { x = -8.85f, y = 0.2f, z = -10f }
            };
        }

        private static ElSenorWorldStateDto MakeSenorDto(string evalAt, float z, bool forceResync = false)
        {
            return new ElSenorWorldStateDto
            {
                npcId = ElSenorRuntimeSpawner.CharacterId,
                presencePhase = "surface_entry",
                isPresentInScene = true,
                canInteract = false,
                movementState = "moving",
                activityState = "available",
                currentSpeedMps = 1.20f,
                maxCatchUpSpeedMps = 1.50f,
                evaluatedAt = evalAt,
                forceResync = forceResync,
                position = new Vector3Dto { x = 9.65f, y = 0.2f, z = z },
                forwardHeading = new HeadingDto { x = 0f, z = 1f },
                activeSegmentEndPosition = new Vector3Dto { x = 9.65f, y = 0.2f, z = -10f },
                entryManholeId = "manhole_mariscal_azucenas"
            };
        }
    }
}
#endif
