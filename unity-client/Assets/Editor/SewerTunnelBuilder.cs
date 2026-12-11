using System;
using System.Collections.Generic;
using MyVirtualCommunity.Client.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Idempotent Editor builder for the illegal Sewer Tunnel ("El Señor de Los Suelos").
    /// Phase 1: hand-dug tunnel geometry (east + north runs, entrance ramp, deep flat
    /// section, ascent to El Paso), timber shoring and excavation props.
    ///
    /// The tunnel is deliberately NOT a sewer: irregular dirt section, flat-irregular
    /// ceiling, no vault, no water channel, no symmetry. Each 4-6 m segment varies in
    /// width (1.2-1.6 m), height (1.8-2.2 m) and axis (a few cm), generated with a FIXED
    /// seed per segment so every migrate reproduces the same tunnel.
    ///
    /// Route (game coordinates, 1 unit = 1 m, north +Z, east +X), ~560 m horizontal:
    ///   East leg:    X 24 -> 41, Z = 28, floor Y = -3.20 (level). 17 m.
    ///   North ramp:  X = 41, Z 28 -> 53, floor Y -3.20 -> -7.85 (18.6% down). 25 m.
    ///                Wooden steps + handrail (intentional descent-into-the-underworld).
    ///   North underpass (Av. Abasolo slab Y = -5.35): Z 53 -> 66, floor Y = -7.85.
    ///                Crown -5.85, 50 cm below the slab. 13 m.
    ///   North deep (under Rio Bravo, riverbed ~Y -4): Z 66 -> 450, floor Y = -7.85. 384 m.
    ///   North ascent: Z 450 -> 571, floor Y -7.85 -> 0.00 (~6.5% up). 121 m.
    ///   Exit at (41, 571, 0.00). The El Paso manhole and E 6th Ave street are Phase 4;
    ///   the north end is closed with a clean dirt bulkhead (see BuildNorthEndBulkhead).
    ///
    /// The 'SECTOR ESTE / CLAUSURADO' grate (EndGrate_Gardenias_East at 24, -3.20, 28)
    /// lives in BorderCorridorScene and is left intact; this scene is separate.
    /// The metal door, key, rest chamber, generator and bulbs are Phase 2-3, NOT here.
    ///
    /// Safety: the migrate opens SewerTunnelScene, builds/updates ONLY under
    /// SewerTunnel_Root, and saves. It never destroys or disables existing objects.
    /// Ensure helpers configure colliders/meshes/materials only at CREATION; on update
    /// they only move/resize objects and preserve existing state.
    /// </summary>
    public static class SewerTunnelBuilder
    {
        public const string ScenePath = "Assets/Scenes/SewerTunnelScene.unity";
        public const string TunnelRootName = "SewerTunnel_Root";

        // --- Route (game coordinates, 1 unit = 1 m, north +Z, east +X) ---
        private const float GardeniasEastX = 24.00f;   // EndGrate_Gardenias_East X
        private const float GardeniasZ = 28.00f;       // east leg Z
        private const float TunnelAxisX = 41.00f;      // north leg X
        private const float CornerHalfWidth = 0.80f;   // half-width of the 90-degree corner chamber
        private const float EastLegEndX = TunnelAxisX - CornerHalfWidth;     // 40.20 (stops cleanly at corner)
        private const float NorthRampStartZ = GardeniasZ + CornerHalfWidth;  // 28.80 (starts cleanly past corner)
        private const float EntranceFloorY = -3.20f;   // floor at Gardenias (Z = 28)
        private const float DeepFloorY = -7.85f;       // deep flat floor
        public const float ExitShaftFloorY = -2.50f;   // tunnel floor at exit shaft base (Z = 571, ceiling -0.50 below E 6th Ave)
        public const float ElPasoSurfaceY = 0.00f;     // E 6th Ave street surface elevation
        public const float ExitManholeX = 41.00f;
        public const float ExitManholeZ = 571.85f;
        public const string ExitManholeId = "manhole_elpaso_e6th_ave";
        private const float ExitFloorY = ExitShaftFloorY;
        private const float RampDownEndZ = 53.00f;     // end of entrance ramp
        private const float UnderpassEndZ = 66.00f;    // end of underpass section
        private const float DeepEndZ = 450.00f;        // end of deep flat section
        private const float AscentEndZ = 571.00f;      // exit Z
        private const float UnderpassSlabY = -5.35f;   // Av. Abasolo slab (crown must stay below)
        private const float EastToCornerLength = TunnelAxisX - GardeniasEastX; // 17.00 m centerline to corner
        private const float EastLegLength = EastLegEndX - GardeniasEastX;      // 16.20 m (X 24.0 -> 40.2)
        private const float NorthRampLength = RampDownEndZ - NorthRampStartZ;  // 24.20 m (Z 28.8 -> 53.0)
        private const float NorthDeepLength = 397.00f; // Z 53 -> 450
        private const float NorthAscentLength = 121.00f; // Z 450 -> 571

        // --- Section (rudimentary hand-dug dirt walls, clean without jagged protrusions) ---
        private const float NominalWidth = 1.60f;
        private const float WidthJitter = 0.025f;      // subtle +/-2.5 cm variation (avoids coplanar z-fighting without wall ledges)
        private const float NominalHeight = 2.00f;
        private const float HeightJitter = 0.025f;     // subtle +/-2.5 cm variation (underpass crown stays ~ -5.85)
        private const float AxisJitter = 0.0f;         // straight centerline (no awkward wall offsets)
        private const float YawJitterDeg = 0.0f;       // zero yaw skew (eliminates trapezoidal wall slivers)
        private const float FloorYJitter = 0.004f;     // +/-4 mm (breaks coplanar floor tops smoothly)
        private const float MinAdjacentWidthDiff = 0.015f; // adjacent segments never coplanar (>= 1.5 cm)
        private const float SegmentLengthMin = 4.00f;
        private const float SegmentLengthMax = 6.00f;
        public const float WallThickness = 0.25f;
        public const float FloorThickness = 0.30f;
        public const float CeilingThickness = 0.25f;
        private const float AxialOverlap = 0.04f;      // segment boxes overlap the next by 4 cm

        // --- Shoring ---
        private const float ShoringSpacing = 4.00f;
        private const float ShoringSkipChance = 0.20f;
        private const float LowCeilingHeight = 1.90f;  // extra frames where ceiling is low
        private const float PostSize = 0.12f;
        private const float BeamSize = 0.12f;

        // --- Materials & procedural cavern meshes are managed by SewerTunnelCavernMeshGenerator ---

        // --- Phase 3: Rest chamber & lighting constants (mirrored by SewerTunnelTests) ---
        public const float RestChamberTargetZ = 300.00f;
        public const float RestChamberCenterX = 38.05f;
        public const float RestChamberWidthX = 3.50f;
        public const float RestChamberLengthZ = 4.20f;
        public const float RestChamberHeightY = 2.24f;
        public const float RestChamberDoorHalfZ = 0.86f;
        public const float RestChamberDoorHeight = 1.92f;
        public const int TunnelPointLightBudgetMin = 6;
        public const int TunnelPointLightBudgetMax = 8;

        // --- Seeds (fixed, deterministic: same tunnel on every migrate) ---
        private const int EastLegSeed = 1101;
        private const int NorthRampSeed = 2202;
        private const int NorthDeepSeed = 3303;
        private const int NorthAscentSeed = 4404;
        private const int ShoringSeed = 5505;
        private const int PropSeed = 6606;
        private const int BoulderSeed = 7707;

        [MenuItem("My Virtual Community/Remanencia/Migrate Sewer Tunnel")]
        public static void MigrateSewerTunnelAndSave()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {ScenePath}.");
            }

            MigrateInOpenScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Failed to save {ScenePath}.");
            }

            Debug.Log("[SewerTunnelBuilder] Sewer Tunnel migrated and saved cleanly.");
        }

        public static void MigrateInOpenScene(Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Refusing migration outside {ScenePath}.");
            }

            // Re-affirm the 8 critical emissive materials (hotel lights + vault
            // LED) BEFORE building: local re-serialization can drop the _EMISSION
            // keyword (SafeLedAmber did it twice) and the repair must be saved to
            // disk before the tests run in their own Unity process.
            CriticalEmissiveMaterialsHardening.EnsureCriticalEmissiveMaterials();

            // Root: create if missing, never destroy or disable anything.
            GameObject root = GameObject.Find(TunnelRootName);
            if (root == null)
            {
                root = new GameObject(TunnelRootName);
            }

            // Procedural cavern meshes + 512x512 seamless PBR albedo/normal textures + zone materials.
            var cavern = SewerTunnelCavernMeshGenerator.EnsureAllAssets();

            BuildTunnelGeometry(root.transform, cavern);
        }

        // Floor Y along the north leg for a given Z (piecewise linear profile).
        // Stays level through the 90-degree corner chamber (Z <= NorthRampStartZ)
        // before descending down the North ramp to DeepFloorY.
        private static float FloorYAt(float z)
        {
            if (z <= NorthRampStartZ) return EntranceFloorY;
            if (z <= RampDownEndZ)
                return Mathf.Lerp(EntranceFloorY, DeepFloorY, (z - NorthRampStartZ) / (RampDownEndZ - NorthRampStartZ));
            if (z <= DeepEndZ) return DeepFloorY;
            return Mathf.Lerp(DeepFloorY, ExitFloorY, (z - DeepEndZ) / (AscentEndZ - DeepEndZ));
        }

        private static GameObject EnsureChild(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t != null) return t.gameObject;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        // State-preserving box: at creation it gets a collider (per addCollider), a
        // material and TwoSided shadows; on update it only moves/resizes/re-materials
        // and NEVER touches enabled state or the collider.
        private static GameObject EnsureBox(string name, Transform parent, Vector3 localPos,
            Vector3 localScale, Quaternion localRot, Material mat, bool addCollider)
        {
            Transform t = parent.Find(name);
            GameObject go;
            if (t == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent, false);
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                if (!addCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            else
            {
                go = t.gameObject;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = mat;
            }
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = localRot;
            return go;
        }

        private static GameObject EnsureCylinder(string name, Transform parent, Vector3 localPos,
            Vector3 localScale, Quaternion localRot, Material mat, bool addCollider)
        {
            Transform t = parent.Find(name);
            GameObject go;
            if (t == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = name;
                go.transform.SetParent(parent, false);
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                if (!addCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            else
            {
                go = t.gameObject;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = mat;
            }
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = localRot;
            return go;
        }

        private static GameObject EnsureSphere(string name, Transform parent, Vector3 localPos,
            Vector3 localScale, Material mat, bool addCollider)
        {
            Transform t = parent.Find(name);
            GameObject go;
            if (t == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = name;
                go.transform.SetParent(parent, false);
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (!addCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            else
            {
                go = t.gameObject;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = mat;
            }
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = Quaternion.identity;
            return go;
        }

        // Visual-only custom procedural mesh (no collider — outer structural boxes own collision).
        private static GameObject EnsureCustomMesh(string name, Transform parent, Mesh mesh,
            Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
        {
            Transform t = parent.Find(name);
            GameObject go;
            if (t == null)
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            }
            else
            {
                go = t.gameObject;
                var mf = go.GetComponent<MeshFilter>();
                if (mf == null) mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr == null) mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            }
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = localRot;
            return go;
        }

        private static void PruneUnvisitedChildren(Transform parent, HashSet<string> keepNames)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (!keepNames.Contains(child.name))
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        private static void BuildTunnelGeometry(Transform root, SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            GameObject geo = EnsureChild(root, "Tunnel_Geometry");
            GameObject eastLeg = EnsureChild(geo.transform, "Tunnel_EastLeg");
            GameObject northLeg = EnsureChild(geo.transform, "Tunnel_NorthLeg");

            // East leg: X 24.0 -> 40.2, Z = 28, floor -3.20 (level). Stops flush at corner chamber.
            var eastKeep = new HashSet<string>(StringComparer.Ordinal);
            BuildStraightRun(eastLeg.transform, "Seg_E_", EastLegSeed,
                new Vector3(GardeniasEastX, EntranceFloorY, GardeniasZ), Vector3.right,
                EastLegLength, EntranceFloorY, EntranceFloorY, cavern, eastKeep, 3, float.NaN, out _);
            PruneUnvisitedChildren(eastLeg.transform, eastKeep);

            // Sealed 90-degree corner chamber at (X = 41, Y = -3.20, Z = 28) with sculpted rocky lining + corner timbers.
            BuildCornerChamber(geo.transform, cavern);

            // North leg in three constant-slope sub-runs so no segment straddles a kink.
            var northKeep = new HashSet<string>(StringComparer.Ordinal);
            // Ramp down: Z 28.8 -> 53.0, floor -3.20 -> -7.85 (7 segments so Seg_NA_000 sits near Z ~ 30.5).
            BuildStraightRun(northLeg.transform, "Seg_NA_", NorthRampSeed,
                new Vector3(TunnelAxisX, EntranceFloorY, NorthRampStartZ), Vector3.forward,
                NorthRampLength, EntranceFloorY, DeepFloorY, cavern, northKeep, 7, float.NaN, out _);
            // Deep flat: Z 53 -> 450, floor -7.85. Carves the West doorway opening on the segment nearest Z = 300.
            BuildStraightRun(northLeg.transform, "Seg_NB_", NorthDeepSeed,
                new Vector3(TunnelAxisX, DeepFloorY, RampDownEndZ), Vector3.forward,
                NorthDeepLength, DeepFloorY, DeepFloorY, cavern, northKeep, 0, RestChamberTargetZ, out float chamberZ);
            // Ascent: Z 450 -> 571, floor -7.85 -> 0.00.
            BuildStraightRun(northLeg.transform, "Seg_NC_", NorthAscentSeed,
                new Vector3(TunnelAxisX, DeepFloorY, DeepEndZ), Vector3.forward,
                NorthAscentLength, DeepFloorY, ExitFloorY, cavern, northKeep, 0, float.NaN, out _);
            PruneUnvisitedChildren(northLeg.transform, northKeep);

            // Outer dirt seals at slope transitions (Z = 53 and Z = 450) + west entrance backing cap.
            BuildSlopeTransitionSeals(geo.transform, cavern.DarkEarthBackingMat, cavern.DarkEarthBackingMat);

            // Embedded subterranean rocks/boulders along cavern wall bases and ceiling haunches.
            BuildCavernBoulders(geo.transform, cavern, chamberZ);

            BuildShoring(geo.transform, cavern.TimberRoughMat, chamberZ);
            BuildRampStepsAndHandrail(geo.transform, cavern.TimberRoughMat);
            BuildProps(geo.transform, cavern.DryEarthMatA, cavern.DarkEarthBackingMat, cavern.TimberRoughMat, chamberZ);
            BuildRestChamberAndLighting(geo.transform, cavern, chamberZ);
            BuildElPasoExitAndStreet(geo.transform, cavern);
            BuildReturnTrigger(geo.transform);
        }

        // Selects the geological cavern wall/ceiling material for a segment based on its world
        // position along the 560 m route:
        //   - Zone 1 (Z < 62): Dry sandy earth & gravel (East leg + ramp), warm ochre/brown A/B tones.
        //   - Transition 1 (Z 62..78): Interleaved dry earth & dark wet river clay.
        //   - Zone 2 (Z 78..365): Dark wet clay & silt under Rio Bravo, umber/slate A/B tones + rock pockets.
        //   - Transition 2 (Z 365..395): Interleaved wet clay & rocky caliche.
        //   - Zone 3 (Z >= 395): Fractured caliche rock & iron terracotta ascent toward El Paso.
        private static Material SelectZoneWallMaterial(Vector3 worldCenter, int segIndex, int runSeed,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            int hash = Math.Abs((runSeed * 31 + segIndex * 17) ^ (segIndex * 7));
            float z = worldCenter.z;

            if (z < 62f)
            {
                if (z > 44f && (hash % 5 == 0)) return cavern.CalicheRockMatB;
                return (hash % 2 == 0) ? cavern.DryEarthMatA : cavern.DryEarthMatB;
            }
            if (z < 78f)
            {
                return (hash % 2 == 0) ? cavern.DryEarthMatB : cavern.WetClayMatA;
            }
            if (z < 365f)
            {
                // Occasional embedded rock or darker earth vein breaks monotony across the 300 m river crossing.
                int slot = hash % 7;
                if (slot == 0) return cavern.CalicheRockMatB;
                if (slot == 3) return cavern.DryEarthMatB;
                return (slot % 2 == 1) ? cavern.WetClayMatA : cavern.WetClayMatB;
            }
            if (z < 395f)
            {
                return (hash % 2 == 0) ? cavern.WetClayMatA : cavern.CalicheRockMatB;
            }
            if (z > 540f && (hash % 3 == 0))
            {
                return cavern.DryEarthMatA;
            }
            return (hash % 2 == 0) ? cavern.CalicheRockMatA : cavern.CalicheRockMatB;
        }

        // Sealed 90-degree corner chamber connecting East leg (X <= 40.20) to North ramp
        // (Z >= 28.80) around (X = 41.0, Y = -3.20, Z = 28.0). Keeps the full interior
        // open and walkable while sealing the East/South outer walls, floor, ceiling,
        // and the +0.38 m roof wedge created by the downward-pitched North ramp, lined
        // inside with a sculpted rocky cavern shell.
        private static void BuildCornerChamber(Transform geo, SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            GameObject corner = EnsureChild(geo, "Tunnel_Corner_EastNorth");
            corner.transform.position = new Vector3(TunnelAxisX, EntranceFloorY, GardeniasZ);
            corner.transform.rotation = Quaternion.identity;

            var keep = new HashSet<string>(StringComparer.Ordinal);
            Material backingMat = cavern.DarkEarthBackingMat;
            Material timberMat = cavern.TimberRoughMat;
            float outerHalfW = CornerHalfWidth + 0.02f; // 0.82 m inner face, zero z-fighting with segments
            float wallH = NominalHeight + FloorThickness + CeilingThickness + 0.45f; // 3.00 m tall
            float wallCenterY = NominalHeight * 0.5f - 0.10f; // covers -0.60..+2.40 local Y

            // Floor: spans X [-1.05..+1.15], Z [-1.05..+0.84], top at local Y = 0 (-3.20 world).
            EnsureBox("Corner_Floor", corner.transform,
                new Vector3(0.05f, -FloorThickness * 0.5f, -0.105f),
                new Vector3(2.20f, FloorThickness, 1.89f),
                Quaternion.identity, cavern.FloorEarthMat, true);
            keep.Add("Corner_Floor");

            // Ceiling: spans X [-1.05..+1.15], Z [-1.05..+1.65] (extends to world Z = 29.65 to seal ramp pitch wedge).
            // Bottom at local Y = NominalHeight + 0.03f (-1.17 world).
            EnsureBox("Corner_Ceiling", corner.transform,
                new Vector3(0.05f, NominalHeight + 0.03f + CeilingThickness * 0.5f, 0.30f),
                new Vector3(2.20f, CeilingThickness, 2.70f),
                Quaternion.identity, backingMat, true);
            keep.Add("Corner_Ceiling");

            // East outer wall: inner face at local X = +0.82 (world X = 41.82), spans Z [-1.05..+1.65].
            EnsureBox("Corner_Wall_East", corner.transform,
                new Vector3(outerHalfW + WallThickness * 0.5f, wallCenterY, 0.30f),
                new Vector3(WallThickness, wallH, 2.70f),
                Quaternion.identity, backingMat, true);
            keep.Add("Corner_Wall_East");

            // South outer wall: inner face at local Z = -0.82 (world Z = 27.18), spans X [-1.05..+1.15].
            EnsureBox("Corner_Wall_South", corner.transform,
                new Vector3(0.05f, wallCenterY, -(outerHalfW + WallThickness * 0.5f)),
                new Vector3(2.20f, wallH, WallThickness),
                Quaternion.identity, backingMat, true);
            keep.Add("Corner_Wall_South");

            // West ramp cheek wall: starts strictly at local Z = +0.80 (world Z = 28.80) so it NEVER
            // blocks the East leg opening, and extends north to Z = +1.65 to seal the ramp's west wedge.
            EnsureBox("Corner_Wall_WestCheek", corner.transform,
                new Vector3(-(outerHalfW + WallThickness * 0.5f), wallCenterY, 1.225f),
                new Vector3(WallThickness, wallH, 0.85f),
                Quaternion.identity, backingMat, true);
            keep.Add("Corner_Wall_WestCheek");

            // Sculpted organic rocky lining inside the corner chamber (no collider; pure cavern visual).
            EnsureCustomMesh("Corner_CavernLining", corner.transform, cavern.CornerShellMesh,
                Vector3.zero, Vector3.one, Quaternion.identity, cavern.DryEarthMatA);
            keep.Add("Corner_CavernLining");

            // Dedicated wooden corner shoring posts tucked flush against the four corner angles
            // (clear interior passage > 1.32 m wide in both East and North directions).
            float postOffset = 0.72f;
            float postH = 2.08f;
            float beamLen = 1.56f;
            EnsureBox("Corner_Post_NW", corner.transform,
                new Vector3(-postOffset, postH * 0.5f, postOffset),
                new Vector3(PostSize, postH, PostSize),
                Quaternion.identity, timberMat, true);
            keep.Add("Corner_Post_NW");
            EnsureBox("Corner_Post_NE", corner.transform,
                new Vector3(postOffset, postH * 0.5f, postOffset),
                new Vector3(PostSize, postH, PostSize),
                Quaternion.identity, timberMat, true);
            keep.Add("Corner_Post_NE");
            EnsureBox("Corner_Post_SW", corner.transform,
                new Vector3(-postOffset, postH * 0.5f, -postOffset),
                new Vector3(PostSize, postH, PostSize),
                Quaternion.identity, timberMat, true);
            keep.Add("Corner_Post_SW");
            EnsureBox("Corner_Post_SE", corner.transform,
                new Vector3(postOffset, postH * 0.5f, -postOffset),
                new Vector3(PostSize, postH, PostSize),
                Quaternion.identity, timberMat, true);
            keep.Add("Corner_Post_SE");

            // Overhead corner timber crossbeams framing the East entry and North ramp exit.
            EnsureBox("Corner_Beam_West", corner.transform,
                new Vector3(-postOffset, 1.94f, 0f),
                new Vector3(BeamSize, BeamSize, beamLen),
                Quaternion.identity, timberMat, false);
            keep.Add("Corner_Beam_West");
            EnsureBox("Corner_Beam_North", corner.transform,
                new Vector3(0f, 1.94f, postOffset),
                new Vector3(beamLen, BeamSize, BeamSize),
                Quaternion.identity, timberMat, false);
            keep.Add("Corner_Beam_North");
            EnsureBox("Corner_Beam_East", corner.transform,
                new Vector3(postOffset, 1.94f, 0f),
                new Vector3(BeamSize, BeamSize, beamLen),
                Quaternion.identity, timberMat, false);
            keep.Add("Corner_Beam_East");

            PruneUnvisitedChildren(corner.transform, keep);
        }

        // Outer dirt collars sealing the slope kinks (Z = 53 ramp->deep and Z = 450 deep->ascent)
        // plus a dark backing cap behind the west entrance return trigger so no skybox can leak.
        private static void BuildSlopeTransitionSeals(Transform geo, Material dirtMat, Material dirtDarkMat)
        {
            GameObject seals = EnsureChild(geo, "Tunnel_TransitionSeals");
            seals.transform.position = Vector3.zero;
            seals.transform.rotation = Quaternion.identity;

            var keep = new HashSet<string>(StringComparer.Ordinal);
            BuildOuterCollar(seals.transform, "Seal_RampBottom_",
                new Vector3(TunnelAxisX, DeepFloorY, RampDownEndZ + 0.05f), 0.90f, dirtMat, keep);
            BuildOuterCollar(seals.transform, "Seal_AscentStart_",
                new Vector3(TunnelAxisX, DeepFloorY, DeepEndZ), 0.90f, dirtMat, keep);

            // Dark backing behind X = 24.0 (west of Tunnel_ReturnTrigger at X = 23.8, no collider).
            EnsureBox("Seal_WestEntranceBack", seals.transform,
                new Vector3(GardeniasEastX - 0.55f, EntranceFloorY + 1.00f, GardeniasZ),
                new Vector3(0.20f, 2.50f, 2.30f),
                Quaternion.identity, dirtDarkMat, false);
            keep.Add("Seal_WestEntranceBack");

            PruneUnvisitedChildren(seals.transform, keep);
        }

        private static void BuildOuterCollar(Transform parent, string prefix, Vector3 centerFloor,
            float lengthZ, Material dirtMat, HashSet<string> keep)
        {
            // Placed slightly outside the nominal +/-0.80 m walls & 2.00 m roof (and safely
            // below UnderpassSlabY = -5.35 at Z = 53) so they never intrude into the tunnel.
            float outerHalfW = CornerHalfWidth + 0.04f;
            float wallH = NominalHeight + FloorThickness + CeilingThickness + 0.20f;
            EnsureBox(prefix + "Floor", parent,
                centerFloor + new Vector3(0f, -FloorThickness * 0.5f - 0.04f, 0f),
                new Vector3(2.20f, FloorThickness, lengthZ),
                Quaternion.identity, dirtMat, false);
            keep.Add(prefix + "Floor");

            EnsureBox(prefix + "Ceiling", parent,
                centerFloor + new Vector3(0f, NominalHeight + 0.04f + CeilingThickness * 0.5f, 0f),
                new Vector3(2.20f, CeilingThickness, lengthZ),
                Quaternion.identity, dirtMat, false);
            keep.Add(prefix + "Ceiling");

            EnsureBox(prefix + "WallW", parent,
                centerFloor + new Vector3(-(outerHalfW + WallThickness * 0.5f), NominalHeight * 0.5f, 0f),
                new Vector3(WallThickness, wallH, lengthZ),
                Quaternion.identity, dirtMat, false);
            keep.Add(prefix + "WallW");

            EnsureBox(prefix + "WallE", parent,
                centerFloor + new Vector3(outerHalfW + WallThickness * 0.5f, NominalHeight * 0.5f, 0f),
                new Vector3(WallThickness, wallH, lengthZ),
                Quaternion.identity, dirtMat, false);
            keep.Add(prefix + "WallE");
        }

        // One straight run of hand-dug cavern segments. Each segment keeps airtight outer
        // structural boxes (colliders + backing) and adds a sculpted 3D organic cavern shell
        // plus a bumpy gravelled floor mesh using geological zone PBR materials.
        private static void BuildStraightRun(Transform legParent, string prefix, int seed,
            Vector3 start, Vector3 dir, float runLength, float startFloorY, float endFloorY,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, HashSet<string> keepNames,
            int forcedSegmentCount, float westPortalTargetZ, out float resolvedPortalZ)
        {
            resolvedPortalZ = RestChamberTargetZ;
            int n = forcedSegmentCount > 0
                ? forcedSegmentCount
                : Mathf.Max(1, Mathf.RoundToInt(runLength / 5.0f));
            float baseLen = runLength / n;

            // Pass 1: per-segment parameters (deterministic, fixed seed per segment).
            float[] lengths = new float[n];
            float[] widths = new float[n];
            float[] heights = new float[n];
            float[] laterals = new float[n];
            float[] yawJitters = new float[n];
            float[] floorYJitters = new float[n];
            float prevWidth = -1f;
            for (int i = 0; i < n; i++)
            {
                System.Random rng = new System.Random(seed + i);
                float lenFactor = 0.9f + (float)rng.NextDouble() * 0.2f; // 0.9-1.1
                lengths[i] = baseLen * lenFactor;
                float w = NominalWidth + ((float)rng.NextDouble() * 2f - 1f) * WidthJitter;
                if (prevWidth > 0f && Mathf.Abs(w - prevWidth) < MinAdjacentWidthDiff)
                {
                    w = (prevWidth + MinAdjacentWidthDiff <= NominalWidth + WidthJitter)
                        ? prevWidth + MinAdjacentWidthDiff
                        : prevWidth - MinAdjacentWidthDiff;
                    w = Mathf.Clamp(w, NominalWidth - WidthJitter, NominalWidth + WidthJitter);
                }
                widths[i] = w;
                heights[i] = NominalHeight + ((float)rng.NextDouble() * 2f - 1f) * HeightJitter;
                laterals[i] = ((float)rng.NextDouble() * 2f - 1f) * AxisJitter;
                yawJitters[i] = ((float)rng.NextDouble() * 2f - 1f) * YawJitterDeg;
                floorYJitters[i] = ((float)rng.NextDouble() * 2f - 1f) * FloorYJitter;
                prevWidth = w;
            }
            // Normalise lengths so they sum exactly to the run length.
            float total = 0f;
            for (int i = 0; i < n; i++) total += lengths[i];
            float scale = runLength / total;
            for (int i = 0; i < n; i++) lengths[i] *= scale;

            // Optional: find the single segment nearest westPortalTargetZ to carve the Phase 3 doorway.
            int portalIdx = -1;
            if (!float.IsNaN(westPortalTargetZ))
            {
                float sScan = 0f;
                float bestDist = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    float sMidScan = sScan + lengths[i] * 0.5f;
                    float zMidScan = (start + dir * sMidScan).z;
                    float dist = Mathf.Abs(zMidScan - westPortalTargetZ);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        portalIdx = i;
                        resolvedPortalZ = zMidScan;
                    }
                    sScan += lengths[i];
                }
            }

            // Pass 2: build the segments.
            Vector3 lateralDir = Vector3.Cross(Vector3.up, dir);
            float slope = (endFloorY - startFloorY) / runLength;
            float s = 0f;
            for (int i = 0; i < n; i++)
            {
                float segLen = lengths[i];
                float sMid = s + segLen * 0.5f;
                Vector3 center = start + dir * sMid;
                center.y = Mathf.Lerp(startFloorY, endFloorY, sMid / runLength);
                Vector3 pos = center + lateralDir * laterals[i];
                Vector3 forward = dir;
                forward.y = slope;
                forward.Normalize();
                forward = Quaternion.AngleAxis(yawJitters[i], Vector3.up) * forward;
                Quaternion rot = Quaternion.LookRotation(forward, Vector3.up);
                string segName = $"{prefix}{i:000}";
                bool isWestPortal = (i == portalIdx);
                Material wallMat = SelectZoneWallMaterial(pos, i, seed, cavern);
                Mesh shellMesh = isWestPortal
                    ? cavern.WestPortalShellMesh
                    : cavern.ShellMeshes[Math.Abs(seed + i) % cavern.ShellMeshes.Length];
                Mesh floorMesh = cavern.FloorMeshes[Math.Abs(seed + i) % cavern.FloorMeshes.Length];
                EnsureSegment(legParent, segName, pos, rot,
                    widths[i], heights[i], segLen, floorYJitters[i],
                    cavern.DarkEarthBackingMat, cavern.FloorEarthMat, wallMat, shellMesh, floorMesh, isWestPortal);
                keepNames.Add(segName);
                s += segLen;
            }
        }

        // One hand-dug cavern segment: outer structural boxes guarantee airtight collision,
        // zero skybox leaks and exact profile metrics; sculpted CavernShell + CavernFloor
        // line the interior with rocky/earthy 3D relief and geological zone PBR textures.
        // When hasWestPortal is true (the single segment at Z ~ 300), Wall_West is split
        // cleanly around the 1.72 m x 1.92 m doorway into the Phase 3 rest chamber while
        // keeping Wall_West.localPosition.x intact for profile-width invariants.
        private static void EnsureSegment(Transform legParent, string name, Vector3 worldPos,
            Quaternion worldRot, float width, float height, float length, float floorYJitter,
            Material backingMat, Material floorMat, Material wallMat, Mesh shellMesh, Mesh floorMesh,
            bool hasWestPortal)
        {
            Transform t = legParent.Find(name);
            GameObject segGo;
            if (t == null)
            {
                segGo = new GameObject(name);
                segGo.transform.SetParent(legParent, false);
            }
            else
            {
                segGo = t.gameObject;
            }
            segGo.transform.position = worldPos;
            segGo.transform.rotation = worldRot;

            float halfW = width * 0.5f;
            float boxLen = length + AxialOverlap;
            // Floor: top at local Y = floorYJitter, spans the full width under the walls.
            EnsureBox("Floor", segGo.transform,
                new Vector3(0f, -FloorThickness * 0.5f + floorYJitter, 0f),
                new Vector3(width + 2f * WallThickness, FloorThickness, boxLen),
                Quaternion.identity, floorMat, true);
            // Outer structural walls + ceiling (airtight colliders & dark earth backing behind shell).
            float wallH = height + FloorThickness + CeilingThickness;
            float wallCenterY = height * 0.5f + (CeilingThickness - FloorThickness) * 0.5f;
            float westWallX = -(halfW + WallThickness * 0.5f);
            if (hasWestPortal)
            {
                float halfLen = boxLen * 0.5f;
                float jambLen = Mathf.Max(0.20f, halfLen - RestChamberDoorHalfZ);
                float jambCenterZ = RestChamberDoorHalfZ + jambLen * 0.5f;
                // Keep exact westWallX on Wall_West (south jamb) so SegmentWidth() invariant holds.
                EnsureBox("Wall_West", segGo.transform,
                    new Vector3(westWallX, wallCenterY, -jambCenterZ),
                    new Vector3(WallThickness, wallH, jambLen),
                    Quaternion.identity, backingMat, true);
                EnsureBox("Wall_West_NorthJamb", segGo.transform,
                    new Vector3(westWallX, wallCenterY, jambCenterZ),
                    new Vector3(WallThickness, wallH, jambLen),
                    Quaternion.identity, backingMat, true);
                float lintelBottom = RestChamberDoorHeight;
                float lintelTop = height + CeilingThickness;
                float lintelH = Mathf.Max(0.16f, lintelTop - lintelBottom);
                EnsureBox("Wall_West_Lintel", segGo.transform,
                    new Vector3(westWallX, lintelBottom + lintelH * 0.5f, 0f),
                    new Vector3(WallThickness, lintelH, RestChamberDoorHalfZ * 2f + 0.08f),
                    Quaternion.identity, backingMat, true);
            }
            else
            {
                EnsureBox("Wall_West", segGo.transform,
                    new Vector3(westWallX, wallCenterY, 0f),
                    new Vector3(WallThickness, wallH, boxLen),
                    Quaternion.identity, backingMat, true);
                Transform strayNorth = segGo.transform.Find("Wall_West_NorthJamb");
                if (strayNorth != null) UnityEngine.Object.DestroyImmediate(strayNorth.gameObject);
                Transform strayLintel = segGo.transform.Find("Wall_West_Lintel");
                if (strayLintel != null) UnityEngine.Object.DestroyImmediate(strayLintel.gameObject);
            }
            EnsureBox("Wall_East", segGo.transform,
                new Vector3(halfW + WallThickness * 0.5f, wallCenterY, 0f),
                new Vector3(WallThickness, wallH, boxLen),
                Quaternion.identity, backingMat, true);
            EnsureBox("Ceiling", segGo.transform,
                new Vector3(0f, height + CeilingThickness * 0.5f, 0f),
                new Vector3(width + 2f * WallThickness, CeilingThickness, boxLen),
                Quaternion.identity, backingMat, true);

            // Sculpted interior cavern lining (organic earthen/rocky walls + hand-carved arch ceiling).
            EnsureCustomMesh("CavernShell", segGo.transform, shellMesh,
                Vector3.zero,
                new Vector3(width, height, boxLen),
                Quaternion.identity, wallMat);

            // Uneven packed-earth visual floor strip with world-scaled gravel UVs.
            EnsureCustomMesh("CavernFloor", segGo.transform, floorMesh,
                new Vector3(0f, floorYJitter, 0f),
                new Vector3(width, 1f, boxLen),
                Quaternion.identity, floorMat);
        }

        // Half-embedded subterranean stones & boulders along lower wall bases, ceiling haunches,
        // and the 90-degree corner outer edges (visual only, strictly clear of the walking lane
        // and the Phase 3 rest chamber doorway).
        private static void BuildCavernBoulders(Transform geo, SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, float chamberZ)
        {
            GameObject bouldersRoot = EnsureChild(geo, "Tunnel_CavernBoulders");
            bouldersRoot.transform.position = Vector3.zero;
            bouldersRoot.transform.rotation = Quaternion.identity;

            var keep = new HashSet<string>(StringComparer.Ordinal);
            System.Random rng = new System.Random(BoulderSeed);
            int idx = 0;

            for (float s = 3.5f; s <= 557.0f; s += 5.8f)
            {
                float sj = s + ((float)rng.NextDouble() * 2f - 1f) * 1.4f;
                // Keep the immediate entrance trigger clear; corner has its own boulders below.
                if (sj < 2.5f || (sj > 15.8f && sj < 18.8f)) continue;
                if (rng.NextDouble() < 0.18) continue;

                CenterlinePoint(sj, out Vector3 pos, out Vector3 dir, out float _);
                Vector3 lateralDir = Vector3.Cross(Vector3.up, dir);
                float side = (rng.NextDouble() < 0.5) ? -1f : 1f;
                // Never place a West-side boulder floating inside the rest chamber doorway.
                if (dir.z > 0.5f && side < 0f && Mathf.Abs(pos.z - chamberZ) < 1.55f) continue;
                bool isUpperHaunch = rng.NextDouble() < 0.34;

                float latDist = isUpperHaunch
                    ? 0.68f + (float)rng.NextDouble() * 0.07f
                    : 0.72f + (float)rng.NextDouble() * 0.08f;
                float yOff = isUpperHaunch
                    ? 1.56f + (float)rng.NextDouble() * 0.24f
                    : 0.06f + (float)rng.NextDouble() * 0.28f;

                float sx = 0.28f + (float)rng.NextDouble() * 0.26f;
                float sy = 0.22f + (float)rng.NextDouble() * 0.24f;
                float sz = 0.32f + (float)rng.NextDouble() * 0.34f;
                Quaternion rot = Quaternion.Euler(
                    (float)rng.NextDouble() * 360f,
                    (float)rng.NextDouble() * 360f,
                    (float)rng.NextDouble() * 360f);

                Mesh bMesh = cavern.BoulderMeshes[idx % cavern.BoulderMeshes.Length];
                Material bMat = (idx % 3 == 0) ? cavern.CalicheRockMatB : cavern.BoulderRockMat;
                string bName = $"Boulder_{idx:000}";
                EnsureCustomMesh(bName, bouldersRoot.transform, bMesh,
                    pos + lateralDir * (side * latDist) + Vector3.up * yOff,
                    new Vector3(sx, sy, sz), rot, bMat);
                keep.Add(bName);
                idx++;
            }

            // Dedicated half-buried rocks tucked into the outer SE/NE edges of the 90-degree corner.
            Vector3[] cornerRocks =
            {
                new Vector3(41.76f, EntranceFloorY + 0.14f, 27.34f),
                new Vector3(41.74f, EntranceFloorY + 1.66f, 28.25f),
                new Vector3(40.70f, EntranceFloorY + 0.12f, 27.24f),
            };
            for (int c = 0; c < cornerRocks.Length; c++)
            {
                string cName = $"Boulder_Corner_{c:00}";
                EnsureCustomMesh(cName, bouldersRoot.transform,
                    cavern.BoulderMeshes[c % cavern.BoulderMeshes.Length],
                    cornerRocks[c],
                    new Vector3(0.38f, 0.30f, 0.42f),
                    Quaternion.Euler(18f * c, 45f * c, 12f * c),
                    cavern.BoulderRockMat);
                keep.Add(cName);
            }

            PruneUnvisitedChildren(bouldersRoot.transform, keep);
        }

        // Centerline point for an arc length s along the whole route (s = 0 at X = 24,
        // Z = 28; s = 17 at the corner X = 41, Z = 28; s = 560 at the exit X = 41, Z = 571).
        private static void CenterlinePoint(float s, out Vector3 pos, out Vector3 dir, out float slope)
        {
            if (s <= EastToCornerLength)
            {
                pos = new Vector3(GardeniasEastX + s, EntranceFloorY, GardeniasZ);
                dir = Vector3.right;
                slope = 0f;
            }
            else
            {
                float z = GardeniasZ + (s - EastToCornerLength);
                pos = new Vector3(TunnelAxisX, FloorYAt(z), z);
                dir = Vector3.forward;
                slope = (FloorYAt(z + 0.5f) - FloorYAt(z - 0.5f)) / 1.0f;
            }
        }

        // Timber shoring: two posts tucked against the walls + one crossbeam every ~4 m
        // (20% skipped, seeded). Skips the 90-degree corner zone (s in [15.2, 19.2]) and
        // the Phase 3 rest chamber doorway (|z - chamberZ| < 1.45 m).
        private static void BuildShoring(Transform geo, Material timberMat, float chamberZ)
        {
            GameObject shorings = EnsureChild(geo, "Tunnel_Shorings");
            var keep = new HashSet<string>(StringComparer.Ordinal);
            System.Random rng = new System.Random(ShoringSeed);
            int frameIndex = 0;
            for (float s = 2.0f; s <= 559.0f; s += ShoringSpacing)
            {
                // Irregular spacing: jitter the position and skip ~20% of frames.
                float sj = s + ((float)rng.NextDouble() * 2f - 1f) * 0.3f;
                if (rng.NextDouble() < ShoringSkipChance) continue;
                // Keep the 90-degree corner turn clear (handled by Corner_Post_* / Corner_Beam_*).
                if (sj > 15.2f && sj < 19.2f) continue;
                CenterlinePoint(sj, out Vector3 pos, out Vector3 dir, out float slope);
                // Keep the Phase 3 rest chamber doorway clear (framed by its own timber portal).
                if (dir.z > 0.5f && Mathf.Abs(pos.z - chamberZ) < 1.45f) continue;
                string prefix = $"Shore_{frameIndex:000}_";
                BuildShoringFrame(shorings.transform, prefix, pos, dir, timberMat, keep);
                frameIndex++;
            }

            PruneUnvisitedChildren(shorings.transform, keep);
        }

        private static void BuildShoringFrame(Transform parent, string prefix, Vector3 pos, Vector3 dir,
            Material timberMat, HashSet<string> keep)
        {
            // Posts tucked flush against the 1.60 m walls at +/-0.72 m lateral (leaving 1.32 m
            // clear walking corridor), 2.08 m tall; crossbeam across at 1.94 m.
            Vector3 lateralDir = Vector3.Cross(Vector3.up, dir);
            Vector3 beamDir = lateralDir; // beam spans the width
            float postOffset = 0.72f;
            float postH = 2.08f;
            float beamLen = 1.56f;
            EnsureBox(prefix + "PostW", parent,
                pos + lateralDir * -postOffset + Vector3.up * (postH * 0.5f),
                new Vector3(PostSize, postH, PostSize),
                Quaternion.identity, timberMat, true);
            keep.Add(prefix + "PostW");
            EnsureBox(prefix + "PostE", parent,
                pos + lateralDir * postOffset + Vector3.up * (postH * 0.5f),
                new Vector3(PostSize, postH, PostSize),
                Quaternion.identity, timberMat, true);
            keep.Add(prefix + "PostE");
            // Beam: long axis along the width (lateral). Build it as an axis-aligned
            // box: for the north leg the width is along X, for the east leg along Z.
            Vector3 beamScale = Mathf.Abs(beamDir.x) > 0.5f
                ? new Vector3(beamLen, BeamSize, BeamSize)
                : new Vector3(BeamSize, BeamSize, beamLen);
            EnsureBox(prefix + "Beam", parent,
                pos + Vector3.up * 1.94f,
                beamScale,
                Quaternion.identity, timberMat, false);
            keep.Add(prefix + "Beam");
        }

        // Entrance ramp (Z 28.8 -> 53.0): wooden steps + a handrail on the west side.
        // Both the steps and the handrail start cleanly inside the ramp (Z = 29.20) and
        // terminate flush on support posts (Z = 29.20 .. 52.20) with zero overhang into
        // the 90-degree corner chamber.
        private static void BuildRampStepsAndHandrail(Transform geo, Material timberMat)
        {
            GameObject ramp = EnsureChild(geo, "Tunnel_RampSteps");
            var keep = new HashSet<string>(StringComparer.Ordinal);
            float stepRise = 0.12f;
            float railStartZ = 29.20f;
            float railEndZ = 52.40f;
            int stepIndex = 0;
            for (float z = 29.40f; z <= 52.41f; z += 1.0f)
            {
                float floorY = FloorYAt(z);
                string stepName = $"Step_{stepIndex:00}";
                EnsureBox(stepName, ramp.transform,
                    new Vector3(TunnelAxisX, floorY + stepRise * 0.5f, z),
                    new Vector3(1.44f, stepRise, 0.42f),
                    Quaternion.identity, timberMat, true);
                keep.Add(stepName);
                stepIndex++;
            }

            // Handrail: sloped rail along the west side (X = 41 - 0.68), ~0.90 m above
            // the floor, running strictly from Handrail_Post_0 (Z = 29.20) to
            // Handrail_Post_5 (Z = 52.20) with zero protrusion into the 90-degree corner.
            // NOTE: the Euler X angle is the NEGATIVE of Atan(slope): Rx(theta) maps
            // local +Z to (0, -sin(theta), cos(theta)), so a descending ramp needs +theta.
            float railX = TunnelAxisX - 0.68f;
            float yStart = FloorYAt(railStartZ) + 0.90f;
            float yEnd = FloorYAt(railEndZ) + 0.90f;
            float spanZ = railEndZ - railStartZ;
            float dy = yEnd - yStart;
            float rampSlope = dy / spanZ;
            float railLen = Mathf.Sqrt(spanZ * spanZ + dy * dy);
            float railMidZ = (railStartZ + railEndZ) * 0.5f;
            float railMidY = (yStart + yEnd) * 0.5f;
            Quaternion railRot = Quaternion.Euler(-Mathf.Atan(rampSlope) * Mathf.Rad2Deg, 0f, 0f);
            EnsureBox("Handrail_Rail", ramp.transform,
                new Vector3(railX, railMidY, railMidZ),
                new Vector3(0.08f, 0.08f, railLen),
                railRot, timberMat, false);
            keep.Add("Handrail_Rail");

            const int postCount = 6;
            for (int i = 0; i < postCount; i++)
            {
                float z = Mathf.Lerp(railStartZ, railEndZ, i / (float)(postCount - 1));
                float floorY = FloorYAt(z);
                string postName = $"Handrail_Post_{i}";
                EnsureBox(postName, ramp.transform,
                    new Vector3(railX, floorY + 0.45f, z),
                    new Vector3(0.08f, 0.90f, 0.08f),
                    Quaternion.identity, timberMat, false);
                keep.Add(postName);
            }

            PruneUnvisitedChildren(ramp.transform, keep);
        }

        // Excavation props: few, asymmetric, "menos es mas" (nothing repetitive or
        // symmetric). Built from plain boxes/cylinders, no brands or logos.
        private static void BuildProps(Transform geo, Material dirtMat, Material dirtDarkMat, Material timberMat, float chamberZ)
        {
            GameObject props = EnsureChild(geo, "Tunnel_Props");

            // Shovels (handle + blade, leaning cleanly against the walls).
            BuildShovel(props.transform, "Prop_Shovel_E00", new Vector3(30.0f, EntranceFloorY, 28.68f), 14f, timberMat, dirtDarkMat);
            BuildShovel(props.transform, "Prop_Shovel_N00", new Vector3(40.34f, DeepFloorY, 150.0f), -12f, timberMat, dirtDarkMat);
            BuildShovel(props.transform, "Prop_Shovel_N01", new Vector3(41.66f, FloorYAt(550.0f), 550.0f), 12f, timberMat, dirtDarkMat);

            // Picks (handle + head).
            BuildPick(props.transform, "Prop_Pick_N00", new Vector3(40.38f, DeepFloorY, 152.0f), -16f, timberMat, dirtDarkMat);
            BuildPick(props.transform, "Prop_Pick_N01", new Vector3(41.62f, FloorYAt(500.0f), 500.0f), 14f, timberMat, dirtDarkMat);

            // Wheelbarrow (basin + wheel + handles + legs), deep section, tucked on west side.
            BuildWheelbarrow(props.transform, "Prop_Wheelbarrow_N00", new Vector3(40.56f, DeepFloorY, 200.0f), 6f, timberMat, dirtDarkMat);

            // Buckets (short cylinders, tucked against the walls).
            EnsureCylinder("Prop_Bucket_N00", props.transform, new Vector3(41.58f, DeepFloorY + 0.14f, 63.0f), new Vector3(0.28f, 0.28f, 0.28f), Quaternion.identity, dirtDarkMat, false);
            EnsureCylinder("Prop_Bucket_N01", props.transform, new Vector3(41.58f, DeepFloorY + 0.14f, 220.0f), new Vector3(0.28f, 0.28f, 0.28f), Quaternion.identity, dirtDarkMat, false);
            EnsureCylinder("Prop_Bucket_N02", props.transform, new Vector3(40.42f, DeepFloorY + 0.14f, 350.0f), new Vector3(0.28f, 0.28f, 0.28f), Quaternion.identity, dirtDarkMat, false);

            // Dirt sacks (squashed boxes, tucked along the side walls so walking space stays clear).
            BuildSack(props.transform, "Prop_Sack_E00", new Vector3(35.5f, EntranceFloorY + 0.09f, 27.44f), 20f, dirtDarkMat);
            BuildSack(props.transform, "Prop_Sack_N00", new Vector3(40.48f, DeepFloorY + 0.09f, 250.0f), -16f, dirtDarkMat);
            BuildSack(props.transform, "Prop_Sack_N01", new Vector3(40.55f, DeepFloorY + 0.27f, 250.3f), 32f, dirtDarkMat);
            BuildSack(props.transform, "Prop_Sack_N02", new Vector3(40.46f, DeepFloorY + 0.09f, 250.8f), 68f, dirtDarkMat);
            BuildSack(props.transform, "Prop_Sack_N03", new Vector3(40.52f, FloorYAt(520.0f) + 0.09f, 520.0f), -26f, dirtDarkMat);

            // Rubble pile (overlapping dirt boxes, under the underpass).
            BuildRubblePile(props.transform, "Prop_Rubble_N00", new Vector3(41.0f, DeepFloorY, 60.0f), dirtMat, dirtDarkMat);

            // Pick marks on the walls: attached to the wall face of the segment whose
            // centre is nearest to the target Z, so they sit exactly on the (varying)
            // wall face instead of floating or being buried.
            Transform northLeg = geo.Find("Tunnel_NorthLeg");
            if (northLeg != null)
            {
                AddPickMark(northLeg, 80.0f, true, 1.10f, "PickMark_00", dirtDarkMat);
                AddPickMark(northLeg, 95.0f, false, 0.85f, "PickMark_01", dirtDarkMat);
                AddPickMark(northLeg, 110.0f, true, 1.45f, "PickMark_02", dirtDarkMat);
                AddPickMark(northLeg, 180.0f, false, 1.25f, "PickMark_03", dirtDarkMat);
                AddPickMark(northLeg, 260.0f, true, 0.70f, "PickMark_04", dirtDarkMat);
                AddPickMark(northLeg, 320.0f, false, 1.55f, "PickMark_05", dirtDarkMat);
                AddPickMark(northLeg, 380.0f, true, 1.30f, "PickMark_06", dirtDarkMat);
                AddPickMark(northLeg, 420.0f, false, 0.95f, "PickMark_07", dirtDarkMat);
            }

            // Rope/cable hanging from the ceiling (thin tilted cylinders). Keep clear of chamber doorway.
            BuildRope(props.transform, "Prop_Rope_N00", new Vector3(41.0f, -5.25f, 50.0f), 6f, dirtDarkMat);
            BuildRope(props.transform, "Prop_Rope_N01", new Vector3(41.0f, DeepFloorY + 2.30f, 100.0f), -8f, dirtDarkMat);
            BuildRope(props.transform, "Prop_Rope_N02", new Vector3(41.32f, DeepFloorY + 2.30f, chamberZ + 12.0f), 5f, dirtDarkMat);

            // Collapsed / twisted shoring frame (deep section): posts tilted, beam down.
            BuildCollapsedFrame(props.transform, "Prop_CollapsedFrame_N00", new Vector3(41.0f, DeepFloorY, 280.0f), timberMat);

            // Wheelbarrow ruts: two long dark strips along the deep-section floor.
            EnsureBox("Prop_Rut_West", props.transform,
                new Vector3(40.75f, DeepFloorY + 0.015f, 250.0f),
                new Vector3(0.08f, 0.01f, 300.0f),
                Quaternion.identity, dirtDarkMat, false);
            EnsureBox("Prop_Rut_East", props.transform,
                new Vector3(41.25f, DeepFloorY + 0.015f, 250.0f),
                new Vector3(0.08f, 0.01f, 300.0f),
                Quaternion.identity, dirtDarkMat, false);

            // Footprints: small dark flats on the floor, alternating sides.
            float[] footprintZ = { 130f, 170f, 230f, 290f, 330f, 390f };
            for (int i = 0; i < footprintZ.Length; i++)
            {
                float x = (i % 2 == 0) ? 40.82f : 41.18f;
                EnsureBox($"Prop_Footprint_N{i:00}", props.transform,
                    new Vector3(x, DeepFloorY + 0.015f, footprintZ[i]),
                    new Vector3(0.25f, 0.005f, 0.08f),
                    Quaternion.Euler(0f, (i % 2 == 0) ? 8f : -6f, 0f), dirtDarkMat, false);
            }
        }

        private static void BuildShovel(Transform props, string name, Vector3 basePos, float leanDeg, Material timberMat, Material darkMat)
        {
            GameObject prop = EnsureChild(props, name);
            prop.transform.position = basePos;
            prop.transform.rotation = Quaternion.Euler(0f, 0f, leanDeg);
            EnsureBox("Handle", prop.transform, new Vector3(0f, 0.60f, 0f), new Vector3(0.04f, 1.20f, 0.04f), Quaternion.identity, timberMat, false);
            EnsureBox("Blade", prop.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.18f, 0.25f, 0.02f), Quaternion.identity, darkMat, false);
        }

        private static void BuildPick(Transform props, string name, Vector3 basePos, float leanDeg, Material timberMat, Material darkMat)
        {
            GameObject prop = EnsureChild(props, name);
            prop.transform.position = basePos;
            prop.transform.rotation = Quaternion.Euler(0f, 0f, leanDeg);
            EnsureBox("Handle", prop.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.04f, 1.10f, 0.04f), Quaternion.identity, timberMat, false);
            EnsureBox("Head", prop.transform, new Vector3(0f, 1.08f, 0f), new Vector3(0.50f, 0.06f, 0.06f), Quaternion.identity, darkMat, false);
        }

        private static void BuildWheelbarrow(Transform props, string name, Vector3 basePos, float yawDeg, Material timberMat, Material darkMat)
        {
            GameObject prop = EnsureChild(props, name);
            prop.transform.position = basePos;
            prop.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            EnsureBox("Basin", prop.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.55f, 0.28f, 0.95f), Quaternion.identity, darkMat, false);
            EnsureCylinder("Wheel", prop.transform, new Vector3(0f, 0.16f, 0.55f), new Vector3(0.32f, 0.08f, 0.32f), Quaternion.Euler(0f, 0f, 90f), darkMat, false);
            EnsureBox("HandleL", prop.transform, new Vector3(-0.28f, 0.42f, -0.70f), new Vector3(0.05f, 0.05f, 0.55f), Quaternion.identity, timberMat, false);
            EnsureBox("HandleR", prop.transform, new Vector3(0.28f, 0.42f, -0.70f), new Vector3(0.05f, 0.05f, 0.55f), Quaternion.identity, timberMat, false);
            EnsureBox("LegL", prop.transform, new Vector3(-0.22f, 0.14f, -0.40f), new Vector3(0.05f, 0.28f, 0.05f), Quaternion.identity, timberMat, false);
            EnsureBox("LegR", prop.transform, new Vector3(0.22f, 0.14f, -0.40f), new Vector3(0.05f, 0.28f, 0.05f), Quaternion.identity, timberMat, false);
        }

        private static void BuildSack(Transform props, string name, Vector3 pos, float yawDeg, Material darkMat)
        {
            EnsureBox(name, props, pos, new Vector3(0.55f, 0.18f, 0.35f), Quaternion.Euler(0f, yawDeg, 0f), darkMat, true);
        }

        private static void BuildRubblePile(Transform props, string name, Vector3 basePos, Material dirtMat, Material darkMat)
        {
            GameObject prop = EnsureChild(props, name);
            prop.transform.position = basePos;
            prop.transform.rotation = Quaternion.identity;
            System.Random rng = new System.Random(PropSeed);
            for (int i = 0; i < 6; i++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * 0.45f;
                float z = ((float)rng.NextDouble() * 2f - 1f) * 0.45f;
                float s = 0.18f + (float)rng.NextDouble() * 0.22f;
                float y = 0.06f + (float)rng.NextDouble() * 0.10f;
                EnsureBox($"Chunk_{i}", prop.transform,
                    new Vector3(x, y, z),
                    new Vector3(s, s * 0.6f, s),
                    Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 0f),
                    (i % 2 == 0) ? dirtMat : darkMat, false);
            }
        }

        // Pick mark attached to the wall face of the segment whose centre is nearest
        // to targetZ. The wall position varies with the segment width (1.2-1.6 m), so
        // the mark is placed from the segment's own wall (1.5 cm proud of the inner
        // face) instead of a fixed world X that would float or be buried.
        private static void AddPickMark(Transform northLeg, float targetZ, bool west, float heightAboveFloor, string name, Material darkMat)
        {
            Transform bestSeg = null;
            float bestDist = float.MaxValue;
            foreach (Transform seg in northLeg)
            {
                float d = Mathf.Abs(seg.position.z - targetZ);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestSeg = seg;
                }
            }
            if (bestSeg == null) return;
            Transform wallWest = bestSeg.Find("Wall_West");
            if (wallWest == null) return;
            // Wall inner face local X = -(width/2); wallWest local X = -(width/2 + WallThickness/2).
            float halfW = -wallWest.localPosition.x - WallThickness * 0.5f;
            float localX = west ? -(halfW - 0.015f) : (halfW - 0.015f);
            EnsureBox(name, bestSeg, new Vector3(localX, heightAboveFloor, 0f),
                new Vector3(0.02f, 0.22f, 0.06f), Quaternion.identity, darkMat, false);
        }

        private static void BuildRope(Transform props, string name, Vector3 topPos, float tiltDeg, Material darkMat)
        {
            GameObject prop = EnsureChild(props, name);
            prop.transform.position = topPos;
            prop.transform.rotation = Quaternion.Euler(tiltDeg, 0f, 0f);
            EnsureCylinder("Rope", prop.transform, new Vector3(0f, -0.45f, 0f), new Vector3(0.03f, 0.90f, 0.03f), Quaternion.identity, darkMat, false);
            EnsureCylinder("Knot", prop.transform, new Vector3(0f, -0.92f, 0f), new Vector3(0.06f, 0.06f, 0.06f), Quaternion.identity, darkMat, false);
        }

        private static void BuildCollapsedFrame(Transform props, string name, Vector3 basePos, Material timberMat)
        {
            GameObject prop = EnsureChild(props, name);
            prop.transform.position = basePos;
            prop.transform.rotation = Quaternion.Euler(0f, 12f, 0f);
            // One post still standing (tucked near west wall, tilted), one fallen across the floor, beam down.
            EnsureBox("PostStanding", prop.transform,
                new Vector3(-0.68f, 1.02f, 0f),
                new Vector3(PostSize, 2.04f, PostSize),
                Quaternion.Euler(0f, 0f, 10f), timberMat, true);
            EnsureBox("PostFallen", prop.transform,
                new Vector3(0.10f, 0.08f, 0.20f),
                new Vector3(PostSize, 0.10f, 2.10f),
                Quaternion.Euler(0f, 28f, 0f), timberMat, false);
            EnsureBox("BeamDown", prop.transform,
                new Vector3(0.05f, 0.18f, 0f),
                new Vector3(1.20f, BeamSize, BeamSize),
                Quaternion.Euler(0f, 0f, -6f), timberMat, false);
        }

        // =========================================================================
        // PHASE 3: EXCAVATED REST CHAMBER, GENERATOR, FUEL CANS & TUNNEL LIGHTING
        // =========================================================================

        private static void BuildRestChamberAndLighting(Transform geo,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, float chamberZ)
        {
            GameObject chamber = EnsureChild(geo, "Tunnel_RestChamber");
            chamber.transform.position = new Vector3(RestChamberCenterX, DeepFloorY, chamberZ);
            chamber.transform.rotation = Quaternion.identity;

            var keep = new HashSet<string>(StringComparer.Ordinal);
            float hx = RestChamberWidthX * 0.5f;      // 1.75 m
            float hz = RestChamberLengthZ * 0.5f;     // 2.10 m
            float wallH = RestChamberHeightY + FloorThickness + CeilingThickness + 0.10f;
            float wallCY = RestChamberHeightY * 0.5f + (CeilingThickness - FloorThickness) * 0.5f;

            // 1. Airtight outer structural BoxColliders (zero void leaks, solid floor/walls/ceiling).
            EnsureBox("Chamber_Floor", chamber.transform,
                new Vector3(0.25f, -FloorThickness * 0.5f, 0f),
                new Vector3(RestChamberWidthX + 1.10f, FloorThickness, RestChamberLengthZ + 2f * WallThickness),
                Quaternion.identity, cavern.FloorEarthMat, true);
            keep.Add("Chamber_Floor");

            EnsureBox("Chamber_Ceiling", chamber.transform,
                new Vector3(0.0f, RestChamberHeightY + CeilingThickness * 0.5f, 0f),
                new Vector3(RestChamberWidthX + 2f * WallThickness, CeilingThickness, RestChamberLengthZ + 2f * WallThickness),
                Quaternion.identity, cavern.DarkEarthBackingMat, true);
            keep.Add("Chamber_Ceiling");

            EnsureBox("Chamber_Wall_West", chamber.transform,
                new Vector3(-(hx + WallThickness * 0.5f), wallCY, 0f),
                new Vector3(WallThickness, wallH, RestChamberLengthZ + 2f * WallThickness),
                Quaternion.identity, cavern.DarkEarthBackingMat, true);
            keep.Add("Chamber_Wall_West");

            EnsureBox("Chamber_Wall_North", chamber.transform,
                new Vector3(0f, wallCY, hz + WallThickness * 0.5f),
                new Vector3(RestChamberWidthX + 2f * WallThickness, wallH, WallThickness),
                Quaternion.identity, cavern.DarkEarthBackingMat, true);
            keep.Add("Chamber_Wall_North");

            EnsureBox("Chamber_Wall_South", chamber.transform,
                new Vector3(0f, wallCY, -(hz + WallThickness * 0.5f)),
                new Vector3(RestChamberWidthX + 2f * WallThickness, wallH, WallThickness),
                Quaternion.identity, cavern.DarkEarthBackingMat, true);
            keep.Add("Chamber_Wall_South");

            // East wall split around the 1.72 m doorway opening (Z in [-0.86, +0.86]).
            float eastJambLen = (hz - RestChamberDoorHalfZ) + WallThickness;
            float eastJambCZ = RestChamberDoorHalfZ + eastJambLen * 0.5f;
            float eastWallX = hx + WallThickness * 0.5f;
            EnsureBox("Chamber_Wall_EastSouth", chamber.transform,
                new Vector3(eastWallX, wallCY, -eastJambCZ),
                new Vector3(WallThickness, wallH, eastJambLen),
                Quaternion.identity, cavern.DarkEarthBackingMat, true);
            keep.Add("Chamber_Wall_EastSouth");

            EnsureBox("Chamber_Wall_EastNorth", chamber.transform,
                new Vector3(eastWallX, wallCY, eastJambCZ),
                new Vector3(WallThickness, wallH, eastJambLen),
                Quaternion.identity, cavern.DarkEarthBackingMat, true);
            keep.Add("Chamber_Wall_EastNorth");

            float eastLintelH = (RestChamberHeightY + CeilingThickness) - RestChamberDoorHeight;
            EnsureBox("Chamber_Wall_EastLintel", chamber.transform,
                new Vector3(eastWallX, RestChamberDoorHeight + eastLintelH * 0.5f, 0f),
                new Vector3(WallThickness, eastLintelH, RestChamberDoorHalfZ * 2f + 0.10f),
                Quaternion.identity, cavern.DarkEarthBackingMat, true);
            keep.Add("Chamber_Wall_EastLintel");

            // Threshold alcove walls & roof bridging chamber East wall (+1.75) to main tunnel West wall (+2.25).
            float neckCenterX = 2.00f;
            float neckLenX = 0.62f;
            EnsureBox("Chamber_Threshold_South", chamber.transform,
                new Vector3(neckCenterX, wallCY, -(RestChamberDoorHalfZ + WallThickness * 0.5f)),
                new Vector3(neckLenX, wallH, WallThickness),
                Quaternion.identity, cavern.DarkEarthBackingMat, true);
            keep.Add("Chamber_Threshold_South");

            EnsureBox("Chamber_Threshold_North", chamber.transform,
                new Vector3(neckCenterX, wallCY, RestChamberDoorHalfZ + WallThickness * 0.5f),
                new Vector3(neckLenX, wallH, WallThickness),
                Quaternion.identity, cavern.DarkEarthBackingMat, true);
            keep.Add("Chamber_Threshold_North");

            EnsureBox("Chamber_Threshold_Ceiling", chamber.transform,
                new Vector3(neckCenterX, RestChamberDoorHeight + CeilingThickness * 0.5f + 0.02f, 0f),
                new Vector3(neckLenX, CeilingThickness, RestChamberDoorHalfZ * 2f + 2f * WallThickness),
                Quaternion.identity, cavern.DarkEarthBackingMat, true);
            keep.Add("Chamber_Threshold_Ceiling");

            // 2. Sculpted organic cavern shell & uneven dirt floor (visual-only).
            EnsureCustomMesh("Chamber_CavernShell", chamber.transform, cavern.RestChamberShellMesh,
                Vector3.zero, Vector3.one, Quaternion.identity, cavern.WetClayMatA);
            keep.Add("Chamber_CavernShell");

            EnsureCustomMesh("Chamber_CavernFloor", chamber.transform, cavern.RestChamberFloorMesh,
                Vector3.zero, Vector3.one, Quaternion.identity, cavern.FloorEarthMat);
            keep.Add("Chamber_CavernFloor");

            // 3. Rough timber doorway frame & interior shoring beams holding up the 3.5 m chamber span.
            BuildChamberTimbersAndRocks(chamber.transform, cavern, keep);

            // 4. Asymmetric lived-in props (cot, table, lamp, candle, hand-sketched map, radio, provisions, clothes).
            MeshRenderer tableLampBulbMr;
            Transform candleFlameTr;
            BuildChamberProps(chamber.transform, cavern, keep, out tableLampBulbMr, out candleFlameTr);

            // 5. Interactive gasoline generator + 3 nearby fuel jerrycans.
            SewerTunnelGeneratorController genCtrl = BuildChamberGeneratorAndFuelCans(
                chamber.transform, cavern, keep, candleFlameTr);

            PruneUnvisitedChildren(chamber.transform, keep);

            // 6. Hanging ceiling cable, bulbs every ~18 m, and 8 real PointLights wired to the generator.
            BuildTunnelLightingSystem(geo, cavern, chamberZ, genCtrl, tableLampBulbMr);
        }

        private static void BuildChamberTimbersAndRocks(Transform chamber,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, HashSet<string> keep)
        {
            Material timber = cavern.TimberRoughMat;

            // Doorway portal timber frame (clean 1.56 m clear width, 1.88 m clear height).
            EnsureBox("Chamber_DoorPost_S", chamber, new Vector3(2.00f, 0.96f, -0.82f), new Vector3(0.13f, 1.94f, 0.13f), Quaternion.identity, timber, true);
            keep.Add("Chamber_DoorPost_S");
            EnsureBox("Chamber_DoorPost_N", chamber, new Vector3(2.00f, 0.96f, 0.82f), new Vector3(0.13f, 1.94f, 0.13f), Quaternion.identity, timber, true);
            keep.Add("Chamber_DoorPost_N");
            EnsureBox("Chamber_DoorLintel", chamber, new Vector3(2.00f, 1.91f, 0f), new Vector3(0.14f, 0.13f, 1.78f), Quaternion.identity, timber, false);
            keep.Add("Chamber_DoorLintel");

            // Interior ceiling shoring frames (tucked against North/South perimeter walls, zero walking obstruction).
            EnsureBox("Chamber_Post_NW", chamber, new Vector3(-1.58f, 1.04f, 1.92f), new Vector3(0.13f, 2.08f, 0.13f), Quaternion.identity, timber, true);
            keep.Add("Chamber_Post_NW");
            EnsureBox("Chamber_Post_SW", chamber, new Vector3(-1.58f, 1.04f, -1.92f), new Vector3(0.13f, 2.08f, 0.13f), Quaternion.identity, timber, true);
            keep.Add("Chamber_Post_SW");
            EnsureBox("Chamber_Post_NE", chamber, new Vector3(1.56f, 1.04f, 1.92f), new Vector3(0.13f, 2.08f, 0.13f), Quaternion.identity, timber, true);
            keep.Add("Chamber_Post_NE");
            EnsureBox("Chamber_Post_SE", chamber, new Vector3(1.56f, 1.04f, -1.92f), new Vector3(0.13f, 2.08f, 0.13f), Quaternion.identity, timber, true);
            keep.Add("Chamber_Post_SE");

            EnsureBox("Chamber_Beam_North", chamber, new Vector3(0f, 2.04f, 1.12f), new Vector3(3.38f, 0.13f, 0.13f), Quaternion.identity, timber, false);
            keep.Add("Chamber_Beam_North");
            EnsureBox("Chamber_Beam_South", chamber, new Vector3(0f, 2.04f, -1.12f), new Vector3(3.38f, 0.13f, 0.13f), Quaternion.identity, timber, false);
            keep.Add("Chamber_Beam_South");

            // Half-buried cavern boulders tucked into outer room corners.
            EnsureCustomMesh("Chamber_Rock_SW", chamber, cavern.BoulderMeshes[0],
                new Vector3(-1.66f, 0.16f, -1.96f), new Vector3(0.46f, 0.34f, 0.44f), Quaternion.Euler(10f, 34f, -6f), cavern.BoulderRockMat);
            keep.Add("Chamber_Rock_SW");
            EnsureCustomMesh("Chamber_Rock_NW", chamber, cavern.BoulderMeshes[1],
                new Vector3(-1.64f, 1.78f, 1.88f), new Vector3(0.42f, 0.32f, 0.48f), Quaternion.Euler(-14f, 112f, 8f), cavern.CalicheRockMatB);
            keep.Add("Chamber_Rock_NW");
            EnsureCustomMesh("Chamber_Rock_NE", chamber, cavern.BoulderMeshes[2],
                new Vector3(1.62f, 0.14f, 1.98f), new Vector3(0.40f, 0.28f, 0.38f), Quaternion.Euler(6f, -45f, 12f), cavern.BoulderRockMat);
            keep.Add("Chamber_Rock_NE");
        }

        private static void BuildChamberProps(Transform chamber,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, HashSet<string> keep,
            out MeshRenderer tableLampBulbMr, out Transform candleFlameTr)
        {
            // 1. Cot with folded blanket & pillow (South-West side, slightly crooked).
            GameObject cot = EnsureChild(chamber, "Chamber_Cot");
            cot.transform.localPosition = new Vector3(-0.74f, 0f, -1.52f);
            cot.transform.localRotation = Quaternion.Euler(0f, -4f, 0f);
            keep.Add("Chamber_Cot");
            EnsureBox("Cot_Frame", cot.transform, new Vector3(0f, 0.34f, 0f), new Vector3(1.86f, 0.08f, 0.80f), Quaternion.identity, cavern.TimberRoughMat, true);
            EnsureBox("Cot_Leg_FL", cot.transform, new Vector3(-0.86f, 0.17f, -0.34f), new Vector3(0.06f, 0.34f, 0.06f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureBox("Cot_Leg_FR", cot.transform, new Vector3(0.86f, 0.17f, -0.34f), new Vector3(0.06f, 0.34f, 0.06f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureBox("Cot_Leg_BL", cot.transform, new Vector3(-0.86f, 0.17f, 0.34f), new Vector3(0.06f, 0.34f, 0.06f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureBox("Cot_Leg_BR", cot.transform, new Vector3(0.86f, 0.17f, 0.34f), new Vector3(0.06f, 0.34f, 0.06f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureBox("Cot_Mattress", cot.transform, new Vector3(0f, 0.43f, 0f), new Vector3(1.78f, 0.10f, 0.74f), Quaternion.identity, cavern.FabricClothMat, false);
            EnsureBox("Cot_Blanket", cot.transform, new Vector3(0.24f, 0.50f, 0.02f), new Vector3(1.18f, 0.07f, 0.72f), Quaternion.Euler(0f, 2f, 0f), cavern.FabricOliveMat, false);
            EnsureBox("Cot_Pillow", cot.transform, new Vector3(-0.68f, 0.52f, -0.02f), new Vector3(0.36f, 0.10f, 0.52f), Quaternion.Euler(0f, 7f, 0f), cavern.FabricClothMat, false);

            // 2. Small wooden table + crate stool (South-East corner) with lamp, candle, hand-drawn map & turned-off radio.
            GameObject table = EnsureChild(chamber, "Chamber_Table");
            table.transform.localPosition = new Vector3(0.92f, 0f, -1.48f);
            table.transform.localRotation = Quaternion.Euler(0f, 7f, 0f);
            keep.Add("Chamber_Table");
            EnsureBox("Table_Top", table.transform, new Vector3(0f, 0.74f, 0f), new Vector3(1.06f, 0.06f, 0.68f), Quaternion.identity, cavern.TimberRoughMat, true);
            EnsureBox("Table_Leg_FL", table.transform, new Vector3(-0.46f, 0.36f, -0.28f), new Vector3(0.06f, 0.72f, 0.06f), Quaternion.identity, cavern.TimberRoughMat, false);
            EnsureBox("Table_Leg_FR", table.transform, new Vector3(0.46f, 0.36f, -0.28f), new Vector3(0.06f, 0.72f, 0.06f), Quaternion.identity, cavern.TimberRoughMat, false);
            EnsureBox("Table_Leg_BL", table.transform, new Vector3(-0.46f, 0.36f, 0.28f), new Vector3(0.06f, 0.72f, 0.06f), Quaternion.identity, cavern.TimberRoughMat, false);
            EnsureBox("Table_Leg_BR", table.transform, new Vector3(0.46f, 0.36f, 0.28f), new Vector3(0.06f, 0.72f, 0.06f), Quaternion.identity, cavern.TimberRoughMat, false);
            // Crate stool tucked slightly askew beside the table
            EnsureBox("Table_CrateStool", table.transform, new Vector3(-0.18f, 0.22f, 0.56f), new Vector3(0.40f, 0.44f, 0.38f), Quaternion.Euler(0f, -19f, 0f), cavern.TimberRoughMat, true);

            // Table work lamp (powered by generator alongside ceiling bulbs)
            GameObject lamp = EnsureChild(table.transform, "Table_Lamp");
            lamp.transform.localPosition = new Vector3(-0.34f, 0.77f, -0.14f);
            lamp.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
            EnsureCylinder("Lamp_Base", lamp.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.16f, 0.02f, 0.16f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureCylinder("Lamp_Stem", lamp.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.022f, 0.15f, 0.022f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureCylinder("Lamp_Shade", lamp.transform, new Vector3(0f, 0.31f, 0.03f), new Vector3(0.18f, 0.07f, 0.18f), Quaternion.Euler(14f, 0f, 0f), cavern.DarkMetalMat, false);
            GameObject lampBulb = EnsureSphere("Lamp_Bulb", lamp.transform, new Vector3(0f, 0.26f, 0.03f), new Vector3(0.065f, 0.075f, 0.065f), cavern.BulbGlassOffMat, false);
            tableLampBulbMr = lampBulb.GetComponent<MeshRenderer>();

            // Melted wax candle on a tin saucer (warm emissive flame gently flickers even with generator off)
            GameObject candle = EnsureChild(table.transform, "Table_Candle");
            candle.transform.localPosition = new Vector3(-0.08f, 0.77f, 0.14f);
            candle.transform.localRotation = Quaternion.identity;
            EnsureCylinder("Candle_Saucer", candle.transform, new Vector3(0f, 0.008f, 0f), new Vector3(0.11f, 0.008f, 0.11f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureCylinder("Candle_Wax", candle.transform, new Vector3(0f, 0.07f, 0f), new Vector3(0.042f, 0.065f, 0.042f), Quaternion.identity, cavern.CandleWaxMat, false);
            GameObject flame = EnsureSphere("Candle_Flame", candle.transform, new Vector3(0f, 0.152f, 0f), new Vector3(0.018f, 0.036f, 0.018f), cavern.CandleFlameMat, false);
            candleFlameTr = flame.transform;

            // Annotated hand-drawn tunnel map + loose note sheet + pencil
            EnsureBox("Table_HandMap", table.transform, new Vector3(0.08f, 0.775f, -0.02f), new Vector3(0.42f, 0.005f, 0.34f), Quaternion.Euler(0f, -8f, 0f), cavern.PaperMapMat, false);
            EnsureBox("Table_NoteSheet", table.transform, new Vector3(-0.22f, 0.774f, 0.15f), new Vector3(0.18f, 0.004f, 0.22f), Quaternion.Euler(0f, 16f, 0f), cavern.FabricClothMat, false);
            EnsureCylinder("Table_Pencil", table.transform, new Vector3(0.24f, 0.782f, 0.14f), new Vector3(0.010f, 0.085f, 0.010f), Quaternion.Euler(90f, 34f, 0f), cavern.TimberRoughMat, false);

            // Turned-off portable radio with collapsed/extended metal whip antenna
            GameObject radio = EnsureChild(table.transform, "Table_Radio");
            radio.transform.localPosition = new Vector3(0.36f, 0.77f, -0.14f);
            radio.transform.localRotation = Quaternion.Euler(0f, -24f, 0f);
            EnsureBox("Radio_Body", radio.transform, new Vector3(0f, 0.085f, 0f), new Vector3(0.24f, 0.17f, 0.10f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureBox("Radio_Dial", radio.transform, new Vector3(0f, 0.11f, 0.052f), new Vector3(0.16f, 0.045f, 0.006f), Quaternion.identity, cavern.LedOffMat, false);
            EnsureCylinder("Radio_Antenna", radio.transform, new Vector3(0.09f, 0.28f, -0.02f), new Vector3(0.007f, 0.18f, 0.007f), Quaternion.Euler(0f, 0f, -12f), cavern.DarkMetalMat, false);

            // 3. Provisions crate, water jugs, and stacked tin food cans (North-East corner).
            GameObject prov = EnsureChild(chamber, "Chamber_Provisions");
            prov.transform.localPosition = new Vector3(1.02f, 0f, 1.54f);
            prov.transform.localRotation = Quaternion.Euler(0f, -9f, 0f);
            keep.Add("Chamber_Provisions");
            EnsureBox("Food_Crate", prov.transform, new Vector3(0f, 0.21f, 0f), new Vector3(0.68f, 0.42f, 0.46f), Quaternion.identity, cavern.TimberRoughMat, true);
            // Water jugs (1 on floor beside crate, 1 on top)
            EnsureCylinder("WaterJug_00", prov.transform, new Vector3(-0.46f, 0.20f, 0.04f), new Vector3(0.24f, 0.20f, 0.24f), Quaternion.identity, cavern.WaterJugMat, true);
            EnsureCylinder("WaterJug_00_Cap", prov.transform, new Vector3(-0.46f, 0.42f, 0.04f), new Vector3(0.06f, 0.03f, 0.06f), Quaternion.identity, cavern.GeneratorRedMat, false);
            EnsureCylinder("WaterJug_01", prov.transform, new Vector3(-0.16f, 0.60f, -0.04f), new Vector3(0.22f, 0.18f, 0.22f), Quaternion.identity, cavern.WaterJugMat, false);
            EnsureCylinder("WaterJug_01_Cap", prov.transform, new Vector3(-0.16f, 0.80f, -0.04f), new Vector3(0.055f, 0.028f, 0.055f), Quaternion.identity, cavern.GeneratorRedMat, false);
            // Tin food cans stacked unevenly on the crate
            EnsureCylinder("FoodCan_00", prov.transform, new Vector3(0.14f, 0.48f, 0.06f), new Vector3(0.09f, 0.06f, 0.09f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureCylinder("FoodCan_01", prov.transform, new Vector3(0.24f, 0.48f, -0.02f), new Vector3(0.09f, 0.06f, 0.09f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureCylinder("FoodCan_02", prov.transform, new Vector3(0.18f, 0.60f, 0.02f), new Vector3(0.09f, 0.06f, 0.09f), Quaternion.identity, cavern.GeneratorRedMat, false);

            // 4. Hanging work clothes on wooden wall pegs along the West cavern wall.
            GameObject clothes = EnsureChild(chamber, "Chamber_HangingClothes");
            clothes.transform.localPosition = new Vector3(-1.58f, 1.48f, -0.18f);
            clothes.transform.localRotation = Quaternion.identity;
            keep.Add("Chamber_HangingClothes");
            EnsureBox("Peg_Rail", clothes.transform, new Vector3(-0.04f, 0f, 0f), new Vector3(0.05f, 0.09f, 0.86f), Quaternion.identity, cavern.TimberRoughMat, false);
            EnsureBox("Hanging_Jacket", clothes.transform, new Vector3(0.05f, -0.40f, -0.18f), new Vector3(0.09f, 0.74f, 0.38f), Quaternion.Euler(0f, 0f, 4f), cavern.FabricOliveMat, false);
            EnsureBox("Hanging_Shirt", clothes.transform, new Vector3(0.04f, -0.34f, 0.22f), new Vector3(0.07f, 0.60f, 0.30f), Quaternion.Euler(0f, 0f, 3f), cavern.FabricClothMat, false);
        }

        private static SewerTunnelGeneratorController BuildChamberGeneratorAndFuelCans(Transform chamber,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, HashSet<string> keep, Transform candleFlameTr)
        {
            GameObject genGo = EnsureChild(chamber, "Chamber_Generator");
            genGo.transform.localPosition = new Vector3(-1.05f, 0f, 1.28f);
            genGo.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
            keep.Add("Chamber_Generator");

            // Tubular steel frame & solid collider footprint
            EnsureBox("Gen_BaseSkid", genGo.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.76f, 0.10f, 0.54f), Quaternion.identity, cavern.DarkMetalMat, true);
            EnsureBox("Gen_FrameTop", genGo.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.76f, 0.04f, 0.54f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureBox("Gen_Post_FL", genGo.transform, new Vector3(-0.36f, 0.34f, -0.25f), new Vector3(0.04f, 0.58f, 0.04f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureBox("Gen_Post_FR", genGo.transform, new Vector3(0.36f, 0.34f, -0.25f), new Vector3(0.04f, 0.58f, 0.04f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureBox("Gen_Post_BL", genGo.transform, new Vector3(-0.36f, 0.34f, 0.25f), new Vector3(0.04f, 0.58f, 0.04f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureBox("Gen_Post_BR", genGo.transform, new Vector3(0.36f, 0.34f, 0.25f), new Vector3(0.04f, 0.58f, 0.04f), Quaternion.identity, cavern.DarkMetalMat, false);

            // Red overhead fuel tank + black filler cap
            EnsureBox("Gen_FuelTank", genGo.transform, new Vector3(0f, 0.53f, 0f), new Vector3(0.68f, 0.14f, 0.44f), Quaternion.identity, cavern.GeneratorRedMat, true);
            EnsureCylinder("Gen_TankCap", genGo.transform, new Vector3(-0.14f, 0.62f, 0.04f), new Vector3(0.08f, 0.03f, 0.08f), Quaternion.identity, cavern.CableBlackMat, false);

            // Vibrating engine block + pull-cord flywheel + exhaust muffler pipe ducted into rock wall
            GameObject engineBlock = EnsureChild(genGo.transform, "Gen_EngineBlock");
            engineBlock.transform.localPosition = new Vector3(0f, 0.27f, 0f);
            engineBlock.transform.localRotation = Quaternion.identity;
            EnsureBox("Engine_Core", engineBlock.transform, new Vector3(-0.08f, 0f, 0f), new Vector3(0.36f, 0.28f, 0.32f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureCylinder("Engine_Alternator", engineBlock.transform, new Vector3(0.20f, 0f, 0f), new Vector3(0.22f, 0.12f, 0.22f), Quaternion.Euler(0f, 0f, 90f), cavern.DarkMetalMat, false);
            EnsureCylinder("Engine_PullCord", engineBlock.transform, new Vector3(-0.27f, 0.02f, -0.02f), new Vector3(0.18f, 0.04f, 0.18f), Quaternion.Euler(0f, 0f, 90f), cavern.GeneratorRedMat, false);
            EnsureCylinder("Engine_ExhaustPipe", engineBlock.transform, new Vector3(-0.20f, 0.62f, 0.22f), new Vector3(0.055f, 0.68f, 0.055f), Quaternion.Euler(-14f, 0f, 10f), cavern.DarkMetalMat, false);

            // Control panel + status LED facing the room
            EnsureBox("Gen_ControlPanel", genGo.transform, new Vector3(0.36f, 0.36f, -0.02f), new Vector3(0.04f, 0.26f, 0.34f), Quaternion.identity, cavern.CableBlackMat, false);
            GameObject statusLed = EnsureSphere("Gen_StatusLed", genGo.transform, new Vector3(0.388f, 0.42f, -0.06f), new Vector3(0.028f, 0.028f, 0.028f), cavern.LedOffMat, false);

            // Wire SewerTunnelGeneratorController component
            var genCtrl = genGo.GetComponent<SewerTunnelGeneratorController>();
            if (genCtrl == null) genCtrl = genGo.AddComponent<SewerTunnelGeneratorController>();
            genCtrl.maxFuel = SewerTunnelGeneratorController.DefaultMaxFuel;
            genCtrl.currentFuel = SewerTunnelGeneratorController.DefaultInitialFuel;
            genCtrl.burnRatePerSecond = SewerTunnelGeneratorController.DefaultBurnRatePerSecond;
            genCtrl.fuelCanRefillAmount = SewerTunnelGeneratorController.DefaultFuelCanAmount;
            genCtrl.bulbOffMaterial = cavern.BulbGlassOffMat;
            genCtrl.bulbOnMaterial = cavern.BulbGlassOnMat;
            genCtrl.vibratingEngineBlock = engineBlock.transform;
            genCtrl.indicatorLedRenderer = statusLed.GetComponent<MeshRenderer>();
            genCtrl.ledOffMaterial = cavern.LedOffMat;
            genCtrl.ledOnMaterial = cavern.LedOnMat;
            genCtrl.candleFlameTransform = candleFlameTr;

            // 3 interactive red 20L gasoline jerrycans placed beside the generator
            Vector3[] canPositions =
            {
                new Vector3(-0.32f, 0f, 1.62f),
                new Vector3(0.04f, 0f, 1.54f),
                new Vector3(-1.14f, 0f, 0.56f),
            };
            float[] canYaws = { -14f, 22f, 11f };
            for (int i = 0; i < canPositions.Length; i++)
            {
                string canName = $"Chamber_FuelCan_{i:00}";
                GameObject canGo = EnsureChild(chamber, canName);
                canGo.transform.localPosition = canPositions[i];
                canGo.transform.localRotation = Quaternion.Euler(0f, canYaws[i], 0f);
                keep.Add(canName);

                EnsureBox("Can_Body", canGo.transform, new Vector3(0f, 0.21f, 0f), new Vector3(0.28f, 0.42f, 0.16f), Quaternion.identity, cavern.GeneratorRedMat, true);
                EnsureBox("Can_Handle", canGo.transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.18f, 0.035f, 0.04f), Quaternion.identity, cavern.GeneratorRedMat, false);
                EnsureCylinder("Can_Spout", canGo.transform, new Vector3(0.08f, 0.44f, 0f), new Vector3(0.045f, 0.035f, 0.045f), Quaternion.identity, cavern.DarkMetalMat, false);

                var canComp = canGo.GetComponent<SewerTunnelFuelCanInteractable>();
                if (canComp == null) canComp = canGo.AddComponent<SewerTunnelFuelCanInteractable>();
                canComp.generator = genCtrl;
            }

            return genCtrl;
        }

        // Builds the overhead hanging power cable, hanging bulbs every ~18 m along the entire
        // tunnel + rest chamber, and strictly 8 real PointLights (1 in chamber + 7 spaced along
        // the tunnel) wired directly to SewerTunnelGeneratorController.
        private static void BuildTunnelLightingSystem(Transform geo,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, float chamberZ,
            SewerTunnelGeneratorController genCtrl, MeshRenderer tableLampBulbMr)
        {
            GameObject lighting = EnsureChild(geo, "Tunnel_Lighting");
            lighting.transform.position = Vector3.zero;
            lighting.transform.rotation = Quaternion.identity;

            var keep = new HashSet<string>(StringComparer.Ordinal);
            var poweredLights = new List<Light>();
            var poweredIntensities = new List<float>();
            var poweredBulbRenderers = new List<MeshRenderer>();

            if (tableLampBulbMr != null)
            {
                poweredBulbRenderers.Add(tableLampBulbMr);
            }

            // 1. Overhead cable rising from the generator up to the chamber ceiling and out into the main tunnel.
            Vector3 genOut = new Vector3(RestChamberCenterX - 0.72f, DeepFloorY + 0.56f, chamberZ + 1.24f);
            Vector3 genCeil = new Vector3(RestChamberCenterX - 0.72f, DeepFloorY + 2.04f, chamberZ + 1.24f);
            Vector3 chamberMidCeil = new Vector3(RestChamberCenterX + 0.05f, DeepFloorY + 2.08f, chamberZ);
            Vector3 portalCeil = new Vector3(TunnelAxisX - 0.42f, DeepFloorY + 1.88f, chamberZ);

            EnsureCableSpan("Cable_Chamber_Riser", lighting.transform, genOut, genCeil, cavern.CableBlackMat, keep);
            EnsureCableSpan("Cable_Chamber_Across", lighting.transform, genCeil, chamberMidCeil, cavern.CableBlackMat, keep);
            EnsureCableSpan("Cable_Chamber_Portal", lighting.transform, chamberMidCeil, portalCeil, cavern.CableBlackMat, keep);

            // 2. Rest Chamber central hanging bulb + 1 real PointLight (Light #1 of 8).
            BuildHangingBulb(lighting.transform, "Bulb_Chamber_Main",
                chamberMidCeil, 0.24f, cavern, keep,
                poweredBulbRenderers, addPointLight: true,
                lightColor: new Color(1.00f, 0.80f, 0.50f), lightIntensity: 1.05f, lightRange: 8.5f,
                poweredLights: poweredLights, poweredIntensities: poweredIntensities);

            // 3. Main tunnel ceiling power cable & hanging bulbs every ~18 m from East leg (s = 6) to ascent (s = 546).
            // Exactly 7 real PointLights spaced across the 560 m route (total 1 + 7 = 8 PointLights in scene).
            const float bulbSpacing = 18.0f;
            const int tunnelLightCount = 7;
            var bulbArcPositions = new List<float>();
            for (float s = 6.0f; s <= 550.0f; s += bulbSpacing)
            {
                // Avoid placing a cable hook directly across the 90-degree corner turn gap.
                if (s > 15.5f && s < 19.5f) continue;
                bulbArcPositions.Add(s);
            }

            // Pick 7 evenly distributed bulb indices to carry real URP PointLights (including the one nearest chamberZ).
            var realLightIndices = new HashSet<int>();
            float chamberArcS = EastToCornerLength + (chamberZ - GardeniasZ);
            int closestToChamber = 0;
            float bestChamberDiff = float.MaxValue;
            for (int i = 0; i < bulbArcPositions.Count; i++)
            {
                float d = Mathf.Abs(bulbArcPositions[i] - chamberArcS);
                if (d < bestChamberDiff)
                {
                    bestChamberDiff = d;
                    closestToChamber = i;
                }
            }
            realLightIndices.Add(closestToChamber);

            // Fill remaining 6 evenly spaced slots across the route (start ramp -> deep -> ascent).
            float[] desiredArcTargets = { 26f, 108f, 198f, 378f, 468f, 540f };
            for (int t = 0; t < desiredArcTargets.Length && realLightIndices.Count < tunnelLightCount; t++)
            {
                int bestIdx = -1;
                float bestDiff = float.MaxValue;
                for (int i = 0; i < bulbArcPositions.Count; i++)
                {
                    if (realLightIndices.Contains(i)) continue;
                    float d = Mathf.Abs(bulbArcPositions[i] - desiredArcTargets[t]);
                    if (d < bestDiff)
                    {
                        bestDiff = d;
                        bestIdx = i;
                    }
                }
                if (bestIdx >= 0) realLightIndices.Add(bestIdx);
            }

            Vector3? prevAnchor = null;
            for (int i = 0; i < bulbArcPositions.Count; i++)
            {
                float s = bulbArcPositions[i];
                CenterlinePoint(s, out Vector3 floorPos, out Vector3 dir, out float _);
                Vector3 lateralDir = Vector3.Cross(Vector3.up, dir);
                // Tucked along the west/north ceiling haunch at Y = floor + 1.88 m so headroom stays completely clear.
                Vector3 anchor = floorPos + lateralDir * -0.40f + Vector3.up * 1.88f;

                if (prevAnchor.HasValue)
                {
                    // Insert a clean corner bend waypoint when crossing from East leg (s <= 17) to North leg (s > 17).
                    if (bulbArcPositions[i - 1] <= EastToCornerLength && s > EastToCornerLength)
                    {
                        Vector3 cornerAnchor = new Vector3(TunnelAxisX - 0.40f, EntranceFloorY + 1.88f, GardeniasZ + 0.40f);
                        EnsureCableSpan($"Cable_Span_{i:00}_A", lighting.transform, prevAnchor.Value, cornerAnchor, cavern.CableBlackMat, keep);
                        EnsureCableSpan($"Cable_Span_{i:00}_B", lighting.transform, cornerAnchor, anchor, cavern.CableBlackMat, keep);
                    }
                    else
                    {
                        EnsureCableSpan($"Cable_Span_{i:00}", lighting.transform, prevAnchor.Value, anchor, cavern.CableBlackMat, keep);
                    }
                }
                prevAnchor = anchor;

                bool hasRealLight = realLightIndices.Contains(i);
                BuildHangingBulb(lighting.transform, $"Bulb_Tunnel_{i:00}",
                    anchor, 0.16f, cavern, keep,
                    poweredBulbRenderers, addPointLight: hasRealLight,
                    lightColor: new Color(1.00f, 0.74f, 0.42f), lightIntensity: 0.72f, lightRange: 7.5f,
                    poweredLights: poweredLights, poweredIntensities: poweredIntensities);
            }

            PruneUnvisitedChildren(lighting.transform, keep);

            // Finalize generator wiring (starts OFF; lighting matches OFF state cleanly on save).
            genCtrl.poweredLights = poweredLights;
            genCtrl.poweredLightBaseIntensities = poweredIntensities;
            genCtrl.poweredBulbRenderers = poweredBulbRenderers;
            genCtrl.ApplyLightingState(forceMaterialSwap: true);
            EditorUtility.SetDirty(genCtrl);
        }

        private static void EnsureCableSpan(string name, Transform parent, Vector3 a, Vector3 b,
            Material cableMat, HashSet<string> keep)
        {
            Vector3 delta = b - a;
            float dist = delta.magnitude;
            if (dist < 0.01f) return;
            Vector3 mid = (a + b) * 0.5f;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, delta / dist);
            EnsureCylinder(name, parent, mid, new Vector3(0.022f, dist * 0.5f, 0.022f), rot, cableMat, false);
            keep.Add(name);
        }

        private static void BuildHangingBulb(Transform parent, string name, Vector3 ceilingAnchor, float dropLen,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, HashSet<string> keep,
            List<MeshRenderer> bulbRenderers, bool addPointLight,
            Color lightColor, float lightIntensity, float lightRange,
            List<Light> poweredLights, List<float> poweredIntensities)
        {
            GameObject fixture = EnsureChild(parent, name);
            fixture.transform.localPosition = ceilingAnchor;
            fixture.transform.localRotation = Quaternion.identity;
            keep.Add(name);

            EnsureCylinder("DropCord", fixture.transform,
                new Vector3(0f, -dropLen * 0.5f, 0f),
                new Vector3(0.016f, dropLen * 0.5f, 0.016f),
                Quaternion.identity, cavern.CableBlackMat, false);
            EnsureCylinder("Socket", fixture.transform,
                new Vector3(0f, -dropLen - 0.025f, 0f),
                new Vector3(0.052f, 0.028f, 0.052f),
                Quaternion.identity, cavern.DarkMetalMat, false);
            GameObject glass = EnsureSphere("BulbGlass", fixture.transform,
                new Vector3(0f, -dropLen - 0.085f, 0f),
                new Vector3(0.082f, 0.095f, 0.082f),
                cavern.BulbGlassOffMat, false);

            var mr = glass.GetComponent<MeshRenderer>();
            if (mr != null) bulbRenderers.Add(mr);

            Transform existingLight = fixture.transform.Find("PointLight");
            if (addPointLight)
            {
                GameObject lightGo = existingLight != null ? existingLight.gameObject : new GameObject("PointLight");
                lightGo.transform.SetParent(fixture.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, -dropLen - 0.14f, 0f);
                var pt = lightGo.GetComponent<Light>();
                if (pt == null) pt = lightGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = lightColor;
                pt.intensity = lightIntensity;
                pt.range = lightRange;
                pt.shadows = LightShadows.None;
                pt.enabled = false;
                poweredLights.Add(pt);
                poweredIntensities.Add(lightIntensity);
            }
            else if (existingLight != null)
            {
                UnityEngine.Object.DestroyImmediate(existingLight.gameObject);
            }
        }

        // =========================================================================
        // PHASE 4: EL PASO EXIT SHAFT, LADDER, INTERACTIVE MANHOLE & E 6TH AVE
        // =========================================================================
        // Replaces the Phase 1 placeholder bulkhead at Z = 571 with:
        //   1. Tunnel_ExitShaft: vertical rocky/masonry shaft rising from Y = -2.50 to Y = 0.00
        //      with an iron rung ladder on the North face.
        //   2. Manhole_ElPaso_E6thAve: interactive cast-iron manhole (SewerManholeInteractable)
        //      connecting the bottom of the shaft (Y = -2.50) to E 6th Ave (Y = 0.00).
        //   3. ElPaso_E6thAve_Surface: minimal, solid, cleanly bounded E 6th Ave street in El Paso
        //      (asphalt road, yellow/white markings, concrete sidewalks, Segundo Barrio brick &
        //      stucco facades, southern border-levee wall, street sign, utility poles, barricades,
        //      and perimeter colliders — zero void, zero extra PointLights).
        private static void BuildElPasoExitAndStreet(Transform geo,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            // Remove the obsolete Phase 1 placeholder rock bulkhead if present from prior migrations.
            Transform oldBulkhead = geo.Find("Tunnel_NorthEnd_Bulkhead_Phase4Exit");
            if (oldBulkhead != null)
            {
                UnityEngine.Object.DestroyImmediate(oldBulkhead.gameObject);
            }

            // 1. Vertical Exit Shaft (origin at (41.00, -2.50, 571.85), interior 1.70 x 1.70 x 2.50 m).
            GameObject shaft = EnsureChild(geo, "Tunnel_ExitShaft");
            shaft.transform.position = new Vector3(ExitManholeX, ExitShaftFloorY, ExitManholeZ);
            shaft.transform.rotation = Quaternion.identity;

            var shaftKeep = new HashSet<string>(StringComparer.Ordinal);
            const float shHalf = 0.85f;
            const float shaftH = 2.50f; // -2.50 -> 0.00
            const float shWallTop = 2.44f; // world Y = -0.06, strictly tucked under E 6th Ave asphalt
            float shWallH = shWallTop + FloorThickness;
            float shWallCY = (shWallTop - FloorThickness) * 0.5f;

            // Sealed floor, North/West/East walls, upper South lintel wall above tunnel opening, and iron manhole ceiling collar.
            EnsureBox("Shaft_Floor", shaft.transform,
                new Vector3(0f, -FloorThickness * 0.5f, -0.05f),
                new Vector3(shHalf * 2f + 2f * WallThickness, FloorThickness, shHalf * 2f + 2f * WallThickness + 0.15f),
                Quaternion.identity, cavern.FloorEarthMat, true);
            shaftKeep.Add("Shaft_Floor");

            EnsureBox("Shaft_Wall_North", shaft.transform,
                new Vector3(0f, shWallCY, shHalf + WallThickness * 0.5f),
                new Vector3(shHalf * 2f + 2f * WallThickness, shWallH, WallThickness),
                Quaternion.identity, cavern.CalicheRockMatA, true);
            shaftKeep.Add("Shaft_Wall_North");

            EnsureBox("Shaft_Wall_West", shaft.transform,
                new Vector3(-(shHalf + WallThickness * 0.5f), shWallCY, 0f),
                new Vector3(WallThickness, shWallH, shHalf * 2f + 2f * WallThickness),
                Quaternion.identity, cavern.CalicheRockMatB, true);
            shaftKeep.Add("Shaft_Wall_West");

            EnsureBox("Shaft_Wall_East", shaft.transform,
                new Vector3(shHalf + WallThickness * 0.5f, shWallCY, 0f),
                new Vector3(WallThickness, shWallH, shHalf * 2f + 2f * WallThickness),
                Quaternion.identity, cavern.CalicheRockMatB, true);
            shaftKeep.Add("Shaft_Wall_East");

            // Upper South wall sealing Y in [1.94..2.44] above the 2.00 m North tunnel mouth (top world Y = -0.06).
            EnsureBox("Shaft_Wall_SouthUpper", shaft.transform,
                new Vector3(0f, 2.19f, -(shHalf + WallThickness * 0.5f)),
                new Vector3(shHalf * 2f + 2f * WallThickness, 0.50f, WallThickness),
                Quaternion.identity, cavern.CalicheRockMatA, true);
            shaftKeep.Add("Shaft_Wall_SouthUpper");

            // Concrete ceiling slab & cylindrical manhole throat looking up toward the iron lid (top world Y = -0.06).
            EnsureBox("Shaft_CeilingSlab", shaft.transform,
                new Vector3(0f, 2.34f, 0f),
                new Vector3(shHalf * 2f + 2f * WallThickness, 0.20f, shHalf * 2f + 2f * WallThickness),
                Quaternion.identity, cavern.FacadeBlockGrayMat, true);
            shaftKeep.Add("Shaft_CeilingSlab");

            EnsureCylinder("Shaft_ManholeThroat", shaft.transform,
                new Vector3(0f, shaftH - 0.26f, 0f),
                new Vector3(0.96f, 0.24f, 0.96f),
                Quaternion.identity, cavern.DarkMetalMat, false);
            shaftKeep.Add("Shaft_ManholeThroat");

            EnsureCylinder("Shaft_LidUnderside", shaft.transform,
                new Vector3(0f, shaftH - 0.28f, 0f),
                new Vector3(0.84f, 0.04f, 0.84f),
                Quaternion.identity, cavern.CastIronMat, false);
            shaftKeep.Add("Shaft_LidUnderside");

            // Half-embedded stones & timber framing around the tunnel-to-shaft entrance.
            EnsureBox("Shaft_PortalPost_W", shaft.transform, new Vector3(-0.76f, 1.00f, -0.78f), new Vector3(0.13f, 2.02f, 0.13f), Quaternion.identity, cavern.TimberRoughMat, true);
            shaftKeep.Add("Shaft_PortalPost_W");
            EnsureBox("Shaft_PortalPost_E", shaft.transform, new Vector3(0.76f, 1.00f, -0.78f), new Vector3(0.13f, 2.02f, 0.13f), Quaternion.identity, cavern.TimberRoughMat, true);
            shaftKeep.Add("Shaft_PortalPost_E");
            EnsureBox("Shaft_PortalBeam", shaft.transform, new Vector3(0f, 1.94f, -0.78f), new Vector3(1.64f, 0.13f, 0.13f), Quaternion.identity, cavern.TimberRoughMat, false);
            shaftKeep.Add("Shaft_PortalBeam");

            EnsureCustomMesh("Shaft_Boulder_NW", shaft.transform, cavern.BoulderMeshes[0],
                new Vector3(-0.76f, 0.16f, 0.68f), new Vector3(0.36f, 0.28f, 0.36f), Quaternion.Euler(12f, 40f, 0f), cavern.BoulderRockMat);
            shaftKeep.Add("Shaft_Boulder_NW");
            EnsureCustomMesh("Shaft_Boulder_NE", shaft.transform, cavern.BoulderMeshes[2],
                new Vector3(0.76f, 0.14f, 0.66f), new Vector3(0.34f, 0.24f, 0.34f), Quaternion.Euler(-8f, -35f, 10f), cavern.BoulderRockMat);
            shaftKeep.Add("Shaft_Boulder_NE");

            // Iron rung ladder bolted up the North shaft wall (Y = 0.05..2.38 local -> -2.45..-0.12 world).
            GameObject ladder = EnsureChild(shaft.transform, "Shaft_Ladder");
            ladder.transform.localPosition = new Vector3(0f, 0f, 0.74f);
            ladder.transform.localRotation = Quaternion.identity;
            shaftKeep.Add("Shaft_Ladder");

            EnsureCylinder("Ladder_Rail_L", ladder.transform, new Vector3(-0.22f, 1.18f, 0f), new Vector3(0.036f, 1.16f, 0.036f), Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureCylinder("Ladder_Rail_R", ladder.transform, new Vector3(0.22f, 1.18f, 0f), new Vector3(0.036f, 1.16f, 0.036f), Quaternion.identity, cavern.DarkMetalMat, false);
            for (int r = 0; r < 8; r++)
            {
                float rungY = 0.24f + r * 0.28f;
                EnsureCylinder($"Ladder_Rung_{r:00}", ladder.transform,
                    new Vector3(0f, rungY, 0f),
                    new Vector3(0.030f, 0.22f, 0.030f),
                    Quaternion.Euler(0f, 0f, 90f), cavern.DarkMetalMat, false);
            }

            PruneUnvisitedChildren(shaft.transform, shaftKeep);

            // 2. Interactive Cast-Iron Exit Manhole flush with E 6th Ave (Y = 0.00).
            GameObject manholeGo = EnsureChild(geo, "Manhole_ElPaso_E6thAve");
            manholeGo.transform.position = new Vector3(ExitManholeX, ElPasoSurfaceY, ExitManholeZ);
            manholeGo.transform.rotation = Quaternion.identity;

            var mhKeep = new HashSet<string>(StringComparer.Ordinal);
            EnsureCylinder("Manhole_Rim", manholeGo.transform,
                new Vector3(0f, 0.012f, 0f),
                new Vector3(0.96f, 0.024f, 0.96f),
                Quaternion.identity, cavern.DarkMetalMat, false);
            mhKeep.Add("Manhole_Rim");

            GameObject lidPivot = EnsureChild(manholeGo.transform, "Manhole_LidPivot");
            lidPivot.transform.localPosition = Vector3.zero;
            lidPivot.transform.localRotation = Quaternion.identity;
            mhKeep.Add("Manhole_LidPivot");

            EnsureCylinder("Manhole_Lid", lidPivot.transform,
                new Vector3(0f, 0.026f, 0f),
                new Vector3(0.84f, 0.024f, 0.84f),
                Quaternion.identity, cavern.CastIronMat, false);
            EnsureBox("Manhole_GripNotch", lidPivot.transform,
                new Vector3(0.24f, 0.040f, 0f),
                new Vector3(0.10f, 0.010f, 0.04f),
                Quaternion.identity, cavern.CableBlackMat, false);

            var manhole = manholeGo.GetComponent<SewerManholeInteractable>();
            if (manhole == null) manhole = manholeGo.AddComponent<SewerManholeInteractable>();
            manhole.manholeId = ExitManholeId;
            manhole.labelEs = "Alcantarilla — E 6th Ave, El Paso";
            manhole.labelEn = "Manhole — E 6th Ave, El Paso";
            manhole.lidPivot = lidPivot.transform;
            manhole.surfaceExitPosition = new Vector3(ExitManholeX, ElPasoSurfaceY + 0.05f, ExitManholeZ + 1.45f);
            manhole.surfaceExitYaw = 0f;
            manhole.undergroundLandingPosition = new Vector3(ExitManholeX, ExitShaftFloorY, AscentEndZ + 0.40f);
            manhole.undergroundLandingYaw = 180f;
            manhole.interactionRadius = 2.65f;
            manhole.triggerBackroomsNoClipTwist = false;
            EditorUtility.SetDirty(manhole);

            PruneUnvisitedChildren(manholeGo.transform, mhKeep);

            // 3. Minimal Grounded E 6th Ave (El Paso, TX) Street Environment at Y = 0.00.
            BuildElPasoStreetEnvironment(geo, cavern);
        }

        private static void BuildElPasoStreetEnvironment(Transform geo,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            GameObject street = EnsureChild(geo, "ElPaso_E6thAve_Surface");
            street.transform.position = new Vector3(ExitManholeX, ElPasoSurfaceY, 576.00f);
            street.transform.rotation = Quaternion.identity;

            var keep = new HashSet<string>(StringComparer.Ordinal);

            // Roadway asphalt: 92 m E-W x 11.0 m N-S (world Z 570.5..581.5), top flush at Y = 0.00,
            // thickness 0.22 m (bottom at Y = -0.22 -> cleanly above tunnel ceiling Y <= -0.25).
            EnsureBox("E6th_Road_Asphalt", street.transform,
                new Vector3(0f, -0.11f, 0f),
                new Vector3(92f, 0.22f, 11.0f),
                Quaternion.identity, cavern.AsphaltMat, true);
            keep.Add("E6th_Road_Asphalt");

            // Dashed yellow centerline along Z = 0 (world Z = 576.0) + white curb stripes.
            for (int i = 0; i < 12; i++)
            {
                float x = -38.5f + i * 7.0f;
                string dashName = $"E6th_YellowDash_{i:00}";
                EnsureBox(dashName, street.transform,
                    new Vector3(x, 0.006f, 0f),
                    new Vector3(3.1f, 0.008f, 0.14f),
                    Quaternion.identity, cavern.StreetPaintYellowMat, false);
                keep.Add(dashName);
            }
            EnsureBox("E6th_WhiteEdge_S", street.transform, new Vector3(0f, 0.006f, -5.05f), new Vector3(88f, 0.008f, 0.12f), Quaternion.identity, cavern.StreetPaintWhiteMat, false);
            keep.Add("E6th_WhiteEdge_S");
            EnsureBox("E6th_WhiteEdge_N", street.transform, new Vector3(0f, 0.006f, 5.05f), new Vector3(88f, 0.008f, 0.12f), Quaternion.identity, cavern.StreetPaintWhiteMat, false);
            keep.Add("E6th_WhiteEdge_N");

            // Concrete sidewalks (South Z = -9.5..-5.5 -> world 566.5..570.5; North Z = +5.5..+9.5 -> world 581.5..585.5).
            // Top at Y = +0.14, thickness 0.30 (bottom at -0.16, strictly above ascending tunnel ceiling).
            EnsureBox("E6th_Sidewalk_South", street.transform,
                new Vector3(0f, -0.01f, -7.50f),
                new Vector3(92f, 0.30f, 4.0f),
                Quaternion.identity, cavern.SidewalkConcreteMat, true);
            keep.Add("E6th_Sidewalk_South");

            EnsureBox("E6th_Sidewalk_North", street.transform,
                new Vector3(0f, -0.01f, 7.50f),
                new Vector3(92f, 0.30f, 4.0f),
                Quaternion.identity, cavern.SidewalkConcreteMat, true);
            keep.Add("E6th_Sidewalk_North");

            // Ground apron under North & South building setbacks so zero void can peek through alleys.
            EnsureBox("E6th_GroundApron_North", street.transform,
                new Vector3(0f, -0.08f, 16.5f),
                new Vector3(104f, 0.22f, 15.0f),
                Quaternion.identity, cavern.AsphaltMat, true);
            keep.Add("E6th_GroundApron_North");

            EnsureBox("E6th_GroundApron_South", street.transform,
                new Vector3(0f, -0.08f, -15.5f),
                new Vector3(104f, 0.22f, 13.0f),
                Quaternion.identity, cavern.SidewalkConcreteMat, true);
            keep.Add("E6th_GroundApron_South");

            // North side Segundo Barrio / El Paso commercial & warehouse facades (Z = +9.5..+21.5).
            BuildElPasoFacade(street.transform, "Facade_N_00_BrickWarehouse",
                new Vector3(-30.0f, 0f, 14.5f), 17.5f, 7.2f, 10.0f, cavern.FacadeBrickMat, cavern, keep, hasRollupDoor: true);
            BuildElPasoFacade(street.transform, "Facade_N_01_CreamShop",
                new Vector3(-13.0f, 0f, 14.0f), 15.5f, 5.4f, 9.0f, cavern.FacadeStuccoCreamMat, cavern, keep, hasRollupDoor: false);
            BuildElPasoFacade(street.transform, "Facade_N_02_AdobeCorner",
                new Vector3(3.5f, 0f, 14.4f), 16.5f, 8.0f, 9.8f, cavern.FacadeStuccoTanMat, cavern, keep, hasRollupDoor: false);
            BuildElPasoFacade(street.transform, "Facade_N_03_BlockDepot",
                new Vector3(20.0f, 0f, 14.2f), 15.5f, 5.8f, 9.4f, cavern.FacadeBlockGrayMat, cavern, keep, hasRollupDoor: true);
            BuildElPasoFacade(street.transform, "Facade_N_04_EastBrick",
                new Vector3(36.0f, 0f, 14.5f), 15.5f, 6.8f, 10.0f, cavern.FacadeBrickMat, cavern, keep, hasRollupDoor: false);

            // South side border-edge warehouses & concrete levee/yard wall (Z = -9.5..-20.0) so looking south has zero void.
            BuildElPasoFacade(street.transform, "Facade_S_00_WestYard",
                new Vector3(-28.0f, 0f, -14.2f), 20.0f, 5.6f, 9.0f, cavern.FacadeBlockGrayMat, cavern, keep, hasRollupDoor: true, faceNorth: true);
            BuildElPasoFacade(street.transform, "Facade_S_01_EastWarehouse",
                new Vector3(28.0f, 0f, -14.2f), 20.0f, 6.2f, 9.0f, cavern.FacadeStuccoTanMat, cavern, keep, hasRollupDoor: false, faceNorth: true);

            // Continuous concrete border-side yard/levee wall spanning between the South warehouses.
            EnsureBox("South_LeveeWall_Main", street.transform,
                new Vector3(0f, 1.85f, -9.85f),
                new Vector3(40.0f, 3.70f, 0.48f),
                Quaternion.identity, cavern.FacadeBlockGrayMat, true);
            keep.Add("South_LeveeWall_Main");
            EnsureBox("South_LeveeWall_Cap", street.transform,
                new Vector3(0f, 3.76f, -9.85f),
                new Vector3(40.4f, 0.14f, 0.62f),
                Quaternion.identity, cavern.SidewalkConcreteMat, false);
            keep.Add("South_LeveeWall_Cap");

            // Distant cross-street backdrop silhouettes beyond the East & West street barricades (zero skybox edge).
            EnsureBox("Backdrop_West_Building", street.transform,
                new Vector3(-47.5f, 4.4f, 0f),
                new Vector3(8.0f, 8.8f, 38.0f),
                Quaternion.identity, cavern.FacadeStuccoCreamMat, true);
            keep.Add("Backdrop_West_Building");

            EnsureBox("Backdrop_East_Building", street.transform,
                new Vector3(47.5f, 4.6f, 0f),
                new Vector3(8.0f, 9.2f, 38.0f),
                Quaternion.identity, cavern.FacadeBrickMat, true);
            keep.Add("Backdrop_East_Building");

            // Roadwork barricades & invisible clean perimeter blockers at local X = -27 (world X = 14) and +27 (world X = 68).
            BuildStreetBarricadeLine(street.transform, "Barricade_West", -26.5f, cavern, keep);
            BuildStreetBarricadeLine(street.transform, "Barricade_East", 26.5f, cavern, keep);

            // Green U.S. street sign ("E 6TH AVE") on the South sidewalk near the exit manhole (visible immediately upon emerging!).
            GameObject sign = EnsureChild(street.transform, "E6th_StreetSign");
            sign.transform.localPosition = new Vector3(4.2f, 0.14f, -6.10f);
            sign.transform.localRotation = Quaternion.identity;
            keep.Add("E6th_StreetSign");
            EnsureCylinder("Sign_Post", sign.transform, new Vector3(0f, 1.55f, 0f), new Vector3(0.06f, 1.55f, 0.06f), Quaternion.identity, cavern.DarkMetalMat, true);
            EnsureBox("Sign_Blade_NS", sign.transform, new Vector3(0f, 2.98f, 0f), new Vector3(0.92f, 0.22f, 0.035f), Quaternion.identity, cavern.StreetSignE6thMat, false);
            EnsureBox("Sign_Blade_Cap", sign.transform, new Vector3(0f, 3.12f, 0f), new Vector3(0.09f, 0.06f, 0.09f), Quaternion.identity, cavern.DarkMetalMat, false);

            // Wooden utility poles + emissive-only street lamp heads (0 extra PointLights — keeps scene budget at 8!).
            float[] poleXs = { -18.0f, 2.5f, 22.0f };
            for (int p = 0; p < poleXs.Length; p++)
            {
                string pName = $"E6th_UtilityPole_{p:00}";
                GameObject pole = EnsureChild(street.transform, pName);
                pole.transform.localPosition = new Vector3(poleXs[p], 0.14f, 6.20f);
                pole.transform.localRotation = Quaternion.identity;
                keep.Add(pName);

                EnsureCylinder("Pole_Trunk", pole.transform, new Vector3(0f, 3.60f, 0f), new Vector3(0.22f, 3.60f, 0.22f), Quaternion.identity, cavern.TimberRoughMat, true);
                EnsureBox("Pole_Crossarm", pole.transform, new Vector3(0f, 6.65f, 0f), new Vector3(0.14f, 0.14f, 1.85f), Quaternion.identity, cavern.TimberRoughMat, false);
                EnsureBox("Lamp_Arm", pole.transform, new Vector3(0f, 5.75f, -0.82f), new Vector3(0.07f, 0.07f, 1.65f), Quaternion.identity, cavern.DarkMetalMat, false);
                EnsureBox("Lamp_Head", pole.transform, new Vector3(0f, 5.72f, -1.62f), new Vector3(0.26f, 0.12f, 0.46f), Quaternion.identity, cavern.DarkMetalMat, false);
                EnsureBox("Lamp_Lens", pole.transform, new Vector3(0f, 5.65f, -1.62f), new Vector3(0.20f, 0.04f, 0.34f), Quaternion.identity, cavern.StreetLampGlowMat, false);

                if (p > 0)
                {
                    Vector3 a = new Vector3(poleXs[p - 1], 6.82f, 5.55f);
                    Vector3 b = new Vector3(poleXs[p], 6.82f, 5.55f);
                    EnsureCableSpan($"E6th_OverheadWire_{p:00}_A", street.transform, a, b, cavern.CableBlackMat, keep);
                    EnsureCableSpan($"E6th_OverheadWire_{p:00}_B", street.transform, a + new Vector3(0f, 0f, 1.30f), b + new Vector3(0f, 0f, 1.30f), cavern.CableBlackMat, keep);
                }
            }

            // Street-side El Paso details: fire hydrant, utility box, metal dumpster.
            GameObject hydrant = EnsureChild(street.transform, "E6th_FireHydrant");
            hydrant.transform.localPosition = new Vector3(-5.8f, 0.14f, 6.05f);
            hydrant.transform.localRotation = Quaternion.identity;
            keep.Add("E6th_FireHydrant");
            EnsureCylinder("Hydrant_Body", hydrant.transform, new Vector3(0f, 0.36f, 0f), new Vector3(0.22f, 0.36f, 0.22f), Quaternion.identity, cavern.GeneratorRedMat, true);
            EnsureCylinder("Hydrant_Cap", hydrant.transform, new Vector3(0f, 0.74f, 0f), new Vector3(0.26f, 0.06f, 0.26f), Quaternion.identity, cavern.StreetPaintYellowMat, false);
            EnsureCylinder("Hydrant_Nozzle", hydrant.transform, new Vector3(0f, 0.50f, 0f), new Vector3(0.11f, 0.18f, 0.11f), Quaternion.Euler(0f, 0f, 90f), cavern.StreetPaintYellowMat, false);

            EnsureBox("E6th_Dumpster", street.transform, new Vector3(13.2f, 0.74f, 8.65f), new Vector3(1.85f, 1.22f, 1.15f), Quaternion.identity, cavern.FabricOliveMat, true);
            keep.Add("E6th_Dumpster");

            EnsureBox("E6th_UtilityBox", street.transform, new Vector3(-11.5f, 0.76f, -8.55f), new Vector3(0.82f, 1.25f, 0.54f), Quaternion.identity, cavern.FacadeBlockGrayMat, true);
            keep.Add("E6th_UtilityBox");

            PruneUnvisitedChildren(street.transform, keep);
        }

        private static void BuildElPasoFacade(Transform street, string name, Vector3 localPos,
            float width, float height, float depth, Material wallMat,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, HashSet<string> keep,
            bool hasRollupDoor, bool faceNorth = false)
        {
            GameObject bldg = EnsureChild(street, name);
            bldg.transform.localPosition = localPos;
            bldg.transform.localRotation = Quaternion.identity;
            keep.Add(name);

            EnsureBox("Body", bldg.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, depth), Quaternion.identity, wallMat, true);
            EnsureBox("Parapet", bldg.transform, new Vector3(0f, height + 0.18f, 0f), new Vector3(width + 0.20f, 0.36f, depth + 0.20f), Quaternion.identity, cavern.SidewalkConcreteMat, false);

            float faceZ = faceNorth ? (depth * 0.5f + 0.03f) : -(depth * 0.5f + 0.03f);
            // Upper-story dark windows
            int winCount = Mathf.Max(2, Mathf.FloorToInt(width / 3.8f));
            for (int w = 0; w < winCount; w++)
            {
                float wx = Mathf.Lerp(-width * 0.36f, width * 0.36f, winCount == 1 ? 0.5f : w / (float)(winCount - 1));
                float wy = height > 6.0f ? height - 1.75f : height * 0.58f;
                EnsureBox($"Win_{w:00}", bldg.transform, new Vector3(wx, wy, faceZ), new Vector3(1.45f, 1.25f, 0.08f), Quaternion.identity, cavern.WindowDarkMat, false);
                EnsureBox($"Sill_{w:00}", bldg.transform, new Vector3(wx, wy - 0.68f, faceZ + (faceNorth ? 0.04f : -0.04f)), new Vector3(1.62f, 0.12f, 0.16f), Quaternion.identity, cavern.SidewalkConcreteMat, false);
            }

            // Ground-floor entry door or metal roll-up warehouse door
            if (hasRollupDoor)
            {
                EnsureBox("RollupDoor", bldg.transform, new Vector3(width * 0.14f, 1.55f, faceZ), new Vector3(3.40f, 3.10f, 0.10f), Quaternion.identity, cavern.DarkMetalMat, false);
            }
            else
            {
                EnsureBox("StoreDoor", bldg.transform, new Vector3(-width * 0.18f, 1.18f, faceZ), new Vector3(1.15f, 2.36f, 0.10f), Quaternion.identity, cavern.DarkMetalMat, false);
                EnsureBox("StoreWindow", bldg.transform, new Vector3(width * 0.16f, 1.45f, faceZ), new Vector3(3.20f, 1.65f, 0.08f), Quaternion.identity, cavern.WindowDarkMat, false);
            }
        }

        private static void BuildStreetBarricadeLine(Transform street, string name, float localX,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, HashSet<string> keep)
        {
            GameObject group = EnsureChild(street, name);
            group.transform.localPosition = new Vector3(localX, 0f, 0f);
            group.transform.localRotation = Quaternion.identity;
            keep.Add(name);

            float[] barZs = { -3.4f, 0.0f, 3.4f };
            for (int i = 0; i < barZs.Length; i++)
            {
                float z = barZs[i];
                EnsureBox($"Bar_{i}_RailTop", group.transform, new Vector3(0f, 0.92f, z), new Vector3(0.08f, 0.22f, 2.35f), Quaternion.identity, cavern.BarricadeOrangeMat, true);
                EnsureBox($"Bar_{i}_RailMid", group.transform, new Vector3(0f, 0.56f, z), new Vector3(0.08f, 0.18f, 2.35f), Quaternion.identity, cavern.StreetPaintWhiteMat, false);
                EnsureBox($"Bar_{i}_LegA", group.transform, new Vector3(0f, 0.50f, z - 0.95f), new Vector3(0.42f, 1.00f, 0.08f), Quaternion.identity, cavern.DarkMetalMat, false);
                EnsureBox($"Bar_{i}_LegB", group.transform, new Vector3(0f, 0.50f, z + 0.95f), new Vector3(0.42f, 1.00f, 0.08f), Quaternion.identity, cavern.DarkMetalMat, false);
            }

            // Invisible full-width street perimeter collider preventing walking past the barricades into backdrop buildings.
            Transform perimT = group.transform.Find("Perimeter_Blocker");
            GameObject perim = perimT != null ? perimT.gameObject : new GameObject("Perimeter_Blocker");
            perim.transform.SetParent(group.transform, false);
            perim.transform.localPosition = new Vector3(0f, 1.50f, 0f);
            perim.transform.localRotation = Quaternion.identity;
            var bc = perim.GetComponent<BoxCollider>();
            if (bc == null) bc = perim.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.45f, 3.00f, 20.0f);
        }

        // Return trigger (Phase 2): lets the player walk back west out of the
        // hand-dug tunnel into the sewer branch. Follows the Ensure pattern:
        // creates the trigger volume + component only if missing, and never
        // destroys or disables anything. The player enters the tunnel at
        // X = 25.5, east of this volume, so it does not fire on arrival;
        // walking back west across X = 24.4 triggers the return.
        private static void BuildReturnTrigger(Transform geo)
        {
            GameObject trigger = EnsureChild(geo, "Tunnel_ReturnTrigger");
            trigger.transform.position = new Vector3(23.8f, -3.20f, 28f);
            trigger.transform.rotation = Quaternion.identity;

            var col = trigger.GetComponent<BoxCollider>();
            if (col == null) col = trigger.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.9f, 0f);
            col.size = new Vector3(1.2f, 1.8f, 1.6f);

            if (trigger.GetComponent<SewerTunnelReturnTrigger>() == null)
            {
                trigger.AddComponent<SewerTunnelReturnTrigger>();
            }
        }
    }
}
