using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum RemanenciaFaunaVariantKind
    {
        Male = 0,
        Female = 1,
    }

    /// <summary>
    /// Axis-aligned horizontal navigation zone on a single floor elevation.
    /// Positions resolve deterministically to zones before graph attachment; positions outside all
    /// mapped zones are never implicitly bridged across walls.
    /// </summary>
    public sealed class RemanenciaFaunaNavigationZone
    {
        public string Id { get; }
        public float MinX { get; }
        public float MaxX { get; }
        public float MinZ { get; }
        public float MaxZ { get; }
        public float FloorY { get; }
        public float FloorYTolerance { get; }
        public bool IsPortalThreshold { get; }
        public IReadOnlyList<string> NodeIds => _nodeIds;

        private readonly List<string> _nodeIds = new List<string>();

        public RemanenciaFaunaNavigationZone(
            string id,
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float floorY,
            float floorYTolerance = 0.75f,
            bool isPortalThreshold = false)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            MinX = Mathf.Min(minX, maxX);
            MaxX = Mathf.Max(minX, maxX);
            MinZ = Mathf.Min(minZ, maxZ);
            MaxZ = Mathf.Max(minZ, maxZ);
            FloorY = floorY;
            FloorYTolerance = Mathf.Max(0.10f, floorYTolerance);
            IsPortalThreshold = isPortalThreshold;
        }

        public void AddNodeId(string nodeId)
        {
            if (!string.IsNullOrEmpty(nodeId) && !_nodeIds.Contains(nodeId))
            {
                _nodeIds.Add(nodeId);
            }
        }

        public bool Contains(Vector3 worldPos, float horizontalMargin = 0f)
        {
            if (Mathf.Abs(worldPos.y - FloorY) > FloorYTolerance)
            {
                return false;
            }

            return worldPos.x >= MinX - horizontalMargin &&
                   worldPos.x <= MaxX + horizontalMargin &&
                   worldPos.z >= MinZ - horizontalMargin &&
                   worldPos.z <= MaxZ + horizontalMargin;
        }
    }

    public sealed class RemanenciaFaunaRouteNode
    {
        public string Id { get; }
        public string ZoneId { get; }
        public Vector3 Position { get; }
        public bool AllowAmbientDestination { get; }

        public RemanenciaFaunaRouteNode(string id, string zoneId, Vector3 position, bool allowAmbientDestination = true)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            ZoneId = zoneId ?? throw new ArgumentNullException(nameof(zoneId));
            Position = position;
            AllowAmbientDestination = allowAmbientDestination;
        }
    }

    public sealed class RemanenciaFaunaRouteEdge
    {
        public string FromNodeId { get; }
        public string ToNodeId { get; }
        public float Cost { get; }
        public float MaxHeadingErrorDeg { get; }
        public bool AllowsCarryGait { get; }

        public RemanenciaFaunaRouteEdge(
            string fromNodeId,
            string toNodeId,
            float cost,
            float maxHeadingErrorDeg = 0f,
            bool allowsCarryGait = true)
        {
            FromNodeId = fromNodeId;
            ToNodeId = toNodeId;
            Cost = Mathf.Max(0.01f, cost);
            MaxHeadingErrorDeg = Mathf.Max(0f, maxHeadingErrorDeg);
            AllowsCarryGait = allowsCarryGait;
        }
    }

    /// <summary>
    /// Explicit, composition-injected ground navigation graph for a Remanencia fauna variant.
    /// Production BackroomsLevel1Scene graphs and BehaviorLab graphs are constructed separately
    /// so BehaviorLab never inherits detours around production-only architecture.
    /// </summary>
    public sealed class RemanenciaFaunaRouteGraph
    {
        // Conservative per-passage alignment tolerances validated offline from FBX 3D hulls,
        // carried-fragment cargo sphere, organic breach bore contours, and 0.015 m skin width.
        public const float MaleMP1MaxHeadingErrorDeg = 15.0f;
        public const float FemaleFP1MaxHeadingErrorDeg = 5.0f;
        public const float FemaleFP2MaxHeadingErrorDeg = 6.0f;
        public const float FemaleFP3MaxHeadingErrorDeg = 5.0f;
        public const float StandardDoorwayMaxHeadingErrorDeg = 20.0f;
        public const float FemaleBreachStagingOffset = 0.630f;

        public string GraphName { get; }
        public RemanenciaFaunaVariantKind Variant { get; }

        private readonly List<RemanenciaFaunaNavigationZone> _zones = new List<RemanenciaFaunaNavigationZone>();
        private readonly Dictionary<string, RemanenciaFaunaNavigationZone> _zoneMap = new Dictionary<string, RemanenciaFaunaNavigationZone>(StringComparer.Ordinal);
        private readonly List<RemanenciaFaunaRouteNode> _nodes = new List<RemanenciaFaunaRouteNode>();
        private readonly Dictionary<string, RemanenciaFaunaRouteNode> _nodeMap = new Dictionary<string, RemanenciaFaunaRouteNode>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _nodeOrder = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<RemanenciaFaunaRouteEdge>> _adjacency = new Dictionary<string, List<RemanenciaFaunaRouteEdge>>(StringComparer.Ordinal);

        public IReadOnlyList<RemanenciaFaunaNavigationZone> Zones => _zones;
        public IReadOnlyList<RemanenciaFaunaRouteNode> Nodes => _nodes;

        public RemanenciaFaunaRouteGraph(string graphName, RemanenciaFaunaVariantKind variant)
        {
            GraphName = string.IsNullOrWhiteSpace(graphName) ? "UnnamedFaunaGraph" : graphName;
            Variant = variant;
        }

        public RemanenciaFaunaNavigationZone AddZone(
            string id,
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float floorY,
            float floorYTolerance = 0.75f,
            bool isPortalThreshold = false)
        {
            var zone = new RemanenciaFaunaNavigationZone(id, minX, maxX, minZ, maxZ, floorY, floorYTolerance, isPortalThreshold);
            _zones.Add(zone);
            _zoneMap[id] = zone;
            return zone;
        }

        public RemanenciaFaunaRouteNode AddNode(string id, string zoneId, Vector3 worldPos, bool allowAmbientDestination = true)
        {
            if (!_zoneMap.TryGetValue(zoneId, out RemanenciaFaunaNavigationZone zone))
            {
                throw new InvalidOperationException($"Zone '{zoneId}' does not exist in graph '{GraphName}'.");
            }

            bool effectiveAllowAmbientDestination = allowAmbientDestination && !zone.IsPortalThreshold;
            var node = new RemanenciaFaunaRouteNode(id, zoneId, worldPos, effectiveAllowAmbientDestination);
            _nodeOrder[id] = _nodes.Count;
            _nodes.Add(node);
            _nodeMap[id] = node;
            _adjacency[id] = new List<RemanenciaFaunaRouteEdge>();
            zone.AddNodeId(id);
            return node;
        }

        public void AddBidirectionalEdge(
            string nodeA,
            string nodeB,
            float maxHeadingErrorDeg = 0f,
            bool allowsCarryGait = true)
        {
            if (!_nodeMap.TryGetValue(nodeA, out RemanenciaFaunaRouteNode a) ||
                !_nodeMap.TryGetValue(nodeB, out RemanenciaFaunaRouteNode b))
            {
                throw new InvalidOperationException($"Cannot connect missing nodes '{nodeA}' <-> '{nodeB}' in graph '{GraphName}'.");
            }

            float cost = Vector2.Distance(
                new Vector2(a.Position.x, a.Position.z),
                new Vector2(b.Position.x, b.Position.z));
            _adjacency[nodeA].Add(new RemanenciaFaunaRouteEdge(nodeA, nodeB, cost, maxHeadingErrorDeg, allowsCarryGait));
            _adjacency[nodeB].Add(new RemanenciaFaunaRouteEdge(nodeB, nodeA, cost, maxHeadingErrorDeg, allowsCarryGait));
        }

        public bool TryGetNode(string nodeId, out RemanenciaFaunaRouteNode node)
        {
            return _nodeMap.TryGetValue(nodeId, out node);
        }

        public int GetNodeOrder(string nodeId)
        {
            return _nodeOrder.TryGetValue(nodeId, out int idx) ? idx : int.MaxValue;
        }

        public bool TryGetZone(string zoneId, out RemanenciaFaunaNavigationZone zone)
        {
            return _zoneMap.TryGetValue(zoneId, out zone);
        }

        public IReadOnlyList<RemanenciaFaunaRouteEdge> GetOutgoingEdges(string nodeId)
        {
            return _adjacency.TryGetValue(nodeId, out List<RemanenciaFaunaRouteEdge> edges)
                ? edges
                : Array.Empty<RemanenciaFaunaRouteEdge>();
        }

        /// <summary>
        /// Resolves a world position to its explicit navigation zone.
        /// Prefers non-portal room zones first, then explicit portal threshold zones,
        /// and never falls back to a distant zone across a wall.
        /// </summary>
        public RemanenciaFaunaNavigationZone ResolveZone(Vector3 worldPos)
        {
            for (int i = 0; i < _zones.Count; i++)
            {
                if (!_zones[i].IsPortalThreshold && _zones[i].Contains(worldPos, 0f))
                {
                    return _zones[i];
                }
            }

            for (int i = 0; i < _zones.Count; i++)
            {
                if (_zones[i].IsPortalThreshold && _zones[i].Contains(worldPos, 0f))
                {
                    return _zones[i];
                }
            }

            // Tight 0.05 m boundary epsilon for positions sitting directly on a zone seam
            for (int i = 0; i < _zones.Count; i++)
            {
                if (_zones[i].Contains(worldPos, 0.05f))
                {
                    return _zones[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Explicit Production Male ground graph for BackroomsLevel1Scene.unity (Y = -50.00).
        /// Derived anchor-relatively from the bound habitat anchors so coordinate shifts are preserved
        /// while avoiding LowBlockworkStub, MidColumn, UnfinishedBayWallE, WorkshopWallW, and M-P1 jambs.
        /// </summary>
        public static RemanenciaFaunaRouteGraph CreateProductionMaleGraph(RemanenciaCreatureHabitatAnchors anchors)
        {
            if (anchors == null || !anchors.IsMaleComplete)
            {
                return null;
            }

            Vector3 den = anchors.MaleDenUnfinishedBay.position;
            Vector3 terr = anchors.MaleTerritoryUnfinishedBay.position;
            Vector3 spine = anchors.MalePatrolServiceSpine.position;
            Vector3 shop = anchors.MalePatrolMaintenanceWorkshop.position;
            Vector3 m1 = anchors.MalePassageM1.position;
            float y = den.y;

            // Anchor-relative origin matching BackroomsLevel1Scene offset (-20, -50, +20)
            // Production MaleDen = (-25.20, -50.00, 15.20) -> origin = (-20, -50, +20)
            Vector3 origin = den - new Vector3(-5.20f, 0f, -4.80f);
            Vector3 P(float lx, float lz) => new Vector3(origin.x + lx, y, origin.z + lz);

            var g = new RemanenciaFaunaRouteGraph("Production_Male_BackroomsLevel1", RemanenciaFaunaVariantKind.Male);

            // Ground zones partitioned strictly by actual BackroomsLevel1Scene wall colliders:
            //   LowBlockworkStub: X[-4.49,-4.31] Z[-7.00,-4.40]
            //   MidColumn:        X[-4.61,-4.19] Z[-2.61,-2.19]
            //   UnfinishedWallE:  X[-1.82,-1.60] doorway Z[-3.40,-1.40]
            //   WorkshopWallW:    X[+0.60,+0.82] doorway Z[-3.80,-2.40]
            //   M-P1 Divider:     Z[+0.89,+1.11] breach  X[-3.90,-3.30]
            g.AddZone("Male_Unfinished_SW", origin.x - 7.00f, origin.x - 4.50f, origin.z - 7.00f, origin.z - 2.15f, y);
            g.AddZone("Male_Unfinished_SE", origin.x - 4.30f, origin.x - 1.82f, origin.z - 7.00f, origin.z - 2.20f, y);
            g.AddZone("Male_Unfinished_North", origin.x - 7.00f, origin.x - 1.82f, origin.z - 2.25f, origin.z + 0.89f, y);
            g.AddZone("Male_Portal_MP1", origin.x - 4.10f, origin.x - 3.10f, origin.z + 0.55f, origin.z + 1.45f, y, isPortalThreshold: true);
            g.AddZone("Male_ElecMech", origin.x - 5.74f, origin.x - 1.82f, origin.z + 1.11f, origin.z + 8.40f, y);
            g.AddZone("Male_Portal_UnfinEastDoor", origin.x - 2.15f, origin.x - 1.25f, origin.z - 3.35f, origin.z - 1.45f, y, isPortalThreshold: true);
            g.AddZone("Male_ServiceSpine", origin.x - 1.60f, origin.x + 0.60f, origin.z - 7.00f, origin.z + 1.90f, y);
            g.AddZone("Male_Portal_WorkshopDoor", origin.x + 0.25f, origin.x + 1.15f, origin.z - 3.75f, origin.z - 2.45f, y, isPortalThreshold: true);
            g.AddZone("Male_MaintenanceWorkshop", origin.x + 0.82f, origin.x + 3.87f, origin.z - 6.30f, origin.z - 0.72f, y);

            // Nodes (verified offline >= 193 mm clearance against all ground colliders)
            g.AddNode("MaleDen", "Male_Unfinished_SW", den);
            g.AddNode("Unfin_WestLane", "Male_Unfinished_SW", P(-5.20f, -2.40f));
            g.AddNode("Unfin_NorthClear", "Male_Unfinished_North", P(-5.20f, -1.40f));
            g.AddNode("MaleTerritory", "Male_Unfinished_North", terr);
            g.AddNode("Unfin_CenterNorth", "Male_Unfinished_North", P(-3.60f, -1.20f));
            g.AddNode("Unfin_SE_Clear", "Male_Unfinished_SE", P(-3.10f, -3.50f));
            g.AddNode("Unfin_EastDoorW", "Male_Unfinished_North", P(-2.40f, -2.00f));
            g.AddNode("Unfin_EastDoorMid", "Male_Portal_UnfinEastDoor", P(-1.71f, -2.40f));
            g.AddNode("Unfin_EastDoorE", "Male_ServiceSpine", P(-1.00f, -2.40f));
            g.AddNode("ServiceSpine", "Male_ServiceSpine", spine);
            g.AddNode("Workshop_DoorW", "Male_ServiceSpine", P(0.00f, -3.10f));
            g.AddNode("Workshop_DoorMid", "Male_Portal_WorkshopDoor", P(0.71f, -3.10f));
            g.AddNode("Workshop_DoorE", "Male_MaintenanceWorkshop", P(1.40f, -3.10f));
            g.AddNode("MaintenanceWorkshop", "Male_MaintenanceWorkshop", shop);

            g.AddNode("M1_South", "Male_Unfinished_North", new Vector3(m1.x, y, m1.z - 0.60f));
            g.AddNode("M1_Center", "Male_Portal_MP1", new Vector3(m1.x, y, m1.z), allowAmbientDestination: false);
            g.AddNode("M1_North", "Male_ElecMech", new Vector3(m1.x, y, m1.z + 0.60f));

            // Edges
            g.AddBidirectionalEdge("MaleDen", "Unfin_WestLane");
            g.AddBidirectionalEdge("Unfin_WestLane", "Unfin_NorthClear");
            g.AddBidirectionalEdge("Unfin_NorthClear", "MaleTerritory");
            g.AddBidirectionalEdge("MaleTerritory", "Unfin_CenterNorth");
            g.AddBidirectionalEdge("Unfin_CenterNorth", "M1_South");
            g.AddBidirectionalEdge("Unfin_CenterNorth", "Unfin_EastDoorW");
            g.AddBidirectionalEdge("MaleTerritory", "Unfin_EastDoorW");
            g.AddBidirectionalEdge("Unfin_SE_Clear", "Unfin_EastDoorW");
            g.AddBidirectionalEdge("Unfin_EastDoorW", "Unfin_EastDoorMid", StandardDoorwayMaxHeadingErrorDeg);
            g.AddBidirectionalEdge("Unfin_EastDoorMid", "Unfin_EastDoorE", StandardDoorwayMaxHeadingErrorDeg);
            g.AddBidirectionalEdge("Unfin_EastDoorE", "ServiceSpine");
            g.AddBidirectionalEdge("Unfin_EastDoorE", "Workshop_DoorW");
            g.AddBidirectionalEdge("ServiceSpine", "Workshop_DoorW");
            g.AddBidirectionalEdge("Workshop_DoorW", "Workshop_DoorMid", StandardDoorwayMaxHeadingErrorDeg);
            g.AddBidirectionalEdge("Workshop_DoorMid", "Workshop_DoorE", StandardDoorwayMaxHeadingErrorDeg);
            g.AddBidirectionalEdge("Workshop_DoorE", "MaintenanceWorkshop");

            g.AddBidirectionalEdge("M1_South", "M1_Center", MaleMP1MaxHeadingErrorDeg);
            g.AddBidirectionalEdge("M1_Center", "M1_North", MaleMP1MaxHeadingErrorDeg);

            return g;
        }

        /// <summary>
        /// Explicit Production Female ground + upper-floor route graph for BackroomsLevel1Scene.unity.
        /// External targets (ProductionDenCachePoint, LinenForagingPoint, ScavengedFragment_01)
        /// are resolved dynamically into their containing zones without altering the 13 protected anchors.
        /// </summary>
        public static RemanenciaFaunaRouteGraph CreateProductionFemaleGraph(RemanenciaCreatureHabitatAnchors anchors)
        {
            if (anchors == null || !anchors.IsFemaleComplete)
            {
                return null;
            }

            Vector3 den = anchors.FemaleDenSupplyStorage.position;
            Vector3 linen = anchors.FemaleHideoutLinen.position;
            Vector3 chaseBase = anchors.FemaleChaseBottomPosition;
            Vector3 f1 = anchors.FemalePassageF1.position;
            Vector3 chaseTop = anchors.FemaleChaseTopPosition;
            Vector3 r201 = anchors.FemaleHideoutRoom201.position;
            Vector3 f2 = anchors.FemalePassageF2.position;
            Vector3 f3 = anchors.FemalePassageF3.position;
            Vector3 r203 = anchors.FemaleHideoutRoom203.position;
            float gy = den.y;
            float uy = r201.y;

            Vector3 origin = den - new Vector3(2.50f, 0f, 6.80f);

            var g = new RemanenciaFaunaRouteGraph("Production_Female_BackroomsLevel1", RemanenciaFaunaVariantKind.Female);

            // Ground floor zones (Y = -50.00)
            //   SupplyStorage: west of F-P1 divider (X <= -16.13), north of AlcoveNibE (Z >= 26.08), south of FloorCurbN (Z <= 27.77)
            //   Includes FemaleDen (-17.50, 26.80) and ProductionDenCachePoint (-18.35, 27.15)
            g.AddZone("Female_SupplyStorage", origin.x + 0.82f, origin.x + 3.87f, origin.z + 6.08f, origin.z + 7.77f, gy);
            g.AddZone("Female_SupplyStorage_South", origin.x + 0.82f, origin.x + 2.55f, origin.z + 2.12f, origin.z + 6.08f, gy);
            g.AddZone("Female_Portal_FP1", f1.x - 0.60f, f1.x + 0.60f, f1.z - 0.35f, f1.z + 0.35f, gy, isPortalThreshold: true);
            //   LinenWing: east of F-P1 divider (X >= -15.87), west of LinenWallE (X <= -12.11), north of UtilityLinenPass (Z >= 23.51)
            //   Includes FemaleHideout_Linen (-14.50, 26.10), ChaseBase (-15.30, 25.10), LinenForagingPoint (-13.45, 24.85), ScavengedFragment_01 (-12.75, 24.30)
            g.AddZone("Female_LinenWing", origin.x + 4.13f, origin.x + 7.89f, origin.z + 3.51f, origin.z + 8.69f, gy);
            //   07.52A.3: Linen Room East doorway threshold (X = -12.00, Z = 26.10) connecting to North Wing Maintenance Corridor
            g.AddZone("Female_Portal_LinenEast", origin.x + 7.65f, origin.x + 8.35f, origin.z + 5.50f, origin.z + 6.70f, gy, isPortalThreshold: true);
            //   North Wing Maintenance Corridor containing Hotel_Evidence_RiemannRemains (-10.10, -50.00, 22.10)
            g.AddZone("Female_MaintenanceCorridor", origin.x + 8.11f, origin.x + 11.40f, origin.z - 1.00f, origin.z + 8.69f, gy);

            // Upper floor zones (Y = -46.40)
            //   Room 201 west of BathSidePier (X <= -13.60), north of F-P2 (Z >= 24.30)
            g.AddZone("Female_Upper_Room201", origin.x + 4.13f, origin.x + 6.40f, origin.z + 4.30f, origin.z + 8.69f, uy);
            g.AddZone("Female_Portal_FP2", f2.x - 0.35f, f2.x + 0.35f, f2.z - 0.60f, f2.z + 0.60f, uy, isPortalThreshold: true);
            g.AddZone("Female_Upper_Room202", origin.x + 4.13f, origin.x + 6.50f, origin.z - 0.20f, origin.z + 4.08f, uy);
            g.AddZone("Female_Portal_FP3", f3.x - 0.35f, f3.x + 0.35f, f3.z - 0.60f, f3.z + 0.60f, uy, isPortalThreshold: true);
            g.AddZone("Female_Upper_Room203", origin.x + 4.13f, origin.x + 6.50f, origin.z - 5.00f, origin.z - 0.42f, uy);

            // Ground nodes
            g.AddNode("FemaleDen", "Female_SupplyStorage", den);
            g.AddNode("Storage_SouthClear", "Female_SupplyStorage_South", new Vector3(origin.x + 1.80f, gy, origin.z + 5.20f));
            g.AddNode("F1_West", "Female_SupplyStorage", new Vector3(f1.x - FemaleBreachStagingOffset, gy, f1.z));
            g.AddNode("F1_Center", "Female_Portal_FP1", new Vector3(f1.x, gy, f1.z), allowAmbientDestination: false);
            g.AddNode("F1_East", "Female_LinenWing", new Vector3(f1.x + FemaleBreachStagingOffset, gy, f1.z));
            g.AddNode("LinenHideout", "Female_LinenWing", linen);
            g.AddNode("ChaseBase", "Female_LinenWing", new Vector3(chaseBase.x, gy, chaseBase.z));
            // 07.52A.3: Linen Room East doorway -> North Wing Maintenance Corridor nodes
            g.AddNode("LinenEast_West", "Female_LinenWing", new Vector3(origin.x + 7.35f, gy, origin.z + 6.10f));
            g.AddNode("LinenEast_Mid", "Female_Portal_LinenEast", new Vector3(origin.x + 8.00f, gy, origin.z + 6.10f));
            g.AddNode("LinenEast_East", "Female_MaintenanceCorridor", new Vector3(origin.x + 8.70f, gy, origin.z + 6.10f));
            g.AddNode("MaintCorr_North", "Female_MaintenanceCorridor", new Vector3(origin.x + 9.90f, gy, origin.z + 6.10f));
            g.AddNode("MaintCorr_RemainsApproach", "Female_MaintenanceCorridor", new Vector3(origin.x + 9.90f, gy, origin.z + 2.10f), allowAmbientDestination: false);

            // Ground edges (F-P1 requires strict 5.0 deg alignment for both empty and carrying envelopes)
            g.AddBidirectionalEdge("FemaleDen", "Storage_SouthClear");
            g.AddBidirectionalEdge("FemaleDen", "F1_West");
            g.AddBidirectionalEdge("F1_West", "F1_Center", FemaleFP1MaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("F1_Center", "F1_East", FemaleFP1MaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("F1_East", "LinenHideout");
            g.AddBidirectionalEdge("F1_East", "ChaseBase");
            g.AddBidirectionalEdge("LinenHideout", "ChaseBase");
            g.AddBidirectionalEdge("LinenHideout", "LinenEast_West");
            g.AddBidirectionalEdge("LinenEast_West", "LinenEast_Mid", StandardDoorwayMaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("LinenEast_Mid", "LinenEast_East", StandardDoorwayMaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("LinenEast_East", "MaintCorr_North");
            g.AddBidirectionalEdge("MaintCorr_North", "MaintCorr_RemainsApproach");

            // Upper floor nodes
            g.AddNode("ChaseTop", "Female_Upper_Room201", new Vector3(chaseTop.x, uy, chaseTop.z));
            g.AddNode("Room201", "Female_Upper_Room201", r201);
            g.AddNode("F2_North", "Female_Upper_Room201", new Vector3(f2.x, uy, f2.z + FemaleBreachStagingOffset));
            g.AddNode("F2_Center", "Female_Portal_FP2", new Vector3(f2.x, uy, f2.z), allowAmbientDestination: false);
            g.AddNode("F2_South", "Female_Upper_Room202", new Vector3(f2.x, uy, f2.z - FemaleBreachStagingOffset));
            g.AddNode("F3_North", "Female_Upper_Room202", new Vector3(f3.x, uy, f3.z + FemaleBreachStagingOffset));
            g.AddNode("F3_Center", "Female_Portal_FP3", new Vector3(f3.x, uy, f3.z), allowAmbientDestination: false);
            g.AddNode("F3_South", "Female_Upper_Room203", new Vector3(f3.x, uy, f3.z - FemaleBreachStagingOffset));
            g.AddNode("Room203", "Female_Upper_Room203", r203);

            // Upper floor edges (ground and upper remain strictly disconnected for ground routing; F-R1 uses ClimbTo)
            g.AddBidirectionalEdge("ChaseTop", "Room201");
            g.AddBidirectionalEdge("ChaseTop", "F2_North");
            g.AddBidirectionalEdge("Room201", "F2_North");
            g.AddBidirectionalEdge("F2_North", "F2_Center", FemaleFP2MaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("F2_Center", "F2_South", FemaleFP2MaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("F2_South", "F3_North");
            g.AddBidirectionalEdge("F3_North", "F3_Center", FemaleFP3MaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("F3_Center", "F3_South", FemaleFP3MaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("F3_South", "Room203");

            return g;
        }

        /// <summary>
        /// Minimal BehaviorLab Male graph matching RemanenciaCreatureBehaviorBuilder's simplified scene:
        /// only models the M-P1 north divider at Z = MalePassageM1.z with zero production-only wall detours.
        /// </summary>
        public static RemanenciaFaunaRouteGraph CreateBehaviorLabMaleGraph(RemanenciaCreatureHabitatAnchors anchors)
        {
            if (anchors == null || !anchors.IsMaleComplete)
            {
                return null;
            }

            Vector3 den = anchors.MaleDenUnfinishedBay.position;
            Vector3 terr = anchors.MaleTerritoryUnfinishedBay.position;
            Vector3 spine = anchors.MalePatrolServiceSpine.position;
            Vector3 shop = anchors.MalePatrolMaintenanceWorkshop.position;
            Vector3 m1 = anchors.MalePassageM1.position;
            float y = den.y;

            var g = new RemanenciaFaunaRouteGraph("BehaviorLab_Male", RemanenciaFaunaVariantKind.Male);

            g.AddZone("Lab_Male_South", m1.x - 4.00f, m1.x + 11.60f, m1.z - 7.50f, m1.z - 0.12f, y);
            g.AddZone("Lab_Portal_MP1", m1.x - 0.45f, m1.x + 0.45f, m1.z - 0.56f, m1.z + 0.56f, y, isPortalThreshold: true);
            g.AddZone("Lab_Male_North", m1.x - 4.00f, m1.x + 6.00f, m1.z + 0.12f, m1.z + 8.60f, y);

            g.AddNode("Lab_MaleDen", "Lab_Male_South", den);
            g.AddNode("Lab_MaleTerritory", "Lab_Male_South", terr);
            g.AddNode("Lab_ServiceSpine", "Lab_Male_South", spine);
            g.AddNode("Lab_Workshop", "Lab_Male_South", shop);
            g.AddNode("Lab_M1_South", "Lab_Male_South", new Vector3(m1.x, y, m1.z - 0.55f));
            g.AddNode("Lab_M1_Center", "Lab_Portal_MP1", new Vector3(m1.x, y, m1.z));
            g.AddNode("Lab_M1_North", "Lab_Male_North", new Vector3(m1.x, y, m1.z + 0.55f));

            g.AddBidirectionalEdge("Lab_MaleDen", "Lab_MaleTerritory");
            g.AddBidirectionalEdge("Lab_MaleTerritory", "Lab_ServiceSpine");
            g.AddBidirectionalEdge("Lab_ServiceSpine", "Lab_Workshop");
            g.AddBidirectionalEdge("Lab_MaleTerritory", "Lab_M1_South");
            g.AddBidirectionalEdge("Lab_M1_South", "Lab_M1_Center", MaleMP1MaxHeadingErrorDeg);
            g.AddBidirectionalEdge("Lab_M1_Center", "Lab_M1_North", MaleMP1MaxHeadingErrorDeg);

            return g;
        }

        /// <summary>
        /// Minimal BehaviorLab Female graph matching RemanenciaCreatureBehaviorBuilder's simplified scene:
        /// models F-P1 ground divider (including west foraging points & cache) and F-P2 / F-P3 upper dividers.
        /// </summary>
        public static RemanenciaFaunaRouteGraph CreateBehaviorLabFemaleGraph(RemanenciaCreatureHabitatAnchors anchors)
        {
            if (anchors == null || !anchors.IsFemaleComplete)
            {
                return null;
            }

            Vector3 den = anchors.FemaleDenSupplyStorage.position;
            Vector3 linen = anchors.FemaleHideoutLinen.position;
            Vector3 chaseBase = anchors.FemaleChaseBottomPosition;
            Vector3 f1 = anchors.FemalePassageF1.position;
            Vector3 chaseTop = anchors.FemaleChaseTopPosition;
            Vector3 r201 = anchors.FemaleHideoutRoom201.position;
            Vector3 f2 = anchors.FemalePassageF2.position;
            Vector3 f3 = anchors.FemalePassageF3.position;
            Vector3 r203 = anchors.FemaleHideoutRoom203.position;
            float gy = den.y;
            float uy = r201.y;

            var g = new RemanenciaFaunaRouteGraph("BehaviorLab_Female", RemanenciaFaunaVariantKind.Female);

            // Ground: Supply Storage / West open lab slab (covers Lab foraging points at X[-0.60..+1.10], Z[+2.80..+5.40]) vs Linen East of F-P1
            g.AddZone("Lab_Female_West", f1.x - 11.60f, f1.x - 0.12f, f1.z - 5.60f, f1.z + 2.85f, gy);
            g.AddZone("Lab_Portal_FP1", f1.x - 0.60f, f1.x + 0.60f, f1.z - 0.35f, f1.z + 0.35f, gy, isPortalThreshold: true);
            g.AddZone("Lab_Female_East", f1.x + 0.12f, f1.x + 4.00f, f1.z - 2.55f, f1.z + 2.85f, gy);

            // Upper floor
            g.AddZone("Lab_Upper_Room201", f2.x - 1.70f, f2.x + 2.10f, f2.z + 0.11f, f2.z + 3.41f, uy);
            g.AddZone("Lab_Portal_FP2", f2.x - 0.35f, f2.x + 0.35f, f2.z - 0.60f, f2.z + 0.60f, uy, isPortalThreshold: true);
            g.AddZone("Lab_Upper_Room202", f2.x - 1.70f, f2.x + 2.10f, f3.z + 0.11f, f2.z - 0.11f, uy);
            g.AddZone("Lab_Portal_FP3", f3.x - 0.35f, f3.x + 0.35f, f3.z - 0.60f, f3.z + 0.60f, uy, isPortalThreshold: true);
            g.AddZone("Lab_Upper_Room203", f3.x - 1.70f, f3.x + 2.10f, f3.z - 3.49f, f3.z - 0.11f, uy);

            g.AddNode("Lab_FemaleDen", "Lab_Female_West", den);
            g.AddNode("Lab_F1_West", "Lab_Female_West", new Vector3(f1.x - FemaleBreachStagingOffset, gy, f1.z));
            g.AddNode("Lab_F1_Center", "Lab_Portal_FP1", new Vector3(f1.x, gy, f1.z));
            g.AddNode("Lab_F1_East", "Lab_Female_East", new Vector3(f1.x + FemaleBreachStagingOffset, gy, f1.z));
            g.AddNode("Lab_LinenHideout", "Lab_Female_East", linen);
            g.AddNode("Lab_ChaseBase", "Lab_Female_East", new Vector3(chaseBase.x, gy, chaseBase.z));

            g.AddBidirectionalEdge("Lab_FemaleDen", "Lab_F1_West");
            g.AddBidirectionalEdge("Lab_F1_West", "Lab_F1_Center", FemaleFP1MaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("Lab_F1_Center", "Lab_F1_East", FemaleFP1MaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("Lab_F1_East", "Lab_LinenHideout");
            g.AddBidirectionalEdge("Lab_F1_East", "Lab_ChaseBase");
            g.AddBidirectionalEdge("Lab_LinenHideout", "Lab_ChaseBase");

            g.AddNode("Lab_ChaseTop", "Lab_Upper_Room201", new Vector3(chaseTop.x, uy, chaseTop.z));
            g.AddNode("Lab_Room201", "Lab_Upper_Room201", r201);
            g.AddNode("Lab_F2_North", "Lab_Upper_Room201", new Vector3(f2.x, uy, f2.z + FemaleBreachStagingOffset));
            g.AddNode("Lab_F2_Center", "Lab_Portal_FP2", new Vector3(f2.x, uy, f2.z));
            g.AddNode("Lab_F2_South", "Lab_Upper_Room202", new Vector3(f2.x, uy, f2.z - FemaleBreachStagingOffset));
            g.AddNode("Lab_F3_North", "Lab_Upper_Room202", new Vector3(f3.x, uy, f3.z + FemaleBreachStagingOffset));
            g.AddNode("Lab_F3_Center", "Lab_Portal_FP3", new Vector3(f3.x, uy, f3.z));
            g.AddNode("Lab_F3_South", "Lab_Upper_Room203", new Vector3(f3.x, uy, f3.z - FemaleBreachStagingOffset));
            g.AddNode("Lab_Room203", "Lab_Upper_Room203", r203);

            g.AddBidirectionalEdge("Lab_ChaseTop", "Lab_Room201");
            g.AddBidirectionalEdge("Lab_ChaseTop", "Lab_F2_North");
            g.AddBidirectionalEdge("Lab_Room201", "Lab_F2_North");
            g.AddBidirectionalEdge("Lab_F2_North", "Lab_F2_Center", FemaleFP2MaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("Lab_F2_Center", "Lab_F2_South", FemaleFP2MaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("Lab_F2_South", "Lab_F3_North");
            g.AddBidirectionalEdge("Lab_F3_North", "Lab_F3_Center", FemaleFP3MaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("Lab_F3_Center", "Lab_F3_South", FemaleFP3MaxHeadingErrorDeg, allowsCarryGait: true);
            g.AddBidirectionalEdge("Lab_F3_South", "Lab_Room203");

            return g;
        }
    }
}
