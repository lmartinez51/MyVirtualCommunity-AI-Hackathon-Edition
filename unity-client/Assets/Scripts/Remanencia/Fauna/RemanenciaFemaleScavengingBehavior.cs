using System.Collections.Generic;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum RemanenciaFemaleScavengingState
    {
        Inactive = 0,
        WaitingAtDen = 1,
        ApproachingRemnant = 2,
        StartingPickup = 3,
        PickupInProgress = 4,
        ReturningToDen = 5,
        CarryingAtDen = 6,
        AbortedByThreat = 7,
        TargetUnavailable = 8,
        ReturnTimedOut = 9,
        ApproachingCache = 10,
        DropInProgress = 11,
        StashedAtDen = 12,
        DepositTimedOut = 13,
        MovingToForagingPoint = 14,
        SearchingAtForagingPoint = 15,
        ReturningFromForagingSweep = 16,
        ForagingReturnTimedOut = 17,
    }

    /// <summary>
    /// Isolated BehaviorLab autonomous scavenging coordinator for the Female Remanencia creature.
    /// Evaluates eligibility at the Supply Storage den, approaches an assigned skeletal-remnant target,
    /// delegates physical acquisition to RemanenciaFemaleRemnantCarryBehavior, and returns to den
    /// while yielding immediately to RemanenciaFemaleEvasiveBehavior on any qualifying threat.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RemanenciaCreatureLocomotionMotor))]
    [RequireComponent(typeof(RemanenciaFemaleEvasiveBehavior))]
    [RequireComponent(typeof(RemanenciaFemaleRemnantCarryBehavior))]
    public sealed class RemanenciaFemaleScavengingBehavior : MonoBehaviour
    {
        [Header("Scavenging Tuning")]
        [SerializeField] private bool autonomousScavengingEnabled = false;
        [SerializeField, Min(0.05f)] private float decisionDelaySeconds = 0.65f;
        [SerializeField, Min(0.15f)] private float approachStandoffDistance = 0.40f;
        [SerializeField, Min(0.10f)] private float denArrivalTolerance = 0.30f;
        [SerializeField, Min(1.0f)] private float approachTimeoutSeconds = 18.0f;
        [SerializeField, Min(1.0f)] private float pickupTimeoutSeconds = 5.0f;
        [SerializeField, Min(1.0f)] private float returnTimeoutSeconds = 22.0f;

        [Header("Deposit & Cache Tuning")]
        [SerializeField, Min(0.15f)] private float cacheApproachStandoffDistance = 0.38f;
        [SerializeField, Min(0.15f)] private float cacheDepositTolerance = 0.70f;
        [SerializeField, Min(0.2f)] private float cacheApproachTimeoutSeconds = 12.0f;
        [SerializeField, Min(0.1f)] private float depositTimeoutSeconds = 5.0f;

        [Header("Local Target Discovery")]
        [SerializeField, Min(0.5f)] private float discoveryRadius = 4.5f;
        [SerializeField, Min(0.1f)] private float discoveryMaxVerticalOffset = 1.25f;
        [SerializeField, Min(0.05f)] private float discoveryRetryIntervalSeconds = 0.50f;
        [SerializeField] private LayerMask discoveryLayerMask = ~0;

        [Header("Foraging Search Sweep")]
        [SerializeField, Min(0.1f)] private float foragingSweepRetryIntervalSeconds = 2.0f;
        [SerializeField, Min(0.05f)] private float foragingPointPauseSeconds = 0.20f;
        [SerializeField, Min(1.0f)] private float maxForagingSweepDurationSeconds = 30.0f;

        private const int DiscoveryBufferCapacity = 64;
        private const float CandidateDistanceTieEpsilon = 0.01f;

        private RemanenciaCreatureLocomotionMotor _motor;
        private RemanenciaFemaleEvasiveBehavior _evasiveBehavior;
        private RemanenciaFemaleRemnantCarryBehavior _carryBehavior;
        private RemanenciaFemaleNarrativeCarryController _narrativeCarryController;
        private RemanenciaCreatureHabitatAnchors _anchors;
        private RemanenciaFaunaRouteGraph _routeGraph;
        private Transform _approachIgnoredTarget;
        private GameObject _targetRemnant;
        private RemanenciaScavengingTarget _selectedTargetMarker;
        private Transform _cachePoint;
        private GameObject _depositedRemnantCandidate;
        private int _dropBaselineDetachCount;

        private readonly Collider[] _discoveryColliderBuffer = new Collider[DiscoveryBufferCapacity];
        private readonly HashSet<int> _seenTargetIds = new HashSet<int>();
        private readonly List<Transform> _foragingPoints = new List<Transform>();

        private RemanenciaFemaleScavengingState _currentState = RemanenciaFemaleScavengingState.Inactive;
        private float _stateTimer;
        private float _discoveryRetryTimer;
        private float _foragingSweepElapsed;
        private int _currentForagingPointIndex = -1;
        private bool _hasCompletedDecisionDelay;
        private bool _useExplicitTarget;
        private bool _initialized;

        public RemanenciaFemaleScavengingState CurrentState => _currentState;
        public bool IsInitialized => _initialized;
        public bool IsAutonomousEnabled => autonomousScavengingEnabled;
        public bool HasCompletedCycle { get; private set; }
        public GameObject TargetRemnant => _targetRemnant;
        public RemanenciaScavengingTarget SelectedTargetMarker => _selectedTargetMarker;
        public Transform CachePoint => _cachePoint;
        public int DiscoverySearchCount { get; private set; }
        public int ForagingSweepCount { get; private set; }
        public RemanenciaFaunaRouteGraph RouteGraph => _routeGraph;
        public int ForagingPointsVisitedCount { get; private set; }

        public void ConfigureRouteGraph(RemanenciaFaunaRouteGraph routeGraph)
        {
            _routeGraph = routeGraph;
        }

        private void OnDisable()
        {
            ClearApproachCollisionIgnore();
        }
        public int CurrentForagingPointIndex => _currentForagingPointIndex;
        public Transform CurrentForagingPoint =>
            _currentForagingPointIndex >= 0 && _currentForagingPointIndex < _foragingPoints.Count
                ? _foragingPoints[_currentForagingPointIndex]
                : null;
        public IReadOnlyList<Transform> ForagingPoints => _foragingPoints;

        public float DecisionDelaySeconds
        {
            get => decisionDelaySeconds;
            set => decisionDelaySeconds = Mathf.Max(0.05f, value);
        }

        public float PickupTimeoutSeconds
        {
            get => pickupTimeoutSeconds;
            set => pickupTimeoutSeconds = Mathf.Max(0.1f, value);
        }

        public float ReturnTimeoutSeconds
        {
            get => returnTimeoutSeconds;
            set => returnTimeoutSeconds = Mathf.Max(0.1f, value);
        }

        public float CacheDepositTolerance
        {
            get => cacheDepositTolerance;
            set => cacheDepositTolerance = Mathf.Max(0.15f, value);
        }

        public float CacheApproachTimeoutSeconds
        {
            get => cacheApproachTimeoutSeconds;
            set => cacheApproachTimeoutSeconds = Mathf.Max(0.2f, value);
        }

        public float DepositTimeoutSeconds
        {
            get => depositTimeoutSeconds;
            set => depositTimeoutSeconds = Mathf.Max(0.1f, value);
        }

        public float DiscoveryRadius
        {
            get => discoveryRadius;
            set => discoveryRadius = Mathf.Max(0.5f, value);
        }

        public float DiscoveryMaxVerticalOffset
        {
            get => discoveryMaxVerticalOffset;
            set => discoveryMaxVerticalOffset = Mathf.Max(0.1f, value);
        }

        public float DiscoveryRetryIntervalSeconds
        {
            get => discoveryRetryIntervalSeconds;
            set => discoveryRetryIntervalSeconds = Mathf.Max(0.05f, value);
        }

        public float ForagingSweepRetryIntervalSeconds
        {
            get => foragingSweepRetryIntervalSeconds;
            set => foragingSweepRetryIntervalSeconds = Mathf.Max(0.1f, value);
        }

        public float ForagingPointPauseSeconds
        {
            get => foragingPointPauseSeconds;
            set => foragingPointPauseSeconds = Mathf.Max(0.05f, value);
        }

        public float MaxForagingSweepDurationSeconds
        {
            get => maxForagingSweepDurationSeconds;
            set => maxForagingSweepDurationSeconds = Mathf.Max(1.0f, value);
        }

        public bool IsOwningLocomotion =>
            _currentState == RemanenciaFemaleScavengingState.ApproachingRemnant ||
            _currentState == RemanenciaFemaleScavengingState.ReturningToDen ||
            _currentState == RemanenciaFemaleScavengingState.ApproachingCache ||
            _currentState == RemanenciaFemaleScavengingState.MovingToForagingPoint ||
            _currentState == RemanenciaFemaleScavengingState.ReturningFromForagingSweep;

        private void Awake()
        {
            ResolveDependencies();
        }

        private bool _isCoordinated;

        public bool IsCoordinated => _isCoordinated;

        public void SetCoordinatedMode(bool coordinated)
        {
            _isCoordinated = coordinated;
        }

        private void Update()
        {
            if (_isCoordinated) return;
            if (!_initialized || _currentState == RemanenciaFemaleScavengingState.Inactive) return;
            StepScavenging(Time.deltaTime);
        }

        /// <summary>
        /// Initializes autonomous scavenging using bounded local target discovery (no pre-assigned target).
        /// </summary>
        public bool Initialize(
            RemanenciaCreatureHabitatAnchors anchors,
            Transform cachePoint,
            bool enableAutonomous = false,
            IReadOnlyList<Transform> foragingPoints = null)
        {
            return InitializeInternal(anchors, explicitTarget: null, useExplicitTarget: false, enableAutonomous, cachePoint, foragingPoints);
        }

        /// <summary>
        /// Initializes scavenging with an explicit target reference for targeted unit tests.
        /// </summary>
        public bool Initialize(
            RemanenciaCreatureHabitatAnchors anchors,
            GameObject targetRemnant,
            bool enableAutonomous = false,
            Transform cachePoint = null)
        {
            return InitializeInternal(anchors, targetRemnant, useExplicitTarget: true, enableAutonomous, cachePoint, foragingPoints: null);
        }

        private bool InitializeInternal(
            RemanenciaCreatureHabitatAnchors anchors,
            GameObject explicitTarget,
            bool useExplicitTarget,
            bool enableAutonomous,
            Transform cachePoint,
            IReadOnlyList<Transform> foragingPoints)
        {
            ResolveDependencies();

            if (anchors == null || !anchors.IsFemaleComplete || _motor == null || _evasiveBehavior == null || _carryBehavior == null)
            {
                ResetScavengingState();
                return false;
            }

            _anchors = anchors;
            _useExplicitTarget = useExplicitTarget;
            _targetRemnant = explicitTarget;
            _selectedTargetMarker = explicitTarget != null ? explicitTarget.GetComponent<RemanenciaScavengingTarget>() : null;
            _cachePoint = cachePoint;
            SetForagingPoints(foragingPoints);
            _depositedRemnantCandidate = null;
            _dropBaselineDetachCount = 0;
            _discoveryRetryTimer = 0f;
            _foragingSweepElapsed = 0f;
            _currentForagingPointIndex = -1;
            _hasCompletedDecisionDelay = false;
            DiscoverySearchCount = 0;
            ForagingSweepCount = 0;
            ForagingPointsVisitedCount = 0;
            autonomousScavengingEnabled = enableAutonomous;
            HasCompletedCycle = false;
            _initialized = true;
            EnterState(RemanenciaFemaleScavengingState.WaitingAtDen);
            return true;
        }

        public void SetForagingPoints(IReadOnlyList<Transform> foragingPoints)
        {
            _foragingPoints.Clear();
            if (foragingPoints == null) return;
            for (int i = 0; i < foragingPoints.Count; i++)
            {
                if (foragingPoints[i] != null)
                {
                    _foragingPoints.Add(foragingPoints[i]);
                }
            }
        }

        public void SetCachePoint(Transform cachePoint)
        {
            _cachePoint = cachePoint;
        }

        /// <summary>
        /// Enables or disables autonomous scavenging.
        /// Disabling while waiting prevents starting a new cycle and resets any pending decision delay.
        /// Disabling does not interrupt an already-started physical pickup, abandon a committed remnant,
        /// or halt an in-progress return; an active cycle may finish returning safely, and no new
        /// autonomous cycle begins while disabled. ResetScenario() restores all state unconditionally.
        /// </summary>
        public void SetAutonomousEnabled(bool enabled)
        {
            autonomousScavengingEnabled = enabled;
            if (!enabled && _currentState == RemanenciaFemaleScavengingState.WaitingAtDen)
            {
                _stateTimer = 0f;
                _hasCompletedDecisionDelay = false;
                _discoveryRetryTimer = 0f;
                return;
            }
            if (_initialized && enabled && _currentState == RemanenciaFemaleScavengingState.TargetUnavailable && IsTargetValid())
            {
                EnterState(RemanenciaFemaleScavengingState.WaitingAtDen);
            }
        }

        public void SetTargetRemnant(GameObject targetRemnant)
        {
            _useExplicitTarget = true;
            _targetRemnant = targetRemnant;
            _selectedTargetMarker = targetRemnant != null ? targetRemnant.GetComponent<RemanenciaScavengingTarget>() : null;
            if (_initialized && _currentState == RemanenciaFemaleScavengingState.TargetUnavailable && IsTargetValid())
            {
                EnterState(RemanenciaFemaleScavengingState.WaitingAtDen);
            }
        }

        public void AbortByThreat()
        {
            if (!_initialized) return;
            if (_currentState != RemanenciaFemaleScavengingState.Inactive &&
                _currentState != RemanenciaFemaleScavengingState.AbortedByThreat &&
                _currentState != RemanenciaFemaleScavengingState.CarryingAtDen &&
                _currentState != RemanenciaFemaleScavengingState.StashedAtDen &&
                _currentState != RemanenciaFemaleScavengingState.ReturnTimedOut &&
                _currentState != RemanenciaFemaleScavengingState.DepositTimedOut &&
                _currentState != RemanenciaFemaleScavengingState.ForagingReturnTimedOut)
            {
                if (_evasiveBehavior != null &&
                    _evasiveBehavior.CurrentState == RemanenciaFemaleBehaviorState.DenObserving &&
                    IsOwningLocomotion)
                {
                    _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                }
                ClearApproachCollisionIgnore();
                _currentForagingPointIndex = -1;
                _foragingSweepElapsed = 0f;
                EnterState(RemanenciaFemaleScavengingState.AbortedByThreat);
            }
        }

        public void ResetScavengingState()
        {
            ClearApproachCollisionIgnore();
            _initialized = false;
            HasCompletedCycle = false;
            _stateTimer = 0f;
            _discoveryRetryTimer = 0f;
            _foragingSweepElapsed = 0f;
            _currentForagingPointIndex = -1;
            _hasCompletedDecisionDelay = false;
            _useExplicitTarget = false;
            _targetRemnant = null;
            _selectedTargetMarker = null;
            _cachePoint = null;
            _foragingPoints.Clear();
            _depositedRemnantCandidate = null;
            _dropBaselineDetachCount = 0;
            DiscoverySearchCount = 0;
            ForagingSweepCount = 0;
            ForagingPointsVisitedCount = 0;
            _currentState = RemanenciaFemaleScavengingState.Inactive;
        }

        public void StepScavenging(float dt)
        {
            if (!_initialized || _evasiveBehavior == null || _carryBehavior == null || _motor == null || _anchors == null)
            {
                return;
            }
            if (_narrativeCarryController == null)
            {
                _narrativeCarryController = GetComponent<RemanenciaFemaleNarrativeCarryController>();
            }
            // 07.53C / 07.53C.5: In standalone mode, narrative remains carrying has strict priority
            // over generic ecological scavenging. In coordinated mode, RemanenciaFemaleBehaviorCoordinator
            // governs when StepScavenging is ticked.
            if (!_isCoordinated && _narrativeCarryController != null && _narrativeCarryController.HasActiveOwnership)
            {
                return;
            }
            if (dt < 0f) dt = 0f;
            _stateTimer += dt;

            // Yield immediately to evasion if a threat is active or evasion left DenObserving
            if (_currentState != RemanenciaFemaleScavengingState.AbortedByThreat &&
                _currentState != RemanenciaFemaleScavengingState.CarryingAtDen &&
                _currentState != RemanenciaFemaleScavengingState.StashedAtDen &&
                _currentState != RemanenciaFemaleScavengingState.ReturnTimedOut &&
                _currentState != RemanenciaFemaleScavengingState.DepositTimedOut &&
                _currentState != RemanenciaFemaleScavengingState.ForagingReturnTimedOut &&
                (_evasiveBehavior.HasQualifyingDenThreat ||
                 _evasiveBehavior.CurrentState != RemanenciaFemaleBehaviorState.DenObserving ||
                 _evasiveBehavior.CurrentRefugeStage != RemanenciaFemaleRefugeStage.SupplyStorageDen))
            {
                AbortByThreat();
                return;
            }

            switch (_currentState)
            {
                case RemanenciaFemaleScavengingState.WaitingAtDen:
                {
                    if (!autonomousScavengingEnabled || HasCompletedCycle)
                    {
                        ResetPendingWaitingTimers();
                        return;
                    }
                    if (!IsAtSupplyStorageDen() ||
                        _motor.IsMoving ||
                        _carryBehavior.IsCarrying ||
                        _carryBehavior.IsPickingUp ||
                        _carryBehavior.IsDropping)
                    {
                        ResetPendingWaitingTimers();
                        return;
                    }

                    if (_useExplicitTarget)
                    {
                        if (!IsTargetValid())
                        {
                            ResetPendingWaitingTimers();
                            EnterState(RemanenciaFemaleScavengingState.TargetUnavailable);
                            return;
                        }
                        if (_stateTimer >= decisionDelaySeconds)
                        {
                            BeginApproach();
                        }
                        break;
                    }

                    if (!_hasCompletedDecisionDelay)
                    {
                        if (_stateTimer < decisionDelaySeconds)
                        {
                            return;
                        }
                        _hasCompletedDecisionDelay = true;
                        _discoveryRetryTimer = 0f;
                    }

                    if (_discoveryRetryTimer > 0f)
                    {
                        _discoveryRetryTimer -= dt;
                        if (_discoveryRetryTimer > 0f)
                        {
                            return;
                        }
                    }

                    if (TryDiscoverBestTarget(out RemanenciaScavengingTarget discovered))
                    {
                        _selectedTargetMarker = discovered;
                        _targetRemnant = discovered.gameObject;
                        BeginApproach();
                    }
                    else if (_foragingPoints.Count > 0)
                    {
                        BeginForagingSweep();
                    }
                    else
                    {
                        _discoveryRetryTimer = discoveryRetryIntervalSeconds;
                    }
                    break;
                }

                case RemanenciaFemaleScavengingState.MovingToForagingPoint:
                {
                    _foragingSweepElapsed += dt;
                    if (_foragingSweepElapsed >= maxForagingSweepDurationSeconds || CurrentForagingPoint == null)
                    {
                        BeginReturnFromForagingSweep();
                        return;
                    }
                    if (!_motor.IsMoving)
                    {
                        if (_motor.HasReachedDestination)
                        {
                            ForagingPointsVisitedCount++;
                            EnterState(RemanenciaFemaleScavengingState.SearchingAtForagingPoint);
                        }
                        else if (_motor.IsBlocked)
                        {
                            // Do not count blocked foraging points as visited; advance or return cleanly.
                            string blockerName = _motor.LastBlockingCollider != null
                                ? _motor.LastBlockingCollider.name
                                : "unknown";
                            Debug.LogWarning($"[RemanenciaFemaleScavenging] Foraging movement blocked ({_motor.MovementOutcome}) by '{blockerName}'; skipping blocked foraging point.");
                            if (!AdvanceToNextForagingPoint())
                            {
                                BeginReturnFromForagingSweep();
                            }
                        }
                        else
                        {
                            BeginReturnFromForagingSweep();
                        }
                    }
                    break;
                }

                case RemanenciaFemaleScavengingState.SearchingAtForagingPoint:
                {
                    _foragingSweepElapsed += dt;
                    if (_motor.IsMoving)
                    {
                        return;
                    }
                    if (_stateTimer < foragingPointPauseSeconds)
                    {
                        return;
                    }

                    if (TryDiscoverBestTarget(out RemanenciaScavengingTarget sweepDiscovered))
                    {
                        _selectedTargetMarker = sweepDiscovered;
                        _targetRemnant = sweepDiscovered.gameObject;
                        _currentForagingPointIndex = -1;
                        BeginApproach();
                        return;
                    }

                    if (_foragingSweepElapsed >= maxForagingSweepDurationSeconds || !AdvanceToNextForagingPoint())
                    {
                        BeginReturnFromForagingSweep();
                    }
                    break;
                }

                case RemanenciaFemaleScavengingState.ReturningFromForagingSweep:
                {
                    if (!_motor.IsMoving)
                    {
                        if (IsAtSupplyStorageDen() && (_motor.HasReachedDestination || !_motor.IsBlocked))
                        {
                            _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                            _currentForagingPointIndex = -1;
                            _foragingSweepElapsed = 0f;
                            EnterState(RemanenciaFemaleScavengingState.WaitingAtDen);
                            _hasCompletedDecisionDelay = true;
                            _discoveryRetryTimer = foragingSweepRetryIntervalSeconds;
                        }
                        else
                        {
                            string blockerInfo = _motor.IsBlocked
                                ? $" ({_motor.MovementOutcome}, blocker='{(_motor.LastBlockingCollider != null ? _motor.LastBlockingCollider.name : "unknown")}')"
                                : string.Empty;
                            _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                            _currentForagingPointIndex = -1;
                            _foragingSweepElapsed = 0f;
                            HasCompletedCycle = false;
                            Debug.LogWarning($"[RemanenciaFemaleScavenging] Foraging sweep return stopped{blockerInfo} outside Supply Storage den; entering ForagingReturnTimedOut with HasCompletedCycle = false.");
                            EnterState(RemanenciaFemaleScavengingState.ForagingReturnTimedOut);
                        }
                        return;
                    }

                    if (_stateTimer >= returnTimeoutSeconds)
                    {
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                        _currentForagingPointIndex = -1;
                        _foragingSweepElapsed = 0f;
                        HasCompletedCycle = false;
                        Debug.LogWarning("[RemanenciaFemaleScavenging] Return from foraging sweep timed out outside Supply Storage den; entering ForagingReturnTimedOut with HasCompletedCycle = false.");
                        EnterState(RemanenciaFemaleScavengingState.ForagingReturnTimedOut);
                    }
                    break;
                }

                case RemanenciaFemaleScavengingState.ApproachingRemnant:
                {
                    if (!IsTargetValid())
                    {
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                        EnterState(RemanenciaFemaleScavengingState.TargetUnavailable);
                        return;
                    }
                    if (_stateTimer >= approachTimeoutSeconds)
                    {
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                        EnterState(RemanenciaFemaleScavengingState.TargetUnavailable);
                        return;
                    }
                    if (!_motor.IsMoving)
                    {
                        float distToTargetXZ = Vector2.Distance(
                            new Vector2(transform.position.x, transform.position.z),
                            new Vector2(_targetRemnant.transform.position.x, _targetRemnant.transform.position.z));
                        if (_motor.HasReachedDestination || (!_motor.IsBlocked && distToTargetXZ <= _carryBehavior.PickupRange))
                        {
                            EnterState(RemanenciaFemaleScavengingState.StartingPickup);
                        }
                        else if (distToTargetXZ <= _carryBehavior.PickupRange - 0.05f)
                        {
                            EnterState(RemanenciaFemaleScavengingState.StartingPickup);
                        }
                        else
                        {
                            string blockerName = _motor.LastBlockingCollider != null
                                ? _motor.LastBlockingCollider.name
                                : "unknown";
                            Debug.LogWarning($"[RemanenciaFemaleScavenging] Approach to remnant blocked ({_motor.MovementOutcome}, blocker='{blockerName}') at {distToTargetXZ:F2}m (> pickup range {_carryBehavior.PickupRange:F2}m); entering TargetUnavailable.");
                            _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                            EnterState(RemanenciaFemaleScavengingState.TargetUnavailable);
                        }
                    }
                    break;
                }

                case RemanenciaFemaleScavengingState.StartingPickup:
                {
                    if (!IsTargetValid())
                    {
                        EnterState(RemanenciaFemaleScavengingState.TargetUnavailable);
                        return;
                    }
                    if (_motor.IsMoving) return;

                    if (_carryBehavior.TryBeginPickup(_targetRemnant, out _))
                    {
                        EnterState(RemanenciaFemaleScavengingState.PickupInProgress);
                    }
                    else
                    {
                        EnterState(RemanenciaFemaleScavengingState.TargetUnavailable);
                    }
                    break;
                }

                case RemanenciaFemaleScavengingState.PickupInProgress:
                {
                    if (_stateTimer >= pickupTimeoutSeconds)
                    {
                        _carryBehavior.CancelActiveTransaction();
                        if (_carryBehavior.IsCarrying && _carryBehavior.CarriedRemnant != null)
                        {
                            BeginReturnToDen();
                        }
                        else
                        {
                            _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                            EnterState(RemanenciaFemaleScavengingState.TargetUnavailable);
                        }
                        return;
                    }
                    if (!_carryBehavior.IsPickingUp)
                    {
                        if (_carryBehavior.IsCarrying && _carryBehavior.CarriedRemnant != null)
                        {
                            BeginReturnToDen();
                        }
                        else
                        {
                            EnterState(RemanenciaFemaleScavengingState.TargetUnavailable);
                        }
                    }
                    break;
                }

                case RemanenciaFemaleScavengingState.ReturningToDen:
                {
                    if (!_carryBehavior.IsCarrying || _carryBehavior.CarriedRemnant == null)
                    {
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                        EnterState(RemanenciaFemaleScavengingState.TargetUnavailable);
                        return;
                    }
                    if (_stateTimer >= returnTimeoutSeconds)
                    {
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                        Debug.LogWarning("[RemanenciaFemaleScavenging] Return to Supply Storage den timed out while carrying remnant; entering ReturnTimedOut with HasCompletedCycle = false.");
                        EnterState(RemanenciaFemaleScavengingState.ReturnTimedOut);
                        return;
                    }
                    if (!_motor.IsMoving)
                    {
                        if (IsAtSupplyStorageDen() && (_motor.HasReachedDestination || !_motor.IsBlocked))
                        {
                            if (_cachePoint != null)
                            {
                                BeginApproachCache();
                            }
                            else
                            {
                                _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                                Debug.LogWarning("[RemanenciaFemaleScavenging] Cannot deposit remnant: BehaviorLab_FemaleDenCachePoint is not assigned.");
                                EnterState(RemanenciaFemaleScavengingState.DepositTimedOut);
                            }
                        }
                        else
                        {
                            string blockerInfo = _motor.IsBlocked
                                ? $" ({_motor.MovementOutcome}, blocker='{(_motor.LastBlockingCollider != null ? _motor.LastBlockingCollider.name : "unknown")}')"
                                : string.Empty;
                            if (_motor.IsMoving || !_motor.IsBlocked)
                            {
                                _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                            }
                            Debug.LogWarning($"[RemanenciaFemaleScavenging] Return locomotion stopped{blockerInfo} outside Supply Storage den; entering ReturnTimedOut with HasCompletedCycle = false.");
                            EnterState(RemanenciaFemaleScavengingState.ReturnTimedOut);
                        }
                    }
                    break;
                }

                case RemanenciaFemaleScavengingState.ApproachingCache:
                {
                    if (!_carryBehavior.IsCarrying || _carryBehavior.CarriedRemnant == null)
                    {
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                        EnterState(RemanenciaFemaleScavengingState.TargetUnavailable);
                        return;
                    }
                    if (_cachePoint == null)
                    {
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                        Debug.LogWarning("[RemanenciaFemaleScavenging] Cache point lost during cache approach; entering DepositTimedOut with HasCompletedCycle = false.");
                        EnterState(RemanenciaFemaleScavengingState.DepositTimedOut);
                        return;
                    }
                    if (_stateTimer >= cacheApproachTimeoutSeconds)
                    {
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                        Debug.LogWarning("[RemanenciaFemaleScavenging] Approach to cache point timed out; entering DepositTimedOut with HasCompletedCycle = false.");
                        EnterState(RemanenciaFemaleScavengingState.DepositTimedOut);
                        return;
                    }
                    if (!_motor.IsMoving)
                    {
                        float distToCacheXZ = Vector2.Distance(
                            new Vector2(transform.position.x, transform.position.z),
                            new Vector2(_cachePoint.position.x, _cachePoint.position.z));
                        bool validCacheStance = !_motor.IsBlocked &&
                                                (_motor.HasReachedDestination || distToCacheXZ <= cacheApproachStandoffDistance + 0.14f);
                        if (!validCacheStance)
                        {
                            string blockerName = _motor.LastBlockingCollider != null
                                ? _motor.LastBlockingCollider.name
                                : "unknown";
                            FailDeposit($"[RemanenciaFemaleScavenging] Cache approach blocked ({_motor.MovementOutcome}, blocker='{blockerName}') at {distToCacheXZ:F2}m from cache; aborting before ReleaseRemnant.");
                            return;
                        }

                        if (!_evasiveBehavior.CanStartCarryTransaction)
                        {
                            return;
                        }

                        _dropBaselineDetachCount = _carryBehavior.DropDetachCount;
                        _depositedRemnantCandidate = _carryBehavior.CarriedRemnant;
                        if (_carryBehavior.ReleaseRemnant(out string rejectReason))
                        {
                            EnterState(RemanenciaFemaleScavengingState.DropInProgress);
                        }
                        else
                        {
                            _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                            Debug.LogWarning($"[RemanenciaFemaleScavenging] ReleaseRemnant rejected at cache stance ({rejectReason}); entering DepositTimedOut.");
                            EnterState(RemanenciaFemaleScavengingState.DepositTimedOut);
                        }
                    }
                    break;
                }

                case RemanenciaFemaleScavengingState.DropInProgress:
                {
                    if (_stateTimer >= depositTimeoutSeconds)
                    {
                        _carryBehavior.CancelActiveTransaction();
                        if (_carryBehavior.IsCarrying && _carryBehavior.CarriedRemnant != null)
                        {
                            FailDeposit("[RemanenciaFemaleScavenging] Deposit timed out before drop contact; preserving attached remnant and entering DepositTimedOut.");
                        }
                        else if (!_carryBehavior.IsCarrying &&
                                 _carryBehavior.DropDetachCount > _dropBaselineDetachCount &&
                                 IsRemnantDepositedAtCache(_depositedRemnantCandidate))
                        {
                            CompleteDepositAtDen();
                        }
                        else
                        {
                            FailDeposit("[RemanenciaFemaleScavenging] Deposit timed out without valid cache settlement; entering DepositTimedOut.");
                        }
                        return;
                    }

                    if (!_carryBehavior.IsDropping)
                    {
                        if (!_carryBehavior.IsCarrying &&
                            _carryBehavior.DropDetachCount > _dropBaselineDetachCount &&
                            IsRemnantDepositedAtCache(_depositedRemnantCandidate))
                        {
                            CompleteDepositAtDen();
                        }
                        else
                        {
                            FailDeposit("[RemanenciaFemaleScavenging] Drop completed without valid cache placement; entering DepositTimedOut.");
                        }
                    }
                    break;
                }

                case RemanenciaFemaleScavengingState.TargetUnavailable:
                {
                    // Stay cleanly idle until target becomes valid or scenario resets
                    break;
                }

                case RemanenciaFemaleScavengingState.AbortedByThreat:
                case RemanenciaFemaleScavengingState.CarryingAtDen:
                case RemanenciaFemaleScavengingState.ReturnTimedOut:
                case RemanenciaFemaleScavengingState.StashedAtDen:
                case RemanenciaFemaleScavengingState.DepositTimedOut:
                case RemanenciaFemaleScavengingState.ForagingReturnTimedOut:
                {
                    break;
                }
            }
        }

        private void BeginApproach()
        {
            Vector3 targetPos = _targetRemnant.transform.position;
            Vector3 deltaXZ = new Vector3(
                targetPos.x - transform.position.x,
                0f,
                targetPos.z - transform.position.z);
            float distXZ = deltaXZ.magnitude;

            if (distXZ <= _carryBehavior.PickupRange - 0.10f)
            {
                EnterState(RemanenciaFemaleScavengingState.StartingPickup);
                return;
            }

            Vector3 dirXZ = deltaXZ / Mathf.Max(1e-4f, distXZ);
            Vector3 approachPoint = new Vector3(
                targetPos.x - dirXZ.x * approachStandoffDistance,
                transform.position.y,
                targetPos.z - dirXZ.z * approachStandoffDistance);

            EnterState(RemanenciaFemaleScavengingState.ApproachingRemnant);
            // Exclude ONLY the active target remnant strictly during ApproachingRemnant.
            _approachIgnoredTarget = _targetRemnant.transform;
            _motor.SetIgnoredCollisionRoot(_approachIgnoredTarget);

            if (!TryCommandGroundRoute(approachPoint, RemanenciaCreatureGait.Walk, RemanenciaCreatureLocomotionState.IdleAlert, out string routeErr))
            {
                Debug.LogWarning($"[RemanenciaFemaleScavenging] Route to remnant approach point unavailable: {routeErr}");
                EnterState(RemanenciaFemaleScavengingState.TargetUnavailable);
            }
        }

        private void BeginReturnToDen()
        {
            EnterState(RemanenciaFemaleScavengingState.ReturningToDen);
            MoveToDenViaF1IfNeeded(RemanenciaCreatureGait.Carry, RemanenciaCreatureLocomotionState.IdleAlert);
        }

        private void BeginForagingSweep()
        {
            ForagingSweepCount++;
            _foragingSweepElapsed = 0f;
            _currentForagingPointIndex = -1;
            if (!AdvanceToNextForagingPoint())
            {
                _discoveryRetryTimer = foragingSweepRetryIntervalSeconds;
            }
        }

        private bool AdvanceToNextForagingPoint()
        {
            while (++_currentForagingPointIndex < _foragingPoints.Count)
            {
                Transform pt = _foragingPoints[_currentForagingPointIndex];
                if (pt == null) continue;
                if (!TryCommandGroundRoute(pt.position, RemanenciaCreatureGait.Walk, RemanenciaCreatureLocomotionState.IdleAlert, out string routeErr))
                {
                    Debug.LogWarning($"[RemanenciaFemaleScavenging] Foraging point '{pt.name}' unreachable via route graph: {routeErr}");
                    continue;
                }
                EnterState(RemanenciaFemaleScavengingState.MovingToForagingPoint);
                return true;
            }

            _currentForagingPointIndex = -1;
            return false;
        }

        private void BeginReturnFromForagingSweep()
        {
            _currentForagingPointIndex = -1;
            EnterState(RemanenciaFemaleScavengingState.ReturningFromForagingSweep);
            MoveToDenViaF1IfNeeded(RemanenciaCreatureGait.Walk, RemanenciaCreatureLocomotionState.IdleRest);
        }

        private bool ShouldRouteReturnThroughF1()
        {
            if (_anchors == null || _anchors.FemalePassageF1 == null || _anchors.FemaleDenSupplyStorage == null)
            {
                return false;
            }

            float f1X = _anchors.FemalePassageF1.position.x;
            float selfOffset = transform.position.x - f1X;
            float denOffset = _anchors.FemaleDenSupplyStorage.position.x - f1X;
            return Mathf.Abs(selfOffset) > 0.15f && (selfOffset * denOffset) < 0f;
        }

        private void MoveToDenViaF1IfNeeded(
            RemanenciaCreatureGait gait,
            RemanenciaCreatureLocomotionState finalIdle)
        {
            Vector3 denPos = _anchors.FemaleDenSupplyStorage.position;
            if (_routeGraph != null)
            {
                if (!TryCommandGroundRoute(
                        denPos,
                        gait,
                        finalIdle,
                        out string routeErr,
                        requireCarryCompatible: gait == RemanenciaCreatureGait.Carry || _motor.IsCarryGaitEnforced))
                {
                    Debug.LogWarning($"[RemanenciaFemaleScavenging] Den return route unavailable: {routeErr}");
                }
                return;
            }

            if (!ShouldRouteReturnThroughF1())
            {
                _motor.MoveTo(denPos, gait);
                return;
            }

            Vector3 f1Pos = _anchors.FemalePassageF1.position;
            float sideSign = Mathf.Sign(transform.position.x - f1Pos.x);
            var route = new List<RemanenciaCreatureWaypoint>(4)
            {
                RemanenciaCreatureWaypoint.Ground(new Vector3(f1Pos.x + sideSign * RemanenciaFaunaRouteGraph.FemaleBreachStagingOffset, denPos.y, f1Pos.z), gait),
                RemanenciaCreatureWaypoint.Ground(new Vector3(f1Pos.x, denPos.y, f1Pos.z), gait, RemanenciaFaunaRouteGraph.FemaleFP1MaxHeadingErrorDeg),
                RemanenciaCreatureWaypoint.Ground(new Vector3(f1Pos.x - sideSign * RemanenciaFaunaRouteGraph.FemaleBreachStagingOffset, denPos.y, f1Pos.z), gait, RemanenciaFaunaRouteGraph.FemaleFP1MaxHeadingErrorDeg),
                RemanenciaCreatureWaypoint.Ground(denPos, gait),
            };
            _motor.FollowWaypoints(route, finalIdle);
        }

        private void BeginApproachCache()
        {
            Vector3 cachePos = _cachePoint.position;
            Vector3 deltaXZ = new Vector3(
                cachePos.x - transform.position.x,
                0f,
                cachePos.z - transform.position.z);
            float distXZ = deltaXZ.magnitude;

            if (distXZ <= cacheApproachStandoffDistance + 0.12f)
            {
                _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                EnterState(RemanenciaFemaleScavengingState.ApproachingCache);
                return;
            }

            Vector3 dirXZ = deltaXZ / Mathf.Max(1e-4f, distXZ);
            Vector3 approachPoint = new Vector3(
                cachePos.x - dirXZ.x * cacheApproachStandoffDistance,
                transform.position.y,
                cachePos.z - dirXZ.z * cacheApproachStandoffDistance);

            EnterState(RemanenciaFemaleScavengingState.ApproachingCache);
            if (!TryCommandGroundRoute(
                    approachPoint,
                    RemanenciaCreatureGait.Carry,
                    RemanenciaCreatureLocomotionState.IdleAlert,
                    out string routeErr,
                    requireCarryCompatible: true))
            {
                FailDeposit($"[RemanenciaFemaleScavenging] Cache approach route unavailable: {routeErr}");
            }
        }

        private bool TryCommandGroundRoute(
            Vector3 targetWorldPos,
            RemanenciaCreatureGait gait,
            RemanenciaCreatureLocomotionState finalIdle,
            out string failureReason,
            bool requireCarryCompatible = false)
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
                        requireCarryCompatible: requireCarryCompatible || _motor.IsCarryGaitEnforced,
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

        private void ClearApproachCollisionIgnore()
        {
            if (_approachIgnoredTarget != null)
            {
                if (_motor != null && _motor.IgnoredCollisionRoot == _approachIgnoredTarget)
                {
                    _motor.ClearIgnoredCollisionRoot();
                }
                _approachIgnoredTarget = null;
            }
        }

        private bool IsRemnantDepositedAtCache(GameObject remnant)
        {
            if (remnant == null || !remnant.activeInHierarchy || _cachePoint == null) return false;
            if (_carryBehavior.MouthCarrySocket != null && remnant.transform.parent == _carryBehavior.MouthCarrySocket)
            {
                return false;
            }
            float distXZ = Vector2.Distance(
                new Vector2(remnant.transform.position.x, remnant.transform.position.z),
                new Vector2(_cachePoint.position.x, _cachePoint.position.z));
            return distXZ <= cacheDepositTolerance;
        }

        private void CompleteDepositAtDen()
        {
            if (_selectedTargetMarker != null)
            {
                _selectedTargetMarker.MarkDeposited();
            }
            else if (_depositedRemnantCandidate != null)
            {
                _depositedRemnantCandidate.GetComponent<RemanenciaScavengingTarget>()?.MarkDeposited();
            }

            HasCompletedCycle = true;
            _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
            EnterState(RemanenciaFemaleScavengingState.StashedAtDen);
        }

        private void FailDeposit(string warningMessage)
        {
            if (_motor.IsMoving || !_motor.IsBlocked)
            {
                _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
            }
            HasCompletedCycle = false;
            Debug.LogWarning(warningMessage);
            EnterState(RemanenciaFemaleScavengingState.DepositTimedOut);
        }

        private void ResetPendingWaitingTimers()
        {
            _stateTimer = 0f;
            _hasCompletedDecisionDelay = false;
            _discoveryRetryTimer = 0f;
        }

        private bool TryDiscoverBestTarget(out RemanenciaScavengingTarget bestTarget)
        {
            DiscoverySearchCount++;
            _seenTargetIds.Clear();
            bestTarget = null;
            float bestDistXZ = float.MaxValue;

            int hitCount = Physics.OverlapSphereNonAlloc(
                transform.position,
                discoveryRadius,
                _discoveryColliderBuffer,
                discoveryLayerMask,
                QueryTriggerInteraction.Collide);

            Vector2 selfXZ = new Vector2(transform.position.x, transform.position.z);

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _discoveryColliderBuffer[i];
                _discoveryColliderBuffer[i] = null;
                if (col == null) continue;

                RemanenciaScavengingTarget candidate = col.GetComponentInParent<RemanenciaScavengingTarget>();
                if (candidate == null) continue;
                if (!_seenTargetIds.Add(candidate.GetInstanceID())) continue;
                if (!candidate.IsEligibleForScavenging) continue;

                GameObject candidateObj = candidate.gameObject;
                if (_carryBehavior.CarriedRemnant == candidateObj) continue;
                if (_carryBehavior.MouthCarrySocket != null && candidate.transform.IsChildOf(_carryBehavior.MouthCarrySocket))
                {
                    continue;
                }

                Vector3 pos = candidate.transform.position;
                if (Mathf.Abs(pos.y - transform.position.y) > discoveryMaxVerticalOffset) continue;

                float distXZ = Vector2.Distance(new Vector2(pos.x, pos.z), selfXZ);
                if (distXZ > discoveryRadius) continue;

                if (IsBetterCandidate(candidate, distXZ, bestTarget, bestDistXZ))
                {
                    bestTarget = candidate;
                    bestDistXZ = distXZ;
                }
            }

            return bestTarget != null;
        }

        private static bool IsBetterCandidate(
            RemanenciaScavengingTarget candidate,
            float candidateDistXZ,
            RemanenciaScavengingTarget currentBest,
            float currentBestDistXZ)
        {
            if (currentBest == null) return true;

            float diff = candidateDistXZ - currentBestDistXZ;
            if (diff < -CandidateDistanceTieEpsilon) return true;
            if (diff > CandidateDistanceTieEpsilon) return false;

            int nameCmp = string.CompareOrdinal(candidate.gameObject.name, currentBest.gameObject.name);
            if (nameCmp != 0) return nameCmp < 0;

            Vector3 aPos = candidate.transform.position;
            Vector3 bPos = currentBest.transform.position;
            if (Mathf.Abs(aPos.x - bPos.x) > 1e-4f) return aPos.x < bPos.x;
            if (Mathf.Abs(aPos.z - bPos.z) > 1e-4f) return aPos.z < bPos.z;

            return candidate.GetInstanceID() < currentBest.GetInstanceID();
        }

        private bool IsTargetValid()
        {
            if (_targetRemnant == null || !_targetRemnant.activeInHierarchy) return false;
            return _selectedTargetMarker == null || _selectedTargetMarker.IsEligibleForScavenging;
        }

        private bool IsAtSupplyStorageDen()
        {
            if (_anchors == null || _anchors.FemaleDenSupplyStorage == null) return false;
            Vector3 denPos = _anchors.FemaleDenSupplyStorage.position;
            float distXZ = Vector2.Distance(
                new Vector2(transform.position.x, transform.position.z),
                new Vector2(denPos.x, denPos.z));
            return distXZ <= denArrivalTolerance + 0.15f;
        }

        private void EnterState(RemanenciaFemaleScavengingState nextState)
        {
            if (nextState != RemanenciaFemaleScavengingState.ApproachingRemnant)
            {
                ClearApproachCollisionIgnore();
            }
            _currentState = nextState;
            _stateTimer = 0f;
        }

        private void ResolveDependencies()
        {
            if (_motor == null) _motor = GetComponent<RemanenciaCreatureLocomotionMotor>();
            if (_evasiveBehavior == null) _evasiveBehavior = GetComponent<RemanenciaFemaleEvasiveBehavior>();
            if (_carryBehavior == null) _carryBehavior = GetComponent<RemanenciaFemaleRemnantCarryBehavior>();
        }
    }
}
