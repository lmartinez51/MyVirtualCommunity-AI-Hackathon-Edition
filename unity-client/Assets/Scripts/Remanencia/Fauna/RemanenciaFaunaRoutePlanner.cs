using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum RemanenciaRoutePlanFailureReason
    {
        None = 0,
        MissingGraph = 1,
        StartOutsideMappedZones = 2,
        TargetOutsideMappedZones = 3,
        FloorElevationMismatch = 4,
        NoConnectedGraphPath = 5,
        PhysicallyBlocked = 6,
    }

    public readonly struct RemanenciaRoutePlanResult
    {
        public bool Success { get; }
        public RemanenciaRoutePlanFailureReason FailureReason { get; }
        public string DiagnosticMessage { get; }
        public string StartZoneId { get; }
        public string TargetZoneId { get; }
        public List<RemanenciaCreatureWaypoint> Waypoints { get; }
        public float TotalCost { get; }
        public Collider BlockingCollider { get; }

        public RemanenciaRoutePlanResult(
            bool success,
            RemanenciaRoutePlanFailureReason failureReason,
            string diagnosticMessage,
            string startZoneId,
            string targetZoneId,
            List<RemanenciaCreatureWaypoint> waypoints)
            : this(
                success,
                failureReason,
                diagnosticMessage,
                startZoneId,
                targetZoneId,
                waypoints,
                float.PositiveInfinity,
                null)
        {
        }

        public RemanenciaRoutePlanResult(
            bool success,
            RemanenciaRoutePlanFailureReason failureReason,
            string diagnosticMessage,
            string startZoneId,
            string targetZoneId,
            List<RemanenciaCreatureWaypoint> waypoints,
            float totalCost,
            Collider blockingCollider)
        {
            Success = success;
            FailureReason = failureReason;
            DiagnosticMessage = diagnosticMessage ?? string.Empty;
            StartZoneId = startZoneId ?? string.Empty;
            TargetZoneId = targetZoneId ?? string.Empty;
            Waypoints = waypoints;
            TotalCost = totalCost;
            BlockingCollider = blockingCollider;
        }
    }

    /// <summary>
    /// Stateless, deterministic ground route planner over a composition-injected RemanenciaFaunaRouteGraph.
    /// Explicitly resolves zone membership, refuses to fabricate wall-crossing direct routes when start
    /// or target lies outside mapped zones or in disconnected regions, and when supplied a
    /// RemanenciaCreatureLocomotionMotor validates every direct leg, start connector, graph edge,
    /// intermediate turn, and final connector against live PhysX collision geometry without mutating motor state.
    /// </summary>
    public static class RemanenciaFaunaRoutePlanner
    {
        private const float WaypointDeduplicationEpsilon = 0.08f;
        private const float ExactDuplicateEpsilon = 0.005f;
        public const float FloorElevationTolerance = 0.75f;
        private const float MaxFloorMismatchTolerance = FloorElevationTolerance;

        public readonly struct RemanenciaVerticalTransition
        {
            public Vector3 BottomPosition { get; }
            public Vector3 TopPosition { get; }
            public Vector3 WallFacingDirection { get; }

            public RemanenciaVerticalTransition(Vector3 bottomPosition, Vector3 topPosition, Vector3 wallFacingDirection)
            {
                BottomPosition = bottomPosition;
                TopPosition = topPosition;
                WallFacingDirection = wallFacingDirection;
            }
        }

        public static bool IsSameFloor(float yA, float yB, float tolerance = FloorElevationTolerance)
        {
            return Mathf.Abs(yA - yB) <= tolerance;
        }

        public static bool IsSameFloor(Vector3 a, Vector3 b, float tolerance = FloorElevationTolerance)
        {
            return IsSameFloor(a.y, b.y, tolerance);
        }

        /// <summary>
        /// Reusable multi-segment route orchestration (07.53C.5):
        ///   - Same floor: delegates directly to TryBuildGroundRoute.
        ///   - Cross-floor upward with verticalTransition: composes
        ///     [Ground approach to BottomPosition (with followingClimbWaypoint for ClimbStaging)] ->
        ///     [Climb waypoint to TopPosition] ->
        ///     [Upper ground route from TopPosition to targetWorldPos].
        /// </summary>
        public static bool TryBuildMultiFloorRoute(
            RemanenciaFaunaRouteGraph graph,
            Vector3 startWorldPos,
            Vector3 targetWorldPos,
            RemanenciaCreatureGait gait,
            out RemanenciaRoutePlanResult result,
            bool requireCarryCompatible = false,
            RemanenciaCreatureLocomotionMotor collisionValidator = null,
            bool ignoreDynamicBlockers = true,
            RemanenciaVerticalTransition? verticalTransition = null)
        {
            if (IsSameFloor(startWorldPos, targetWorldPos))
            {
                return TryBuildGroundRoute(
                    graph,
                    startWorldPos,
                    targetWorldPos,
                    gait,
                    out result,
                    requireCarryCompatible: requireCarryCompatible,
                    collisionValidator: collisionValidator,
                    ignoreDynamicBlockers: ignoreDynamicBlockers);
            }

            if (!verticalTransition.HasValue)
            {
                result = new RemanenciaRoutePlanResult(
                    false,
                    RemanenciaRoutePlanFailureReason.FloorElevationMismatch,
                    $"Cross-floor route rejected without vertical transition (startY={startWorldPos.y:F2}, targetY={targetWorldPos.y:F2}).",
                    string.Empty,
                    string.Empty,
                    null);
                return false;
            }

            if (targetWorldPos.y < startWorldPos.y)
            {
                result = new RemanenciaRoutePlanResult(
                    false,
                    RemanenciaRoutePlanFailureReason.FloorElevationMismatch,
                    $"Downward vertical transition is not supported (startY={startWorldPos.y:F2}, targetY={targetWorldPos.y:F2}).",
                    string.Empty,
                    string.Empty,
                    null);
                return false;
            }

            RemanenciaVerticalTransition transition = verticalTransition.Value;
            RemanenciaCreatureWaypoint climbWaypoint = RemanenciaCreatureWaypoint.Climb(
                transition.TopPosition,
                transition.WallFacingDirection);

            if (!TryBuildGroundRoute(
                    graph,
                    startWorldPos,
                    transition.BottomPosition,
                    gait,
                    out RemanenciaRoutePlanResult approachPlan,
                    requireCarryCompatible: requireCarryCompatible,
                    collisionValidator: collisionValidator,
                    ignoreDynamicBlockers: ignoreDynamicBlockers,
                    followingClimbWaypoint: climbWaypoint))
            {
                result = approachPlan;
                return false;
            }

            if (!TryBuildGroundRoute(
                    graph,
                    transition.TopPosition,
                    targetWorldPos,
                    gait,
                    out RemanenciaRoutePlanResult upperPlan,
                    requireCarryCompatible: requireCarryCompatible,
                    collisionValidator: collisionValidator,
                    ignoreDynamicBlockers: ignoreDynamicBlockers))
            {
                result = upperPlan;
                return false;
            }

            var combined = new List<RemanenciaCreatureWaypoint>(approachPlan.Waypoints.Count + upperPlan.Waypoints.Count + 1);
            combined.AddRange(approachPlan.Waypoints);
            combined.Add(climbWaypoint);
            combined.AddRange(upperPlan.Waypoints);

            float combinedCost = approachPlan.TotalCost + upperPlan.TotalCost + Vector3.Distance(transition.BottomPosition, transition.TopPosition);
            result = new RemanenciaRoutePlanResult(
                true,
                RemanenciaRoutePlanFailureReason.None,
                string.Empty,
                approachPlan.StartZoneId,
                upperPlan.TargetZoneId,
                combined,
                combinedCost,
                null);
            return true;
        }

        public static bool TryBuildGroundRoute(
            RemanenciaFaunaRouteGraph graph,
            Vector3 startWorldPos,
            Vector3 targetWorldPos,
            RemanenciaCreatureGait gait,
            out RemanenciaRoutePlanResult result,
            bool requireCarryCompatible = false,
            RemanenciaCreatureLocomotionMotor collisionValidator = null,
            bool ignoreDynamicBlockers = true,
            RemanenciaCreatureWaypoint? followingClimbWaypoint = null)
        {
            if (graph == null)
            {
                result = new RemanenciaRoutePlanResult(
                    false,
                    RemanenciaRoutePlanFailureReason.MissingGraph,
                    "No RemanenciaFaunaRouteGraph configured.",
                    string.Empty,
                    string.Empty,
                    null);
                return false;
            }

            if (Mathf.Abs(startWorldPos.y - targetWorldPos.y) > MaxFloorMismatchTolerance)
            {
                result = new RemanenciaRoutePlanResult(
                    false,
                    RemanenciaRoutePlanFailureReason.FloorElevationMismatch,
                    $"Ground route rejected across floors (startY={startWorldPos.y:F2}, targetY={targetWorldPos.y:F2}).",
                    string.Empty,
                    string.Empty,
                    null);
                return false;
            }

            RemanenciaFaunaNavigationZone startZone = graph.ResolveZone(startWorldPos);
            if (startZone == null)
            {
                result = new RemanenciaRoutePlanResult(
                    false,
                    RemanenciaRoutePlanFailureReason.StartOutsideMappedZones,
                    $"Start position {startWorldPos} is outside all mapped zones in '{graph.GraphName}'.",
                    string.Empty,
                    string.Empty,
                    null);
                return false;
            }

            RemanenciaFaunaNavigationZone targetZone = graph.ResolveZone(targetWorldPos);
            if (targetZone == null)
            {
                result = new RemanenciaRoutePlanResult(
                    false,
                    RemanenciaRoutePlanFailureReason.TargetOutsideMappedZones,
                    $"Target position {targetWorldPos} is outside all mapped zones in '{graph.GraphName}'.",
                    startZone.Id,
                    string.Empty,
                    null);
                return false;
            }

            Vector3 groundedTarget = new Vector3(targetWorldPos.x, startWorldPos.y, targetWorldPos.z);
            bool isCarry = requireCarryCompatible || gait == RemanenciaCreatureGait.Carry;
            bool includeCargoSphere = collisionValidator != null && (collisionValidator.IsCarryGaitEnforced || isCarry);
            Vector3 initialSnoutDir = collisionValidator != null ? collisionValidator.CurrentSnoutDirXZ : Vector3.back;
            Collider firstBlockingCollider = null;

            // Same convex/unobstructed non-portal room zone: check direct ground segment first.
            // If physically blocked, record the blocker and fall through to Dijkstra so an alternate
            // physically clear graph path can still be selected when one exists.
            if (string.Equals(startZone.Id, targetZone.Id, StringComparison.Ordinal) && !startZone.IsPortalThreshold)
            {
                bool directClear = true;
                if (collisionValidator != null)
                {
                    directClear = collisionValidator.ValidateGroundSegment(
                        startWorldPos,
                        groundedTarget,
                        initialSnoutDir,
                        0f,
                        includeCargoSphere,
                        ignoreDynamicBlockers,
                        out RemanenciaGroundTraversalCheckResult directCheck,
                        followingClimbWaypoint);
                    if (!directClear && firstBlockingCollider == null)
                    {
                        firstBlockingCollider = directCheck.BlockingCollider;
                    }
                }

                if (directClear)
                {
                    float directCost = DistanceXZ(startWorldPos, groundedTarget);
                    var direct = new List<RemanenciaCreatureWaypoint>(1)
                    {
                        RemanenciaCreatureWaypoint.Ground(groundedTarget, gait, 0f),
                    };
                    result = new RemanenciaRoutePlanResult(
                        true,
                        RemanenciaRoutePlanFailureReason.None,
                        string.Empty,
                        startZone.Id,
                        targetZone.Id,
                        direct,
                        directCost,
                        null);
                    return true;
                }
            }

            // Deterministic Dijkstra across all physically reachable nodes in startZone to all
            // physically reachable exit nodes in targetZone, weighted by entry + graph edges + exit.
            var dist = new Dictionary<string, float>(StringComparer.Ordinal);
            var prevNode = new Dictionary<string, string>(StringComparer.Ordinal);
            var prevEdge = new Dictionary<string, RemanenciaFaunaRouteEdge>(StringComparer.Ordinal);
            var nodeHeading = new Dictionary<string, Vector3>(StringComparer.Ordinal);
            var visited = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < startZone.NodeIds.Count; i++)
            {
                string startNodeId = startZone.NodeIds[i];
                if (!graph.TryGetNode(startNodeId, out RemanenciaFaunaRouteNode node)) continue;

                Vector3 nodePos = new Vector3(node.Position.x, startWorldPos.y, node.Position.z);
                Vector3 entryHeading = initialSnoutDir;
                if (collisionValidator != null)
                {
                    if (!collisionValidator.ValidateGroundSegment(
                            startWorldPos,
                            nodePos,
                            initialSnoutDir,
                            0f,
                            includeCargoSphere,
                            ignoreDynamicBlockers,
                            out RemanenciaGroundTraversalCheckResult startCheck))
                    {
                        if (firstBlockingCollider == null)
                        {
                            firstBlockingCollider = startCheck.BlockingCollider;
                        }
                        continue;
                    }

                    entryHeading = startCheck.ExitSnoutDirXZ;
                }

                float entryDist = DistanceXZ(startWorldPos, nodePos);
                if (!dist.TryGetValue(startNodeId, out float existing) || entryDist < existing)
                {
                    dist[startNodeId] = entryDist;
                    nodeHeading[startNodeId] = entryHeading;
                }
            }

            while (true)
            {
                string currentId = null;
                float bestCost = float.PositiveInfinity;
                int bestOrder = int.MaxValue;

                foreach (KeyValuePair<string, float> kvp in dist)
                {
                    if (visited.Contains(kvp.Key)) continue;
                    int order = graph.GetNodeOrder(kvp.Key);
                    if (kvp.Value < bestCost - 1e-5f ||
                        (Mathf.Abs(kvp.Value - bestCost) <= 1e-5f && order < bestOrder))
                    {
                        bestCost = kvp.Value;
                        bestOrder = order;
                        currentId = kvp.Key;
                    }
                }

                if (currentId == null)
                {
                    break;
                }

                visited.Add(currentId);

                if (!graph.TryGetNode(currentId, out RemanenciaFaunaRouteNode currentNode))
                {
                    continue;
                }

                Vector3 currentPos = new Vector3(currentNode.Position.x, startWorldPos.y, currentNode.Position.z);
                Vector3 currentHeading = nodeHeading.TryGetValue(currentId, out Vector3 curHeadingVal)
                    ? curHeadingVal
                    : initialSnoutDir;

                IReadOnlyList<RemanenciaFaunaRouteEdge> edges = graph.GetOutgoingEdges(currentId);
                for (int i = 0; i < edges.Count; i++)
                {
                    RemanenciaFaunaRouteEdge edge = edges[i];
                    if (isCarry && !edge.AllowsCarryGait)
                    {
                        continue;
                    }
                    if (visited.Contains(edge.ToNodeId))
                    {
                        continue;
                    }
                    if (!graph.TryGetNode(edge.ToNodeId, out RemanenciaFaunaRouteNode toNode))
                    {
                        continue;
                    }

                    Vector3 toPos = new Vector3(toNode.Position.x, startWorldPos.y, toNode.Position.z);
                    Vector3 arrivalHeading = currentHeading;
                    if (collisionValidator != null)
                    {
                        if (!collisionValidator.ValidateGroundSegment(
                                currentPos,
                                toPos,
                                currentHeading,
                                edge.MaxHeadingErrorDeg,
                                includeCargoSphere,
                                ignoreDynamicBlockers,
                                out RemanenciaGroundTraversalCheckResult edgeCheck))
                        {
                            if (firstBlockingCollider == null)
                            {
                                firstBlockingCollider = edgeCheck.BlockingCollider;
                            }
                            continue;
                        }

                        arrivalHeading = edgeCheck.ExitSnoutDirXZ;
                    }

                    float candidate = bestCost + edge.Cost;
                    bool isBetter = !dist.TryGetValue(edge.ToNodeId, out float existing) ||
                                    candidate < existing - 1e-5f ||
                                    (Mathf.Abs(candidate - existing) <= 1e-5f &&
                                     prevNode.TryGetValue(edge.ToNodeId, out string existingPrev) &&
                                     graph.GetNodeOrder(currentId) < graph.GetNodeOrder(existingPrev));
                    if (isBetter)
                    {
                        dist[edge.ToNodeId] = candidate;
                        prevNode[edge.ToNodeId] = currentId;
                        prevEdge[edge.ToNodeId] = edge;
                        nodeHeading[edge.ToNodeId] = arrivalHeading;
                    }
                }
            }

            // Pick best physically reachable exit node in targetZone
            string bestTargetNodeId = null;
            float bestTotal = float.PositiveInfinity;
            int bestTargetOrder = int.MaxValue;

            for (int i = 0; i < targetZone.NodeIds.Count; i++)
            {
                string tid = targetZone.NodeIds[i];
                if (!dist.TryGetValue(tid, out float pathCost)) continue;
                if (!graph.TryGetNode(tid, out RemanenciaFaunaRouteNode node)) continue;

                Vector3 nodePos = new Vector3(node.Position.x, startWorldPos.y, node.Position.z);
                if (collisionValidator != null)
                {
                    Vector3 entryHeading = nodeHeading.TryGetValue(tid, out Vector3 exitH)
                        ? exitH
                        : initialSnoutDir;
                    if (!collisionValidator.ValidateGroundSegment(
                            nodePos,
                            groundedTarget,
                            entryHeading,
                            0f,
                            includeCargoSphere,
                            ignoreDynamicBlockers,
                            out RemanenciaGroundTraversalCheckResult exitCheck,
                            followingClimbWaypoint))
                    {
                        if (firstBlockingCollider == null)
                        {
                            firstBlockingCollider = exitCheck.BlockingCollider;
                        }
                        continue;
                    }
                }

                float total = pathCost + DistanceXZ(nodePos, groundedTarget);
                int order = graph.GetNodeOrder(tid);
                if (total < bestTotal - 1e-5f ||
                    (Mathf.Abs(total - bestTotal) <= 1e-5f && order < bestTargetOrder))
                {
                    bestTotal = total;
                    bestTargetOrder = order;
                    bestTargetNodeId = tid;
                }
            }

            if (bestTargetNodeId == null)
            {
                if (firstBlockingCollider != null)
                {
                    result = new RemanenciaRoutePlanResult(
                        false,
                        RemanenciaRoutePlanFailureReason.PhysicallyBlocked,
                        $"All candidate ground routes from zone '{startZone.Id}' to '{targetZone.Id}' in '{graph.GraphName}' are physically blocked (blocker='{firstBlockingCollider.name}', carry={isCarry}).",
                        startZone.Id,
                        targetZone.Id,
                        null,
                        float.PositiveInfinity,
                        firstBlockingCollider);
                    return false;
                }

                result = new RemanenciaRoutePlanResult(
                    false,
                    RemanenciaRoutePlanFailureReason.NoConnectedGraphPath,
                    $"No connected path from zone '{startZone.Id}' to '{targetZone.Id}' in '{graph.GraphName}' (carry={isCarry}).",
                    startZone.Id,
                    targetZone.Id,
                    null,
                    float.PositiveInfinity,
                    null);
                return false;
            }

            // Reconstruct ordered node sequence & incoming per-edge heading limits
            var nodeChain = new List<(RemanenciaFaunaRouteNode node, float maxHeadingDeg)>();
            string cursor = bestTargetNodeId;
            while (cursor != null && graph.TryGetNode(cursor, out RemanenciaFaunaRouteNode cursorNode))
            {
                float headingLimit = prevEdge.TryGetValue(cursor, out RemanenciaFaunaRouteEdge inEdge)
                    ? inEdge.MaxHeadingErrorDeg
                    : 0f;
                nodeChain.Add((cursorNode, headingLimit));
                cursor = prevNode.TryGetValue(cursor, out string parent) ? parent : null;
            }
            nodeChain.Reverse();

            List<RemanenciaCreatureWaypoint> waypoints = BuildWaypointsFromChain(
                nodeChain,
                startWorldPos,
                groundedTarget,
                gait,
                WaypointDeduplicationEpsilon);

            // Ensure waypoint deduplication never introduces a corner clip when a collision validator is active.
            if (collisionValidator != null &&
                !ValidateEmittedWaypoints(
                    collisionValidator,
                    startWorldPos,
                    initialSnoutDir,
                    waypoints,
                    includeCargoSphere,
                    ignoreDynamicBlockers,
                    followingClimbWaypoint,
                    out RemanenciaGroundTraversalCheckResult finalCheck))
            {
                List<RemanenciaCreatureWaypoint> exactWaypoints = BuildWaypointsFromChain(
                    nodeChain,
                    startWorldPos,
                    groundedTarget,
                    gait,
                    ExactDuplicateEpsilon);

                if (ValidateEmittedWaypoints(
                        collisionValidator,
                        startWorldPos,
                        initialSnoutDir,
                        exactWaypoints,
                        includeCargoSphere,
                        ignoreDynamicBlockers,
                        followingClimbWaypoint,
                        out finalCheck))
                {
                    waypoints = exactWaypoints;
                }
                else
                {
                    Collider blocker = finalCheck.BlockingCollider != null
                        ? finalCheck.BlockingCollider
                        : firstBlockingCollider;
                    result = new RemanenciaRoutePlanResult(
                        false,
                        RemanenciaRoutePlanFailureReason.PhysicallyBlocked,
                        $"Reconstructed ground route from '{startZone.Id}' to '{targetZone.Id}' failed final PhysX validation (blocker='{(blocker != null ? blocker.name : "unknown")}').",
                        startZone.Id,
                        targetZone.Id,
                        null,
                        float.PositiveInfinity,
                        blocker);
                    return false;
                }
            }

            result = new RemanenciaRoutePlanResult(
                true,
                RemanenciaRoutePlanFailureReason.None,
                string.Empty,
                startZone.Id,
                targetZone.Id,
                waypoints,
                bestTotal,
                null);
            return true;
        }

        private static List<RemanenciaCreatureWaypoint> BuildWaypointsFromChain(
            List<(RemanenciaFaunaRouteNode node, float maxHeadingDeg)> nodeChain,
            Vector3 startWorldPos,
            Vector3 groundedTarget,
            RemanenciaCreatureGait gait,
            float dedupEpsilon)
        {
            var waypoints = new List<RemanenciaCreatureWaypoint>(nodeChain.Count + 1);
            for (int i = 0; i < nodeChain.Count; i++)
            {
                Vector3 wpPos = new Vector3(nodeChain[i].node.Position.x, startWorldPos.y, nodeChain[i].node.Position.z);
                float maxHeading = nodeChain[i].maxHeadingDeg;

                // Skip starting node if creature is already standing on it (unless it carries a strict passage limit)
                if (waypoints.Count == 0 && DistanceXZ(startWorldPos, wpPos) <= dedupEpsilon && maxHeading <= 0f)
                {
                    continue;
                }

                // Deduplicate consecutive identical positions, preserving stricter heading limit
                if (waypoints.Count > 0 && DistanceXZ(waypoints[waypoints.Count - 1].position, wpPos) <= dedupEpsilon)
                {
                    if (maxHeading > 0f)
                    {
                        RemanenciaCreatureWaypoint existing = waypoints[waypoints.Count - 1];
                        existing.maxHeadingErrorDeg = existing.maxHeadingErrorDeg > 0f
                            ? Mathf.Min(existing.maxHeadingErrorDeg, maxHeading)
                            : maxHeading;
                        waypoints[waypoints.Count - 1] = existing;
                    }
                    continue;
                }

                waypoints.Add(RemanenciaCreatureWaypoint.Ground(wpPos, gait, maxHeading));
            }

            // Always end with the exact requested final destination
            if (waypoints.Count == 0 || DistanceXZ(waypoints[waypoints.Count - 1].position, groundedTarget) > dedupEpsilon)
            {
                waypoints.Add(RemanenciaCreatureWaypoint.Ground(groundedTarget, gait, 0f));
            }
            else
            {
                RemanenciaCreatureWaypoint last = waypoints[waypoints.Count - 1];
                last.position = groundedTarget;
                waypoints[waypoints.Count - 1] = last;
            }

            return waypoints;
        }

        private static bool ValidateEmittedWaypoints(
            RemanenciaCreatureLocomotionMotor collisionValidator,
            Vector3 startWorldPos,
            Vector3 initialSnoutDir,
            List<RemanenciaCreatureWaypoint> waypoints,
            bool includeCargoSphere,
            bool ignoreDynamicBlockers,
            RemanenciaCreatureWaypoint? followingClimbWaypoint,
            out RemanenciaGroundTraversalCheckResult checkResult)
        {
            if (followingClimbWaypoint.HasValue && followingClimbWaypoint.Value.isClimb)
            {
                var withClimb = new List<RemanenciaCreatureWaypoint>(waypoints.Count + 1);
                withClimb.AddRange(waypoints);
                withClimb.Add(followingClimbWaypoint.Value);
                return collisionValidator.ValidateGroundRoute(
                    startWorldPos,
                    initialSnoutDir,
                    withClimb,
                    includeCargoSphere,
                    ignoreDynamicBlockers,
                    out checkResult);
            }

            return collisionValidator.ValidateGroundRoute(
                startWorldPos,
                initialSnoutDir,
                waypoints,
                includeCargoSphere,
                ignoreDynamicBlockers,
                out checkResult);
        }

        private static float DistanceXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        /// <summary>
        /// Returns true if the XZ projection of <paramref name="point"/> lies within
        /// <paramref name="blockingRadius"/> of the segment [<paramref name="a"/>, <paramref name="b"/>].
        /// </summary>
        public static bool IsPointBlockingSegmentXZ(Vector3 point, Vector3 a, Vector3 b, float blockingRadius)
        {
            float abx = b.x - a.x;
            float abz = b.z - a.z;
            float abLenSq = (abx * abx) + (abz * abz);
            float t = abLenSq > 1e-6f
                ? Mathf.Clamp01((((point.x - a.x) * abx) + ((point.z - a.z) * abz)) / abLenSq)
                : 0f;
            float cx = a.x + (abx * t);
            float cz = a.z + (abz * t);
            float dx = point.x - cx;
            float dz = point.z - cz;
            return ((dx * dx) + (dz * dz)) <= (blockingRadius * blockingRadius);
        }

        /// <summary>
        /// Evaluates 3D passage occupancy using the player's actual collider world Bounds.
        /// Rejects players on vertically separated floors (no vertical overlap with the passage).
        /// </summary>
        public static bool IsBoundsBlockingSegment3D(
            Bounds playerBounds,
            Vector3 a,
            Vector3 b,
            float clearancePadding,
            float passageHeight = 1.85f)
        {
            float segMinY = Mathf.Min(a.y, b.y);
            float segMaxY = Mathf.Max(a.y, b.y) + passageHeight;
            if (playerBounds.max.y < segMinY || playerBounds.min.y > segMaxY)
            {
                return false;
            }

            float playerHorizontalRadius = Mathf.Max(playerBounds.extents.x, playerBounds.extents.z);
            return IsPointBlockingSegmentXZ(playerBounds.center, a, b, playerHorizontalRadius + clearancePadding);
        }

        /// <summary>
        /// Evaluates genuine player-caused spatial cornering (07.52C / 07.52C.2) on the given route graph.
        /// Returns true ONLY when a valid cargo-compatible baseline route exists AND the player's
        /// physical collider bounds occupy a passage segment along that route on the same floor level.
        /// Static navigation failure (missing graph, unreachable target, cargo mismatch) returns false.
        /// </summary>
        public static bool EvaluatePlayerCornering(
            RemanenciaFaunaRouteGraph graph,
            Vector3 startWorldPos,
            Vector3 targetWorldPos,
            Bounds playerBounds,
            float clearancePadding,
            bool requireCarryCompatible,
            out string diagnostic)
        {
            return EvaluatePlayerCornering(
                graph,
                startWorldPos,
                targetWorldPos,
                playerBounds,
                clearancePadding,
                requireCarryCompatible,
                out diagnostic,
                verticalTransition: null);
        }

        public static bool EvaluatePlayerCornering(
            RemanenciaFaunaRouteGraph graph,
            Vector3 startWorldPos,
            Vector3 targetWorldPos,
            Bounds playerBounds,
            float clearancePadding,
            bool requireCarryCompatible,
            out string diagnostic,
            RemanenciaVerticalTransition? verticalTransition)
        {
            diagnostic = string.Empty;
            if (graph == null)
            {
                diagnostic = "Missing route graph (static failure, not cornering).";
                return false;
            }

            if (!TryBuildMultiFloorRoute(
                    graph,
                    startWorldPos,
                    targetWorldPos,
                    requireCarryCompatible ? RemanenciaCreatureGait.Carry : RemanenciaCreatureGait.Walk,
                    out RemanenciaRoutePlanResult baseline,
                    requireCarryCompatible: requireCarryCompatible,
                    verticalTransition: verticalTransition) ||
                !baseline.Success ||
                baseline.Waypoints == null ||
                baseline.Waypoints.Count == 0)
            {
                diagnostic = $"No baseline cargo-compatible route ({baseline.FailureReason}). Static failure, not cornering.";
                return false;
            }

            Vector3 prev = startWorldPos;
            for (int i = 0; i < baseline.Waypoints.Count; i++)
            {
                Vector3 next = baseline.Waypoints[i].position;
                if (IsBoundsBlockingSegment3D(playerBounds, prev, next, clearancePadding))
                {
                    diagnostic = $"Player collider physically blocks escape leg {i} ({prev.x:F2},{prev.y:F2},{prev.z:F2} -> {next.x:F2},{next.y:F2},{next.z:F2}).";
                    return true;
                }
                prev = next;
            }

            diagnostic = "Baseline cargo-compatible route remains physically unblocked by player.";
            return false;
        }

        /// <summary>
        /// Point-radius compatibility overload (07.52C). Constructs a vertical bounds centered at
        /// <paramref name="playerWorldPos"/> so vertical separation is still enforced.
        /// </summary>
        public static bool EvaluatePlayerCornering(
            RemanenciaFaunaRouteGraph graph,
            Vector3 startWorldPos,
            Vector3 targetWorldPos,
            Vector3 playerWorldPos,
            float blockingRadius,
            bool requireCarryCompatible,
            out string diagnostic)
        {
            var syntheticBounds = new Bounds(
                playerWorldPos + Vector3.up * 0.9f,
                new Vector3(blockingRadius * 2f, 1.8f, blockingRadius * 2f));
            return EvaluatePlayerCornering(
                graph,
                startWorldPos,
                targetWorldPos,
                syntheticBounds,
                clearancePadding: 0f,
                requireCarryCompatible: requireCarryCompatible,
                out diagnostic);
        }
    }
}
