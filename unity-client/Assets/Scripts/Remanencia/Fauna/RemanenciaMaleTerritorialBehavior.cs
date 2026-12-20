using System;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum RemanenciaMaleBehaviorState
    {
        Inactive = 0,
        DenResting = 1,
        Patrol = 2,
        Alert = 3,
        CautiousRetreat = 4,
        Investigate = 5,
        TerritorialConfront = 6,
        Disengage = 7,
        ReturnToDen = 8,
        ReturnToDenFailed = 9,
        StashGuardIdle = 10,
        StashDefenseAlert = 11,
        StashDefenseConfront = 12,
        StashDefenseDisengage = 13,
    }

    /// <summary>
    /// Deterministic state-machine behavior for the Male Remanencia creature:
    ///   - Safe inactive state until Initialize() is called.
    ///   - Initial narrative phase (IsTerritorialModeEnabled == false by default):
    ///     cautious near its den, alerts when noticing player, startles and withdraws on close approach
    ///     or illumination, never attacks or confronts.
    ///   - Territorial mode (SetTerritorialMode(true)):
    ///     patrols territory (Unfinished Bay / Service Spine / Maintenance Workshop), investigates
    ///     last-known position, confronts intruder within strict territory bounds while stopping at a
    ///     safe standoff distance (never overlapping/damaging), and disengages when intruder leaves.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RemanenciaCreatureLocomotionMotor))]
    [RequireComponent(typeof(RemanenciaCreaturePerceptionSensor))]
    public sealed class RemanenciaMaleTerritorialBehavior : MonoBehaviour
    {
        [Header("Mode & State")]
        [SerializeField] private bool territorialModeEnabled = false;

        [Header("Cautious Phase Tuning")]
        [SerializeField, Min(0.2f)] private float denRestDuration = 0.8f;
        [SerializeField, Min(1.0f)] private float cautiousStartleDistance = 4.5f;

        [Header("Territorial & Confrontation Tuning")]
        [SerializeField, Min(0.1f)] private float alertHoldDuration = 0.45f;

        [Header("Localized Stash Defense (07.53B.2)")]
        [SerializeField] private bool localizedStashDefenseEnabled = false;
        [SerializeField] private Transform stashAnchor;
        [SerializeField, Min(0.5f)] private float stashIntrusionRadius = 2.4f;
        [SerializeField, Min(1.0f)] private float stashLeashRadius = 3.5f;
        [SerializeField, Min(0.25f)] private float stashSameFloorTolerance = 1.25f;
        [SerializeField, Min(0.75f)] private float stashConfrontStandoff = 1.85f;
        [SerializeField, Min(0.1f)] private float stashAlertDuration = 0.65f;
        [SerializeField, Min(0.2f)] private float stashDisengageDelay = 1.5f;
        [SerializeField, Min(0.1f)] private float stashBlockedRetryCooldown = 0.9f;

        private float _stashConfrontRetryTimer;
        private float _stashGuardReturnRetryTimer;
        private Vector3 _lastBlockedStashTarget;
        private bool _hasBlockedStashTarget;

        public bool IsLocalizedStashDefenseEnabled => localizedStashDefenseEnabled && stashAnchor != null;
        public Transform StashAnchor => stashAnchor;
        public float StashIntrusionRadius => stashIntrusionRadius;
        public float StashLeashRadius => stashLeashRadius;
        public RemanenciaLocomotionOutcome LastLocalizedRetreatOutcome { get; private set; } = RemanenciaLocomotionOutcome.None;
        public bool LastLocalizedRetreatReachedDen { get; private set; }

        public void ConfigureLocalizedStashDefense(Transform anchor, bool enable = true)
        {
            _stashConfrontRetryTimer = 0f;
            _stashGuardReturnRetryTimer = 0f;
            _hasBlockedStashTarget = false;
            LastLocalizedRetreatOutcome = RemanenciaLocomotionOutcome.None;
            LastLocalizedRetreatReachedDen = false;

            if (enable && anchor == null)
            {
                localizedStashDefenseEnabled = false;
                stashAnchor = null;
                Debug.LogWarning("[07.53B.2] Stash anchor missing; localized stash defense disabled (cautious behavior preserved).");
                return;
            }
            stashAnchor = anchor;
            localizedStashDefenseEnabled = enable && anchor != null;
            if (localizedStashDefenseEnabled && _initialized && !territorialModeEnabled)
            {
                _currentState = RemanenciaMaleBehaviorState.StashGuardIdle;
                _stateTimer = 0f;
            }
        }

        public bool IsPlayerIntrudingStash()
        {
            if (!IsLocalizedStashDefenseEnabled || _sensor == null) return false;
            bool perceived = _sensor.CanSeePlayer || _sensor.IsPlayerNear || _sensor.IsIlluminated;
            if (!perceived) return false;

            Transform playerRef = _sensor.ResolvedObserverRoot != null
                ? _sensor.ResolvedObserverRoot
                : _sensor.ResolvedObserverTarget;
            if (playerRef == null) return false;

            Vector3 p = playerRef.position;
            Vector3 s = stashAnchor.position;
            if (Mathf.Abs(p.y - s.y) > stashSameFloorTolerance) return false;
            return DistanceXZ(p, s) <= stashIntrusionRadius;
        }

        public bool IsInsideStashLeash(Vector3 worldPos)
        {
            if (stashAnchor == null) return false;
            return DistanceXZ(worldPos, stashAnchor.position) <= stashLeashRadius;
        }
        [SerializeField, Min(0.3f)] private float investigateDuration = 1.1f;
        [SerializeField, Min(1.2f)] private float confrontMinStopDistance = 1.85f;
        [SerializeField, Min(0.5f)] private float confrontMaxDuration = 3.5f;
        [SerializeField, Min(0.1f)] private float disengageHoldDuration = 0.35f;
        [SerializeField, Min(0.3f)] private float safeRecoverySeconds = 1.1f;
        [SerializeField, Min(0.25f)] private float territoryPaddingMeters = 1.25f;

        [Header("Den Arrival & Return Integrity")]
        [SerializeField, Min(0.10f)] private float denArrivalTolerance = 0.45f;
        [SerializeField, Min(1.0f)] private float returnToDenTimeoutSeconds = 30.0f;

        [Header("Patrol Cadence & Waypoint Dwell")]
        [SerializeField, Min(0f)] private float waypointDwellDuration = 1.6f;
        [SerializeField, Min(0f)] private float denPatrolDwellDuration = 2.4f;

        private RemanenciaCreatureLocomotionMotor _motor;
        private RemanenciaCreaturePerceptionSensor _sensor;
        private RemanenciaCreatureHabitatAnchors _anchors;

        private RemanenciaMaleBehaviorState _currentState = RemanenciaMaleBehaviorState.Inactive;
        private Bounds _territoryBounds;
        private int _patrolIndex;
        private float _stateTimer;
        private float _calmTimer;
        private bool _retreatStartleFired;
        private bool _returnFailureLogged;
        private RemanenciaFaunaRouteGraph _routeGraph;
        private bool _isDwellingAtPatrolWaypoint;
        private float _patrolDwellRemaining;
        private bool _activePatrolTargetIsDen;
        private float _patrolBlockRetryTimer;
        private int _consecutiveBlockedPatrolAttempts;
        private Vector3 _lastBlockedConfrontTarget;
        private bool _hasBlockedConfrontTarget;
        private float _confrontBlockedRetryTimer;
        private Vector3 _activeConfrontDestination;
        private Vector3 _activeConfrontObserverAnchor;
        private bool _hasActiveConfrontDestination;
        private bool _initialized;

        public RemanenciaMaleBehaviorState CurrentState => _currentState;
        public bool IsInitialized => _initialized;
        public bool IsTerritorialModeEnabled => territorialModeEnabled;
        public Bounds TerritoryBounds => _territoryBounds;
        public float ConfrontMinStopDistance => confrontMinStopDistance;
        public float DenArrivalTolerance
        {
            get => denArrivalTolerance;
            set => denArrivalTolerance = Mathf.Max(0.10f, value);
        }
        public float ReturnToDenTimeoutSeconds
        {
            get => returnToDenTimeoutSeconds;
            set => returnToDenTimeoutSeconds = Mathf.Max(1.0f, value);
        }
        public float WaypointDwellDuration
        {
            get => waypointDwellDuration;
            set => waypointDwellDuration = Mathf.Max(0f, value);
        }
        public float DenPatrolDwellDuration
        {
            get => denPatrolDwellDuration;
            set => denPatrolDwellDuration = Mathf.Max(0f, value);
        }
        public bool IsDwellingAtPatrolWaypoint =>
            _currentState == RemanenciaMaleBehaviorState.Patrol && _isDwellingAtPatrolWaypoint;
        public float PatrolDwellRemaining =>
            IsDwellingAtPatrolWaypoint ? _patrolDwellRemaining : 0f;
        public RemanenciaFaunaRouteGraph RouteGraph => _routeGraph;
        public int StartleCount { get; private set; }
        public int ConfrontCount { get; private set; }

        public void ConfigureRouteGraph(RemanenciaFaunaRouteGraph routeGraph)
        {
            _routeGraph = routeGraph;
        }

        private void Awake()
        {
            _motor = GetComponent<RemanenciaCreatureLocomotionMotor>();
            _sensor = GetComponent<RemanenciaCreaturePerceptionSensor>();
        }

        private void Update()
        {
            if (!_initialized || _currentState == RemanenciaMaleBehaviorState.Inactive) return;
            StepBehavior(Time.deltaTime);
        }

        /// <summary>
        /// Explicitly activates the male state machine using resolved habitat anchors.
        /// Leaves the creature inactive if anchors are invalid.
        /// </summary>
        public bool Initialize(
            RemanenciaCreatureHabitatAnchors anchors,
            RemanenciaCreaturePerceptionSensor sensorOverride = null)
        {
            if (_motor == null) _motor = GetComponent<RemanenciaCreatureLocomotionMotor>();
            if (_sensor == null) _sensor = sensorOverride != null
                ? sensorOverride
                : GetComponent<RemanenciaCreaturePerceptionSensor>();
            else if (sensorOverride != null) _sensor = sensorOverride;

            if (anchors == null || !anchors.IsMaleComplete)
            {
                Debug.LogWarning($"[{nameof(RemanenciaMaleTerritorialBehavior)}] Cannot initialize without complete Male habitat anchors.", this);
                Deactivate();
                return false;
            }

            _anchors = anchors;
            _territoryBounds = anchors.ComputeMaleTerritoryBounds(territoryPaddingMeters, 2.5f);
            _initialized = true;
            _patrolIndex = 0;
            _calmTimer = 0f;
            _retreatStartleFired = false;
            _returnFailureLogged = false;
            ClearPatrolDwellState();
            _activePatrolTargetIsDen = false;
            _patrolBlockRetryTimer = 0f;
            _consecutiveBlockedPatrolAttempts = 0;
            _hasBlockedConfrontTarget = false;
            _confrontBlockedRetryTimer = 0f;
            _hasActiveConfrontDestination = false;
            _stashConfrontRetryTimer = 0f;
            _stashGuardReturnRetryTimer = 0f;
            _hasBlockedStashTarget = false;
            LastLocalizedRetreatOutcome = RemanenciaLocomotionOutcome.None;
            LastLocalizedRetreatReachedDen = false;
            StartleCount = 0;
            ConfrontCount = 0;

            EnterState(RemanenciaMaleBehaviorState.DenResting);
            return true;
        }

        public void Deactivate()
        {
            _initialized = false;
            _currentState = RemanenciaMaleBehaviorState.Inactive;
            ClearPatrolDwellState();
            _activePatrolTargetIsDen = false;
            _patrolBlockRetryTimer = 0f;
            _consecutiveBlockedPatrolAttempts = 0;
            _hasBlockedConfrontTarget = false;
            _confrontBlockedRetryTimer = 0f;
            _hasActiveConfrontDestination = false;
            _motor?.Stop(RemanenciaCreatureLocomotionState.IdleRest);
        }

        /// <summary>
        /// Toggles between cautious initial narrative phase (false, default) and territorial phase (true).
        /// </summary>
        public void SetTerritorialMode(bool enabled)
        {
            territorialModeEnabled = enabled;
            if (!enabled && _initialized &&
                (_currentState == RemanenciaMaleBehaviorState.TerritorialConfront ||
                 _currentState == RemanenciaMaleBehaviorState.Investigate))
            {
                EnterState(RemanenciaMaleBehaviorState.Disengage);
            }
        }

        public bool IsAtDen()
        {
            if (_anchors == null || _anchors.MaleDenUnfinishedBay == null) return false;
            Vector3 denPos = _anchors.MaleDenUnfinishedBay.position;
            Vector3 pos = transform.position;
            float distXZ = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(denPos.x, denPos.z));
            return distXZ <= denArrivalTolerance;
        }

        public bool IsPositionInsideTerritory(Vector3 worldPos)
        {
            if (!_initialized) return false;
            return worldPos.x >= _territoryBounds.min.x && worldPos.x <= _territoryBounds.max.x &&
                   worldPos.z >= _territoryBounds.min.z && worldPos.z <= _territoryBounds.max.z &&
                   worldPos.y >= _territoryBounds.min.y && worldPos.y <= _territoryBounds.max.y;
        }

        public Vector3 ClampToTerritory(Vector3 worldPos)
        {
            if (!_initialized) return worldPos;
            float baseY = _anchors != null && _anchors.MaleDenUnfinishedBay != null
                ? _anchors.MaleDenUnfinishedBay.position.y
                : transform.position.y;
            return new Vector3(
                Mathf.Clamp(worldPos.x, _territoryBounds.min.x, _territoryBounds.max.x),
                baseY,
                Mathf.Clamp(worldPos.z, _territoryBounds.min.z, _territoryBounds.max.z));
        }

        public void StepBehavior(float dt)
        {
            if (!_initialized || _sensor == null || _motor == null || _anchors == null) return;
            if (dt < 0f) dt = 0f;

            _stateTimer += dt;

            if (IsLocalizedStashDefenseEnabled && !territorialModeEnabled)
            {
                if (_currentState == RemanenciaMaleBehaviorState.CautiousRetreat)
                {
                    if (IsPlayerIntrudingStash())
                    {
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                        _currentState = RemanenciaMaleBehaviorState.StashDefenseAlert;
                        _stateTimer = 0f;
                        return;
                    }
                    bool hasThreat = _sensor.CanSeePlayer || _sensor.IsPlayerNear || _sensor.IsIlluminated;
                    if (!_motor.IsMoving)
                    {
                        RemanenciaLocomotionOutcome outcome = _motor.MovementOutcome;
                        if (outcome != RemanenciaLocomotionOutcome.None &&
                            outcome != RemanenciaLocomotionOutcome.Moving)
                        {
                            LastLocalizedRetreatOutcome = outcome;
                        }

                        bool arrivedAtDen =
                            (outcome == RemanenciaLocomotionOutcome.ReachedDestination ||
                             LastLocalizedRetreatOutcome == RemanenciaLocomotionOutcome.ReachedDestination) &&
                            _anchors.MaleDenUnfinishedBay != null &&
                            DistanceXZ(transform.position, _anchors.MaleDenUnfinishedBay.position) <= denArrivalTolerance;

                        bool blockedFallback =
                            outcome == RemanenciaLocomotionOutcome.BlockedStatic ||
                            outcome == RemanenciaLocomotionOutcome.BlockedDynamicTimeout ||
                            LastLocalizedRetreatOutcome == RemanenciaLocomotionOutcome.BlockedStatic ||
                            LastLocalizedRetreatOutcome == RemanenciaLocomotionOutcome.BlockedDynamicTimeout;

                        if (!hasThreat && _stateTimer >= stashDisengageDelay &&
                            (arrivedAtDen || blockedFallback || _anchors.MaleDenUnfinishedBay == null))
                        {
                            LastLocalizedRetreatReachedDen = arrivedAtDen;
                            _retreatStartleFired = false;
                            _stashGuardReturnRetryTimer = blockedFallback ? stashBlockedRetryCooldown : 0f;
                            _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                            _currentState = RemanenciaMaleBehaviorState.StashGuardIdle;
                            _stateTimer = 0f;
                        }
                    }
                    return;
                }
                StepLocalizedStashDefense(dt);
                return;
            }

            bool hasActiveThreat = _sensor.CanSeePlayer || _sensor.IsPlayerNear || _sensor.IsIlluminated;
            if (hasActiveThreat) _calmTimer = 0f;
            else _calmTimer += dt;

            Vector3? threatPos = ResolveThreatPosition();
            bool threatInTerritory = threatPos.HasValue && IsPositionInsideTerritory(threatPos.Value);

            switch (_currentState)
            {
                case RemanenciaMaleBehaviorState.DenResting:
                    if (hasActiveThreat)
                    {
                        EnterState(RemanenciaMaleBehaviorState.Alert);
                        return;
                    }
                    if (_stateTimer >= denRestDuration)
                    {
                        EnterState(RemanenciaMaleBehaviorState.Patrol);
                    }
                    break;

                case RemanenciaMaleBehaviorState.Patrol:
                    if (hasActiveThreat)
                    {
                        ClearPatrolDwellState();
                        EnterState(RemanenciaMaleBehaviorState.Alert);
                        return;
                    }
                    if (_isDwellingAtPatrolWaypoint)
                    {
                        _patrolDwellRemaining -= dt;
                        if (_patrolDwellRemaining <= 0f)
                        {
                            ClearPatrolDwellState();
                            AdvancePatrolWaypoint();
                        }
                        return;
                    }
                    if (_patrolBlockRetryTimer > 0f)
                    {
                        _patrolBlockRetryTimer -= dt;
                        if (_patrolBlockRetryTimer <= 0f)
                        {
                            AdvancePatrolWaypoint();
                        }
                        return;
                    }
                    if (!_motor.IsMoving)
                    {
                        if (_motor.HasReachedDestination)
                        {
                            _consecutiveBlockedPatrolAttempts = 0;
                            float dwellDuration = _activePatrolTargetIsDen
                                ? denPatrolDwellDuration
                                : waypointDwellDuration;
                            if (dwellDuration > 0f)
                            {
                                _isDwellingAtPatrolWaypoint = true;
                                _patrolDwellRemaining = dwellDuration;
                                _motor.Stop(_activePatrolTargetIsDen
                                    ? RemanenciaCreatureLocomotionState.IdleRest
                                    : RemanenciaCreatureLocomotionState.IdleAlert);
                            }
                            else
                            {
                                AdvancePatrolWaypoint();
                            }
                        }
                        else if (_motor.IsBlocked)
                        {
                            // Never treat a blocked movement as patrol arrival or trigger dwell.
                            string blockerName = _motor.LastBlockingCollider != null
                                ? _motor.LastBlockingCollider.name
                                : "unknown";
                            Debug.LogWarning($"[{nameof(RemanenciaMaleTerritorialBehavior)}] Patrol movement blocked ({_motor.MovementOutcome}) by '{blockerName}'; skipping arrival dwell.", this);
                            _consecutiveBlockedPatrolAttempts++;
                            if (_consecutiveBlockedPatrolAttempts >= 4)
                            {
                                _consecutiveBlockedPatrolAttempts = 0;
                                _patrolBlockRetryTimer = 1.0f;
                            }
                            else
                            {
                                AdvancePatrolWaypoint();
                            }
                        }
                        else
                        {
                            AdvancePatrolWaypoint();
                        }
                    }
                    break;

                case RemanenciaMaleBehaviorState.Alert:
                    if (threatPos.HasValue)
                    {
                        RotateSnoutTowardPoint(threatPos.Value, dt);
                    }

                    if (!territorialModeEnabled)
                    {
                        bool shouldWithdraw = _sensor.IsIlluminated ||
                                              _sensor.IsPlayerNear ||
                                              (_sensor.CanSeePlayer && _sensor.DistanceToPlayer <= cautiousStartleDistance);
                        if (shouldWithdraw)
                        {
                            TriggerStartleOnce();
                            EnterState(RemanenciaMaleBehaviorState.CautiousRetreat);
                            return;
                        }
                        if (!hasActiveThreat && _calmTimer >= safeRecoverySeconds)
                        {
                            EnterState(RemanenciaMaleBehaviorState.Patrol);
                        }
                        return;
                    }

                    // Territorial phase reactions
                    if (hasActiveThreat && threatInTerritory)
                    {
                        if (_stateTimer >= alertHoldDuration)
                        {
                            EnterState(RemanenciaMaleBehaviorState.TerritorialConfront);
                        }
                    }
                    else if (!hasActiveThreat && _sensor.HasLastKnownPlayerPosition && IsPositionInsideTerritory(_sensor.LastKnownPlayerPosition))
                    {
                        if (_stateTimer >= alertHoldDuration)
                        {
                            EnterState(RemanenciaMaleBehaviorState.Investigate);
                        }
                    }
                    else if (!threatInTerritory || (!hasActiveThreat && _calmTimer >= safeRecoverySeconds))
                    {
                        EnterState(RemanenciaMaleBehaviorState.Disengage);
                    }
                    break;

                case RemanenciaMaleBehaviorState.CautiousRetreat:
                    // Confirm physical arrival at the den before evaluating threat recovery or timeout
                    if (!_motor.IsMoving)
                    {
                        if (_motor.IsBlocked && !IsAtDen())
                        {
                            string blockerName = _motor.LastBlockingCollider != null
                                ? _motor.LastBlockingCollider.name
                                : "unknown";
                            FailReturnToDen($"CautiousRetreat blocked ({_motor.MovementOutcome}) by '{blockerName}' outside MaleDen_UnfinishedBay.");
                            return;
                        }

                        if (IsAtDen() && (_motor.HasReachedDestination || !_motor.IsBlocked))
                        {
                            if (territorialModeEnabled && hasActiveThreat && threatInTerritory)
                            {
                                EnterState(RemanenciaMaleBehaviorState.Alert);
                                return;
                            }
                            if (!hasActiveThreat && _calmTimer >= safeRecoverySeconds)
                            {
                                _retreatStartleFired = false;
                                EnterState(RemanenciaMaleBehaviorState.DenResting);
                            }
                            return;
                        }

                        FailReturnToDen("CautiousRetreat motor stopped outside MaleDen_UnfinishedBay.");
                        return;
                    }

                    if (_stateTimer >= returnToDenTimeoutSeconds)
                    {
                        FailReturnToDen($"CautiousRetreat timed out after {returnToDenTimeoutSeconds:F2}s before reaching MaleDen_UnfinishedBay.");
                    }
                    break;

                case RemanenciaMaleBehaviorState.Investigate:
                    if (!territorialModeEnabled)
                    {
                        EnterState(RemanenciaMaleBehaviorState.Disengage);
                        return;
                    }
                    if (hasActiveThreat && threatInTerritory)
                    {
                        EnterState(RemanenciaMaleBehaviorState.TerritorialConfront);
                        return;
                    }
                    if (!threatInTerritory && threatPos.HasValue)
                    {
                        EnterState(RemanenciaMaleBehaviorState.Disengage);
                        return;
                    }
                    if (!_motor.IsMoving && (_motor.IsBlocked || _stateTimer >= investigateDuration))
                    {
                        EnterState(RemanenciaMaleBehaviorState.Disengage);
                    }
                    break;

                case RemanenciaMaleBehaviorState.TerritorialConfront:
                    if (!territorialModeEnabled || !threatPos.HasValue || !IsPositionInsideTerritory(threatPos.Value))
                    {
                        EnterState(RemanenciaMaleBehaviorState.Disengage);
                        return;
                    }

                    if (!hasActiveThreat)
                    {
                        // Preserve active confrontation transit across momentary obstacle occlusion and
                        // detour-heading FOV blind spots inside territory (e.g. rounding MidColumn along
                        // Unfin_WestLane -> Unfin_NorthClear, where LOS occlusion + 55 deg half-FOV spans
                        // ~1.87s before the east turn restores sight) before falling back to Investigate/Disengage.
                        float transitOcclusionGrace = Mathf.Clamp(safeRecoverySeconds + 0.65f, 0.75f, 2.25f);
                        if (_motor.IsMoving &&
                            _motor.MovementRequestId > 0 &&
                            _hasActiveConfrontDestination &&
                            _calmTimer < transitOcclusionGrace &&
                            _sensor.HasLastKnownPlayerPosition &&
                            IsPositionInsideTerritory(_sensor.LastKnownPlayerPosition))
                        {
                            StepConfrontation(_sensor.LastKnownPlayerPosition, dt);
                            return;
                        }

                        if (_calmTimer >= safeRecoverySeconds || _stateTimer >= confrontMaxDuration)
                        {
                            EnterState(RemanenciaMaleBehaviorState.Disengage);
                        }
                        else if (_sensor.HasLastKnownPlayerPosition && IsPositionInsideTerritory(_sensor.LastKnownPlayerPosition))
                        {
                            EnterState(RemanenciaMaleBehaviorState.Investigate);
                        }
                        return;
                    }

                    StepConfrontation(threatPos.Value, dt);
                    break;

                case RemanenciaMaleBehaviorState.Disengage:
                    if (territorialModeEnabled && hasActiveThreat && threatInTerritory && _stateTimer >= disengageHoldDuration)
                    {
                        EnterState(RemanenciaMaleBehaviorState.TerritorialConfront);
                        return;
                    }
                    if (_stateTimer >= disengageHoldDuration)
                    {
                        EnterState(RemanenciaMaleBehaviorState.ReturnToDen);
                    }
                    break;

                case RemanenciaMaleBehaviorState.ReturnToDen:
                    if (hasActiveThreat && (!territorialModeEnabled || threatInTerritory))
                    {
                        EnterState(RemanenciaMaleBehaviorState.Alert);
                        return;
                    }
                    if (!_motor.IsMoving)
                    {
                        if (_motor.IsBlocked && !IsAtDen())
                        {
                            string blockerName = _motor.LastBlockingCollider != null
                                ? _motor.LastBlockingCollider.name
                                : "unknown";
                            FailReturnToDen($"ReturnToDen blocked ({_motor.MovementOutcome}) by '{blockerName}' outside MaleDen_UnfinishedBay.");
                            return;
                        }

                        if (IsAtDen() && (_motor.HasReachedDestination || !_motor.IsBlocked))
                        {
                            EnterState(RemanenciaMaleBehaviorState.Patrol);
                        }
                        else
                        {
                            FailReturnToDen("ReturnToDen motor stopped outside MaleDen_UnfinishedBay.");
                        }
                        return;
                    }
                    if (_stateTimer >= returnToDenTimeoutSeconds)
                    {
                        FailReturnToDen($"ReturnToDen timed out after {returnToDenTimeoutSeconds:F2}s before reaching MaleDen_UnfinishedBay.");
                    }
                    break;

                case RemanenciaMaleBehaviorState.ReturnToDenFailed:
                    // Stable terminal failure state; cleared only by explicit Initialize() or Deactivate()
                    break;
            }
        }

        private void EnterState(RemanenciaMaleBehaviorState nextState)
        {
            _currentState = nextState;
            _stateTimer = 0f;
            ClearPatrolDwellState();
            _hasActiveConfrontDestination = false;

            switch (nextState)
            {
                case RemanenciaMaleBehaviorState.DenResting:
                    _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                    break;

                case RemanenciaMaleBehaviorState.Patrol:
                    _retreatStartleFired = false;
                    AdvancePatrolWaypoint();
                    break;

                case RemanenciaMaleBehaviorState.Alert:
                    _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                    break;

                case RemanenciaMaleBehaviorState.CautiousRetreat:
                {
                    Vector3 denPos = ClampToTerritory(_anchors.MaleDenUnfinishedBay.position);
                    if (!TryCommandGroundRoute(denPos, RemanenciaCreatureGait.Run, RemanenciaCreatureLocomotionState.IdleRest, out string routeErr))
                    {
                        FailReturnToDen($"CautiousRetreat route unavailable: {routeErr}");
                    }
                    break;
                }

                case RemanenciaMaleBehaviorState.Investigate:
                {
                    Vector3 invTarget = ClampToTerritory(_sensor.HasLastKnownPlayerPosition
                        ? _sensor.LastKnownPlayerPosition
                        : _anchors.MaleTerritoryUnfinishedBay.position);
                    if (!TryCommandGroundRoute(invTarget, RemanenciaCreatureGait.Creep, RemanenciaCreatureLocomotionState.IdleAlert, out string invErr))
                    {
                        Debug.LogWarning($"[{nameof(RemanenciaMaleTerritorialBehavior)}] Investigate route unavailable: {invErr}", this);
                    }
                    break;
                }

                case RemanenciaMaleBehaviorState.TerritorialConfront:
                    ConfrontCount++;
                    _hasBlockedConfrontTarget = false;
                    _confrontBlockedRetryTimer = 0f;
                    _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                    break;

                case RemanenciaMaleBehaviorState.Disengage:
                    _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                    break;

                case RemanenciaMaleBehaviorState.ReturnToDen:
                {
                    Vector3 homeTarget = ClampToTerritory(_anchors.MaleDenUnfinishedBay.position);
                    if (!TryCommandGroundRoute(homeTarget, RemanenciaCreatureGait.Walk, RemanenciaCreatureLocomotionState.IdleRest, out string routeErr))
                    {
                        FailReturnToDen($"ReturnToDen route unavailable: {routeErr}");
                    }
                    break;
                }

                case RemanenciaMaleBehaviorState.ReturnToDenFailed:
                    if (_motor.IsMoving || !_motor.IsBlocked)
                    {
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                    }
                    break;
            }
        }

        private void FailReturnToDen(string reason)
        {
            if (_currentState == RemanenciaMaleBehaviorState.ReturnToDenFailed) return;
            EnterState(RemanenciaMaleBehaviorState.ReturnToDenFailed);
            if (!_returnFailureLogged)
            {
                _returnFailureLogged = true;
                Debug.LogWarning($"[{nameof(RemanenciaMaleTerritorialBehavior)}] {reason}", this);
            }
        }

        private void StepConfrontation(Vector3 playerPos, float dt)
        {
            if (_confrontBlockedRetryTimer > 0f)
            {
                _confrontBlockedRetryTimer = Mathf.Max(0f, _confrontBlockedRetryTimer - dt);
            }

            Vector3 creatureXZ = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 playerXZ = new Vector3(playerPos.x, 0f, playerPos.z);
            Vector3 toPlayerXZ = playerXZ - creatureXZ;
            float distXZ = toPlayerXZ.magnitude;

            float minSafeStandoff = confrontMinStopDistance - 0.15f;
            float maxSafeStandoff = confrontMinStopDistance + 0.65f;

            if (distXZ <= confrontMinStopDistance + 0.12f)
            {
                if (_motor.IsMoving)
                {
                    _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                }
                _hasActiveConfrontDestination = false;
                RotateSnoutTowardPoint(playerPos, dt);
                return;
            }

            // Preserve the current physically validated standoff destination while the intruder has not moved
            // significantly and the destination remains in the safe standoff band.
            if (_hasActiveConfrontDestination)
            {
                float observerDrift = DistanceXZ(_activeConfrontObserverAnchor, playerPos);
                float destToPlayer = DistanceXZ(_activeConfrontDestination, playerPos);
                bool destInSafeBand = destToPlayer >= minSafeStandoff && destToPlayer <= maxSafeStandoff;

                if (observerDrift <= 0.35f && destInSafeBand)
                {
                    if (_motor.IsMoving && !_motor.IsBlocked)
                    {
                        return;
                    }

                    if (!_motor.IsMoving && !_motor.IsBlocked &&
                        DistanceXZ(transform.position, _activeConfrontDestination) <= 0.25f)
                    {
                        RotateSnoutTowardPoint(playerPos, dt);
                        return;
                    }
                }
            }

            // Respect blocked-route retry cooldown when the intruder has not shifted enough to unlock new paths.
            if (_hasBlockedConfrontTarget &&
                _confrontBlockedRetryTimer > 0f &&
                DistanceXZ(_lastBlockedConfrontTarget, playerPos) <= 0.35f)
            {
                RotateSnoutTowardPoint(playerPos, dt);
                return;
            }

            // Evaluate all viable standoff candidates (territory anchor + radial annulus around intruder)
            // using PhysX-validated ground routes and deterministically choose the lowest-cost valid route.
            Vector3 dirXZ = toPlayerXZ / distXZ;
            float[] candidateAngles = { 0f, 35f, -35f, 70f, -70f, 105f, -105f, 140f, -140f, 180f };

            bool foundCandidate = false;
            bool bestAlreadyThere = false;
            bool bestHasPlan = false;
            float bestCost = float.PositiveInfinity;
            Vector3 bestCandidatePos = Vector3.zero;
            RemanenciaRoutePlanResult bestPlan = default;

            if (_anchors != null && _anchors.MaleTerritoryUnfinishedBay != null)
            {
                Vector3 terrCand = ClampToTerritory(_anchors.MaleTerritoryUnfinishedBay.position);
                EvaluateConfrontationCandidate(
                    terrCand,
                    playerPos,
                    minSafeStandoff,
                    maxSafeStandoff,
                    ref foundCandidate,
                    ref bestAlreadyThere,
                    ref bestHasPlan,
                    ref bestCost,
                    ref bestCandidatePos,
                    ref bestPlan);
            }

            for (int a = 0; a < candidateAngles.Length; a++)
            {
                Vector3 candDir = Quaternion.AngleAxis(candidateAngles[a], Vector3.up) * dirXZ;
                Vector3 rawCand = playerXZ - candDir * confrontMinStopDistance;
                rawCand.y = transform.position.y;
                Vector3 candClamped = ClampToTerritory(rawCand);
                EvaluateConfrontationCandidate(
                    candClamped,
                    playerPos,
                    minSafeStandoff,
                    maxSafeStandoff,
                    ref foundCandidate,
                    ref bestAlreadyThere,
                    ref bestHasPlan,
                    ref bestCost,
                    ref bestCandidatePos,
                    ref bestPlan);
            }

            if (foundCandidate)
            {
                _hasBlockedConfrontTarget = false;
                _confrontBlockedRetryTimer = 0f;
                _activeConfrontDestination = bestCandidatePos;
                _activeConfrontObserverAnchor = playerPos;
                _hasActiveConfrontDestination = true;

                if (bestAlreadyThere)
                {
                    if (_motor.IsMoving)
                    {
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                    }
                    RotateSnoutTowardPoint(playerPos, dt);
                    return;
                }

                if (bestHasPlan)
                {
                    _motor.FollowWaypoints(bestPlan.Waypoints, RemanenciaCreatureLocomotionState.IdleAlert);
                }
                else
                {
                    _motor.MoveTo(bestCandidatePos, RemanenciaCreatureGait.Run);
                }
                return;
            }

            _hasActiveConfrontDestination = false;
            _lastBlockedConfrontTarget = playerPos;
            _hasBlockedConfrontTarget = true;
            _confrontBlockedRetryTimer = 0.50f;
            if (_motor.IsMoving)
            {
                _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
            }
            RotateSnoutTowardPoint(playerPos, dt);
        }

        private void EvaluateConfrontationCandidate(
            Vector3 candidateWorldPos,
            Vector3 playerPos,
            float minSafeStandoff,
            float maxSafeStandoff,
            ref bool foundCandidate,
            ref bool bestAlreadyThere,
            ref bool bestHasPlan,
            ref float bestCost,
            ref Vector3 bestCandidatePos,
            ref RemanenciaRoutePlanResult bestPlan)
        {
            if (!IsPositionInsideTerritory(candidateWorldPos))
            {
                return;
            }

            float distToPlayer = DistanceXZ(candidateWorldPos, playerPos);
            if (distToPlayer < minSafeStandoff || distToPlayer > maxSafeStandoff)
            {
                return;
            }

            if (DistanceXZ(transform.position, candidateWorldPos) <= 0.25f)
            {
                if (_motor.HasBlockingOverlapAtPose(transform.position, _motor.CurrentSnoutDirXZ, out _, out _))
                {
                    return;
                }

                if (!foundCandidate || 0f < bestCost - 1e-5f)
                {
                    foundCandidate = true;
                    bestAlreadyThere = true;
                    bestHasPlan = false;
                    bestCost = 0f;
                    bestCandidatePos = candidateWorldPos;
                    bestPlan = default;
                }
                return;
            }

            if (_routeGraph != null)
            {
                if (!RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                        _routeGraph,
                        transform.position,
                        candidateWorldPos,
                        RemanenciaCreatureGait.Run,
                        out RemanenciaRoutePlanResult plan,
                        requireCarryCompatible: false,
                        collisionValidator: _motor))
                {
                    return;
                }

                if (!foundCandidate || plan.TotalCost < bestCost - 1e-5f)
                {
                    foundCandidate = true;
                    bestAlreadyThere = false;
                    bestHasPlan = true;
                    bestCost = plan.TotalCost;
                    bestCandidatePos = candidateWorldPos;
                    bestPlan = plan;
                }
                return;
            }

            if (!_motor.ValidateGroundSegment(
                    transform.position,
                    candidateWorldPos,
                    _motor.CurrentSnoutDirXZ,
                    0f,
                    includeCargoSphere: false,
                    ignoreDynamicBlockers: true,
                    out _))
            {
                return;
            }

            float directCost = DistanceXZ(transform.position, candidateWorldPos);
            if (!foundCandidate || directCost < bestCost - 1e-5f)
            {
                foundCandidate = true;
                bestAlreadyThere = false;
                bestHasPlan = false;
                bestCost = directCost;
                bestCandidatePos = candidateWorldPos;
                bestPlan = default;
            }
        }

        private void AdvancePatrolWaypoint()
        {
            Transform[] route =
            {
                _anchors.MaleTerritoryUnfinishedBay,
                _anchors.MalePatrolServiceSpine,
                _anchors.MalePatrolMaintenanceWorkshop,
                _anchors.MaleDenUnfinishedBay,
            };

            Transform targetAnchor = route[_patrolIndex % route.Length];
            _patrolIndex = (_patrolIndex + 1) % route.Length;
            _activePatrolTargetIsDen = targetAnchor == _anchors.MaleDenUnfinishedBay;
            ClearPatrolDwellState();
            RemanenciaCreatureGait gait = territorialModeEnabled
                ? RemanenciaCreatureGait.Walk
                : RemanenciaCreatureGait.Creep;

            Vector3 clampedDest = ClampToTerritory(targetAnchor.position);
            if (!TryCommandGroundRoute(clampedDest, gait, _activePatrolTargetIsDen
                ? RemanenciaCreatureLocomotionState.IdleRest
                : RemanenciaCreatureLocomotionState.IdleAlert, out string err))
            {
                Debug.LogWarning($"[{nameof(RemanenciaMaleTerritorialBehavior)}] Patrol route to '{targetAnchor.name}' unavailable: {err}", this);
                _patrolBlockRetryTimer = 1.0f;
            }
        }

        private bool TryCommandGroundRoute(
            Vector3 targetWorldPos,
            RemanenciaCreatureGait gait,
            RemanenciaCreatureLocomotionState finalIdle,
            out string failureReason)
        {
            failureReason = string.Empty;
            if (_routeGraph != null)
            {
                if (!RemanenciaFaunaRoutePlanner.TryBuildGroundRoute(
                        _routeGraph,
                        transform.position,
                        targetWorldPos,
                        gait,
                        out RemanenciaRoutePlanResult plan,
                        requireCarryCompatible: false,
                        collisionValidator: _motor))
                {
                    failureReason = plan.DiagnosticMessage;
                    if (_motor.IsMoving || !_motor.IsBlocked)
                    {
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                    }
                    return false;
                }

                _motor.FollowWaypoints(plan.Waypoints, finalIdle);
                return true;
            }

            _motor.MoveTo(targetWorldPos, gait);
            return true;
        }

        private void ClearPatrolDwellState()
        {
            _isDwellingAtPatrolWaypoint = false;
            _patrolDwellRemaining = 0f;
        }

        private Vector3? ResolveThreatPosition()
        {
            if ((_sensor.CanSeePlayer || _sensor.IsPlayerNear) && _sensor.ResolvedObserverTarget != null)
            {
                return _sensor.ResolvedObserverTarget.position;
            }
            if (_sensor.HasLastKnownPlayerPosition)
            {
                return _sensor.LastKnownPlayerPosition;
            }
            return null;
        }

        private void TriggerStartleOnce()
        {
            if (_retreatStartleFired) return;
            _retreatStartleFired = true;
            if (_motor.TriggerStartle(1.1f))
            {
                StartleCount++;
            }
        }

        private static float DistanceXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        private void IssueLocalizedWalk(Vector3 targetWorldPos, RemanenciaCreatureLocomotionState finalIdle)
        {
            var waypoint = RemanenciaCreatureWaypoint.Ground(targetWorldPos, RemanenciaCreatureGait.Walk, 0f);
            _motor.FollowWaypoints(new[] { waypoint }, finalIdle);
        }

        private void StepLocalizedStashDefense(float dt)
        {
            bool intruding = IsPlayerIntrudingStash();
            Transform playerRef = _sensor.ResolvedObserverRoot != null
                ? _sensor.ResolvedObserverRoot
                : _sensor.ResolvedObserverTarget;
            Vector3 anchorPos = stashAnchor.position;

            switch (_currentState)
            {
                case RemanenciaMaleBehaviorState.StashGuardIdle:
                    if (_stashGuardReturnRetryTimer > 0f)
                    {
                        _stashGuardReturnRetryTimer = Mathf.Max(0f, _stashGuardReturnRetryTimer - dt);
                    }
                    if (intruding)
                    {
                        _hasBlockedStashTarget = false;
                        _stashConfrontRetryTimer = 0f;
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                        _currentState = RemanenciaMaleBehaviorState.StashDefenseAlert;
                        _stateTimer = 0f;
                        return;
                    }
                    // 07.53B.2: Preserve original CautiousRetreat when player is OUTSIDE the stash intrusion
                    // radius (> 2.4m) while keeping localized stash defense enabled and territorialModeEnabled false.
                    bool hasOuterThreat = _sensor.CanSeePlayer || _sensor.IsPlayerNear || _sensor.IsIlluminated;
                    if (hasOuterThreat && playerRef != null)
                    {
                        float distToCreature = DistanceXZ(transform.position, playerRef.position);
                        if (_sensor.IsIlluminated || _sensor.IsPlayerNear || distToCreature <= cautiousStartleDistance)
                        {
                            LastLocalizedRetreatOutcome = RemanenciaLocomotionOutcome.None;
                            LastLocalizedRetreatReachedDen = false;
                            TriggerStartleOnce();
                            _currentState = RemanenciaMaleBehaviorState.CautiousRetreat;
                            _stateTimer = 0f;
                            if (_anchors.MaleDenUnfinishedBay != null && IsInsideStashLeash(_anchors.MaleDenUnfinishedBay.position))
                            {
                                IssueLocalizedWalk(_anchors.MaleDenUnfinishedBay.position, RemanenciaCreatureLocomotionState.IdleRest);
                            }
                            return;
                        }
                    }
                    // Stay near den/stash; do NOT run the broad 4-anchor patrol.
                    if (!_motor.IsMoving && _anchors.MaleDenUnfinishedBay != null)
                    {
                        Vector3 denPos = _anchors.MaleDenUnfinishedBay.position;
                        if (DistanceXZ(transform.position, denPos) > 0.65f && IsInsideStashLeash(denPos))
                        {
                            bool returnBlocked = _motor.MovementOutcome == RemanenciaLocomotionOutcome.BlockedStatic ||
                                                 _motor.MovementOutcome == RemanenciaLocomotionOutcome.BlockedDynamicTimeout;
                            if (returnBlocked && _stashGuardReturnRetryTimer > 0f)
                            {
                                return;
                            }
                            if (returnBlocked)
                            {
                                _stashGuardReturnRetryTimer = stashBlockedRetryCooldown;
                            }
                            IssueLocalizedWalk(denPos, RemanenciaCreatureLocomotionState.IdleRest);
                        }
                    }
                    break;

                case RemanenciaMaleBehaviorState.StashDefenseAlert:
                    if (!intruding)
                    {
                        _currentState = RemanenciaMaleBehaviorState.StashDefenseDisengage;
                        _stateTimer = 0f;
                        return;
                    }
                    if (playerRef != null)
                    {
                        RotateSnoutTowardPoint(playerRef.position, dt);
                    }
                    if (_stateTimer >= stashAlertDuration)
                    {
                        _currentState = RemanenciaMaleBehaviorState.StashDefenseConfront;
                        _stateTimer = 0f;
                    }
                    break;

                case RemanenciaMaleBehaviorState.StashDefenseConfront:
                    if (!intruding)
                    {
                        _hasBlockedStashTarget = false;
                        _stashConfrontRetryTimer = 0f;
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                        _currentState = RemanenciaMaleBehaviorState.StashDefenseDisengage;
                        _stateTimer = 0f;
                        return;
                    }
                    if (_stashConfrontRetryTimer > 0f)
                    {
                        _stashConfrontRetryTimer = Mathf.Max(0f, _stashConfrontRetryTimer - dt);
                    }
                    if (playerRef != null)
                    {
                        RotateSnoutTowardPoint(playerRef.position, dt);
                        Vector3 toCreature = transform.position - playerRef.position;
                        toCreature.y = 0f;
                        float dist = toCreature.magnitude;
                        if (dist > stashConfrontStandoff + 0.25f)
                        {
                            Vector3 dir = toCreature.sqrMagnitude > 1e-4f ? toCreature.normalized : Vector3.forward;
                            Vector3 standoffPos = playerRef.position + dir * stashConfrontStandoff;
                            standoffPos.y = anchorPos.y;
                            if (IsInsideStashLeash(standoffPos) && !_motor.IsMoving)
                            {
                                bool isBlocked = _motor.MovementOutcome == RemanenciaLocomotionOutcome.BlockedStatic ||
                                                 _motor.MovementOutcome == RemanenciaLocomotionOutcome.BlockedDynamicTimeout;
                                if (isBlocked && (!_hasBlockedStashTarget || DistanceXZ(standoffPos, _lastBlockedStashTarget) <= 0.5f))
                                {
                                    if (!_hasBlockedStashTarget)
                                    {
                                        _hasBlockedStashTarget = true;
                                        _lastBlockedStashTarget = standoffPos;
                                        _stashConfrontRetryTimer = stashBlockedRetryCooldown;
                                    }
                                    if (_stashConfrontRetryTimer > 0f)
                                    {
                                        // Preserve blocked diagnostics and avoid per-frame MoveTo() spam.
                                        return;
                                    }
                                    _stashConfrontRetryTimer = stashBlockedRetryCooldown;
                                }
                                else if (_hasBlockedStashTarget && DistanceXZ(standoffPos, _lastBlockedStashTarget) > 0.5f)
                                {
                                    _hasBlockedStashTarget = false;
                                    _stashConfrontRetryTimer = 0f;
                                }
                                IssueLocalizedWalk(standoffPos, RemanenciaCreatureLocomotionState.IdleAlert);
                            }
                        }
                        else if (_motor.IsMoving)
                        {
                            _hasBlockedStashTarget = false;
                            _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                        }
                    }
                    break;

                case RemanenciaMaleBehaviorState.StashDefenseDisengage:
                    if (intruding)
                    {
                        _currentState = RemanenciaMaleBehaviorState.StashDefenseAlert;
                        _stateTimer = 0f;
                        return;
                    }
                    if (_stateTimer >= stashDisengageDelay)
                    {
                        _currentState = RemanenciaMaleBehaviorState.StashGuardIdle;
                        _stateTimer = 0f;
                    }
                    break;

                default:
                    _currentState = RemanenciaMaleBehaviorState.StashGuardIdle;
                    _stateTimer = 0f;
                    break;
            }
        }

        private void RotateSnoutTowardPoint(Vector3 worldPoint, float dt)
        {
            Vector3 dirXZ = new Vector3(worldPoint.x - transform.position.x, 0f, worldPoint.z - transform.position.z);
            if (dirXZ.sqrMagnitude < 1e-5f) return;
            Quaternion targetRot = Quaternion.LookRotation(-dirXZ.normalized, Vector3.up);
            float turnSpeed = _motor != null && _motor.Profile != null ? _motor.Profile.rotationSpeedDeg : 360f;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, Mathf.Max(60f, turnSpeed) * dt);
        }
    }
}
