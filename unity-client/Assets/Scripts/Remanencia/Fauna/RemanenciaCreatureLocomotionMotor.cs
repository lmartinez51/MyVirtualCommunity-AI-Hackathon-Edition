using System;
using System.Collections.Generic;
using UnityEngine;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum RemanenciaCreatureGait
    {
        Walk = 0,
        Creep = 1,
        Run = 2,
        Carry = 3,
    }

    public enum RemanenciaLocomotionOutcome
    {
        None = 0,
        Moving = 1,
        WaitingForDynamicBlocker = 2,
        ReachedDestination = 3,
        BlockedStatic = 4,
        BlockedDynamicTimeout = 5,
    }

    [Serializable]
    public struct RemanenciaCreatureWaypoint
    {
        public Vector3 position;
        public bool isClimb;
        public Vector3 climbFacingDirection;
        public RemanenciaCreatureGait gait;
        public float maxHeadingErrorDeg;

        public static RemanenciaCreatureWaypoint Ground(
            Vector3 worldPos,
            RemanenciaCreatureGait gait = RemanenciaCreatureGait.Walk,
            float maxHeadingErrorDeg = 0f)
        {
            return new RemanenciaCreatureWaypoint
            {
                position = worldPos,
                isClimb = false,
                climbFacingDirection = Vector3.zero,
                gait = gait,
                maxHeadingErrorDeg = Mathf.Max(0f, maxHeadingErrorDeg),
            };
        }

        public static RemanenciaCreatureWaypoint Climb(Vector3 topWorldPos, Vector3 wallFacingDirection)
        {
            return new RemanenciaCreatureWaypoint
            {
                position = topWorldPos,
                isClimb = true,
                climbFacingDirection = wallFacingDirection,
                gait = RemanenciaCreatureGait.Walk,
                maxHeadingErrorDeg = 0f,
            };
        }
    }

    public readonly struct RemanenciaMovementTerminationRecord
    {
        public int RequestId { get; }
        public RemanenciaLocomotionOutcome Outcome { get; }
        public Collider Blocker { get; }
        public Vector3 ContactPoint { get; }
        public Vector3 RequestedFinalDestination { get; }

        public RemanenciaMovementTerminationRecord(
            int requestId,
            RemanenciaLocomotionOutcome outcome,
            Collider blocker,
            Vector3 contactPoint,
            Vector3 requestedFinalDestination)
        {
            RequestId = requestId;
            Outcome = outcome;
            Blocker = blocker;
            ContactPoint = contactPoint;
            RequestedFinalDestination = requestedFinalDestination;
        }
    }

    public readonly struct RemanenciaGroundTraversalCheckResult
    {
        public bool IsTraversable { get; }
        public bool BlockedByDynamic { get; }
        public Collider BlockingCollider { get; }
        public Vector3 BlockPoint { get; }
        public Vector3 ExitSnoutDirXZ { get; }

        public RemanenciaGroundTraversalCheckResult(
            bool isTraversable,
            bool blockedByDynamic,
            Collider blockingCollider,
            Vector3 blockPoint,
            Vector3 exitSnoutDirXZ)
        {
            IsTraversable = isTraversable;
            BlockedByDynamic = blockedByDynamic;
            BlockingCollider = blockingCollider;
            BlockPoint = blockPoint;
            ExitSnoutDirXZ = exitSnoutDirXZ;
        }
    }

    /// <summary>
    /// Reusable collision-aware waypoint-driven locomotion motor shared by both male and female variants.
    /// Moves the creature's Transform explicitly along XZ ground routes or 3D upward climb segments
    /// with 3D horizontal body-capsule sweeps, swept-rotation guards, static vs. dynamic blocker
    /// classification, and explicit movement outcomes. Carried-mesh envelope data is diagnostic only
    /// and never acts as a second terrestrial navigation body.
    /// Note: The exported Remanencia creature mesh faces -transform.forward (-Z) at rest.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RemanenciaCreatureAnimationDriver))]
    public sealed class RemanenciaCreatureLocomotionMotor : MonoBehaviour
    {
        private const float SameDestinationEpsilon = 0.05f;

        [SerializeField] private RemanenciaCreatureMovementProfile profile = new RemanenciaCreatureMovementProfile();
        [SerializeField] private RemanenciaCreatureAnimationDriver animationDriver;

        private readonly Queue<RemanenciaCreatureWaypoint> _waypoints = new Queue<RemanenciaCreatureWaypoint>();
        private RemanenciaCreatureWaypoint _activeWaypoint;
        private bool _hasActiveDestination;
        private bool _hasRequestedFinalDestination;
        private Vector3 _requestedFinalDestination;
        private RemanenciaCreatureLocomotionState _stopIdleState = RemanenciaCreatureLocomotionState.IdleRest;

        private RemanenciaLocomotionOutcome _movementOutcome = RemanenciaLocomotionOutcome.None;
        private Collider _lastBlockingCollider;
        private Vector3 _lastBlockPoint;
        private float _dynamicBlockWaitElapsed;
        private Transform _ignoredCollisionRoot;
        private int _movementRequestId;
        private bool _activeRequestTerminated;
        private RemanenciaMovementTerminationRecord _lastTerminationRecord;
        private bool _isCarryTurning;
        private bool _carryClimbPoseInterrupted;
        private Quaternion _carryTurnStartRotation;
        private Quaternion _carryTurnTargetRotation;
        private float _carryTurnElapsed;
        private float _carryTurnDuration;

        public event Action<RemanenciaMovementTerminationRecord> OnMovementTerminated;

        public RemanenciaCreatureMovementProfile Profile => profile;
        public RemanenciaCreatureAnimationDriver AnimationDriver
        {
            get
            {
                if (animationDriver == null) animationDriver = GetComponent<RemanenciaCreatureAnimationDriver>();
                return animationDriver;
            }
        }

        public bool IsCarryGaitEnforced { get; set; }
        public bool IsCarryTurning => _isCarryTurning;
        public bool IsMoving => _hasActiveDestination;
        public bool IsClimbing => _hasActiveDestination && _activeWaypoint.isClimb;
        public RemanenciaCreatureGait CurrentGait => IsCarryGaitEnforced ? RemanenciaCreatureGait.Carry : _activeWaypoint.gait;
        public RemanenciaLocomotionOutcome MovementOutcome => _movementOutcome;
        public bool HasReachedDestination => _movementOutcome == RemanenciaLocomotionOutcome.ReachedDestination;
        public bool IsBlocked => _movementOutcome == RemanenciaLocomotionOutcome.BlockedStatic ||
                                 _movementOutcome == RemanenciaLocomotionOutcome.BlockedDynamicTimeout;
        public bool IsWaitingForDynamicBlocker => _movementOutcome == RemanenciaLocomotionOutcome.WaitingForDynamicBlocker;
        public Vector3 CurrentDestination => _hasRequestedFinalDestination ? _requestedFinalDestination : transform.position;
        public Vector3 ActiveSegmentDestination => _hasActiveDestination ? _activeWaypoint.position : transform.position;
        public int RemainingWaypoints => _waypoints.Count + (_hasActiveDestination ? 1 : 0);
        public Collider LastBlockingCollider => _lastBlockingCollider;
        public Vector3 LastBlockPoint => _lastBlockPoint;
        public float DynamicBlockWaitElapsed => _dynamicBlockWaitElapsed;
        public Transform IgnoredCollisionRoot => _ignoredCollisionRoot;
        public int MovementRequestId => _movementRequestId;
        public RemanenciaMovementTerminationRecord LastTerminationRecord => _lastTerminationRecord;
        public Vector3 CurrentSnoutDirXZ => GetCurrentSnoutDirXZ();

        private void Awake()
        {
            EnsureProfileReady();

            if (animationDriver == null) animationDriver = GetComponent<RemanenciaCreatureAnimationDriver>();
            animationDriver?.Initialize();
        }

        public void ConfigureProfile(RemanenciaCreatureMovementProfile newProfile)
        {
            if (newProfile != null)
            {
                profile = newProfile.Clone();
                profile.EnsureValidCollisionDefaults(DetectFemaleVariant());
            }
        }

        public void SetIgnoredCollisionRoot(Transform root)
        {
            _ignoredCollisionRoot = root;
        }

        public void ClearIgnoredCollisionRoot()
        {
            _ignoredCollisionRoot = null;
        }

        public void ClearOutcome()
        {
            if (!_hasActiveDestination)
            {
                _movementOutcome = RemanenciaLocomotionOutcome.None;
                _hasRequestedFinalDestination = false;
                ClearBlockerDiagnostics();
            }
        }

        public void MoveTo(Vector3 destination, RemanenciaCreatureGait gait = RemanenciaCreatureGait.Walk)
        {
            RemanenciaCreatureGait effectiveGait = IsCarryGaitEnforced ? RemanenciaCreatureGait.Carry : gait;

            // Preserve active dynamic-block wait timer and existing queued route when re-issued for the same destination.
            if (_hasActiveDestination &&
                !_activeWaypoint.isClimb &&
                _hasRequestedFinalDestination &&
                DistanceXZ(_requestedFinalDestination, destination) <= SameDestinationEpsilon &&
                Mathf.Abs(_requestedFinalDestination.y - destination.y) <= 0.25f)
            {
                _activeWaypoint.gait = effectiveGait;
                if (_movementOutcome != RemanenciaLocomotionOutcome.WaitingForDynamicBlocker)
                {
                    ApplyActiveAnimationState();
                }
                return;
            }

            _waypoints.Clear();
            _activeWaypoint = RemanenciaCreatureWaypoint.Ground(destination, effectiveGait, 0f);
            _hasActiveDestination = true;
            _stopIdleState = RemanenciaCreatureLocomotionState.IdleRest;
            BeginNewMovementRequest(destination);
            ApplyActiveAnimationState();
        }

        public bool ClimbTo(Vector3 topDestination, Vector3 wallFacingDirection)
        {
            if (topDestination.y < transform.position.y - 0.02f)
            {
                Debug.LogWarning($"[{nameof(RemanenciaCreatureLocomotionMotor)}] Downward climbing from Y={transform.position.y:F2} to Y={topDestination.y:F2} is not supported in 07.46B.", this);
                return false;
            }

            if (_hasActiveDestination &&
                _activeWaypoint.isClimb &&
                _hasRequestedFinalDestination &&
                (_requestedFinalDestination - topDestination).sqrMagnitude <= SameDestinationEpsilon * SameDestinationEpsilon)
            {
                return true;
            }

            _waypoints.Clear();
            _activeWaypoint = RemanenciaCreatureWaypoint.Climb(topDestination, wallFacingDirection);
            _hasActiveDestination = true;
            _stopIdleState = RemanenciaCreatureLocomotionState.IdleRest;
            BeginNewMovementRequest(topDestination);
            ApplyActiveAnimationState();
            return true;
        }

        public void FollowWaypoints(
            IReadOnlyList<RemanenciaCreatureWaypoint> waypoints,
            RemanenciaCreatureLocomotionState finalIdle = RemanenciaCreatureLocomotionState.IdleRest)
        {
            if (waypoints == null || waypoints.Count == 0)
            {
                Stop(finalIdle);
                return;
            }

            Vector3 newFinalDest = waypoints[waypoints.Count - 1].position;
            bool finalIsClimb = waypoints[waypoints.Count - 1].isClimb;

            // Preserve active dynamic-block wait timer, request ID, and waypoint queue when re-issued for the same final destination.
            if (_hasActiveDestination &&
                !finalIsClimb &&
                !_activeWaypoint.isClimb &&
                _hasRequestedFinalDestination &&
                DistanceXZ(_requestedFinalDestination, newFinalDest) <= SameDestinationEpsilon &&
                Mathf.Abs(_requestedFinalDestination.y - newFinalDest.y) <= 0.25f)
            {
                _stopIdleState = SanitizeIdleState(finalIdle);
                return;
            }

            _waypoints.Clear();
            _hasActiveDestination = false;
            _stopIdleState = SanitizeIdleState(finalIdle);
            BeginNewMovementRequest(newFinalDest);

            for (int i = 0; i < waypoints.Count; i++)
            {
                _waypoints.Enqueue(waypoints[i]);
            }

            AdvanceNextWaypoint(isInitialDequeue: true);
        }

        public void Stop(RemanenciaCreatureLocomotionState idleState = RemanenciaCreatureLocomotionState.IdleRest)
        {
            if (IsCarryGaitEnforced && _hasActiveDestination && _activeWaypoint.isClimb)
            {
                _carryClimbPoseInterrupted = true;
            }
            else if (!IsCarryGaitEnforced)
            {
                _carryClimbPoseInterrupted = false;
            }
            _isCarryTurning = false;
            _carryTurnElapsed = 0f;
            _waypoints.Clear();
            _hasActiveDestination = false;
            _hasRequestedFinalDestination = false;
            _activeRequestTerminated = true;
            _movementOutcome = RemanenciaLocomotionOutcome.None;
            ClearBlockerDiagnostics();
            _stopIdleState = SanitizeIdleState(idleState);
            ApplyStoppedAnimationState();
        }

        private void BeginNewMovementRequest(Vector3 requestedFinalDest)
        {
            _carryClimbPoseInterrupted = false;
            _movementRequestId++;
            _activeRequestTerminated = false;
            _requestedFinalDestination = requestedFinalDest;
            _hasRequestedFinalDestination = true;
            _movementOutcome = RemanenciaLocomotionOutcome.Moving;
            ClearBlockerDiagnostics();
        }

        public bool TriggerTurnLeft90(float speedMultiplier = 1f)
        {
            if (IsCarryGaitEnforced) return BeginCarryRootTurn(+1, speedMultiplier);
            return AnimationDriver != null && AnimationDriver.PlayTurnLeft90(speedMultiplier);
        }

        public bool TriggerTurnRight90(float speedMultiplier = 1f)
        {
            if (IsCarryGaitEnforced) return BeginCarryRootTurn(-1, speedMultiplier);
            return AnimationDriver != null && AnimationDriver.PlayTurnRight90(speedMultiplier);
        }

        public bool TriggerStartle(float speedMultiplier = 1f)
        {
            if (IsCarryGaitEnforced) return false;
            return AnimationDriver != null && AnimationDriver.PlayStartle(speedMultiplier);
        }

        /// <summary>
        /// Computes the world-space horizontal body capsule endpoints for the supplied root pose and heading.
        /// Snout faces snoutDirXZ (which corresponds to -transform.forward at rest).
        /// </summary>
        public static void ComputeBodyCapsuleWorld(
            Vector3 rootPos,
            Vector3 snoutDirXZ,
            RemanenciaCreatureMovementProfile activeProfile,
            out Vector3 frontPole,
            out Vector3 rearPole)
        {
            Vector3 dir = FlattenXZ(snoutDirXZ);
            if (dir.sqrMagnitude < 1e-6f) dir = Vector3.back;
            else dir.Normalize();

            Vector3 center = new Vector3(rootPos.x, rootPos.y + activeProfile.capsuleCenterY, rootPos.z);
            frontPole = center + dir * activeProfile.capsuleFrontPoleOffset;
            rearPole = center - dir * activeProfile.capsuleRearPoleOffset;
        }

        /// <summary>
        /// Computes the world-space carried-fragment cargo sphere center for the supplied root pose and heading.
        /// </summary>
        public static Vector3 ComputeCargoSphereWorld(
            Vector3 rootPos,
            Vector3 snoutDirXZ,
            RemanenciaCreatureMovementProfile activeProfile)
        {
            Vector3 dir = FlattenXZ(snoutDirXZ);
            if (dir.sqrMagnitude < 1e-6f) dir = Vector3.back;
            else dir.Normalize();

            // Creature-local -Z is snoutDirXZ; creature-local +X is Vector3.Cross(Vector3.up, -snoutDirXZ) = Vector3.Cross(snoutDirXZ, Vector3.up)
            Vector3 rightXZ = Vector3.Cross(dir, Vector3.up).normalized;
            float forwardDist = -activeProfile.carryCargoLocalOffset.z;
            return new Vector3(rootPos.x, rootPos.y + activeProfile.carryCargoLocalOffset.y, rootPos.z)
                   + dir * forwardDist
                   + rightXZ * activeProfile.carryCargoLocalOffset.x;
        }

        /// <summary>
        /// Public query helper for the creature's body-capsule overlap against valid non-ignored colliders.
        /// Carried-fragment geometry intentionally does not participate in terrestrial navigation.
        /// </summary>
        public bool HasBlockingOverlapAtPose(Vector3 worldPos, Vector3 snoutDirXZ, out Collider blockingCollider, out Vector3 blockPoint)
        {
            EnsureProfileReady();
            return HasBlockingOverlapAt(worldPos, snoutDirXZ, out blockingCollider, out blockPoint);
        }

        /// <summary>
        /// Non-mutating PhysX check verifying whether the creature's body capsule can rotate in place
        /// from fromSnoutDirXZ to toSnoutDirXZ at rootPos without overlapping a valid blocking collider.
        /// includeCargoSphere is retained as a legacy carry-intent hint for finer turn sampling only;
        /// carried-fragment geometry never participates in terrestrial collision checks.
        /// </summary>
        public bool ValidateGroundTurn(
            Vector3 rootPos,
            Vector3 fromSnoutDirXZ,
            Vector3 toSnoutDirXZ,
            float maxHeadingErrorDeg,
            bool includeCargoSphere,
            bool ignoreDynamicBlockers,
            out RemanenciaGroundTraversalCheckResult result,
            RemanenciaCreatureWaypoint? followingClimbWaypoint = null,
            Vector3? climbStagingTargetPos = null)
        {
            EnsureProfileReady();

            Vector3 fromDir = FlattenXZ(fromSnoutDirXZ);
            fromDir = fromDir.sqrMagnitude > 1e-6f ? fromDir.normalized : GetCurrentSnoutDirXZ();

            Vector3 toDir = FlattenXZ(toSnoutDirXZ);
            if (toDir.sqrMagnitude <= 1e-6f)
            {
                result = new RemanenciaGroundTraversalCheckResult(true, false, null, Vector3.zero, fromDir);
                return true;
            }
            toDir.Normalize();

            if (!profile.enableCollisionAvoidance)
            {
                result = new RemanenciaGroundTraversalCheckResult(true, false, null, Vector3.zero, toDir);
                return true;
            }

            Vector3 stagingAnchor = climbStagingTargetPos ?? rootPos;
            float signedAngle = Vector3.SignedAngle(fromDir, toDir, Vector3.up);
            if (Mathf.Abs(signedAngle) < 0.05f)
            {
                ClimbStagingContext staging = BuildClimbStagingContext(rootPos, toDir, stagingAnchor, followingClimbWaypoint);
                if (HasBlockingOverlapAt(rootPos, toDir, ignoreDynamicBlockers, in staging, out Collider hitCol, out Vector3 hitPt))
                {
                    result = new RemanenciaGroundTraversalCheckResult(false, IsDynamicBlocker(hitCol), hitCol, hitPt, fromDir);
                    return false;
                }

                result = new RemanenciaGroundTraversalCheckResult(true, false, null, Vector3.zero, toDir);
                return true;
            }

            float stepSizeDeg = Mathf.Clamp(profile.rotationSweepStepDeg, 0.5f, 15f);
            bool isNarrowPassage = maxHeadingErrorDeg > 0f && maxHeadingErrorDeg <= 15.0f;
            if (IsCarryGaitEnforced || includeCargoSphere || isNarrowPassage)
            {
                stepSizeDeg = Mathf.Min(stepSizeDeg, RemanenciaCreatureMovementProfile.DefaultNarrowOrCarryRotationSweepStepDeg);
            }

            int substeps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(signedAngle) / stepSizeDeg));
            Vector3 lastSafeDir = fromDir;

            for (int i = 1; i <= substeps; i++)
            {
                float testAngle = signedAngle * ((float)i / substeps);
                Vector3 testDir = FlattenXZ(Quaternion.AngleAxis(testAngle, Vector3.up) * fromDir);
                testDir = testDir.sqrMagnitude > 1e-6f ? testDir.normalized : toDir;

                ClimbStagingContext staging = BuildClimbStagingContext(rootPos, testDir, stagingAnchor, followingClimbWaypoint);
                if (HasBlockingOverlapAt(rootPos, testDir, ignoreDynamicBlockers, in staging, out Collider hitCol, out Vector3 hitPt))
                {
                    result = new RemanenciaGroundTraversalCheckResult(false, IsDynamicBlocker(hitCol), hitCol, hitPt, lastSafeDir);
                    return false;
                }

                lastSafeDir = testDir;
            }

            result = new RemanenciaGroundTraversalCheckResult(true, false, null, Vector3.zero, toDir);
            return true;
        }

        /// <summary>
        /// Non-mutating PhysX check verifying whether the creature's body capsule can legally stand at
        /// startPos, rotate to face endPos, sweep along startPos -> endPos with collisionSkinWidth
        /// clearance, and occupy endPos without overlapping any valid blocking collider.
        /// includeCargoSphere is retained as a legacy carry-intent hint for finer turn sampling only;
        /// it never adds carried-fragment geometry to terrestrial collision checks.
        /// Never mutates motor transform, waypoint queue, request ID, or locomotion outcome.
        /// </summary>
        public bool ValidateGroundSegment(
            Vector3 startPos,
            Vector3 endPos,
            Vector3 entrySnoutDirXZ,
            float maxHeadingErrorDeg,
            bool includeCargoSphere,
            bool ignoreDynamicBlockers,
            out RemanenciaGroundTraversalCheckResult result,
            RemanenciaCreatureWaypoint? followingClimbWaypoint = null)
        {
            EnsureProfileReady();

            Vector3 entryDir = FlattenXZ(entrySnoutDirXZ);
            entryDir = entryDir.sqrMagnitude > 1e-6f ? entryDir.normalized : GetCurrentSnoutDirXZ();

            Vector3 groundedEnd = new Vector3(endPos.x, startPos.y, endPos.z);
            Vector3 deltaXZ = new Vector3(groundedEnd.x - startPos.x, 0f, groundedEnd.z - startPos.z);
            float distXZ = deltaXZ.magnitude;
            float tol = Mathf.Max(0.01f, profile.arrivalTolerance);

            if (!profile.enableCollisionAvoidance)
            {
                Vector3 exitDir = distXZ > tol ? (deltaXZ / distXZ) : entryDir;
                result = new RemanenciaGroundTraversalCheckResult(true, false, null, Vector3.zero, exitDir);
                return true;
            }

            // The creature's body capsule is the sole terrestrial navigation envelope, whether
            // carrying or not. Cargo geometry remains available to attachment/envelope diagnostics.
            // 1. Validate start pose overlap.
            ClimbStagingContext startStaging = BuildClimbStagingContext(startPos, entryDir, groundedEnd, followingClimbWaypoint);
            if (HasBlockingOverlapAt(startPos, entryDir, ignoreDynamicBlockers, in startStaging, out Collider startBlocker, out Vector3 startBlockPt))
            {
                result = new RemanenciaGroundTraversalCheckResult(false, IsDynamicBlocker(startBlocker), startBlocker, startBlockPt, entryDir);
                return false;
            }

            // 2. Arrival-tolerance degenerate segment: check grounded destination overlap at entry heading.
            if (distXZ <= tol)
            {
                ClimbStagingContext snapStaging = BuildClimbStagingContext(groundedEnd, entryDir, groundedEnd, followingClimbWaypoint);
                if (HasBlockingOverlapAt(groundedEnd, entryDir, ignoreDynamicBlockers, in snapStaging, out Collider snapBlocker, out Vector3 snapBlockPt))
                {
                    result = new RemanenciaGroundTraversalCheckResult(false, IsDynamicBlocker(snapBlocker), snapBlocker, snapBlockPt, entryDir);
                    return false;
                }

                result = new RemanenciaGroundTraversalCheckResult(true, false, null, Vector3.zero, entryDir);
                return true;
            }

            Vector3 moveDirXZ = deltaXZ / distXZ;

            // 3. Validate discrete swept rotation into segment alignment at startPos.
            if (!ValidateGroundTurn(
                    startPos,
                    entryDir,
                    moveDirXZ,
                    maxHeadingErrorDeg,
                    IsCarryGaitEnforced || includeCargoSphere,
                    ignoreDynamicBlockers,
                    out RemanenciaGroundTraversalCheckResult turnResult,
                    followingClimbWaypoint,
                    groundedEnd))
            {
                result = turnResult;
                return false;
            }

            // 4. Validate the body-capsule sweep with collisionSkinWidth. A carried fragment is
            // intentionally not treated as a second navigation body.
            float skinWidth = Mathf.Max(0.002f, profile.collisionSkinWidth);
            ClimbStagingContext endStaging = BuildClimbStagingContext(groundedEnd, moveDirXZ, groundedEnd, followingClimbWaypoint);

            if (endStaging.Active && distXZ > ClimbStagingRadius)
            {
                // Split sweep at the climb-staging boundary so only the final staging radius
                // permits contact with the authorized vertical climb wall.
                float outerDist = distXZ - ClimbStagingRadius;
                ClimbStagingContext noStaging = default;
                if (TryFindNearestBlockingSweepHit(
                        startPos,
                        moveDirXZ,
                        moveDirXZ,
                        outerDist,
                        ignoreDynamicBlockers,
                        in noStaging,
                        out Collider outerBlocker,
                        out _,
                        out Vector3 outerHitPt))
                {
                    result = new RemanenciaGroundTraversalCheckResult(false, IsDynamicBlocker(outerBlocker), outerBlocker, outerHitPt, moveDirXZ);
                    return false;
                }

                Vector3 stagingEntryPos = new Vector3(
                    startPos.x + moveDirXZ.x * outerDist,
                    startPos.y,
                    startPos.z + moveDirXZ.z * outerDist);
                if (TryFindNearestBlockingSweepHit(
                        stagingEntryPos,
                        moveDirXZ,
                        moveDirXZ,
                        ClimbStagingRadius + skinWidth,
                        ignoreDynamicBlockers,
                        in endStaging,
                        out Collider innerBlocker,
                        out _,
                        out Vector3 innerHitPt))
                {
                    result = new RemanenciaGroundTraversalCheckResult(false, IsDynamicBlocker(innerBlocker), innerBlocker, innerHitPt, moveDirXZ);
                    return false;
                }
            }
            else
            {
                ClimbStagingContext sweepStaging = endStaging.Active
                    ? BuildClimbStagingContext(startPos, moveDirXZ, groundedEnd, followingClimbWaypoint)
                    : default;
                if (TryFindNearestBlockingSweepHit(
                        startPos,
                        moveDirXZ,
                        moveDirXZ,
                        distXZ + skinWidth,
                        ignoreDynamicBlockers,
                        in sweepStaging,
                        out Collider sweepBlocker,
                        out _,
                        out Vector3 sweepHitPt))
                {
                    result = new RemanenciaGroundTraversalCheckResult(false, IsDynamicBlocker(sweepBlocker), sweepBlocker, sweepHitPt, moveDirXZ);
                    return false;
                }
            }

            // 5. Validate destination pose overlap at groundedEnd.
            if (HasBlockingOverlapAt(groundedEnd, moveDirXZ, ignoreDynamicBlockers, in endStaging, out Collider endBlocker, out Vector3 endBlockPt))
            {
                result = new RemanenciaGroundTraversalCheckResult(false, IsDynamicBlocker(endBlocker), endBlocker, endBlockPt, moveDirXZ);
                return false;
            }

            result = new RemanenciaGroundTraversalCheckResult(true, false, null, Vector3.zero, moveDirXZ);
            return true;
        }

        /// <summary>
        /// Non-mutating PhysX check validating every body-capsule ground segment and intermediate turn
        /// in an ordered waypoint sequence up to the end of the route or the first vertical climb waypoint.
        /// includeCargoSphere is retained as a legacy carry-intent hint and forwarded only for finer turn sampling;
        /// it never adds carried-fragment geometry to terrestrial collision checks.
        /// </summary>
        public bool ValidateGroundRoute(
            Vector3 startPos,
            Vector3 initialSnoutDirXZ,
            IReadOnlyList<RemanenciaCreatureWaypoint> waypoints,
            bool includeCargoSphere,
            bool ignoreDynamicBlockers,
            out RemanenciaGroundTraversalCheckResult result)
        {
            EnsureProfileReady();

            Vector3 currentPos = startPos;
            Vector3 currentDir = FlattenXZ(initialSnoutDirXZ);
            currentDir = currentDir.sqrMagnitude > 1e-6f ? currentDir.normalized : GetCurrentSnoutDirXZ();

            if (waypoints == null || waypoints.Count == 0)
            {
                result = new RemanenciaGroundTraversalCheckResult(true, false, null, Vector3.zero, currentDir);
                return true;
            }

            for (int i = 0; i < waypoints.Count; i++)
            {
                RemanenciaCreatureWaypoint wp = waypoints[i];
                if (wp.isClimb)
                {
                    break;
                }

                RemanenciaCreatureWaypoint? nextClimb = (i + 1 < waypoints.Count && waypoints[i + 1].isClimb)
                    ? waypoints[i + 1]
                    : (RemanenciaCreatureWaypoint?)null;

                Vector3 segEnd = new Vector3(wp.position.x, currentPos.y, wp.position.z);
                if (!ValidateGroundSegment(
                        currentPos,
                        segEnd,
                        currentDir,
                        wp.maxHeadingErrorDeg,
                        includeCargoSphere,
                        ignoreDynamicBlockers,
                        out RemanenciaGroundTraversalCheckResult segResult,
                        nextClimb))
                {
                    result = segResult;
                    return false;
                }

                currentPos = segEnd;
                currentDir = segResult.ExitSnoutDirXZ;
            }

            result = new RemanenciaGroundTraversalCheckResult(true, false, null, Vector3.zero, currentDir);
            return true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_isCarryTurning)
            {
                StepCarryRootTurn(dt);
                return;
            }

            if (!_hasActiveDestination) return;

            RemanenciaCreatureAnimationDriver driver = AnimationDriver;
            // Pause translational steering while a 90-degree turn clip owns creature yaw
            if (driver != null && driver.IsTurning) return;

            if (_activeWaypoint.isClimb)
            {
                ApplyActiveAnimationState();
                StepClimbing(dt);
            }
            else
            {
                StepGroundMovement(dt);
            }
        }

        // ---- F-R1 climb-entry staging validation (07.49G.1R.1) ----
        // The creature may only touch the vertical climb surface it is about to climb while it is
        // physically inside the climb-start staging volume, approaching from the ground side with a
        // compatible heading and lateral alignment. Every other collider still blocks normally.
        private struct ClimbStagingContext
        {
            public bool Active;
            public Vector3 Start;
            public Vector3 Facing;
            public float RiseY;
            public float Reach;
        }

        private const float ClimbStagingRadius = 0.60f;
        private const float ClimbStagingLateralMax = 0.20f;
        private const float ClimbStagingHeadingMaxDeg = 40f;
        private const float ClimbStagingMinRise = 0.50f;
        private const float ClimbStagingShaftXZTolerance = 0.10f;

        private ClimbStagingContext _climbStaging;

        private void RefreshClimbStaging(Vector3 rootPos, Vector3 snoutDirXZ)
        {
            _climbStaging = default;
            if (!_hasActiveDestination || _activeWaypoint.isClimb || _waypoints.Count == 0) return;

            _climbStaging = BuildClimbStagingContext(
                rootPos,
                snoutDirXZ,
                _activeWaypoint.position,
                _waypoints.Peek());
        }

        private ClimbStagingContext BuildClimbStagingContext(
            Vector3 rootPos,
            Vector3 snoutDirXZ,
            Vector3 waypointPos,
            RemanenciaCreatureWaypoint? nextClimbWaypoint)
        {
            if (!nextClimbWaypoint.HasValue || !nextClimbWaypoint.Value.isClimb) return default;

            RemanenciaCreatureWaypoint next = nextClimbWaypoint.Value;
            Vector3 start = waypointPos;
            float rise = next.position.y - start.y;
            if (rise < ClimbStagingMinRise) return default;
            if (Vector2.Distance(new Vector2(next.position.x, next.position.z), new Vector2(start.x, start.z)) > ClimbStagingShaftXZTolerance) return default;

            Vector3 facing = FlattenXZ(next.climbFacingDirection);
            if (facing.sqrMagnitude < 1e-4f) return default;
            facing.Normalize();

            Vector3 rel = FlattenXZ(rootPos - start);
            if (rel.magnitude > ClimbStagingRadius) return default;
            if (Vector3.Dot(rel, facing) > 0.05f) return default;
            Vector3 lateralAxis = Vector3.Cross(Vector3.up, facing);
            if (Mathf.Abs(Vector3.Dot(rel, lateralAxis)) > ClimbStagingLateralMax) return default;
            if (Vector3.Angle(snoutDirXZ, facing) > ClimbStagingHeadingMaxDeg) return default;

            float reach = profile.capsuleFrontPoleOffset + profile.capsuleRadius + Mathf.Max(0.002f, profile.collisionSkinWidth) + 0.05f;

            return new ClimbStagingContext { Active = true, Start = start, Facing = facing, RiseY = rise, Reach = reach };
        }

        private bool IsAuthorizedClimbSurface(Collider col, in ClimbStagingContext staging)
        {
            if (!staging.Active || col == null) return false;
            if (IsDynamicBlocker(col)) return false;

            Bounds b = col.bounds;
            Vector3 start = staging.Start;

            // The collider must be a full-height vertical structure spanning the climb start and at least half the rise.
            if (b.min.y > start.y + 0.35f) return false;
            if (b.max.y < start.y + staging.RiseY * 0.5f) return false;

            Vector3 closest = SafeClosestPoint(col, new Vector3(start.x, Mathf.Clamp(start.y + 0.20f, b.min.y, b.max.y), start.z));
            Vector3 toSurface = FlattenXZ(closest - start);
            if (toSurface.magnitude > staging.Reach) return false;
            if (Vector3.Dot(toSurface, staging.Facing) < -0.05f) return false;
            Vector3 lateralAxis = Vector3.Cross(Vector3.up, staging.Facing);
            return Mathf.Abs(Vector3.Dot(toSurface, lateralAxis)) <= ClimbStagingLateralMax + profile.capsuleRadius;
        }

        private void StepGroundMovement(float dt)
        {
            EnsureProfileReady();
            RefreshClimbStaging(transform.position, GetCurrentSnoutDirXZ());
            try
            {
                StepGroundMovementCore(dt);
            }
            finally
            {
                _climbStaging = default;
            }
        }

        private void StepGroundMovementCore(float dt)
        {

            Vector3 pos = transform.position;
            Vector3 dest = _activeWaypoint.position;
            Vector3 deltaXZ = new Vector3(dest.x - pos.x, 0f, dest.z - pos.z);
            float distXZ = deltaXZ.magnitude;
            float tol = Mathf.Max(0.01f, profile.arrivalTolerance);

            if (!profile.enableCollisionAvoidance)
            {
                if (distXZ <= tol)
                {
                    transform.position = new Vector3(dest.x, pos.y, dest.z);
                    _dynamicBlockWaitElapsed = 0f;
                    AdvanceNextWaypoint();
                    return;
                }

                Vector3 unconstrainedDirXZ = deltaXZ / distXZ;
                ApplyActiveAnimationState();
                RotateSnoutToward(unconstrainedDirXZ, profile.rotationSpeedDeg, dt);
                float unconstrainedSpeed = GetGroundSpeed(_activeWaypoint.gait);
                float unconstrainedStep = Mathf.Min(distXZ, unconstrainedSpeed * dt);
                transform.position = new Vector3(
                    pos.x + unconstrainedDirXZ.x * unconstrainedStep,
                    pos.y,
                    pos.z + unconstrainedDirXZ.z * unconstrainedStep);
                SyncAnimatorSpeedToDisplacement(dt > 0.0001f ? unconstrainedStep / dt : 0f, ResolveGroundLocomotionState());
                if (distXZ - unconstrainedStep <= tol * 0.5f)
                {
                    transform.position = new Vector3(dest.x, pos.y, dest.z);
                    AdvanceNextWaypoint();
                }
                return;
            }

            Vector3 currentSnoutDir = GetCurrentSnoutDirXZ();

            // 1. Mandatory current-pose overlap check BEFORE the arrival-tolerance fast path,
            //    rotation, or translation. A creature overlapping any valid blocker must never
            //    advance its waypoint queue or declare ReachedDestination.
            if (HasBlockingOverlapAt(pos, currentSnoutDir, out Collider initialBlocker, out Vector3 initialPoint))
            {
                if (IsDynamicBlocker(initialBlocker))
                {
                    HandleBlocker(initialBlocker, initialPoint, dt);
                    return;
                }

                // Outside arrivalTolerance, allow a single tiny skin-width recovery step strictly
                // along the travel direction only if the recovered pose is completely clear.
                // Never advance waypoints or declare arrival on an overlap-recovery tick.
                if (distXZ > tol)
                {
                    Vector3 recoveryDirXZ = deltaXZ / distXZ;
                    float skin = Mathf.Max(0.002f, profile.collisionSkinWidth);
                    Vector3 recoveryPos = new Vector3(
                        pos.x + recoveryDirXZ.x * skin,
                        pos.y,
                        pos.z + recoveryDirXZ.z * skin);
                    if (!HasBlockingOverlapAt(recoveryPos, currentSnoutDir, out _, out _))
                    {
                        transform.position = recoveryPos;
                        if (_movementOutcome == RemanenciaLocomotionOutcome.WaitingForDynamicBlocker)
                        {
                            _movementOutcome = RemanenciaLocomotionOutcome.Moving;
                            _dynamicBlockWaitElapsed = 0f;
                            _lastBlockingCollider = null;
                        }
                        ApplyActiveAnimationState();
                        return;
                    }
                }

                HandleBlocker(initialBlocker, initialPoint, dt);
                return;
            }

            // 2. Arrival-tolerance fast path: only reachable when current pose is verified collision-free.
            if (distXZ <= tol)
            {
                Vector3 snapPos = new Vector3(dest.x, pos.y, dest.z);
                if (HasBlockingOverlapAt(snapPos, currentSnoutDir, out Collider snapBlocker, out Vector3 snapPoint))
                {
                    HandleBlocker(snapBlocker, snapPoint, dt);
                    return;
                }
                transform.position = snapPos;
                _dynamicBlockWaitElapsed = 0f;
                _lastBlockingCollider = null;
                AdvanceNextWaypoint();
                return;
            }

            Vector3 moveDirXZ = deltaXZ / distXZ;

            // 3. Fine discrete angular collision sampling guard across intermediate yaw increments.
            bool rotationBlocked = !TryRotateSnoutSweptGuarded(
                pos,
                currentSnoutDir,
                moveDirXZ,
                profile.rotationSpeedDeg,
                dt,
                out Vector3 updatedSnoutDir,
                out Collider rotBlocker,
                out Vector3 rotBlockPoint);

            // 4. Per-passage (or profile default) heading-alignment gate BEFORE advancing.
            float effectiveHeadingLimitDeg = _activeWaypoint.maxHeadingErrorDeg > 0f
                ? _activeWaypoint.maxHeadingErrorDeg
                : profile.defaultTranslationHeadingToleranceDeg;
            float headingErrorDeg = Vector3.Angle(updatedSnoutDir, moveDirXZ);

            if (headingErrorDeg > effectiveHeadingLimitDeg)
            {
                if (rotationBlocked)
                {
                    // Cannot rotate into alignment because an obstacle blocks the turn arc.
                    HandleBlocker(rotBlocker, rotBlockPoint, dt);
                }
                else
                {
                    // Rotating in place toward passage/segment axis; keep active locomotion state.
                    if (_movementOutcome == RemanenciaLocomotionOutcome.WaitingForDynamicBlocker)
                    {
                        _movementOutcome = RemanenciaLocomotionOutcome.Moving;
                        _dynamicBlockWaitElapsed = 0f;
                    }
                    ApplyActiveAnimationState();
                }
                return;
            }

            // 5. Nearest-valid-hit translational sweep of the creature's body capsule.
            float speed = GetGroundSpeed(_activeWaypoint.gait);
            float desiredStep = Mathf.Min(distXZ, speed * dt);
            float skinWidth = Mathf.Max(0.002f, profile.collisionSkinWidth);

            if (TryFindNearestBlockingSweepHit(
                    pos,
                    updatedSnoutDir,
                    moveDirXZ,
                    desiredStep + skinWidth,
                    out Collider sweepBlocker,
                    out float sweepHitDistance,
                    out Vector3 sweepHitPoint))
            {
                float safeAdvance = Mathf.Max(0f, sweepHitDistance - skinWidth);
                if (safeAdvance > 0.001f)
                {
                    Vector3 partialPos = new Vector3(
                        pos.x + moveDirXZ.x * safeAdvance,
                        pos.y,
                        pos.z + moveDirXZ.z * safeAdvance);
                    if (!HasBlockingOverlapAt(partialPos, updatedSnoutDir, out _, out _))
                    {
                        transform.position = partialPos;
                    }
                }

                HandleBlocker(sweepBlocker, sweepHitPoint, dt);
                return;
            }

            // 6. Mandatory candidate-position overlap check BEFORE applying movement.
            Vector3 candidatePos = new Vector3(
                pos.x + moveDirXZ.x * desiredStep,
                pos.y,
                pos.z + moveDirXZ.z * desiredStep);

            if (HasBlockingOverlapAt(candidatePos, updatedSnoutDir, out Collider candidateBlocker, out Vector3 candidatePoint))
            {
                HandleBlocker(candidateBlocker, candidatePoint, dt);
                return;
            }

            // Movement step is completely clear.
            if (_movementOutcome == RemanenciaLocomotionOutcome.WaitingForDynamicBlocker)
            {
                _movementOutcome = RemanenciaLocomotionOutcome.Moving;
                _dynamicBlockWaitElapsed = 0f;
                _lastBlockingCollider = null;
            }

            ApplyActiveAnimationState();
            transform.position = candidatePos;
            SyncAnimatorSpeedToDisplacement(dt > 0.0001f ? desiredStep / dt : 0f, ResolveGroundLocomotionState());

            if (distXZ - desiredStep <= tol * 0.5f)
            {
                Vector3 finalSnap = new Vector3(dest.x, pos.y, dest.z);
                if (HasBlockingOverlapAt(finalSnap, updatedSnoutDir, out Collider finalBlocker, out Vector3 finalPoint))
                {
                    HandleBlocker(finalBlocker, finalPoint, dt);
                    return;
                }
                transform.position = finalSnap;
                AdvanceNextWaypoint();
            }
        }

        private bool TryRotateSnoutSweptGuarded(
            Vector3 rootPos,
            Vector3 currentSnoutDirXZ,
            Vector3 targetDirXZ,
            float degPerSec,
            float dt,
            out Vector3 resultingSnoutDirXZ,
            out Collider blockingCollider,
            out Vector3 blockPoint)
        {
            resultingSnoutDirXZ = currentSnoutDirXZ;
            blockingCollider = null;
            blockPoint = rootPos;

            float signedAngle = Vector3.SignedAngle(currentSnoutDirXZ, targetDirXZ, Vector3.up);
            float maxDelta = Mathf.Max(10f, degPerSec) * dt;
            float clampedDelta = Mathf.Clamp(signedAngle, -maxDelta, maxDelta);

            if (Mathf.Abs(clampedDelta) < 0.05f)
            {
                return true;
            }

            float stepSizeDeg = Mathf.Clamp(profile.rotationSweepStepDeg, 0.5f, 15f);
            bool isNarrowPassageSegment = _hasActiveDestination &&
                                          _activeWaypoint.maxHeadingErrorDeg > 0f &&
                                          _activeWaypoint.maxHeadingErrorDeg <= 15.0f;
            if (IsCarryGaitEnforced || isNarrowPassageSegment)
            {
                stepSizeDeg = Mathf.Min(stepSizeDeg, RemanenciaCreatureMovementProfile.DefaultNarrowOrCarryRotationSweepStepDeg);
            }
            int substeps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(clampedDelta) / stepSizeDeg));
            float lastSafeAngle = 0f;
            bool blocked = false;

            for (int i = 1; i <= substeps; i++)
            {
                float testAngle = clampedDelta * ((float)i / substeps);
                Vector3 testDir = Quaternion.AngleAxis(testAngle, Vector3.up) * currentSnoutDirXZ;
                testDir = FlattenXZ(testDir).normalized;

                if (HasBlockingOverlapAt(rootPos, testDir, out Collider hitCol, out Vector3 hitPt))
                {
                    blockingCollider = hitCol;
                    blockPoint = hitPt;
                    blocked = true;
                    break;
                }

                lastSafeAngle = testAngle;
            }

            if (Mathf.Abs(lastSafeAngle) >= 0.05f)
            {
                Vector3 finalDir = FlattenXZ(Quaternion.AngleAxis(lastSafeAngle, Vector3.up) * currentSnoutDirXZ).normalized;
                transform.rotation = Quaternion.LookRotation(-finalDir, Vector3.up);
                resultingSnoutDirXZ = finalDir;
            }

            return !blocked;
        }

        private bool HasBlockingOverlapAt(
            Vector3 rootPos,
            Vector3 snoutDirXZ,
            out Collider blockingCollider,
            out Vector3 blockPoint)
        {
            return HasBlockingOverlapAt(
                rootPos,
                snoutDirXZ,
                ignoreDynamicBlockers: false,
                in _climbStaging,
                out blockingCollider,
                out blockPoint);
        }

        private bool HasBlockingOverlapAt(
            Vector3 rootPos,
            Vector3 snoutDirXZ,
            bool ignoreDynamicBlockers,
            in ClimbStagingContext climbStaging,
            out Collider blockingCollider,
            out Vector3 blockPoint)
        {
            blockingCollider = null;
            blockPoint = rootPos;

            int mask = profile.collisionMask.value == 0 ? RemanenciaCreatureMovementProfile.DefaultCollisionMask : profile.collisionMask.value;
            ComputeBodyCapsuleWorld(rootPos, snoutDirXZ, profile, out Vector3 p1, out Vector3 p2);

            Collider[] bodyHits = Physics.OverlapCapsule(
                p1,
                p2,
                profile.capsuleRadius,
                mask,
                QueryTriggerInteraction.Ignore);

            return TrySelectFirstValidOverlap(
                bodyHits,
                rootPos,
                ignoreDynamicBlockers,
                in climbStaging,
                out blockingCollider,
                out blockPoint);
        }

        private bool TrySelectFirstValidOverlap(
            Collider[] overlaps,
            Vector3 referencePos,
            bool ignoreDynamicBlockers,
            in ClimbStagingContext climbStaging,
            out Collider bestCollider,
            out Vector3 bestPoint)
        {
            bestCollider = null;
            bestPoint = referencePos;
            if (overlaps == null || overlaps.Length == 0) return false;

            float bestDistSq = float.PositiveInfinity;
            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider col = overlaps[i];
                if (!IsValidBlockingCollider(col, ignoreDynamicBlockers, in climbStaging)) continue;

                Vector3 closest = SafeClosestPoint(col, referencePos);
                float distSq = (closest - referencePos).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestCollider = col;
                    bestPoint = closest;
                }
            }

            return bestCollider != null;
        }

        private bool TryFindNearestBlockingSweepHit(
            Vector3 rootPos,
            Vector3 snoutDirXZ,
            Vector3 moveDirXZ,
            float castDistance,
            out Collider nearestCollider,
            out float nearestDistance,
            out Vector3 nearestPoint)
        {
            return TryFindNearestBlockingSweepHit(
                rootPos,
                snoutDirXZ,
                moveDirXZ,
                castDistance,
                ignoreDynamicBlockers: false,
                in _climbStaging,
                out nearestCollider,
                out nearestDistance,
                out nearestPoint);
        }

        private bool TryFindNearestBlockingSweepHit(
            Vector3 rootPos,
            Vector3 snoutDirXZ,
            Vector3 moveDirXZ,
            float castDistance,
            bool ignoreDynamicBlockers,
            in ClimbStagingContext climbStaging,
            out Collider nearestCollider,
            out float nearestDistance,
            out Vector3 nearestPoint)
        {
            nearestCollider = null;
            nearestDistance = float.PositiveInfinity;
            nearestPoint = rootPos;

            int mask = profile.collisionMask.value == 0 ? RemanenciaCreatureMovementProfile.DefaultCollisionMask : profile.collisionMask.value;
            ComputeBodyCapsuleWorld(rootPos, snoutDirXZ, profile, out Vector3 p1, out Vector3 p2);

            RaycastHit[] bodyHits = Physics.CapsuleCastAll(
                p1,
                p2,
                profile.capsuleRadius,
                moveDirXZ,
                castDistance,
                mask,
                QueryTriggerInteraction.Ignore);

            AccumulateNearestValidHit(bodyHits, ignoreDynamicBlockers, in climbStaging, ref nearestCollider, ref nearestDistance, ref nearestPoint);
            return nearestCollider != null;
        }

        private void AccumulateNearestValidHit(
            RaycastHit[] hits,
            bool ignoreDynamicBlockers,
            in ClimbStagingContext climbStaging,
            ref Collider nearestCollider,
            ref float nearestDistance,
            ref Vector3 nearestPoint)
        {
            if (hits == null || hits.Length == 0) return;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (!IsValidBlockingCollider(col, ignoreDynamicBlockers, in climbStaging)) continue;

                if (hits[i].distance < nearestDistance)
                {
                    nearestDistance = hits[i].distance;
                    nearestCollider = col;
                    nearestPoint = hits[i].point;
                }
            }
        }

        private bool IsValidBlockingCollider(Collider col, bool ignoreDynamicBlockers, in ClimbStagingContext climbStaging)
        {
            if (col == null || !col.enabled || col.isTrigger) return false;

            Transform ct = col.transform;
            if (IsDescendantOrSelf(ct, transform)) return false;
            if (_ignoredCollisionRoot != null && IsDescendantOrSelf(ct, _ignoredCollisionRoot)) return false;
            if (ignoreDynamicBlockers && IsDynamicBlocker(col)) return false;
            if (climbStaging.Active && IsAuthorizedClimbSurface(col, in climbStaging)) return false;

            return true;
        }

        private void HandleBlocker(Collider blocker, Vector3 hitPoint, float dt)
        {
            _lastBlockingCollider = blocker;
            _lastBlockPoint = hitPoint;

            if (IsDynamicBlocker(blocker))
            {
                _movementOutcome = RemanenciaLocomotionOutcome.WaitingForDynamicBlocker;
                _dynamicBlockWaitElapsed += dt;
                ApplyStoppedAnimationState();

                float grace = Mathf.Max(0.25f, profile.dynamicBlockGraceSeconds);
                if (_dynamicBlockWaitElapsed >= grace)
                {
                    _waypoints.Clear();
                    _hasActiveDestination = false;
                    _movementOutcome = RemanenciaLocomotionOutcome.BlockedDynamicTimeout;
                    RecordTermination(RemanenciaLocomotionOutcome.BlockedDynamicTimeout, blocker, hitPoint);
                    ApplyStoppedAnimationState();
                }
                return;
            }

            // Static blocker: halt immediately, clear remaining queue, preserve requested final destination.
            _waypoints.Clear();
            _hasActiveDestination = false;
            _dynamicBlockWaitElapsed = 0f;
            _movementOutcome = RemanenciaLocomotionOutcome.BlockedStatic;
            RecordTermination(RemanenciaLocomotionOutcome.BlockedStatic, blocker, hitPoint);
            ApplyStoppedAnimationState();
        }

        private void RecordTermination(RemanenciaLocomotionOutcome outcome, Collider blocker, Vector3 contactPoint)
        {
            if (_movementRequestId <= 0 || _activeRequestTerminated) return;
            _activeRequestTerminated = true;
            _lastTerminationRecord = new RemanenciaMovementTerminationRecord(
                _movementRequestId,
                outcome,
                blocker,
                contactPoint,
                _hasRequestedFinalDestination ? _requestedFinalDestination : transform.position);
            OnMovementTerminated?.Invoke(_lastTerminationRecord);
        }

        public static bool IsDynamicBlocker(Collider col)
        {
            if (col == null) return false;
            if (col is CharacterController) return true;
            if (col.GetComponentInParent<FirstPersonPlayer>() != null) return true;
            if (col.attachedRigidbody != null && !col.attachedRigidbody.isKinematic) return true;
            if (col.GetComponentInParent<RemanenciaCreatureLocomotionMotor>() != null) return true;
            if (string.Equals(col.name, "ObserverBody", StringComparison.Ordinal)) return true;
            return false;
        }

        private void StepClimbing(float dt)
        {
            Vector3 pos = transform.position;
            Vector3 dest = _activeWaypoint.position;
            Vector3 delta = dest - pos;
            float dist = delta.magnitude;
            float tol = Mathf.Max(0.01f, profile.arrivalTolerance);

            // Maintain stable wall-facing orientation during vertical climb
            Vector3 wallDirXZ = new Vector3(_activeWaypoint.climbFacingDirection.x, 0f, _activeWaypoint.climbFacingDirection.z);
            if (wallDirXZ.sqrMagnitude > 1e-4f)
            {
                RotateSnoutToward(wallDirXZ.normalized, profile.rotationSpeedDeg, dt);
            }

            if (dist <= tol)
            {
                transform.position = dest;
                AdvanceNextWaypoint();
                return;
            }

            float climbVel = IsCarryGaitEnforced
                ? Mathf.Max(0.01f, profile.carryClimbSpeed)
                : Mathf.Max(0.01f, profile.climbSpeed);
            float step = Mathf.Min(dist, climbVel * dt);
            transform.position = pos + (delta / dist) * step;
            SyncAnimatorSpeedToDisplacement(
                dt > 0.0001f ? step / dt : 0f,
                IsCarryGaitEnforced ? RemanenciaCreatureLocomotionState.CarryClimb : RemanenciaCreatureLocomotionState.ClimbUp);

            if (dist - step <= tol * 0.5f)
            {
                transform.position = dest;
                AdvanceNextWaypoint();
            }
        }

        private void AdvanceNextWaypoint(bool isInitialDequeue = false)
        {
            while (_waypoints.Count > 0)
            {
                RemanenciaCreatureWaypoint next = _waypoints.Dequeue();
                if (next.isClimb && next.position.y < transform.position.y - 0.02f)
                {
                    Debug.LogWarning($"[{nameof(RemanenciaCreatureLocomotionMotor)}] Skipping unsupported downward climb waypoint at Y={next.position.y:F2}.", this);
                    continue;
                }
                _activeWaypoint = next;
                _hasActiveDestination = true;
                _movementOutcome = RemanenciaLocomotionOutcome.Moving;
                _carryClimbPoseInterrupted = false;
                ApplyActiveAnimationState();
                return;
            }

            _hasActiveDestination = false;
            _dynamicBlockWaitElapsed = 0f;
            _carryClimbPoseInterrupted = false;
            if (isInitialDequeue)
            {
                _activeRequestTerminated = true;
                _hasRequestedFinalDestination = false;
                _movementOutcome = RemanenciaLocomotionOutcome.None;
                ApplyStoppedAnimationState();
                return;
            }

            _movementOutcome = RemanenciaLocomotionOutcome.ReachedDestination;
            RecordTermination(RemanenciaLocomotionOutcome.ReachedDestination, null, transform.position);
            ApplyStoppedAnimationState();
        }

        private void ApplyStoppedAnimationState()
        {
            RemanenciaCreatureAnimationDriver driver = AnimationDriver;
            if (driver == null) return;

            driver.SetLocomotionSpeedScale(1.0f);
            if (IsCarryGaitEnforced)
            {
                driver.SetCarrySafeIdlePose(_carryClimbPoseInterrupted);
            }
            else
            {
                driver.SetLocomotionState(_stopIdleState);
            }
        }

        private RemanenciaCreatureLocomotionState ResolveGroundLocomotionState()
        {
            RemanenciaCreatureGait activeGait = IsCarryGaitEnforced
                ? RemanenciaCreatureGait.Carry
                : _activeWaypoint.gait;
            return activeGait switch
            {
                RemanenciaCreatureGait.Creep => RemanenciaCreatureLocomotionState.Creep,
                RemanenciaCreatureGait.Run => RemanenciaCreatureLocomotionState.Run,
                RemanenciaCreatureGait.Carry => RemanenciaCreatureLocomotionState.CarryMove,
                _ => RemanenciaCreatureLocomotionState.Walk,
            };
        }

        private void SyncAnimatorSpeedToDisplacement(float actualSpeedMps, RemanenciaCreatureLocomotionState activeState)
        {
            RemanenciaCreatureAnimationDriver driver = AnimationDriver;
            if (driver == null) return;
            EnsureProfileReady();
            float refSpeed = profile.GetClipReferenceSpeed(activeState);
            float scale = Mathf.Clamp(
                actualSpeedMps / Mathf.Max(0.05f, refSpeed),
                profile.minAnimatorSpeedScale,
                profile.maxAnimatorSpeedScale);
            driver.SetLocomotionSpeedScale(scale);
        }

        private bool BeginCarryRootTurn(int direction, float speedMultiplier)
        {
            RemanenciaCreatureAnimationDriver driver = AnimationDriver;
            if (!IsCarryGaitEnforced || driver == null || !driver.HasValidAnimator ||
                driver.IsPlayingOneShot ||
                driver.CurrentLocomotionState == RemanenciaCreatureLocomotionState.CarryClimb ||
                _hasActiveDestination || _isCarryTurning)
            {
                return false;
            }

            float effectiveSpeed = Mathf.Max(0.1f, driver.PlaybackSpeed * Mathf.Clamp(speedMultiplier, 0.1f, 4f));
            _carryTurnDuration = 1.0f / effectiveSpeed; // Existing authored 90-degree clips are 30 frames at 30 FPS.
            _carryTurnElapsed = 0f;
            _carryTurnStartRotation = transform.rotation;
            _carryTurnTargetRotation = Quaternion.AngleAxis(direction * 90f, Vector3.up) * _carryTurnStartRotation;
            _isCarryTurning = true;

            // Keep the complete carried assembly rigid relative to the creature root while turning.
            // The head-leading yaw in the generic turn clips is unsafe for an attached remnant, so
            // resume the stabilized CarryLoop while the root turn is swept and collision-validated.
            driver.SetCarrySafeIdlePose();
            // Keep the stabilized carry gait running while the root turns so the paws can
            // continue stepping instead of rotating as a frozen pose and visibly sliding.
            // The full CarryLoop cycle is already inside the ground-carry cargo envelope.
            driver.SetLocomotionState(RemanenciaCreatureLocomotionState.CarryMove, 0f);
            return true;
        }

        private void StepCarryRootTurn(float deltaTime)
        {
            _carryTurnElapsed += deltaTime;
            float normalized = Mathf.Clamp01(_carryTurnElapsed / Mathf.Max(0.01f, _carryTurnDuration));
            float eased = normalized * normalized * (3f - 2f * normalized);
            Quaternion candidateRotation = Quaternion.Slerp(_carryTurnStartRotation, _carryTurnTargetRotation, eased);
            Vector3 currentSnout = GetCurrentSnoutDirXZ();
            Vector3 candidateSnout = FlattenXZ(candidateRotation * Vector3.back);
            if (candidateSnout.sqrMagnitude < 1e-6f) candidateSnout = currentSnout;
            else candidateSnout.Normalize();

            if (!ValidateGroundTurn(
                    transform.position,
                    currentSnout,
                    candidateSnout,
                    0f,
                    includeCargoSphere: true,
                    ignoreDynamicBlockers: false,
                    out RemanenciaGroundTraversalCheckResult turnCheck))
            {
                // The environment may change while a turn is in progress. Keep the last safe
                // orientation and remain in the carry-safe stationary pose rather than rotating
                // the attached remnant through a newly occupied space.
                _lastBlockingCollider = turnCheck.BlockingCollider;
                _lastBlockPoint = turnCheck.BlockPoint;
                _isCarryTurning = false;
                _carryTurnElapsed = 0f;
                ApplyStoppedAnimationState();
                return;
            }

            transform.rotation = candidateRotation;

            if (normalized < 1f) return;

            transform.rotation = _carryTurnTargetRotation;
            _isCarryTurning = false;
            _carryTurnElapsed = 0f;

            // A route may have been queued while the in-place turn was completing.
            if (_hasActiveDestination)
            {
                ApplyActiveAnimationState();
            }
            else if (IsCarryGaitEnforced)
            {
                AnimationDriver?.SetCarrySafeIdlePose();
            }
        }

        private void ApplyActiveAnimationState()
        {
            if (AnimationDriver == null || !_hasActiveDestination) return;
            if (_isCarryTurning) return;

            if (_activeWaypoint.isClimb)
            {
                AnimationDriver.SetLocomotionState(IsCarryGaitEnforced
                    ? RemanenciaCreatureLocomotionState.CarryClimb
                    : RemanenciaCreatureLocomotionState.ClimbUp);
                return;
            }

            RemanenciaCreatureGait activeGait = IsCarryGaitEnforced
                ? RemanenciaCreatureGait.Carry
                : _activeWaypoint.gait;
            RemanenciaCreatureLocomotionState loc = activeGait switch
            {
                RemanenciaCreatureGait.Creep => RemanenciaCreatureLocomotionState.Creep,
                RemanenciaCreatureGait.Run => RemanenciaCreatureLocomotionState.Run,
                RemanenciaCreatureGait.Carry => RemanenciaCreatureLocomotionState.CarryMove,
                _ => RemanenciaCreatureLocomotionState.Walk,
            };
            AnimationDriver.SetLocomotionState(loc);
        }

        private float GetGroundSpeed(RemanenciaCreatureGait gait)
        {
            RemanenciaCreatureGait effective = IsCarryGaitEnforced ? RemanenciaCreatureGait.Carry : gait;
            return effective switch
            {
                RemanenciaCreatureGait.Creep => Mathf.Max(0.01f, profile.creepSpeed),
                RemanenciaCreatureGait.Run => Mathf.Max(0.01f, profile.runSpeed),
                RemanenciaCreatureGait.Carry => Mathf.Max(0.01f, profile.carrySpeed),
                _ => Mathf.Max(0.01f, profile.walkSpeed),
            };
        }

        private void RotateSnoutToward(Vector3 worldHorizontalDir, float degPerSec, float dt)
        {
            if (worldHorizontalDir.sqrMagnitude < 1e-6f) return;
            // Creature model faces -transform.forward (-Z) at rest
            Quaternion targetRot = Quaternion.LookRotation(-worldHorizontalDir.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, Mathf.Max(10f, degPerSec) * dt);
        }

        private Vector3 GetCurrentSnoutDirXZ()
        {
            Vector3 snout = FlattenXZ(-transform.forward);
            return snout.sqrMagnitude > 1e-6f ? snout.normalized : Vector3.back;
        }

        private void EnsureProfileReady()
        {
            if (profile == null)
            {
                profile = DetectFemaleVariant()
                    ? RemanenciaCreatureMovementProfile.CreateFemaleDefault()
                    : RemanenciaCreatureMovementProfile.CreateMaleDefault();
            }
            else
            {
                profile.EnsureValidCollisionDefaults(DetectFemaleVariant());
            }
        }

        private bool DetectFemaleVariant()
        {
            return GetComponent<RemanenciaFemaleEvasiveBehavior>() != null ||
                   GetComponent<RemanenciaFemaleRemnantCarryBehavior>() != null ||
                   GetComponent<RemanenciaFemaleScavengingBehavior>() != null ||
                   (profile != null && profile.walkSpeed >= 0.45f);
        }

        private void ClearBlockerDiagnostics()
        {
            _lastBlockingCollider = null;
            _lastBlockPoint = Vector3.zero;
            _dynamicBlockWaitElapsed = 0f;
        }

        private static RemanenciaCreatureLocomotionState SanitizeIdleState(RemanenciaCreatureLocomotionState idleState)
        {
            return (idleState == RemanenciaCreatureLocomotionState.IdleRest ||
                    idleState == RemanenciaCreatureLocomotionState.IdleAlert)
                ? idleState
                : RemanenciaCreatureLocomotionState.IdleRest;
        }

        private static bool IsDescendantOrSelf(Transform candidate, Transform root)
        {
            if (candidate == null || root == null) return false;
            return candidate == root || candidate.IsChildOf(root);
        }

        private static Vector3 FlattenXZ(Vector3 v)
        {
            return new Vector3(v.x, 0f, v.z);
        }

        private static float DistanceXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        private static Vector3 SafeClosestPoint(Collider col, Vector3 point)
        {
            if (col == null) return point;
            if (col is BoxCollider || col is SphereCollider || col is CapsuleCollider ||
                (col is MeshCollider mc && mc.convex))
            {
                return col.ClosestPoint(point);
            }
            return col.bounds.ClosestPoint(point);
        }
    }
}
