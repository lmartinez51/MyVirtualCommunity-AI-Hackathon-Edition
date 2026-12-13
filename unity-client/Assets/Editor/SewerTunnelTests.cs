using System;
using System.Collections.Generic;
using System.IO;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.World;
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
        private const float ExitFloorY = SewerTunnelBuilder.ExitShaftFloorY;
        private const float RampDownEndZ = 53.00f;
        private const float DeepEndZ = 450.00f;
        private const float AscentEndZ = SewerTunnelBuilder.AscentEndZ;
        private const float UnderpassSlabY = -5.35f;

        private static float FloorYAt(float z)
        {
            if (z <= NorthRampStartZ) return EntranceFloorY;
            if (z <= RampDownEndZ)
                return Mathf.Lerp(EntranceFloorY, DeepFloorY, (z - NorthRampStartZ) / (RampDownEndZ - NorthRampStartZ));
            if (z <= DeepEndZ) return DeepFloorY;
            if (z >= AscentEndZ) return ExitFloorY;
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

            // North leg: Z 28 -> 565 (where clandestine tunnel meets El Paso storm-drain concrete wall).
            Assert.GreaterOrEqual(northLeg.childCount, 88, "North leg must have at least 88 segments.");
            float minNorthZ = float.MaxValue, maxNorthZ = float.MinValue;
            foreach (Transform seg in northLeg)
            {
                minNorthZ = Mathf.Min(minNorthZ, seg.position.z);
                maxNorthZ = Mathf.Max(maxNorthZ, seg.position.z);
            }
            Assert.LessOrEqual(minNorthZ, 31f, "North leg must start near Z = 28.");
            Assert.GreaterOrEqual(maxNorthZ, 561f, "North leg must reach the El Paso storm-drain concrete wall near Z = 565.");

            // Phase 4 replaces the old placeholder bulkhead with the El Paso exit shaft, manhole, and E 6th Ave surface.
            Assert.IsNull(geo.Find("Tunnel_NorthEnd_Bulkhead_Phase4Exit"),
                "Obsolete Phase 1 placeholder bulkhead must be removed once Phase 4 exit shaft is built.");
            Assert.IsNotNull(geo.Find("Tunnel_ExitShaft"),
                "Phase 4 Tunnel_ExitShaft missing.");
            Assert.IsNotNull(geo.Find("Manhole_ElPaso_E6thAve"),
                "Phase 4 Manhole_ElPaso_E6thAve missing.");
            Assert.IsNotNull(geo.Find("ElPaso_E6thAve_Surface"),
                "Phase 4 ElPaso_E6thAve_Surface missing.");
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

        [Test]
        public void SewerTunnel_Phase3_RestChamberExistsIsSealedWalkableAndFurnished()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            Physics.SyncTransforms();

            Transform geo = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry")?.transform;
            Assert.IsNotNull(geo, "Tunnel_Geometry missing.");

            Transform chamber = geo.Find("Tunnel_RestChamber");
            Assert.IsNotNull(chamber, "Phase 3 Tunnel_RestChamber missing.");
            Assert.AreEqual(SewerTunnelBuilder.RestChamberCenterX, chamber.position.x, 0.25f,
                "Rest chamber must be excavated on the West side of the tunnel (X ~ 38.05).");
            Assert.AreEqual(DeepFloorY, chamber.position.y, 0.05f,
                "Rest chamber floor must sit at DeepFloorY (-7.85).");
            Assert.AreEqual(SewerTunnelBuilder.RestChamberTargetZ, chamber.position.z, 3.5f,
                "Rest chamber must sit near Z ~ 300.");

            float cz = chamber.position.z;

            // Sealed floor, ceiling (safely below Rio Bravo riverbed Y ~ -4), and West/North/South walls.
            Assert.IsTrue(TryFloorHit(chamber.position.x, cz, DeepFloorY + 1.0f, DeepFloorY - 1.0f, out float floorHitY),
                "No solid floor found at center of Tunnel_RestChamber.");
            Assert.AreEqual(DeepFloorY, floorHitY, 0.06f, "Rest chamber floor height mismatch.");

            Assert.IsTrue(TryCeilingHit(chamber.position.x, cz, DeepFloorY + 0.5f, DeepFloorY + 3.5f, out float ceilHitY),
                "No solid ceiling found at center of Tunnel_RestChamber.");
            Assert.Less(ceilHitY, -4.5f, "Rest chamber ceiling must stay safely below the Rio Bravo riverbed.");
            Assert.Greater(ceilHitY - DeepFloorY, 2.0f, "Rest chamber must have > 2.0 m headroom.");

            Vector3 eye = new Vector3(chamber.position.x, DeepFloorY + 1.0f, cz);
            Assert.IsTrue(Physics.Raycast(eye, Vector3.left, 2.5f, ~0, QueryTriggerInteraction.Ignore),
                "Void detected looking West inside Tunnel_RestChamber.");
            Assert.IsTrue(Physics.Raycast(eye, Vector3.forward, 2.8f, ~0, QueryTriggerInteraction.Ignore),
                "Void detected looking North inside Tunnel_RestChamber.");
            Assert.IsTrue(Physics.Raycast(eye, Vector3.back, 2.8f, ~0, QueryTriggerInteraction.Ignore),
                "Void detected looking South inside Tunnel_RestChamber.");

            // Sculpted cavern lining inside chamber.
            Transform shell = chamber.Find("Chamber_CavernShell");
            Assert.IsNotNull(shell, "Chamber_CavernShell missing.");
            Assert.IsNull(shell.GetComponent<Collider>(), "Chamber_CavernShell must be visual-only.");
            Assert.Greater(shell.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount ?? 0, 100,
                "Chamber_CavernShell must be a sculpted organic mesh.");
            Assert.IsNotNull(chamber.Find("Chamber_CavernFloor"), "Chamber_CavernFloor missing.");

            // Walkable entry from main North tunnel (X = 41) through West portal into chamber center (X = 38.05).
            Vector3[] entryPath =
            {
                new Vector3(41.00f, DeepFloorY, cz),
                new Vector3(40.25f, DeepFloorY, cz),
                new Vector3(39.65f, DeepFloorY, cz),
                new Vector3(38.90f, DeepFloorY, cz),
                new Vector3(chamber.position.x, DeepFloorY, cz),
            };
            const float playerRadius = 0.28f;
            foreach (Vector3 wp in entryPath)
            {
                Vector3 capBot = wp + Vector3.up * (playerRadius + 0.12f);
                Vector3 capTop = wp + Vector3.up * (1.72f - playerRadius);
                Assert.IsFalse(Physics.CheckCapsule(capBot, capTop, playerRadius, ~0, QueryTriggerInteraction.Ignore),
                    $"Player capsule blocked entering Tunnel_RestChamber at {wp}.");
            }

            // Asymmetric lived-in chamber props & fuel cans.
            Assert.IsNotNull(chamber.Find("Chamber_Cot"), "Chamber_Cot missing.");
            Assert.IsNotNull(chamber.Find("Chamber_Table"), "Chamber_Table missing.");
            Assert.IsNotNull(chamber.Find("Chamber_Table/Table_Lamp"), "Table_Lamp missing.");
            Assert.IsNotNull(chamber.Find("Chamber_Table/Table_Candle/Candle_Flame"), "Table_Candle flame missing.");
            Assert.IsNotNull(chamber.Find("Chamber_Table/Table_HandMap"), "Table_HandMap missing.");
            Assert.IsNotNull(chamber.Find("Chamber_Table/Table_Radio"), "Table_Radio missing.");
            Assert.IsNotNull(chamber.Find("Chamber_Provisions"), "Chamber_Provisions missing.");
            Assert.IsNotNull(chamber.Find("Chamber_HangingClothes"), "Chamber_HangingClothes missing.");
            Assert.IsNotNull(chamber.Find("Chamber_Generator"), "Chamber_Generator missing.");

            SewerTunnelFuelCanInteractable[] fuelCans = chamber.GetComponentsInChildren<SewerTunnelFuelCanInteractable>(true);
            Assert.GreaterOrEqual(fuelCans.Length, 2, "Expected at least 2 interactive fuel cans in Tunnel_RestChamber.");
        }

        [Test]
        public void SewerTunnel_Phase3_LightingBudgetAndHangingBulbs()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);

            Transform geo = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry")?.transform;
            Assert.IsNotNull(geo, "Tunnel_Geometry missing.");

            Transform lighting = geo.Find("Tunnel_Lighting");
            Assert.IsNotNull(lighting, "Phase 3 Tunnel_Lighting missing.");

            int cableCount = 0;
            int bulbCount = 0;
            foreach (Transform child in lighting)
            {
                if (child.name.StartsWith("Cable_")) cableCount++;
                if (child.name.StartsWith("Bulb_")) bulbCount++;
            }
            Assert.GreaterOrEqual(cableCount, 20, $"Expected hanging ceiling cable spans along tunnel, got {cableCount}.");
            Assert.GreaterOrEqual(bulbCount, 20, $"Expected hanging bulbs every 15-20 m along tunnel, got {bulbCount}.");

            // Strict PointLight budget inside SewerTunnelScene: 6 to 8 real PointLights, non-shadow-casting.
            int pointLightCount = 0;
            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                foreach (Light l in rootGo.GetComponentsInChildren<Light>(true))
                {
                    if (l.type != LightType.Point) continue;
                    pointLightCount++;
                    Assert.AreEqual(LightShadows.None, l.shadows,
                        $"Tunnel PointLight '{l.gameObject.name}' must use LightShadows.None for performance.");
                }
            }
            Assert.GreaterOrEqual(pointLightCount, SewerTunnelBuilder.TunnelPointLightBudgetMin,
                $"Expected at least {SewerTunnelBuilder.TunnelPointLightBudgetMin} PointLights in SewerTunnelScene.");
            Assert.LessOrEqual(pointLightCount, SewerTunnelBuilder.TunnelPointLightBudgetMax,
                $"PointLight budget exceeded in SewerTunnelScene: {pointLightCount} > {SewerTunnelBuilder.TunnelPointLightBudgetMax}.");

            // Visible generator-to-tunnel power cabling & breaker/junction boxes must be present.
            Assert.IsNotNull(lighting.Find("Chamber_BreakerBox"), "Chamber_BreakerBox missing.");
            Assert.IsNotNull(lighting.Find("Chamber_JunctionBox"), "Chamber_JunctionBox missing.");
            Assert.IsNotNull(lighting.Find("Cable_Gen_PlugLead"), "Generator plug feeder cable missing.");
            Assert.IsNotNull(lighting.Find("Cable_Portal_TeeNorth"), "Northbound tunnel trunk cable tee missing.");
            Assert.IsNotNull(lighting.Find("Cable_Portal_TeeSouth"), "Southbound tunnel trunk cable tee missing.");

            SewerTunnelGeneratorController gen = geo.GetComponentInChildren<SewerTunnelGeneratorController>(true);
            Assert.IsNotNull(gen, "SewerTunnelGeneratorController missing.");
            Assert.AreEqual(pointLightCount, gen.poweredLights.Count,
                "All PointLights in SewerTunnelScene must be wired to SewerTunnelGeneratorController.");
            Assert.IsNotNull(gen.chamberLight, "Dedicated chamberLight missing.");
            Assert.AreEqual(pointLightCount - 1, gen.pooledTunnelLights.Count,
                "Remaining PointLights must form the dynamic proximity-pooled tunnel light pool.");
            Assert.GreaterOrEqual(gen.bulbSockets.Count, 20,
                "All tunnel hanging bulb sockets must be registered for coherent proximity lighting.");
            Assert.GreaterOrEqual(gen.CountBurnedOutBulbs(), 2,
                "Expected realistic burned-out dead bulbs along the tunnel.");
            Assert.IsNotNull(gen.bulbOffMaterial, "bulbOffMaterial missing.");
            Assert.IsNotNull(gen.bulbOnMaterial, "bulbOnMaterial missing.");
            Assert.IsNotNull(gen.bulbDeadMaterial, "bulbDeadMaterial missing.");
            Assert.IsTrue(gen.bulbOnMaterial.IsKeywordEnabled("_EMISSION"),
                "bulbOnMaterial must have _EMISSION enabled so working bulbs glow when powered.");

            // Proximity pool must reposition tunnel lights to follow player focus cleanly.
            Vector3 deepFocus = new Vector3(41f, DeepFloorY + 1.5f, 220f);
            gen.UpdatePooledLightsForFocus(deepFocus, 1f);
            float closestLightDist = float.MaxValue;
            foreach (Light pl in gen.pooledTunnelLights)
            {
                Assert.IsTrue(pl.enabled, "Pooled tunnel lights must be active while generator supplies power.");
                closestLightDist = Mathf.Min(closestLightDist, Vector3.Distance(pl.transform.position, deepFocus));
            }
            Assert.Less(closestLightDist, 20f,
                $"Closest pooled PointLight should illuminate the working bulb nearest player focus (was {closestLightDist:F1} m away).");
        }

        [Test]
        public void SewerTunnel_Phase3_GeneratorStateFuelBurnAndRefuel()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);

            Transform geo = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry")?.transform;
            Assert.IsNotNull(geo);
            SewerTunnelGeneratorController gen = geo.GetComponentInChildren<SewerTunnelGeneratorController>(true);
            Assert.IsNotNull(gen, "SewerTunnelGeneratorController missing.");
            SewerTunnelFuelCanInteractable[] cans = geo.GetComponentsInChildren<SewerTunnelFuelCanInteractable>(true);
            Assert.GreaterOrEqual(cans.Length, 2);

            // 1. Starts continuously powered ON by default with positive fuel; working bulbs glow while burned-out bulbs stay dead.
            Assert.IsTrue(gen.startRunning, "Generator must default to startRunning = true for continuous tunnel lighting.");
            Assert.IsFalse(gen.consumeFuelContinuously, "Default continuous mode must not drain fuel until enabled by narrative/gameplay.");
            Assert.IsTrue(gen.IsRunning, "Generator must start running after migrate.");
            Assert.IsTrue(gen.IsPowerSupplied);
            Assert.Greater(gen.CurrentFuel, 0f, "Generator must start with initial fuel.");
            foreach (Light l in gen.poweredLights) Assert.IsTrue(l.enabled, "Powered PointLights must be ON when running.");
            foreach (MeshRenderer mr in gen.poweredBulbRenderers)
            {
                Assert.AreEqual(gen.bulbOnMaterial, mr.sharedMaterial, "Working bulb renderers must glow when generator runs.");
                Assert.IsTrue(mr.sharedMaterial.IsKeywordEnabled("_EMISSION"), "Running bulb material must have _EMISSION enabled.");
            }
            int deadChecked = 0;
            foreach (var sock in gen.bulbSockets)
            {
                if (!sock.isBurnedOut) continue;
                Assert.AreEqual(gen.bulbDeadMaterial, sock.glassRenderer.sharedMaterial,
                    "Burned-out bulbs must stay dark/dead even when generator runs.");
                deadChecked++;
            }
            Assert.GreaterOrEqual(deadChecked, 2, "Expected burned-out bulbs verified.");

            // Continuous mode ticks without draining fuel.
            float fuelContinuousBefore = gen.CurrentFuel;
            gen.TickGenerator(60f);
            Assert.AreEqual(fuelContinuousBefore, gen.CurrentFuel, 0.001f, "Continuous power mode must not burn fuel.");

            // 2. Future narrative blackout API cuts all generator-fed tunnel lights immediately and auto-restores cleanly
            //    (while El Paso's independent municipal storm-drain cage lamp remains powered on its own grid).
            int expectedMunicipalLights = gen.CountIndependentMunicipalSockets();
            gen.TriggerNarrativeBlackout(autoRestoreAfterSeconds: 4.0f);
            Assert.IsFalse(gen.IsPowerSupplied, "Narrative blackout must cut tunnel power immediately.");
            Assert.IsFalse(gen.chamberLight.enabled, "Chamber light must turn OFF during narrative blackout.");
            int enabledDuringBlackout = 0;
            foreach (Light l in gen.poweredLights)
            {
                if (!l.enabled) continue;
                enabledDuringBlackout++;
                Assert.Greater(l.transform.position.z, SewerTunnelBuilder.ElPasoDoorZ,
                    "Only El Paso's independent municipal lamp may remain lit during clandestine generator blackout.");
            }
            Assert.AreEqual(expectedMunicipalLights, enabledDuringBlackout,
                "All clandestine generator lights must turn OFF during narrative blackout.");
            gen.TickGenerator(5.0f);
            Assert.IsTrue(gen.IsPowerSupplied, "Timed narrative blackout must restore tunnel power cleanly.");
            foreach (Light l in gen.poweredLights) Assert.IsTrue(l.enabled, "Lights must turn back ON after blackout ends.");

            // 3. Enabling fuel-burn mode consumes fuel and shuts down cleanly when empty.
            gen.consumeFuelContinuously = true;
            float fuelBefore = gen.CurrentFuel;
            gen.TickGenerator(20f);
            Assert.Less(gen.CurrentFuel, fuelBefore, "Running generator must consume fuel when consumeFuelContinuously is true.");
            Assert.IsTrue(gen.IsRunning);

            // Burn remaining fuel completely.
            gen.TickGenerator(600f);
            Assert.AreEqual(0f, gen.CurrentFuel, 0.001f, "Fuel must clamp to 0 when depleted.");
            Assert.IsFalse(gen.IsRunning, "Generator must shut off automatically when out of fuel.");
            Assert.IsFalse(gen.chamberLight.enabled, "Chamber light must turn OFF when fuel runs out.");
            int enabledWhenEmpty = 0;
            foreach (Light l in gen.poweredLights)
            {
                if (!l.enabled) continue;
                enabledWhenEmpty++;
                Assert.Greater(l.transform.position.z, SewerTunnelBuilder.ElPasoDoorZ,
                    "Only El Paso's independent municipal lamp may remain lit when clandestine generator runs dry.");
            }
            Assert.AreEqual(expectedMunicipalLights, enabledWhenEmpty,
                "All clandestine generator lights must turn OFF when fuel runs out.");
            foreach (MeshRenderer mr in gen.poweredBulbRenderers)
                Assert.AreEqual(gen.bulbOffMaterial, mr.sharedMaterial, "Working bulbs must revert to OFF material when fuel runs out.");

            // 4. Cannot restart while empty.
            Assert.IsFalse(gen.TryStartGenerator(playSound: false), "Empty generator must not start.");
            Assert.IsFalse(gen.IsRunning);

            // 5. Picking up a fuel can and interacting refuels and allows restarting.
            Assert.IsTrue(cans[0].Collect(), "Collecting full fuel can must succeed.");
            Assert.IsTrue(cans[0].IsCollected);
            Assert.AreEqual(1, gen.CarriedFuelCans);
            Assert.IsTrue(gen.CanRefuelFromCarriedCan());

            gen.Interact(); // pours carried fuel can
            Assert.AreEqual(0, gen.CarriedFuelCans);
            Assert.Greater(gen.CurrentFuel, 0f, "Refueling must add fuel to the tank.");
            Assert.IsTrue(gen.TryStartGenerator(playSound: false), "Refueled generator must start cleanly.");
            Assert.IsTrue(gen.IsRunning);
        }

        [Test]
        public void SewerTunnel_Phase4_ExitShaftLadderAndInteractiveManhole()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            Physics.SyncTransforms();

            Transform geo = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry")?.transform;
            Assert.IsNotNull(geo, "Tunnel_Geometry missing.");

            // 1. Exit shaft exists at the North end (X = 41, Y = -2.50, Z = 571.85) with sealed floor/walls/ceiling.
            Transform shaft = geo.Find("Tunnel_ExitShaft");
            Assert.IsNotNull(shaft, "Phase 4 Tunnel_ExitShaft missing.");
            Assert.AreEqual(SewerTunnelBuilder.ExitManholeX, shaft.position.x, 0.05f, "Exit shaft X mismatch.");
            Assert.AreEqual(SewerTunnelBuilder.ExitShaftFloorY, shaft.position.y, 0.05f, "Exit shaft floor Y mismatch.");
            Assert.AreEqual(SewerTunnelBuilder.ExitManholeZ, shaft.position.z, 0.05f, "Exit shaft Z mismatch.");

            Assert.IsTrue(TryFloorHit(SewerTunnelBuilder.ExitManholeX, SewerTunnelBuilder.ExitManholeZ,
                SewerTunnelBuilder.ExitShaftFloorY + 1.0f, SewerTunnelBuilder.ExitShaftFloorY - 1.0f, out float shaftFloorY),
                "No solid floor found inside Tunnel_ExitShaft.");
            Assert.AreEqual(SewerTunnelBuilder.ExitShaftFloorY, shaftFloorY, 0.06f, "Exit shaft floor height mismatch.");

            Assert.IsTrue(TryCeilingHit(SewerTunnelBuilder.ExitManholeX, SewerTunnelBuilder.ExitManholeZ,
                SewerTunnelBuilder.ExitShaftFloorY + 0.5f, SewerTunnelBuilder.ElPasoSurfaceY + 0.5f, out float shaftCeilY),
                "No solid ceiling slab found overhead inside Tunnel_ExitShaft.");
            Assert.Less(shaftCeilY, SewerTunnelBuilder.ElPasoSurfaceY, "Exit shaft ceiling must sit cleanly below E 6th Ave surface.");

            Vector3 shaftEye = new Vector3(SewerTunnelBuilder.ExitManholeX, SewerTunnelBuilder.ExitShaftFloorY + 1.0f, SewerTunnelBuilder.ExitManholeZ);
            Assert.IsTrue(Physics.Raycast(shaftEye, Vector3.forward, 1.8f, ~0, QueryTriggerInteraction.Ignore),
                "Void detected looking North inside Tunnel_ExitShaft.");
            Assert.IsTrue(Physics.Raycast(shaftEye, Vector3.left, 1.8f, ~0, QueryTriggerInteraction.Ignore),
                "Void detected looking West inside Tunnel_ExitShaft.");
            Assert.IsTrue(Physics.Raycast(shaftEye, Vector3.right, 1.8f, ~0, QueryTriggerInteraction.Ignore),
                "Void detected looking East inside Tunnel_ExitShaft.");

            // 2. Iron rung ladder bolted to the North shaft wall.
            Transform ladder = shaft.Find("Shaft_Ladder");
            Assert.IsNotNull(ladder, "Shaft_Ladder missing inside Tunnel_ExitShaft.");
            int rungCount = 0;
            foreach (Transform child in ladder)
            {
                if (child.name.StartsWith("Ladder_Rung_")) rungCount++;
            }
            Assert.GreaterOrEqual(rungCount, 8, $"Expected at least 8 iron ladder rungs in exit shaft, got {rungCount}.");

            // 3. Walkable transition from end of North ascent into the exit shaft base.
            Vector3[] approachPath =
            {
                new Vector3(SewerTunnelBuilder.ExitManholeX, FloorYAt(570.0f), 570.00f),
                new Vector3(SewerTunnelBuilder.ExitManholeX, FloorYAt(570.6f), 570.60f),
                new Vector3(SewerTunnelBuilder.ExitManholeX, SewerTunnelBuilder.ExitShaftFloorY, 571.05f),
                new Vector3(SewerTunnelBuilder.ExitManholeX, SewerTunnelBuilder.ExitShaftFloorY, 571.40f),
                new Vector3(SewerTunnelBuilder.ExitManholeX, SewerTunnelBuilder.ExitShaftFloorY, SewerTunnelBuilder.ExitManholeZ),
            };
            const float playerRadius = 0.28f;
            foreach (Vector3 wp in approachPath)
            {
                Vector3 capBot = wp + Vector3.up * (playerRadius + 0.12f);
                Vector3 capTop = wp + Vector3.up * (1.72f - playerRadius);
                Assert.IsFalse(Physics.CheckCapsule(capBot, capTop, playerRadius, ~0, QueryTriggerInteraction.Ignore),
                    $"Player capsule blocked approaching Tunnel_ExitShaft at {wp}.");
            }

            // 4. Interactive cast-iron manhole linking underground shaft to E 6th Ave surface.
            Transform manholeTr = geo.Find("Manhole_ElPaso_E6thAve");
            Assert.IsNotNull(manholeTr, "Manhole_ElPaso_E6thAve missing.");
            SewerManholeInteractable manhole = manholeTr.GetComponent<SewerManholeInteractable>();
            Assert.IsNotNull(manhole, "SewerManholeInteractable missing on Manhole_ElPaso_E6thAve.");
            Assert.AreEqual(SewerTunnelBuilder.ExitManholeId, manhole.manholeId, "Exit manholeId mismatch.");
            Assert.IsNotNull(manhole.lidPivot, "Exit manhole lidPivot must be wired.");
            Assert.IsFalse(manhole.triggerBackroomsNoClipTwist, "El Paso exit manhole must never trigger Backrooms twist.");
            Assert.GreaterOrEqual(manhole.surfaceExitPosition.y, SewerTunnelBuilder.ElPasoSurfaceY,
                "Surface exit anchor must sit at or above E 6th Ave surface Y = 0.00.");
            Assert.Less(manhole.undergroundLandingPosition.y, -1.5f,
                "Underground landing anchor must sit safely below the surface threshold.");

            Assert.IsTrue(manhole.IsPlayerNearUndergroundLadder(manhole.undergroundLandingPosition),
                "Player at undergroundLandingPosition must be able to climb out of the El Paso exit manhole.");
            Assert.IsTrue(manhole.IsPlayerNearSurface(manhole.surfaceExitPosition),
                "Player at surfaceExitPosition must be able to descend back into the El Paso exit manhole.");
            Assert.IsFalse(string.IsNullOrEmpty(manhole.GetPromptText(manhole.undergroundLandingPosition, isSpanish: true)),
                "Spanish underground exit prompt must be non-empty.");
            Assert.IsFalse(string.IsNullOrEmpty(manhole.GetPromptText(manhole.surfaceExitPosition, isSpanish: false)),
                "English surface descend prompt must be non-empty.");
        }

        [Test]
        public void SewerTunnel_Phase4_ElPasoE6thAveStreetIsSolidBoundedAndBudgetClean()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            Physics.SyncTransforms();

            Transform geo = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry")?.transform;
            Assert.IsNotNull(geo, "Tunnel_Geometry missing.");

            Transform street = geo.Find("ElPaso_E6thAve_Surface");
            Assert.IsNotNull(street, "Phase 4 ElPaso_E6thAve_Surface missing.");
            Assert.AreEqual(SewerTunnelBuilder.ElPasoSurfaceY, street.position.y, 0.02f, "E 6th Ave surface Y must be 0.00.");

            // 1. Solid roadway asphalt across E 6th Ave (X = 20..62, Z = 572, 576, 580) with zero holes.
            for (float x = 20f; x <= 62f; x += 6f)
            {
                foreach (float z in new[] { 572f, 576f, 580f })
                {
                    Assert.IsTrue(TryFloorHit(x, z, 2.0f, -1.0f, out float roadY),
                        $"Missing E 6th Ave road floor collider at ({x:F1}, {z:F1}).");
                    Assert.AreEqual(SewerTunnelBuilder.ElPasoSurfaceY, roadY, 0.05f,
                        $"E 6th Ave road height mismatch at ({x:F1}, {z:F1}).");
                }
            }

            // 2. Solid North & South concrete sidewalks (top at Y = +0.14).
            foreach (float z in new[] { 568.5f, 583.5f })
            {
                Assert.IsTrue(TryFloorHit(SewerTunnelBuilder.ExitManholeX, z, 2.0f, -1.0f, out float walkY),
                    $"Missing E 6th Ave sidewalk collider at Z = {z:F1}.");
                Assert.AreEqual(0.14f, walkY, 0.05f, $"E 6th Ave sidewalk height mismatch at Z = {z:F1}.");
            }

            // 3. Walkable emergence spot and roadway centerline.
            SewerManholeInteractable manhole = geo.Find("Manhole_ElPaso_E6thAve")?.GetComponent<SewerManholeInteractable>();
            Assert.IsNotNull(manhole);
            Vector3[] streetPoints =
            {
                manhole.surfaceExitPosition,
                new Vector3(25f, SewerTunnelBuilder.ElPasoSurfaceY, 576f),
                new Vector3(41f, SewerTunnelBuilder.ElPasoSurfaceY, 576f),
                new Vector3(57f, SewerTunnelBuilder.ElPasoSurfaceY, 576f),
            };
            const float playerRadius = 0.28f;
            foreach (Vector3 sp in streetPoints)
            {
                Vector3 capBot = sp + Vector3.up * (playerRadius + 0.12f);
                Vector3 capTop = sp + Vector3.up * (1.72f - playerRadius);
                Assert.IsFalse(Physics.CheckCapsule(capBot, capTop, playerRadius, ~0, QueryTriggerInteraction.Ignore),
                    $"Player capsule blocked on E 6th Ave at {sp}.");
            }

            // 4. Key El Paso Segundo Barrio landmarks, street sign texture, and barricades present.
            Transform signBlade = street.Find("E6th_StreetSign/Sign_Blade_NS");
            Assert.IsNotNull(signBlade, "E 6th Ave street sign blade missing.");
            Material signMat = signBlade.GetComponent<MeshRenderer>()?.sharedMaterial;
            Assert.IsNotNull(signMat, "E 6th Ave street sign material missing.");
            Assert.IsTrue(signMat.HasProperty("_BaseMap") && signMat.GetTexture("_BaseMap") != null,
                "E 6th Ave street sign must bind procedural street blade texture (_BaseMap).");

            Assert.IsNotNull(street.Find("South_LeveeWall_Main"), "South_LeveeWall_Main missing.");
            Assert.IsNotNull(street.Find("Facade_N_00_BrickWarehouse"), "Facade_N_00_BrickWarehouse missing.");
            Assert.IsNotNull(street.Find("Facade_N_02_AdobeCorner"), "Facade_N_02_AdobeCorner missing.");
            Assert.IsNotNull(street.Find("Facade_N_04_EastBrick"), "Facade_N_04_EastBrick missing.");
            Assert.IsNotNull(street.Find("Barricade_West/Perimeter_Blocker"), "Barricade_West Perimeter_Blocker missing.");
            Assert.IsNotNull(street.Find("Barricade_East/Perimeter_Blocker"), "Barricade_East Perimeter_Blocker missing.");
            Assert.IsNotNull(street.Find("E6th_UtilityPole_00"), "E6th_UtilityPole_00 missing.");

            // 5. Clean 360-degree perimeter enclosure (barricades E/W, facades N, levee wall S) — zero walk-off void.
            Vector3 streetEye = new Vector3(SewerTunnelBuilder.ExitManholeX, 1.50f, 576.0f);
            Assert.IsTrue(Physics.Raycast(streetEye, Vector3.left, 30f, ~0, QueryTriggerInteraction.Ignore),
                "No West street perimeter blocker found on E 6th Ave.");
            Assert.IsTrue(Physics.Raycast(streetEye, Vector3.right, 30f, ~0, QueryTriggerInteraction.Ignore),
                "No East street perimeter blocker found on E 6th Ave.");
            Assert.IsTrue(Physics.Raycast(streetEye, Vector3.forward, 20f, ~0, QueryTriggerInteraction.Ignore),
                "No North building facade found along E 6th Ave.");
            Assert.IsTrue(Physics.Raycast(streetEye, Vector3.back, 15f, ~0, QueryTriggerInteraction.Ignore),
                "No South levee wall/enclosure found along E 6th Ave.");

            // 6. Strict PointLight budget preserved: E 6th Ave adds ZERO extra PointLights (max 8 in scene).
            int pointLightCount = 0;
            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                foreach (Light l in rootGo.GetComponentsInChildren<Light>(true))
                {
                    if (l.type == LightType.Point) pointLightCount++;
                }
            }
            Assert.LessOrEqual(pointLightCount, SewerTunnelBuilder.TunnelPointLightBudgetMax,
                $"E 6th Ave surface must not exceed SewerTunnelScene PointLight budget ({pointLightCount} > {SewerTunnelBuilder.TunnelPointLightBudgetMax}).");
        }

        [Test]
        public void SewerTunnel_Phase5_JournalCatalogAndElPasoCrossingMilestone()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "MVC_SewerTunnelP5_" + Guid.NewGuid().ToString("N"));
            try
            {
                var storage = new LocalProgressionStorage(tempDir);
                var service = new PlayerProgressionService(storage);
                service.StartNewGame();

                var notifications = new List<ProgressionDiscoveryNotification>();
                service.OnNewDiscoveryRecorded += n => notifications.Add(n);

                // 1. Entering tunnel unlocks MilestoneSewerTunnelEntered with dedicated bilingual catalog metadata (never generic fallback).
                Assert.IsTrue(service.RecordSewerTunnelEntered(), "First RecordSewerTunnelEntered must return true.");
                Assert.IsFalse(service.RecordSewerTunnelEntered(), "Duplicate RecordSewerTunnelEntered must be idempotent.");
                Assert.IsTrue(service.HasMilestone(ProgressionIds.MilestoneSewerTunnelEntered));

                var enteredMeta = DiscoveryJournalCatalog.GetMilestoneOrFallback(ProgressionIds.MilestoneSewerTunnelEntered);
                Assert.AreNotEqual("Hito de exploración registrado", enteredMeta.TitleEs, "Tunnel entry milestone must have dedicated ES title.");
                Assert.AreNotEqual("Exploration Milestone Recorded", enteredMeta.TitleEn, "Tunnel entry milestone must have dedicated EN title.");

                // 2. Emerging onto E 6th Ave unlocks MilestoneElPasoE6thAveReached with dedicated bilingual catalog metadata.
                Assert.IsTrue(service.RecordElPasoE6thAveReached(), "First RecordElPasoE6thAveReached must return true.");
                Assert.IsFalse(service.RecordElPasoE6thAveReached(), "Duplicate RecordElPasoE6thAveReached must be idempotent.");
                Assert.IsTrue(service.HasMilestone(ProgressionIds.MilestoneElPasoE6thAveReached));

                var elPasoMeta = DiscoveryJournalCatalog.GetMilestoneOrFallback(ProgressionIds.MilestoneElPasoE6thAveReached);
                StringAssert.Contains("E 6th Ave", elPasoMeta.TitleEs);
                StringAssert.Contains("El Paso", elPasoMeta.TitleEn);

                Assert.AreEqual(2, notifications.Count, "Expected exactly 2 deduplicated Discovery Journal notifications.");

                // 3. Survives save/reload and renders cleanly in DiscoveryJournalPresenter without raw IDs.
                var reloaded = new PlayerProgressionService(storage);
                Assert.AreEqual(ProgressionLoadStatus.Loaded, reloaded.EnsureInitialized().Status);
                Assert.IsTrue(reloaded.HasMilestone(ProgressionIds.MilestoneSewerTunnelEntered));
                Assert.IsTrue(reloaded.HasMilestone(ProgressionIds.MilestoneElPasoE6thAveReached));

                DiscoveryJournalSnapshot esSnap = DiscoveryJournalPresenter.BuildSnapshot(reloaded, isEs: true);
                DiscoveryJournalSnapshot enSnap = DiscoveryJournalPresenter.BuildSnapshot(reloaded, isEs: false);
                Assert.AreEqual(2, esSnap.MilestoneEntries.Count);
                Assert.AreEqual(2, enSnap.MilestoneEntries.Count);
                foreach (var entry in esSnap.MilestoneEntries)
                {
                    StringAssert.DoesNotContain("milestone:", entry.Title);
                    StringAssert.DoesNotContain("milestone:", entry.Description);
                }
            }
            finally
            {
                try
                {
                    if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
                }
                catch { /* best-effort temp cleanup */ }
            }
        }

        [Test]
        public void SewerTunnel_Phase5_FullRouteIntegrationAndReturnTriggerInvariants()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            // Idempotent double-migrate must preserve every Phase 1-5 subsystem cleanly.
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            Physics.SyncTransforms();

            Transform geo = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry")?.transform;
            Assert.IsNotNull(geo, "Tunnel_Geometry missing.");

            // 1. Entry landing position is grounded, walkable, and strictly East of Tunnel_ReturnTrigger.
            Vector3 entryPos = SewerTunnelDoorController.TunnelEntryPosition;
            Assert.IsTrue(TryFloorHit(entryPos.x, entryPos.z, entryPos.y + 1.0f, entryPos.y - 1.0f, out float entryFloorY),
                "No solid floor beneath SewerTunnelDoorController.TunnelEntryPosition.");
            Assert.AreEqual(EntranceFloorY, entryFloorY, 0.06f, "Entry floor height mismatch.");

            const float playerRadius = 0.28f;
            Assert.IsFalse(Physics.CheckCapsule(
                entryPos + Vector3.up * (playerRadius + 0.12f),
                entryPos + Vector3.up * (1.72f - playerRadius),
                playerRadius, ~0, QueryTriggerInteraction.Ignore),
                "Player capsule blocked at SewerTunnelDoorController.TunnelEntryPosition.");

            Transform retTr = geo.Find("Tunnel_ReturnTrigger");
            Assert.IsNotNull(retTr, "Tunnel_ReturnTrigger missing.");
            BoxCollider retCol = retTr.GetComponent<BoxCollider>();
            Assert.IsNotNull(retCol, "Tunnel_ReturnTrigger missing BoxCollider.");
            Assert.IsTrue(retCol.isTrigger, "Tunnel_ReturnTrigger collider must be a trigger.");
            Assert.IsNotNull(retTr.GetComponent<SewerTunnelReturnTrigger>(), "SewerTunnelReturnTrigger component missing.");
            Assert.Less(retCol.bounds.max.x, entryPos.x - 0.5f,
                "Tunnel_ReturnTrigger must stay strictly West of TunnelEntryPosition so entering never triggers instant return.");

            // 2. End-to-end Phase 1..4 landmarks all coexist under Tunnel_Geometry.
            Assert.IsNotNull(geo.Find("Tunnel_Corner_EastNorth"), "90-degree corner missing.");
            Assert.IsNotNull(geo.Find("Tunnel_RestChamber/Chamber_Generator"), "Phase 3 rest chamber generator missing.");
            Assert.IsNotNull(geo.Find("Tunnel_Lighting"), "Phase 3 hanging tunnel lighting missing.");
            Assert.IsNotNull(geo.Find("Tunnel_ExitShaft/Shaft_Ladder"), "Phase 4 exit shaft ladder missing.");
            Assert.IsNotNull(geo.Find("Manhole_ElPaso_E6thAve"), "Phase 4 El Paso exit manhole missing.");
            Assert.IsNotNull(geo.Find("ElPaso_E6thAve_Surface/E6th_StreetSign"), "Phase 4 E 6th Ave street sign missing.");
        }

        [Test]
        public void SewerTunnel_Phase5_DynamicLocationContextForTunnelAndElPaso()
        {
            string entryEs = FirstPersonPlayer.FormatTunnelLocationContext(new Vector3(28f, -3.20f, 28f), isEs: true);
            string underpassEn = FirstPersonPlayer.FormatTunnelLocationContext(new Vector3(41f, -7.85f, 60f), isEs: false);
            string deepEs = FirstPersonPlayer.FormatTunnelLocationContext(new Vector3(41f, -7.85f, 200f), isEs: true);
            string chamberEn = FirstPersonPlayer.FormatTunnelLocationContext(new Vector3(38.05f, -7.85f, 300f), isEs: false);
            string ascentEs = FirstPersonPlayer.FormatTunnelLocationContext(new Vector3(41f, -5.00f, 500f), isEs: true);
            string shaftEn = FirstPersonPlayer.FormatTunnelLocationContext(new Vector3(41f, -2.50f, 571.5f), isEs: false);
            string elPasoEs = FirstPersonPlayer.FormatTunnelLocationContext(new Vector3(41f, 0.05f, 573.3f), isEs: true);
            string elPasoEn = FirstPersonPlayer.FormatTunnelLocationContext(new Vector3(41f, 0.05f, 573.3f), isEs: false);

            StringAssert.Contains("Gardenias", entryEs);
            StringAssert.Contains("Abasolo", underpassEn);
            StringAssert.Contains("Río Bravo", deepEs);
            StringAssert.Contains("Rest Chamber", chamberEn);
            StringAssert.Contains("El Paso", ascentEs);
            StringAssert.Contains("Exit Shaft", shaftEn);

            StringAssert.Contains("El Paso", elPasoEs);
            StringAssert.Contains("E 6th Ave", elPasoEs);
            StringAssert.DoesNotContain("Benito Juárez", elPasoEs);
            StringAssert.Contains("El Paso", elPasoEn);
            StringAssert.Contains("E 6th Ave", elPasoEn);
            StringAssert.DoesNotContain("Benito Juárez", elPasoEn);
        }

        [Test]
        public void SewerTunnel_Polish_RampStairsAreBidirectionallyClimbableWithCharacterController()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            Physics.SyncTransforms();

            Transform geo = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry")?.transform;
            Assert.IsNotNull(geo, "Tunnel_Geometry missing.");
            Transform rampSteps = geo.Find("Tunnel_RampSteps");
            Assert.IsNotNull(rampSteps, "Tunnel_RampSteps missing.");

            // 1. Visual stair sleepers must never have blocking colliders (the smooth sloped Floor owns collision).
            int stepCount = 0;
            foreach (Transform child in rampSteps)
            {
                if (!child.name.StartsWith("Step_")) continue;
                Assert.IsNull(child.GetComponent<Collider>(),
                    $"Ramp step '{child.name}' must not have a Collider that blocks walking back up toward Ciudad Juárez.");
                stepCount++;
            }
            Assert.GreaterOrEqual(stepCount, 20, "Expected wooden steps along the North entrance ramp.");

            // 2. Real CharacterController bidirectional walk test: down (Z 28 -> 55.5) AND back UP (Z 55.5 -> 28.0).
            GameObject dummy = new GameObject("TestPlayerRampWalk");
            try
            {
                var cc = dummy.AddComponent<CharacterController>();
                cc.height = 1.80f;
                cc.radius = 0.28f;
                cc.skinWidth = 0.04f;
                cc.stepOffset = 0.30f;
                cc.slopeLimit = 45f;
                cc.center = new Vector3(0f, 0.90f, 0f);

                // Walk DOWN (North: Z = 28.0 -> Z >= 55.0)
                dummy.transform.position = new Vector3(41.0f, EntranceFloorY + 0.05f, GardeniasZ);
                Physics.SyncTransforms();
                for (int i = 0; i < 360 && dummy.transform.position.z < 55.2f; i++)
                {
                    cc.Move(new Vector3(0f, -0.06f, 0.12f));
                }
                Assert.GreaterOrEqual(dummy.transform.position.z, 55.0f,
                    $"CharacterController got stuck descending the North ramp at Z = {dummy.transform.position.z:F2}.");
                Assert.AreEqual(DeepFloorY, dummy.transform.position.y, 0.15f,
                    $"Unexpected floor Y after descending ramp: {dummy.transform.position.y:F2}.");

                // Walk BACK UP (South: Z = 55.2 -> Z <= 28.4)
                for (int i = 0; i < 420 && dummy.transform.position.z > 28.3f; i++)
                {
                    cc.Move(new Vector3(0f, -0.05f, -0.12f));
                }
                Assert.LessOrEqual(dummy.transform.position.z, 28.5f,
                    $"CharacterController got stuck climbing BACK UP the stairs toward Ciudad Juárez at Z = {dummy.transform.position.z:F2} (Y = {dummy.transform.position.y:F2}).");
                Assert.AreEqual(EntranceFloorY, dummy.transform.position.y, 0.18f,
                    $"Unexpected floor Y after climbing back up the stairs: {dummy.transform.position.y:F2}.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(dummy);
            }
        }

        [Test]
        public void SewerTunnel_Polish_NoPipesGroundedToolsJoinedShoringAndDarkUndergroundCamera()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);

            Transform geo = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry")?.transform;
            Assert.IsNotNull(geo, "Tunnel_Geometry missing.");

            // 1. Obtrusive hanging vertical pipes/ropes must be completely removed.
            Transform props = geo.Find("Tunnel_Props");
            Assert.IsNotNull(props, "Tunnel_Props missing.");
            foreach (Transform child in props)
            {
                Assert.IsFalse(child.name.StartsWith("Prop_Rope_"),
                    $"Obtrusive vertical hanging pipe '{child.name}' must be removed.");
            }

            // 2. Pickaxes must rest naturally ON THEIR FORGED STEEL HEAD (head Y strictly below handle butt Y)
            //    and all tools must use sculpted procedural meshes rather than primitive cubes.
            foreach (string pickName in new[] { "Prop_Pick_N00", "Prop_Pick_N01" })
            {
                Transform pick = props.Find(pickName);
                Assert.IsNotNull(pick, $"{pickName} missing.");
                Transform head = pick.Find("Head");
                Transform butt = pick.Find("HandleButt");
                Assert.IsNotNull(head, $"{pickName} missing Head.");
                Assert.IsNotNull(butt, $"{pickName} missing HandleButt.");
                Assert.Less(head.position.y, butt.position.y - 0.5f,
                    $"{pickName} must rest grounded on its heavy iron head, not upside-down on its handle.");
                Mesh headMesh = head.GetComponent<MeshFilter>()?.sharedMesh;
                Assert.IsNotNull(headMesh);
                Assert.Greater(headMesh.vertexCount, 60, $"{pickName} Head must be a sculpted forged mesh.");
            }

            Transform shovelBlade = props.Find("Prop_Shovel_N00/Blade");
            Assert.IsNotNull(shovelBlade, "Prop_Shovel_N00/Blade missing.");
            Assert.Greater(shovelBlade.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount ?? 0, 100,
                "Shovel blade must be a sculpted curved spade mesh.");

            Transform wbBasin = props.Find("Prop_Wheelbarrow_N00/Basin");
            Assert.IsNotNull(wbBasin, "Prop_Wheelbarrow_N00/Basin missing.");
            Assert.IsNotNull(props.Find("Prop_Wheelbarrow_N00/DirtLoad"), "Wheelbarrow missing DirtLoad.");
            Assert.Greater(wbBasin.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount ?? 0, 30,
                "Wheelbarrow basin must be a hollow flared tray mesh.");

            Transform bucketBody = props.Find("Prop_Bucket_N00/PailBody");
            Assert.IsNotNull(bucketBody, "Prop_Bucket_N00/PailBody missing.");
            Assert.Greater(bucketBody.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount ?? 0, 100,
                "Bucket must be a sculpted hollow ribbed pail mesh.");

            Transform sack = props.Find("Prop_Sack_N00");
            Assert.IsNotNull(sack, "Prop_Sack_N00 missing.");
            Assert.Greater(sack.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount ?? 0, 80,
                "Dirt sack must be a sculpted organic burlap mesh.");

            // 3. Shoring timber sets must join posts cleanly under cap beams with knee braces & matched-grain meshes.
            Transform shorings = geo.Find("Tunnel_Shorings");
            Assert.IsNotNull(shorings, "Tunnel_Shorings missing.");
            Transform postW = shorings.Find("Shore_000_PostW");
            Transform beam = shorings.Find("Shore_000_Beam");
            Transform braceW = shorings.Find("Shore_000_BraceW");
            Transform tieW = shorings.Find("Shore_000_TieW");
            Assert.IsNotNull(postW, "Shore_000_PostW missing.");
            Assert.IsNotNull(beam, "Shore_000_Beam missing.");
            Assert.IsNotNull(braceW, "Shore_000_BraceW knee brace missing.");
            Assert.IsNotNull(tieW, "Shore_000_TieW iron corner strap missing.");
            StringAssert.Contains("M_SewerTunnel_Timber", postW.GetComponent<MeshFilter>()?.sharedMesh?.name ?? "",
                "Shoring posts must use world-scale grain-matched timber mesh.");
            StringAssert.Contains("M_SewerTunnel_Timber", beam.GetComponent<MeshFilter>()?.sharedMesh?.name ?? "",
                "Shoring cap beams must use world-scale grain-matched timber mesh.");

            // 4. Camera clearFlags switch eliminates the far-clip Skybox light dot down straight tunnel sections.
            GameObject camGo = new GameObject("TestUndergroundCam");
            try
            {
                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.Skybox;
                Color darkFog = new Color(0.004f, 0.007f, 0.008f, 1f);
                UndergroundSewerAtmosphereController.ApplyCameraClearFlagsForBlend(cam, 1.0f, darkFog);
                Assert.AreEqual(CameraClearFlags.SolidColor, cam.clearFlags,
                    "Underground camera must clear to SolidColor so farClipPlane never shows a Skybox light dot.");
                Assert.AreEqual(darkFog, cam.backgroundColor);

                UndergroundSewerAtmosphereController.ApplyCameraClearFlagsForBlend(cam, 0.0f, darkFog, CameraClearFlags.Skybox);
                Assert.AreEqual(CameraClearFlags.Skybox, cam.clearFlags,
                    "Surface camera must restore Skybox clearFlags upon emerging onto E 6th Ave.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void SewerTunnel_Polish2_ElPasoStormDrainJunctionOneWayDoorAndFixedTools()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            Physics.SyncTransforms();

            Transform geo = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry")?.transform;
            Assert.IsNotNull(geo, "Tunnel_Geometry missing.");

            // 1. Pickaxe & shovel handles must use real Cylinder primitive meshes (not legacy Cube meshes)
            //    and the pickaxe handle must seat cleanly into the iron head eye with zero floating gap.
            Transform props = geo.Find("Tunnel_Props");
            Assert.IsNotNull(props, "Tunnel_Props missing.");

            Transform pick = props.Find("Prop_Pick_N00");
            Assert.IsNotNull(pick, "Prop_Pick_N00 missing.");
            Transform pickHandle = pick.Find("Handle");
            Transform pickHead = pick.Find("Head");
            Assert.IsNotNull(pickHandle, "Prop_Pick_N00/Handle missing.");
            Assert.IsNotNull(pickHead, "Prop_Pick_N00/Head missing.");
            Mesh pickHandleMesh = pickHandle.GetComponent<MeshFilter>()?.sharedMesh;
            Assert.IsNotNull(pickHandleMesh);
            StringAssert.Contains("Cylinder", pickHandleMesh.name,
                "Pickaxe handle must use a true Cylinder mesh (not a legacy Cube).");
            Bounds handleBounds = pickHandle.GetComponent<MeshRenderer>().bounds;
            Bounds headBounds = pickHead.GetComponent<MeshRenderer>().bounds;
            Assert.LessOrEqual(handleBounds.min.y, headBounds.max.y + 0.02f,
                "Pickaxe handle must seat solidly into the forged iron head eye with zero floating gap.");

            Transform shovelShaft = props.Find("Prop_Shovel_N00/Shaft");
            Assert.IsNotNull(shovelShaft, "Prop_Shovel_N00/Shaft missing.");
            StringAssert.Contains("Cylinder", shovelShaft.GetComponent<MeshFilter>()?.sharedMesh?.name ?? "",
                "Shovel shaft must use a true Cylinder mesh (not a legacy Cube).");

            // 2. El Paso Municipal Storm-Drain Junction (EPWater MH-604) architecture & recessed concrete manhole riser.
            Transform shaft = geo.Find("Tunnel_ExitShaft");
            Assert.IsNotNull(shaft, "Tunnel_ExitShaft missing.");
            Assert.IsNull(shaft.Find("Shaft_ManholeThroat"),
                "Obsolete protruding gray Shaft_ManholeThroat cylinder must be replaced by recessed Shaft_ManholeRiser.");
            Assert.IsNull(shaft.Find("Shaft_LidUnderside"),
                "Obsolete Shaft_LidUnderside disc must be removed.");

            Transform riser = shaft.Find("Shaft_ManholeRiser");
            Assert.IsNotNull(riser, "Recessed concrete Shaft_ManholeRiser missing.");
            Assert.Greater(riser.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount ?? 0, 100,
                "Shaft_ManholeRiser must be a sculpted hollow circular concrete chimney mesh.");

            Assert.IsNotNull(shaft.Find("ElPaso_WaterSurface"), "ElPaso_WaterSurface storm-drain channel missing.");
            Assert.IsNotNull(shaft.Find("ElPaso_GrateBar_00"), "Galvanized walk grate bars missing.");
            Assert.IsNotNull(shaft.Find("ElPaso_CageLamp"), "Independent municipal ElPaso_CageLamp missing.");

            Transform jSign = shaft.Find("ElPaso_JunctionSign");
            Assert.IsNotNull(jSign, "ElPaso_JunctionSign municipal plaque missing.");
            Material jSignMat = jSign.GetComponent<MeshRenderer>()?.sharedMaterial;
            Assert.IsNotNull(jSignMat);
            Assert.IsTrue(jSignMat.HasProperty("_BaseMap") && jSignMat.GetTexture("_BaseMap") != null,
                "ElPaso_JunctionSign must bind procedural municipal stencil texture (_BaseMap).");

            // Future-expansion West & East sealed collector tunnels
            Assert.IsNotNull(shaft.Find("ElPaso_WestCollector/Grate_Collider"), "West sealed collector grate collider missing.");
            Assert.IsNotNull(shaft.Find("ElPaso_EastCollector/Grate_Collider"), "East sealed collector grate collider missing.");
            Assert.IsNotNull(shaft.Find("ElPaso_WestCollector/Grate_WarningPlaque"), "West collector warning plaque missing.");
            Assert.IsNotNull(shaft.Find("ElPaso_EastCollector/Grate_WarningPlaque"), "East collector warning plaque missing.");

            // Independent municipal cage lamp wired into generator's 8-light pool without exceeding budget
            SewerTunnelGeneratorController gen = geo.GetComponentInChildren<SewerTunnelGeneratorController>(true);
            Assert.IsNotNull(gen);
            Assert.AreEqual(1, gen.CountIndependentMunicipalSockets(),
                "El Paso municipal cage lamp must be registered as an independent socket.");

            // 3. Strict one-way camouflaged push-bar security exit door at Z = 565.00.
            Transform doorTr = shaft.Find("ElPaso_OneWayExitDoor");
            Assert.IsNotNull(doorTr, "ElPaso_OneWayExitDoor missing.");
            SewerTunnelOneWayExitDoor door = doorTr.GetComponent<SewerTunnelOneWayExitDoor>();
            Assert.IsNotNull(door, "SewerTunnelOneWayExitDoor component missing.");
            Assert.IsNotNull(door.doorPivot, "doorPivot must be wired.");
            Assert.IsNotNull(door.doorBlockingCollider, "doorBlockingCollider must be wired.");
            Assert.IsNotNull(door.pushBarRail, "pushBarRail must be wired.");
            Assert.IsNotNull(door.doorPivot.Find("Panel_CamoFace"), "Camouflaged flush utility face on El Paso side missing.");
            Assert.IsNotNull(door.doorPivot.Find("Panel_CamoPlaque"), "Camouflaged utility plaque on El Paso side missing.");

            Vector3 tunnelSidePos = new Vector3(SewerTunnelBuilder.ExitManholeX, SewerTunnelBuilder.ExitShaftFloorY, SewerTunnelBuilder.ElPasoDoorZ - 1.15f);
            Vector3 elPasoSidePos = new Vector3(SewerTunnelBuilder.ExitManholeX, SewerTunnelBuilder.ExitShaftFloorY, SewerTunnelBuilder.ElPasoDoorZ + 1.25f);

            // Starts closed & blocking
            Assert.IsFalse(door.IsOpen, "One-way exit door must start closed.");
            Assert.IsTrue(door.doorBlockingCollider.enabled, "Closed one-way exit door must block passage.");

            // Cannot open from El Paso (+Z) side — and shows ZERO prompt/hint (point of no return)!
            Assert.IsTrue(door.IsPlayerOnElPasoSide(elPasoSidePos));
            Assert.IsFalse(door.IsPlayerInRange(elPasoSidePos),
                "El Paso (+Z) side must not register as interactive — silent point of no return.");
            Assert.IsFalse(door.TryInteractFromPosition(elPasoSidePos, playSound: false),
                "Camouflaged one-way door must NEVER open from the El Paso (+Z) side.");
            Assert.IsFalse(door.IsOpen);
            Assert.IsTrue(string.IsNullOrEmpty(door.GetPromptText(elPasoSidePos, isSpanish: true)),
                "El Paso (+Z) side must display zero Spanish prompt/hint.");
            Assert.IsTrue(string.IsNullOrEmpty(door.GetPromptText(elPasoSidePos, isSpanish: false)),
                "El Paso (+Z) side must display zero English prompt/hint.");

            // Push-bar opens cleanly from clandestine tunnel (-Z) side
            Assert.IsTrue(door.IsPlayerOnTunnelSide(tunnelSidePos));
            StringAssert.Contains("barra", door.GetPromptText(tunnelSidePos, isSpanish: true));
            Assert.IsTrue(door.TryInteractFromPosition(tunnelSidePos, playSound: false),
                "Pushing the mechanical bar from the tunnel side must unlatch and open the door.");
            Assert.IsTrue(door.IsOpen);
            for (int step = 0; step < 25; step++)
            {
                door.TickDoor(0.05f, tunnelSidePos);
            }
            Assert.AreEqual(door.openAngleY, door.CurrentAngleY, 1.5f, "Door must swing fully open into El Paso storm drain.");
            Assert.IsFalse(door.doorBlockingCollider.enabled, "Open door must disable its blocking collider so player crosses smoothly.");
            Physics.SyncTransforms();

            // Open doorway is completely passable for a player capsule across Z = 565.00
            const float r = 0.28f;
            Vector3 doorwayWp = new Vector3(SewerTunnelBuilder.ExitManholeX, SewerTunnelBuilder.ExitShaftFloorY, SewerTunnelBuilder.ElPasoDoorZ);
            Assert.IsFalse(Physics.CheckCapsule(
                doorwayWp + Vector3.up * (r + 0.12f),
                doorwayWp + Vector3.up * (1.72f - r),
                r, ~0, QueryTriggerInteraction.Ignore),
                "Open one-way doorway at Z = 565.00 must not block the player capsule.");

            // Stepping clear into El Paso automatically swings door shut & deadbolts behind player
            for (int step = 0; step < 25; step++)
            {
                door.TickDoor(0.05f, elPasoSidePos);
            }
            Assert.IsFalse(door.IsOpen, "Door must auto-close once player steps into El Paso storm drain.");
            Assert.IsTrue(door.HasClosedBehindPlayer, "Door must record HasClosedBehindPlayer once latched.");
            Assert.AreEqual(0f, door.CurrentAngleY, 1.0f, "Closed door must return flush to 0 degrees.");
            Assert.IsTrue(door.doorBlockingCollider.enabled, "Auto-closed door must re-enable its blocking collider.");

            // Permanently non-reopenable from El Paso side after exiting
            Assert.IsFalse(door.TryInteractFromPosition(elPasoSidePos, playSound: false),
                "Once exited into El Paso, player must NOT be able to reopen the door from the El Paso side.");
            Assert.IsFalse(door.IsOpen);

            // 4. Wheelbarrow coaxial handles/grips, front forks & protruding rubber tire (never detached grips).
            Transform wb = props.Find("Prop_Wheelbarrow_N00");
            Assert.IsNotNull(wb, "Prop_Wheelbarrow_N00 missing.");
            Transform wbHandleL = wb.Find("HandleL");
            Transform wbGripL = wb.Find("GripL");
            Transform wbWheel = wb.Find("WheelTire");
            Assert.IsNotNull(wbHandleL, "Wheelbarrow HandleL missing.");
            Assert.IsNotNull(wbGripL, "Wheelbarrow GripL missing.");
            Assert.IsNotNull(wbWheel, "Wheelbarrow WheelTire missing.");
            Assert.IsNotNull(wb.Find("ForkL"), "Wheelbarrow ForkL missing.");
            Assert.IsNotNull(wb.Find("ForkR"), "Wheelbarrow ForkR missing.");
            Assert.GreaterOrEqual(wbWheel.localPosition.z, 0.58f,
                "Wheelbarrow front tire must protrude cleanly ahead of the tray nose.");
            Vector3 handleRearTip = wbHandleL.localPosition - wbHandleL.localRotation * Vector3.forward * (wbHandleL.localScale.z * 0.5f);
            Assert.Less(Vector3.Distance(handleRearTip, wbGripL.localPosition), 0.14f,
                "Wheelbarrow rubber handgrip must sit coaxially on the rear tip of HandleL (never floating detached).");

            // 5. All El Paso municipal stencil signs must apply 180 deg Z-roll to cancel Unity Cube -Z UV inversion.
            Transform[] uprightSigns =
            {
                jSign,
                door.doorPivot.Find("TunnelExitSign"),
                door.doorPivot.Find("Panel_CamoPlaque"),
                shaft.Find("ElPaso_WestCollector/Grate_WarningPlaque"),
                shaft.Find("ElPaso_EastCollector/Grate_WarningPlaque"),
            };
            foreach (Transform s in uprightSigns)
            {
                Assert.IsNotNull(s, "Expected El Paso municipal sign missing.");
                Assert.Greater(Vector3.Dot(s.up, Vector3.down), 0.95f,
                    $"Municipal sign '{s.name}' must have 180 deg Z-roll so text renders upright & left-to-right on Cube -Z face.");
            }

            // 6. Zero coplanar floor overlap between Shaft_Floor and West/East Stub_Floor (eliminates grate flickering).
            Bounds shaftFloorB = shaft.Find("Shaft_Floor").GetComponent<MeshRenderer>().bounds;
            Bounds westStubFloorB = shaft.Find("ElPaso_WestCollector/Stub_Floor").GetComponent<MeshRenderer>().bounds;
            Bounds eastStubFloorB = shaft.Find("ElPaso_EastCollector/Stub_Floor").GetComponent<MeshRenderer>().bounds;
            Assert.LessOrEqual(westStubFloorB.max.x, shaftFloorB.min.x + 0.01f,
                "West Stub_Floor must not overlap Shaft_Floor coplanarly (prevents Z-fighting under West grate).");
            Assert.GreaterOrEqual(eastStubFloorB.min.x, shaftFloorB.max.x - 0.01f,
                "East Stub_Floor must not overlap Shaft_Floor coplanarly (prevents Z-fighting under East grate).");

            // 7. Single unified ceiling pattern (ElPaso_UnifiedCeiling) & overhead utility pipe clear of exit door swing.
            Transform unifiedCeil = shaft.Find("ElPaso_UnifiedCeiling");
            Assert.IsNotNull(unifiedCeil, "ElPaso_UnifiedCeiling unified concrete ceiling mesh missing.");
            Assert.Greater(unifiedCeil.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount ?? 0, 50,
                "ElPaso_UnifiedCeiling must be a sculpted world-UV mesh with circular manhole cutout.");
            Assert.IsFalse(shaft.Find("ElPaso_GalleryCeiling").GetComponent<MeshRenderer>().enabled,
                "ElPaso_GalleryCeiling renderer must be hidden so ElPaso_UnifiedCeiling provides one seamless pattern.");
            Assert.IsFalse(shaft.Find("Shaft_Ceil_N").GetComponent<MeshRenderer>().enabled,
                "Shaft_Ceil_N renderer must be hidden so ceiling has no mismatched texture density.");

            Transform utilPipe = shaft.Find("ElPaso_UtilityPipe_S");
            Assert.IsNotNull(utilPipe, "ElPaso_UtilityPipe_S missing.");
            Assert.Greater(utilPipe.localPosition.z, doorTr.localPosition.z + 2.0f,
                "Overhead drainage pipe must be located well clear of the outward-swinging one-way exit door.");
            Assert.IsNotNull(shaft.Find("ElPaso_PipeHanger_00"), "Overhead pipe ceiling hanger missing.");

            // 8. Zero coplanar corner overlap in El Paso storm-drain walls, ribs, and channel curbs (eliminates corner flickering).
            Bounds southUpperB = shaft.Find("Shaft_Wall_SouthUpper").GetComponent<MeshRenderer>().bounds;
            Bounds southLeftB = shaft.Find("Shaft_Wall_SouthLeft").GetComponent<MeshRenderer>().bounds;
            Bounds southRightB = shaft.Find("Shaft_Wall_SouthRight").GetComponent<MeshRenderer>().bounds;
            Assert.GreaterOrEqual(southUpperB.min.x, southLeftB.max.x - 0.005f,
                "Shaft_Wall_SouthUpper must butt flush against Shaft_Wall_SouthLeft with zero coplanar overlap.");
            Assert.LessOrEqual(southUpperB.max.x, southRightB.min.x + 0.005f,
                "Shaft_Wall_SouthUpper must butt flush against Shaft_Wall_SouthRight with zero coplanar overlap.");

            Bounds shaftWestB = shaft.Find("Shaft_Wall_West").GetComponent<MeshRenderer>().bounds;
            Bounds shoulderWestB = shaft.Find("Shaft_AlcoveShoulder_W").GetComponent<MeshRenderer>().bounds;
            Assert.GreaterOrEqual(shaftWestB.min.z, shoulderWestB.max.z - 0.005f,
                "Shaft_Wall_West must butt flush against Shaft_AlcoveShoulder_W with zero 11 cm coplanar corner overlap.");

            Bounds galleryWS = shaft.Find("ElPaso_GalleryWall_WS").GetComponent<MeshRenderer>().bounds;
            Assert.GreaterOrEqual(galleryWS.min.z, southLeftB.max.z - 0.005f,
                "ElPaso_GalleryWall_WS must terminate cleanly at Shaft_Wall_SouthLeft inner face with zero corner overlap.");

            Assert.Less(shaft.Find("ElPaso_CeilRib_00").localScale.x, 5.20f,
                "Ceiling beam ribs must be inset slightly inside +/-2.60 m gallery walls to prevent coplanar end-cap Z-fighting.");
            Assert.Less(shaft.Find("ElPaso_ChannelCurb_S").localScale.x, 5.20f,
                "Channel curbs must be inset slightly inside +/-2.60 m gallery walls to prevent coplanar end-cap Z-fighting.");
        }

        [Test]
        public void SewerTunnel_Polish5_OpenSteelDoorShows3DTunnelPreviewAlcove()
        {
            GameObject mockBranch = new GameObject("Mock_Tunnel_Gardenias_East");
            try
            {
                // Mirror exact Gardenias East north wall geometry from UndergroundSewerBuilder at X = 21.0, Y = -3.20, Z = 29.70
                GameObject wallN = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wallN.name = "Wall_North";
                wallN.transform.SetParent(mockBranch.transform, false);
                wallN.transform.position = new Vector3(17.175f, -2.475f, 29.84f);
                wallN.transform.localScale = new Vector3(13.65f, 1.60f, 0.28f);

                GameObject skirtN = GameObject.CreatePrimitive(PrimitiveType.Cube);
                skirtN.name = "SludgeSkirt_N";
                skirtN.transform.SetParent(mockBranch.transform, false);
                skirtN.transform.position = new Vector3(17.175f, -3.00f, 29.685f);
                skirtN.transform.localScale = new Vector3(13.57f, 0.38f, 0.03f);

                GameObject upperN = GameObject.CreatePrimitive(PrimitiveType.Cube);
                upperN.name = "ShaftBay_UpperWall_N";
                upperN.transform.SetParent(mockBranch.transform, false);
                upperN.transform.position = new Vector3(21.15f, -1.175f, 29.84f);
                upperN.transform.localScale = new Vector3(1.40f, 1.15f, 0.28f);

                GameObject pipeN = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pipeN.name = "UtilityPipe_North";
                pipeN.transform.SetParent(mockBranch.transform, false);
                pipeN.transform.position = new Vector3(17.175f, -1.70f, 29.56f);
                pipeN.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                pipeN.transform.localScale = new Vector3(0.14f, 6.825f, 0.14f);

                GameObject doorRoot = new GameObject("SewerTunnel_Door");
                doorRoot.transform.SetParent(mockBranch.transform, false);
                doorRoot.transform.position = new Vector3(21.0f, -3.20f, 29.70f);

                GameObject recess = GameObject.CreatePrimitive(PrimitiveType.Cube);
                recess.name = "DoorRecess";
                recess.transform.SetParent(doorRoot.transform, false);
                recess.transform.localPosition = new Vector3(0f, 1.0f, -0.015f);
                recess.transform.localScale = new Vector3(1.0f, 2.0f, 0.01f);

                SewerTunnelDoorController ctrl = doorRoot.AddComponent<SewerTunnelDoorController>();
                ctrl.EnsureTunnelPreviewAlcoveForRuntime();

                // 1. Legacy flat dark DoorRecess must be hidden and north sewer wall carved cleanly around the 1x2 m doorway.
                Assert.IsFalse(recess.activeSelf, "Legacy flat DoorRecess panel must be hidden once 3D tunnel preview is initialized.");
                Assert.IsFalse(wallN.activeSelf, "Solid Wall_North must be replaced by carved split walls around doorway.");
                Assert.IsNotNull(mockBranch.transform.Find("Wall_North_SplitW"), "Wall_North_SplitW missing.");
                Assert.IsNotNull(mockBranch.transform.Find("Wall_North_SplitE"), "Wall_North_SplitE missing.");
                Assert.IsNotNull(mockBranch.transform.Find("ShaftBay_UpperWall_N_SplitTop"), "Upper doorway lintel wall split missing.");
                Assert.IsNotNull(mockBranch.transform.Find("UtilityPipe_North_SplitW"), "UtilityPipe_North_SplitW missing.");
                Assert.IsNotNull(mockBranch.transform.Find("UtilityPipe_North_SplitE"), "UtilityPipe_North_SplitE missing.");

                // 2. 3D earthen timber-shored preview alcove matches real East entry: sculpted arched cavern shell,
                //    normal-mapped earth material, leaning shovel, 4 m recessed shoring frames & warm tungsten light.
                Transform alcove = doorRoot.transform.Find("TunnelPreview_Alcove");
                Assert.IsNotNull(alcove, "TunnelPreview_Alcove missing.");
                Transform shell = alcove.Find("Preview_CavernShell");
                Assert.IsNotNull(shell, "Preview_CavernShell sculpted earthen arch missing.");
                Assert.Greater(shell.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount ?? 0, 300,
                    "Preview_CavernShell must be a sculpted organic arched cavern mesh.");
                Material shellMat = shell.GetComponent<MeshRenderer>()?.sharedMaterial;
                Assert.IsNotNull(shellMat);
                Assert.IsTrue(shellMat.HasProperty("_BaseMap") && shellMat.GetTexture("_BaseMap") != null,
                    "Preview_CavernShell must bind procedural DryEarth Albedo texture.");
                Assert.IsTrue(shellMat.HasProperty("_BumpMap") && shellMat.GetTexture("_BumpMap") != null,
                    "Preview_CavernShell must bind procedural DryEarth Normal map.");
                Assert.IsNotNull(alcove.Find("Preview_Floor"), "Preview_Floor bumpy dirt mesh missing.");
                Assert.IsNotNull(alcove.Find("Preview_FarCavernWall"), "Preview_FarCavernWall earthen back wall missing.");
                Assert.IsNotNull(alcove.Find("Preview_Shovel"), "Preview_Shovel matching real left-wall entry shovel missing.");
                Assert.IsNull(alcove.Find("Preview_RailL"), "Preview alcove must not have wooden floor rails absent from real entry.");
                Assert.IsNull(alcove.Find("Preview_Sack_0"), "Preview alcove must not have smooth egg-sphere sacks.");
                Transform firstPost = alcove.Find("Preview_PostW_0");
                Assert.IsNotNull(firstPost, "3D tunnel preview must include timber shoring posts.");
                Assert.GreaterOrEqual(firstPost.localPosition.z, 3.5f,
                    "First shoring frame must sit ~4 m deep behind raw earthen entry throat to match real East entry.");
                Assert.IsNotNull(alcove.Find("Preview_Beam_0"), "3D tunnel preview must include timber shoring cap beams.");
                Light warmLight = alcove.Find("Preview_WarmBulbLight")?.GetComponent<Light>();
                Assert.IsNotNull(warmLight, "3D tunnel preview must include warm tungsten PointLight.");
                Assert.AreEqual(LightType.Point, warmLight.type);

                Assert.IsFalse(alcove.gameObject.activeSelf, "3D tunnel preview alcove must stay hidden while steel door is closed.");
                Assert.IsFalse(warmLight.enabled, "Preview PointLight must stay disabled while steel door is closed.");

                // 3. When El Señor opens the door, the lit 3D earthen tunnel becomes immediately visible behind the steel door.
                ctrl.OpenByKeyholder();
                Assert.IsTrue(alcove.gameObject.activeSelf, "3D tunnel preview alcove must activate when El Señor opens the door.");
                Assert.IsTrue(warmLight.enabled, "Preview PointLight must illuminate the 3D tunnel when the door is open.");

                ctrl.CloseByKeyholder();
                Assert.IsFalse(alcove.gameObject.activeSelf, "3D tunnel preview alcove must deactivate again once door closes.");
                Assert.IsFalse(warmLight.enabled, "Preview PointLight must turn off once door closes.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(mockBranch);
            }
        }

        [Test]
        public void SewerTunnel_Polish6_ExitDoorWheelbarrowSoilAndRestChamberUpgrades()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            SewerTunnelBuilder.MigrateInOpenScene(scene);
            Physics.SyncTransforms();

            Transform geo = GameObject.Find(SewerTunnelBuilder.TunnelRootName + "/Tunnel_Geometry")?.transform;
            Assert.IsNotNull(geo, "Tunnel_Geometry missing.");

            // 1. El Paso One-Way Exit Door (tunnel -Z side): textured industrial steel leaf, bulkhead collar flanges,
            //    raised threshold ramp, kickplate, closer, gunmetal push-bar chassis/grip & framed sign backing.
            Transform doorTr = geo.Find("Tunnel_ExitShaft/ElPaso_OneWayExitDoor");
            Assert.IsNotNull(doorTr, "ElPaso_OneWayExitDoor missing.");
            Assert.IsNotNull(doorTr.Find("Frame_FlangeL"), "Frame_FlangeL steel bulkhead collar missing.");
            Assert.IsNotNull(doorTr.Find("Frame_FlangeR"), "Frame_FlangeR steel bulkhead collar missing.");
            Assert.IsNotNull(doorTr.Find("Frame_FlangeTop"), "Frame_FlangeTop steel bulkhead collar missing.");
            Assert.IsNotNull(doorTr.Find("Frame_SillRamp"), "Frame_SillRamp threshold bridge missing.");

            Transform pivot = doorTr.Find("DoorPivot");
            Assert.IsNotNull(pivot, "DoorPivot missing.");
            Material doorMat = pivot.Find("DoorLeaf")?.GetComponent<MeshRenderer>()?.sharedMaterial;
            Assert.IsNotNull(doorMat, "DoorLeaf material missing.");
            Assert.IsTrue(doorMat.HasProperty("_BaseMap") && doorMat.GetTexture("_BaseMap") != null,
                "DoorLeaf must bind procedural industrial steel Albedo map.");
            Assert.IsTrue(doorMat.HasProperty("_BumpMap") && doorMat.GetTexture("_BumpMap") != null,
                "DoorLeaf must bind procedural industrial steel Normal map.");
            Assert.IsNotNull(pivot.Find("Leaf_Kickplate"), "Leaf_Kickplate missing.");
            Assert.IsNotNull(pivot.Find("Leaf_CloserBody"), "Leaf_CloserBody missing.");
            Assert.IsNotNull(pivot.Find("PushBar_Chassis"), "PushBar_Chassis missing.");
            Assert.IsNotNull(pivot.Find("PushBar_GripPad"), "PushBar_GripPad missing.");
            Assert.IsNotNull(pivot.Find("TunnelExitSign_Backing"), "TunnelExitSign_Backing missing.");

            // 2. Wheelbarrow conformal full-basin soil heap + dedicated sandy-loam PBR material + earth clods.
            Transform wb = geo.Find("Tunnel_Props/Prop_Wheelbarrow_N00");
            Assert.IsNotNull(wb, "Prop_Wheelbarrow_N00 missing.");
            Transform dirtLoad = wb.Find("DirtLoad");
            Assert.IsNotNull(dirtLoad, "Wheelbarrow DirtLoad missing.");
            Mesh dirtMesh = dirtLoad.GetComponent<MeshFilter>()?.sharedMesh;
            Assert.IsNotNull(dirtMesh, "Wheelbarrow DirtLoad mesh missing.");
            Assert.Greater(dirtMesh.vertexCount, 400,
                "Wheelbarrow DirtLoad must be a high-detail conformal trapezoidal heap filling the entire tray.");
            Material soilMat = dirtLoad.GetComponent<MeshRenderer>()?.sharedMaterial;
            Assert.IsNotNull(soilMat, "Wheelbarrow DirtLoad material missing.");
            Assert.IsTrue(soilMat.HasProperty("_BaseMap") && soilMat.GetTexture("_BaseMap") != null,
                "Wheelbarrow soil must bind dedicated fine sandy-loam Albedo texture.");
            Assert.IsTrue(soilMat.HasProperty("_BumpMap") && soilMat.GetTexture("_BumpMap") != null,
                "Wheelbarrow soil must bind dedicated fine sandy-loam Normal texture.");
            Assert.IsNotNull(wb.Find("DirtClod_00"), "Wheelbarrow irregular surface DirtClod_00 missing.");

            // 3. Rest Chamber: second overhead extension cable -> South wall duplex outlet -> plugged desk lamp cord.
            Transform lighting = geo.Find("Tunnel_Lighting");
            Assert.IsNotNull(lighting, "Tunnel_Lighting missing.");
            Assert.IsNotNull(lighting.Find("Chamber_BulbSplitterBox"), "Chamber_BulbSplitterBox missing.");
            Assert.IsNotNull(lighting.Find("Cable_LampExt_Ceil"), "Second extension ceiling run Cable_LampExt_Ceil missing.");
            Assert.IsNotNull(lighting.Find("Cable_LampExt_ToWall"), "Second extension wall span Cable_LampExt_ToWall missing.");
            Assert.IsNotNull(lighting.Find("Cable_LampExt_Drop"), "Second extension vertical wall drop Cable_LampExt_Drop missing.");
            Transform outlet = lighting.Find("Chamber_WallOutlet");
            Assert.IsNotNull(outlet, "South wall Chamber_WallOutlet missing.");
            Assert.IsNotNull(outlet.Find("Outlet_Faceplate"), "Chamber_WallOutlet/Outlet_Faceplate missing.");
            Assert.IsNotNull(outlet.Find("Outlet_Plug"), "Chamber_WallOutlet/Outlet_Plug missing.");
            Assert.IsNotNull(lighting.Find("Cable_Lamp_Cord0"), "Desk lamp power cord Cable_Lamp_Cord0 missing.");
            Assert.IsNotNull(lighting.Find("Cable_Lamp_Cord2"), "Desk lamp power cord Cable_Lamp_Cord2 missing.");

            // 4. Rest Chamber props: sculpted enamel desk lamp, extinguished & recessed backup candle,
            //    sculpted cot pillow, hanging coat/shirt, vintage radio faceplate, and sculpted military jerrycans.
            Transform chamber = geo.Find("Tunnel_RestChamber");
            Assert.IsNotNull(chamber, "Tunnel_RestChamber missing.");

            Transform lampShade = chamber.Find("Chamber_Table/Table_Lamp/Lamp_Shade");
            Assert.IsNotNull(lampShade, "Upgraded Table_Lamp/Lamp_Shade missing.");
            StringAssert.Contains("DeskLampShade", lampShade.GetComponent<MeshFilter>()?.sharedMesh?.name ?? "",
                "Table_Lamp must use sculpted hollow spun-metal DeskLampShade mesh.");

            Transform candle = chamber.Find("Chamber_Table/Table_Candle");
            Assert.IsNotNull(candle, "Table_Candle missing.");
            Assert.Less(candle.localPosition.z, -0.15f,
                "Table_Candle must be positioned back toward the rear edge of the table as an unlit backup.");
            Assert.IsNotNull(candle.Find("Candle_Wick"), "Unlit charred Candle_Wick missing.");
            Transform candleFlame = candle.Find("Candle_Flame");
            Assert.IsNotNull(candleFlame, "Candle_Flame backup child must remain present for future blackout logic.");
            Assert.IsFalse(candleFlame.gameObject.activeSelf,
                "Table_Candle flame must be extinguished (inactive) until future generator-failure backup feature.");

            Transform radioFace = chamber.Find("Chamber_Table/Table_Radio/Radio_Dial");
            Assert.IsNotNull(radioFace, "Table_Radio/Radio_Dial missing.");
            Material radioMat = radioFace.GetComponent<MeshRenderer>()?.sharedMaterial;
            Assert.IsNotNull(radioMat);
            Assert.IsTrue(radioMat.HasProperty("_BaseMap") && radioMat.GetTexture("_BaseMap") != null,
                "Table_Radio dial faceplate must bind procedural speaker-grille & AM/FM dial texture.");

            Transform pillow = chamber.Find("Chamber_Cot/Cot_Pillow");
            Assert.IsNotNull(pillow, "Chamber_Cot/Cot_Pillow missing.");
            StringAssert.Contains("CotPillow", pillow.GetComponent<MeshFilter>()?.sharedMesh?.name ?? "",
                "Cot_Pillow must use sculpted CotPillow mesh.");

            Transform coat = chamber.Find("Chamber_HangingClothes/Hanging_Jacket");
            Assert.IsNotNull(coat, "Chamber_HangingClothes/Hanging_Jacket missing.");
            StringAssert.Contains("HangingCoat", coat.GetComponent<MeshFilter>()?.sharedMesh?.name ?? "",
                "Hanging_Jacket must use sculpted draped HangingCoat mesh.");

            Transform canBody = chamber.Find("Chamber_FuelCan_00/Can_Body");
            Assert.IsNotNull(canBody, "Chamber_FuelCan_00/Can_Body missing.");
            StringAssert.Contains("JerrycanBody", canBody.GetComponent<MeshFilter>()?.sharedMesh?.name ?? "",
                "Fuel cans must use sculpted chamfered military JerrycanBody mesh.");
            Assert.IsNotNull(canBody.GetComponent<BoxCollider>(),
                "Fuel can Can_Body must retain BoxCollider for player raycast pickup.");

            // 5. Shovel near tunnel exit (and all shovels): wooden shaft must seat deeply inside the forged blade socket
            //    with zero gap between handle and steel spade.
            Transform exitShovel = geo.Find("Tunnel_Props/Prop_Shovel_N01");
            Assert.IsNotNull(exitShovel, "Prop_Shovel_N01 near tunnel exit missing.");
            Bounds exitBladeB = exitShovel.Find("Blade").GetComponent<MeshRenderer>().bounds;
            Bounds exitShaftB = exitShovel.Find("Shaft").GetComponent<MeshRenderer>().bounds;
            Assert.LessOrEqual(exitShaftB.min.y, exitBladeB.max.y - 0.08f,
                "Shovel wooden shaft must seat solidly inside the forged steel ferrule socket with zero gap.");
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
