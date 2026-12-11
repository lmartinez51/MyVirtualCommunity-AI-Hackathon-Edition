using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public class SewerTunnelTests
    {
        private const string ScenePath = SewerTunnelBuilder.ScenePath;

        // Route profile (mirrors SewerTunnelBuilder; the tests verify the built
        // geometry matches this design spec).
        private const float GardeniasZ = 28.00f;
        private const float NorthRampStartZ = 28.80f;
        private const float EntranceFloorY = -3.20f;
        private const float DeepFloorY = -7.85f;
        private const float ExitFloorY = 0.00f;
        private const float RampDownEndZ = 53.00f;
        private const float DeepEndZ = 450.00f;
        private const float AscentEndZ = 571.00f;
        private const float UnderpassSlabY = -5.35f;

        private static float FloorYAt(float z)
        {
            if (z <= NorthRampStartZ) return EntranceFloorY;
            if (z <= RampDownEndZ)
                return Mathf.Lerp(EntranceFloorY, DeepFloorY, (z - NorthRampStartZ) / (RampDownEndZ - NorthRampStartZ));
            if (z <= DeepEndZ) return DeepFloorY;
            return Mathf.Lerp(DeepFloorY, ExitFloorY, (z - DeepEndZ) / (AscentEndZ - DeepEndZ));
        }

        private static bool TryFloorHit(float x, float z, float topY, float bottomY, out float hitY)
        {
            Vector3 origin = new Vector3(x, topY, z);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, topY - bottomY, ~0, QueryTriggerInteraction.Ignore))
            {
                hitY = hit.point.y;
                return true;
            }
            hitY = float.NaN;
            return false;
        }

        private static bool TryCeilingHit(float x, float z, float bottomY, float topY, out float hitY)
        {
            Vector3 origin = new Vector3(x, bottomY, z);
            if (Physics.Raycast(origin, Vector3.up, out RaycastHit hit, topY - bottomY, ~0, QueryTriggerInteraction.Ignore))
            {
                hitY = hit.point.y;
                return true;
            }
            hitY = float.NaN;
            return false;
        }

        [Test]
        public void SewerTunnelScene_IsEnabledInBuildSettings()
        {
            bool found = false;
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (string.Equals(s.path, ScenePath, System.StringComparison.OrdinalIgnoreCase))
                {
                    found = true;
                    Assert.IsTrue(s.enabled, "SewerTunnelScene must be enabled in Build Settings.");
                }
            }
            Assert.IsTrue(found, "SewerTunnelScene must be listed in Build Settings.");

            bool inWindowsBuilder = false;
            foreach (string s in WindowsStandaloneBuilder.BuildScenes)
            {
                if (string.Equals(s, ScenePath, System.StringComparison.OrdinalIgnoreCase))
                {
                    inWindowsBuilder = true;
                    break;
                }
            }
            Assert.IsTrue(inWindowsBuilder, "SewerTunnelScene must be included in WindowsStandaloneBuilder.BuildScenes.");
        }

        [Test]
        public void SewerTunnel_Migrate_CreatesRootIdempotently()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            SewerTunnelBuilder.MigrateInOpenScene(scene);
            GameObject root = GameObject.Find(SewerTunnelBuilder.TunnelRootName);
            Assert.IsNotNull(root, "SewerTunnel_Root missing after migrate.");

            // A second migrate must not duplicate the root.
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            int count = 0;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == SewerTunnelBuilder.TunnelRootName) count++;
            }
            Assert.AreEqual(1, count, "Migrate must be idempotent: exactly one SewerTunnel_Root.");
        }

        [Test]
        public void SewerTunnel_Hardening_CriticalEmissiveMaterialsRetainEmission()
        {
            // Local re-serialization can silently drop the _EMISSION keyword (and/or
            // zero the _EmissionColor) — it happened twice to the vault LED. The
            // helper re-affirms all 8 critical emissive materials and persists the
            // repair to disk; this test only VERIFIES what the helper did. It must
            // NOT re-enable the keyword itself, or it would hide the drift it
            // exists to catch.
            CriticalEmissiveMaterialsHardening.EnsureCriticalEmissiveMaterials();

            Assert.AreEqual(8, CriticalEmissiveMaterialsHardening.CriticalMaterialPaths.Length,
                "The critical emissive materials list must hold exactly 8 materials.");

            foreach (string path in CriticalEmissiveMaterialsHardening.CriticalMaterialPaths)
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                Assert.IsNotNull(mat, $"Critical emissive material missing: {path}");
                Assert.IsTrue(mat.IsKeywordEnabled("_EMISSION"),
                    $"_EMISSION keyword lost on {path} (local re-serialization drift).");
                Assert.IsTrue(mat.HasProperty("_EmissionColor"),
                    $"{path} has no _EmissionColor property.");
                Color emission = mat.GetColor("_EmissionColor");
                Assert.Greater(emission.r + emission.g + emission.b, 0.01f,
                    $"_EmissionColor is black on {path} (local re-serialization drift).");
            }
        }

        [Test]
        public void SewerTunnel_Phase1_GeometrySpansFullRoute()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);

            Transform geo = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry")?.transform;
            Assert.IsNotNull(geo, "Tunnel_Geometry missing after migrate.");
            Transform eastLeg = geo.Find("Tunnel_EastLeg");
            Transform northLeg = geo.Find("Tunnel_NorthLeg");
            Assert.IsNotNull(eastLeg, "Tunnel_EastLeg missing.");
            Assert.IsNotNull(northLeg, "Tunnel_NorthLeg missing.");

            // East leg: X 24 -> 41 (segments centred near both ends).
            Assert.GreaterOrEqual(eastLeg.childCount, 2, "East leg must have at least 2 segments.");
            float minEastX = float.MaxValue, maxEastX = float.MinValue;
            foreach (Transform seg in eastLeg)
            {
                minEastX = Mathf.Min(minEastX, seg.position.x);
                maxEastX = Mathf.Max(maxEastX, seg.position.x);
            }
            Assert.LessOrEqual(minEastX, 28f, "East leg must start near X = 24.");
            Assert.GreaterOrEqual(maxEastX, 37f, "East leg must reach near X = 41.");

            // North leg: Z 28 -> 571 (segments centred near both ends).
            Assert.GreaterOrEqual(northLeg.childCount, 90, "North leg must have at least 90 segments.");
            float minNorthZ = float.MaxValue, maxNorthZ = float.MinValue;
            foreach (Transform seg in northLeg)
            {
                minNorthZ = Mathf.Min(minNorthZ, seg.position.z);
                maxNorthZ = Mathf.Max(maxNorthZ, seg.position.z);
            }
            Assert.LessOrEqual(minNorthZ, 31f, "North leg must start near Z = 28.");
            Assert.GreaterOrEqual(maxNorthZ, 568f, "North leg must reach near Z = 571.");

            // North end is closed with the Phase 4 placeholder bulkhead.
            Assert.IsNotNull(geo.Find("Tunnel_NorthEnd_Bulkhead_Phase4Exit"),
                "North end bulkhead (Phase 4 exit placeholder) missing.");
        }

        [Test]
        public void SewerTunnel_Phase1_FloorDepthMatchesProfile()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            Physics.SyncTransforms();

            // Entrance (Z = 28): floor at Y ~ -3.20.
            Assert.IsTrue(TryFloorHit(41f, 28f, -2.20f, -4.20f, out float hitEntrance),
                "No floor found at the tunnel entrance (X = 41, Z = 28).");
            Assert.AreEqual(-3.20f, hitEntrance, 0.06f, "Entrance floor must be at Y ~ -3.20.");

            // Deep section (Z = 100): floor at Y ~ -7.85.
            Assert.IsTrue(TryFloorHit(41f, 100f, -6.85f, -8.85f, out float hitDeep),
                "No floor found in the deep section (X = 41, Z = 100).");
            Assert.AreEqual(-7.85f, hitDeep, 0.06f, "Deep floor must be at Y ~ -7.85.");
        }

        [Test]
        public void SewerTunnel_Phase1_FloorIsContinuous()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            Physics.SyncTransforms();

            // Sample the centreline every 5 m; a downward ray from inside the tunnel
            // must hit the floor at every sample (no gaps, no void). The hit may be up
            // to 0.50 m above the floor: steps, the wheelbarrow, sacks, rubble and the
            // collapsed frame all sit ON the floor and the ray may hit them first.
            int checkedPoints = 0;
            for (float x = 25f; x <= 40f; x += 5f)
            {
                Assert.IsTrue(TryFloorHit(x, 28f, EntranceFloorY + 1.0f, EntranceFloorY - 1.0f, out float hitY),
                    $"Floor gap on the east leg at X = {x}.");
                Assert.GreaterOrEqual(hitY, EntranceFloorY - 0.05f, $"East leg floor too low (X = {x}).");
                Assert.LessOrEqual(hitY, EntranceFloorY + 0.50f, $"East leg floor too high or missing (X = {x}).");
                checkedPoints++;
            }
            for (float z = 30f; z <= 570f; z += 5f)
            {
                float floorY = FloorYAt(z);
                Assert.IsTrue(TryFloorHit(41f, z, floorY + 1.0f, floorY - 1.0f, out float hitY),
                    $"Floor gap on the north leg at Z = {z}.");
                Assert.GreaterOrEqual(hitY, floorY - 0.05f, $"North leg floor too low (Z = {z}).");
                Assert.LessOrEqual(hitY, floorY + 0.50f, $"North leg floor too high or missing (Z = {z}).");
                checkedPoints++;
            }
            Assert.GreaterOrEqual(checkedPoints, 100, "Continuity check must sample at least 100 points.");
        }

        [Test]
        public void SewerTunnel_Phase1_CrownClearsUnderpassSlab()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            Physics.SyncTransforms();

            // Under the Av. Abasolo underpass (Z 53-66) the crown must stay below the
            // slab (Y = -5.35). The design crown is -5.85 (50 cm below the slab).
            foreach (float z in new[] { 53f, 60f, 66f })
            {
                Assert.IsTrue(TryCeilingHit(41f, z, -7.0f, -4.0f, out float hitY),
                    $"No ceiling found under the underpass at Z = {z}.");
                Assert.Less(hitY, UnderpassSlabY, $"Crown at Z = {z} must stay below the underpass slab (Y = -5.35).");
                Assert.Greater(hitY, -6.20f, $"Crown at Z = {z} is implausibly low (Y = {hitY:F2}).");
            }
        }

        [Test]
        public void SewerTunnel_Phase1_AdjacentSegmentsAreNotCoplanar()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);

            Transform northLeg = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry/Tunnel_NorthLeg")?.transform;
            Assert.IsNotNull(northLeg, "Tunnel_NorthLeg missing.");

            // Group segments by sub-run prefix (NA ramp, NB deep, NC ascent); the
            // generator enforces a minimum width difference within each sub-run so
            // neighbouring faces are never coplanar (no z-fighting).
            var groups = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<Transform>>();
            foreach (Transform seg in northLeg)
            {
                string prefix = seg.name.Length >= 7 ? seg.name.Substring(0, 7) : seg.name;
                if (!groups.TryGetValue(prefix, out var list))
                {
                    list = new System.Collections.Generic.List<Transform>();
                    groups[prefix] = list;
                }
                list.Add(seg);
            }
            Assert.GreaterOrEqual(groups.Count, 3, "North leg must have the three sub-runs (NA, NB, NC).");

            int checkedPairs = 0;
            foreach (var kv in groups)
            {
                var segs = kv.Value;
                segs.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                for (int i = 1; i < segs.Count; i++)
                {
                    float wPrev = SegmentWidth(segs[i - 1]);
                    float wCur = SegmentWidth(segs[i]);
                    float hPrev = SegmentHeight(segs[i - 1]);
                    float hCur = SegmentHeight(segs[i]);
                    Assert.IsTrue(Mathf.Abs(wCur - wPrev) >= 0.01f || Mathf.Abs(hCur - hPrev) >= 0.01f,
                        $"Adjacent segments {segs[i - 1].name} and {segs[i].name} are coplanar " +
                        $"(width {wPrev:F3} vs {wCur:F3}, height {hPrev:F3} vs {hCur:F3}).");
                    checkedPairs++;
                }
            }
            Assert.GreaterOrEqual(checkedPairs, 90, "Must check at least 90 adjacent segment pairs.");
        }

        [Test]
        public void SewerTunnel_Phase1_CornerIsSealedWalkableAndHandrailTrimmed()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            Physics.SyncTransforms();

            Transform geo = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry")?.transform;
            Assert.IsNotNull(geo, "Tunnel_Geometry missing.");
            Transform corner = geo.Find("Tunnel_Corner_EastNorth");
            Assert.IsNotNull(corner, "Tunnel_Corner_EastNorth corner chamber missing.");

            // 1. Sealed corner envelope: east outer wall, south outer wall, and overhead ceiling
            // across the corner and pitched ramp transition must all hit solid geometry (zero void).
            Vector3 cornerCenterEye = new Vector3(41.0f, EntranceFloorY + 1.0f, GardeniasZ);
            Assert.IsTrue(Physics.Raycast(cornerCenterEye, Vector3.right, out RaycastHit eastHit, 2.0f, ~0, QueryTriggerInteraction.Ignore),
                "Void detected looking East inside the 90-degree corner.");
            Assert.GreaterOrEqual(eastHit.point.x, 41.65f, "East corner wall intrudes too far inward.");

            Assert.IsTrue(Physics.Raycast(cornerCenterEye, Vector3.back, out RaycastHit southHit, 2.0f, ~0, QueryTriggerInteraction.Ignore),
                "Void detected looking South inside the 90-degree corner.");
            Assert.LessOrEqual(southHit.point.z, 27.35f, "South corner wall intrudes too far inward.");

            foreach (float z in new[] { 27.5f, 28.0f, 28.8f, 29.15f, 29.5f })
            {
                float floorY = FloorYAt(z);
                Assert.IsTrue(TryCeilingHit(41.0f, z, floorY + 0.5f, floorY + 3.0f, out _),
                    $"Ceiling void detected at corner/ramp transition Z = {z:F2}.");
            }

            // 2. Walkable 90-degree turn: a player-sized capsule must pass smoothly from the
            // East leg around the corner and down the start of the North ramp with zero wall block.
            Vector3[] waypoints =
            {
                new Vector3(39.5f, EntranceFloorY, GardeniasZ),
                new Vector3(40.2f, EntranceFloorY, GardeniasZ),
                new Vector3(41.0f, EntranceFloorY, GardeniasZ),
                new Vector3(41.0f, EntranceFloorY, 28.8f),
                new Vector3(41.0f, FloorYAt(30.0f), 30.0f),
                new Vector3(41.0f, FloorYAt(32.0f), 32.0f),
            };
            const float playerRadius = 0.30f;
            foreach (Vector3 wp in waypoints)
            {
                Vector3 capBottom = wp + Vector3.up * (playerRadius + 0.16f);
                Vector3 capTop = wp + Vector3.up * (1.72f - playerRadius);
                bool blocked = Physics.CheckCapsule(capBottom, capTop, playerRadius, ~0, QueryTriggerInteraction.Ignore);
                Assert.IsFalse(blocked, $"Player capsule is blocked around the 90-degree turn at {wp}.");
            }

            // 3. Handrail must start inside the North ramp and never protrude into the 90-degree corner.
            Transform rail = geo.Find("Tunnel_RampSteps/Handrail_Rail");
            Assert.IsNotNull(rail, "Handrail_Rail missing.");
            MeshRenderer railMr = rail.GetComponent<MeshRenderer>();
            Assert.IsNotNull(railMr, "Handrail_Rail missing MeshRenderer.");
            Assert.GreaterOrEqual(railMr.bounds.min.z, 29.0f,
                $"Handrail_Rail protrudes into the 90-degree corner (min.z = {railMr.bounds.min.z:F2}).");

            // 4. Rudimentary clean walls: every segment stays within a tight +/-3 cm band around 1.60 m
            // (eliminating large trapezoidal wall shelves/protrusions while preserving anti-z-fighting).
            Transform northLeg = geo.Find("Tunnel_NorthLeg");
            Transform eastLeg = geo.Find("Tunnel_EastLeg");
            Assert.IsNotNull(northLeg);
            Assert.IsNotNull(eastLeg);
            foreach (Transform leg in new[] { eastLeg, northLeg })
            {
                foreach (Transform seg in leg)
                {
                    float w = SegmentWidth(seg);
                    Assert.LessOrEqual(Mathf.Abs(w - 1.60f), 0.03f,
                        $"Segment {seg.name} width {w:F3} m deviates too far from clean 1.60 m profile.");
                }
            }
        }

        [Test]
        public void SewerTunnel_Phase1_CavernShellsTexturesAndGeologicalZonesPresent()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);

            Transform geo = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry")?.transform;
            Assert.IsNotNull(geo, "Tunnel_Geometry missing.");

            Transform eastLeg = geo.Find("Tunnel_EastLeg");
            Transform northLeg = geo.Find("Tunnel_NorthLeg");
            Assert.IsNotNull(eastLeg);
            Assert.IsNotNull(northLeg);

            var distinctWallMaterials = new System.Collections.Generic.HashSet<Material>();
            int checkedSegments = 0;

            foreach (Transform leg in new[] { eastLeg, northLeg })
            {
                foreach (Transform seg in leg)
                {
                    Transform shell = seg.Find("CavernShell");
                    Assert.IsNotNull(shell, $"Segment {seg.name} missing sculpted CavernShell.");
                    Assert.IsNull(shell.GetComponent<Collider>(), $"CavernShell on {seg.name} must be visual-only (no collider).");

                    MeshFilter shellMf = shell.GetComponent<MeshFilter>();
                    Assert.IsNotNull(shellMf, $"CavernShell on {seg.name} missing MeshFilter.");
                    Assert.IsNotNull(shellMf.sharedMesh, $"CavernShell on {seg.name} missing sharedMesh.");
                    Assert.Greater(shellMf.sharedMesh.vertexCount, 100,
                        $"CavernShell on {seg.name} must be a sculpted organic mesh, not a primitive box.");

                    MeshRenderer shellMr = shell.GetComponent<MeshRenderer>();
                    Assert.IsNotNull(shellMr, $"CavernShell on {seg.name} missing MeshRenderer.");
                    Material mat = shellMr.sharedMaterial;
                    Assert.IsNotNull(mat, $"CavernShell on {seg.name} missing material.");
                    distinctWallMaterials.Add(mat);

                    Transform floor = seg.Find("CavernFloor");
                    Assert.IsNotNull(floor, $"Segment {seg.name} missing CavernFloor.");
                    Assert.IsNull(floor.GetComponent<Collider>(), $"CavernFloor on {seg.name} must be visual-only.");
                    checkedSegments++;
                }
            }

            Assert.GreaterOrEqual(checkedSegments, 95, "Expected sculpted cavern shells on all tunnel segments.");
            Assert.GreaterOrEqual(distinctWallMaterials.Count, 5,
                $"Expected at least 5 distinct geological zone/tone materials across the tunnel, got {distinctWallMaterials.Count}.");

            foreach (Material mat in distinctWallMaterials)
            {
                Assert.IsTrue(mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null,
                    $"Cavern material '{mat.name}' must bind a procedural Albedo texture (_BaseMap).");
                Assert.IsTrue(mat.HasProperty("_BumpMap") && mat.GetTexture("_BumpMap") != null,
                    $"Cavern material '{mat.name}' must bind a procedural Normal Map (_BumpMap).");
                Assert.IsTrue(mat.IsKeywordEnabled("_NORMALMAP"),
                    $"Cavern material '{mat.name}' must enable _NORMALMAP keyword.");
            }

            Transform cornerLining = geo.Find("Tunnel_Corner_EastNorth/Corner_CavernLining");
            Assert.IsNotNull(cornerLining, "90-degree corner missing sculpted Corner_CavernLining.");
            Assert.IsNotNull(cornerLining.GetComponent<MeshFilter>()?.sharedMesh, "Corner_CavernLining missing mesh.");

            Transform boulders = geo.Find("Tunnel_CavernBoulders");
            Assert.IsNotNull(boulders, "Tunnel_CavernBoulders missing.");
            Assert.GreaterOrEqual(boulders.childCount, 40,
                $"Expected at least 40 half-embedded subterranean boulders, got {boulders.childCount}.");
        }

        // Free width from the wall children: (east wall X - west wall X) - wall thickness.
        private static float SegmentWidth(Transform seg)
        {
            Transform west = seg.Find("Wall_West");
            Transform east = seg.Find("Wall_East");
            Assert.IsNotNull(west, $"Segment {seg.name} is missing Wall_West.");
            Assert.IsNotNull(east, $"Segment {seg.name} is missing Wall_East.");
            return (east.localPosition.x - west.localPosition.x) - SewerTunnelBuilder.WallThickness;
        }

        // Free height from the ceiling child: ceiling centre Y - half thickness.
        private static float SegmentHeight(Transform seg)
        {
            Transform ceil = seg.Find("Ceiling");
            Assert.IsNotNull(ceil, $"Segment {seg.name} is missing Ceiling.");
            return ceil.localPosition.y - SewerTunnelBuilder.CeilingThickness * 0.5f;
        }
    }
}
