#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.PlayMode.Tests
{
    /// <summary>
    /// Deterministic PlayMode tests exercising the REAL asynchronous <c>PollStateRoutine()</c>
    /// loop of both <see cref="ElRimanPeripheralController"/> and
    /// <see cref="ElSenorPeripheralController"/> with controllable monotonic time,
    /// controllable fallback UTC time, and a mock transport that holds HTTP requests pending.
    ///
    /// Covers scenarios A through H:
    /// A. Request dispatched and held pending without callback.
    /// B. Monotonic clock advances past 3.5 s.
    /// C. LocalFallback activates BEFORE 12 s while the original request is still pending.
    /// D. Fallback does NOT re-apply every frame and causes NO snaps/visual jumps.
    /// E. Reconnecting with a duplicate timestamp reclaims authority without re-applying state.
    /// F. Reconnecting with a newer timestamp accepts and applies state cleanly.
    /// G. Invalidated request generation ignores late callbacks completely.
    /// H. No concurrent/overlapping HTTP requests are dispatched while fallback runs.
    /// </summary>
    public class PeripheralPendingHttpFallbackPlayModeTests
    {
        private sealed class PendingCall<TResponse>
        {
            public int index;
            public Action<TResponse> onSuccess;
            public Action<string> onError;
        }

        [UnityTest]
        public IEnumerator ElRiman_PollStateRoutine_PendingHttpActivatesFallbackBeforeTimeout_ScenariosAToH()
        {
            double monoNow = 0.0;
            DateTime fallbackUtc = new DateTime(2026, 12, 26, 2, 0, 0, DateTimeKind.Utc);
            var pending = new List<PendingCall<ElRimanStateResponseDto>>();

            var go = new GameObject("PendingTest_ElRiman");
            var bob = go.AddComponent<BobbleheadCharacter>();
            bob.Initialize(BobbleheadConfig.CreateElRimanConfig());
            var anim = go.AddComponent<NpcAnimationController>();
            var pt = go.AddComponent<InteractionPoint>();
            pt.characterId = ElRimanRuntimeSpawner.CharacterId;
            pt.category = InteractionCategory.PeripheralResident;
            anim.Bind(pt, bob, bob.VisualRoot);
            var ctrl = go.AddComponent<ElRimanPeripheralController>();
            ctrl.BindComponents(pt, bob, anim, go.AddComponent<CapsuleCollider>());
            ctrl.ConfigureAsyncRuntimeForTesting(
                () => monoNow,
                () => fallbackUtc,
                (playerId, onSuccess, onError) =>
                {
                    pending.Add(new PendingCall<ElRimanStateResponseDto>
                    {
                        index = pending.Count + 1,
                        onSuccess = onSuccess,
                        onError = onError
                    });
                });

            try
            {
                // Yield two frames so Start() launches PollStateRoutine() and dispatches request #1 at tMono = 0.0.
                yield return null;
                yield return null;
                Assert.AreEqual(1, ctrl.DispatchedRequestCount, "PollStateRoutine must dispatch initial request #1.");
                Assert.IsTrue(ctrl.IsRequestInFlight);

                // Establish valid World Core baseline T1 through the real async callback.
                pending[0].onSuccess(MakeRimanResponse("2026-11-04T15:59:30.000Z", -40f));
                yield return null;
                Assert.IsFalse(ctrl.IsRequestInFlight);
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, ctrl.ActiveAuthority);
                Assert.IsTrue(ctrl.IsWorldCoreAvailableNow);
                Assert.AreEqual(0, ctrl.FallbackApplyCount);
                Assert.AreEqual(new DateTime(2026, 11, 4, 15, 59, 30, DateTimeKind.Utc), ctrl.LastWorldCoreWatermarkUtc);

                // A. Advance to tMono = 1.1 s -> request #2 dispatched and HELD PENDING (no callback).
                monoNow = 1.1;
                yield return null;
                Assert.AreEqual(2, ctrl.DispatchedRequestCount, "PollStateRoutine must dispatch request #2 on poll cadence.");
                Assert.IsTrue(ctrl.IsRequestInFlight);
                PendingCall<ElRimanStateResponseDto> req2 = pending[1];

                // B & C. Step monotonic time in 0.1 s increments up to 3.5 s: fallback MUST NOT activate yet.
                for (int step = 12; step <= 35; step++)
                {
                    monoNow = step * 0.1;
                    yield return null;
                    Assert.AreEqual(0, ctrl.FallbackApplyCount, $"Fallback must NOT activate at tMono={monoNow:F1}s (<= 3.5s).");
                    Assert.AreEqual(NpcSnapshotAuthority.WorldCore, ctrl.ActiveAuthority);
                    Assert.IsTrue(ctrl.IsRequestInFlight);
                }

                // Cross 3.5 s threshold -> tMono = 3.6 s while request #2 is STILL PENDING (< 12 s timeout!).
                monoNow = 3.6;
                yield return null;
                double activationTime = monoNow;
                Debug.Log($"[PendingHttpFallback] ElRiman activated LocalFallback at tMono={activationTime:F2}s (threshold=3.50s, ApiClient timeout=12.00s, request#2 still pending={ctrl.IsRequestInFlight})");
                Assert.Greater(activationTime, 3.5);
                Assert.Less(activationTime, 12.0);
                Assert.IsTrue(ctrl.IsRequestInFlight, "Request #2 must still be pending when fallback activates.");
                Assert.AreEqual(NpcSnapshotAuthority.LocalFallback, ctrl.ActiveAuthority);
                Assert.AreEqual(1, ctrl.FallbackApplyCount);
                Assert.AreEqual(2, ctrl.DispatchedRequestCount, "No overlapping request may be dispatched.");

                // D & H. Advance 15 frames (0.04 s each -> 3.64..4.20 s < 1.0 s cadence):
                // NO repetitive per-frame fallback re-apply, NO concurrent requests, NO snaps.
                for (int i = 0; i < 15; i++)
                {
                    monoNow += 0.04;
                    fallbackUtc = fallbackUtc.AddMilliseconds(40);
                    yield return null;
                    Assert.AreEqual(1, ctrl.FallbackApplyCount, $"Fallback must not re-apply on every frame (frame {i}, tMono={monoNow:F2}s).");
                    Assert.AreEqual(2, ctrl.DispatchedRequestCount, "Must not dispatch concurrent requests while request #2 is pending.");
                    Assert.IsTrue(ctrl.IsRequestInFlight);
                    Assert.AreEqual(NpcPositionResyncReason.None, ctrl.LastResyncReason, "Fallback tick must not trigger unexpected snap.");
                }

                // Cross fallback cadence (4.7 s - 3.6 s = 1.1 s >= 1.0 s) -> single controlled fallback tick.
                monoNow = 4.7;
                fallbackUtc = fallbackUtc.AddSeconds(1);
                yield return null;
                Assert.AreEqual(2, ctrl.FallbackApplyCount, "Fallback should update once per controlled cadence.");
                Assert.AreEqual(2, ctrl.DispatchedRequestCount, "Still no overlapping request while #2 is pending.");
                Assert.AreEqual(NpcPositionResyncReason.None, ctrl.LastResyncReason);

                // E. World Core answers pending request #2 with DUPLICATE timestamp T1 (+ stale z=-99 + forceResync=true).
                Vector3 posBeforeDup = go.transform.position;
                req2.onSuccess(MakeRimanResponse("2026-11-04T15:59:30.000Z", -99f, forceResync: true));
                Assert.IsFalse(ctrl.IsRequestInFlight, "Completing request #2 must clear in-flight flag immediately.");
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, ctrl.ActiveAuthority, "Duplicate T1 must reclaim World Core authority.");
                Assert.IsTrue(ctrl.IsWorldCoreAvailableNow, "Duplicate T1 must refresh monotonic availability.");
                Assert.AreEqual(posBeforeDup.z, go.transform.position.z, 0.001f, "Duplicate T1 must NOT re-apply or snap.");
                Assert.AreEqual(2, ctrl.FallbackApplyCount, "No additional fallback after duplicate reconnect.");

                // Stale and invalid timestamps MUST NOT refresh availability.
                // Next poll cadence fires cleanly on the next frame (tMono=4.7 - 1.1 >= 1.0 s) -> request #3.
                yield return null;
                Assert.AreEqual(3, ctrl.DispatchedRequestCount);
                Assert.AreEqual(2, ctrl.FallbackApplyCount, "Duplicate reconnect must keep World Core available.");
                pending[2].onSuccess(MakeRimanResponse("2026-11-04T15:59:10.000Z", -55f, forceResync: true));
                Assert.AreEqual(1, ctrl.RejectedStaleSnapshotCount);

                monoNow = 5.8;
                yield return null;
                Assert.AreEqual(4, ctrl.DispatchedRequestCount);
                pending[3].onSuccess(MakeRimanResponse("not-a-timestamp", -55f, forceResync: true));
                Assert.AreEqual(1, ctrl.RejectedInvalidSnapshotCount);

                // F. Newer timestamp T2 > T1 (still earlier than fallbackUtc wall clock 2026-12-26) -> ACCEPTED!
                monoNow = 6.9;
                yield return null;
                Assert.AreEqual(5, ctrl.DispatchedRequestCount);
                pending[4].onSuccess(MakeRimanResponse("2026-11-04T15:59:35.000Z", -36f));
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, ctrl.ActiveAuthority);
                Assert.IsTrue(ctrl.IsWorldCoreAvailableNow);
                Assert.AreEqual(new DateTime(2026, 11, 4, 15, 59, 35, DateTimeKind.Utc), ctrl.LastWorldCoreWatermarkUtc);

                // G. Hold request #6 pending past 13.0 s timeout -> generation invalidated -> late callback ignored completely.
                monoNow = 8.0;
                yield return null;
                Assert.AreEqual(6, ctrl.DispatchedRequestCount);
                PendingCall<ElRimanStateResponseDto> timedOutCall = pending[5];
                int genWhenDispatched = ctrl.CurrentRequestGeneration;
                Assert.IsTrue(ctrl.IsRequestInFlight);

                monoNow = 8.0 + 13.1; // 21.1 s -> exceeds RequestInFlightTimeoutSeconds (13.0 s)
                yield return null;
                Assert.Greater(ctrl.CurrentRequestGeneration, genWhenDispatched, "Timeout must invalidate generation.");
                Assert.AreEqual(7, ctrl.DispatchedRequestCount, "After timeout invalidation, next request may dispatch cleanly.");

                NpcSnapshotAuthority authBeforeLate = ctrl.ActiveAuthority;
                DateTime wmBeforeLate = ctrl.LastWorldCoreWatermarkUtc;
                bool availBeforeLate = ctrl.IsWorldCoreAvailableNow;
                Vector3 posBeforeLate = go.transform.position;
                int ignoredBefore = ctrl.IgnoredLateCallbackCount;

                timedOutCall.onSuccess(MakeRimanResponse("2026-11-04T16:59:59.000Z", -12f, forceResync: true));
                yield return null;

                Assert.AreEqual(ignoredBefore + 1, ctrl.IgnoredLateCallbackCount, "Late callback must be ignored.");
                Assert.AreEqual(authBeforeLate, ctrl.ActiveAuthority);
                Assert.AreEqual(wmBeforeLate, ctrl.LastWorldCoreWatermarkUtc);
                Assert.AreEqual(availBeforeLate, ctrl.IsWorldCoreAvailableNow);
                Assert.AreEqual(posBeforeLate.z, go.transform.position.z, 0.001f);
            }
            finally
            {
                UnityEngine.Object.Destroy(go);
            }
        }

        [UnityTest]
        public IEnumerator ElSenor_PollStateRoutine_PendingHttpActivatesFallbackBeforeTimeout_ScenariosAToH()
        {
            double monoNow = 0.0;
            DateTime fallbackUtc = new DateTime(2026, 12, 26, 2, 0, 0, DateTimeKind.Utc);
            var pending = new List<PendingCall<ElSenorStateResponseDto>>();

            var go = new GameObject("PendingTest_ElSenor");
            var bob = go.AddComponent<BobbleheadCharacter>();
            bob.Initialize(BobbleheadConfig.CreateElSenorDeLosSuelosConfig());
            var anim = go.AddComponent<NpcAnimationController>();
            var pt = go.AddComponent<InteractionPoint>();
            pt.characterId = ElSenorRuntimeSpawner.CharacterId;
            pt.category = InteractionCategory.PeripheralResident;
            anim.Bind(pt, bob, bob.VisualRoot);
            var ctrl = go.AddComponent<ElSenorPeripheralController>();
            ctrl.BindComponents(pt, bob, anim, go.AddComponent<CapsuleCollider>());
            ctrl.ConfigureAsyncRuntimeForTesting(
                () => monoNow,
                () => fallbackUtc,
                (playerId, onSuccess, onError) =>
                {
                    pending.Add(new PendingCall<ElSenorStateResponseDto>
                    {
                        index = pending.Count + 1,
                        onSuccess = onSuccess,
                        onError = onError
                    });
                });

            try
            {
                yield return null;
                yield return null;
                Assert.AreEqual(1, ctrl.DispatchedRequestCount);
                Assert.IsTrue(ctrl.IsRequestInFlight);

                pending[0].onSuccess(MakeSenorResponse("2026-11-05T06:50:10.000Z", -48f));
                yield return null;
                Assert.IsFalse(ctrl.IsRequestInFlight);
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, ctrl.ActiveAuthority);
                Assert.IsTrue(ctrl.IsWorldCoreAvailableNow);
                Assert.AreEqual(0, ctrl.FallbackApplyCount);
                Assert.AreEqual(new DateTime(2026, 11, 5, 6, 50, 10, DateTimeKind.Utc), ctrl.LastWorldCoreWatermarkUtc);

                // A. Dispatch request #2 and keep it pending.
                monoNow = 1.1;
                yield return null;
                Assert.AreEqual(2, ctrl.DispatchedRequestCount);
                Assert.IsTrue(ctrl.IsRequestInFlight);
                PendingCall<ElSenorStateResponseDto> req2 = pending[1];

                // B & C. Up to 3.5 s: no fallback.
                for (int step = 12; step <= 35; step++)
                {
                    monoNow = step * 0.1;
                    yield return null;
                    Assert.AreEqual(0, ctrl.FallbackApplyCount, $"Fallback must NOT activate at tMono={monoNow:F1}s (<= 3.5s).");
                    Assert.AreEqual(NpcSnapshotAuthority.WorldCore, ctrl.ActiveAuthority);
                    Assert.IsTrue(ctrl.IsRequestInFlight);
                }

                // Past 3.5 s -> activates immediately while request #2 stays pending (< 12 s).
                monoNow = 3.6;
                yield return null;
                double activationTime = monoNow;
                Debug.Log($"[PendingHttpFallback] ElSenor activated LocalFallback at tMono={activationTime:F2}s (threshold=3.50s, ApiClient timeout=12.00s, request#2 still pending={ctrl.IsRequestInFlight})");
                Assert.Greater(activationTime, 3.5);
                Assert.Less(activationTime, 12.0);
                Assert.IsTrue(ctrl.IsRequestInFlight);
                Assert.AreEqual(NpcSnapshotAuthority.LocalFallback, ctrl.ActiveAuthority);
                Assert.AreEqual(1, ctrl.FallbackApplyCount);
                Assert.AreEqual(2, ctrl.DispatchedRequestCount);

                // D & H. 15 frames within cadence -> no repetitive fallback, no overlapping requests, no snaps.
                for (int i = 0; i < 15; i++)
                {
                    monoNow += 0.04;
                    fallbackUtc = fallbackUtc.AddMilliseconds(40);
                    yield return null;
                    Assert.AreEqual(1, ctrl.FallbackApplyCount);
                    Assert.AreEqual(2, ctrl.DispatchedRequestCount);
                    Assert.IsTrue(ctrl.IsRequestInFlight);
                    Assert.AreEqual(NpcPositionResyncReason.None, ctrl.LastResyncReason);
                }

                monoNow = 4.7;
                fallbackUtc = fallbackUtc.AddSeconds(1);
                yield return null;
                Assert.AreEqual(2, ctrl.FallbackApplyCount);
                Assert.AreEqual(2, ctrl.DispatchedRequestCount);
                Assert.AreEqual(NpcPositionResyncReason.None, ctrl.LastResyncReason);

                // E. Pending request #2 resolves with duplicate timestamp T1 -> reclaims authority without re-applying.
                Vector3 posBeforeDup = go.transform.position;
                req2.onSuccess(MakeSenorResponse("2026-11-05T06:50:10.000Z", -12f, forceResync: true));
                Assert.IsFalse(ctrl.IsRequestInFlight, "Completing request #2 must clear in-flight flag immediately.");
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, ctrl.ActiveAuthority);
                Assert.IsTrue(ctrl.IsWorldCoreAvailableNow);
                Assert.AreEqual(posBeforeDup.z, go.transform.position.z, 0.001f);
                Assert.AreEqual(2, ctrl.FallbackApplyCount);

                // Stale and invalid timestamps rejected without refreshing availability.
                yield return null;
                Assert.AreEqual(3, ctrl.DispatchedRequestCount);
                Assert.AreEqual(2, ctrl.FallbackApplyCount);
                pending[2].onSuccess(MakeSenorResponse("2026-11-05T06:49:00.000Z", -55f, forceResync: true));
                Assert.AreEqual(1, ctrl.RejectedStaleSnapshotCount);

                monoNow = 5.8;
                yield return null;
                Assert.AreEqual(4, ctrl.DispatchedRequestCount);
                pending[3].onSuccess(MakeSenorResponse("bad-iso", -55f, forceResync: true));
                Assert.AreEqual(1, ctrl.RejectedInvalidSnapshotCount);

                // F. Newer timestamp T2 > T1 accepted cleanly.
                monoNow = 6.9;
                yield return null;
                Assert.AreEqual(5, ctrl.DispatchedRequestCount);
                pending[4].onSuccess(MakeSenorResponse("2026-11-05T06:50:18.000Z", -40f));
                Assert.AreEqual(NpcSnapshotAuthority.WorldCore, ctrl.ActiveAuthority);
                Assert.IsTrue(ctrl.IsWorldCoreAvailableNow);
                Assert.AreEqual(new DateTime(2026, 11, 5, 6, 50, 18, DateTimeKind.Utc), ctrl.LastWorldCoreWatermarkUtc);

                // G. Timeout invalidation & late callback ignored completely.
                monoNow = 8.0;
                yield return null;
                Assert.AreEqual(6, ctrl.DispatchedRequestCount);
                PendingCall<ElSenorStateResponseDto> timedOutCall = pending[5];
                int genWhenDispatched = ctrl.CurrentRequestGeneration;
                Assert.IsTrue(ctrl.IsRequestInFlight);

                monoNow = 8.0 + 13.1;
                yield return null;
                Assert.Greater(ctrl.CurrentRequestGeneration, genWhenDispatched);
                Assert.AreEqual(7, ctrl.DispatchedRequestCount);

                NpcSnapshotAuthority authBeforeLate = ctrl.ActiveAuthority;
                DateTime wmBeforeLate = ctrl.LastWorldCoreWatermarkUtc;
                bool availBeforeLate = ctrl.IsWorldCoreAvailableNow;
                Vector3 posBeforeLate = go.transform.position;
                int ignoredBefore = ctrl.IgnoredLateCallbackCount;

                timedOutCall.onSuccess(MakeSenorResponse("2026-11-05T07:59:59.000Z", -5f, forceResync: true));
                yield return null;

                Assert.AreEqual(ignoredBefore + 1, ctrl.IgnoredLateCallbackCount);
                Assert.AreEqual(authBeforeLate, ctrl.ActiveAuthority);
                Assert.AreEqual(wmBeforeLate, ctrl.LastWorldCoreWatermarkUtc);
                Assert.AreEqual(availBeforeLate, ctrl.IsWorldCoreAvailableNow);
                Assert.AreEqual(posBeforeLate.z, go.transform.position.z, 0.001f);
            }
            finally
            {
                UnityEngine.Object.Destroy(go);
            }
        }

        private static ElRimanStateResponseDto MakeRimanResponse(string evalAt, float z, bool forceResync = false)
        {
            return new ElRimanStateResponseDto
            {
                success = true,
                state = new ElRimanWorldStateDto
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
                }
            };
        }

        private static ElSenorStateResponseDto MakeSenorResponse(string evalAt, float z, bool forceResync = false)
        {
            return new ElSenorStateResponseDto
            {
                success = true,
                state = new ElSenorWorldStateDto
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
                }
            };
        }
    }
}
#endif
