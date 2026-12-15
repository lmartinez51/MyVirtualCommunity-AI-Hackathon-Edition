using System.Collections.Generic;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum RemanenciaFemaleBehaviorState
    {
        Inactive = 0,
        DenObserving = 1,
        CautiousMove = 2,
        FleeingToRefuge = 3,
        AscendingChase = 4,
        Concealed = 5,
        Recovery = 6,
    }

    public enum RemanenciaFemaleRefugeStage
    {
        SupplyStorageDen = 0,
        LinenHideout = 1,
        Room201Upper = 2,
        Room203Upper = 3,
    }

    /// <summary>
    /// Deterministic evasive refuge progression behavior for the Female Remanencia creature:
    ///   - Safe inactive state until Initialize() is called.
    ///   - Stage 0 (Supply Storage): observes at distance, avoids confrontation.
    ///   - Stage 1 (Linen): flees through F-P1 when threatened or illuminated.
    ///   - Stage 2 (Room 201): executes an authentic 3D upward climb through F-R1 via
    ///     RemanenciaCreatureLocomotionMotor.Climb when approached in Linen.
    ///   - Stage 3 (Room 203): retreats through F-P2 -> F-P3 if pressed on the upper floor.
    ///   - Remains concealed while threat persists; never teleports and never climbs downward.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RemanenciaCreatureLocomotionMotor))]
    [RequireComponent(typeof(RemanenciaCreaturePerceptionSensor))]
    public sealed class RemanenciaFemaleEvasiveBehavior : MonoBehaviour
    {
        [Header("Evasive & Concealment Tuning")]
        [SerializeField, Min(1.0f)] private float denFleeDistance = 7.5f;
        [SerializeField, Min(1.0f)] private float hideoutProximityBreachDistance = 3.8f;
        [SerializeField, Min(1.0f)] private float hideoutSightBreachDistance = 5.2f;
        [SerializeField, Min(0.5f)] private float safeRecoverySeconds = 2.5f;
        [SerializeField, Min(0.5f)] private float minConcealHoldSeconds = 1.6f;

        private RemanenciaCreatureLocomotionMotor _motor;
        private RemanenciaCreaturePerceptionSensor _sensor;
        private RemanenciaFemaleRemnantCarryBehavior _carryBehavior;
        private RemanenciaFemaleScavengingBehavior _scavengingBehavior;
        private RemanenciaCreatureHabitatAnchors _anchors;

        private bool IsCarryTransactionActive =>
            _carryBehavior != null && (_carryBehavior.IsPickingUp || _carryBehavior.IsDropping);

        private bool IsScavengingOwningLocomotion =>
            _scavengingBehavior != null && _scavengingBehavior.IsOwningLocomotion;

        public bool HasQualifyingDenThreat =>
            _sensor != null &&
            (_sensor.IsPlayerNear ||
             _sensor.IsIlluminated ||
             (_sensor.CanSeePlayer && _sensor.DistanceToPlayer <= denFleeDistance));

        private RemanenciaFemaleBehaviorState _currentState = RemanenciaFemaleBehaviorState.Inactive;
        private RemanenciaFemaleRefugeStage _currentStage = RemanenciaFemaleRefugeStage.SupplyStorageDen;
        private RemanenciaFemaleRefugeStage _pendingStage = RemanenciaFemaleRefugeStage.SupplyStorageDen;
        private float _stateTimer;
        private float _calmTimer;
        private float _concealedDuration;
        private bool _recoveryToggle;
        private bool _initialized;

        public RemanenciaFemaleBehaviorState CurrentState => _currentState;
        public RemanenciaFemaleRefugeStage CurrentRefugeStage => _currentStage;
        public bool IsInitialized => _initialized;
        public bool HasAscendedVerticalChase { get; private set; }
        public float ConcealedDuration => _concealedDuration;
        public int EvasionTransitionsCount { get; private set; }

        public bool CanStartCarryTransaction
        {
            get
            {
                if (_motor != null && _motor.IsMoving) return false;
                if (!_initialized || _currentState == RemanenciaFemaleBehaviorState.Inactive) return true;
                return _currentState != RemanenciaFemaleBehaviorState.FleeingToRefuge &&
                       _currentState != RemanenciaFemaleBehaviorState.AscendingChase &&
                       _currentState != RemanenciaFemaleBehaviorState.CautiousMove;
            }
        }

        private void Awake()
        {
            _motor = GetComponent<RemanenciaCreatureLocomotionMotor>();
            _sensor = GetComponent<RemanenciaCreaturePerceptionSensor>();
            _carryBehavior = GetComponent<RemanenciaFemaleRemnantCarryBehavior>();
            _scavengingBehavior = GetComponent<RemanenciaFemaleScavengingBehavior>();
        }

        private void Update()
        {
            if (!_initialized || _currentState == RemanenciaFemaleBehaviorState.Inactive) return;
            StepBehavior(Time.deltaTime);
        }

        public bool Initialize(
            RemanenciaCreatureHabitatAnchors anchors,
            RemanenciaCreaturePerceptionSensor sensorOverride = null)
        {
            if (_motor == null) _motor = GetComponent<RemanenciaCreatureLocomotionMotor>();
            if (_carryBehavior == null) _carryBehavior = GetComponent<RemanenciaFemaleRemnantCarryBehavior>();
            if (_scavengingBehavior == null) _scavengingBehavior = GetComponent<RemanenciaFemaleScavengingBehavior>();
            if (_sensor == null) _sensor = sensorOverride != null
                ? sensorOverride
                : GetComponent<RemanenciaCreaturePerceptionSensor>();
            else if (sensorOverride != null) _sensor = sensorOverride;

            if (anchors == null || !anchors.IsFemaleComplete)
            {
                Debug.LogWarning($"[{nameof(RemanenciaFemaleEvasiveBehavior)}] Cannot initialize without complete Female habitat anchors.", this);
                Deactivate();
                return false;
            }

            _anchors = anchors;
            _initialized = true;
            HasAscendedVerticalChase = transform.position.y >= anchors.FemaleChaseTopPosition.y - 0.5f;
            _currentStage = HasAscendedVerticalChase
                ? RemanenciaFemaleRefugeStage.Room201Upper
                : RemanenciaFemaleRefugeStage.SupplyStorageDen;
            _pendingStage = _currentStage;
            _calmTimer = 0f;
            _concealedDuration = 0f;
            _recoveryToggle = false;
            EvasionTransitionsCount = 0;

            EnterState(RemanenciaFemaleBehaviorState.DenObserving);
            return true;
        }

        public void Deactivate()
        {
            _initialized = false;
            _currentState = RemanenciaFemaleBehaviorState.Inactive;
            _motor?.Stop(RemanenciaCreatureLocomotionState.IdleRest);
        }

        public void StepBehavior(float dt)
        {
            if (!_initialized || _sensor == null || _motor == null || _anchors == null) return;
            if (dt < 0f) dt = 0f;

            _stateTimer += dt;
            bool hasThreat = _sensor.CanSeePlayer || _sensor.IsPlayerNear || _sensor.IsIlluminated;
            if (hasThreat) _calmTimer = 0f;
            else _calmTimer += dt;

            switch (_currentState)
            {
                case RemanenciaFemaleBehaviorState.DenObserving:
                {
                    if (!IsCarryTransactionActive &&
                        !IsScavengingOwningLocomotion &&
                        _sensor.CanSeePlayer &&
                        _sensor.ResolvedObserverTarget != null)
                    {
                        RotateSnoutTowardPoint(_sensor.ResolvedObserverTarget.position, dt);
                    }

                    if (HasQualifyingDenThreat)
                    {
                        BeginEvasionFromCurrentStage();
                    }
                    break;
                }

                case RemanenciaFemaleBehaviorState.FleeingToRefuge:
                    if (IsCarryTransactionActive) return;
                    if (!_motor.IsMoving)
                    {
                        _currentStage = _pendingStage;
                        EnterState(RemanenciaFemaleBehaviorState.Concealed);
                    }
                    break;

                case RemanenciaFemaleBehaviorState.AscendingChase:
                    if (IsCarryTransactionActive) return;
                    if (_motor.IsClimbing || transform.position.y >= _anchors.FemaleChaseTopPosition.y - 0.3f)
                    {
                        HasAscendedVerticalChase = transform.position.y >= _anchors.FemaleChaseTopPosition.y - 0.3f;
                    }
                    if (!_motor.IsMoving)
                    {
                        HasAscendedVerticalChase = true;
                        _currentStage = RemanenciaFemaleRefugeStage.Room201Upper;
                        EnterState(RemanenciaFemaleBehaviorState.Concealed);
                    }
                    break;

                case RemanenciaFemaleBehaviorState.Concealed:
                    _concealedDuration += dt;
                    if (!IsCarryTransactionActive && _sensor.CanSeePlayer && _sensor.ResolvedObserverTarget != null)
                    {
                        RotateSnoutTowardPoint(_sensor.ResolvedObserverTarget.position, dt);
                    }

                    if (IsCurrentHideoutThreatened())
                    {
                        if (_currentStage < RemanenciaFemaleRefugeStage.Room203Upper)
                        {
                            BeginEvasionFromCurrentStage();
                        }
                        return;
                    }

                    // Remain concealed while any threat persists or carry transaction is active
                    if (!IsCarryTransactionActive &&
                        !hasThreat &&
                        _sensor.TimeSinceLastSeen >= safeRecoverySeconds &&
                        _stateTimer >= minConcealHoldSeconds)
                    {
                        EnterState(RemanenciaFemaleBehaviorState.Recovery);
                    }
                    break;

                case RemanenciaFemaleBehaviorState.Recovery:
                case RemanenciaFemaleBehaviorState.CautiousMove:
                    if (hasThreat)
                    {
                        if (_currentStage < RemanenciaFemaleRefugeStage.Room203Upper && IsCurrentHideoutThreatened())
                        {
                            BeginEvasionFromCurrentStage();
                        }
                        else if (!IsCarryTransactionActive || IsCurrentHideoutThreatened())
                        {
                            // Threat while in deepest Room203 upper refuge -> preempt transaction & re-conceal cleanly
                            PreemptCarryTransactionIfActive();
                            MoveWithinCurrentUpperSanctuary(_anchors.FemaleHideoutRoom203.position);
                            EnterState(RemanenciaFemaleBehaviorState.Concealed);
                        }
                        return;
                    }

                    if (!IsCarryTransactionActive && !_motor.IsMoving && _stateTimer >= 1.5f)
                    {
                        // Upper-floor only cautious observation (never climbs downward to Linen)
                        _recoveryToggle = !_recoveryToggle;
                        Vector3 nextSafeSpot = GetCurrentSafePatrolSpot(_recoveryToggle);
                        _motor.MoveTo(nextSafeSpot, RemanenciaCreatureGait.Creep);
                        _currentState = RemanenciaFemaleBehaviorState.CautiousMove;
                        _stateTimer = 0f;
                    }
                    break;
            }
        }

        private bool IsCurrentHideoutThreatened()
        {
            Transform observer = _sensor.ResolvedObserverTarget;
            bool sameElevationBand = observer == null || Mathf.Abs(observer.position.y - transform.position.y) < 1.85f;
            float dist = _sensor.DistanceToPlayer;

            if (_sensor.IsIlluminated && dist <= denFleeDistance) return true;
            if (_sensor.CanSeePlayer && dist <= hideoutSightBreachDistance) return true;
            if (_sensor.IsPlayerNear && sameElevationBand && dist <= hideoutProximityBreachDistance) return true;
            return false;
        }

        private void PreemptCarryTransactionIfActive()
        {
            if (IsCarryTransactionActive)
            {
                _carryBehavior.CancelActiveTransaction();
            }
        }

        private void BeginEvasionFromCurrentStage()
        {
            _scavengingBehavior?.AbortByThreat();
            PreemptCarryTransactionIfActive();

            if (_sensor.IsPlayerNear || _sensor.IsIlluminated)
            {
                _motor.TriggerStartle(1.15f);
            }

            switch (_currentStage)
            {
                case RemanenciaFemaleRefugeStage.SupplyStorageDen:
                    EvasionTransitionsCount++;
                    _pendingStage = RemanenciaFemaleRefugeStage.LinenHideout;
                    _currentState = RemanenciaFemaleBehaviorState.FleeingToRefuge;
                    _stateTimer = 0f;
                    _motor.FollowWaypoints(new List<RemanenciaCreatureWaypoint>
                    {
                        RemanenciaCreatureWaypoint.Ground(_anchors.FemalePassageF1.position, RemanenciaCreatureGait.Run),
                        RemanenciaCreatureWaypoint.Ground(_anchors.FemaleHideoutLinen.position, RemanenciaCreatureGait.Run),
                    }, RemanenciaCreatureLocomotionState.IdleAlert);
                    break;

                case RemanenciaFemaleRefugeStage.LinenHideout:
                    EvasionTransitionsCount++;
                    _pendingStage = RemanenciaFemaleRefugeStage.Room201Upper;
                    _currentState = RemanenciaFemaleBehaviorState.AscendingChase;
                    _stateTimer = 0f;
                    _motor.FollowWaypoints(new List<RemanenciaCreatureWaypoint>
                    {
                        RemanenciaCreatureWaypoint.Ground(_anchors.FemaleChaseBottomPosition, RemanenciaCreatureGait.Run),
                        RemanenciaCreatureWaypoint.Climb(_anchors.FemaleChaseTopPosition, _anchors.FemaleChaseWallFacingDirection),
                        RemanenciaCreatureWaypoint.Ground(_anchors.FemaleHideoutRoom201.position, RemanenciaCreatureGait.Run),
                    }, RemanenciaCreatureLocomotionState.IdleAlert);
                    break;

                case RemanenciaFemaleRefugeStage.Room201Upper:
                    EvasionTransitionsCount++;
                    _pendingStage = RemanenciaFemaleRefugeStage.Room203Upper;
                    _currentState = RemanenciaFemaleBehaviorState.FleeingToRefuge;
                    _stateTimer = 0f;
                    _motor.FollowWaypoints(new List<RemanenciaCreatureWaypoint>
                    {
                        RemanenciaCreatureWaypoint.Ground(_anchors.FemalePassageF2.position, RemanenciaCreatureGait.Run),
                        RemanenciaCreatureWaypoint.Ground(_anchors.FemalePassageF3.position, RemanenciaCreatureGait.Run),
                        RemanenciaCreatureWaypoint.Ground(_anchors.FemaleHideoutRoom203.position, RemanenciaCreatureGait.Run),
                    }, RemanenciaCreatureLocomotionState.IdleRest);
                    break;
            }
        }

        private void MoveWithinCurrentUpperSanctuary(Vector3 upperTarget)
        {
            if (upperTarget.y < _anchors.FemaleChaseTopPosition.y - 0.5f) return;
            _motor.MoveTo(upperTarget, RemanenciaCreatureGait.Run);
        }

        private Vector3 GetCurrentSafePatrolSpot(bool toggle)
        {
            switch (_currentStage)
            {
                case RemanenciaFemaleRefugeStage.Room203Upper:
                    return toggle ? _anchors.FemalePassageF3.position : _anchors.FemaleHideoutRoom203.position;
                case RemanenciaFemaleRefugeStage.Room201Upper:
                    return toggle ? _anchors.FemaleChaseTopPosition : _anchors.FemaleHideoutRoom201.position;
                case RemanenciaFemaleRefugeStage.LinenHideout:
                    return _anchors.FemaleHideoutLinen.position;
                default:
                    return _anchors.FemaleDenSupplyStorage.position;
            }
        }

        private void EnterState(RemanenciaFemaleBehaviorState nextState)
        {
            _currentState = nextState;
            _stateTimer = 0f;

            switch (nextState)
            {
                case RemanenciaFemaleBehaviorState.DenObserving:
                    _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                    break;

                case RemanenciaFemaleBehaviorState.Concealed:
                    _concealedDuration = 0f;
                    _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                    break;

                case RemanenciaFemaleBehaviorState.Recovery:
                    _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                    break;
            }
        }

        private void RotateSnoutTowardPoint(Vector3 worldPoint, float dt)
        {
            Vector3 dirXZ = new Vector3(worldPoint.x - transform.position.x, 0f, worldPoint.z - transform.position.z);
            if (dirXZ.sqrMagnitude < 1e-5f) return;
            Quaternion targetRot = Quaternion.LookRotation(-dirXZ.normalized, Vector3.up);
            float turnSpeed = _motor != null && _motor.Profile != null ? _motor.Profile.rotationSpeedDeg : 400f;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, Mathf.Max(60f, turnSpeed) * dt);
        }
    }
}
