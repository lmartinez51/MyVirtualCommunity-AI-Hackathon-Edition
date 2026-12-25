#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.PlayMode.Tests
{
    /// <summary>
    /// Runtime verification of ACTUAL displacement limits, explicit resynchronization vs.
    /// ordinary locomotion (>10m distance without forceResync must NEVER snap),
    /// El Señor's measured-speed visual gait (no 92% artificial floor),
    /// and grounded biomechanics across flat floor + 10-degree inclined ramp.
    /// </summary>
    public class NpcControllerRuntimeLimitsPlayModeTests
    {
        [UnityTest]
        public IEnumerator NpcWaypointMovementController_Enforces125xLimit_AndExplicitResyncOnly()
        {
            const string npcId = "runtime-limit-waypoint-npc";
            var host = new GameObject("Test_WaypointMover");
            var mover = host.AddComponent<NpcWaypointMovementController>();

            var npcGo = new GameObject($"NPC_{npcId}");
            var pt = npcGo.AddComponent<InteractionPoint>();
            pt.characterId = npcId;
            pt.category = InteractionCategory.StorefrontAttendant;
            pt.canInteract = true;
            var bob = npcGo.AddComponent<BobbleheadCharacter>();
            bob.Initialize(BobbleheadConfig.CreatePlayerConfig());
            var anim = npcGo.AddComponent<NpcAnimationController>();
            anim.Bind(pt, bob, bob.VisualRoot);

            try
            {
                mover.DiscoverSceneReferences();

                // 1. Initial placement snaps cleanly (InitialPlacement)
                mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                {
                    npcId = npcId,
                    movementState = "moving",
                    currentSpeedMps = 1.20f,
                    maxCatchUpSpeedMps = 1.50f,
                    position = new Vector3Dto { x = 0f, y = 0f, z = 0f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f },
                    activeSegmentEndPosition = new Vector3Dto { x = 0f, y = 0f, z = 40f }
                }, snapImmediately: false);
                Assert.AreEqual(NpcPositionResyncReason.InitialPlacement, mover.GetTargetResyncReason(npcId));

                // 2. Large (>10m) unexpected shift WITHOUT forceResync MUST NOT snap; step speed <= 1.50 m/s
                float dt = 1f / 60f;
                mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                {
                    npcId = npcId,
                    movementState = "moving",
                    currentSpeedMps = 1.20f,
                    maxCatchUpSpeedMps = 1.50f,
                    position = new Vector3Dto { x = 0f, y = 0f, z = 18f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f },
                    activeSegmentEndPosition = new Vector3Dto { x = 0f, y = 0f, z = 40f },
                    forceResync = false
                }, snapImmediately: false);
                Assert.AreEqual(NpcPositionResyncReason.None, mover.GetTargetResyncReason(npcId));

                float maxObservedSpeed = 0f;
                for (int i = 0; i < 60; i++)
                {
                    Vector3 prev = npcGo.transform.position;
                    mover.StepVisualMovement(dt);
                    float stepSpeed = Vector2.Distance(
                        new Vector2(prev.x, prev.z),
                        new Vector2(npcGo.transform.position.x, npcGo.transform.position.z)) / dt;
                    if (stepSpeed > maxObservedSpeed) maxObservedSpeed = stepSpeed;
                }
                Assert.LessOrEqual(maxObservedSpeed, 1.505f,
                    $"Ordinary catch-up exceeded 1.25x ceiling (observed={maxObservedSpeed:F3} m/s).");
                Assert.Less(npcGo.transform.position.z, 2.0f,
                    "Target >10m away without forceResync must not teleport/snap.");

                // 3. Explicit authoritative resync DOES snap immediately and records ExplicitAuthoritativeResync
                mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                {
                    npcId = npcId,
                    movementState = "moving",
                    currentSpeedMps = 1.20f,
                    maxCatchUpSpeedMps = 1.50f,
                    position = new Vector3Dto { x = 0f, y = 0f, z = 25f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f },
                    activeSegmentEndPosition = new Vector3Dto { x = 0f, y = 0f, z = 40f },
                    forceResync = true
                }, snapImmediately: false);
                Assert.AreEqual(NpcPositionResyncReason.ExplicitAuthoritativeResync, mover.GetTargetResyncReason(npcId));
                Assert.AreEqual(25f, npcGo.transform.position.z, 0.05f);

                // 4. Stop and resume cleanly without residual overshoot
                mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                {
                    npcId = npcId,
                    movementState = "stationary",
                    currentSpeedMps = 0f,
                    maxCatchUpSpeedMps = 1.50f,
                    position = new Vector3Dto { x = 0f, y = 0f, z = 25f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f }
                }, snapImmediately: false);
                for (int i = 0; i < 30; i++) mover.StepVisualMovement(dt);
                Assert.AreEqual(25f, npcGo.transform.position.z, 0.05f);

                yield return null;
            }
            finally
            {
                Object.Destroy(npcGo);
                Object.Destroy(host);
            }
        }

        [UnityTest]
        public IEnumerator ElRimanPeripheralController_Enforces091MaxCatchUp_AndExplicitResyncOnly()
        {
            var go = new GameObject("Test_ElRiman");
            var bob = go.AddComponent<BobbleheadCharacter>();
            bob.Initialize(BobbleheadConfig.CreateElRimanConfig());
            var anim = go.AddComponent<NpcAnimationController>();
            var pt = go.AddComponent<InteractionPoint>();
            pt.characterId = ElRimanRuntimeSpawner.CharacterId;
            pt.category = InteractionCategory.PeripheralResident;
            anim.Bind(pt, bob, bob.VisualRoot);
            var ctrl = go.AddComponent<ElRimanPeripheralController>();

            try
            {
                // Initial placement
                ctrl.ApplyAuthoritativeState(new ElRimanWorldStateDto
                {
                    npcId = ElRimanRuntimeSpawner.CharacterId,
                    presencePhase = "inbound_walk",
                    isPresentInScene = true,
                    canInteract = true,
                    movementState = "moving",
                    activityState = "available",
                    currentSpeedMps = 0.7277f,
                    maxCatchUpSpeedMps = 0.91f,
                    position = new Vector3Dto { x = -8.85f, y = 0.2f, z = -40f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f },
                    activeSegmentEndPosition = new Vector3Dto { x = -8.85f, y = 0.2f, z = -10f }
                });
                Assert.AreEqual(NpcPositionResyncReason.InitialPlacement, ctrl.LastResyncReason);
                Assert.AreEqual(0.91f, ctrl.AuthoritativeMaxCatchUpSpeedMps, 0.0001f);

                // >10m shift WITHOUT forceResync MUST NOT snap; step speed <= 0.91 m/s
                ctrl.ApplyAuthoritativeState(new ElRimanWorldStateDto
                {
                    npcId = ElRimanRuntimeSpawner.CharacterId,
                    presencePhase = "inbound_walk",
                    isPresentInScene = true,
                    canInteract = true,
                    movementState = "moving",
                    activityState = "available",
                    currentSpeedMps = 0.7277f,
                    maxCatchUpSpeedMps = 0.91f,
                    position = new Vector3Dto { x = -8.85f, y = 0.2f, z = -22f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f },
                    activeSegmentEndPosition = new Vector3Dto { x = -8.85f, y = 0.2f, z = -10f },
                    forceResync = false
                }, forceResync: false);
                Assert.AreEqual(NpcPositionResyncReason.None, ctrl.LastResyncReason);

                float dt = 1f / 60f;
                float maxObserved = 0f;
                for (int i = 0; i < 60; i++)
                {
                    Vector3 prev = go.transform.position;
                    ctrl.StepVisualMovement(dt);
                    float spd = Vector2.Distance(
                        new Vector2(prev.x, prev.z),
                        new Vector2(go.transform.position.x, go.transform.position.z)) / dt;
                    if (spd > maxObserved) maxObserved = spd;
                }
                Assert.LessOrEqual(maxObserved, 0.915f, $"El Riman exceeded 1.25x ceiling (observed={maxObserved:F3} m/s).");
                Assert.Less(go.transform.position.z, -38f, "El Riman must NOT snap on ordinary >10m lag without forceResync.");
                Assert.AreEqual(NpcGaitStrategy.CrutchSwingThrough, anim.ActiveLocomotionProfile.gaitStrategy);

                // Explicit resync
                ctrl.ApplyAuthoritativeState(new ElRimanWorldStateDto
                {
                    npcId = ElRimanRuntimeSpawner.CharacterId,
                    presencePhase = "inbound_walk",
                    isPresentInScene = true,
                    canInteract = true,
                    movementState = "moving",
                    activityState = "available",
                    currentSpeedMps = 0.7277f,
                    maxCatchUpSpeedMps = 0.91f,
                    position = new Vector3Dto { x = -8.85f, y = 0.2f, z = -20f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f },
                    activeSegmentEndPosition = new Vector3Dto { x = -8.85f, y = 0.2f, z = -10f },
                    forceResync = true
                }, forceResync: false);
                Assert.AreEqual(NpcPositionResyncReason.ExplicitAuthoritativeResync, ctrl.LastResyncReason);
                Assert.AreEqual(-20f, go.transform.position.z, 0.05f);

                yield return null;
            }
            finally
            {
                Object.Destroy(go);
            }
        }

        [UnityTest]
        public IEnumerator ElSenorPeripheralController_TracksMeasuredSpeedWithout92Floor_AndEnforcesResync()
        {
            var go = new GameObject("Test_ElSenor");
            var bob = go.AddComponent<BobbleheadCharacter>();
            bob.Initialize(BobbleheadConfig.CreateElSenorDeLosSuelosConfig());
            var anim = go.AddComponent<NpcAnimationController>();
            var pt = go.AddComponent<InteractionPoint>();
            pt.characterId = ElSenorRuntimeSpawner.CharacterId;
            pt.category = InteractionCategory.PeripheralResident;
            anim.Bind(pt, bob, bob.VisualRoot);
            var ctrl = go.AddComponent<ElSenorPeripheralController>();

            try
            {
                // Initial placement in surface_entry
                ctrl.ApplyAuthoritativeState(new ElSenorWorldStateDto
                {
                    npcId = ElSenorRuntimeSpawner.CharacterId,
                    presencePhase = "surface_entry",
                    isPresentInScene = true,
                    canInteract = false,
                    movementState = "moving",
                    activityState = "available",
                    currentSpeedMps = 0.30f, // intentionally low speed to prove NO 92% floor!
                    maxCatchUpSpeedMps = 0.38f,
                    progression = 0.1f,
                    position = new Vector3Dto { x = 9.65f, y = 0.2f, z = -50f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f },
                    activeSegmentEndPosition = new Vector3Dto { x = 9.65f, y = 0.2f, z = -20f },
                    entryManholeId = "manhole_mariscal_azucenas",
                    isFirstNight = true
                });
                Assert.AreEqual(NpcPositionResyncReason.InitialPlacement, ctrl.LastResyncReason);

                // Wait-free low-speed test: send stationary then slow moving target (0.35 m/s) -> VisualSpeedMps must NOT jump to 0.92 * 1.20 = 1.104 m/s!
                float dt = 1f / 60f;
                for (int i = 0; i < 60; i++)
                {
                    ctrl.ApplyAuthoritativeState(new ElSenorWorldStateDto
                    {
                        npcId = ElSenorRuntimeSpawner.CharacterId,
                        presencePhase = "walk_to_door",
                        isPresentInScene = true,
                        canInteract = false,
                        movementState = "moving",
                        activityState = "available",
                        currentSpeedMps = 0.35f,
                        maxCatchUpSpeedMps = 0.44f,
                        progression = 0.0f,
                        position = new Vector3Dto { x = 9.65f, y = 0.2f, z = -50f + 0.35f * (i + 1) * dt },
                        forwardHeading = new HeadingDto { x = 0f, z = 1f },
                        activeSegmentEndPosition = new Vector3Dto { x = 9.65f, y = 0.2f, z = -20f },
                        entryManholeId = "manhole_mariscal_azucenas",
                        isFirstNight = false,
                        forceResync = false
                    }, forceResync: false);
                    ctrl.StepVisualMovement(dt);
                }
                Assert.Less(ctrl.VisualSpeedMps, 0.70f,
                    $"El Señor visual speed must reflect measured displacement (no 92% artificial floor of 1.104 m/s). Actual={ctrl.VisualSpeedMps:F3}");

                // Stop -> VisualSpeedMps decays smoothly near zero
                ctrl.ApplyAuthoritativeState(new ElSenorWorldStateDto
                {
                    npcId = ElSenorRuntimeSpawner.CharacterId,
                    presencePhase = "wait_at_nudo",
                    isPresentInScene = true,
                    canInteract = true,
                    movementState = "stationary",
                    activityState = "available",
                    currentSpeedMps = 0f,
                    maxCatchUpSpeedMps = 1.50f,
                    progression = 0f,
                    position = new Vector3Dto { x = go.transform.position.x, y = go.transform.position.y, z = go.transform.position.z },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f },
                    entryManholeId = "manhole_mariscal_azucenas"
                });
                for (int i = 0; i < 60; i++) ctrl.StepVisualMovement(dt);
                Assert.Less(ctrl.VisualSpeedMps, 0.05f, "El Señor visual speed must settle near 0 when stationary.");

                // >10m shift WITHOUT forceResync MUST NOT snap; step speed <= 1.50 m/s
                float zBefore = go.transform.position.z;
                ctrl.ApplyAuthoritativeState(new ElSenorWorldStateDto
                {
                    npcId = ElSenorRuntimeSpawner.CharacterId,
                    presencePhase = "surface_entry",
                    isPresentInScene = true,
                    canInteract = false,
                    movementState = "moving",
                    activityState = "available",
                    currentSpeedMps = 1.20f,
                    maxCatchUpSpeedMps = 1.50f,
                    progression = 0.5f,
                    position = new Vector3Dto { x = 9.65f, y = 0.2f, z = zBefore + 18f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f },
                    activeSegmentEndPosition = new Vector3Dto { x = 9.65f, y = 0.2f, z = zBefore + 30f },
                    entryManholeId = "manhole_mariscal_azucenas",
                    forceResync = false
                }, forceResync: false);
                Assert.AreEqual(NpcPositionResyncReason.None, ctrl.LastResyncReason);

                float maxStepSpeed = 0f;
                for (int i = 0; i < 60; i++)
                {
                    Vector3 prev = go.transform.position;
                    ctrl.StepVisualMovement(dt);
                    float spd = Vector2.Distance(
                        new Vector2(prev.x, prev.z),
                        new Vector2(go.transform.position.x, go.transform.position.z)) / dt;
                    if (spd > maxStepSpeed) maxStepSpeed = spd;
                }
                Assert.LessOrEqual(maxStepSpeed, 1.505f, $"El Señor exceeded 1.25x ceiling (observed={maxStepSpeed:F3} m/s).");
                Assert.Less(go.transform.position.z, zBefore + 3.0f, "El Señor must NOT snap on >10m lag without forceResync.");

                // Explicit resync snaps cleanly
                ctrl.ApplyAuthoritativeState(new ElSenorWorldStateDto
                {
                    npcId = ElSenorRuntimeSpawner.CharacterId,
                    presencePhase = "surface_entry",
                    isPresentInScene = true,
                    canInteract = false,
                    movementState = "moving",
                    activityState = "available",
                    currentSpeedMps = 1.20f,
                    maxCatchUpSpeedMps = 1.50f,
                    progression = 0.5f,
                    position = new Vector3Dto { x = 9.65f, y = 0.2f, z = zBefore + 18f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f },
                    entryManholeId = "manhole_mariscal_azucenas",
                    forceResync = true
                }, forceResync: false);
                Assert.AreEqual(NpcPositionResyncReason.ExplicitAuthoritativeResync, ctrl.LastResyncReason);
                Assert.AreEqual(zBefore + 18f, go.transform.position.z, 0.05f);

                yield return null;
            }
            finally
            {
                Object.Destroy(go);
            }
        }

        [UnityTest]
        public IEnumerator GroundedBiomechanics_FlatFloorAnd10DegRamp_TracksSlopeWithoutDrift()
        {
            const string npcId = "ramp-bio-npc";
            var flat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flat.name = "Test_FlatFloor";
            flat.transform.position = new Vector3(100f, -0.5f, 0f);
            flat.transform.localScale = new Vector3(6f, 1f, 8f); // top surface at Y = 0.0

            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = "Test_InclinedRamp";
            ramp.transform.localScale = new Vector3(6f, 1f, 10f);
            // Tilted 10 deg ascending along +Z starting near Z = 4, Y = 0
            ramp.transform.rotation = Quaternion.Euler(-10f, 0f, 0f);
            ramp.transform.position = new Vector3(100f, 0.37f, 8.9f);

            var host = new GameObject("Test_RampMoverHost");
            var mover = host.AddComponent<NpcWaypointMovementController>();

            var npcGo = new GameObject($"NPC_{npcId}");
            var pt = npcGo.AddComponent<InteractionPoint>();
            pt.characterId = npcId;
            pt.category = InteractionCategory.StorefrontAttendant;
            pt.canInteract = true;
            var bob = npcGo.AddComponent<BobbleheadCharacter>();
            bob.Initialize(BobbleheadConfig.CreatePlayerConfig());
            var anim = npcGo.AddComponent<NpcAnimationController>();
            anim.Bind(pt, bob, bob.VisualRoot);

            try
            {
                yield return new WaitForFixedUpdate();
                mover.DiscoverSceneReferences();
                mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                {
                    npcId = npcId,
                    movementState = "moving",
                    currentSpeedMps = 0.92f,
                    maxCatchUpSpeedMps = 1.15f,
                    position = new Vector3Dto { x = 100f, y = 0f, z = 1f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f },
                    activeSegmentEndPosition = new Vector3Dto { x = 100f, y = 1.5f, z = 12f }
                }, snapImmediately: true);

                float initialY = npcGo.transform.position.y;
                float dt = 1f / 60f;
                float[] speeds = { 0.92f, 1.05f, 1.48f };

                // Walk 360 frames (6s) transitioning slow -> normal -> agile up the 10° ramp
                for (int frame = 0; frame < 360; frame++)
                {
                    float speed = speeds[Mathf.Min(2, frame / 120)];
                    float targetZ = 1f + frame * dt * 1.10f;
                    mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                    {
                        npcId = npcId,
                        movementState = "moving",
                        currentSpeedMps = speed,
                        maxCatchUpSpeedMps = NpcLocomotionRecoveryPolicy.ComputeContractMaxCatchUpSpeed(speed),
                        position = new Vector3Dto { x = 100f, y = npcGo.transform.position.y, z = targetZ },
                        forwardHeading = new HeadingDto { x = 0f, z = 1f },
                        activeSegmentEndPosition = new Vector3Dto { x = 100f, y = 2.0f, z = 13f }
                    }, snapImmediately: false);
                    mover.StepVisualMovement(dt);
                    anim.StepPresentation(dt);
                }

                // Confirm elevation rose along the ramp surface (no staying pinned to flat Y=0)
                Assert.Greater(npcGo.transform.position.y, initialY + 0.45f,
                    $"NPC must climb the 10° ramp surface (initialY={initialY:F3}, finalY={npcGo.transform.position.y:F3}).");

                // Stop cleanly and confirm hip/knee/foot settle back without cumulative rotation drift
                mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                {
                    npcId = npcId,
                    movementState = "stationary",
                    currentSpeedMps = 0f,
                    maxCatchUpSpeedMps = 1.85f,
                    position = new Vector3Dto { x = 100f, y = npcGo.transform.position.y, z = npcGo.transform.position.z },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f }
                }, snapImmediately: false);
                for (int i = 0; i < 90; i++)
                {
                    mover.StepVisualMovement(dt);
                    anim.StepPresentation(dt);
                }
                Assert.IsFalse(anim.IsWalkingActive);
                Assert.Less(Quaternion.Angle(bob.LeftLegRoot.localRotation, Quaternion.identity), 3.5f);
                Assert.Less(Quaternion.Angle(bob.LeftLowerLeg.localRotation, Quaternion.identity), 3.5f);
            }
            finally
            {
                Object.Destroy(npcGo);
                Object.Destroy(host);
                Object.Destroy(flat);
                Object.Destroy(ramp);
            }
        }
    }
}
#endif
