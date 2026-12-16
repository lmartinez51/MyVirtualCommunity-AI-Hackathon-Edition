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
            Vector3 creatureXZ = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 playerXZ = new Vector3(playerPos.x, 0f, playerPos.z);
            Vector3 toPlayerXZ = playerXZ - creatureXZ;
            float distXZ = toPlayerXZ.magnitude;

            if (distXZ <= confrontMinStopDistance + 0.12f)
            {
                if (_motor.IsMoving)
                {
                    _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                }
                RotateSnoutTowardPoint(playerPos, dt);
                return;
            }

            // Candidate 1: MaleTerritory_UnfinishedBay anchor if within safe standoff band of playerPos
            if (_anchors != null && _anchors.MaleTerritoryUnfinishedBay != null)
            {
                Vector3 terrPos = ClampToTerritory(_anchors.MaleTerritoryUnfinishedBay.position);
                float dTerr = Vector2.Distance(new Vector2(terrPos.x, terrPos.z), new Vector2(playerPos.x, playerPos.z));
                if (dTerr >= confrontMinStopDistance - 0.15f && dTerr <= confrontMinStopDistance + 0.65f)
                {
                    if (TryCommandGroundRoute(terrPos, RemanenciaCreatureGait.Run, RemanenciaCreatureLocomotionState.IdleAlert, out _))
                    {
                        _hasBlockedConfrontTarget = false;
                        return;
                    }
                }
            }

            // Candidate 2+: Radial standoff annulus around playerPos
            Vector3 dirXZ = toPlayerXZ / distXZ;
            float[] candidateAngles = { 0f, 35f, -35f, 70f, -70f, 105f, -105f, 140f, -140f, 180f };
            Vector3 clampedTarget = ClampToTerritory(playerXZ - dirXZ * confrontMinStopDistance);
            for (int a = 0; a < candidateAngles.Length; a++)
            {
                Vector3 candDir = Quaternion.AngleAxis(candidateAngles[a], Vector3.up) * dirXZ;
                Vector3 rawCand = playerXZ - candDir * confrontMinStopDistance;
                rawCand.y = transform.position.y;
                Vector3 candClamped = ClampToTerritory(rawCand);
                if (Vector2.Distance(new Vector2(candClamped.x, candClamped.z), new Vector2(playerPos.x, playerPos.z)) < confrontMinStopDistance - 0.15f)
                {
                    continue;
                }
                if ((new Vector3(candClamped.x - creatureXZ.x, 0f, candClamped.z - creatureXZ.z)).magnitude <= 0.25f)
                {
                    if (_motor.IsMoving) _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                    RotateSnoutTowardPoint(playerPos, dt);
                    return;
                }
                if (!_motor.IsMoving || Vector3.Distance(_motor.CurrentDestination, candClamped) > 0.30f)
                {
                    if (TryCommandGroundRoute(candClamped, RemanenciaCreatureGait.Run, RemanenciaCreatureLocomotionState.IdleAlert, out _))
                    {
                        _hasBlockedConfrontTarget = false;
                        return;
                    }
                }
                else
                {
                    return;
                }
            }

            _lastBlockedConfrontTarget = clampedTarget;
            _hasBlockedConfrontTarget = true;
            _confrontBlockedRetryTimer = 0.50f;
            RotateSnoutTowardPoint(playerPos, dt);
            return;

            if (_confrontBlockedRetryTimer > 0f)
            {
                _confrontBlockedRetryTimer -= dt;
            }

            if ((new Vector3(clampedTarget.x - creatureXZ.x, 0f, clampedTarget.z - creatureXZ.z)).magnitude > 0.25f)
            {
                if (_motor.IsBlocked)
                {
                    if (!_hasBlockedConfrontTarget || Vector3.Distance(_lastBlockedConfrontTarget, clampedTarget) > 0.30f)
                    {
                        _lastBlockedConfrontTarget = clampedTarget;
                        _hasBlockedConfrontTarget = true;
                        _confrontBlockedRetryTimer = 0.50f;
                    }

                    if (_confrontBlockedRetryTimer > 0f)
                    {
                        RotateSnoutTowardPoint(playerPos, dt);
                        return;
                    }
                }

                if (!_motor.IsMoving || Vector3.Distance(_motor.CurrentDestination, clampedTarget) > 0.30f)
                {
                    _hasBlockedConfrontTarget = false;
                    if (!TryCommandGroundRoute(clampedTarget, RemanenciaCreatureGait.Run, RemanenciaCreatureLocomotionState.IdleAlert, out _))
                    {
                        _lastBlockedConfrontTarget = clampedTarget;
                        _hasBlockedConfrontTarget = true;
                        _confrontBlockedRetryTimer = 0.50f;
                        RotateSnoutTowardPoint(playerPos, dt);
                    }
                }
            }
            else
            {
                if (_motor.IsMoving)
                {
                    _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                }
                RotateSnoutTowardPoint(playerPos, dt);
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
                        out RemanenciaRoutePlanResult plan))
                {
                    failureReason = plan.DiagnosticMessage;
                    _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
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
