using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Api;

namespace MyVirtualCommunity.Client.World
{
    public enum AuthoritativeMovementState
    {
        Unknown,
        Fresh,
        Stale
    }

    /// <summary>
    /// Presentation-Only Controller for Deterministic NPC Waypoint Movement.
    ///
    /// Architectural Invariants:
    /// 1. World Core remains authoritative:
    ///    - Canonical positions, waypoint routes, headings, and arrival states originate from the backend.
    /// 2. Unity NEVER chooses routes, destinations, or departure/arrival times.
    /// 3. Unity smoothly interpolates visual transforms towards backend-provided positions.
    /// 4. When disconnected, retains last known positions without fabricating movement.
    /// </summary>
    public class NpcWaypointMovementController : MonoBehaviour
    {
        [Header("Backend Transport & Polling")]
        [Tooltip("Reference to the HTTP API client.")]
        public ApiClient apiClient;

        [Tooltip("Seconds between movement state polling queries.")]
        [Range(1f, 10f)]
        public float pollIntervalSeconds = 1.0f;

        [Header("Presentation Interpolation")]
        [Tooltip("Interpolation speed in meters per second (must exceed max World Core NPC speed).")]
        public float positionLerpSpeed = 6.0f;

        [Tooltip("Rotation interpolation speed in degrees per second.")]
        public float rotationLerpSpeed = 7.0f;

        [Header("Authoritative State Tracking")]
        [Tooltip("Current communication state with authoritative World Core movement service.")]
        public AuthoritativeMovementState movementAuthorityState = AuthoritativeMovementState.Unknown;

        [Tooltip("Authoritative civil time reported by the server.")]
        public string lastAuthoritativeCivilTime = "";

        [Tooltip("Seconds since last successful movement snapshot receipt.")]
        public float timeSinceLastSnapshot = 0f;

        private const float StaleThresholdSeconds = 30f;

        private class NpcPresentationTarget
        {
            public InteractionPoint point;
            public Transform visualTransform;
            public NpcAnimationController animationController;
            public Vector3 targetPosition;
            public Vector3 targetHeading;
            public Vector3 initialVisualWorldPos;
            public Quaternion initialVisualWorldRot;
            public Vector3 initialVisualLocalPos;
            public Quaternion initialVisualLocalRot;
            public bool isVisualDetachedSibling = false;
            public string primaryWaypointId = "";
            public string movementState = "stationary";
            public string currentWaypointId = "";
            public string destinationWaypointId = "";
            public string activeRouteId = "";
            public float progression = 0f;
            public string behaviorProfileType = "";
            public string autonomousBehaviorState = "";
            public string controlMode = "";
            public string patrolDirection = "none";
            public int patrolCycleIndex = 0;
            public bool isSuspendedByPlayerInteraction = false;
            public string passingEncounterPartnerNpcId = "";
            public string passingEncounterType = "";
            public string businessDomainId = "";
            public bool withinAuthorizedDomain = true;
            public string businessLifecycleState = "";
            public bool shutterClosedPermitted = false;
            public bool hasAuthoritativeLifecycleShutter = false;
            public float authoritativeSpeedMps = 0f;
            public float authoritativeMaxCatchUpSpeedMps = 0f;
            public NpcPositionResyncReason lastResyncReason = NpcPositionResyncReason.None;
            public readonly NpcAuthorityClockCoordinator clockCoordinator = new NpcAuthorityClockCoordinator();
            public float secondsSinceTargetUpdate = 0f;
            public Vector3 activeSegmentEndPosition = Vector3.zero;
            public bool hasActiveSegmentEnd = false;
            public Vector3 nextSegmentHeading = Vector3.zero;
            public bool hasNextSegmentHeading = false;
            public float visualSpeedMps = 0f;
            public Vector3 lastVisualWorldPos;
            public bool hasLastVisualPos = false;
            public bool hasReceivedAuthoritativeSnapshot = false;
            public bool isVisualHiddenAwaitingInitialSync = false;
            public bool hasValidTarget = false;
            public float activePlayerAvoidSide = 0f;
            public float playerBlockedElapsed = 0f;
            public float bottleneckYieldElapsed = 0f;
            public float smoothedLateralOffset = 0f;
        }

        private static void SetTargetVisualRenderersVisible(NpcPresentationTarget target, bool visible)
        {
            if (target == null) return;
            Transform root = target.visualTransform != null ? target.visualTransform : (target.point != null ? target.point.transform : null);
            if (root != null)
            {
                Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null) renderers[i].enabled = visible;
                }
            }
            if (target.point != null)
            {
                target.point.isHiddenUntilAuthoritativeSync = !visible;
            }
            target.isVisualHiddenAwaitingInitialSync = !visible;
        }

        private static float ResolveGroundedSurfaceY(Vector3 candidatePos)
        {
            return NpcGroundingUtility.ResolveGroundedSurfaceY(candidatePos);
        }

        private static Vector3 ClampBusinessDomainPresentationBoundsXZ(string npcId, Vector3 candidate)
        {
            if (string.Equals(npcId, "carlos-farmacia-attendant", StringComparison.OrdinalIgnoreCase))
            {
                candidate.x = Mathf.Clamp(candidate.x, 7.80f, 11.40f);
                candidate.z = Mathf.Clamp(candidate.z, -3.20f, 4.40f);
            }
            return candidate;
        }

        private static Vector3 FlatNormalized(Vector3 v)
        {
            v.y = 0f;
            float sqr = v.sqrMagnitude;
            return sqr > 0.000001f ? v / Mathf.Sqrt(sqr) : Vector3.zero;
        }

        private Vector3 ComputeContinuousGoal(
            NpcPresentationTarget target,
            out Vector3 effectiveHeading,
            out bool foldedPastCorner,
            out Vector3 cornerPosition)
        {
            Vector3 goal = target.targetPosition;
            effectiveHeading = FlatNormalized(target.targetHeading);
            foldedPastCorner = false;
            cornerPosition = target.hasActiveSegmentEnd ? target.activeSegmentEndPosition : target.targetPosition;

            if (movementAuthorityState == AuthoritativeMovementState.Fresh &&
                target.movementState == "moving" &&
                !target.isSuspendedByPlayerInteraction &&
                target.authoritativeSpeedMps > 0.05f &&
                target.targetHeading.sqrMagnitude > 0.001f)
            {
                float maxLeadSeconds = Mathf.Min(1.05f, Mathf.Max(0.25f, pollIntervalSeconds * 1.05f));
                float leadSec = Mathf.Clamp(target.secondsSinceTargetUpdate, 0f, maxLeadSeconds);
                float leadDist = target.authoritativeSpeedMps * leadSec;

                if (target.hasActiveSegmentEnd)
                {
                    float distToSegEnd = Vector3.Distance(target.targetPosition, target.activeSegmentEndPosition);
                    if (string.Equals(target.behaviorProfileType, "bridge_patrol", StringComparison.OrdinalIgnoreCase) &&
                        leadDist > distToSegEnd)
                    {
                        Vector3 continuationDir = target.hasNextSegmentHeading
                            ? FlatNormalized(target.nextSegmentHeading)
                            : FlatNormalized(target.targetHeading);
                        if (continuationDir.sqrMagnitude < 0.001f)
                        {
                            continuationDir = FlatNormalized(target.targetHeading);
                        }
                        float leftover = leadDist - distToSegEnd;
                        foldedPastCorner = true;
                        cornerPosition = target.activeSegmentEndPosition;
                        goal = target.activeSegmentEndPosition + continuationDir * leftover;
                        effectiveHeading = continuationDir;
                        // Fold second corner of the 1.18m north ramp-to-concourse U-turn so fast walkers (1.48 m/s)
                        // never overrun X=15.70 toward the X=16.34 east parapet before the next poll arrives.
                        if (continuationDir.x > 0.5f && goal.x > 15.70f && goal.z >= 57.4f && goal.z <= 58.3f)
                        {
                            float spillSouth = goal.x - 15.70f;
                            goal.x = 15.70f;
                            goal.z -= spillSouth;
                            effectiveHeading = Vector3.back;
                        }
                    }
                    else
                    {
                        // Strictly bounded to active authoritative segment endpoint for multi-zone indoor/outdoor NPCs
                        goal = Vector3.MoveTowards(target.targetPosition, target.activeSegmentEndPosition, leadDist);
                    }
                }
                else
                {
                    string npcId = target.point != null ? target.point.characterId : "";
                    // Never extrapolate off-segment for multi-zone indoor/outdoor NPCs (Valeria); rely strictly on authoritative segment endpoints
                    if (!string.Equals(npcId, "valeria-optica-attendant", StringComparison.OrdinalIgnoreCase))
                    {
                        Vector3 flatHeading = FlatNormalized(target.targetHeading);
                        goal += flatHeading * leadDist;
                        if (string.Equals(target.behaviorProfileType, "business_local_autonomy", StringComparison.OrdinalIgnoreCase))
                        {
                            goal = ClampBusinessDomainPresentationBoundsXZ(npcId, goal);
                        }
                    }
                }
            }

            goal.y = ResolveGroundedSurfaceY(goal);
            return goal;
        }

        private static Vector3 StepAlongCornerPath(
            Vector3 currentPos,
            Vector3 continuousGoal,
            Vector3 activeCorner,
            bool foldedPastCorner,
            Vector3 segHeading,
            Vector3 foldedHeading,
            Vector3 nextHeadingHint,
            bool hasNextHint,
            bool isBridgePatrol,
            float maxStep,
            out Vector3 stepHeading)
        {
            Vector3 segDir = FlatNormalized(segHeading);
            Vector3 foldDir = FlatNormalized(foldedHeading);
            if (foldDir.sqrMagnitude < 0.001f) foldDir = segDir;

            Vector2 curXZ = new Vector2(currentPos.x, currentPos.z);
            Vector2 cornerXZ = new Vector2(activeCorner.x, activeCorner.z);
            Vector2 toCornerXZ = cornerXZ - curXZ;
            float distToCorner = toCornerXZ.magnitude;

            if (foldedPastCorner)
            {
                bool beforeCorner = distToCorner > 0.04f &&
                    segDir.sqrMagnitude > 0.001f &&
                    Vector2.Dot(toCornerXZ / distToCorner, new Vector2(segDir.x, segDir.z)) > 0.05f;
                if (beforeCorner)
                {
                    if (maxStep <= distToCorner)
                    {
                        Vector3 next = Vector3.MoveTowards(currentPos, activeCorner, maxStep);
                        float remain = Mathf.Max(0f, distToCorner - maxStep);
                        float blend = Mathf.Clamp01(1f - remain / 0.35f) * 0.55f;
                        stepHeading = Vector3.Slerp(segDir, foldDir, blend).normalized;
                        return next;
                    }
                    else
                    {
                        float leftover = maxStep - distToCorner;
                        stepHeading = foldDir;
                        return Vector3.MoveTowards(activeCorner, continuousGoal, leftover);
                    }
                }

                stepHeading = foldDir;
                return Vector3.MoveTowards(currentPos, continuousGoal, maxStep);
            }

            stepHeading = segDir;
            if (isBridgePatrol && hasNextHint && distToCorner <= 0.35f)
            {
                Vector3 nextDir = FlatNormalized(nextHeadingHint);
                if (nextDir.sqrMagnitude > 0.001f && segDir.sqrMagnitude > 0.001f && Vector3.Dot(segDir, nextDir) < 0.7f)
                {
                    float blend = Mathf.Clamp01(1f - distToCorner / 0.35f) * 0.45f;
                    stepHeading = Vector3.Slerp(segDir, nextDir, blend).normalized;
                }
            }
            return Vector3.MoveTowards(currentPos, continuousGoal, maxStep);
        }

        private void RotateTransformSmoothly(Transform rotTarget, Vector3 desiredHeading, Vector3 actualDeltaXZ, float dt, bool isMoving)
        {
            Vector3 dir = FlatNormalized(desiredHeading);
            if (isMoving && dt > 0.0001f)
            {
                float moveDist = actualDeltaXZ.magnitude;
                if (moveDist > 0.0005f && (moveDist / dt) > 0.25f)
                {
                    Vector3 actualDir = actualDeltaXZ / moveDist;
                    if (dir.sqrMagnitude < 0.001f || Vector3.Dot(actualDir, dir) <= -0.15f)
                    {
                        // Never rotate backward against actual forward travel velocity during moving locomotion
                        dir = actualDir;
                    }
                    else
                    {
                        dir = Vector3.Slerp(dir, actualDir, 0.70f).normalized;
                    }
                }
            }

            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            float angle = Quaternion.Angle(rotTarget.rotation, targetRot);
            if (angle > 25f)
            {
                rotTarget.rotation = Quaternion.RotateTowards(rotTarget.rotation, targetRot, 320f * dt);
            }
            else
            {
                rotTarget.rotation = Quaternion.Slerp(rotTarget.rotation, targetRot, rotationLerpSpeed * dt);
            }
        }

        private static bool IsOnEastBlueRamp(Vector3 p)
        {
            return p.z >= 53.85f && p.z <= 57.05f && p.x >= 13.80f && p.x <= 15.05f;
        }

        private static bool IsInsideEastPinch(Vector3 p)
        {
            return p.x > 15.05f && p.x < 17.50f && p.z >= 53.65f && p.z <= 57.05f;
        }

        private static float GetBridgeCorridorLateralLimit(Vector3 p)
        {
            if (IsOnEastBlueRamp(p)) return 0.12f;
            if (IsInsideEastPinch(p)) return 0.25f;
            return 0.45f;
        }

        private static float ClampBridgeLateralX(Vector3 p)
        {
            if (IsOnEastBlueRamp(p)) return Mathf.Clamp(p.x, 14.40f, 14.64f);
            if (IsInsideEastPinch(p)) return Mathf.Clamp(p.x, 15.45f, 15.95f);
            return p.x;
        }

        private static Vector3 ApplyBoundedBridgeOffsetToGoal(Vector3 currentPos, Vector3 baseGoal, Vector3 headingDir, float lateralOffset)
        {
            Vector3 fwd = FlatNormalized(headingDir);
            Vector3 offsetGoal = baseGoal;
            if (Mathf.Abs(lateralOffset) > 0.001f && fwd.sqrMagnitude > 0.001f)
            {
                Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
                offsetGoal.x += right.x * lateralOffset;
                offsetGoal.z += right.z * lateralOffset;
            }
            if (IsOnEastBlueRamp(currentPos) || IsOnEastBlueRamp(offsetGoal))
            {
                offsetGoal.x = Mathf.Clamp(offsetGoal.x, 14.40f, 14.64f);
            }
            else if (IsInsideEastPinch(currentPos) || IsInsideEastPinch(offsetGoal))
            {
                offsetGoal.x = Mathf.Clamp(offsetGoal.x, 15.45f, 15.95f);
            }
            return offsetGoal;
        }

        private static bool ShouldHoldForwardInsteadOfBackstepping(
            NpcPresentationTarget target,
            Vector3 currentPos,
            Vector3 continuousGoal,
            Vector3 effectiveHeading)
        {
            if (target.movementState != "moving" ||
                target.isSuspendedByPlayerInteraction ||
                target.authoritativeSpeedMps <= 0.05f ||
                effectiveHeading.sqrMagnitude <= 0.001f)
            {
                return false;
            }
            Vector2 flatHead = new Vector2(effectiveHeading.x, effectiveHeading.z).normalized;
            Vector2 toGoal = new Vector2(continuousGoal.x - currentPos.x, continuousGoal.z - currentPos.z);
            float dist = toGoal.magnitude;
            if (dist <= 0.0001f || dist >= 1.50f) return false;
            // On straight segments (goal aligned closely against active forward heading), hold forward instead of backstepping.
            float backwardDot = Vector2.Dot(toGoal / dist, flatHead);
            return backwardDot < -0.35f;
        }

        private float ResolveStepSpeed(NpcPresentationTarget target, Vector3 currentPos, Vector3 continuousGoal)
        {
            float distXZ = Vector2.Distance(
                new Vector2(currentPos.x, currentPos.z),
                new Vector2(continuousGoal.x, continuousGoal.z));

            if (target.movementState == "moving" && !target.isSuspendedByPlayerInteraction)
            {
                float baseSpeed = target.authoritativeSpeedMps > 0.05f ? target.authoritativeSpeedMps : 1.05f;
                return distXZ > 0.15f
                    ? Mathf.Min(positionLerpSpeed, NpcLocomotionRecoveryPolicy.ComputeBoundedStepSpeed(baseSpeed, distXZ, target.authoritativeMaxCatchUpSpeedMps))
                    : baseSpeed;
            }

            return Mathf.Min(positionLerpSpeed, NpcLocomotionRecoveryPolicy.ComputeStationarySettleSpeed(1.05f, distXZ));
        }

        public NpcPositionResyncReason GetTargetResyncReason(string npcId)
        {
            if (string.IsNullOrEmpty(npcId)) return NpcPositionResyncReason.None;
            return managedNpcs.TryGetValue(npcId, out NpcPresentationTarget target)
                ? target.lastResyncReason
                : NpcPositionResyncReason.None;
        }

        public float GetTargetAuthoritativeMaxCatchUpSpeed(string npcId)
        {
            if (string.IsNullOrEmpty(npcId)) return 0f;
            return managedNpcs.TryGetValue(npcId, out NpcPresentationTarget target)
                ? target.authoritativeMaxCatchUpSpeedMps
                : 0f;
        }

        private FirstPersonPlayer cachedPlayer;
        private CharacterController cachedPlayerCC;
        private Transform testPlayerTransformOverride;

        public void SetTestPlayerTransformForTesting(Transform t)
        {
            testPlayerTransformOverride = t;
        }

        private Transform ResolveActivePlayerTransform()
        {
            if (testPlayerTransformOverride != null && testPlayerTransformOverride.gameObject.activeInHierarchy)
            {
                return testPlayerTransformOverride;
            }
            if (cachedPlayer == null || !cachedPlayer.isActiveAndEnabled)
            {
                cachedPlayer = FindFirstObjectByType<FirstPersonPlayer>();
                cachedPlayerCC = cachedPlayer != null ? cachedPlayer.GetComponent<CharacterController>() : null;
            }
            return (cachedPlayer != null && cachedPlayer.isActiveAndEnabled) ? cachedPlayer.transform : null;
        }

        private void ResolveBridgePlayerAvoidance(
            NpcPresentationTarget target,
            Vector3 npcPos,
            Vector3 forwardDir,
            float dt,
            out float desiredLateralShift,
            out bool hardBlocked)
        {
            desiredLateralShift = 0f;
            hardBlocked = false;

            Transform pTr = ResolveActivePlayerTransform();
            if (pTr == null || forwardDir.sqrMagnitude < 0.001f)
            {
                target.activePlayerAvoidSide = 0f;
                target.playerBlockedElapsed = 0f;
                return;
            }

            Vector3 pPos = pTr.position;
            if (Mathf.Abs(pPos.y - npcPos.y) > 1.6f)
            {
                target.activePlayerAvoidSide = 0f;
                target.playerBlockedElapsed = 0f;
                return;
            }

            Vector3 fwd = FlatNormalized(forwardDir);
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            Vector3 toPlayer = new Vector3(pPos.x - npcPos.x, 0f, pPos.z - npcPos.z);
            float along = Vector3.Dot(toPlayer, fwd);
            float lat = Vector3.Dot(toPlayer, right);

            if (along < -0.15f || along > 2.40f || Mathf.Abs(lat) >= 0.72f)
            {
                target.activePlayerAvoidSide = 0f;
                target.playerBlockedElapsed = Mathf.Max(0f, target.playerBlockedElapsed - dt * 2f);
                return;
            }

            float maxLat = GetBridgeCorridorLateralLimit(npcPos);
            if (IsInsideEastPinch(npcPos) && Mathf.Abs(right.x) > 0.5f)
            {
                // Explicitly choose the safe side inside [15.45, 15.95] relative to the un-offset corridor centerline (15.70)
                float baseCenterX = Mathf.Clamp(target.targetPosition.x, 15.45f, 15.95f);
                float targetWorldX = Mathf.Abs(15.95f - pPos.x) >= Mathf.Abs(15.45f - pPos.x) ? 15.95f : 15.45f;
                float worldShiftX = targetWorldX - baseCenterX;
                desiredLateralShift = Mathf.Clamp(worldShiftX * Mathf.Sign(right.x), -maxLat, maxLat);
                target.activePlayerAvoidSide = desiredLateralShift >= 0f ? 1f : -1f;
            }
            else
            {
                float avoidSide = target.activePlayerAvoidSide;
                if (Mathf.Abs(avoidSide) < 0.5f)
                {
                    avoidSide = lat >= 0f ? -1f : 1f;
                    target.activePlayerAvoidSide = avoidSide;
                }
                float needed = Mathf.Min(maxLat, Mathf.Max(0f, 0.72f - Mathf.Abs(lat)));
                desiredLateralShift = avoidSide * needed;
            }

            float residualLat = Mathf.Abs(lat - desiredLateralShift);
            if (along >= 0.05f && along <= 0.72f && residualLat < 0.44f && target.playerBlockedElapsed < 1.20f)
            {
                hardBlocked = true;
                target.playerBlockedElapsed += dt;
            }
            else
            {
                target.playerBlockedElapsed = Mathf.Max(0f, target.playerBlockedElapsed - dt * 2f);
            }
        }

        private void ResolveBridgeNpcCourtesyAndSeparation(
            string myId,
            NpcPresentationTarget target,
            Vector3 npcPos,
            Vector3 forwardDir,
            float dt,
            out float npcLateralShift,
            out bool yieldAtBottleneck)
        {
            npcLateralShift = 0f;
            yieldAtBottleneck = false;

            Vector3 fwd = FlatNormalized(forwardDir);
            if (fwd.sqrMagnitude < 0.001f)
            {
                target.bottleneckYieldElapsed = 0f;
                return;
            }

            bool inSouthMouth = npcPos.x > 14.80f && npcPos.x < 16.50f && npcPos.z >= 52.60f && npcPos.z < 53.70f && fwd.z > 0.5f;
            bool inNorthMouth = npcPos.x > 14.80f && npcPos.x < 16.50f && npcPos.z > 57.00f && npcPos.z <= 58.20f && fwd.z < -0.5f;
            bool shouldYield = false;
            float sepShift = 0f;
            float maxLat = GetBridgeCorridorLateralLimit(npcPos);
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

            foreach (var otherKvp in managedNpcs)
            {
                NpcPresentationTarget other = otherKvp.Value;
                if (other == null || other == target || !other.hasValidTarget || other.isSuspendedByPlayerInteraction) continue;
                if (!string.Equals(other.behaviorProfileType, "bridge_patrol", StringComparison.OrdinalIgnoreCase)) continue;
                if (other.point == null) continue;

                Vector3 otherPos = other.visualTransform != null ? other.visualTransform.position : other.point.transform.position;
                Vector3 otherFwd = FlatNormalized(other.targetHeading);
                if (otherFwd.sqrMagnitude < 0.001f) continue;

                if (Mathf.Abs(otherPos.y - npcPos.y) > 1.6f) continue;

                bool opposingZ = (fwd.z * otherFwd.z) < -0.25f;
                if (inSouthMouth || inNorthMouth)
                {
                    if (opposingZ && IsInsideEastPinch(otherPos))
                    {
                        shouldYield = true;
                        break;
                    }
                    bool otherInSouthMouth = otherPos.x > 14.80f && otherPos.x < 16.50f && otherPos.z >= 52.60f && otherPos.z < 53.70f && otherFwd.z > 0.5f;
                    bool otherInNorthMouth = otherPos.x > 14.80f && otherPos.x < 16.50f && otherPos.z > 57.00f && otherPos.z <= 58.20f && otherFwd.z < -0.5f;
                    if (opposingZ && ((inSouthMouth && otherInNorthMouth) || (inNorthMouth && otherInSouthMouth)))
                    {
                        if (string.CompareOrdinal(otherKvp.Key, myId) < 0)
                        {
                            shouldYield = true;
                            break;
                        }
                    }
                }

                float dx = otherPos.x - npcPos.x;
                float dz = otherPos.z - npcPos.z;
                float distXZ = Mathf.Sqrt(dx * dx + dz * dz);
                if (distXZ < 1.85f && Vector3.Dot(fwd, otherFwd) < -0.25f)
                {
                    // Natural keep-right lateral separation when opposing walkers meet
                    float latToOther = Vector3.Dot(new Vector3(dx, 0f, dz), right);
                    float keepRightSign = latToOther < -0.05f ? 1f : (latToOther > 0.05f ? -1f : 1f);
                    float desiredSep = Mathf.Min(maxLat, IsInsideEastPinch(npcPos) ? 0.25f : 0.40f);
                    if (Mathf.Abs(sepShift) < desiredSep)
                    {
                        sepShift = keepRightSign * desiredSep;
                    }
                }
            }

            if (shouldYield && target.bottleneckYieldElapsed < 3.5f)
            {
                yieldAtBottleneck = true;
                target.bottleneckYieldElapsed += dt;
                npcLateralShift = Mathf.Min(maxLat, 0.25f);
            }
            else
            {
                if (!shouldYield) target.bottleneckYieldElapsed = 0f;
                npcLateralShift = sepShift;
            }
        }

        private bool IsBlockedAheadByActivePlayer(Vector3 npcPos, Vector3 continuousGoal)
        {
            Transform pTr = ResolveActivePlayerTransform();
            if (pTr == null) return false;

            Vector3 pPos = pTr.position;
            if (Mathf.Abs(pPos.y - npcPos.y) > 1.6f) return false;

            Vector2 toPlayer = new Vector2(pPos.x - npcPos.x, pPos.z - npcPos.z);
            float distSq = toPlayer.sqrMagnitude;
            if (distSq >= 0.88f * 0.88f || distSq < 0.0001f) return false;

            Vector2 toGoal = new Vector2(continuousGoal.x - npcPos.x, continuousGoal.z - npcPos.z);
            if (toGoal.sqrMagnitude < 0.0001f) return false;

            return Vector2.Dot(toPlayer.normalized, toGoal.normalized) > 0.25f;
        }

        private void EnsurePlayerCollisionIgnored(NpcPresentationTarget target)
        {
            if (target == null) return;
            cachedPlayerCC = NpcGroundingUtility.ResolveCachedPlayerCC();
            if (target.point != null) NpcGroundingUtility.EnsureIgnoredAgainstPlayer(target.point.transform);
            if (target.visualTransform != null && (target.point == null || target.visualTransform != target.point.transform))
            {
                NpcGroundingUtility.EnsureIgnoredAgainstPlayer(target.visualTransform);
            }
        }

        private readonly Dictionary<string, NpcPresentationTarget> managedNpcs = new Dictionary<string, NpcPresentationTarget>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, NpcAnimationController> animationControllersByNpcId = new Dictionary<string, NpcAnimationController>(StringComparer.OrdinalIgnoreCase);
        private readonly NpcAuthorityClockCoordinator rosterClockCoordinator = new NpcAuthorityClockCoordinator();
        private Coroutine pollCoroutine = null;
        private string activePlayerInteractionNpcId = "";
        private bool hasReceivedInitialPollRoster = false;
        private bool isRosterRequestInFlight = false;
        private int rosterRequestGeneration = 0;
        private bool isContextRequestInFlight = false;
        private int contextRequestGeneration = 0;
        private const float RequestInFlightTimeoutSeconds = 13.0f;

        public NpcSnapshotAuthority ActiveAuthority => rosterClockCoordinator.ActiveAuthority;
        public DateTime LastWorldCoreWatermarkUtc => rosterClockCoordinator.LastWorldCoreWatermarkUtc;
        public DateTime LastLocalFallbackWatermarkUtc => rosterClockCoordinator.LastLocalFallbackWatermarkUtc;
        public int RejectedStaleSnapshotCount { get; private set; }
        public int RejectedInvalidSnapshotCount { get; private set; }
        public int RejectedMissingSnapshotCount { get; private set; }
        public bool IsWorldCoreAvailableNow => rosterClockCoordinator.IsWorldCoreAvailable(
            NpcAuthorityClockCoordinator.GetMonotonicRuntimeSeconds(),
            StaleThresholdSeconds);

        public void SimulateServerSilenceSecondsForTesting(float elapsedSeconds)
        {
            rosterClockCoordinator.ShiftWorldCoreAvailabilityForTesting(elapsedSeconds);
            timeSinceLastSnapshot = rosterClockCoordinator.HasWorldCoreAvailability
                ? (float)rosterClockCoordinator.GetSecondsSinceLastWorldCoreResponse(NpcAuthorityClockCoordinator.GetMonotonicRuntimeSeconds())
                : StaleThresholdSeconds + 1f;
            if (timeSinceLastSnapshot > StaleThresholdSeconds && movementAuthorityState == AuthoritativeMovementState.Fresh)
            {
                movementAuthorityState = AuthoritativeMovementState.Stale;
            }
        }

        public void SetActivePlayerInteractionNpc(string npcId)
        {
            activePlayerInteractionNpcId = npcId ?? "";
        }

        private void Awake()
        {
            hasReceivedInitialPollRoster = false;
            DiscoverSceneReferences();
        }

        private void Start()
        {
            if (apiClient == null)
            {
                apiClient = FindAnyObjectByType<ApiClient>();
            }

            if (Application.isPlaying && pollCoroutine == null)
            {
                pollCoroutine = StartCoroutine(PollMovementRosterRoutine());
            }
        }

        /// <summary>
        /// Discovers all NPCs in the scene by inspecting InteractionPoint components
        /// and binding reusable NpcAnimationController presentation components.
        /// </summary>
        public void DiscoverSceneReferences()
        {
            managedNpcs.Clear();
            animationControllersByNpcId.Clear();

            InteractionPoint[] points = FindObjectsByType<InteractionPoint>(FindObjectsSortMode.None);
            foreach (var pt in points)
            {
                if (pt == null ||
                    string.IsNullOrEmpty(pt.characterId) ||
                    pt.category == InteractionCategory.Informational ||
                    pt.category == InteractionCategory.PeripheralResident ||
                    pt.GetComponent<EstebanChihuasDoormanController>() != null ||
                    pt.GetComponentInParent<EstebanChihuasDoormanController>() != null ||
                    pt.GetComponent<MexicoMagicoBaristaController>() != null ||
                    pt.GetComponentInParent<MexicoMagicoBaristaController>() != null)
                {
                    continue;
                }

                if (!managedNpcs.ContainsKey(pt.characterId))
                {
                    BobbleheadCharacter bobble = ResolveNpcBobbleheadCharacter(pt, out bool isDetachedSibling);
                    Transform visualT = bobble != null ? bobble.transform : pt.transform;

                    NpcAnimationController animCtrl = ResolveOrAttachAnimationController(pt, bobble, visualT);
                    if (animCtrl != null)
                    {
                        animationControllersByNpcId[pt.characterId] = animCtrl;
                    }

                    var presentationTarget = new NpcPresentationTarget
                    {
                        point = pt,
                        visualTransform = visualT,
                        animationController = animCtrl,
                        targetPosition = pt.transform.position,
                        targetHeading = pt.transform.forward,
                        initialVisualWorldPos = visualT.position,
                        initialVisualWorldRot = visualT.rotation,
                        initialVisualLocalPos = visualT.localPosition,
                        initialVisualLocalRot = visualT.localRotation,
                        isVisualDetachedSibling = isDetachedSibling,
                        primaryWaypointId = ResolvePrimaryWaypointId(pt.characterId),
                        movementState = pt.movementState ?? "stationary",
                        currentWaypointId = pt.currentWaypointId ?? "",
                        destinationWaypointId = pt.destinationWaypointId ?? "",
                        activeRouteId = pt.activeRouteId ?? "",
                        progression = pt.progression,
                        visualSpeedMps = 0f,
                        lastVisualWorldPos = visualT.position,
                        hasLastVisualPos = true,
                        hasValidTarget = true
                    };
                    managedNpcs[pt.characterId] = presentationTarget;
                    EnsurePlayerCollisionIgnored(presentationTarget);

                    // Increment 5.23.2: In Play Mode, keep Valeria's renderers & UI hidden until the first
                    // authoritative backend snapshot snaps her to her actual interior/exterior position so
                    // she NEVER flashes outside on the sidewalk and disappears when launching at night.
                    if (Application.isPlaying &&
                        string.Equals(pt.characterId, "valeria-optica-attendant", StringComparison.OrdinalIgnoreCase))
                    {
                        SetTargetVisualRenderersVisible(presentationTarget, false);
                    }
                }
            }
        }

        private static BobbleheadCharacter ResolveNpcBobbleheadCharacter(InteractionPoint pt, out bool isDetachedSibling)
        {
            isDetachedSibling = false;
            if (pt == null) return null;

            BobbleheadCharacter childChar = pt.GetComponentInChildren<BobbleheadCharacter>();
            if (childChar != null)
            {
                return childChar;
            }

            if (pt.transform.parent != null)
            {
                BobbleheadCharacter siblingChar = pt.transform.parent.GetComponentInChildren<BobbleheadCharacter>();
                if (siblingChar != null)
                {
                    isDetachedSibling = true;
                    return siblingChar;
                }
            }

            return null;
        }

        private static NpcAnimationController ResolveOrAttachAnimationController(
            InteractionPoint pt,
            BobbleheadCharacter bobble,
            Transform visualTransform)
        {
            Transform hostTransform = visualTransform != null ? visualTransform : pt.transform;
            NpcAnimationController animCtrl =
                hostTransform.GetComponent<NpcAnimationController>() ??
                pt.GetComponent<NpcAnimationController>() ??
                pt.GetComponentInChildren<NpcAnimationController>();

            if (animCtrl == null)
            {
                animCtrl = hostTransform.gameObject.AddComponent<NpcAnimationController>();
            }

            animCtrl.Bind(pt, bobble, visualTransform);
            return animCtrl;
        }

        private static string ResolvePrimaryWaypointId(string characterId)
        {
            switch (characterId)
            {
                case "elena-border-concierge":
                    return "wp_elena_kiosk";
                case "carlos-farmacia-attendant":
                    return "wp_carlos_counter";
                case "valeria-optica-attendant":
                    return "wp_valeria_storefront";
                case "mateo-student":
                    return "wp_mateo_queue_entry";
                case "sofia-cross-border-retail":
                    return "wp_sofia_queue_mid";
                case "hector-artisan":
                    return "wp_hector_stand";
                case "patricia-citizen-rep":
                    return "wp_patricia_desk";
                default:
                    return "";
            }
        }

        private void Update()
        {
            StepVisualMovement(Time.deltaTime);
        }

        public void StepVisualMovement(float dt)
        {
            if (dt < 0f) dt = 0f;
            timeSinceLastSnapshot += dt;

            if (timeSinceLastSnapshot > StaleThresholdSeconds && movementAuthorityState == AuthoritativeMovementState.Fresh)
            {
                movementAuthorityState = AuthoritativeMovementState.Stale;
            }

            // Smoothly move each NPC transform towards its authoritative target
            foreach (var kvp in managedNpcs)
            {
                NpcPresentationTarget target = kvp.Value;
                if (target == null || target.point == null || !target.hasValidTarget) continue;

                Transform t = target.point.transform;
                target.secondsSinceTargetUpdate += dt;
                bool isFixedBorderKiosk = (t.gameObject.name == "Border_Information_Kiosk");
                bool isFixedCitizenKiosk = (t.gameObject.name == "CitizenServiceDesk");
                bool isAtPrimaryStation =
                    !string.Equals(target.behaviorProfileType, "bridge_patrol", StringComparison.OrdinalIgnoreCase) &&
                    (string.IsNullOrEmpty(target.currentWaypointId) ||
                     (!string.IsNullOrEmpty(target.primaryWaypointId) &&
                      string.Equals(target.currentWaypointId, target.primaryWaypointId, StringComparison.OrdinalIgnoreCase) &&
                      target.movementState != "moving" &&
                      target.progression <= 0.001f));

                bool isBridgePatrol = string.Equals(target.behaviorProfileType, "bridge_patrol", StringComparison.OrdinalIgnoreCase);
                Vector3 effectiveHeading = FlatNormalized(target.targetHeading);
                bool foldedPastCorner = false;
                Vector3 cornerPosition = target.hasActiveSegmentEnd ? target.activeSegmentEndPosition : target.targetPosition;
                Vector3 continuousGoal = (isFixedBorderKiosk || isFixedCitizenKiosk)
                    ? target.targetPosition
                    : ComputeContinuousGoal(target, out effectiveHeading, out foldedPastCorner, out cornerPosition);

                bool isStaleFrozen = movementAuthorityState == AuthoritativeMovementState.Stale && !isFixedBorderKiosk && !isFixedCitizenKiosk;
                bool shouldRotateToHeading =
                    target.movementState == "moving" ||
                    string.Equals(target.autonomousBehaviorState, "turning_around", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(target.autonomousBehaviorState, "passing_encounter", StringComparison.OrdinalIgnoreCase) ||
                    (string.Equals(target.behaviorProfileType, "business_local_autonomy", StringComparison.OrdinalIgnoreCase) &&
                     !target.isSuspendedByPlayerInteraction &&
                     (!string.Equals(target.autonomousBehaviorState, "off_duty", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(target.currentWaypointId, "wp_valeria_off_duty_station", StringComparison.OrdinalIgnoreCase)));

                Vector3 bridgeRefHeading = effectiveHeading.sqrMagnitude > 0.001f ? effectiveHeading : FlatNormalized(target.targetHeading);
                float bridgeLateralTarget = 0f;
                bool bridgeHardBlocked = false;
                bool bridgeYieldAtBottleneck = false;
                Vector3 refPosForAvoid = target.visualTransform != null ? target.visualTransform.position : t.position;
                bool isPassingWhileDrifting =
                    string.Equals(target.autonomousBehaviorState, "passing_encounter", StringComparison.OrdinalIgnoreCase) &&
                    Vector2.Distance(
                        new Vector2(refPosForAvoid.x, refPosForAvoid.z),
                        new Vector2(continuousGoal.x, continuousGoal.z)) > 0.08f;
                bool isMovingFree = target.movementState == "moving" && !target.isSuspendedByPlayerInteraction;
                if (!isStaleFrozen && !isFixedBorderKiosk && !isFixedCitizenKiosk && isBridgePatrol && (isMovingFree || isPassingWhileDrifting))
                {
                    Vector3 refPos = refPosForAvoid;
                    ResolveBridgePlayerAvoidance(target, refPos, bridgeRefHeading, dt, out float pLat, out bridgeHardBlocked);
                    ResolveBridgeNpcCourtesyAndSeparation(kvp.Key, target, refPos, bridgeRefHeading, dt, out float nLat, out bridgeYieldAtBottleneck);
                    float maxLat = GetBridgeCorridorLateralLimit(refPos);
                    bridgeLateralTarget = Mathf.Clamp(pLat + nLat, -maxLat, maxLat);
                    target.smoothedLateralOffset = Mathf.MoveTowards(target.smoothedLateralOffset, bridgeLateralTarget, 1.4f * dt);
                }
                else if (isBridgePatrol)
                {
                    target.smoothedLateralOffset = Mathf.MoveTowards(target.smoothedLateralOffset, 0f, 1.4f * dt);
                    target.activePlayerAvoidSide = 0f;
                    target.playerBlockedElapsed = 0f;
                    target.bottleneckYieldElapsed = 0f;
                }

                // Position interpolation (keep fixed physical kiosk booth anchored at its plaza foundation)
                if (isFixedBorderKiosk)
                {
                    t.position = new Vector3(18.50f, 0.20f, 37.48f);
                    t.rotation = Quaternion.Euler(0f, 72.5f, 0f);
                }
                else if (isFixedCitizenKiosk)
                {
                    t.position = new Vector3(-7.60f, 0.0f, 18.80f);
                    t.rotation = Quaternion.Euler(0f, 90f, 0f);
                }
                else if (!isStaleFrozen)
                {
                    if (cachedPlayerCC == null)
                    {
                        EnsurePlayerCollisionIgnored(target);
                    }

                    Vector3 prevTPos = t.position;
                    Vector3 stepHeading = bridgeRefHeading;
                    bool blockedMove = isBridgePatrol
                        ? (bridgeHardBlocked || bridgeYieldAtBottleneck)
                        : (isMovingFree && IsBlockedAheadByActivePlayer(t.position, continuousGoal));
                    bool holdForward = ShouldHoldForwardInsteadOfBackstepping(target, t.position, continuousGoal, bridgeRefHeading);

                    if (!blockedMove && !holdForward)
                    {
                        float effectiveSpeed = ResolveStepSpeed(target, t.position, continuousGoal);
                        float maxStep = effectiveSpeed * dt;
                        Vector3 moveGoal = isBridgePatrol && !foldedPastCorner
                            ? ApplyBoundedBridgeOffsetToGoal(t.position, continuousGoal, bridgeRefHeading, target.smoothedLateralOffset)
                            : continuousGoal;
                        Vector3 nextPos = StepAlongCornerPath(
                            t.position,
                            moveGoal,
                            cornerPosition,
                            foldedPastCorner,
                            FlatNormalized(target.targetHeading),
                            bridgeRefHeading,
                            target.nextSegmentHeading,
                            target.hasNextSegmentHeading,
                            isBridgePatrol,
                            maxStep,
                            out stepHeading);

                        float dxGoal = nextPos.x - continuousGoal.x;
                        float dzGoal = nextPos.z - continuousGoal.z;
                        nextPos.y = (dxGoal * dxGoal + dzGoal * dzGoal <= 0.000001f)
                            ? continuousGoal.y
                            : NpcGroundingUtility.ResolveStepGroundedY(nextPos, stepHeading);
                        t.position = nextPos;
                    }

                    // Heading rotation coupled with actual travel direction (eliminates 90° crab-walking)
                    if (shouldRotateToHeading && (stepHeading.sqrMagnitude > 0.001f || target.targetHeading.sqrMagnitude > 0.001f))
                    {
                        Vector3 deltaXZ = new Vector3(t.position.x - prevTPos.x, 0f, t.position.z - prevTPos.z);
                        RotateTransformSmoothly(t, stepHeading, deltaXZ, dt, isMovingFree && !blockedMove && !holdForward);
                    }
                }

                // Move attached or detached visual character safely without disturbing fixed kiosks
                if (target.visualTransform != null)
                {
                    if (isStaleFrozen)
                    {
                        target.visualSpeedMps = 0f;
                    }
                    else if ((isFixedBorderKiosk || isFixedCitizenKiosk) && target.visualTransform != t)
                    {
                        if (isAtPrimaryStation)
                        {
                            target.visualTransform.localPosition = Vector3.MoveTowards(
                                target.visualTransform.localPosition,
                                target.initialVisualLocalPos,
                                positionLerpSpeed * dt);
                            target.visualTransform.localRotation = Quaternion.Slerp(
                                target.visualTransform.localRotation,
                                target.initialVisualLocalRot,
                                rotationLerpSpeed * dt);
                        }
                        else
                        {
                            Vector3 groundedGoal = continuousGoal;
                            groundedGoal.y = ResolveGroundedSurfaceY(groundedGoal);
                            float boothStepSpeed = ResolveStepSpeed(target, target.visualTransform.position, groundedGoal);
                            Vector3 nextVisPos = Vector3.MoveTowards(
                                target.visualTransform.position,
                                groundedGoal,
                                boothStepSpeed * dt);
                            nextVisPos.y = ResolveGroundedSurfaceY(nextVisPos);
                            target.visualTransform.position = nextVisPos;
                            if (target.movementState == "moving" && target.targetHeading.sqrMagnitude > 0.001f)
                            {
                                Vector3 flatHeading = FlatNormalized(target.targetHeading);
                                if (flatHeading.sqrMagnitude > 0.001f)
                                {
                                    Quaternion targetRot = Quaternion.LookRotation(flatHeading, Vector3.up);
                                    target.visualTransform.rotation = Quaternion.Slerp(
                                        target.visualTransform.rotation,
                                        targetRot,
                                        rotationLerpSpeed * dt);
                                }
                            }
                        }
                    }
                    else if (target.isVisualDetachedSibling)
                    {
                        if (isAtPrimaryStation)
                        {
                            target.visualTransform.position = Vector3.MoveTowards(
                                target.visualTransform.position,
                                target.initialVisualWorldPos,
                                positionLerpSpeed * dt);
                            target.visualTransform.rotation = Quaternion.Slerp(
                                target.visualTransform.rotation,
                                target.initialVisualWorldRot,
                                rotationLerpSpeed * dt);
                        }
                        else
                        {
                            Vector3 prevVisPos = target.visualTransform.position;
                            Vector3 visStepHeading = bridgeRefHeading;
                            bool visBlockedMove = isBridgePatrol
                                ? (bridgeHardBlocked || bridgeYieldAtBottleneck)
                                : (isMovingFree && IsBlockedAheadByActivePlayer(target.visualTransform.position, continuousGoal));
                            bool visHoldForward = ShouldHoldForwardInsteadOfBackstepping(target, target.visualTransform.position, continuousGoal, bridgeRefHeading);

                            if (!visBlockedMove && !visHoldForward)
                            {
                                float visSpeed = ResolveStepSpeed(target, target.visualTransform.position, continuousGoal);
                                float visMaxStep = visSpeed * dt;
                                Vector3 visMoveGoal = isBridgePatrol && !foldedPastCorner
                                    ? ApplyBoundedBridgeOffsetToGoal(target.visualTransform.position, continuousGoal, bridgeRefHeading, target.smoothedLateralOffset)
                                    : continuousGoal;
                                Vector3 nextVisPos = StepAlongCornerPath(
                                    target.visualTransform.position,
                                    visMoveGoal,
                                    cornerPosition,
                                    foldedPastCorner,
                                    FlatNormalized(target.targetHeading),
                                    bridgeRefHeading,
                                    target.nextSegmentHeading,
                                    target.hasNextSegmentHeading,
                                    isBridgePatrol,
                                    visMaxStep,
                                    out visStepHeading);

                                nextVisPos.y = ResolveGroundedSurfaceY(nextVisPos);
                                target.visualTransform.position = nextVisPos;
                            }

                            if (shouldRotateToHeading && (visStepHeading.sqrMagnitude > 0.001f || target.targetHeading.sqrMagnitude > 0.001f))
                            {
                                Vector3 visDeltaXZ = new Vector3(target.visualTransform.position.x - prevVisPos.x, 0f, target.visualTransform.position.z - prevVisPos.z);
                                RotateTransformSmoothly(target.visualTransform, visStepHeading, visDeltaXZ, dt, isMovingFree && !visBlockedMove && !visHoldForward);
                            }
                        }
                    }

                    Vector3 currentVisualPos = target.visualTransform.position;
                    if (!isStaleFrozen && target.hasLastVisualPos && dt > 0.0001f)
                    {
                        float dx = currentVisualPos.x - target.lastVisualWorldPos.x;
                        float dz = currentVisualPos.z - target.lastVisualWorldPos.z;
                        target.visualSpeedMps = Mathf.Sqrt(dx * dx + dz * dz) / dt;
                    }
                    else
                    {
                        target.visualSpeedMps = 0f;
                    }

                    target.lastVisualWorldPos = currentVisualPos;
                    target.hasLastVisualPos = true;
                }

                // Keep InteractionPoint fields synchronized for HUD, nameplates, and animation
                target.point.movementState = target.movementState;
                target.point.currentWaypointId = target.currentWaypointId;
                target.point.destinationWaypointId = target.destinationWaypointId;
                target.point.activeRouteId = target.activeRouteId;
                target.point.progression = target.progression;
                target.point.behaviorProfileType = target.behaviorProfileType;
                target.point.autonomousBehaviorState = target.autonomousBehaviorState;
                target.point.movementControlMode = target.controlMode;
                target.point.patrolDirection = target.patrolDirection;
                target.point.patrolCycleIndex = target.patrolCycleIndex;
                target.point.isSuspendedByPlayerInteraction = target.isSuspendedByPlayerInteraction;
                target.point.passingEncounterPartnerNpcId = target.passingEncounterPartnerNpcId;
                target.point.passingEncounterType = target.passingEncounterType;
                target.point.businessDomainId = target.businessDomainId;
                target.point.withinAuthorizedDomain = target.withinAuthorizedDomain;
                target.point.businessLifecycleState = target.businessLifecycleState;
                target.point.shutterClosedPermitted = target.shutterClosedPermitted;
                target.point.hasAuthoritativeLifecycleShutter = target.hasAuthoritativeLifecycleShutter;

                if (target.animationController != null)
                {
                    target.animationController.SyncPresentationInputs(
                        target.movementState,
                        target.point.interactionAvailability,
                        target.point.interactionMode,
                        target.point.activityState,
                        target.currentWaypointId,
                        target.point.canInteract,
                        target.visualSpeedMps,
                        target.point.actorArchetype);
                    target.animationController.SyncAutonomousBehavior(
                        target.behaviorProfileType,
                        target.autonomousBehaviorState,
                        target.controlMode,
                        target.patrolDirection,
                        target.isSuspendedByPlayerInteraction,
                        target.passingEncounterPartnerNpcId,
                        target.passingEncounterType);
                }
            }
        }

        private IEnumerator PollMovementRosterRoutine()
        {
            // Minimal startup wait so initial authoritative snapshot arrives before player sees stale baked positions
            yield return new WaitForSeconds(0.15f);
            float rosterInFlightElapsed = 0f;
            float contextInFlightElapsed = 0f;

            while (true)
            {
                if (apiClient != null)
                {
                    if (isRosterRequestInFlight)
                    {
                        rosterInFlightElapsed += hasReceivedInitialPollRoster ? pollIntervalSeconds : 0.35f;
                        if (rosterInFlightElapsed >= RequestInFlightTimeoutSeconds)
                        {
                            // Supersede hung generation so late callback is rejected
                            rosterRequestGeneration++;
                            isRosterRequestInFlight = false;
                            rosterInFlightElapsed = 0f;
                        }
                    }

                    if (!isRosterRequestInFlight)
                    {
                        isRosterRequestInFlight = true;
                        rosterInFlightElapsed = 0f;
                        int reqGen = ++rosterRequestGeneration;

                        apiClient.GetNpcRosterMovement(
                            onSuccess: dto =>
                            {
                                if (reqGen != rosterRequestGeneration) return;
                                isRosterRequestInFlight = false;
                                if (dto != null && dto.success)
                                {
                                    bool isInitialRoster = !hasReceivedInitialPollRoster;
                                    if (ApplyAuthoritativeRoster(dto, snapImmediately: isInitialRoster, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true))
                                    {
                                        hasReceivedInitialPollRoster = true;
                                    }
                                }
                            },
                            onError: err =>
                            {
                                if (reqGen != rosterRequestGeneration) return;
                                isRosterRequestInFlight = false;
                                if (timeSinceLastSnapshot > StaleThresholdSeconds)
                                {
                                    movementAuthorityState = AuthoritativeMovementState.Stale;
                                }
                            }
                        );
                    }

                    if (isContextRequestInFlight)
                    {
                        contextInFlightElapsed += hasReceivedInitialPollRoster ? pollIntervalSeconds : 0.35f;
                        if (contextInFlightElapsed >= RequestInFlightTimeoutSeconds)
                        {
                            contextRequestGeneration++;
                            isContextRequestInFlight = false;
                            contextInFlightElapsed = 0f;
                        }
                    }

                    if (!isContextRequestInFlight)
                    {
                        isContextRequestInFlight = true;
                        contextInFlightElapsed = 0f;
                        int ctxGen = ++contextRequestGeneration;

                        // Reuse existing roster poll cadence with one aggregate interaction-context + social-awareness + social-interaction request
                        apiClient.GetNpcRosterInteractionContext(
                            onSuccess: ctxDto =>
                            {
                                if (ctxGen != contextRequestGeneration) return;
                                isContextRequestInFlight = false;
                                if (ctxDto != null && ctxDto.success)
                                {
                                    ApplyAuthoritativeInteractionContextRoster(ctxDto);
                                }
                            },
                            onError: err =>
                            {
                                if (ctxGen != contextRequestGeneration) return;
                                isContextRequestInFlight = false;
                                if (timeSinceLastSnapshot > StaleThresholdSeconds)
                                {
                                    ClearAllSocialAwareness();
                                    ClearAllSocialInteractions();
                                }
                            },
                            playerId: "player-1",
                            activePlayerInteractionNpcId: activePlayerInteractionNpcId
                        );
                    }
                }

                yield return new WaitForSeconds(hasReceivedInitialPollRoster ? pollIntervalSeconds : 0.35f);
            }
        }

        /// <summary>
        /// Applies an authoritative roster movement snapshot across all managed NPCs.
        /// Rejects out-of-order / stale / invalid (and missing when <paramref name="requireTimestamp"/> is true)
        /// `evaluatedAt` timestamps strictly against <paramref name="authority"/>'s own watermark
        /// without resetting freshness.
        /// </summary>
        public bool ApplyAuthoritativeRoster(
            NpcRosterMovementResponseDto dto,
            bool snapImmediately = false,
            NpcSnapshotAuthority authority = NpcSnapshotAuthority.WorldCore,
            bool requireTimestamp = false)
        {
            if (dto == null) return false;

            SnapshotAcceptResult rosterClock = rosterClockCoordinator.EvaluateAndAccept(
                authority,
                dto.evaluatedAt,
                forceResync: snapImmediately,
                requireTimestamp: requireTimestamp);
            if (rosterClock == SnapshotAcceptResult.RejectedStaleTimestamp)
            {
                RejectedStaleSnapshotCount++;
                return false;
            }
            if (rosterClock == SnapshotAcceptResult.RejectedInvalidTimestamp)
            {
                RejectedInvalidSnapshotCount++;
                return false;
            }
            if (rosterClock == SnapshotAcceptResult.RejectedMissingTimestamp)
            {
                RejectedMissingSnapshotCount++;
                return false;
            }
            if (authority == NpcSnapshotAuthority.WorldCore &&
                NpcAuthorityClockCoordinator.IsValidServerAvailabilityResponse(rosterClock))
            {
                rosterClockCoordinator.RecordWorldCoreAvailability(
                    rosterClock,
                    NpcAuthorityClockCoordinator.GetMonotonicRuntimeSeconds());
                movementAuthorityState = AuthoritativeMovementState.Fresh;
                timeSinceLastSnapshot = 0f;
            }
            if (rosterClock == SnapshotAcceptResult.DuplicateTimestamp)
            {
                // Strict idempotency: valid duplicate HTTP response keeps World Core available/Fresh,
                // but does NOT re-apply npcList or snap any NPC transform.
                return true;
            }

            movementAuthorityState = AuthoritativeMovementState.Fresh;
            timeSinceLastSnapshot = 0f;
            lastAuthoritativeCivilTime = dto.localCivilTime ?? "";

            if (dto.npcsList != null && dto.npcsList.Length > 0)
            {
                foreach (var npcSnap in dto.npcsList)
                {
                    if (npcSnap != null && string.IsNullOrEmpty(npcSnap.evaluatedAt))
                    {
                        npcSnap.evaluatedAt = dto.evaluatedAt;
                    }
                    ApplySingleNpcSnapshot(npcSnap, snapImmediately, authority, requireTimestamp);
                }
            }
            return true;
        }

        /// <summary>
        /// Applies authoritative movement data to an individual NPC.
        /// Returns false if rejected due to stale, invalid, or missing (when required) timestamp.
        /// </summary>
        public bool ApplySingleNpcSnapshot(
            NpcMovementSnapshotDto dto,
            bool snapImmediately = false,
            NpcSnapshotAuthority authority = NpcSnapshotAuthority.WorldCore,
            bool requireTimestamp = false)
        {
            if (dto == null || string.IsNullOrEmpty(dto.npcId)) return false;

            if (managedNpcs.Count == 0)
            {
                DiscoverSceneReferences();
            }

            if (managedNpcs.TryGetValue(dto.npcId, out NpcPresentationTarget target))
            {
                bool forceClockReset = snapImmediately || dto.forceResync;
                SnapshotAcceptResult npcClock = target.clockCoordinator.EvaluateAndAccept(
                    authority,
                    dto.evaluatedAt,
                    forceClockReset,
                    requireTimestamp);
                if (npcClock == SnapshotAcceptResult.RejectedStaleTimestamp)
                {
                    RejectedStaleSnapshotCount++;
                    return false;
                }
                if (npcClock == SnapshotAcceptResult.RejectedInvalidTimestamp)
                {
                    RejectedInvalidSnapshotCount++;
                    return false;
                }
                if (npcClock == SnapshotAcceptResult.RejectedMissingTimestamp)
                {
                    RejectedMissingSnapshotCount++;
                    return false;
                }
                if (authority == NpcSnapshotAuthority.WorldCore &&
                    NpcAuthorityClockCoordinator.IsValidServerAvailabilityResponse(npcClock))
                {
                    target.clockCoordinator.RecordWorldCoreAvailability(
                        npcClock,
                        NpcAuthorityClockCoordinator.GetMonotonicRuntimeSeconds());
                    movementAuthorityState = AuthoritativeMovementState.Fresh;
                    timeSinceLastSnapshot = 0f;
                }
                if (npcClock == SnapshotAcceptResult.DuplicateTimestamp)
                {
                    // Strict idempotency: never re-apply duplicate state or snap, even if forceResync is true.
                    return true;
                }

                movementAuthorityState = AuthoritativeMovementState.Fresh;
                timeSinceLastSnapshot = 0f;

                bool hadAuthoritativeSnapshotBefore = target.hasReceivedAuthoritativeSnapshot;
                if (dto.position != null)
                {
                    target.targetPosition = new Vector3(dto.position.x, dto.position.y, dto.position.z);
                }
                if (dto.forwardHeading != null)
                {
                    target.targetHeading = new Vector3(dto.forwardHeading.x, 0, dto.forwardHeading.z);
                }

                target.movementState = dto.movementState ?? "stationary";
                target.currentWaypointId = dto.currentWaypointId ?? "";
                target.destinationWaypointId = dto.destinationWaypointId ?? "";
                target.activeRouteId = dto.activeRouteId ?? "";
                target.progression = dto.progression;
                target.behaviorProfileType = dto.behaviorProfileType ?? "";
                target.autonomousBehaviorState = dto.autonomousBehaviorState ?? "";
                target.controlMode = dto.controlMode ?? "";
                target.authoritativeSpeedMps =
                    target.movementState == "moving" && !dto.isSuspendedByPlayerInteraction && dto.currentSpeedMps > 0.05f
                        ? dto.currentSpeedMps
                        : 0f;
                target.authoritativeMaxCatchUpSpeedMps =
                    target.authoritativeSpeedMps > 0.05f
                        ? NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed(target.authoritativeSpeedMps, dto.maxCatchUpSpeedMps)
                        : (!float.IsNaN(dto.maxCatchUpSpeedMps) && !float.IsInfinity(dto.maxCatchUpSpeedMps) && dto.maxCatchUpSpeedMps > 0.01f
                            ? dto.maxCatchUpSpeedMps
                            : 0f);
                target.secondsSinceTargetUpdate = 0f;
                if (dto.activeSegmentEndPosition != null &&
                    (Mathf.Abs(dto.activeSegmentEndPosition.x) > 0.0001f ||
                     Mathf.Abs(dto.activeSegmentEndPosition.y) > 0.0001f ||
                     Mathf.Abs(dto.activeSegmentEndPosition.z) > 0.0001f))
                {
                    target.activeSegmentEndPosition = new Vector3(
                        dto.activeSegmentEndPosition.x,
                        dto.activeSegmentEndPosition.y,
                        dto.activeSegmentEndPosition.z);
                    target.hasActiveSegmentEnd = true;
                }
                else
                {
                    target.activeSegmentEndPosition = target.targetPosition;
                    target.hasActiveSegmentEnd = false;
                }
                if (dto.nextSegmentHeading != null &&
                    (Mathf.Abs(dto.nextSegmentHeading.x) > 0.0001f ||
                     Mathf.Abs(dto.nextSegmentHeading.z) > 0.0001f))
                {
                    target.nextSegmentHeading = new Vector3(dto.nextSegmentHeading.x, 0f, dto.nextSegmentHeading.z);
                    target.hasNextSegmentHeading = true;
                }
                else
                {
                    target.nextSegmentHeading = Vector3.zero;
                    target.hasNextSegmentHeading = false;
                }
                target.patrolDirection = string.IsNullOrEmpty(dto.patrolDirection) ? "none" : dto.patrolDirection;
                target.patrolCycleIndex = dto.patrolCycleIndex;
                target.isSuspendedByPlayerInteraction = dto.isSuspendedByPlayerInteraction;
                target.passingEncounterPartnerNpcId = dto.passingEncounterPartnerNpcId ?? "";
                target.passingEncounterType = dto.passingEncounterType ?? "";
                target.businessDomainId = dto.businessDomainId ?? "";
                target.withinAuthorizedDomain = dto.withinAuthorizedDomain;
                if (!string.IsNullOrEmpty(dto.businessLifecycleState))
                {
                    target.businessLifecycleState = dto.businessLifecycleState;
                    target.shutterClosedPermitted = dto.shutterClosedPermitted;
                    target.hasAuthoritativeLifecycleShutter = true;
                }
                else
                {
                    target.businessLifecycleState = "";
                    target.shutterClosedPermitted = false;
                    target.hasAuthoritativeLifecycleShutter = false;
                }
                target.hasValidTarget = true;

                if (target.point != null)
                {
                    target.point.behaviorProfileType = target.behaviorProfileType;
                    target.point.autonomousBehaviorState = target.autonomousBehaviorState;
                    target.point.movementControlMode = target.controlMode;
                    target.point.patrolDirection = target.patrolDirection;
                    target.point.patrolCycleIndex = target.patrolCycleIndex;
                    target.point.isSuspendedByPlayerInteraction = target.isSuspendedByPlayerInteraction;
                    target.point.passingEncounterPartnerNpcId = target.passingEncounterPartnerNpcId;
                    target.point.passingEncounterType = target.passingEncounterType;
                    target.point.businessDomainId = target.businessDomainId;
                    target.point.withinAuthorizedDomain = target.withinAuthorizedDomain;
                    target.point.businessLifecycleState = target.businessLifecycleState;
                    target.point.shutterClosedPermitted = target.shutterClosedPermitted;
                    target.point.hasAuthoritativeLifecycleShutter = target.hasAuthoritativeLifecycleShutter;
                    if (!string.IsNullOrEmpty(dto.activityState))
                    {
                        target.point.activityState = dto.activityState;
                    }
                    if (!string.IsNullOrEmpty(dto.actorArchetype))
                    {
                        target.point.actorArchetype = dto.actorArchetype;
                        target.point.isWitness = dto.isWitness;
                        target.point.witnessClassification = string.IsNullOrEmpty(dto.witnessClassification) ? "none" : dto.witnessClassification;
                        target.point.witnessId = dto.witnessId ?? "";
                        target.point.hasEmploymentSchedule = !string.Equals(dto.actorArchetype, "community_player_proxy", StringComparison.OrdinalIgnoreCase);
                        target.point.canEnterOffDuty = target.point.hasEmploymentSchedule;
                    }
                }

                target.hasReceivedAuthoritativeSnapshot = true;
                // Distance alone NEVER authorizes a snap during ordinary locomotion.
                // Snaps require initial placement or an explicit resynchronization request.
                NpcPositionResyncReason resyncReason = NpcPositionResyncReason.None;
                if (!hadAuthoritativeSnapshotBefore)
                {
                    resyncReason = NpcPositionResyncReason.InitialPlacement;
                }
                else if (snapImmediately || dto.forceResync)
                {
                    resyncReason = NpcPositionResyncReason.ExplicitAuthoritativeResync;
                }
                target.lastResyncReason = resyncReason;
                bool shouldSnapTarget = resyncReason != NpcPositionResyncReason.None;

                if (shouldSnapTarget && target.point != null)
                {
                    SnapSingleTarget(target);
                }
                else if (target.animationController != null && target.point != null)
                {
                    target.animationController.SyncPresentationInputs(
                        target.movementState,
                        target.point.interactionAvailability,
                        target.point.interactionMode,
                        target.point.activityState,
                        target.currentWaypointId,
                        target.point.canInteract,
                        target.visualSpeedMps,
                        target.point.actorArchetype);
                    target.animationController.SyncAutonomousBehavior(
                        target.behaviorProfileType,
                        target.autonomousBehaviorState,
                        target.controlMode,
                        target.patrolDirection,
                        target.isSuspendedByPlayerInteraction,
                        target.passingEncounterPartnerNpcId,
                        target.passingEncounterType);
                }

                // Reveal Valeria's visual renderers only AFTER her transform has snapped to the authoritative position
                if (target.isVisualHiddenAwaitingInitialSync)
                {
                    SetTargetVisualRenderersVisible(target, true);
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// Immediately snaps all managed NPC transforms to their current target positions.
        /// </summary>
        public void SnapToTargetPositions()
        {
            foreach (var kvp in managedNpcs)
            {
                NpcPresentationTarget target = kvp.Value;
                if (target == null || target.point == null || !target.hasValidTarget) continue;

                SnapSingleTarget(target);
            }
        }

        private static void SnapSingleTarget(NpcPresentationTarget target)
        {
            bool isAtPrimaryStation =
                !string.Equals(target.behaviorProfileType, "bridge_patrol", StringComparison.OrdinalIgnoreCase) &&
                (string.IsNullOrEmpty(target.currentWaypointId) ||
                 (!string.IsNullOrEmpty(target.primaryWaypointId) &&
                  string.Equals(target.currentWaypointId, target.primaryWaypointId, StringComparison.OrdinalIgnoreCase) &&
                  target.movementState != "moving" &&
                  target.progression <= 0.001f));

            bool isFixedBorderKiosk = target.point.gameObject.name == "Border_Information_Kiosk";
            bool isFixedCitizenKiosk = target.point.gameObject.name == "CitizenServiceDesk";

            if (isFixedBorderKiosk)
            {
                target.point.transform.position = new Vector3(18.50f, 0.20f, 37.48f);
                target.point.transform.rotation = Quaternion.Euler(0f, 72.5f, 0f);
            }
            else if (isFixedCitizenKiosk)
            {
                target.point.transform.position = new Vector3(-7.60f, 0.0f, 18.80f);
                target.point.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            }
            else
            {
                Vector3 snappedPos = target.targetPosition;
                snappedPos.y = ResolveGroundedSurfaceY(snappedPos);
                target.point.transform.position = snappedPos;
                bool snapHeading =
                    (target.movementState == "moving" ||
                     string.Equals(target.behaviorProfileType, "business_local_autonomy", StringComparison.OrdinalIgnoreCase)) &&
                    target.targetHeading.sqrMagnitude > 0.001f;
                if (snapHeading)
                {
                    Vector3 flatHeading = new Vector3(target.targetHeading.x, 0, target.targetHeading.z).normalized;
                    if (flatHeading.sqrMagnitude > 0.001f)
                    {
                        target.point.transform.rotation = Quaternion.LookRotation(flatHeading, Vector3.up);
                    }
                }
            }

            if (target.visualTransform != null)
            {
                if ((isFixedBorderKiosk || isFixedCitizenKiosk) && target.visualTransform != target.point.transform)
                {
                    if (isAtPrimaryStation)
                    {
                        target.visualTransform.localPosition = target.initialVisualLocalPos;
                        target.visualTransform.localRotation = target.initialVisualLocalRot;
                    }
                    else
                    {
                        Vector3 groundedSnap = target.targetPosition;
                        groundedSnap.y = ResolveGroundedSurfaceY(groundedSnap);
                        target.visualTransform.position = groundedSnap;
                        if (target.movementState == "moving" && target.targetHeading.sqrMagnitude > 0.001f)
                        {
                            Vector3 flatHeading = new Vector3(target.targetHeading.x, 0f, target.targetHeading.z).normalized;
                            if (flatHeading.sqrMagnitude > 0.001f)
                            {
                                target.visualTransform.rotation = Quaternion.LookRotation(flatHeading, Vector3.up);
                            }
                        }
                    }
                }
                else if (target.isVisualDetachedSibling)
                {
                    if (isAtPrimaryStation)
                    {
                        target.visualTransform.position = target.initialVisualWorldPos;
                        target.visualTransform.rotation = target.initialVisualWorldRot;
                    }
                    else
                    {
                        Vector3 visSnap = target.targetPosition;
                        visSnap.y = ResolveGroundedSurfaceY(visSnap);
                        target.visualTransform.position = visSnap;
                        bool snapVisHeading =
                            (target.movementState == "moving" ||
                             string.Equals(target.behaviorProfileType, "business_local_autonomy", StringComparison.OrdinalIgnoreCase)) &&
                            target.targetHeading.sqrMagnitude > 0.001f;
                        if (snapVisHeading)
                        {
                            Vector3 flatHeading = new Vector3(target.targetHeading.x, 0f, target.targetHeading.z).normalized;
                            if (flatHeading.sqrMagnitude > 0.001f)
                            {
                                target.visualTransform.rotation = Quaternion.LookRotation(flatHeading, Vector3.up);
                            }
                        }
                    }
                }

                target.lastVisualWorldPos = target.visualTransform.position;
                target.hasLastVisualPos = true;
            }

            target.point.movementState = target.movementState;
            target.point.currentWaypointId = target.currentWaypointId;
            target.point.destinationWaypointId = target.destinationWaypointId;
            target.point.activeRouteId = target.activeRouteId;
            target.point.progression = target.progression;

            float nominalSpeed = target.movementState == "moving"
                ? (target.authoritativeSpeedMps > 0.05f ? target.authoritativeSpeedMps : 2.5f)
                : 0f;
            target.visualSpeedMps = nominalSpeed;

            if (target.animationController != null)
            {
                target.animationController.SyncPresentationInputs(
                    target.movementState,
                    target.point.interactionAvailability,
                    target.point.interactionMode,
                    target.point.activityState,
                    target.currentWaypointId,
                    target.point.canInteract,
                    nominalSpeed,
                    target.point.actorArchetype);
                target.animationController.SyncAutonomousBehavior(
                    target.behaviorProfileType,
                    target.autonomousBehaviorState,
                    target.controlMode,
                    target.patrolDirection,
                    target.isSuspendedByPlayerInteraction,
                    target.passingEncounterPartnerNpcId,
                    target.passingEncounterType);
            }
        }

        // Public inspection methods for verification suites, HUD, and animation coordination
        public Vector3 GetNpcPosition(string characterId)
        {
            if (managedNpcs.TryGetValue(characterId, out NpcPresentationTarget target) && target.point != null)
            {
                bool isFixedBooth = target.point.gameObject.name == "Border_Information_Kiosk" ||
                                    target.point.gameObject.name == "CitizenServiceDesk";
                bool isAtPrimary =
                    string.IsNullOrEmpty(target.currentWaypointId) ||
                    (!string.IsNullOrEmpty(target.primaryWaypointId) &&
                     string.Equals(target.currentWaypointId, target.primaryWaypointId, StringComparison.OrdinalIgnoreCase) &&
                     target.movementState != "moving" &&
                     target.progression <= 0.001f);

                if (isFixedBooth && !isAtPrimary && target.visualTransform != null)
                {
                    return target.visualTransform.position;
                }
                return target.point.transform.position;
            }
            return Vector3.zero;
        }

        public string GetNpcMovementState(string characterId)
        {
            if (managedNpcs.TryGetValue(characterId, out NpcPresentationTarget target))
            {
                return target.movementState;
            }
            return "unknown";
        }

        public float GetNpcProgression(string characterId)
        {
            if (managedNpcs.TryGetValue(characterId, out NpcPresentationTarget target))
            {
                return target.progression;
            }
            return 0f;
        }

        public float GetVisualMoveSpeed(string characterId)
        {
            if (managedNpcs.TryGetValue(characterId, out NpcPresentationTarget target))
            {
                return target.visualSpeedMps;
            }
            return 0f;
        }

        public bool IsNpcVisuallyMoving(string characterId)
        {
            if (managedNpcs.TryGetValue(characterId, out NpcPresentationTarget target) && target.animationController != null)
            {
                return target.animationController.IsWalkingActive;
            }
            return false;
        }

        public Transform GetNpcVisualTransform(string characterId)
        {
            if (managedNpcs.TryGetValue(characterId, out NpcPresentationTarget target))
            {
                return target.visualTransform;
            }
            return null;
        }

        public NpcAnimationController GetNpcAnimationController(string characterId)
        {
            if (animationControllersByNpcId.TryGetValue(characterId, out NpcAnimationController animCtrl))
            {
                return animCtrl;
            }
            return null;
        }

        public void TriggerNpcGreeting(string characterId)
        {
            if (string.IsNullOrEmpty(characterId)) return;
            if (animationControllersByNpcId.TryGetValue(characterId, out NpcAnimationController animCtrl) && animCtrl != null)
            {
                animCtrl.TriggerGreetingCue();
            }
        }

        /// <summary>
        /// Applies authoritative interaction-context and embedded social awareness from a single aggregate roster response.
        /// </summary>
        public void ApplyAuthoritativeInteractionContextRoster(NpcRosterInteractionContextResponseDto dto)
        {
            if (dto == null || !dto.success || dto.npcsList == null)
            {
                ClearAllSocialAwareness();
                ClearAllSocialInteractions();
                return;
            }

            if (managedNpcs.Count == 0)
            {
                DiscoverSceneReferences();
            }

            foreach (var ctx in dto.npcsList)
            {
                if (ctx == null || string.IsNullOrEmpty(ctx.npcId)) continue;
                if (managedNpcs.TryGetValue(ctx.npcId, out NpcPresentationTarget target) && target != null && target.point != null)
                {
                    target.point.interactionAvailability = ctx.interactionAvailability ?? "available_normal";
                    target.point.interactionMode = ctx.interactionMode ?? "normal_service";
                    target.point.isAvailableForNormalService = ctx.isAvailableForNormalService;
                    target.point.canInteract = ctx.canInitiateConversation;
                    if (!string.IsNullOrEmpty(ctx.businessLifecycleState))
                    {
                        target.businessLifecycleState = ctx.businessLifecycleState;
                        target.shutterClosedPermitted = ctx.shutterClosedPermitted;
                        target.hasAuthoritativeLifecycleShutter = true;
                        target.point.businessLifecycleState = ctx.businessLifecycleState;
                        target.point.shutterClosedPermitted = ctx.shutterClosedPermitted;
                        target.point.hasAuthoritativeLifecycleShutter = true;
                    }
                    if (!string.IsNullOrEmpty(ctx.activityState))
                    {
                        target.point.activityState = ctx.activityState;
                    }
                    if (!string.IsNullOrEmpty(ctx.actorArchetype))
                    {
                        target.point.actorArchetype = ctx.actorArchetype;
                        target.point.hasEmploymentSchedule = ctx.hasEmploymentSchedule;
                        target.point.canEnterOffDuty = ctx.canEnterOffDuty;
                        target.point.isWitness = ctx.isWitness;
                        target.point.witnessClassification = string.IsNullOrEmpty(ctx.witnessClassification) ? "none" : ctx.witnessClassification;
                        target.point.witnessId = ctx.witnessId ?? "";
                    }
                }

                if (ctx.socialAwareness != null)
                {
                    ApplySingleNpcSocialAwareness(ctx.socialAwareness);
                }

                if (ctx.socialInteraction != null)
                {
                    ApplySingleNpcSocialInteraction(ctx.socialInteraction);
                }
            }
        }

        /// <summary>
        /// Applies an aggregate authoritative social-awareness roster response across all canonical NPCs.
        /// </summary>
        public void ApplyAuthoritativeSocialAwarenessRoster(NpcRosterSocialAwarenessResponseDto dto)
        {
            if (dto == null || !dto.success || dto.npcsList == null)
            {
                ClearAllSocialAwareness();
                return;
            }

            if (managedNpcs.Count == 0)
            {
                DiscoverSceneReferences();
            }

            foreach (var awareness in dto.npcsList)
            {
                ApplySingleNpcSocialAwareness(awareness);
            }
        }

        /// <summary>
        /// Applies authoritative social-awareness state to an individual managed NPC without altering movement or root transforms.
        /// </summary>
        public void ApplySingleNpcSocialAwareness(NpcSocialAwarenessDto awareness)
        {
            if (awareness == null || string.IsNullOrEmpty(awareness.npcId)) return;

            if (managedNpcs.Count == 0)
            {
                DiscoverSceneReferences();
            }

            if (!managedNpcs.TryGetValue(awareness.npcId, out NpcPresentationTarget target) || target == null)
            {
                return;
            }

            Vector2 dirXZ = Vector2.zero;
            float distMeters = -1f;
            if (awareness.spatialRelation != null)
            {
                distMeters = awareness.spatialRelation.horizontalDistanceMeters;
                if (awareness.spatialRelation.directionToTarget != null)
                {
                    dirXZ = new Vector2(
                        awareness.spatialRelation.directionToTarget.x,
                        awareness.spatialRelation.directionToTarget.z);
                }
            }

            if (target.point != null)
            {
                if (!string.IsNullOrEmpty(awareness.actorArchetype))
                {
                    target.point.actorArchetype = awareness.actorArchetype;
                    target.point.hasEmploymentSchedule = !string.Equals(awareness.actorArchetype, "community_player_proxy", StringComparison.OrdinalIgnoreCase);
                    target.point.canEnterOffDuty = target.point.hasEmploymentSchedule;
                    target.point.isWitness = awareness.isWitness;
                    target.point.witnessClassification = string.IsNullOrEmpty(awareness.witnessClassification) ? "none" : awareness.witnessClassification;
                    target.point.witnessId = awareness.witnessId ?? "";
                }
                target.point.socialAwarenessState = string.IsNullOrEmpty(awareness.awarenessState) ? "unaware" : awareness.awarenessState;
                target.point.socialTargetEntityType = string.IsNullOrEmpty(awareness.targetEntityType) ? "none" : awareness.targetEntityType;
                target.point.socialTargetEntityId = awareness.targetEntityId ?? "";
                target.point.socialPairedPartnerNpcId = awareness.pairedPartnerNpcId ?? "";
                target.point.socialTargetHorizontalDistanceMeters = distMeters;
                target.point.socialTargetDirectionXZ = dirXZ;
                target.point.socialCanOrientTowardTarget = awareness.canOrientTowardTarget;
                target.point.socialRetainsContextualActivity = awareness.retainsContextualActivity;
                target.point.socialEligible = awareness.socialEligible;
                target.point.socialAwarenessAvailable = true;
            }

            Transform targetTransform = null;
            if (string.Equals(awareness.targetEntityType, "npc", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrEmpty(awareness.targetEntityId) &&
                managedNpcs.TryGetValue(awareness.targetEntityId, out NpcPresentationTarget partnerTarget) &&
                partnerTarget != null)
            {
                targetTransform = partnerTarget.visualTransform != null
                    ? partnerTarget.visualTransform
                    : (partnerTarget.point != null ? partnerTarget.point.transform : null);
            }

            if (target.animationController != null)
            {
                target.animationController.SyncSocialAwareness(
                    awareness.awarenessState,
                    awareness.targetEntityType,
                    awareness.targetEntityId,
                    dirXZ,
                    distMeters,
                    awareness.canOrientTowardTarget,
                    awareness.retainsContextualActivity,
                    targetTransform);
            }
        }

        /// <summary>
        /// Clears all social-awareness presentation state safely when backend data is missing or unavailable.
        /// </summary>
        public void ClearAllSocialAwareness()
        {
            foreach (var kvp in managedNpcs)
            {
                NpcPresentationTarget target = kvp.Value;
                if (target == null) continue;

                if (target.point != null)
                {
                    target.point.socialAwarenessState = "unaware";
                    target.point.socialTargetEntityType = "none";
                    target.point.socialTargetEntityId = "";
                    target.point.socialPairedPartnerNpcId = "";
                    target.point.socialTargetHorizontalDistanceMeters = -1f;
                    target.point.socialTargetDirectionXZ = Vector2.zero;
                    target.point.socialCanOrientTowardTarget = false;
                    target.point.socialRetainsContextualActivity = false;
                    target.point.socialEligible = false;
                    target.point.socialAwarenessAvailable = false;
                }

                if (target.animationController != null)
                {
                    target.animationController.ClearSocialAwareness();
                }
            }
        }

        public NpcVisualAwarenessState GetNpcAwarenessState(string characterId)
        {
            if (animationControllersByNpcId.TryGetValue(characterId, out NpcAnimationController animCtrl) && animCtrl != null)
            {
                return animCtrl.CurrentAwarenessState;
            }
            return NpcVisualAwarenessState.Unaware;
        }

        /// <summary>
        /// Applies an aggregate authoritative social-interactions lifecycle roster response (Increment 5.21.0).
        /// </summary>
        public void ApplyAuthoritativeSocialInteractionsRoster(NpcRosterSocialInteractionsResponseDto dto)
        {
            if (dto == null || !dto.success || dto.npcsList == null)
            {
                ClearAllSocialInteractions();
                return;
            }

            if (managedNpcs.Count == 0)
            {
                DiscoverSceneReferences();
            }

            foreach (var interaction in dto.npcsList)
            {
                ApplySingleNpcSocialInteraction(interaction);
            }
        }

        /// <summary>
        /// Applies authoritative social interaction lifecycle state to an individual NPC without altering movement or transforms.
        /// </summary>
        public void ApplySingleNpcSocialInteraction(NpcSocialInteractionParticipationDto interaction)
        {
            if (interaction == null || string.IsNullOrEmpty(interaction.npcId)) return;

            if (managedNpcs.Count == 0)
            {
                DiscoverSceneReferences();
            }

            if (!managedNpcs.TryGetValue(interaction.npcId, out NpcPresentationTarget target) || target == null)
            {
                return;
            }

            if (target.point != null)
            {
                target.point.socialInteractionSessionId = interaction.sessionId ?? "";
                target.point.socialInteractionPhase = interaction.phase ?? "";
                target.point.socialInteractionType = interaction.interactionType ?? "";
                target.point.socialInteractionPartnerNpcId = interaction.partnerNpcId ?? "";
                target.point.socialInteractionConversationalRole = string.IsNullOrEmpty(interaction.conversationalRole) ? "none" : interaction.conversationalRole;
                target.point.socialInteractionTurnIndex = interaction.turnIndex;
                target.point.socialInteractionStartedAt = interaction.sessionStartedAt ?? "";
                target.point.socialInteractionExpectedEndAt = interaction.sessionExpectedEndAt ?? "";
                target.point.socialInteractionCooldownUntil = interaction.cooldownUntil ?? "";
                target.point.socialInteractionInCooldown = interaction.inCooldown;
                target.point.socialInteractionActive = interaction.inActiveInteraction;
                target.point.socialInteractionAvailable = true;
            }

            Transform partnerTransform = null;
            if (interaction.inActiveInteraction &&
                !string.IsNullOrEmpty(interaction.partnerNpcId) &&
                managedNpcs.TryGetValue(interaction.partnerNpcId, out NpcPresentationTarget partnerTarget) &&
                partnerTarget != null)
            {
                partnerTransform = partnerTarget.visualTransform != null
                    ? partnerTarget.visualTransform
                    : (partnerTarget.point != null ? partnerTarget.point.transform : null);
            }

            if (target.animationController != null)
            {
                target.animationController.SyncSocialInteraction(
                    interaction.sessionId,
                    interaction.phase,
                    interaction.conversationalRole,
                    interaction.turnIndex,
                    interaction.partnerNpcId,
                    interaction.inActiveInteraction,
                    partnerTransform);
            }
        }

        /// <summary>
        /// Clears all social interaction lifecycle presentation state safely without mutating world positions.
        /// </summary>
        public void ClearAllSocialInteractions()
        {
            foreach (var kvp in managedNpcs)
            {
                NpcPresentationTarget target = kvp.Value;
                if (target == null) continue;

                if (target.point != null)
                {
                    target.point.socialInteractionSessionId = "";
                    target.point.socialInteractionPhase = "";
                    target.point.socialInteractionType = "";
                    target.point.socialInteractionPartnerNpcId = "";
                    target.point.socialInteractionConversationalRole = "none";
                    target.point.socialInteractionTurnIndex = 0;
                    target.point.socialInteractionStartedAt = "";
                    target.point.socialInteractionExpectedEndAt = "";
                    target.point.socialInteractionCooldownUntil = "";
                    target.point.socialInteractionInCooldown = false;
                    target.point.socialInteractionActive = false;
                    target.point.socialInteractionAvailable = false;
                }

                if (target.animationController != null)
                {
                    target.animationController.ClearSocialInteraction();
                }
            }
        }

        public NpcVisualSocialInteractionPhase GetNpcSocialInteractionPhase(string characterId)
        {
            if (animationControllersByNpcId.TryGetValue(characterId, out NpcAnimationController animCtrl) && animCtrl != null)
            {
                return animCtrl.CurrentSocialInteractionPhase;
            }
            return NpcVisualSocialInteractionPhase.None;
        }

        public string GetNpcAutonomousBehaviorState(string characterId)
        {
            if (managedNpcs.TryGetValue(characterId, out NpcPresentationTarget target) && target != null)
            {
                return target.autonomousBehaviorState;
            }
            return "";
        }

        public string GetNpcBehaviorProfileType(string characterId)
        {
            if (managedNpcs.TryGetValue(characterId, out NpcPresentationTarget target) && target != null)
            {
                return target.behaviorProfileType;
            }
            return "";
        }

        public string GetNpcPatrolDirection(string characterId)
        {
            if (managedNpcs.TryGetValue(characterId, out NpcPresentationTarget target) && target != null)
            {
                return target.patrolDirection;
            }
            return "none";
        }

        public bool IsNpcSuspendedByPlayerInteraction(string characterId)
        {
            if (managedNpcs.TryGetValue(characterId, out NpcPresentationTarget target) && target != null)
            {
                return target.isSuspendedByPlayerInteraction;
            }
            return false;
        }

        public string GetNpcBusinessLifecycleState(string characterId)
        {
            if (managedNpcs.TryGetValue(characterId, out NpcPresentationTarget target) && target != null)
            {
                return target.businessLifecycleState;
            }
            return "";
        }
    }
}
