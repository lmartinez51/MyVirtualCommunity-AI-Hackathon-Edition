using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum RemanenciaAmbientFaunaState
    {
        Inactive = 0,
        IdlePause = 1,
        Roaming = 2,
        DetectingPlayer = 3,
        Evading = 4,
        Recovering = 5,
    }

    [Serializable]
    public sealed class RemanenciaAmbientFaunaProfile
    {
        [Min(1.0f)] public float detectionDistance = 7.5f;
        [Min(1.5f)] public float recoveryDistance = 10.5f;
        [Min(0.05f)] public float detectHoldSeconds = 0.25f;
        [Min(0.5f)] public float recoveryDurationSeconds = 2.5f;
        [Min(0.2f)] public float idlePauseMinSeconds = 1.0f;
        [Min(0.2f)] public float idlePauseMaxSeconds = 2.8f;
        [Min(0.25f)] public float blockedRetryBackoffSeconds = 1.25f;
        public RemanenciaCreatureGait roamingGait = RemanenciaCreatureGait.Walk;
        public RemanenciaCreatureGait evasionGait = RemanenciaCreatureGait.Run;

        public static RemanenciaAmbientFaunaProfile CreateMaleDefault() => new RemanenciaAmbientFaunaProfile
        {
            detectionDistance = 8.0f,
            recoveryDistance = 11.5f,
            detectHoldSeconds = 0.30f,
            recoveryDurationSeconds = 2.8f,
            idlePauseMinSeconds = 1.4f,
            idlePauseMaxSeconds = 3.2f,
            blockedRetryBackoffSeconds = 1.25f,
            roamingGait = RemanenciaCreatureGait.Walk,
            evasionGait = RemanenciaCreatureGait.Run,
        };

        public static RemanenciaAmbientFaunaProfile CreateFemaleDefault() => new RemanenciaAmbientFaunaProfile
        {
            detectionDistance = 7.5f,
            recoveryDistance = 10.5f,
            detectHoldSeconds = 0.20f,
            recoveryDurationSeconds = 2.2f,
            idlePauseMinSeconds = 0.9f,
            idlePauseMaxSeconds = 2.4f,
            blockedRetryBackoffSeconds = 1.00f,
            roamingGait = RemanenciaCreatureGait.Walk,
            evasionGait = RemanenciaCreatureGait.Run,
        };
    }

    /// <summary>
    /// Unified, reusable ambient roaming and player-evasion behavior for both Remanencia beings (07.53C.6).
    /// Single locomotion authority per creature:
    ///   Roaming <-> IdlePause -> DetectingPlayer -> Evading -> Recovering -> Roaming.
    /// Dynamically selects destinations from the injected RemanenciaFaunaRouteGraph without hardcoded rooms,
    /// narrative refuges, evidence carrying, scavenging, or territorial defense.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RemanenciaCreatureLocomotionMotor))]
    [RequireComponent(typeof(RemanenciaCreaturePerceptionSensor))]
    public sealed class RemanenciaAmbientFaunaBehavior : MonoBehaviour
    {
        [SerializeField] private RemanenciaAmbientFaunaProfile profile = RemanenciaAmbientFaunaProfile.CreateFemaleDefault();

        private RemanenciaCreatureLocomotionMotor _motor;
        private RemanenciaCreaturePerceptionSensor _sensor;
        private RemanenciaFaunaRouteGraph _routeGraph;
        private RemanenciaFaunaRoutePlanner.RemanenciaVerticalTransition? _verticalTransition;

        private readonly List<RemanenciaFaunaRouteNode> _candidateNodes = new List<RemanenciaFaunaRouteNode>();
        private RemanenciaAmbientFaunaState _state = RemanenciaAmbientFaunaState.Inactive;
        private float _stateTimer;
        private float _targetIdleDuration;
        private float _retryBackoffTimer;
        private string _lastDestinationNodeId = string.Empty;
        private string _currentDestinationNodeId = string.Empty;
        private Vector3 _currentDestination;
        private bool _initialized;

        public RemanenciaAmbientFaunaProfile Profile => profile;
        public RemanenciaAmbientFaunaState CurrentState => _state;
        public bool IsInitialized => _initialized;
        public RemanenciaFaunaRouteGraph RouteGraph => _routeGraph;
        public string CurrentDestinationNodeId => _currentDestinationNodeId;
        public Vector3 CurrentDestination => _currentDestination;
        public string LastReachedDestinationNodeId { get; private set; } = string.Empty;
        public Vector3 LastReachedPosition { get; private set; }
        public int DestinationsReachedCount { get; private set; }
        public int EvasionTransitionsCount { get; private set; }
        public int RecoveryTransitionsCount { get; private set; }
        public int BlockedRetryCount { get; private set; }

        public bool Initialize(
            RemanenciaFaunaRouteGraph routeGraph,
            RemanenciaCreaturePerceptionSensor sensorOverride = null,
            RemanenciaAmbientFaunaProfile profileOverride = null,
            RemanenciaFaunaRoutePlanner.RemanenciaVerticalTransition? verticalTransition = null)
        {
            _motor = GetComponent<RemanenciaCreatureLocomotionMotor>();
            _sensor = sensorOverride != null ? sensorOverride : GetComponent<RemanenciaCreaturePerceptionSensor>();
            if (profileOverride != null)
            {
                profile = profileOverride;
            }
            if (profile == null)
            {
                profile = RemanenciaAmbientFaunaProfile.CreateFemaleDefault();
            }

            _routeGraph = routeGraph;
            _verticalTransition = verticalTransition;

            if (_motor == null || _sensor == null || _routeGraph == null)
            {
                _initialized = false;
                _state = RemanenciaAmbientFaunaState.Inactive;
                return false;
            }

            _candidateNodes.Clear();
            foreach (RemanenciaFaunaRouteNode node in _routeGraph.Nodes)
            {
                if (node != null && node.AllowAmbientDestination)
                {
                    _candidateNodes.Add(node);
                }
            }

            _motor.IsCarryGaitEnforced = false;
            _stateTimer = 0f;
            _retryBackoffTimer = 0f;
            _lastDestinationNodeId = string.Empty;
            _currentDestinationNodeId = string.Empty;
            LastReachedDestinationNodeId = string.Empty;
            LastReachedPosition = transform.position;
            DestinationsReachedCount = 0;
            EvasionTransitionsCount = 0;
            RecoveryTransitionsCount = 0;
            BlockedRetryCount = 0;
            _targetIdleDuration = UnityEngine.Random.Range(
                Mathf.Min(profile.idlePauseMinSeconds, profile.idlePauseMaxSeconds),
                Mathf.Max(profile.idlePauseMinSeconds, profile.idlePauseMaxSeconds));

            _initialized = true;
            _state = RemanenciaAmbientFaunaState.IdlePause;
            return true;
        }

        private void Update()
        {
            if (!_initialized || _state == RemanenciaAmbientFaunaState.Inactive) return;
            StepBehavior(Time.deltaTime);
        }

        public void StepBehavior(float dt)
        {
            if (!_initialized || _motor == null || _sensor == null || _routeGraph == null) return;
            if (dt < 0f) dt = 0f;

            _stateTimer += dt;
            if (_retryBackoffTimer > 0f)
            {
                _retryBackoffTimer -= dt;
            }

            bool playerDetected = IsPlayerDetectedOnSameFloor(profile.detectionDistance);
            bool playerCleared = !IsPlayerDetectedOnSameFloor(profile.recoveryDistance);

            switch (_state)
            {
                case RemanenciaAmbientFaunaState.IdlePause:
                    if (playerDetected)
                    {
                        EnterState(RemanenciaAmbientFaunaState.DetectingPlayer);
                        return;
                    }
                    if (_stateTimer >= _targetIdleDuration && _retryBackoffTimer <= 0f)
                    {
                        TryStartRoamingMove();
                    }
                    break;

                case RemanenciaAmbientFaunaState.Roaming:
                    if (playerDetected)
                    {
                        EnterState(RemanenciaAmbientFaunaState.DetectingPlayer);
                        return;
                    }
                    if (!_motor.IsMoving)
                    {
                        if (_motor.HasReachedDestination)
                        {
                            DestinationsReachedCount++;
                            LastReachedDestinationNodeId = _currentDestinationNodeId;
                            LastReachedPosition = transform.position;
                            _lastDestinationNodeId = _currentDestinationNodeId;
                            _targetIdleDuration = UnityEngine.Random.Range(
                                Mathf.Min(profile.idlePauseMinSeconds, profile.idlePauseMaxSeconds),
                                Mathf.Max(profile.idlePauseMinSeconds, profile.idlePauseMaxSeconds));
                            EnterState(RemanenciaAmbientFaunaState.IdlePause);
                        }
                        else if (_motor.IsBlocked)
                        {
                            BlockedRetryCount++;
                            _lastDestinationNodeId = _currentDestinationNodeId;
                            _retryBackoffTimer = profile.blockedRetryBackoffSeconds;
                            _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                            EnterState(RemanenciaAmbientFaunaState.IdlePause);
                        }
                        else
                        {
                            EnterState(RemanenciaAmbientFaunaState.IdlePause);
                        }
                    }
                    break;

                case RemanenciaAmbientFaunaState.DetectingPlayer:
                    if (playerCleared)
                    {
                        EnterState(RemanenciaAmbientFaunaState.IdlePause);
                        return;
                    }
                    if (_stateTimer >= profile.detectHoldSeconds)
                    {
                        EvasionTransitionsCount++;
                        EnterState(RemanenciaAmbientFaunaState.Evading);
                        TryStartEvasionMove();
                    }
                    break;

                case RemanenciaAmbientFaunaState.Evading:
                    if (playerCleared)
                    {
                        if (!_motor.IsClimbing)
                        {
                            EnterState(RemanenciaAmbientFaunaState.Recovering);
                        }
                        // Si está escalando F-R1, dejar terminar el ascenso antes de recuperar.
                        return;
                    }
                    if (!_motor.IsMoving)
                    {
                        if (_motor.IsBlocked)
                        {
                            BlockedRetryCount++;
                            _lastDestinationNodeId = _currentDestinationNodeId;
                            if (_retryBackoffTimer <= 0f)
                            {
                                _retryBackoffTimer = profile.blockedRetryBackoffSeconds;
                                TryStartEvasionMove();
                            }
                            else
                            {
                                _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
                            }
                        }
                        else if (_retryBackoffTimer <= 0f)
                        {
                            TryStartEvasionMove();
                        }
                    }
                    break;

                case RemanenciaAmbientFaunaState.Recovering:
                    if (playerDetected)
                    {
                        EnterState(RemanenciaAmbientFaunaState.DetectingPlayer);
                        return;
                    }
                    if (_stateTimer >= profile.recoveryDurationSeconds)
                    {
                        RecoveryTransitionsCount++;
                        _targetIdleDuration = 0.25f;
                        EnterState(RemanenciaAmbientFaunaState.IdlePause);
                    }
                    break;
            }
        }

        private bool IsPlayerDetectedOnSameFloor(float maxDistance)
        {
            if (_sensor == null) return false;
            Transform observerTarget = _sensor.ResolvedObserverTarget;
            if (observerTarget == null) return false;

            Vector3 observerFloorPos = _sensor.ResolvedObserverRoot != null
                ? _sensor.ResolvedObserverRoot.position
                : observerTarget.position;

            if (!RemanenciaFaunaRoutePlanner.IsSameFloor(observerFloorPos, transform.position))
            {
                return false;
            }

            float distXZ = Vector2.Distance(
                new Vector2(observerFloorPos.x, observerFloorPos.z),
                new Vector2(transform.position.x, transform.position.z));
            if (distXZ > maxDistance)
            {
                return false;
            }

            return _sensor.CanSeePlayer || _sensor.IsPlayerNear || _sensor.IsIlluminated || distXZ <= _sensor.CloseProximityRadius;
        }

        private bool TryStartRoamingMove()
        {
            if (_candidateNodes.Count == 0) return false;

            int startIdx = UnityEngine.Random.Range(0, _candidateNodes.Count);
            for (int offset = 0; offset < _candidateNodes.Count; offset++)
            {
                RemanenciaFaunaRouteNode node = _candidateNodes[(startIdx + offset) % _candidateNodes.Count];
                if (node == null || node.Id == _lastDestinationNodeId) continue;
                if (Vector3.Distance(transform.position, node.Position) < 0.75f) continue;

                if (TryCommandNode(node, profile.roamingGait))
                {
                    EnterState(RemanenciaAmbientFaunaState.Roaming);
                    return true;
                }
            }

            _retryBackoffTimer = profile.blockedRetryBackoffSeconds;
            return false;
        }

        private bool TryStartEvasionMove()
        {
            if (_candidateNodes.Count == 0) return false;

            Vector3 threatPos = _sensor.ResolvedObserverRoot != null
                ? _sensor.ResolvedObserverRoot.position
                : (_sensor.ResolvedObserverTarget != null ? _sensor.ResolvedObserverTarget.position : transform.position);

            RemanenciaFaunaRouteNode bestSafeNode = null;
            float bestSafeScore = float.NegativeInfinity;
            List<RemanenciaCreatureWaypoint> bestSafeWaypoints = null;

            RemanenciaFaunaRouteNode bestFallbackNode = null;
            float bestFallbackScore = float.NegativeInfinity;
            List<RemanenciaCreatureWaypoint> bestFallbackWaypoints = null;

            for (int i = 0; i < _candidateNodes.Count; i++)
            {
                RemanenciaFaunaRouteNode node = _candidateNodes[i];
                if (node == null || node.Id == _lastDestinationNodeId) continue;
                if (Vector3.Distance(transform.position, node.Position) < 0.75f) continue;

                if (!RemanenciaFaunaRoutePlanner.TryBuildMultiFloorRoute(
                        _routeGraph,
                        transform.position,
                        node.Position,
                        profile.evasionGait,
                        out RemanenciaRoutePlanResult plan,
                        requireCarryCompatible: false,
                        collisionValidator: _motor,
                        verticalTransition: _verticalTransition))
                {
                    continue;
                }

                float separation = Vector2.Distance(
                    new Vector2(node.Position.x, node.Position.z),
                    new Vector2(threatPos.x, threatPos.z));
                float score = separation - (plan.TotalCost * 0.15f);

                if (!IsPathPassingNearThreat(transform.position, plan.Waypoints, threatPos))
                {
                    if (score > bestSafeScore)
                    {
                        bestSafeScore = score;
                        bestSafeNode = node;
                        bestSafeWaypoints = plan.Waypoints;
                    }
                }
                else if (score > bestFallbackScore)
                {
                    bestFallbackScore = score;
                    bestFallbackNode = node;
                    bestFallbackWaypoints = plan.Waypoints;
                }
            }

            RemanenciaFaunaRouteNode chosenNode = bestSafeNode ?? bestFallbackNode;
            List<RemanenciaCreatureWaypoint> chosenWaypoints = bestSafeNode != null ? bestSafeWaypoints : bestFallbackWaypoints;

            if (chosenNode != null && chosenWaypoints != null && chosenWaypoints.Count > 0)
            {
                _currentDestinationNodeId = chosenNode.Id;
                _currentDestination = chosenNode.Position;
                _motor.FollowWaypoints(chosenWaypoints, RemanenciaCreatureLocomotionState.IdleAlert);
                return true;
            }

            _retryBackoffTimer = profile.blockedRetryBackoffSeconds;
            _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
            return false;
        }

        private static bool IsPathPassingNearThreat(
            Vector3 startPos,
            List<RemanenciaCreatureWaypoint> waypoints,
            Vector3 threatPos,
            float clearanceRadius = 1.10f)
        {
            if (waypoints == null || waypoints.Count == 0) return false;
            Vector3 prev = startPos;
            for (int i = 0; i < waypoints.Count; i++)
            {
                Vector3 next = waypoints[i].position;
                bool sameFloor = RemanenciaFaunaRoutePlanner.IsSameFloor(prev, threatPos) ||
                                 RemanenciaFaunaRoutePlanner.IsSameFloor(next, threatPos);
                if (sameFloor &&
                    RemanenciaFaunaRoutePlanner.IsPointBlockingSegmentXZ(threatPos, prev, next, clearanceRadius))
                {
                    return true;
                }
                prev = next;
            }
            return false;
        }

        private bool TryCommandNode(RemanenciaFaunaRouteNode node, RemanenciaCreatureGait gait)
        {
            if (!RemanenciaFaunaRoutePlanner.TryBuildMultiFloorRoute(
                    _routeGraph,
                    transform.position,
                    node.Position,
                    gait,
                    out RemanenciaRoutePlanResult plan,
                    requireCarryCompatible: false,
                    collisionValidator: _motor,
                    verticalTransition: _verticalTransition))
            {
                return false;
            }

            _currentDestinationNodeId = node.Id;
            _currentDestination = node.Position;
            _motor.FollowWaypoints(plan.Waypoints, RemanenciaCreatureLocomotionState.IdleRest);
            return true;
        }

        private void EnterState(RemanenciaAmbientFaunaState next)
        {
            _state = next;
            _stateTimer = 0f;
            if (_motor == null) return;
            if (next == RemanenciaAmbientFaunaState.IdlePause && _motor.IsMoving && !_motor.IsClimbing)
            {
                _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
            }
            else if (next == RemanenciaAmbientFaunaState.Recovering && _motor.IsMoving && !_motor.IsClimbing)
            {
                _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
            }
        }
    }
}
