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
    }

    public readonly struct RemanenciaRoutePlanResult
    {
        public bool Success { get; }
        public RemanenciaRoutePlanFailureReason FailureReason { get; }
        public string DiagnosticMessage { get; }
        public string StartZoneId { get; }
        public string TargetZoneId { get; }
        public List<RemanenciaCreatureWaypoint> Waypoints { get; }

        public RemanenciaRoutePlanResult(
            bool success,
            RemanenciaRoutePlanFailureReason failureReason,
            string diagnosticMessage,
            string startZoneId,
            string targetZoneId,
            List<RemanenciaCreatureWaypoint> waypoints)
        {
            Success = success;
            FailureReason = failureReason;
            DiagnosticMessage = diagnosticMessage ?? string.Empty;
            StartZoneId = startZoneId ?? string.Empty;
            TargetZoneId = targetZoneId ?? string.Empty;
            Waypoints = waypoints;
        }
    }

    /// <summary>
    /// Stateless, deterministic ground route planner over a composition-injected RemanenciaFaunaRouteGraph.
    /// Explicitly resolves zone membership and refuses to fabricate wall-crossing direct routes
    /// when start or target lies outside mapped zones or in disconnected regions.
    /// </summary>
    public static class RemanenciaFaunaRoutePlanner
    {
        private const float WaypointDeduplicationEpsilon = 0.08f;
        private const float MaxFloorMismatchTolerance = 0.75f;

        public static bool TryBuildGroundRoute(
            RemanenciaFaunaRouteGraph graph,
            Vector3 startWorldPos,
            Vector3 targetWorldPos,
            RemanenciaCreatureGait gait,
            out RemanenciaRoutePlanResult result,
            bool requireCarryCompatible = false)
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

            // Same convex/unobstructed non-portal room zone: direct ground segment is valid.
            if (string.Equals(startZone.Id, targetZone.Id, StringComparison.Ordinal) && !startZone.IsPortalThreshold)
            {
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
                    direct);
                return true;
            }

            bool isCarry = requireCarryCompatible || gait == RemanenciaCreatureGait.Carry;

            // Deterministic Dijkstra across all nodes in startZone to all nodes in targetZone,
            // weighted by entry distance + graph edge distances + exit distance.
            var dist = new Dictionary<string, float>(StringComparer.Ordinal);
            var prevNode = new Dictionary<string, string>(StringComparer.Ordinal);
            var prevEdge = new Dictionary<string, RemanenciaFaunaRouteEdge>(StringComparer.Ordinal);
            var visited = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < startZone.NodeIds.Count; i++)
            {
                string startNodeId = startZone.NodeIds[i];
                if (!graph.TryGetNode(startNodeId, out RemanenciaFaunaRouteNode node)) continue;
                float entryDist = DistanceXZ(startWorldPos, node.Position);
                if (!dist.TryGetValue(startNodeId, out float existing) || entryDist < existing)
                {
                    dist[startNodeId] = entryDist;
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

                    float candidate = bestCost + edge.Cost;
                    if (!dist.TryGetValue(edge.ToNodeId, out float existing) || candidate < existing - 1e-5f)
                    {
                        dist[edge.ToNodeId] = candidate;
                        prevNode[edge.ToNodeId] = currentId;
                        prevEdge[edge.ToNodeId] = edge;
                    }
                }
            }

            // Pick best reachable exit node in targetZone
            string bestTargetNodeId = null;
            float bestTotal = float.PositiveInfinity;
            int bestTargetOrder = int.MaxValue;

            for (int i = 0; i < targetZone.NodeIds.Count; i++)
            {
                string tid = targetZone.NodeIds[i];
                if (!dist.TryGetValue(tid, out float pathCost)) continue;
                if (!graph.TryGetNode(tid, out RemanenciaFaunaRouteNode node)) continue;
                float total = pathCost + DistanceXZ(node.Position, groundedTarget);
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
                result = new RemanenciaRoutePlanResult(
                    false,
                    RemanenciaRoutePlanFailureReason.NoConnectedGraphPath,
                    $"No connected path from zone '{startZone.Id}' to '{targetZone.Id}' in '{graph.GraphName}' (carry={isCarry}).",
                    startZone.Id,
                    targetZone.Id,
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

            var waypoints = new List<RemanenciaCreatureWaypoint>(nodeChain.Count + 1);
            for (int i = 0; i < nodeChain.Count; i++)
            {
                Vector3 wpPos = new Vector3(nodeChain[i].node.Position.x, startWorldPos.y, nodeChain[i].node.Position.z);
                float maxHeading = nodeChain[i].maxHeadingDeg;

                // Skip starting node if creature is already standing on it (unless it carries a strict passage limit)
                if (waypoints.Count == 0 && DistanceXZ(startWorldPos, wpPos) <= WaypointDeduplicationEpsilon && maxHeading <= 0f)
                {
                    continue;
                }

                // Deduplicate consecutive identical positions, preserving stricter heading limit
                if (waypoints.Count > 0 && DistanceXZ(waypoints[waypoints.Count - 1].position, wpPos) <= WaypointDeduplicationEpsilon)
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
            if (waypoints.Count == 0 || DistanceXZ(waypoints[waypoints.Count - 1].position, groundedTarget) > WaypointDeduplicationEpsilon)
            {
                waypoints.Add(RemanenciaCreatureWaypoint.Ground(groundedTarget, gait, 0f));
            }
            else
            {
                RemanenciaCreatureWaypoint last = waypoints[waypoints.Count - 1];
                last.position = groundedTarget;
                waypoints[waypoints.Count - 1] = last;
            }

            result = new RemanenciaRoutePlanResult(
                true,
                RemanenciaRoutePlanFailureReason.None,
                string.Empty,
                startZone.Id,
                targetZone.Id,
                waypoints);
            return true;
        }

        private static float DistanceXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }
    }
}
