using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum RemanenciaCreatureGait
    {
        Walk = 0,
        Creep = 1,
        Run = 2,
        Carry = 3,
    }

    [Serializable]
    public struct RemanenciaCreatureWaypoint
    {
        public Vector3 position;
        public bool isClimb;
        public Vector3 climbFacingDirection;
        public RemanenciaCreatureGait gait;

        public static RemanenciaCreatureWaypoint Ground(Vector3 worldPos, RemanenciaCreatureGait gait = RemanenciaCreatureGait.Walk)
        {
            return new RemanenciaCreatureWaypoint
            {
                position = worldPos,
                isClimb = false,
                climbFacingDirection = Vector3.zero,
                gait = gait,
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
            };
        }
    }

    /// <summary>
    /// Reusable waypoint-driven locomotion motor shared by both male and female variants.
    /// Moves the creature's Transform explicitly along XZ ground routes or 3D upward climb segments,
    /// without autonomous AI decisions, perception, or NavMesh dependencies.
    /// Note: The exported Remanencia creature mesh faces -transform.forward (-Z) at rest.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RemanenciaCreatureAnimationDriver))]
    public sealed class RemanenciaCreatureLocomotionMotor : MonoBehaviour
    {
        [SerializeField] private RemanenciaCreatureMovementProfile profile = RemanenciaCreatureMovementProfile.CreateMaleDefault();
        [SerializeField] private RemanenciaCreatureAnimationDriver animationDriver;

        private readonly Queue<RemanenciaCreatureWaypoint> _waypoints = new Queue<RemanenciaCreatureWaypoint>();
        private RemanenciaCreatureWaypoint _activeWaypoint;
        private bool _hasActiveDestination;
        private RemanenciaCreatureLocomotionState _stopIdleState = RemanenciaCreatureLocomotionState.IdleRest;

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
        public bool IsMoving => _hasActiveDestination;
        public bool IsClimbing => _hasActiveDestination && _activeWaypoint.isClimb;
        public RemanenciaCreatureGait CurrentGait => IsCarryGaitEnforced ? RemanenciaCreatureGait.Carry : _activeWaypoint.gait;
        public Vector3 CurrentDestination => _hasActiveDestination ? _activeWaypoint.position : transform.position;
        public int RemainingWaypoints => _waypoints.Count + (_hasActiveDestination ? 1 : 0);

        private void Awake()
        {
            if (profile == null) profile = RemanenciaCreatureMovementProfile.CreateMaleDefault();
            if (animationDriver == null) animationDriver = GetComponent<RemanenciaCreatureAnimationDriver>();
            animationDriver?.Initialize();
        }

        public void ConfigureProfile(RemanenciaCreatureMovementProfile newProfile)
        {
            if (newProfile != null)
            {
                profile = newProfile.Clone();
            }
        }

        public void MoveTo(Vector3 destination, RemanenciaCreatureGait gait = RemanenciaCreatureGait.Walk)
        {
            _waypoints.Clear();
            RemanenciaCreatureGait effectiveGait = IsCarryGaitEnforced ? RemanenciaCreatureGait.Carry : gait;
            _activeWaypoint = RemanenciaCreatureWaypoint.Ground(destination, effectiveGait);
            _hasActiveDestination = true;
            _stopIdleState = RemanenciaCreatureLocomotionState.IdleRest;
            ApplyActiveAnimationState();
        }

        public bool ClimbTo(Vector3 topDestination, Vector3 wallFacingDirection)
        {
            if (topDestination.y < transform.position.y - 0.02f)
            {
                Debug.LogWarning($"[{nameof(RemanenciaCreatureLocomotionMotor)}] Downward climbing from Y={transform.position.y:F2} to Y={topDestination.y:F2} is not supported in 07.46B.", this);
                return false;
            }

            _waypoints.Clear();
            _activeWaypoint = RemanenciaCreatureWaypoint.Climb(topDestination, wallFacingDirection);
            _hasActiveDestination = true;
            _stopIdleState = RemanenciaCreatureLocomotionState.IdleRest;
            ApplyActiveAnimationState();
            return true;
        }

        public void FollowWaypoints(IReadOnlyList<RemanenciaCreatureWaypoint> waypoints, RemanenciaCreatureLocomotionState finalIdle = RemanenciaCreatureLocomotionState.IdleRest)
        {
            _waypoints.Clear();
            _hasActiveDestination = false;
            _stopIdleState = finalIdle;

            if (waypoints == null || waypoints.Count == 0)
            {
                Stop(finalIdle);
                return;
            }

            for (int i = 0; i < waypoints.Count; i++)
            {
                _waypoints.Enqueue(waypoints[i]);
            }

            AdvanceNextWaypoint();
        }

        public void Stop(RemanenciaCreatureLocomotionState idleState = RemanenciaCreatureLocomotionState.IdleRest)
        {
            _waypoints.Clear();
            _hasActiveDestination = false;
            if (idleState != RemanenciaCreatureLocomotionState.IdleRest &&
                idleState != RemanenciaCreatureLocomotionState.IdleAlert)
            {
                idleState = RemanenciaCreatureLocomotionState.IdleRest;
            }
            _stopIdleState = idleState;
            AnimationDriver?.SetLocomotionState(idleState);
        }

        public bool TriggerTurnLeft90(float speedMultiplier = 1f)
        {
            return AnimationDriver != null && AnimationDriver.PlayTurnLeft90(speedMultiplier);
        }

        public bool TriggerTurnRight90(float speedMultiplier = 1f)
        {
            return AnimationDriver != null && AnimationDriver.PlayTurnRight90(speedMultiplier);
        }

        public bool TriggerStartle(float speedMultiplier = 1f)
        {
            return AnimationDriver != null && AnimationDriver.PlayStartle(speedMultiplier);
        }

        private void Update()
        {
            if (!_hasActiveDestination) return;

            RemanenciaCreatureAnimationDriver driver = AnimationDriver;
            // Pause translational steering while a 90-degree turn clip owns creature yaw
            if (driver != null && driver.IsTurning) return;

            ApplyActiveAnimationState();

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_activeWaypoint.isClimb)
            {
                StepClimbing(dt);
            }
            else
            {
                StepGroundMovement(dt);
            }
        }

        private void StepGroundMovement(float dt)
        {
            Vector3 pos = transform.position;
            Vector3 dest = _activeWaypoint.position;
            // Preserve current floor Y elevation strictly during ground locomotion
            Vector3 deltaXZ = new Vector3(dest.x - pos.x, 0f, dest.z - pos.z);
            float distXZ = deltaXZ.magnitude;
            float tol = Mathf.Max(0.01f, profile.arrivalTolerance);

            if (distXZ <= tol)
            {
                transform.position = new Vector3(dest.x, pos.y, dest.z);
                AdvanceNextWaypoint();
                return;
            }

            Vector3 dirXZ = deltaXZ / distXZ;
            RotateSnoutToward(dirXZ, profile.rotationSpeedDeg, dt);

            float speed = GetGroundSpeed(_activeWaypoint.gait);
            float step = Mathf.Min(distXZ, speed * dt);
            transform.position = new Vector3(pos.x + dirXZ.x * step, pos.y, pos.z + dirXZ.z * step);

            if (distXZ - step <= tol * 0.5f)
            {
                transform.position = new Vector3(dest.x, pos.y, dest.z);
                AdvanceNextWaypoint();
            }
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

            if (dist - step <= tol * 0.5f)
            {
                transform.position = dest;
                AdvanceNextWaypoint();
            }
        }

        private void AdvanceNextWaypoint()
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
                ApplyActiveAnimationState();
                return;
            }

            _hasActiveDestination = false;
            AnimationDriver?.SetLocomotionState(_stopIdleState);
        }

        private void ApplyActiveAnimationState()
        {
            if (AnimationDriver == null || !_hasActiveDestination) return;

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
    }
}
