using System.Collections.Generic;
using MyVirtualCommunity.Client.Progression;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum RemanenciaNarrativeCarryPhase
    {
        Idle = 0,
        ApproachingRemains = 1,
        PickingUpRemains = 2,
        CarryingToRefuge = 3,
        DroppingAtRefuge = 4,
        ConcealedAtRefuge = 5,
        Abandoned = 6,
        Abandoning = 7,
    }

    /// <summary>
    /// Narrative-ownership adapter, autonomous acquisition coordinator, and stash-defense
    /// relocation controller (07.52A / 07.52A.2 / 07.52B) for the production Female Remanencia
    /// creature. Uses the existing RemanenciaFemaleRemnantCarryBehavior, perception sensor,
    /// route graph, and locomotion motor without modifying discoveredEvidenceIds.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RemanenciaFemaleRemnantCarryBehavior))]
    [RequireComponent(typeof(RemanenciaCreatureLocomotionMotor))]
    public sealed class RemanenciaFemaleNarrativeCarryController : MonoBehaviour
    {
        public const string ExpectedEvidenceId = "clue:remanencia-hotel-riemann-remains-06";

        [Header("Narrative Target & Concealment")]
        [SerializeField] private GameObject narrativeRemains;
        [SerializeField] private Transform concealmentDepositAnchor;
        [SerializeField] private bool autoAcquireEnabled = false;
        [SerializeField, Min(0.25f)] private float depositArrivalTolerance = 0.85f;
        [SerializeField, Min(0.15f)] private float approachStandoffDistance = 0.45f;

        [Header("Stash Defense & Relocation (07.52B)")]
        [SerializeField, Min(1.0f)] private float stashThreatRadius = 4.5f;

        [Header("Spatial Cornering & Forced Abandonment (07.52C)")]
        [SerializeField, Min(0.25f)] private float corneringConfirmSeconds = 1.25f;
        [SerializeField, Min(0.05f)] private float cargoClearancePadding = 0.25f;

        private readonly List<Vector3> _refugeDepositPositions = new List<Vector3>();
        private readonly HashSet<int> _visitedRefugeIndices = new HashSet<int>();

        private RemanenciaFemaleRemnantCarryBehavior _carry;
        private RemanenciaCreatureLocomotionMotor _motor;
        private RemanenciaFemaleEvasiveBehavior _evasive;
        private RemanenciaCreaturePerceptionSensor _sensor;
        private RemanenciaFaunaRouteGraph _routeGraph;

        private bool _hasVerticalTransition;
        private Vector3 _chaseBottomPos;
        private Vector3 _chaseTopPos;
        private Vector3 _chaseWallFacingDir = Vector3.forward;

        private RemanenciaNarrativeCarryPhase _phase = RemanenciaNarrativeCarryPhase.Idle;
        private int _activeRefugeIndex;
        private bool _stashDefenseArmed;
        private bool _isRelocating;
        private bool _playerDiscoveredOverride;
        private bool _subscribedToDiscovery;
        private float _corneredTimer;
        private bool _initialized;
        private bool _routeFailedWarned;
        private bool _isCoordinated;

        public bool IsCoordinated => _isCoordinated;
        public bool IsAtFinalRefuge => _refugeDepositPositions.Count > 0 && _activeRefugeIndex >= _refugeDepositPositions.Count - 1;

        public void SetCoordinatedMode(bool coordinated)
        {
            _isCoordinated = coordinated;
        }

        public GameObject NarrativeRemains => narrativeRemains;
        public Transform ConcealmentDepositAnchor => concealmentDepositAnchor;
        public bool AutoAcquireEnabled => autoAcquireEnabled;
        public RemanenciaNarrativeCarryPhase CurrentPhase => _phase;
        public bool IsInitialized => _initialized;
        public bool IsConcealed => _phase == RemanenciaNarrativeCarryPhase.ConcealedAtRefuge;
        public bool IsEvidenceDiscoveredByPlayer => HasPlayerDiscoveredEvidence();
        public bool HasAbandonedRemains { get; private set; }
        public bool IsAbandoning => _phase == RemanenciaNarrativeCarryPhase.Abandoning;
        public bool IsCornered => _corneredTimer > 0f && _phase == RemanenciaNarrativeCarryPhase.CarryingToRefuge;
        public float CorneredTimer => _corneredTimer;
        public float CorneringConfirmSeconds => corneringConfirmSeconds;
        public bool IsStashDefenseArmed => _stashDefenseArmed;
        public int ActiveRefugeIndex => _activeRefugeIndex;
        public int VisitedRefugeCount => _visitedRefugeIndices.Count;
        public int RelocationCount { get; private set; }
        public Vector3 ActiveDepositPosition =>
            (_activeRefugeIndex >= 0 && _activeRefugeIndex < _refugeDepositPositions.Count)
                ? _refugeDepositPositions[_activeRefugeIndex]
                : (concealmentDepositAnchor != null ? concealmentDepositAnchor.position : transform.position);
        public bool HasNextUnvisitedRefuge => FindNextUnvisitedRefugeIndex() >= 0;
        public bool HasActiveOwnership =>
            _initialized &&
            autoAcquireEnabled &&
            !HasPlayerDiscoveredEvidence() &&
            !HasAbandonedRemains &&
            _phase != RemanenciaNarrativeCarryPhase.Abandoned;
        public bool IsHandlingNarrativeRemains =>
            _phase != RemanenciaNarrativeCarryPhase.Idle &&
            _phase != RemanenciaNarrativeCarryPhase.ConcealedAtRefuge;

        private void Awake()
        {
            _carry = GetComponent<RemanenciaFemaleRemnantCarryBehavior>();
            _motor = GetComponent<RemanenciaCreatureLocomotionMotor>();
            _evasive = GetComponent<RemanenciaFemaleEvasiveBehavior>();
            _sensor = GetComponent<RemanenciaCreaturePerceptionSensor>();
        }

        public void ConfigureRouteGraph(RemanenciaFaunaRouteGraph routeGraph)
        {
            _routeGraph = routeGraph;
        }

        public void ConfigurePerceptionSensor(RemanenciaCreaturePerceptionSensor sensor)
        {
            _sensor = sensor;
        }

        public void ConfigureVerticalTransition(Vector3 chaseBottomPos, Vector3 chaseTopPos, Vector3 wallFacingDir)
        {
            _chaseBottomPos = chaseBottomPos;
            _chaseTopPos = chaseTopPos;
            _chaseWallFacingDir = wallFacingDir;
            _hasVerticalTransition = true;
        }

        public void ConfigureRefugeSequence(IReadOnlyList<Vector3> orderedDepositPositions)
        {
            _refugeDepositPositions.Clear();
            _visitedRefugeIndices.Clear();
            _activeRefugeIndex = 0;
            if (orderedDepositPositions == null) return;
            for (int i = 0; i < orderedDepositPositions.Count; i++)
            {
                _refugeDepositPositions.Add(orderedDepositPositions[i]);
            }
        }

        public void NotifyPlayerDiscoveredEvidence(bool discovered = true)
        {
            _playerDiscoveredOverride = discovered;
            if (!discovered)
            {
                return;
            }

            _stashDefenseArmed = false;
            _isRelocating = false;

            if (_phase == RemanenciaNarrativeCarryPhase.ApproachingRemains)
            {
                if (_motor != null && _motor.IsMoving && (_carry == null || (!_carry.IsCarrying && !_carry.IsPickingUp && !_carry.IsDropping)))
                {
                    _motor.Stop();
                }
                _phase = RemanenciaNarrativeCarryPhase.Idle;
            }
        }

        private void OnEnable()
        {
            SubscribeToDiscoveryEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromDiscoveryEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeFromDiscoveryEvents();
        }

        private void SubscribeToDiscoveryEvents()
        {
            if (_subscribedToDiscovery) return;
            var service = PlayerProgressionService.Shared;
            if (service == null) return;
            service.OnNewDiscoveryRecorded += HandleNewDiscoveryRecorded;
            _subscribedToDiscovery = true;
        }

        private void UnsubscribeFromDiscoveryEvents()
        {
            if (!_subscribedToDiscovery) return;
            var service = PlayerProgressionService.Shared;
            if (service != null)
            {
                service.OnNewDiscoveryRecorded -= HandleNewDiscoveryRecorded;
            }
            _subscribedToDiscovery = false;
        }

        private void HandleNewDiscoveryRecorded(ProgressionDiscoveryNotification notification)
        {
            if (notification == null || notification.Kind != DiscoveryNotificationKind.Evidence)
            {
                return;
            }
            if (ProgressionIds.CanonicalizeEvidenceId(notification.EntryId) != ExpectedEvidenceId)
            {
                return;
            }
            NotifyPlayerDiscoveredEvidence(true);
        }

        public bool Initialize(GameObject remainsObject, Transform depositAnchor, bool enableAutoAcquire = false)
        {
            if (_carry == null) _carry = GetComponent<RemanenciaFemaleRemnantCarryBehavior>();
            if (_motor == null) _motor = GetComponent<RemanenciaCreatureLocomotionMotor>();
            if (_evasive == null) _evasive = GetComponent<RemanenciaFemaleEvasiveBehavior>();
            if (_sensor == null) _sensor = GetComponent<RemanenciaCreaturePerceptionSensor>();

            narrativeRemains = remainsObject;
            concealmentDepositAnchor = depositAnchor;
            autoAcquireEnabled = enableAutoAcquire;
            _routeFailedWarned = false;
            _stashDefenseArmed = false;
            _isRelocating = false;
            _corneredTimer = 0f;
            HasAbandonedRemains = false;
            _playerDiscoveredOverride = IsEvidencePersistedAsDiscovered();
            _visitedRefugeIndices.Clear();
            _activeRefugeIndex = 0;
            RelocationCount = 0;

            SubscribeToDiscoveryEvents();

            if (_refugeDepositPositions.Count == 0 && depositAnchor != null)
            {
                _refugeDepositPositions.Add(depositAnchor.position);
            }

            if (narrativeRemains == null || concealmentDepositAnchor == null || _carry == null || _motor == null)
            {
                _initialized = false;
                return false;
            }

            _initialized = true;
            _phase = RemanenciaNarrativeCarryPhase.Idle;
            return true;
        }

        public bool TryBeginNarrativePickup(out string rejectReason)
        {
            rejectReason = string.Empty;
            if (!_initialized || narrativeRemains == null)
            {
                rejectReason = "Narrative carry controller not initialized or remains missing.";
                return false;
            }
            if (HasPlayerDiscoveredEvidence())
            {
                rejectReason = "Narrative evidence already discovered by player.";
                return false;
            }
            if (HasAbandonedRemains)
            {
                rejectReason = "Narrative evidence was abandoned after spatial cornering this session.";
                return false;
            }
            if (_carry.IsCarrying || _carry.IsPickingUp || _carry.IsDropping)
            {
                rejectReason = "Female is already executing a carry transaction or carrying another object.";
                return false;
            }
            if (!_carry.TryBeginPickup(narrativeRemains, out rejectReason))
            {
                return false;
            }
            _phase = RemanenciaNarrativeCarryPhase.PickingUpRemains;
            return true;
        }

        public bool TryDepositNarrativeRemains(out string rejectReason)
        {
            rejectReason = string.Empty;
            if (!_initialized || !_carry.IsCarrying || _carry.CarriedRemnant != narrativeRemains)
            {
                rejectReason = "Female is not currently carrying the assigned narrative remains.";
                return false;
            }
            if (!_carry.ReleaseRemnant(out rejectReason))
            {
                return false;
            }
            _phase = RemanenciaNarrativeCarryPhase.DroppingAtRefuge;
            return true;
        }

        private void Update()
        {
            if (_isCoordinated) return;
            StepNarrative(Time.deltaTime);
        }

        public void StepNarrative(float dt)
        {
            if (!_initialized) return;

            switch (_phase)
            {
                case RemanenciaNarrativeCarryPhase.Idle:
                    if (autoAcquireEnabled && CanBeginAutonomousAcquisition())
                    {
                        TryStartApproachToRemains();
                    }
                    break;

                case RemanenciaNarrativeCarryPhase.ApproachingRemains:
                    if (!_isRelocating && IsThreatEvasionActive())
                    {
                        _phase = RemanenciaNarrativeCarryPhase.Idle;
                        return;
                    }
                    if (!_motor.IsMoving)
                    {
                        if (DistanceXZ(transform.position, narrativeRemains.transform.position) <= _carry.PickupRange)
                        {
                            if (!TryBeginNarrativePickup(out _))
                            {
                                _phase = _isRelocating
                                    ? RemanenciaNarrativeCarryPhase.ConcealedAtRefuge
                                    : RemanenciaNarrativeCarryPhase.Idle;
                                _isRelocating = false;
                            }
                        }
                        else
                        {
                            _phase = _isRelocating
                                ? RemanenciaNarrativeCarryPhase.ConcealedAtRefuge
                                : RemanenciaNarrativeCarryPhase.Idle;
                            _isRelocating = false;
                        }
                    }
                    break;

                case RemanenciaNarrativeCarryPhase.PickingUpRemains:
                    if (!_carry.IsPickingUp)
                    {
                        if (_carry.IsCarrying && _carry.CarriedRemnant == narrativeRemains)
                        {
                            if (_isRelocating)
                            {
                                int nextIdx = FindNextUnvisitedRefugeIndex();
                                if (nextIdx >= 0)
                                {
                                    _activeRefugeIndex = nextIdx;
                                }
                            }
                            _phase = RemanenciaNarrativeCarryPhase.CarryingToRefuge;
                            if (_isRelocating || !IsThreatEvasionActive())
                            {
                                TryCommandRoute(ActiveDepositPosition, RemanenciaCreatureGait.Carry);
                            }
                        }
                        else
                        {
                            _isRelocating = false;
                            _phase = RemanenciaNarrativeCarryPhase.Idle;
                        }
                    }
                    break;

                case RemanenciaNarrativeCarryPhase.CarryingToRefuge:
                    if (!_carry.IsCarrying || _carry.CarriedRemnant != narrativeRemains)
                    {
                        _isRelocating = false;
                        _corneredTimer = 0f;
                        _phase = RemanenciaNarrativeCarryPhase.Idle;
                        return;
                    }
                    if (!HasPlayerDiscoveredEvidence() && !HasAbandonedRemains && EvaluateSpatialCornering(dt))
                    {
                        return;
                    }
                    if (!_isRelocating && IsThreatEvasionActive())
                    {
                        return;
                    }
                    if (!_motor.IsMoving)
                    {
                        if (RemanenciaFaunaRoutePlanner.IsSameFloor(transform.position, ActiveDepositPosition) &&
                            DistanceXZ(transform.position, ActiveDepositPosition) <= depositArrivalTolerance)
                        {
                            TryDepositNarrativeRemains(out _);
                        }
                        else
                        {
                            TryCommandRoute(ActiveDepositPosition, RemanenciaCreatureGait.Carry);
                        }
                    }
                    break;

                case RemanenciaNarrativeCarryPhase.DroppingAtRefuge:
                    if (!_carry.IsDropping)
                    {
                        if (!_carry.IsCarrying)
                        {
                            _visitedRefugeIndices.Add(_activeRefugeIndex);
                            if (_isRelocating)
                            {
                                RelocationCount++;
                            }
                            _isRelocating = false;
                            _stashDefenseArmed = false;
                            _phase = RemanenciaNarrativeCarryPhase.ConcealedAtRefuge;
                        }
                        else
                        {
                            _phase = RemanenciaNarrativeCarryPhase.CarryingToRefuge;
                        }
                    }
                    break;

                case RemanenciaNarrativeCarryPhase.ConcealedAtRefuge:
                    if (!autoAcquireEnabled) return;
                    if (HasPlayerDiscoveredEvidence() || HasAbandonedRemains) return;

                    bool threatAtStash = IsThreatNearActiveStash();
                    if (!_stashDefenseArmed)
                    {
                        if (!threatAtStash)
                        {
                            _stashDefenseArmed = true;
                        }
                        return;
                    }

                    if (threatAtStash && !_carry.IsCarrying && !_carry.IsPickingUp && !_carry.IsDropping)
                    {
                        _isRelocating = FindNextUnvisitedRefugeIndex() >= 0;
                        bool started;
                        if (RemanenciaFaunaRoutePlanner.IsSameFloor(transform.position, narrativeRemains.transform.position) &&
                            DistanceXZ(transform.position, narrativeRemains.transform.position) <= _carry.PickupRange)
                        {
                            started = TryBeginNarrativePickup(out _);
                        }
                        else
                        {
                            started = TryStartApproachToRemains();
                        }
                        if (started)
                        {
                            _stashDefenseArmed = false;
                        }
                        else
                        {
                            _isRelocating = false;
                        }
                    }
                    break;
                case RemanenciaNarrativeCarryPhase.Abandoning:
                    if (_carry == null || !_carry.IsCarrying)
                    {
                        if (_carry == null || !_carry.IsDropping)
                        {
                            HasAbandonedRemains = true;
                            _isRelocating = false;
                            _stashDefenseArmed = false;
                            _corneredTimer = 0f;
                            _phase = RemanenciaNarrativeCarryPhase.Abandoned;
                        }
                        return;
                    }
                    if (!_carry.IsDropping && _carry.CarriedRemnant == narrativeRemains)
                    {
                        if (_motor != null && _motor.IsMoving)
                        {
                            _motor.Stop();
                        }
                        _carry.ReleaseRemnant(out _);
                    }
                    return;

                case RemanenciaNarrativeCarryPhase.Abandoned:
                    return;
            }
        }

        private bool EvaluateSpatialCornering(float dt)
        {
            if (_routeGraph == null || _sensor == null)
            {
                _corneredTimer = 0f;
                return false;
            }

            bool hasThreat = _sensor.CanSeePlayer || _sensor.IsPlayerNear || _sensor.IsIlluminated;
            Transform observer = _sensor.ResolvedObserverTarget;
            if (!hasThreat || observer == null)
            {
                _corneredTimer = 0f;
                return false;
            }

            Bounds playerBounds = new Bounds(observer.position + Vector3.up * 0.9f, new Vector3(0.7f, 1.8f, 0.7f));
            Transform observerRoot = observer.root;
            var cc = observerRoot != null ? observerRoot.GetComponentInChildren<CharacterController>() : null;
            if (cc != null)
            {
                playerBounds = cc.bounds;
            }
            else if (observerRoot != null)
            {
                var col = observerRoot.GetComponentInChildren<CapsuleCollider>();
                if (col != null)
                {
                    playerBounds = col.bounds;
                }
            }

            bool blocked = RemanenciaFaunaRoutePlanner.EvaluatePlayerCornering(
                _routeGraph,
                transform.position,
                ActiveDepositPosition,
                playerBounds,
                cargoClearancePadding,
                requireCarryCompatible: true,
                out _,
                verticalTransition: BuildVerticalTransition());

            if (!blocked)
            {
                _corneredTimer = 0f;
                return false;
            }

            _corneredTimer += Mathf.Max(0f, dt);
            if (_corneredTimer >= corneringConfirmSeconds)
            {
                ExecuteForcedAbandonment();
                return true;
            }

            return false;
        }

        private void ExecuteForcedAbandonment()
        {
            if (HasAbandonedRemains || _phase == RemanenciaNarrativeCarryPhase.Abandoning) return;

            _isRelocating = false;
            _stashDefenseArmed = false;
            _corneredTimer = 0f;

            if (_motor != null && _motor.IsMoving)
            {
                _motor.Stop();
            }

            _phase = RemanenciaNarrativeCarryPhase.Abandoning;

            if (_carry != null && _carry.IsCarrying && _carry.CarriedRemnant == narrativeRemains && !_carry.IsDropping)
            {
                _carry.ReleaseRemnant(out _);
            }
        }

        private bool HasPlayerDiscoveredEvidence()
        {
            return _playerDiscoveredOverride || IsEvidencePersistedAsDiscovered();
        }

        private static bool IsEvidencePersistedAsDiscovered()
        {
            var service = PlayerProgressionService.Shared;
            return service != null && service.HasDiscoveredEvidence(ExpectedEvidenceId);
        }

        private bool IsThreatNearActiveStash()
        {
            if (_sensor == null) return false;
            bool perceived = _sensor.CanSeePlayer || _sensor.IsPlayerNear || _sensor.IsIlluminated;
            if (!perceived || _sensor.ResolvedObserverTarget == null) return false;
            Vector3 observerFloorPos = _sensor.ResolvedObserverRoot != null
                ? _sensor.ResolvedObserverRoot.position
                : _sensor.ResolvedObserverTarget.position;
            if (!RemanenciaFaunaRoutePlanner.IsSameFloor(observerFloorPos, ActiveDepositPosition)) return false;
            return DistanceXZ(observerFloorPos, ActiveDepositPosition) <= stashThreatRadius;
        }

        private RemanenciaFaunaRoutePlanner.RemanenciaVerticalTransition? BuildVerticalTransition()
        {
            if (!_hasVerticalTransition) return null;
            return new RemanenciaFaunaRoutePlanner.RemanenciaVerticalTransition(
                _chaseBottomPos,
                _chaseTopPos,
                _chaseWallFacingDir);
        }

        private int FindNextUnvisitedRefugeIndex()
        {
            for (int i = 0; i < _refugeDepositPositions.Count; i++)
            {
                if (!_visitedRefugeIndices.Contains(i))
                {
                    return i;
                }
            }
            return -1;
        }

        private bool CanBeginAutonomousAcquisition()
        {
            if (HasPlayerDiscoveredEvidence() || HasAbandonedRemains) return false;
            if (narrativeRemains == null || !narrativeRemains.activeInHierarchy) return false;
            if (concealmentDepositAnchor == null) return false;
            if (_carry.IsCarrying || _carry.IsPickingUp || _carry.IsDropping) return false;
            if (_motor.IsMoving) return false;
            if (IsThreatEvasionActive()) return false;

            var clue = narrativeRemains.GetComponent<RemanenciaPrimaryClueInteractable>();
            if (clue != null && !clue.IsActiveGameplayInteractable) return false;

            return true;
        }

        private bool IsThreatEvasionActive()
        {
            if (_isCoordinated) return false;
            if (_evasive == null) return false;
            RemanenciaFemaleBehaviorState st = _evasive.CurrentState;
            return st == RemanenciaFemaleBehaviorState.FleeingToRefuge ||
                   st == RemanenciaFemaleBehaviorState.AscendingChase ||
                   st == RemanenciaFemaleBehaviorState.CautiousMove;
        }

        private bool TryStartApproachToRemains()
        {
            Vector3 targetPos = narrativeRemains.transform.position;
            Vector3 delta = transform.position - targetPos;
            delta.y = 0f;
            Vector3 approachPos = delta.sqrMagnitude > 1e-4f
                ? targetPos + delta.normalized * approachStandoffDistance
                : targetPos;
            approachPos.y = transform.position.y;

            if (TryCommandRoute(approachPos, RemanenciaCreatureGait.Walk))
            {
                _phase = RemanenciaNarrativeCarryPhase.ApproachingRemains;
                return true;
            }
            return false;
        }

        private bool TryCommandRoute(Vector3 destination, RemanenciaCreatureGait gait)
        {
            if (_routeGraph != null)
            {
                if (!RemanenciaFaunaRoutePlanner.TryBuildMultiFloorRoute(
                        _routeGraph,
                        transform.position,
                        destination,
                        gait,
                        out RemanenciaRoutePlanResult plan,
                        requireCarryCompatible: _carry.IsCarrying,
                        collisionValidator: _motor,
                        verticalTransition: BuildVerticalTransition()))
                {
                    if (!_routeFailedWarned)
                    {
                        _routeFailedWarned = true;
                        Debug.LogWarning($"[{nameof(RemanenciaFemaleNarrativeCarryController)}] Narrative route unavailable: {plan.DiagnosticMessage}", this);
                    }
                    return false;
                }

                _routeFailedWarned = false;
                _motor.FollowWaypoints(plan.Waypoints, RemanenciaCreatureLocomotionState.IdleAlert);
                return true;
            }

            _motor.MoveTo(destination, gait);
            return true;
        }

        private static float DistanceXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
