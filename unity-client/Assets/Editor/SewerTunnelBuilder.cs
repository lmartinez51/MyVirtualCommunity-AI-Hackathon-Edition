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
        public const float ElPasoDoorZ = 565.00f;      // one-way camouflaged security exit door separating dirt tunnel from El Paso storm drain
        private const float ExitFloorY = ExitShaftFloorY;
        private const float RampDownEndZ = 53.00f;     // end of entrance ramp
        private const float UnderpassEndZ = 66.00f;    // end of underpass section
        private const float DeepEndZ = 450.00f;        // end of deep flat section
        public const float AscentEndZ = ElPasoDoorZ;   // dirt tunnel ends cleanly against El Paso storm-drain concrete wall (Z = 565)
        private const float UnderpassSlabY = -5.35f;   // Av. Abasolo slab (crown must stay below)
        private const float EastToCornerLength = TunnelAxisX - GardeniasEastX; // 17.00 m centerline to corner
        private const float EastLegLength = EastLegEndX - GardeniasEastX;      // 16.20 m (X 24.0 -> 40.2)
        private const float NorthRampLength = RampDownEndZ - NorthRampStartZ;  // 24.20 m (Z 28.8 -> 53.0)
        private const float NorthDeepLength = 397.00f; // Z 53 -> 450
        private const float NorthAscentLength = AscentEndZ - DeepEndZ;         // 115.00 m (Z 450 -> 565)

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

            AssetDatabase.SaveAssets();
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
            if (z >= AscentEndZ) return ExitFloorY;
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

        private static readonly Dictionary<PrimitiveType, Mesh> BuiltinPrimitiveMeshes =
            new Dictionary<PrimitiveType, Mesh>();

        private static Mesh GetBuiltinPrimitiveMesh(PrimitiveType type)
        {
            if (BuiltinPrimitiveMeshes.TryGetValue(type, out Mesh cached) && cached != null)
            {
                return cached;
            }
            GameObject tmp = GameObject.CreatePrimitive(type);
            Mesh mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(tmp);
            BuiltinPrimitiveMeshes[type] = mesh;
            return mesh;
        }

        // State-preserving box: enforces Cube mesh on both create & update, sets material/shadows.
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
                var mf = go.GetComponent<MeshFilter>();
                if (mf == null) mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = GetBuiltinPrimitiveMesh(PrimitiveType.Cube);
                var mr = go.GetComponent<MeshRenderer>();
                if (mr == null) mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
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
                var mf = go.GetComponent<MeshFilter>();
                if (mf == null) mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = GetBuiltinPrimitiveMesh(PrimitiveType.Cylinder);
                var mr = go.GetComponent<MeshRenderer>();
                if (mr == null) mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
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
                var mf = go.GetComponent<MeshFilter>();
                if (mf == null) mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = GetBuiltinPrimitiveMesh(PrimitiveType.Sphere);
                var mr = go.GetComponent<MeshRenderer>();
                if (mr == null) mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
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

        // Grain-matched timber box using one of our world-scale UV timber meshes.
        // Enforces collider presence on BOTH create and update so migrating legacy objects
        // (such as ramp steps) cleanly strips or retains BoxColliders as required.
        private static GameObject EnsureTimberMesh(string name, Transform parent, Mesh mesh,
            Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat, bool addCollider)
        {
            GameObject go = EnsureCustomMesh(name, parent, mesh, localPos, localScale, localRot, mat);
            Collider existingCol = go.GetComponent<Collider>();
            if (addCollider)
            {
                if (existingCol == null)
                {
                    go.AddComponent<BoxCollider>();
                }
            }
            else if (existingCol != null)
            {
                UnityEngine.Object.DestroyImmediate(existingCol);
            }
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

            BuildShoring(geo.transform, cavern, chamberZ);
            BuildRampStepsAndHandrail(geo.transform, cavern);
            BuildProps(geo.transform, cavern, chamberZ);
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
            // (clear interior passage > 1.32 m wide in both East and North directions), joined
            // cleanly underneath world-scale grain-matched horizontal cap beams.
            float postOffset = 0.68f;
            float postH = 1.82f;
            float beamY = postH + BeamSize * 0.5f;
            float beamLen = postOffset * 2f + PostSize;
            EnsureTimberMesh("Corner_Post_NW", corner.transform, cavern.TimberPostMesh,
                new Vector3(-postOffset, postH * 0.5f, postOffset),
                new Vector3(PostSize, postH, PostSize),
                Quaternion.identity, timberMat, true);
            keep.Add("Corner_Post_NW");
            EnsureTimberMesh("Corner_Post_NE", corner.transform, cavern.TimberPostMesh,
                new Vector3(postOffset, postH * 0.5f, postOffset),
                new Vector3(PostSize, postH, PostSize),
                Quaternion.identity, timberMat, true);
            keep.Add("Corner_Post_NE");
            EnsureTimberMesh("Corner_Post_SW", corner.transform, cavern.TimberPostMesh,
                new Vector3(-postOffset, postH * 0.5f, -postOffset),
                new Vector3(PostSize, postH, PostSize),
                Quaternion.identity, timberMat, true);
            keep.Add("Corner_Post_SW");
            EnsureTimberMesh("Corner_Post_SE", corner.transform, cavern.TimberPostMesh,
                new Vector3(postOffset, postH * 0.5f, -postOffset),
                new Vector3(PostSize, postH, PostSize),
                Quaternion.identity, timberMat, true);
            keep.Add("Corner_Post_SE");

            // Overhead corner timber cap beams resting directly on top of the 4 corner posts.
            EnsureTimberMesh("Corner_Beam_West", corner.transform, cavern.TimberCapZMesh,
                new Vector3(-postOffset, beamY, 0f),
                new Vector3(BeamSize, BeamSize, beamLen),
                Quaternion.identity, timberMat, false);
            keep.Add("Corner_Beam_West");
            EnsureTimberMesh("Corner_Beam_North", corner.transform, cavern.TimberCapXMesh,
                new Vector3(0f, beamY, postOffset),
                new Vector3(beamLen, BeamSize, BeamSize),
                Quaternion.identity, timberMat, false);
            keep.Add("Corner_Beam_North");
            EnsureTimberMesh("Corner_Beam_East", corner.transform, cavern.TimberCapZMesh,
                new Vector3(postOffset, beamY, 0f),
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

            for (float s = 3.5f; s <= 551.5f; s += 5.8f)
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

        // Timber shoring: engineered trapezoidal mine sets ("marcos de entibación")
        // fitted cleanly INSIDE the sculpted cavern arch so every vertical post visibly
        // joins the horizontal cap beam with 45-degree knee braces, forged iron joint
        // straps, and uniform world-scale wood grain.
        private static void BuildShoring(Transform geo, SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, float chamberZ)
        {
            GameObject shorings = EnsureChild(geo, "Tunnel_Shorings");
            var keep = new HashSet<string>(StringComparer.Ordinal);
            System.Random rng = new System.Random(ShoringSeed);
            int frameIndex = 0;
            for (float s = 2.0f; s <= 552.0f; s += ShoringSpacing)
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
                BuildShoringFrame(shorings.transform, prefix, pos, dir, cavern, keep);
                frameIndex++;
            }

            PruneUnvisitedChildren(shorings.transform, keep);
        }

        private static void BuildShoringFrame(Transform parent, string prefix, Vector3 pos, Vector3 dir,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, HashSet<string> keep)
        {
            // Trapezoidal mine bent sized cleanly inside the 1.60 m x 2.00 m cavern arch:
            //   - Base of posts anchored at +/- 0.67 m (1.22 m clear corridor for 0.64 m player).
            //   - Slight ~3.2 deg inward batter brings post tops cleanly to +/- 0.57 m at Y = 1.80 m
            //     (completely inside the cavern arch curvature, zero buried rock-clipped joints!).
            //   - Horizontal cap beam rests DIRECTLY ON TOP of both posts (Y = 1.80..1.92, len 1.28 m)
            //     with identical lengthwise wood grain + 45-deg knee braces + iron corner straps.
            Material timberMat = cavern.TimberRoughMat;
            Material ironMat = cavern.DarkMetalMat;

            Vector3 lateralDir = Vector3.Cross(Vector3.up, dir);
            bool spanAlongX = Mathf.Abs(lateralDir.x) > 0.5f;

            const float baseOffset = 0.67f;
            const float topOffset = 0.57f;
            const float beamUnderY = 1.80f;
            float midOffset = (baseOffset + topOffset) * 0.5f;
            float dx = baseOffset - topOffset;
            float postLen = Mathf.Sqrt(beamUnderY * beamUnderY + dx * dx);
            float batterDeg = Mathf.Atan2(dx, beamUnderY) * Mathf.Rad2Deg; // ~3.18 deg

            // Tilt posts inward along lateralDir (rotate around dir axis)
            Quaternion postRotW = Quaternion.AngleAxis(batterDeg, -dir);
            Quaternion postRotE = Quaternion.AngleAxis(batterDeg, dir);

            EnsureTimberMesh(prefix + "PostW", parent, cavern.TimberPostMesh,
                pos + lateralDir * -midOffset + Vector3.up * (beamUnderY * 0.5f),
                new Vector3(PostSize, postLen, PostSize),
                postRotW, timberMat, true);
            keep.Add(prefix + "PostW");

            EnsureTimberMesh(prefix + "PostE", parent, cavern.TimberPostMesh,
                pos + lateralDir * midOffset + Vector3.up * (beamUnderY * 0.5f),
                new Vector3(PostSize, postLen, PostSize),
                postRotE, timberMat, true);
            keep.Add(prefix + "PostE");

            // Horizontal cap beam resting squarely on top of both posts with lengthwise grain.
            float beamLen = topOffset * 2f + PostSize + 0.04f; // 1.30 m: extends cleanly over post tops
            Mesh capMesh = spanAlongX ? cavern.TimberCapXMesh : cavern.TimberCapZMesh;
            Vector3 beamScale = spanAlongX
                ? new Vector3(beamLen, BeamSize, BeamSize)
                : new Vector3(BeamSize, BeamSize, beamLen);
            EnsureTimberMesh(prefix + "Beam", parent, capMesh,
                pos + Vector3.up * (beamUnderY + BeamSize * 0.5f),
                beamScale,
                Quaternion.identity, timberMat, false);
            keep.Add(prefix + "Beam");

            // 45-degree timber knee braces ("tornapuntas") structurally tying posts to cap beam.
            const float braceDrop = 0.24f;
            const float braceLen = 0.34f;
            const float braceThick = 0.075f;
            Quaternion braceRotW = Quaternion.AngleAxis(45f, -dir);
            Quaternion braceRotE = Quaternion.AngleAxis(45f, dir);
            Vector3 bracePosW = pos + lateralDir * -(topOffset - braceDrop * 0.44f) + Vector3.up * (beamUnderY - braceDrop * 0.44f);
            Vector3 bracePosE = pos + lateralDir * (topOffset - braceDrop * 0.44f) + Vector3.up * (beamUnderY - braceDrop * 0.44f);

            EnsureTimberMesh(prefix + "BraceW", parent, cavern.TimberPostMesh,
                bracePosW, new Vector3(braceThick, braceLen, braceThick), braceRotW, timberMat, false);
            keep.Add(prefix + "BraceW");

            EnsureTimberMesh(prefix + "BraceE", parent, cavern.TimberPostMesh,
                bracePosE, new Vector3(braceThick, braceLen, braceThick), braceRotE, timberMat, false);
            keep.Add(prefix + "BraceE");

            // Forged dark-iron corner tie collars at both post-to-beam joints.
            Vector3 tieScale = spanAlongX
                ? new Vector3(PostSize + 0.02f, 0.14f, PostSize + 0.025f)
                : new Vector3(PostSize + 0.025f, 0.14f, PostSize + 0.02f);
            EnsureBox(prefix + "TieW", parent,
                pos + lateralDir * -topOffset + Vector3.up * (beamUnderY + 0.02f),
                tieScale, Quaternion.identity, ironMat, false);
            keep.Add(prefix + "TieW");

            EnsureBox(prefix + "TieE", parent,
                pos + lateralDir * topOffset + Vector3.up * (beamUnderY + 0.02f),
                tieScale, Quaternion.identity, ironMat, false);
            keep.Add(prefix + "TieE");
        }

        // Entrance ramp (Z 28.8 -> 53.0): embedded timber stair sleepers + west handrail.
        // CRITICAL: Visual wooden treads are NON-COLLIDING (addCollider = false) so the smooth
        // continuous sloped Floor BoxColliders carry the player seamlessly both downhill (North)
        // AND uphill (South back toward Ciudad Juárez) without snagging on step risers or
        // losing ceiling headroom at the Z = 53.0 ramp-to-underpass transition!
        private static void BuildRampStepsAndHandrail(Transform geo, SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            Material timberMat = cavern.TimberRoughMat;
            GameObject ramp = EnsureChild(geo, "Tunnel_RampSteps");
            var keep = new HashSet<string>(StringComparer.Ordinal);
            const float stepThickness = 0.08f;
            float railStartZ = 29.20f;
            float railEndZ = 52.40f;
            int stepIndex = 0;
            for (float z = 29.40f; z <= 52.41f; z += 1.0f)
            {
                float floorY = FloorYAt(z);
                string stepName = $"Step_{stepIndex:00}";
                // Embedded low-profile timber sleeper step (top proud by ~2.5 cm, zero collider snag)
                EnsureTimberMesh(stepName, ramp.transform, cavern.TimberStepMesh,
                    new Vector3(TunnelAxisX, floorY - stepThickness * 0.20f, z),
                    new Vector3(1.38f, stepThickness, 0.36f),
                    Quaternion.identity, timberMat, addCollider: false);
                keep.Add(stepName);
                stepIndex++;
            }

            // Handrail: sloped rail along the west side (X = 41 - 0.66), ~0.90 m above
            // the floor, running strictly from Handrail_Post_0 (Z = 29.20) to
            // Handrail_Post_5 (Z = 52.40) with zero protrusion into the 90-degree corner.
            float railX = TunnelAxisX - 0.66f;
            float yStart = FloorYAt(railStartZ) + 0.90f;
            float yEnd = FloorYAt(railEndZ) + 0.90f;
            float spanZ = railEndZ - railStartZ;
            float dy = yEnd - yStart;
            float rampSlope = dy / spanZ;
            float railLen = Mathf.Sqrt(spanZ * spanZ + dy * dy);
            float railMidZ = (railStartZ + railEndZ) * 0.5f;
            float railMidY = (yStart + yEnd) * 0.5f;
            Quaternion railRot = Quaternion.Euler(-Mathf.Atan(rampSlope) * Mathf.Rad2Deg, 0f, 0f);
            EnsureTimberMesh("Handrail_Rail", ramp.transform, cavern.TimberCapZMesh,
                new Vector3(railX, railMidY, railMidZ),
                new Vector3(0.075f, 0.075f, railLen),
                railRot, timberMat, false);
            keep.Add("Handrail_Rail");

            const int postCount = 6;
            for (int i = 0; i < postCount; i++)
            {
                float z = Mathf.Lerp(railStartZ, railEndZ, i / (float)(postCount - 1));
                float floorY = FloorYAt(z);
                string postName = $"Handrail_Post_{i}";
                EnsureTimberMesh(postName, ramp.transform, cavern.TimberPostMesh,
                    new Vector3(railX, floorY + 0.45f, z),
                    new Vector3(0.075f, 0.90f, 0.075f),
                    Quaternion.identity, timberMat, false);
                keep.Add(postName);
            }

            PruneUnvisitedChildren(ramp.transform, keep);
        }

        // Excavation props: asymmetric, realistic multi-part sculpted mining tools & gear
        // (forged steel shovels, head-down grounded pickaxes, hollow steel wheelbarrow with
        // dirt load, ribbed mining buckets, organic burlap dirt sacks, sculpted rubble).
        // Legacy obtrusive vertical hanging pipes (Prop_Rope_*) are pruned completely.
        private static void BuildProps(Transform geo, SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, float chamberZ)
        {
            GameObject props = EnsureChild(geo, "Tunnel_Props");
            var keep = new HashSet<string>(StringComparer.Ordinal);

            // Forged steel excavation shovels (pulled clear of bumpy cavern rock walls with crisp lean).
            BuildShovel(props.transform, "Prop_Shovel_E00", new Vector3(30.0f, EntranceFloorY, 28.50f), 90f, 11f, cavern);
            keep.Add("Prop_Shovel_E00");
            BuildShovel(props.transform, "Prop_Shovel_N00", new Vector3(40.50f, DeepFloorY, 150.0f), 10f, 11f, cavern);
            keep.Add("Prop_Shovel_N00");
            BuildShovel(props.transform, "Prop_Shovel_N01", new Vector3(41.50f, FloorYAt(550.0f), 550.0f), 172f, 11f, cavern);
            keep.Add("Prop_Shovel_N01");

            // Forged steel pickaxes: heavy iron head rests firmly ON THE FLOOR while the true cylindrical
            // hickory handle passes cleanly through the eye collar and leans against the cavern wall.
            BuildPick(props.transform, "Prop_Pick_N00", new Vector3(40.52f, DeepFloorY, 152.0f), 8f, 12f, cavern);
            keep.Add("Prop_Pick_N00");
            BuildPick(props.transform, "Prop_Pick_N01", new Vector3(41.48f, FloorYAt(500.0f), 500.0f), 174f, 12f, cavern);
            keep.Add("Prop_Pick_N01");

            // Detailed metal wheelbarrow with excavated dirt load, tubular steel frame & pneumatic tire.
            BuildWheelbarrow(props.transform, "Prop_Wheelbarrow_N00", new Vector3(40.58f, DeepFloorY, 200.0f), 6f, cavern);
            keep.Add("Prop_Wheelbarrow_N00");

            // Ribbed hollow steel mining buckets with wire bail handles cleared away from rocky walls.
            BuildBucket(props.transform, "Prop_Bucket_N00", new Vector3(41.36f, DeepFloorY, 63.0f), 25f, cavern);
            keep.Add("Prop_Bucket_N00");
            BuildBucket(props.transform, "Prop_Bucket_N01", new Vector3(41.36f, DeepFloorY, 220.0f), -40f, cavern);
            keep.Add("Prop_Bucket_N01");
            BuildBucket(props.transform, "Prop_Bucket_N02", new Vector3(40.64f, DeepFloorY, 350.0f), 115f, cavern);
            keep.Add("Prop_Bucket_N02");

            // Sculpted organic burlap dirt sacks tucked along the side walls (walking lane clear).
            BuildSack(props.transform, "Prop_Sack_E00", new Vector3(35.5f, EntranceFloorY, 27.46f), 18f, cavern);
            keep.Add("Prop_Sack_E00");
            BuildSack(props.transform, "Prop_Sack_N00", new Vector3(40.50f, DeepFloorY, 250.0f), -16f, cavern);
            keep.Add("Prop_Sack_N00");
            BuildSack(props.transform, "Prop_Sack_N01", new Vector3(40.54f, DeepFloorY + 0.14f, 250.28f), 28f, cavern);
            keep.Add("Prop_Sack_N01");
            BuildSack(props.transform, "Prop_Sack_N02", new Vector3(40.48f, DeepFloorY, 250.80f), 68f, cavern);
            keep.Add("Prop_Sack_N02");
            BuildSack(props.transform, "Prop_Sack_N03", new Vector3(40.52f, FloorYAt(520.0f), 520.0f), -26f, cavern);
            keep.Add("Prop_Sack_N03");

            // Sculpted rock/earth rubble pile under the Av. Abasolo underpass.
            BuildRubblePile(props.transform, "Prop_Rubble_N00", new Vector3(41.0f, DeepFloorY, 60.0f), cavern);
            keep.Add("Prop_Rubble_N00");

            // Pick marks on the walls: attached to the wall face of the segment nearest targetZ.
            Transform northLeg = geo.Find("Tunnel_NorthLeg");
            if (northLeg != null)
            {
                AddPickMark(northLeg, 80.0f, true, 1.10f, "PickMark_00", cavern.DarkEarthBackingMat);
                AddPickMark(northLeg, 95.0f, false, 0.85f, "PickMark_01", cavern.DarkEarthBackingMat);
                AddPickMark(northLeg, 110.0f, true, 1.45f, "PickMark_02", cavern.DarkEarthBackingMat);
                AddPickMark(northLeg, 180.0f, false, 1.25f, "PickMark_03", cavern.DarkEarthBackingMat);
                AddPickMark(northLeg, 260.0f, true, 0.70f, "PickMark_04", cavern.DarkEarthBackingMat);
                AddPickMark(northLeg, 320.0f, false, 1.55f, "PickMark_05", cavern.DarkEarthBackingMat);
                AddPickMark(northLeg, 380.0f, true, 1.30f, "PickMark_06", cavern.DarkEarthBackingMat);
                AddPickMark(northLeg, 420.0f, false, 0.95f, "PickMark_07", cavern.DarkEarthBackingMat);
            }

            // Independent fallen shoring timbers (deep section) clear of walls and standing frames.
            BuildCollapsedFrame(props.transform, "Prop_CollapsedFrame_N00", new Vector3(41.0f, DeepFloorY, 277.8f), cavern);
            keep.Add("Prop_CollapsedFrame_N00");

            // Wheelbarrow ruts: two long dark strips along the deep-section floor.
            EnsureBox("Prop_Rut_West", props.transform,
                new Vector3(40.75f, DeepFloorY + 0.015f, 250.0f),
                new Vector3(0.08f, 0.01f, 300.0f),
                Quaternion.identity, cavern.DarkEarthBackingMat, false);
            keep.Add("Prop_Rut_West");
            EnsureBox("Prop_Rut_East", props.transform,
                new Vector3(41.25f, DeepFloorY + 0.015f, 250.0f),
                new Vector3(0.08f, 0.01f, 300.0f),
                Quaternion.identity, cavern.DarkEarthBackingMat, false);
            keep.Add("Prop_Rut_East");

            // Footprints: small dark flats on the floor, alternating sides.
            float[] footprintZ = { 130f, 170f, 230f, 290f, 330f, 390f };
            for (int i = 0; i < footprintZ.Length; i++)
            {
                float x = (i % 2 == 0) ? 40.82f : 41.18f;
                string fpName = $"Prop_Footprint_N{i:00}";
                EnsureBox(fpName, props.transform,
                    new Vector3(x, DeepFloorY + 0.015f, footprintZ[i]),
                    new Vector3(0.25f, 0.005f, 0.08f),
                    Quaternion.Euler(0f, (i % 2 == 0) ? 8f : -6f, 0f), cavern.DarkEarthBackingMat, false);
                keep.Add(fpName);
            }

            // Prune legacy obtrusive hanging pipes (Prop_Rope_N00..N02) and any stale children.
            PruneUnvisitedChildren(props.transform, keep);
        }

        // Professional excavation shovel: sculpted dished steel round-point blade + conical ferrule
        // planted on the floor, turned hickory shaft, steel rivet collar, and D-grip top handle.
        private static void BuildShovel(Transform props, string name, Vector3 basePos,
            float yawDeg, float leanTowardWallDeg, SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            GameObject prop = EnsureChild(props, name);
            prop.transform.position = basePos;
            // Local -X leans toward the adjacent wall when leanTowardWallDeg > 0 (yaw aims -X into wall)
            prop.transform.rotation = Quaternion.Euler(0f, yawDeg, leanTowardWallDeg);

            var keep = new HashSet<string>(StringComparer.Ordinal);

            // Sculpted dished round-point steel blade + ferrule socket resting on dirt floor (Y = 0..0.41)
            EnsureCustomMesh("Blade", prop.transform, cavern.ShovelBladeMesh,
                new Vector3(0f, 0.005f, 0f), Vector3.one, Quaternion.Euler(0f, 90f, 0f), cavern.ToolSteelMat);
            keep.Add("Blade");

            // Turned cylindrical oiled hickory wood shaft seated deeply inside the forged ferrule (Y = 0.27 .. 1.06)
            EnsureCylinder("Shaft", prop.transform,
                new Vector3(-0.010f, 0.665f, 0f),
                new Vector3(0.033f, 0.395f, 0.033f),
                Quaternion.identity, cavern.ToolWoodMat, false);
            keep.Add("Shaft");

            // Steel socket rivet band seated snugly around the upper ferrule lip
            EnsureCylinder("SocketBand", prop.transform,
                new Vector3(-0.010f, 0.410f, 0f),
                new Vector3(0.047f, 0.022f, 0.047f),
                Quaternion.identity, cavern.DarkMetalMat, false);
            keep.Add("SocketBand");

            EnsureCylinder("GripCollar", prop.transform,
                new Vector3(-0.010f, 1.05f, 0f),
                new Vector3(0.042f, 0.032f, 0.042f),
                Quaternion.identity, cavern.ToolSteelMat, false);
            keep.Add("GripCollar");

            // Ergonomic D-grip arms + horizontal hardwood grip bar
            EnsureCylinder("GripArmL", prop.transform,
                new Vector3(-0.010f, 1.11f, -0.046f),
                new Vector3(0.016f, 0.058f, 0.016f),
                Quaternion.Euler(-22f, 0f, 0f), cavern.ToolSteelMat, false);
            keep.Add("GripArmL");

            EnsureCylinder("GripArmR", prop.transform,
                new Vector3(-0.010f, 1.11f, 0.046f),
                new Vector3(0.016f, 0.058f, 0.016f),
                Quaternion.Euler(22f, 0f, 0f), cavern.ToolSteelMat, false);
            keep.Add("GripArmR");

            EnsureCylinder("GripBar", prop.transform,
                new Vector3(-0.010f, 1.162f, 0f),
                new Vector3(0.026f, 0.068f, 0.026f),
                Quaternion.Euler(90f, 0f, 0f), cavern.ToolWoodMat, false);
            keep.Add("GripBar");

            PruneUnvisitedChildren(prop.transform, keep);
        }

        // Professional forged mining pickaxe: heavy curved double-ended steel head rests FIRMLY
        // ON THE FLOOR (physically grounded, NEVER balanced upside-down on the stick!), while
        // the contoured hickory handle rises upward and leans cleanly against the tunnel wall.
        private static void BuildPick(Transform props, string name, Vector3 basePos,
            float yawDeg, float leanTowardWallDeg, SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            GameObject prop = EnsureChild(props, name);
            prop.transform.position = basePos;
            prop.transform.rotation = Quaternion.Euler(0f, yawDeg, leanTowardWallDeg);

            var keep = new HashSet<string>(StringComparer.Ordinal);

            // Sculpted forged steel pickaxe head resting on the dirt floor (arched tips touch Y = 0.004,
            // eye socket center at Y = 0.065; rotated 90 deg around Y so the head runs parallel to wall).
            EnsureCustomMesh("Head", prop.transform, cavern.PickaxeHeadMesh,
                new Vector3(0f, 0.065f, 0f), Vector3.one, Quaternion.Euler(0f, 90f, 0f), cavern.ToolSteelMat);
            keep.Add("Head");

            // Forged eye-collar guard sleeve gripping the head-to-handle junction
            EnsureCylinder("EyeCollar", prop.transform,
                new Vector3(0f, 0.095f, 0f),
                new Vector3(0.050f, 0.038f, 0.064f),
                Quaternion.identity, cavern.DarkMetalMat, false);
            keep.Add("EyeCollar");

            // Ergonomic tapered oiled hickory handle rising upward (Y = 0.05 .. 0.93) seamlessly through eye socket
            EnsureCylinder("Handle", prop.transform,
                new Vector3(0f, 0.49f, 0f),
                new Vector3(0.036f, 0.44f, 0.044f),
                Quaternion.identity, cavern.ToolWoodMat, false);
            keep.Add("Handle");

            // Rounded butt cap at the upper grip end leaning cleanly against the cavern wall
            EnsureSphere("HandleButt", prop.transform,
                new Vector3(0f, 0.93f, 0f),
                new Vector3(0.038f, 0.024f, 0.046f),
                cavern.ToolWoodMat, false);
            keep.Add("HandleButt");

            PruneUnvisitedChildren(prop.transform, keep);
        }

        // Professional excavation wheelbarrow: hollow flared rusted-iron tray + sculpted dirt load,
        // mathematically aligned converging hardwood shafts with coaxial rubber handgrips, cross-rails,
        // braced rear support legs, front axle forks, curved steel nose bumper & protruding rubber tire.
        private static void BuildWheelbarrow(Transform props, string name, Vector3 basePos,
            float yawDeg, SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            GameObject prop = EnsureChild(props, name);
            prop.transform.position = basePos;
            prop.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            var keep = new HashSet<string>(StringComparer.Ordinal);

            // Flared hollow dark-rusted steel tray + conformal fine excavated soil & sand heap filling entire pan
            EnsureCustomMesh("Basin", prop.transform, cavern.WheelbarrowTrayMesh,
                new Vector3(0f, 0.31f, 0.02f), Vector3.one, Quaternion.identity, cavern.RustIronMat);
            keep.Add("Basin");

            EnsureCustomMesh("DirtLoad", prop.transform, cavern.WheelbarrowDirtMesh,
                new Vector3(0f, 0.31f, 0.02f), Vector3.one, Quaternion.identity, cavern.WheelbarrowSoilMat);
            keep.Add("DirtLoad");

            // Half-buried irregular earth clods & angular tunnel rocks breaking up the shoveled soil silhouette
            Vector3[] clodPos =
            {
                new Vector3(-0.07f, 0.59f, -0.04f),
                new Vector3( 0.09f, 0.56f,  0.08f),
                new Vector3(-0.13f, 0.51f,  0.14f),
                new Vector3( 0.02f, 0.61f, -0.11f),
                new Vector3( 0.14f, 0.49f, -0.15f),
                new Vector3(-0.02f, 0.53f,  0.23f),
            };
            Vector3[] clodScale =
            {
                new Vector3(0.085f, 0.052f, 0.072f),
                new Vector3(0.068f, 0.046f, 0.062f),
                new Vector3(0.058f, 0.038f, 0.054f),
                new Vector3(0.052f, 0.036f, 0.048f),
                new Vector3(0.064f, 0.040f, 0.058f),
                new Vector3(0.055f, 0.035f, 0.052f),
            };
            for (int c = 0; c < clodPos.Length; c++)
            {
                string cName = $"DirtClod_{c:00}";
                Material cMat = (c % 2 == 0) ? cavern.WheelbarrowSoilMat : cavern.BoulderRockMat;
                EnsureCustomMesh(cName, prop.transform, cavern.BoulderMeshes[c % cavern.BoulderMeshes.Length],
                    clodPos[c], clodScale[c], Quaternion.Euler(14f * c, 47f * c, -9f * c), cMat);
                keep.Add(cName);
            }

            // Helper: places a timber shaft or cylinder bar strictly between two exact 3D points so handles,
            // grips, forks, and braces ALWAYS connect seamlessly without floating or misaligned Euler angles.
            void PlaceTimberBar(string barName, Vector3 a, Vector3 b, float w, float h, Material mat)
            {
                Vector3 delta = b - a;
                float len = delta.magnitude;
                EnsureTimberMesh(barName, prop.transform, cavern.TimberCapZMesh,
                    (a + b) * 0.5f, new Vector3(w, h, len),
                    Quaternion.LookRotation(delta.normalized, Vector3.up), mat, false);
                keep.Add(barName);
            }

            void PlaceCylBar(string barName, Vector3 a, Vector3 b, float diam, Material mat)
            {
                Vector3 delta = b - a;
                float len = delta.magnitude;
                EnsureCylinder(barName, prop.transform,
                    (a + b) * 0.5f, new Vector3(diam, len * 0.5f, diam),
                    Quaternion.FromToRotation(Vector3.up, delta.normalized), mat, false);
                keep.Add(barName);
            }

            // Twin converging hardwood shafts: wide at rear handgrips (x = +/-0.27), narrow at front wheel axle (x = +/-0.095)
            Vector3 rearL = new Vector3(-0.27f, 0.39f, -0.72f);
            Vector3 frontL = new Vector3(-0.095f, 0.22f, 0.62f);
            Vector3 rearR = new Vector3( 0.27f, 0.39f, -0.72f);
            Vector3 frontR = new Vector3( 0.095f, 0.22f, 0.62f);

            PlaceTimberBar("HandleL", rearL, frontL, 0.042f, 0.048f, cavern.ToolWoodMat);
            PlaceTimberBar("HandleR", rearR, frontR, 0.042f, 0.048f, cavern.ToolWoodMat);

            // Coaxial contoured rubber handgrips sleeved directly onto the rear tips of the exact same shaft rays
            Vector3 dirBackL = (rearL - frontL).normalized;
            Vector3 dirBackR = (rearR - frontR).normalized;
            PlaceCylBar("GripL", rearL - dirBackL * 0.02f, rearL + dirBackL * 0.17f, 0.050f, cavern.RubberTireMat);
            PlaceCylBar("GripR", rearR - dirBackR * 0.02f, rearR + dirBackR * 0.17f, 0.050f, cavern.RubberTireMat);

            // Steel saddle cross-rails supporting the bottom of the tray directly atop the twin shafts
            EnsureBox("TrayRail_R", prop.transform, new Vector3(0f, 0.31f, -0.18f), new Vector3(0.42f, 0.030f, 0.036f), Quaternion.identity, cavern.DarkMetalMat, false);
            keep.Add("TrayRail_R");
            EnsureBox("TrayRail_F", prop.transform, new Vector3(0f, 0.295f, 0.18f), new Vector3(0.36f, 0.030f, 0.036f), Quaternion.identity, cavern.DarkMetalMat, false);
            keep.Add("TrayRail_F");

            // Bent steel rear support legs bolted cleanly to the underside of the shafts + cross-brace + floor shoes
            Vector3 legTopL = Vector3.Lerp(rearL, frontL, 0.33f);
            Vector3 legTopR = Vector3.Lerp(rearR, frontR, 0.33f);
            Vector3 legBotL = new Vector3(legTopL.x, 0.015f, legTopL.z - 0.05f);
            Vector3 legBotR = new Vector3(legTopR.x, 0.015f, legTopR.z - 0.05f);
            PlaceCylBar("LegL", legBotL, legTopL, 0.032f, cavern.DarkMetalMat);
            PlaceCylBar("LegR", legBotR, legTopR, 0.032f, cavern.DarkMetalMat);
            PlaceCylBar("LegBrace", Vector3.Lerp(legBotL, legTopL, 0.32f), Vector3.Lerp(legBotR, legTopR, 0.32f), 0.024f, cavern.DarkMetalMat);
            EnsureBox("LegShoeL", prop.transform, new Vector3(legBotL.x, 0.014f, legBotL.z + 0.05f), new Vector3(0.038f, 0.024f, 0.22f), Quaternion.identity, cavern.DarkMetalMat, false);
            keep.Add("LegShoeL");
            EnsureBox("LegShoeR", prop.transform, new Vector3(legBotR.x, 0.014f, legBotR.z + 0.05f), new Vector3(0.038f, 0.024f, 0.22f), Quaternion.identity, cavern.DarkMetalMat, false);
            keep.Add("LegShoeR");

            // Front axle fork brackets + steel nose bumper looping cleanly ahead of the protruding pneumatic wheel
            Vector3 axleCenter = new Vector3(0f, 0.19f, 0.62f);
            Vector3 axleL = new Vector3(-0.095f, 0.19f, 0.62f);
            Vector3 axleR = new Vector3( 0.095f, 0.19f, 0.62f);
            PlaceCylBar("ForkL", frontL, axleL, 0.026f, cavern.DarkMetalMat);
            PlaceCylBar("ForkR", frontR, axleR, 0.026f, cavern.DarkMetalMat);

            Vector3 guardTipL = new Vector3(-0.095f, 0.26f, 0.81f);
            Vector3 guardTipR = new Vector3( 0.095f, 0.26f, 0.81f);
            PlaceCylBar("FrontGuardL", frontL, guardTipL, 0.024f, cavern.DarkMetalMat);
            PlaceCylBar("FrontGuardR", frontR, guardTipR, 0.024f, cavern.DarkMetalMat);
            PlaceCylBar("FrontGuard", guardTipL, guardTipR, 0.026f, cavern.DarkMetalMat);

            // Rugged 0.38 m pneumatic rubber tire, steel rim & axle protruding cleanly in front of the tray nose
            EnsureCylinder("WheelTire", prop.transform,
                axleCenter, new Vector3(0.38f, 0.052f, 0.38f),
                Quaternion.Euler(0f, 0f, 90f), cavern.RubberTireMat, false);
            keep.Add("WheelTire");
            EnsureCylinder("WheelRim", prop.transform,
                axleCenter, new Vector3(0.20f, 0.056f, 0.20f),
                Quaternion.Euler(0f, 0f, 90f), cavern.ToolSteelMat, false);
            keep.Add("WheelRim");
            EnsureCylinder("WheelAxle", prop.transform,
                axleCenter, new Vector3(0.038f, 0.115f, 0.038f),
                Quaternion.Euler(0f, 0f, 90f), cavern.DarkMetalMat, false);
            keep.Add("WheelAxle");

            PruneUnvisitedChildren(prop.transform, keep);
        }

        // Tapered hollow ribbed steel mining bucket with side ears & draped wire bail handle.
        private static void BuildBucket(Transform props, string name, Vector3 basePos,
            float yawDeg, SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            GameObject prop = EnsureChild(props, name);
            prop.transform.position = basePos;
            prop.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            prop.transform.localScale = new Vector3(1.45f, 1.45f, 1.45f);
            // Strip any legacy primitive MeshFilter/MeshRenderer/Collider from old EnsureCylinder buckets
            var oldMf = prop.GetComponent<MeshFilter>();
            if (oldMf != null) UnityEngine.Object.DestroyImmediate(oldMf);
            var oldMr = prop.GetComponent<MeshRenderer>();
            if (oldMr != null) UnityEngine.Object.DestroyImmediate(oldMr);
            var oldCol = prop.GetComponent<Collider>();
            if (oldCol != null) UnityEngine.Object.DestroyImmediate(oldCol);

            var keep = new HashSet<string>(StringComparer.Ordinal);
            EnsureCustomMesh("PailBody", prop.transform, cavern.BucketMesh,
                Vector3.zero, Vector3.one, Quaternion.identity, cavern.RustIronMat);
            keep.Add("PailBody");
            EnsureCylinder("PailBottom", prop.transform, new Vector3(0f, 0.015f, 0f), new Vector3(0.24f, 0.012f, 0.24f), Quaternion.identity, cavern.RustIronMat, false);
            keep.Add("PailBottom");

            // Side bail lugs & thin curved wire handle draped cleanly over the side
            EnsureBox("BailEarL", prop.transform, new Vector3(-0.152f, 0.292f, 0f), new Vector3(0.016f, 0.032f, 0.024f), Quaternion.identity, cavern.ToolSteelMat, false);
            keep.Add("BailEarL");
            EnsureBox("BailEarR", prop.transform, new Vector3(0.152f, 0.292f, 0f), new Vector3(0.016f, 0.032f, 0.024f), Quaternion.identity, cavern.ToolSteelMat, false);
            keep.Add("BailEarR");
            EnsureCylinder("BailArmL", prop.transform, new Vector3(-0.145f, 0.235f, 0.068f), new Vector3(0.008f, 0.088f, 0.008f), Quaternion.Euler(48f, 0f, -6f), cavern.ToolSteelMat, false);
            keep.Add("BailArmL");
            EnsureCylinder("BailArmR", prop.transform, new Vector3(0.145f, 0.235f, 0.068f), new Vector3(0.008f, 0.088f, 0.008f), Quaternion.Euler(48f, 0f, 6f), cavern.ToolSteelMat, false);
            keep.Add("BailArmR");
            EnsureCylinder("BailGrip", prop.transform, new Vector3(0f, 0.175f, 0.148f), new Vector3(0.018f, 0.125f, 0.018f), Quaternion.Euler(0f, 0f, 90f), cavern.ToolWoodMat, false);
            keep.Add("BailGrip");

            PruneUnvisitedChildren(prop.transform, keep);
        }

        [MenuItem("MyVirtualCommunity/Resize Clandestine Tunnel Buckets")]
        public static void ResizeTunnelBucketsInOpenScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[SewerTunnelBuilder] Failed to open scene: {ScenePath}");
                return;
            }
            (string name, Vector3 pos)[] bucketUpdates =
            {
                ("Prop_Bucket_N00", new Vector3(41.36f, DeepFloorY, 63.0f)),
                ("Prop_Bucket_N01", new Vector3(41.36f, DeepFloorY, 220.0f)),
                ("Prop_Bucket_N02", new Vector3(40.64f, DeepFloorY, 350.0f))
            };
            int updated = 0;
            foreach (var b in bucketUpdates)
            {
                GameObject go = GameObject.Find(b.name);
                if (go == null) continue;
                go.transform.position = b.pos;
                go.transform.localScale = new Vector3(1.45f, 1.45f, 1.45f);
                // Ensure solid metal bottom disk exists on hollow bucket mesh
                Transform bottom = go.transform.Find("PailBottom");
                if (bottom == null)
                {
                    GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    disc.name = "PailBottom";
                    disc.transform.SetParent(go.transform, false);
                    disc.transform.localPosition = new Vector3(0f, 0.015f, 0f);
                    disc.transform.localScale = new Vector3(0.24f, 0.012f, 0.24f);
                    Transform body = go.transform.Find("PailBody");
                    if (body != null && body.GetComponent<MeshRenderer>() != null)
                    {
                        disc.GetComponent<MeshRenderer>().sharedMaterial = body.GetComponent<MeshRenderer>().sharedMaterial;
                    }
                    UnityEngine.Object.DestroyImmediate(disc.GetComponent<Collider>());
                }
                EditorUtility.SetDirty(go.transform);
                updated++;
            }

            // Reposition & separate the 3 fallen timber beams so they never clip walls, frames, or each other.
            GameObject collapsed = GameObject.Find("Prop_CollapsedFrame_N00");
            if (collapsed != null)
            {
                collapsed.transform.position = new Vector3(41.0f, DeepFloorY, 277.8f);
                collapsed.transform.rotation = Quaternion.identity;
                Transform p1 = collapsed.transform.Find("PostStanding");
                if (p1 != null)
                {
                    p1.localPosition = new Vector3(-0.32f, 0.06f, -0.45f);
                    p1.localRotation = Quaternion.Euler(90f, 8f, 0f);
                    EditorUtility.SetDirty(p1);
                }
                Transform p2 = collapsed.transform.Find("PostFallen");
                if (p2 != null)
                {
                    p2.localPosition = new Vector3(0.30f, 0.05f, 0.35f);
                    p2.localScale = new Vector3(PostSize, 0.10f, 1.72f);
                    p2.localRotation = Quaternion.Euler(0f, -10f, 0f);
                    EditorUtility.SetDirty(p2);
                }
                Transform p3 = collapsed.transform.Find("BeamDown");
                if (p3 != null)
                {
                    p3.localPosition = new Vector3(-0.02f, 0.18f, -0.05f);
                    p3.localScale = new Vector3(1.10f, BeamSize, BeamSize);
                    p3.localRotation = Quaternion.Euler(0f, 14f, 0f);
                    EditorUtility.SetDirty(p3);
                }
                EditorUtility.SetDirty(collapsed.transform);
            }

            // Offset Rest Chamber doorway lintel 5mm above posts & 8mm proud west to stop Z-fighting.
            GameObject lintel = GameObject.Find("Chamber_DoorLintel");
            if (lintel != null)
            {
                lintel.transform.localPosition = new Vector3(1.992f, 1.930f, 0f);
                lintel.transform.localScale = new Vector3(0.15f, 0.13f, 1.78f);
                EditorUtility.SetDirty(lintel.transform);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SewerTunnelBuilder] Updated {updated}/3 buckets (1.45x, clear of walls) and separated 3 fallen timbers.");
        }

        // Sculpted slumped burlap dirt sack with organic folds & tied neck collar.
        private static void BuildSack(Transform props, string name, Vector3 pos,
            float yawDeg, SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            GameObject go = EnsureCustomMesh(name, props, cavern.DirtSackMesh,
                pos, Vector3.one, Quaternion.Euler(0f, yawDeg, 0f), cavern.BurlapSackMat);
            // Keep a low compact BoxCollider matching the sack base (never obstructing the center aisle).
            BoxCollider bc = go.GetComponent<BoxCollider>();
            if (bc == null) bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.085f, 0f);
            bc.size = new Vector3(0.52f, 0.17f, 0.32f);
        }

        private static void BuildRubblePile(Transform props, string name, Vector3 basePos,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            GameObject prop = EnsureChild(props, name);
            prop.transform.position = basePos;
            prop.transform.rotation = Quaternion.identity;
            var keep = new HashSet<string>(StringComparer.Ordinal);
            System.Random rng = new System.Random(PropSeed);
            for (int i = 0; i < 6; i++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * 0.44f;
                float z = ((float)rng.NextDouble() * 2f - 1f) * 0.44f;
                float s = 0.22f + (float)rng.NextDouble() * 0.20f;
                float y = 0.04f + (float)rng.NextDouble() * 0.07f;
                string chunkName = $"Chunk_{i}";
                Mesh rockMesh = cavern.BoulderMeshes[i % cavern.BoulderMeshes.Length];
                Material rockMat = (i % 2 == 0) ? cavern.BoulderRockMat : cavern.CalicheRockMatB;
                EnsureCustomMesh(chunkName, prop.transform, rockMesh,
                    new Vector3(x, y, z),
                    new Vector3(s, s * 0.55f, s * 0.92f),
                    Quaternion.Euler((float)rng.NextDouble() * 40f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 40f),
                    rockMat);
                keep.Add(chunkName);
            }
            PruneUnvisitedChildren(prop.transform, keep);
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

        private static void BuildCollapsedFrame(Transform props, string name, Vector3 basePos,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            GameObject prop = EnsureChild(props, name);
            prop.transform.position = basePos;
            prop.transform.rotation = Quaternion.identity;
            // Three independent timbers resting cleanly on the floor (one resting cleanly on top),
            // completely clear of both rocky cavern walls and the standing shoring frame at Z = 280.
            EnsureTimberMesh("PostStanding", prop.transform, cavern.TimberPostMesh,
                new Vector3(-0.32f, 0.06f, -0.45f),
                new Vector3(PostSize, 1.88f, PostSize),
                Quaternion.Euler(90f, 8f, 0f), cavern.TimberRoughMat, true);
            EnsureTimberMesh("PostFallen", prop.transform, cavern.TimberCapZMesh,
                new Vector3(0.30f, 0.05f, 0.35f),
                new Vector3(PostSize, 0.10f, 1.72f),
                Quaternion.Euler(0f, -10f, 0f), cavern.TimberRoughMat, false);
            EnsureTimberMesh("BeamDown", prop.transform, cavern.TimberCapXMesh,
                new Vector3(-0.02f, 0.18f, -0.05f),
                new Vector3(1.10f, BeamSize, BeamSize),
                Quaternion.Euler(0f, 14f, 0f), cavern.TimberRoughMat, false);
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

            // Doorway portal timber frame (clean 1.56 m clear width, 1.86 m clear height, grain-matched).
            EnsureTimberMesh("Chamber_DoorPost_S", chamber, cavern.TimberPostMesh, new Vector3(2.00f, 0.93f, -0.82f), new Vector3(0.13f, 1.86f, 0.13f), Quaternion.identity, timber, true);
            keep.Add("Chamber_DoorPost_S");
            EnsureTimberMesh("Chamber_DoorPost_N", chamber, cavern.TimberPostMesh, new Vector3(2.00f, 0.93f, 0.82f), new Vector3(0.13f, 1.86f, 0.13f), Quaternion.identity, timber, true);
            keep.Add("Chamber_DoorPost_N");
            EnsureTimberMesh("Chamber_DoorLintel", chamber, cavern.TimberCapZMesh, new Vector3(1.992f, 1.930f, 0f), new Vector3(0.15f, 0.13f, 1.78f), Quaternion.identity, timber, false);
            keep.Add("Chamber_DoorLintel");

            // Interior ceiling shoring frames (tucked against North/South perimeter walls, zero walking obstruction).
            EnsureTimberMesh("Chamber_Post_NW", chamber, cavern.TimberPostMesh, new Vector3(-1.58f, 1.04f, 1.92f), new Vector3(0.13f, 2.08f, 0.13f), Quaternion.identity, timber, true);
            keep.Add("Chamber_Post_NW");
            EnsureTimberMesh("Chamber_Post_SW", chamber, cavern.TimberPostMesh, new Vector3(-1.58f, 1.04f, -1.92f), new Vector3(0.13f, 2.08f, 0.13f), Quaternion.identity, timber, true);
            keep.Add("Chamber_Post_SW");
            EnsureTimberMesh("Chamber_Post_NE", chamber, cavern.TimberPostMesh, new Vector3(1.56f, 1.04f, 1.92f), new Vector3(0.13f, 2.08f, 0.13f), Quaternion.identity, timber, true);
            keep.Add("Chamber_Post_NE");
            EnsureTimberMesh("Chamber_Post_SE", chamber, cavern.TimberPostMesh, new Vector3(1.56f, 1.04f, -1.92f), new Vector3(0.13f, 2.08f, 0.13f), Quaternion.identity, timber, true);
            keep.Add("Chamber_Post_SE");

            EnsureTimberMesh("Chamber_Beam_North", chamber, cavern.TimberCapXMesh, new Vector3(0f, 2.04f, 1.12f), new Vector3(3.38f, 0.13f, 0.13f), Quaternion.identity, timber, false);
            keep.Add("Chamber_Beam_North");
            EnsureTimberMesh("Chamber_Beam_South", chamber, cavern.TimberCapXMesh, new Vector3(0f, 2.04f, -1.12f), new Vector3(3.38f, 0.13f, 0.13f), Quaternion.identity, timber, false);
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
            // 1. Folding field cot with X-braced legs, woven canvas mattress, draped wool blanket & sculpted pillow.
            GameObject cot = EnsureChild(chamber, "Chamber_Cot");
            cot.transform.localPosition = new Vector3(-0.74f, 0f, -1.52f);
            cot.transform.localRotation = Quaternion.Euler(0f, -4f, 0f);
            keep.Add("Chamber_Cot");
            var cotKeep = new HashSet<string>(StringComparer.Ordinal);

            // Invisible solid collision footprint + detailed timber side/end rails & X-braced steel legs
            GameObject cotCol = EnsureBox("Cot_Frame", cot.transform, new Vector3(0f, 0.34f, 0f), new Vector3(1.86f, 0.08f, 0.80f), Quaternion.identity, cavern.TimberRoughMat, true);
            if (cotCol.TryGetComponent<MeshRenderer>(out var cotColMr)) cotColMr.enabled = false;
            cotKeep.Add("Cot_Frame");

            EnsureTimberMesh("Cot_Rail_S", cot.transform, cavern.TimberCapXMesh, new Vector3(0f, 0.34f, -0.37f), new Vector3(1.88f, 0.065f, 0.055f), Quaternion.identity, cavern.TimberRoughMat, false);
            cotKeep.Add("Cot_Rail_S");
            EnsureTimberMesh("Cot_Rail_N", cot.transform, cavern.TimberCapXMesh, new Vector3(0f, 0.34f,  0.37f), new Vector3(1.88f, 0.065f, 0.055f), Quaternion.identity, cavern.TimberRoughMat, false);
            cotKeep.Add("Cot_Rail_N");
            EnsureTimberMesh("Cot_Rail_W", cot.transform, cavern.TimberCapZMesh, new Vector3(-0.91f, 0.34f, 0f), new Vector3(0.055f, 0.065f, 0.78f), Quaternion.identity, cavern.TimberRoughMat, false);
            cotKeep.Add("Cot_Rail_W");
            EnsureTimberMesh("Cot_Rail_E", cot.transform, cavern.TimberCapZMesh, new Vector3( 0.91f, 0.34f, 0f), new Vector3(0.055f, 0.065f, 0.78f), Quaternion.identity, cavern.TimberRoughMat, false);
            cotKeep.Add("Cot_Rail_E");

            // Three pairs of X-braced dark steel folding cot legs
            float[] cotLegX = { -0.78f, 0f, 0.78f };
            for (int l = 0; l < cotLegX.Length; l++)
            {
                string lxA = $"Cot_XLegA_{l}";
                string lxB = $"Cot_XLegB_{l}";
                EnsureBox(lxA, cot.transform, new Vector3(cotLegX[l], 0.17f, 0f), new Vector3(0.036f, 0.032f, 0.76f), Quaternion.Euler(27f, 0f, 0f), cavern.DarkMetalMat, false);
                EnsureBox(lxB, cot.transform, new Vector3(cotLegX[l], 0.17f, 0f), new Vector3(0.036f, 0.032f, 0.76f), Quaternion.Euler(-27f, 0f, 0f), cavern.DarkMetalMat, false);
                cotKeep.Add(lxA);
                cotKeep.Add(lxB);
            }
            EnsureBox("Cot_Mattress", cot.transform, new Vector3(0f, 0.415f, 0f), new Vector3(1.80f, 0.095f, 0.72f), Quaternion.identity, cavern.FabricClothMat, false);
            cotKeep.Add("Cot_Mattress");
            EnsureBox("Cot_Blanket", cot.transform, new Vector3(0.24f, 0.485f, 0.01f), new Vector3(1.22f, 0.055f, 0.74f), Quaternion.Euler(0f, 1.8f, 0f), cavern.FabricOliveMat, false);
            cotKeep.Add("Cot_Blanket");
            // Turned-back top cuff fold & front drape edge of wool blanket
            EnsureBox("Cot_BlanketCuff", cot.transform, new Vector3(-0.34f, 0.515f, 0.01f), new Vector3(0.16f, 0.036f, 0.75f), Quaternion.Euler(0f, 1.8f, 0f), cavern.FabricOliveMat, false);
            cotKeep.Add("Cot_BlanketCuff");
            EnsureBox("Cot_BlanketDrapeN", cot.transform, new Vector3(0.24f, 0.415f, 0.375f), new Vector3(1.20f, 0.16f, 0.032f), Quaternion.Euler(0f, 1.8f, 0f), cavern.FabricOliveMat, false);
            cotKeep.Add("Cot_BlanketDrapeN");
            EnsureCustomMesh("Cot_Pillow", cot.transform, cavern.CotPillowMesh, new Vector3(-0.67f, 0.455f, -0.02f), Vector3.one, Quaternion.Euler(0f, 8f, 0f), cavern.FabricClothMat);
            cotKeep.Add("Cot_Pillow");
            PruneUnvisitedChildren(cot.transform, cotKeep);

            // 2. Grain-matched plank wooden table + 4-legged carpenter stool (South-East corner)
            //    with articulated plugged-in desk lamp, unlit backup candle, hand-drawn map, mug & vintage radio.
            GameObject table = EnsureChild(chamber, "Chamber_Table");
            table.transform.localPosition = new Vector3(0.92f, 0f, -1.48f);
            table.transform.localRotation = Quaternion.Euler(0f, 7f, 0f);
            keep.Add("Chamber_Table");
            var tblKeep = new HashSet<string>(StringComparer.Ordinal);

            // Solid invisible tabletop collider + 4 separate grain-matched chamfered wooden planks
            GameObject tblTopCol = EnsureBox("Table_Top", table.transform, new Vector3(0f, 0.74f, 0f), new Vector3(1.08f, 0.06f, 0.68f), Quaternion.identity, cavern.TimberRoughMat, true);
            if (tblTopCol.TryGetComponent<MeshRenderer>(out var tblTopMr)) tblTopMr.enabled = false;
            tblKeep.Add("Table_Top");
            for (int p = 0; p < 4; p++)
            {
                float pz = -0.255f + p * 0.170f;
                string pName = $"Table_Plank_{p}";
                EnsureTimberMesh(pName, table.transform, cavern.TimberCapXMesh, new Vector3(0f, 0.745f, pz), new Vector3(1.08f, 0.048f, 0.162f), Quaternion.identity, cavern.TimberRoughMat, false);
                tblKeep.Add(pName);
            }
            // Under-table apron skirt & lower H-stretcher braces
            EnsureTimberMesh("Table_Apron_N", table.transform, cavern.TimberCapXMesh, new Vector3(0f, 0.685f,  0.27f), new Vector3(0.94f, 0.075f, 0.032f), Quaternion.identity, cavern.TimberRoughMat, false);
            tblKeep.Add("Table_Apron_N");
            EnsureTimberMesh("Table_Apron_S", table.transform, cavern.TimberCapXMesh, new Vector3(0f, 0.685f, -0.27f), new Vector3(0.94f, 0.075f, 0.032f), Quaternion.identity, cavern.TimberRoughMat, false);
            tblKeep.Add("Table_Apron_S");
            EnsureTimberMesh("Table_Stretcher_W", table.transform, cavern.TimberCapZMesh, new Vector3(-0.46f, 0.19f, 0f), new Vector3(0.038f, 0.044f, 0.56f), Quaternion.identity, cavern.TimberRoughMat, false);
            tblKeep.Add("Table_Stretcher_W");
            EnsureTimberMesh("Table_Stretcher_E", table.transform, cavern.TimberCapZMesh, new Vector3( 0.46f, 0.19f, 0f), new Vector3(0.038f, 0.044f, 0.56f), Quaternion.identity, cavern.TimberRoughMat, false);
            tblKeep.Add("Table_Stretcher_E");
            EnsureTimberMesh("Table_Stretcher_Mid", table.transform, cavern.TimberCapXMesh, new Vector3(0f, 0.19f, -0.14f), new Vector3(0.92f, 0.040f, 0.040f), Quaternion.identity, cavern.TimberRoughMat, false);
            tblKeep.Add("Table_Stretcher_Mid");

            EnsureTimberMesh("Table_Leg_FL", table.transform, cavern.TimberPostMesh, new Vector3(-0.46f, 0.36f, -0.27f), new Vector3(0.062f, 0.72f, 0.062f), Quaternion.identity, cavern.TimberRoughMat, false);
            tblKeep.Add("Table_Leg_FL");
            EnsureTimberMesh("Table_Leg_FR", table.transform, cavern.TimberPostMesh, new Vector3( 0.46f, 0.36f, -0.27f), new Vector3(0.062f, 0.72f, 0.062f), Quaternion.identity, cavern.TimberRoughMat, false);
            tblKeep.Add("Table_Leg_FR");
            EnsureTimberMesh("Table_Leg_BL", table.transform, cavern.TimberPostMesh, new Vector3(-0.46f, 0.36f,  0.27f), new Vector3(0.062f, 0.72f, 0.062f), Quaternion.identity, cavern.TimberRoughMat, false);
            tblKeep.Add("Table_Leg_BL");
            EnsureTimberMesh("Table_Leg_BR", table.transform, cavern.TimberPostMesh, new Vector3( 0.46f, 0.36f,  0.27f), new Vector3(0.062f, 0.72f, 0.062f), Quaternion.identity, cavern.TimberRoughMat, false);
            tblKeep.Add("Table_Leg_BR");

            // 4-legged wooden workshop stool tucked slightly askew beside the table
            GameObject stool = EnsureChild(table.transform, "Table_CrateStool");
            stool.transform.localPosition = new Vector3(-0.18f, 0f, 0.56f);
            stool.transform.localRotation = Quaternion.Euler(0f, -19f, 0f);
            stool.transform.localScale = Vector3.one;
            // Remove legacy MeshRenderer/MeshFilter if upgrading from an old primitive Cube Table_CrateStool
            if (stool.TryGetComponent<MeshRenderer>(out var oldStoolMr)) UnityEngine.Object.DestroyImmediate(oldStoolMr);
            if (stool.TryGetComponent<MeshFilter>(out var oldStoolMf)) UnityEngine.Object.DestroyImmediate(oldStoolMf);
            if (stool.TryGetComponent<BoxCollider>(out var oldStoolCol)) UnityEngine.Object.DestroyImmediate(oldStoolCol);
            tblKeep.Add("Table_CrateStool");
            var stoolKeep = new HashSet<string>(StringComparer.Ordinal);
            EnsureTimberMesh("Stool_Seat0", stool.transform, cavern.TimberCapXMesh, new Vector3(0f, 0.44f, -0.095f), new Vector3(0.38f, 0.044f, 0.18f), Quaternion.identity, cavern.TimberRoughMat, true);
            stoolKeep.Add("Stool_Seat0");
            EnsureTimberMesh("Stool_Seat1", stool.transform, cavern.TimberCapXMesh, new Vector3(0f, 0.44f,  0.095f), new Vector3(0.38f, 0.044f, 0.18f), Quaternion.identity, cavern.TimberRoughMat, false);
            stoolKeep.Add("Stool_Seat1");
            EnsureTimberMesh("Stool_Leg_FL", stool.transform, cavern.TimberPostMesh, new Vector3(-0.14f, 0.215f, -0.13f), new Vector3(0.044f, 0.43f, 0.044f), Quaternion.Euler(-4f, 0f, -4f), cavern.TimberRoughMat, false);
            stoolKeep.Add("Stool_Leg_FL");
            EnsureTimberMesh("Stool_Leg_FR", stool.transform, cavern.TimberPostMesh, new Vector3( 0.14f, 0.215f, -0.13f), new Vector3(0.044f, 0.43f, 0.044f), Quaternion.Euler(-4f, 0f,  4f), cavern.TimberRoughMat, false);
            stoolKeep.Add("Stool_Leg_FR");
            EnsureTimberMesh("Stool_Leg_BL", stool.transform, cavern.TimberPostMesh, new Vector3(-0.14f, 0.215f,  0.13f), new Vector3(0.044f, 0.43f, 0.044f), Quaternion.Euler( 4f, 0f, -4f), cavern.TimberRoughMat, false);
            stoolKeep.Add("Stool_Leg_BL");
            EnsureTimberMesh("Stool_Leg_BR", stool.transform, cavern.TimberPostMesh, new Vector3( 0.14f, 0.215f,  0.13f), new Vector3(0.044f, 0.43f, 0.044f), Quaternion.Euler( 4f, 0f,  4f), cavern.TimberRoughMat, false);
            stoolKeep.Add("Stool_Leg_BR");
            EnsureTimberMesh("Stool_Rung_S", stool.transform, cavern.TimberCapXMesh, new Vector3(0f, 0.15f, -0.135f), new Vector3(0.28f, 0.028f, 0.028f), Quaternion.identity, cavern.TimberRoughMat, false);
            stoolKeep.Add("Stool_Rung_S");
            EnsureTimberMesh("Stool_Rung_N", stool.transform, cavern.TimberCapXMesh, new Vector3(0f, 0.15f,  0.135f), new Vector3(0.28f, 0.028f, 0.028f), Quaternion.identity, cavern.TimberRoughMat, false);
            stoolKeep.Add("Stool_Rung_N");
            EnsureTimberMesh("Stool_Rung_W", stool.transform, cavern.TimberCapZMesh, new Vector3(-0.145f, 0.18f, 0f), new Vector3(0.028f, 0.028f, 0.26f), Quaternion.identity, cavern.TimberRoughMat, false);
            stoolKeep.Add("Stool_Rung_W");
            EnsureTimberMesh("Stool_Rung_E", stool.transform, cavern.TimberCapZMesh, new Vector3( 0.145f, 0.18f, 0f), new Vector3(0.028f, 0.028f, 0.26f), Quaternion.identity, cavern.TimberRoughMat, false);
            stoolKeep.Add("Stool_Rung_E");
            PruneUnvisitedChildren(stool.transform, stoolKeep);

            // Articulated workshop desk lamp (classic dark-enamel green spun-metal conical shade + brass joints,
            // plugged into the wall outlet directly behind the table and powered by the generator).
            GameObject lamp = EnsureChild(table.transform, "Table_Lamp");
            lamp.transform.localPosition = new Vector3(-0.36f, 0.77f, -0.17f);
            lamp.transform.localRotation = Quaternion.Euler(0f, 26f, 0f);
            tblKeep.Add("Table_Lamp");
            var lampKeep = new HashSet<string>(StringComparer.Ordinal);
            EnsureCylinder("Lamp_Base", lamp.transform, new Vector3(0f, 0.014f, 0f), new Vector3(0.165f, 0.014f, 0.165f), Quaternion.identity, cavern.LampShadeGreenMat, false);
            lampKeep.Add("Lamp_Base");
            EnsureCylinder("Lamp_BaseCollar", lamp.transform, new Vector3(0f, 0.032f, 0f), new Vector3(0.112f, 0.014f, 0.112f), Quaternion.identity, cavern.BrassMat, false);
            lampKeep.Add("Lamp_BaseCollar");
            EnsureBox("Lamp_Switch", lamp.transform, new Vector3(0f, 0.034f, 0.055f), new Vector3(0.018f, 0.018f, 0.024f), Quaternion.Euler(-16f, 0f, 0f), cavern.GeneratorRedMat, false);
            lampKeep.Add("Lamp_Switch");
            EnsureCylinder("Lamp_CordGrommet", lamp.transform, new Vector3(0f, 0.016f, -0.084f), new Vector3(0.020f, 0.014f, 0.020f), Quaternion.Euler(90f, 0f, 0f), cavern.CableBlackMat, false);
            lampKeep.Add("Lamp_CordGrommet");
            // Articulated lower & upper brass arms + swivel knuckle joints
            EnsureCylinder("Lamp_ArmLower", lamp.transform, new Vector3(0f, 0.145f, -0.036f), new Vector3(0.016f, 0.115f, 0.016f), Quaternion.Euler(-17f, 0f, 0f), cavern.BrassMat, false);
            lampKeep.Add("Lamp_ArmLower");
            EnsureCylinder("Lamp_Joint", lamp.transform, new Vector3(0f, 0.252f, -0.070f), new Vector3(0.032f, 0.018f, 0.032f), Quaternion.Euler(0f, 0f, 90f), cavern.DarkMetalMat, false);
            lampKeep.Add("Lamp_Joint");
            EnsureCylinder("Lamp_ArmUpper", lamp.transform, new Vector3(0f, 0.340f, -0.008f), new Vector3(0.014f, 0.105f, 0.014f), Quaternion.Euler(34f, 0f, 0f), cavern.BrassMat, false);
            lampKeep.Add("Lamp_ArmUpper");
            EnsureSphere("Lamp_HeadJoint", lamp.transform, new Vector3(0f, 0.422f, 0.052f), new Vector3(0.034f, 0.034f, 0.034f), cavern.BrassMat, false);
            lampKeep.Add("Lamp_HeadJoint");
            // Sculpted spun-metal flared conical lamp shade + warm glowing bulb inside
            EnsureCustomMesh("Lamp_Shade", lamp.transform, cavern.DeskLampShadeMesh, new Vector3(0f, 0.405f, 0.068f), Vector3.one, Quaternion.Euler(24f, 0f, 0f), cavern.LampShadeGreenMat);
            lampKeep.Add("Lamp_Shade");
            GameObject lampBulb = EnsureSphere("Lamp_Bulb", lamp.transform, new Vector3(0f, 0.335f, 0.095f), new Vector3(0.058f, 0.072f, 0.058f), cavern.BulbGlassOffMat, false);
            lampKeep.Add("Lamp_Bulb");
            tableLampBulbMr = lampBulb.GetComponent<MeshRenderer>();
            PruneUnvisitedChildren(lamp.transform, lampKeep);

            // Unlit backup wax candle moved back toward the rear edge of the table (ready for future generator failure backup).
            GameObject candle = EnsureChild(table.transform, "Table_Candle");
            candle.transform.localPosition = new Vector3(-0.14f, 0.77f, -0.22f);
            candle.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
            tblKeep.Add("Table_Candle");
            var candleKeep = new HashSet<string>(StringComparer.Ordinal);
            EnsureCylinder("Candle_Saucer", candle.transform, new Vector3(0f, 0.007f, 0f), new Vector3(0.115f, 0.007f, 0.115f), Quaternion.identity, cavern.BrassMat, false);
            candleKeep.Add("Candle_Saucer");
            EnsureCylinder("Candle_SaucerRing", candle.transform, new Vector3(0.058f, 0.016f, 0f), new Vector3(0.026f, 0.007f, 0.026f), Quaternion.Euler(90f, 0f, 0f), cavern.BrassMat, false);
            candleKeep.Add("Candle_SaucerRing");
            EnsureCylinder("Candle_Wax", candle.transform, new Vector3(0f, 0.062f, 0f), new Vector3(0.040f, 0.056f, 0.040f), Quaternion.identity, cavern.CandleWaxMat, false);
            candleKeep.Add("Candle_Wax");
            EnsureSphere("Candle_Drip_0", candle.transform, new Vector3(0.018f, 0.082f, 0.008f), new Vector3(0.012f, 0.036f, 0.012f), cavern.CandleWaxMat, false);
            candleKeep.Add("Candle_Drip_0");
            EnsureSphere("Candle_Drip_1", candle.transform, new Vector3(-0.016f, 0.068f, -0.010f), new Vector3(0.011f, 0.028f, 0.011f), cavern.CandleWaxMat, false);
            candleKeep.Add("Candle_Drip_1");
            // Charred unlit wick protruding cleanly from top of extinguished candle
            EnsureCylinder("Candle_Wick", candle.transform, new Vector3(0f, 0.125f, 0f), new Vector3(0.004f, 0.010f, 0.004f), Quaternion.Euler(8f, 0f, -6f), cavern.CableBlackMat, false);
            candleKeep.Add("Candle_Wick");
            // Keep Candle_Flame child disabled (extinguished) so future generator-blackout backup logic can re-light it cleanly.
            GameObject flame = EnsureSphere("Candle_Flame", candle.transform, new Vector3(0f, 0.146f, 0f), new Vector3(0.018f, 0.036f, 0.018f), cavern.CandleFlameMat, false);
            flame.SetActive(false);
            candleKeep.Add("Candle_Flame");
            candleFlameTr = flame.transform;
            PruneUnvisitedChildren(candle.transform, candleKeep);

            // Annotated hand-drawn tunnel map + corner paperweight + loose note sheet + carpenter pencil + tin coffee mug
            EnsureBox("Table_HandMap", table.transform, new Vector3(0.06f, 0.773f, 0.04f), new Vector3(0.44f, 0.004f, 0.34f), Quaternion.Euler(0f, -7f, 0f), cavern.PaperMapMat, false);
            tblKeep.Add("Table_HandMap");
            EnsureCylinder("Table_MapWeight", table.transform, new Vector3(0.23f, 0.788f, -0.09f), new Vector3(0.044f, 0.014f, 0.044f), Quaternion.identity, cavern.BrassMat, false);
            tblKeep.Add("Table_MapWeight");
            EnsureBox("Table_NoteSheet", table.transform, new Vector3(-0.24f, 0.772f, 0.15f), new Vector3(0.18f, 0.003f, 0.22f), Quaternion.Euler(0f, 16f, 0f), cavern.FabricClothMat, false);
            tblKeep.Add("Table_NoteSheet");
            EnsureCylinder("Table_Pencil", table.transform, new Vector3(0.24f, 0.779f, 0.17f), new Vector3(0.010f, 0.075f, 0.010f), Quaternion.Euler(90f, 34f, 0f), cavern.HardHatYellowMat, false);
            tblKeep.Add("Table_Pencil");
            EnsureCylinder("Table_PencilFerrule", table.transform, new Vector3(0.285f, 0.779f, 0.235f), new Vector3(0.011f, 0.010f, 0.011f), Quaternion.Euler(90f, 34f, 0f), cavern.BrassMat, false);
            tblKeep.Add("Table_PencilFerrule");
            EnsureCylinder("Table_Mug", table.transform, new Vector3(-0.40f, 0.816f, 0.16f), new Vector3(0.078f, 0.046f, 0.078f), Quaternion.identity, cavern.ElPasoGalvanizedMat, false);
            tblKeep.Add("Table_Mug");
            EnsureBox("Table_MugHandle", table.transform, new Vector3(-0.446f, 0.816f, 0.16f), new Vector3(0.024f, 0.052f, 0.012f), Quaternion.identity, cavern.ElPasoGalvanizedMat, false);
            tblKeep.Add("Table_MugHandle");

            // Vintage portable transistor radio with speaker grille, analog dial faceplate, rotary knobs & carry handle
            GameObject radio = EnsureChild(table.transform, "Table_Radio");
            radio.transform.localPosition = new Vector3(0.37f, 0.77f, -0.14f);
            radio.transform.localRotation = Quaternion.Euler(0f, -24f, 0f);
            tblKeep.Add("Table_Radio");
            var radioKeep = new HashSet<string>(StringComparer.Ordinal);
            EnsureBox("Radio_Body", radio.transform, new Vector3(0f, 0.088f, 0f), new Vector3(0.255f, 0.172f, 0.098f), Quaternion.identity, cavern.DarkMetalMat, false);
            radioKeep.Add("Radio_Body");
            EnsureBox("Radio_Dial", radio.transform, new Vector3(0f, 0.090f, 0.051f), new Vector3(0.232f, 0.144f, 0.008f), Quaternion.Euler(0f, 180f, 180f), cavern.RadioFaceMat, false);
            radioKeep.Add("Radio_Dial");
            EnsureCylinder("Radio_KnobL", radio.transform, new Vector3(0.052f, 0.052f, 0.058f), new Vector3(0.028f, 0.012f, 0.028f), Quaternion.Euler(90f, 0f, 0f), cavern.BrassMat, false);
            radioKeep.Add("Radio_KnobL");
            EnsureCylinder("Radio_KnobR", radio.transform, new Vector3(0.094f, 0.052f, 0.058f), new Vector3(0.028f, 0.012f, 0.028f), Quaternion.Euler(90f, 0f, 0f), cavern.BrassMat, false);
            radioKeep.Add("Radio_KnobR");
            EnsureBox("Radio_HandleL", radio.transform, new Vector3(-0.088f, 0.194f, 0f), new Vector3(0.014f, 0.044f, 0.016f), Quaternion.identity, cavern.ElPasoGalvanizedMat, false);
            radioKeep.Add("Radio_HandleL");
            EnsureBox("Radio_HandleR", radio.transform, new Vector3( 0.088f, 0.194f, 0f), new Vector3(0.014f, 0.044f, 0.016f), Quaternion.identity, cavern.ElPasoGalvanizedMat, false);
            radioKeep.Add("Radio_HandleR");
            EnsureBox("Radio_HandleBar", radio.transform, new Vector3(0f, 0.214f, 0f), new Vector3(0.190f, 0.014f, 0.018f), Quaternion.identity, cavern.CableBlackMat, false);
            radioKeep.Add("Radio_HandleBar");
            EnsureCylinder("Radio_Antenna", radio.transform, new Vector3(0.098f, 0.295f, -0.022f), new Vector3(0.007f, 0.185f, 0.007f), Quaternion.Euler(0f, 0f, -12f), cavern.ElPasoGalvanizedMat, false);
            radioKeep.Add("Radio_Antenna");
            EnsureSphere("Radio_AntennaTip", radio.transform, new Vector3(0.136f, 0.474f, -0.022f), new Vector3(0.015f, 0.015f, 0.015f), cavern.ElPasoGalvanizedMat, false);
            radioKeep.Add("Radio_AntennaTip");
            PruneUnvisitedChildren(radio.transform, radioKeep);
            PruneUnvisitedChildren(table.transform, tblKeep);

            // 3. Slatted wooden provisions crate, ribbed water jugs with handles & tin food cans (North-East corner).
            GameObject prov = EnsureChild(chamber, "Chamber_Provisions");
            prov.transform.localPosition = new Vector3(1.02f, 0f, 1.54f);
            prov.transform.localRotation = Quaternion.Euler(0f, -9f, 0f);
            keep.Add("Chamber_Provisions");
            var provKeep = new HashSet<string>(StringComparer.Ordinal);
            EnsureBox("Food_Crate", prov.transform, new Vector3(0f, 0.21f, 0f), new Vector3(0.64f, 0.39f, 0.42f), Quaternion.identity, cavern.DarkEarthBackingMat, true);
            provKeep.Add("Food_Crate");
            // Slatted crate frame posts & horizontal side slats
            for (int sl = 0; sl < 3; sl++)
            {
                float sy = 0.075f + sl * 0.135f;
                EnsureTimberMesh($"Crate_SlatS_{sl}", prov.transform, cavern.TimberCapXMesh, new Vector3(0f, sy, -0.225f), new Vector3(0.68f, 0.095f, 0.024f), Quaternion.identity, cavern.TimberRoughMat, false);
                EnsureTimberMesh($"Crate_SlatN_{sl}", prov.transform, cavern.TimberCapXMesh, new Vector3(0f, sy,  0.225f), new Vector3(0.68f, 0.095f, 0.024f), Quaternion.identity, cavern.TimberRoughMat, false);
                provKeep.Add($"Crate_SlatS_{sl}");
                provKeep.Add($"Crate_SlatN_{sl}");
            }
            EnsureTimberMesh("Crate_Top0", prov.transform, cavern.TimberCapXMesh, new Vector3(0f, 0.415f, -0.11f), new Vector3(0.68f, 0.028f, 0.19f), Quaternion.identity, cavern.TimberRoughMat, false);
            provKeep.Add("Crate_Top0");
            EnsureTimberMesh("Crate_Top1", prov.transform, cavern.TimberCapXMesh, new Vector3(0f, 0.415f,  0.11f), new Vector3(0.68f, 0.028f, 0.19f), Quaternion.identity, cavern.TimberRoughMat, false);
            provKeep.Add("Crate_Top1");
            // Water jugs (1 on floor beside crate, 1 on top) with neck collar & cap
            EnsureCylinder("WaterJug_00", prov.transform, new Vector3(-0.46f, 0.19f, 0.04f), new Vector3(0.24f, 0.19f, 0.24f), Quaternion.identity, cavern.WaterJugMat, true);
            provKeep.Add("WaterJug_00");
            EnsureCylinder("WaterJug_00_Neck", prov.transform, new Vector3(-0.46f, 0.39f, 0.04f), new Vector3(0.08f, 0.025f, 0.08f), Quaternion.identity, cavern.WaterJugMat, false);
            provKeep.Add("WaterJug_00_Neck");
            EnsureCylinder("WaterJug_00_Cap", prov.transform, new Vector3(-0.46f, 0.425f, 0.04f), new Vector3(0.062f, 0.024f, 0.062f), Quaternion.identity, cavern.GeneratorRedMat, false);
            provKeep.Add("WaterJug_00_Cap");
            EnsureCylinder("WaterJug_01", prov.transform, new Vector3(-0.16f, 0.59f, -0.04f), new Vector3(0.22f, 0.165f, 0.22f), Quaternion.identity, cavern.WaterJugMat, false);
            provKeep.Add("WaterJug_01");
            EnsureCylinder("WaterJug_01_Cap", prov.transform, new Vector3(-0.16f, 0.775f, -0.04f), new Vector3(0.055f, 0.024f, 0.055f), Quaternion.identity, cavern.GeneratorRedMat, false);
            provKeep.Add("WaterJug_01_Cap");
            // Tin food cans stacked unevenly on the crate with bright tin rims & colored label wraps
            EnsureCylinder("FoodCan_00", prov.transform, new Vector3(0.14f, 0.485f, 0.06f), new Vector3(0.092f, 0.056f, 0.092f), Quaternion.identity, cavern.ElPasoGalvanizedMat, false);
            provKeep.Add("FoodCan_00");
            EnsureCylinder("FoodCan_00_Label", prov.transform, new Vector3(0.14f, 0.485f, 0.06f), new Vector3(0.095f, 0.042f, 0.095f), Quaternion.identity, cavern.FabricOliveMat, false);
            provKeep.Add("FoodCan_00_Label");
            EnsureCylinder("FoodCan_01", prov.transform, new Vector3(0.25f, 0.485f, -0.02f), new Vector3(0.092f, 0.056f, 0.092f), Quaternion.identity, cavern.ElPasoGalvanizedMat, false);
            provKeep.Add("FoodCan_01");
            EnsureCylinder("FoodCan_01_Label", prov.transform, new Vector3(0.25f, 0.485f, -0.02f), new Vector3(0.095f, 0.042f, 0.095f), Quaternion.identity, cavern.GeneratorRedMat, false);
            provKeep.Add("FoodCan_01_Label");
            EnsureCylinder("FoodCan_02", prov.transform, new Vector3(0.19f, 0.597f, 0.02f), new Vector3(0.092f, 0.056f, 0.092f), Quaternion.identity, cavern.ElPasoGalvanizedMat, false);
            provKeep.Add("FoodCan_02");
            EnsureCylinder("FoodCan_02_Label", prov.transform, new Vector3(0.19f, 0.597f, 0.02f), new Vector3(0.095f, 0.042f, 0.095f), Quaternion.identity, cavern.HardHatYellowMat, false);
            provKeep.Add("FoodCan_02_Label");
            PruneUnvisitedChildren(prov.transform, provKeep);

            // 4. Sculpted draped work coat, canvas shirt & dusty mining hard hat on a wooden wall peg rack (West wall).
            GameObject clothes = EnsureChild(chamber, "Chamber_HangingClothes");
            clothes.transform.localPosition = new Vector3(-1.58f, 1.50f, -0.18f);
            clothes.transform.localRotation = Quaternion.identity;
            keep.Add("Chamber_HangingClothes");
            var clothKeep = new HashSet<string>(StringComparer.Ordinal);
            EnsureTimberMesh("Peg_Rail", clothes.transform, cavern.TimberCapZMesh, new Vector3(-0.04f, 0f, 0f), new Vector3(0.048f, 0.095f, 1.04f), Quaternion.identity, cavern.TimberRoughMat, false);
            clothKeep.Add("Peg_Rail");
            float[] pegZ = { -0.32f, 0.04f, 0.36f };
            for (int pg = 0; pg < pegZ.Length; pg++)
            {
                string pgName = $"Peg_Dowel_{pg}";
                EnsureCylinder(pgName, clothes.transform, new Vector3(0.022f, 0.005f, pegZ[pg]), new Vector3(0.022f, 0.048f, 0.022f), Quaternion.Euler(0f, 0f, -78f), cavern.ToolWoodMat, false);
                clothKeep.Add(pgName);
            }
            EnsureCustomMesh("Hanging_Jacket", clothes.transform, cavern.HangingCoatMesh, new Vector3(0.048f, 0.01f, -0.32f), Vector3.one, Quaternion.identity, cavern.FabricOliveMat);
            clothKeep.Add("Hanging_Jacket");
            EnsureCustomMesh("Hanging_Shirt", clothes.transform, cavern.HangingShirtMesh, new Vector3(0.045f, 0.01f, 0.04f), Vector3.one, Quaternion.identity, cavern.FabricClothMat);
            clothKeep.Add("Hanging_Shirt");
            // Dusty yellow mining hard hat hanging on the third peg
            EnsureSphere("Hanging_HardHatCrown", clothes.transform, new Vector3(0.088f, -0.02f, 0.36f), new Vector3(0.145f, 0.22f, 0.20f), cavern.HardHatYellowMat, false);
            clothKeep.Add("Hanging_HardHatCrown");
            EnsureCylinder("Hanging_HardHatBrim", clothes.transform, new Vector3(0.040f, -0.02f, 0.36f), new Vector3(0.24f, 0.012f, 0.28f), Quaternion.Euler(0f, 0f, 90f), cavern.HardHatYellowMat, false);
            clothKeep.Add("Hanging_HardHatBrim");
            PruneUnvisitedChildren(clothes.transform, clothKeep);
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

            // Wire SewerTunnelGeneratorController component (starts continuously powered ON by default;
            // future narrative triggers can toggle power/blackouts or enable fuel burn anytime).
            var genCtrl = genGo.GetComponent<SewerTunnelGeneratorController>();
            if (genCtrl == null) genCtrl = genGo.AddComponent<SewerTunnelGeneratorController>();
            genCtrl.maxFuel = SewerTunnelGeneratorController.DefaultMaxFuel;
            genCtrl.currentFuel = SewerTunnelGeneratorController.DefaultInitialFuel;
            genCtrl.burnRatePerSecond = SewerTunnelGeneratorController.DefaultBurnRatePerSecond;
            genCtrl.fuelCanRefillAmount = SewerTunnelGeneratorController.DefaultFuelCanAmount;
            genCtrl.startRunning = true;
            genCtrl.consumeFuelContinuously = false;
            genCtrl.bulbOffMaterial = cavern.BulbGlassOffMat;
            genCtrl.bulbOnMaterial = cavern.BulbGlassOnMat;
            genCtrl.bulbDeadMaterial = cavern.BulbGlassDeadMat;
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
                var canKeep = new HashSet<string>(StringComparer.Ordinal);

                // Sculpted chamfered military 20L jerrycan body with embossed X-ribs + solid collider
                GameObject body = EnsureCustomMesh("Can_Body", canGo.transform, cavern.JerrycanBodyMesh, Vector3.zero, Vector3.one, Quaternion.identity, cavern.JerrycanRedMat);
                BoxCollider bodyCol = body.GetComponent<BoxCollider>();
                if (bodyCol == null) bodyCol = body.AddComponent<BoxCollider>();
                bodyCol.center = new Vector3(0f, 0.205f, 0f);
                bodyCol.size = new Vector3(0.28f, 0.41f, 0.16f);
                canKeep.Add("Can_Body");

                // Triple-bar stamped steel carrying handle on top deck
                EnsureBox("Can_Handle", canGo.transform, new Vector3(-0.02f, 0.450f, 0f), new Vector3(0.17f, 0.018f, 0.022f), Quaternion.identity, cavern.JerrycanRedMat, false);
                canKeep.Add("Can_Handle");
                EnsureBox("Can_HandleL", canGo.transform, new Vector3(-0.02f, 0.450f, -0.040f), new Vector3(0.17f, 0.018f, 0.018f), Quaternion.identity, cavern.JerrycanRedMat, false);
                canKeep.Add("Can_HandleL");
                EnsureBox("Can_HandleR", canGo.transform, new Vector3(-0.02f, 0.450f,  0.040f), new Vector3(0.17f, 0.018f, 0.018f), Quaternion.identity, cavern.JerrycanRedMat, false);
                canKeep.Add("Can_HandleR");
                EnsureBox("Can_HandlePostW", canGo.transform, new Vector3(-0.095f, 0.426f, 0f), new Vector3(0.022f, 0.045f, 0.095f), Quaternion.identity, cavern.JerrycanRedMat, false);
                canKeep.Add("Can_HandlePostW");
                EnsureBox("Can_HandlePostE", canGo.transform, new Vector3( 0.055f, 0.426f, 0f), new Vector3(0.022f, 0.045f, 0.095f), Quaternion.identity, cavern.JerrycanRedMat, false);
                canKeep.Add("Can_HandlePostE");
                // Angled metal pour neck + knurled screw cap + brass breather vent
                EnsureCylinder("Can_Spout", canGo.transform, new Vector3(0.096f, 0.422f, 0f), new Vector3(0.042f, 0.032f, 0.042f), Quaternion.Euler(0f, 0f, -24f), cavern.DarkMetalMat, false);
                canKeep.Add("Can_Spout");
                EnsureCylinder("Can_SpoutCap", canGo.transform, new Vector3(0.112f, 0.452f, 0f), new Vector3(0.048f, 0.016f, 0.048f), Quaternion.Euler(0f, 0f, -24f), cavern.CableBlackMat, false);
                canKeep.Add("Can_SpoutCap");
                EnsureCylinder("Can_VentCap", canGo.transform, new Vector3(-0.115f, 0.410f, 0f), new Vector3(0.018f, 0.012f, 0.018f), Quaternion.identity, cavern.BrassMat, false);
                canKeep.Add("Can_VentCap");
                PruneUnvisitedChildren(canGo.transform, canKeep);

                var canComp = canGo.GetComponent<SewerTunnelFuelCanInteractable>();
                if (canComp == null) canComp = canGo.AddComponent<SewerTunnelFuelCanInteractable>();
                canComp.generator = genCtrl;
            }

            return genCtrl;
        }

        // Builds unmistakable industrial power cabling directly out of Chamber_Generator through a
        // wall breaker box & doorway junction box into both North & South tunnel trunk cables,
        // hanging bulbs every ~18 m (with 4 realistically burned-out dead bulbs & 2 gently
        // flickering bulbs), and a strict 8-PointLight URP pool (1 fixed chamber light + 7 dynamic
        // proximity-pooled tunnel lights so every working bulb casts coherent warm moody light).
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
            var pooledTunnelLights = new List<Light>();
            var poweredBulbRenderers = new List<MeshRenderer>();
            var bulbSockets = new List<TunnelBulbSocket>();

            if (tableLampBulbMr != null)
            {
                poweredBulbRenderers.Add(tableLampBulbMr);
            }

            // 1. Unmistakable generator power feed: heavy orange insulated plug cable out of
            //    Gen_ControlPanel -> wall breaker box -> armored ceiling riser -> doorway junction box
            //    -> T-branch feeding both South (Ciudad Juárez) and North (El Paso) tunnel lines.
            Vector3 genPanelOut = new Vector3(RestChamberCenterX - 0.68f, DeepFloorY + 0.36f, chamberZ + 1.24f);
            Vector3 genCordSag = new Vector3(RestChamberCenterX - 0.56f, DeepFloorY + 0.24f, chamberZ + 1.66f);
            Vector3 breakerPos = new Vector3(RestChamberCenterX - 0.52f, DeepFloorY + 1.18f, chamberZ + 1.98f);
            Vector3 breakerCeil = new Vector3(RestChamberCenterX - 0.52f, DeepFloorY + 2.04f, chamberZ + 1.94f);
            Vector3 chamberMidCeil = new Vector3(RestChamberCenterX + 0.05f, DeepFloorY + 2.08f, chamberZ);
            Vector3 junctionPos = new Vector3(RestChamberCenterX + 1.88f, DeepFloorY + 1.72f, chamberZ + 0.72f);
            Vector3 portalCeil = new Vector3(TunnelAxisX - 0.42f, DeepFloorY + 1.78f, chamberZ + 0.35f);
            Vector3 portalTeeSouth = new Vector3(TunnelAxisX - 0.42f, DeepFloorY + 1.78f, chamberZ - 3.0f);
            Vector3 portalTeeNorth = new Vector3(TunnelAxisX - 0.42f, DeepFloorY + 1.78f, chamberZ + 3.0f);

            // Wall-mounted steel breaker box behind generator + doorway junction box
            EnsureBox("Chamber_BreakerBox", lighting.transform, breakerPos, new Vector3(0.24f, 0.30f, 0.12f), Quaternion.identity, cavern.DarkMetalMat, false);
            keep.Add("Chamber_BreakerBox");
            EnsureBox("Chamber_BreakerHandle", lighting.transform, breakerPos + new Vector3(0.05f, 0.02f, -0.07f), new Vector3(0.03f, 0.09f, 0.04f), Quaternion.identity, cavern.GeneratorRedMat, false);
            keep.Add("Chamber_BreakerHandle");

            EnsureBox("Chamber_JunctionBox", lighting.transform, junctionPos, new Vector3(0.14f, 0.22f, 0.20f), Quaternion.identity, cavern.DarkMetalMat, false);
            keep.Add("Chamber_JunctionBox");

            EnsureCableSpan("Cable_Gen_PlugLead", lighting.transform, genPanelOut, genCordSag, cavern.CableOrangeMat, keep, 0.032f);
            EnsureCableSpan("Cable_Gen_ToBreaker", lighting.transform, genCordSag, breakerPos - new Vector3(0f, 0.14f, 0.03f), cavern.CableOrangeMat, keep, 0.032f);
            EnsureCableSpan("Cable_Chamber_Riser", lighting.transform, breakerPos + new Vector3(0f, 0.14f, 0f), breakerCeil, cavern.CableOrangeMat, keep, 0.028f);
            EnsureCableSpan("Cable_Chamber_Across", lighting.transform, breakerCeil, chamberMidCeil, cavern.CableBlackMat, keep, 0.026f);
            EnsureCableSpan("Cable_Chamber_ToJunction", lighting.transform, chamberMidCeil, junctionPos + new Vector3(0f, 0.10f, 0f), cavern.CableOrangeMat, keep, 0.026f);
            EnsureCableSpan("Cable_Chamber_Portal", lighting.transform, junctionPos + new Vector3(0.06f, 0.06f, -0.06f), portalCeil, cavern.CableOrangeMat, keep, 0.026f);
            EnsureCableSpan("Cable_Portal_TeeSouth", lighting.transform, portalCeil, portalTeeSouth, cavern.CableBlackMat, keep, 0.024f);
            EnsureCableSpan("Cable_Portal_TeeNorth", lighting.transform, portalCeil, portalTeeNorth, cavern.CableBlackMat, keep, 0.024f);

            // 1b. Second electrical extension branched directly from the central ceiling bulb junction
            //     across to the opposite (South) cavern wall -> surface-mount duplex wall outlet -> desk lamp plug cord!
            EnsureBox("Chamber_BulbSplitterBox", lighting.transform, chamberMidCeil + new Vector3(0f, 0.01f, 0f),
                new Vector3(0.10f, 0.055f, 0.10f), Quaternion.identity, cavern.DarkMetalMat, false);
            keep.Add("Chamber_BulbSplitterBox");

            Vector3 extBeamPt = new Vector3(RestChamberCenterX + 0.42f, DeepFloorY + 2.00f, chamberZ - 1.12f);
            Vector3 extWallTop = new Vector3(RestChamberCenterX + 0.56f, DeepFloorY + 1.94f, chamberZ - 1.94f);
            Vector3 outletPos = new Vector3(RestChamberCenterX + 0.56f, DeepFloorY + 0.98f, chamberZ - 1.94f);

            EnsureCableSpan("Cable_LampExt_Ceil", lighting.transform, chamberMidCeil, extBeamPt, cavern.CableBlackMat, keep, 0.022f);
            EnsureCableSpan("Cable_LampExt_ToWall", lighting.transform, extBeamPt, extWallTop, cavern.CableBlackMat, keep, 0.022f);
            EnsureCableSpan("Cable_LampExt_Drop", lighting.transform, extWallTop, outletPos + new Vector3(0f, 0.07f, 0f), cavern.CableBlackMat, keep, 0.020f);

            // Cable fastener clips pinning the vertical extension drop cleanly against the South wall
            for (int cl = 0; cl < 3; cl++)
            {
                float cy = Mathf.Lerp(1.22f, 1.78f, cl / 2f);
                string clName = $"Cable_LampExt_Clip_{cl}";
                EnsureBox(clName, lighting.transform, new Vector3(RestChamberCenterX + 0.56f, DeepFloorY + cy, chamberZ - 1.95f),
                    new Vector3(0.044f, 0.018f, 0.036f), Quaternion.identity, cavern.DarkMetalMat, false);
                keep.Add(clName);
            }

            // Surface-mount industrial duplex electrical outlet box on the South wall behind the desk lamp
            GameObject outletGo = EnsureChild(lighting.transform, "Chamber_WallOutlet");
            outletGo.transform.position = outletPos;
            outletGo.transform.rotation = Quaternion.identity;
            keep.Add("Chamber_WallOutlet");
            var outKeep = new HashSet<string>(StringComparer.Ordinal);
            EnsureBox("Outlet_Box", outletGo.transform, new Vector3(0f, 0f, 0.022f), new Vector3(0.095f, 0.140f, 0.048f), Quaternion.identity, cavern.DarkMetalMat, false);
            outKeep.Add("Outlet_Box");
            EnsureBox("Outlet_Faceplate", outletGo.transform, new Vector3(0f, 0f, 0.049f), new Vector3(0.082f, 0.126f, 0.008f), Quaternion.identity, cavern.OutletIvoryMat, false);
            outKeep.Add("Outlet_Faceplate");
            EnsureBox("Outlet_SocketTop", outletGo.transform, new Vector3(0f, 0.028f, 0.054f), new Vector3(0.044f, 0.034f, 0.005f), Quaternion.identity, cavern.CableBlackMat, false);
            outKeep.Add("Outlet_SocketTop");
            EnsureBox("Outlet_SocketBot", outletGo.transform, new Vector3(0f, -0.028f, 0.054f), new Vector3(0.044f, 0.034f, 0.005f), Quaternion.identity, cavern.CableBlackMat, false);
            outKeep.Add("Outlet_SocketBot");
            EnsureCylinder("Outlet_Screw", outletGo.transform, new Vector3(0f, 0f, 0.055f), new Vector3(0.009f, 0.004f, 0.009f), Quaternion.Euler(90f, 0f, 0f), cavern.BrassMat, false);
            outKeep.Add("Outlet_Screw");
            // Molded black 2-prong plug inserted cleanly into the lower duplex socket
            EnsureBox("Outlet_Plug", outletGo.transform, new Vector3(0f, -0.028f, 0.068f), new Vector3(0.032f, 0.028f, 0.030f), Quaternion.identity, cavern.CableBlackMat, false);
            outKeep.Add("Outlet_Plug");
            PruneUnvisitedChildren(outletGo.transform, outKeep);

            // Flexible black power cord curving seamlessly from Outlet_Plug down onto the table & into Table_Lamp base
            Vector3 plugOutPt = outletPos + new Vector3(0f, -0.028f, 0.082f);
            Vector3 cordMidDrop = outletPos + new Vector3(0.01f, -0.17f, 0.14f);
            Transform lampGrommetTr = geo.Find("Tunnel_RestChamber/Chamber_Table/Table_Lamp/Lamp_CordGrommet");
            Vector3 lampCordEnd = lampGrommetTr != null
                ? lampGrommetTr.position
                : new Vector3(RestChamberCenterX + 0.56f, DeepFloorY + 0.785f, chamberZ - 1.66f);
            Vector3 cordTableEdge = new Vector3((cordMidDrop.x + lampCordEnd.x) * 0.5f, DeepFloorY + 0.782f, Mathf.Min(lampCordEnd.z - 0.06f, chamberZ - 1.74f));

            EnsureCableSpan("Cable_Lamp_Cord0", lighting.transform, plugOutPt, cordMidDrop, cavern.CableBlackMat, keep, 0.013f);
            EnsureCableSpan("Cable_Lamp_Cord1", lighting.transform, cordMidDrop, cordTableEdge, cavern.CableBlackMat, keep, 0.013f);
            EnsureCableSpan("Cable_Lamp_Cord2", lighting.transform, cordTableEdge, lampCordEnd, cavern.CableBlackMat, keep, 0.013f);

            // 2. Rest Chamber central hanging bulb + 1 fixed real PointLight (Light #1 of 8).
            BuildHangingBulb(lighting.transform, "Bulb_Chamber_Main",
                chamberMidCeil, 0.24f, cavern, keep,
                poweredBulbRenderers, addPointLight: true,
                lightColor: new Color(1.00f, 0.78f, 0.46f), lightIntensity: 10.5f, lightRange: 12.5f,
                poweredLights: poweredLights, poweredIntensities: poweredIntensities,
                isBurnedOut: false, out Light chamberPt, out _, out _);

            // 3. Main tunnel ceiling power cable & hanging bulbs every ~18 m from East leg (s = 6) to ascent (s = 546).
            //    4 bulbs are realistically burned out (dead smoked glass, never illuminated), creating
            //    authentic dark patches where the [F] flashlight matters.
            const float bulbSpacing = 18.0f;
            var bulbArcPositions = new List<float>();
            for (float s = 6.0f; s <= 550.0f; s += bulbSpacing)
            {
                // Avoid placing a cable hook directly across the 90-degree corner turn gap.
                if (s > 15.5f && s < 19.5f) continue;
                bulbArcPositions.Add(s);
            }

            // Deterministic set of burned-out bulbs & slightly loose flickering bulbs
            // (never burn out the very first entrance bulb or the bulb right outside the chamber!).
            float chamberArcS = EastToCornerLength + (chamberZ - GardeniasZ);
            var burnedOutIndices = new HashSet<int> { 4, 11, 20, 27 };
            var flickerIndices = new HashSet<int> { 7, 23 };

            Vector3? prevAnchor = null;
            for (int i = 0; i < bulbArcPositions.Count; i++)
            {
                float s = bulbArcPositions[i];
                CenterlinePoint(s, out Vector3 floorPos, out Vector3 dir, out float _);
                Vector3 lateralDir = Vector3.Cross(Vector3.up, dir);
                // Tucked neatly along the west/north haunch just inside the timber cap beams (Y = floor + 1.78 m)
                Vector3 anchor = floorPos + lateralDir * -0.38f + Vector3.up * 1.78f;

                if (prevAnchor.HasValue)
                {
                    if (bulbArcPositions[i - 1] <= EastToCornerLength && s > EastToCornerLength)
                    {
                        Vector3 cornerAnchor = new Vector3(TunnelAxisX - 0.38f, EntranceFloorY + 1.78f, GardeniasZ + 0.38f);
                        EnsureCableSpan($"Cable_Span_{i:00}_A", lighting.transform, prevAnchor.Value, cornerAnchor, cavern.CableBlackMat, keep, 0.022f);
                        EnsureCableSpan($"Cable_Span_{i:00}_B", lighting.transform, cornerAnchor, anchor, cavern.CableBlackMat, keep, 0.022f);
                    }
                    else
                    {
                        EnsureCableSpan($"Cable_Span_{i:00}", lighting.transform, prevAnchor.Value, anchor, cavern.CableBlackMat, keep, 0.022f);
                    }
                }
                prevAnchor = anchor;

                bool nearChamber = Mathf.Abs(s - chamberArcS) < 12f;
                bool isBurnedOut = !nearChamber && burnedOutIndices.Contains(i);
                bool hasFlicker = !isBurnedOut && flickerIndices.Contains(i);

                // URP Linear inverse-square falloff calibration: ~5.6–6.8 intensity (vs 68.0 flashlight)
                // casts a visible, moody warm tungsten halo ~5–6 m around each working bulb while leaving
                // dark shadow gaps between the 18 m spaced bulbs and pitch-dark stretches at burned-out sockets.
                float intensity = (i % 3 == 0) ? 5.6f : ((i % 3 == 1) ? 6.8f : 6.1f);
                Color bulbColor = (i % 2 == 0)
                    ? new Color(1.00f, 0.72f, 0.36f)
                    : new Color(0.98f, 0.66f, 0.32f);

                BuildHangingBulb(lighting.transform, $"Bulb_Tunnel_{i:00}",
                    anchor, 0.14f, cavern, keep,
                    poweredBulbRenderers, addPointLight: false,
                    lightColor: bulbColor, lightIntensity: intensity, lightRange: 11.5f,
                    poweredLights: poweredLights, poweredIntensities: poweredIntensities,
                    isBurnedOut: isBurnedOut, out _, out MeshRenderer glassMr, out Transform lightAnchor);

                bulbSockets.Add(new TunnelBulbSocket
                {
                    anchor = lightAnchor,
                    glassRenderer = glassMr,
                    isBurnedOut = isBurnedOut,
                    hasSubtleFlicker = hasFlicker,
                    baseIntensity = intensity,
                    lightRange = 11.5f,
                    lightColor = bulbColor
                });
            }

            // 4. Create strictly 7 proximity-pooled URP PointLights (total 1 chamber + 7 tunnel = 8 PointLights).
            //    At runtime SewerTunnelGeneratorController automatically binds these 7 lights to the
            //    7 nearest WORKING bulb sockets around the player so every working bulb you approach
            //    casts real warm light while keeping scene PointLight count strictly <= 8!
            const int tunnelPoolSize = 7;
            for (int p = 0; p < tunnelPoolSize; p++)
            {
                string poolName = $"Tunnel_LightPool_{p:00}";
                GameObject poolGo = EnsureChild(lighting.transform, poolName);
                keep.Add(poolName);
                var pt = poolGo.GetComponent<Light>();
                if (pt == null) pt = poolGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.00f, 0.72f, 0.36f);
                pt.intensity = 6.1f;
                pt.range = 11.5f;
                pt.shadows = LightShadows.None;
                pt.enabled = true;

                pooledTunnelLights.Add(pt);
                poweredLights.Add(pt);
                poweredIntensities.Add(6.1f);
            }

            PruneUnvisitedChildren(lighting.transform, keep);

            // Finalize generator wiring (starts running continuously with coherent per-bulb lighting).
            genCtrl.chamberLight = chamberPt;
            genCtrl.chamberLightBaseIntensity = 10.5f;
            genCtrl.pooledTunnelLights = pooledTunnelLights;
            genCtrl.poweredLights = poweredLights;
            genCtrl.poweredLightBaseIntensities = poweredIntensities;
            genCtrl.poweredBulbRenderers = poweredBulbRenderers;
            genCtrl.bulbSockets = bulbSockets;
            genCtrl.TryStartGenerator(playSound: false);
            genCtrl.UpdatePooledLightsForFocus(SewerTunnelDoorController.TunnelEntryPosition, 1f);
            EditorUtility.SetDirty(genCtrl);
        }

        private static void EnsureCableSpan(string name, Transform parent, Vector3 a, Vector3 b,
            Material cableMat, HashSet<string> keep, float diameter = 0.022f)
        {
            Vector3 delta = b - a;
            float dist = delta.magnitude;
            if (dist < 0.01f) return;
            Vector3 mid = (a + b) * 0.5f;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, delta / dist);
            EnsureCylinder(name, parent, mid, new Vector3(diameter, dist * 0.5f, diameter), rot, cableMat, false);
            keep.Add(name);
        }

        private static void BuildHangingBulb(Transform parent, string name, Vector3 ceilingAnchor, float dropLen,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, HashSet<string> keep,
            List<MeshRenderer> bulbRenderers, bool addPointLight,
            Color lightColor, float lightIntensity, float lightRange,
            List<Light> poweredLights, List<float> poweredIntensities,
            bool isBurnedOut, out Light createdLight, out MeshRenderer glassRenderer, out Transform lightAnchor)
        {
            createdLight = null;
            GameObject fixture = EnsureChild(parent, name);
            fixture.transform.localPosition = ceilingAnchor;
            fixture.transform.localRotation = Quaternion.identity;
            keep.Add(name);

            EnsureCylinder("CeilingClamp", fixture.transform,
                Vector3.zero,
                new Vector3(0.044f, 0.016f, 0.044f),
                Quaternion.identity, cavern.DarkMetalMat, false);
            EnsureCylinder("DropCord", fixture.transform,
                new Vector3(0f, -dropLen * 0.5f, 0f),
                new Vector3(0.016f, dropLen * 0.5f, 0.016f),
                Quaternion.identity, cavern.CableBlackMat, false);
            EnsureCylinder("Socket", fixture.transform,
                new Vector3(0f, -dropLen - 0.025f, 0f),
                new Vector3(0.052f, 0.028f, 0.052f),
                Quaternion.identity, cavern.DarkMetalMat, false);
            Material initialGlassMat = isBurnedOut ? cavern.BulbGlassDeadMat : cavern.BulbGlassOnMat;
            GameObject glass = EnsureSphere("BulbGlass", fixture.transform,
                new Vector3(0f, -dropLen - 0.085f, 0f),
                new Vector3(0.082f, 0.095f, 0.082f),
                initialGlassMat, false);

            glassRenderer = glass.GetComponent<MeshRenderer>();
            if (glassRenderer != null && !isBurnedOut)
            {
                bulbRenderers.Add(glassRenderer);
            }

            GameObject anchorGo = EnsureChild(fixture.transform, "LightAnchor");
            anchorGo.transform.localPosition = new Vector3(0f, -dropLen - 0.14f, 0f);
            anchorGo.transform.localRotation = Quaternion.identity;
            lightAnchor = anchorGo.transform;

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
                pt.enabled = true;
                poweredLights.Add(pt);
                poweredIntensities.Add(lightIntensity);
                createdLight = pt;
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
        // Phase 4 + El Paso Municipal Storm-Drain Junction Redesign:
        //   1. Tunnel_ExitShaft (origin (41.00, -2.50, 571.85)):
        //      Full concrete El Paso municipal storm-drain junction node ("EPWater MH-604 — E 6th Ave")
        //      spanning Z = 565.00 .. 572.70 with:
        //        - Strict one-way camouflaged security exit door (ElPaso_OneWayExitDoor) at Z = 565.00:
        //          mechanical waist-height push-bar on the clandestine tunnel (-Z) side, flush handle-less
        //          riveted steel utility panel on the El Paso storm-drain (+Z) side.
        //        - Wet poured-concrete walls, ceiling ribs, galvanized conduit pipes, US municipal stencil
        //          plaques, central East–West storm-drain water trough with raised galvanized walk grate,
        //          and an independent caged municipal vapor lamp wired into the 8-light URP pool.
        //        - Recessed hollow circular concrete manhole riser chimney (ElPasoManholeRiserMesh) flush
        //          into the ceiling slab above the galvanized ladder — zero hanging gray drum!
        //        - West & East 4.0 m deep stubbed collector tunnels sealed with locked heavy steel grates
        //          and maintenance barricade plaques, ready for future El Paso sewer system expansion.
        //   2. Manhole_ElPaso_E6thAve: interactive cast-iron street manhole on E 6th Ave (Y = 0.00).
        //   3. ElPaso_E6thAve_Surface: minimal, solid, cleanly bounded E 6th Ave street in El Paso.
        private static void BuildElPasoExitAndStreet(Transform geo,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern)
        {
            // Remove the obsolete Phase 1 placeholder rock bulkhead if present from prior migrations.
            Transform oldBulkhead = geo.Find("Tunnel_NorthEnd_Bulkhead_Phase4Exit");
            if (oldBulkhead != null)
            {
                UnityEngine.Object.DestroyImmediate(oldBulkhead.gameObject);
            }

            // 1. El Paso Storm-Drain Junction Chamber (origin at manhole center (41.00, -2.50, 571.85)).
            //    South partition / one-way door sits at local z = -6.85 (world Z = 565.00).
            //    Main East–West storm-drain gallery spans local z = -6.72 .. -1.10, x = -2.60 .. +2.60.
            //    North manhole riser alcove spans local z = -1.10 .. +0.85, x = -1.40 .. +1.40.
            GameObject shaft = EnsureChild(geo, "Tunnel_ExitShaft");
            shaft.transform.position = new Vector3(ExitManholeX, ExitShaftFloorY, ExitManholeZ);
            shaft.transform.rotation = Quaternion.identity;

            var shaftKeep = new HashSet<string>(StringComparer.Ordinal);
            const float doorLocalZ = ElPasoDoorZ - ExitManholeZ; // -6.85
            const float ceilUnderY = 2.18f;                      // world Y = -0.32
            const float wallTopY = 2.44f;                        // world Y = -0.06 (strictly below street Y = 0)
            float fullWallH = wallTopY + FloorThickness;
            float fullWallCY = (wallTopY - FloorThickness) * 0.5f;

            // --- A. Continuous Poured-Concrete Chamber Floor (walkable from Z = 564.8 .. 573.1) ---
            EnsureBox("Shaft_Floor", shaft.transform,
                new Vector3(0f, -FloorThickness * 0.5f, -2.95f),
                new Vector3(5.70f, FloorThickness, 8.20f),
                Quaternion.identity, cavern.ElPasoConcreteMat, true);
            shaftKeep.Add("Shaft_Floor");

            // --- B. South Partition Wall (Z = 565.00) with exact 1.04 x 1.94 m doorway cutout (zero coplanar overlap) ---
            const float doorHalfW = 0.52f;
            const float doorH = 1.94f;
            EnsureBox("Shaft_Wall_SouthLeft", shaft.transform,
                new Vector3(-1.68f, fullWallCY, doorLocalZ),
                new Vector3(2.32f, fullWallH, WallThickness),
                Quaternion.identity, cavern.ElPasoConcreteMat, true);
            shaftKeep.Add("Shaft_Wall_SouthLeft");

            EnsureBox("Shaft_Wall_SouthRight", shaft.transform,
                new Vector3(1.68f, fullWallCY, doorLocalZ),
                new Vector3(2.32f, fullWallH, WallThickness),
                Quaternion.identity, cavern.ElPasoConcreteMat, true);
            shaftKeep.Add("Shaft_Wall_SouthRight");

            EnsureBox("Shaft_Wall_SouthUpper", shaft.transform,
                new Vector3(0f, (doorH + wallTopY) * 0.5f, doorLocalZ),
                new Vector3(doorHalfW * 2f, wallTopY - doorH, WallThickness),
                Quaternion.identity, cavern.ElPasoConcreteMat, true);
            shaftKeep.Add("Shaft_Wall_SouthUpper");

            // Heavy timber portal frame bracing the broken tunnel earth tightly against the bolted steel bulkhead
            EnsureTimberMesh("Shaft_PortalPost_W", shaft.transform, cavern.TimberPostMesh,
                new Vector3(-0.64f, 0.96f, doorLocalZ - 0.19f), new Vector3(0.14f, 1.92f, 0.14f),
                Quaternion.identity, cavern.TimberRoughMat, true);
            shaftKeep.Add("Shaft_PortalPost_W");
            EnsureTimberMesh("Shaft_PortalPost_E", shaft.transform, cavern.TimberPostMesh,
                new Vector3( 0.64f, 0.96f, doorLocalZ - 0.19f), new Vector3(0.14f, 1.92f, 0.14f),
                Quaternion.identity, cavern.TimberRoughMat, true);
            shaftKeep.Add("Shaft_PortalPost_E");
            EnsureTimberMesh("Shaft_PortalBeam", shaft.transform, cavern.TimberCapXMesh,
                new Vector3(0f, 1.985f, doorLocalZ - 0.19f), new Vector3(1.56f, 0.14f, 0.14f),
                Quaternion.identity, cavern.TimberRoughMat, false);
            shaftKeep.Add("Shaft_PortalBeam");
            EnsureBox("Shaft_PortalTie_W", shaft.transform,
                new Vector3(-0.64f, 1.91f, doorLocalZ - 0.19f), new Vector3(0.16f, 0.13f, 0.16f),
                Quaternion.identity, cavern.DarkMetalMat, false);
            shaftKeep.Add("Shaft_PortalTie_W");
            EnsureBox("Shaft_PortalTie_E", shaft.transform,
                new Vector3( 0.64f, 1.91f, doorLocalZ - 0.19f), new Vector3(0.16f, 0.13f, 0.16f),
                Quaternion.identity, cavern.DarkMetalMat, false);
            shaftKeep.Add("Shaft_PortalTie_E");

            // --- C. Strict One-Way Camouflaged Push-Bar Security Exit Door at Z = 565.00 ---
            BuildElPasoOneWayDoor(shaft.transform, doorLocalZ, cavern, shaftKeep);

            // --- D. North Manhole Access Alcove (exact butt joints, zero coplanar corner Z-fighting) ---
            EnsureBox("Shaft_Wall_North", shaft.transform,
                new Vector3(0f, fullWallCY, 0.85f + WallThickness * 0.5f),
                new Vector3(3.28f, fullWallH, WallThickness),
                Quaternion.identity, cavern.ElPasoConcreteMat, true);
            shaftKeep.Add("Shaft_Wall_North");

            EnsureBox("Shaft_Wall_West", shaft.transform,
                new Vector3(-(1.40f + WallThickness * 0.5f), fullWallCY, -0.065f),
                new Vector3(WallThickness, fullWallH, 1.83f),
                Quaternion.identity, cavern.ElPasoConcreteMat, true);
            shaftKeep.Add("Shaft_Wall_West");

            EnsureBox("Shaft_Wall_East", shaft.transform,
                new Vector3(1.40f + WallThickness * 0.5f, fullWallCY, -0.065f),
                new Vector3(WallThickness, fullWallH, 1.83f),
                Quaternion.identity, cavern.ElPasoConcreteMat, true);
            shaftKeep.Add("Shaft_Wall_East");

            // Shoulder walls connecting the 5.20 m gallery to the 2.80 m manhole alcove at local z = -1.10 (exact x = +/-1.40..+/-2.60)
            EnsureBox("Shaft_AlcoveShoulder_W", shaft.transform,
                new Vector3(-2.00f, fullWallCY, -1.10f),
                new Vector3(1.20f, fullWallH, WallThickness),
                Quaternion.identity, cavern.ElPasoConcreteMat, true);
            shaftKeep.Add("Shaft_AlcoveShoulder_W");

            EnsureBox("Shaft_AlcoveShoulder_E", shaft.transform,
                new Vector3(2.00f, fullWallCY, -1.10f),
                new Vector3(1.20f, fullWallH, WallThickness),
                Quaternion.identity, cavern.ElPasoConcreteMat, true);
            shaftKeep.Add("Shaft_AlcoveShoulder_E");

            // Gallery West/East walls framing the 2.20 m wide future-expansion collector portals (exact butt joints at z = -6.73 and -0.98)
            EnsureBox("ElPaso_GalleryWall_WS", shaft.transform,
                new Vector3(-(2.60f + WallThickness * 0.5f), fullWallCY, -5.565f),
                new Vector3(WallThickness, fullWallH, 2.33f),
                Quaternion.identity, cavern.ElPasoConcreteMat, true);
            shaftKeep.Add("ElPaso_GalleryWall_WS");

            EnsureBox("ElPaso_GalleryWall_WN", shaft.transform,
                new Vector3(-(2.60f + WallThickness * 0.5f), fullWallCY, -1.59f),
                new Vector3(WallThickness, fullWallH, 1.22f),
                Quaternion.identity, cavern.ElPasoConcreteMat, true);
            shaftKeep.Add("ElPaso_GalleryWall_WN");

            EnsureBox("ElPaso_GalleryWall_ES", shaft.transform,
                new Vector3(2.60f + WallThickness * 0.5f, fullWallCY, -5.565f),
                new Vector3(WallThickness, fullWallH, 2.33f),
                Quaternion.identity, cavern.ElPasoConcreteMat, true);
            shaftKeep.Add("ElPaso_GalleryWall_ES");

            EnsureBox("ElPaso_GalleryWall_EN", shaft.transform,
                new Vector3(2.60f + WallThickness * 0.5f, fullWallCY, -1.59f),
                new Vector3(WallThickness, fullWallH, 1.22f),
                Quaternion.identity, cavern.ElPasoConcreteMat, true);
            shaftKeep.Add("ElPaso_GalleryWall_EN");

            // --- E. Ceiling Colliders + Single Unified Concrete Ceiling Mesh + Recessed Circular Manhole Riser ---
            // Invisible physics slabs guarantee solid collision & ceiling raycasts while ElPaso_UnifiedCeiling
            // renders ONE continuous, uniform-grain poured-concrete ceiling with a true circular manhole cutout.
            GameObject gCeil = EnsureBox("ElPaso_GalleryCeiling", shaft.transform,
                new Vector3(0f, 2.31f, -3.70f),
                new Vector3(5.70f, 0.26f, 6.50f),
                Quaternion.identity, cavern.ElPasoConcreteDarkMat, true);
            if (gCeil.TryGetComponent<MeshRenderer>(out var gCeilMr)) gCeilMr.enabled = false;
            shaftKeep.Add("ElPaso_GalleryCeiling");

            GameObject cN = EnsureBox("Shaft_Ceil_N", shaft.transform, new Vector3(0f, 2.31f, 0.72f), new Vector3(3.10f, 0.26f, 0.54f), Quaternion.identity, cavern.ElPasoConcreteDarkMat, true);
            if (cN.TryGetComponent<MeshRenderer>(out var cNMr)) cNMr.enabled = false;
            shaftKeep.Add("Shaft_Ceil_N");
            GameObject cW = EnsureBox("Shaft_Ceil_W", shaft.transform, new Vector3(-1.00f, 2.31f, 0f), new Vector3(1.10f, 0.26f, 0.90f), Quaternion.identity, cavern.ElPasoConcreteDarkMat, true);
            if (cW.TryGetComponent<MeshRenderer>(out var cWMr)) cWMr.enabled = false;
            shaftKeep.Add("Shaft_Ceil_W");
            GameObject cE = EnsureBox("Shaft_Ceil_E", shaft.transform, new Vector3(1.00f, 2.31f, 0f), new Vector3(1.10f, 0.26f, 0.90f), Quaternion.identity, cavern.ElPasoConcreteDarkMat, true);
            if (cE.TryGetComponent<MeshRenderer>(out var cEMr)) cEMr.enabled = false;
            shaftKeep.Add("Shaft_Ceil_E");

            // Unified single-pattern ceiling mesh across both gallery & manhole alcove (exact circular hole at (0,0))
            EnsureCustomMesh("ElPaso_UnifiedCeiling", shaft.transform, cavern.ElPasoCeilingMesh,
                new Vector3(0f, ceilUnderY, 0f), Vector3.one,
                Quaternion.identity, cavern.ElPasoConcreteDarkMat);
            shaftKeep.Add("ElPaso_UnifiedCeiling");

            // Solid cap slab right beneath street lid (world Y = -0.06) so TryCeilingHit hits solidly without hanging down
            EnsureBox("Shaft_CeilingSlab", shaft.transform,
                new Vector3(0f, 2.42f, 0f),
                new Vector3(1.10f, 0.08f, 1.10f),
                Quaternion.identity, cavern.CastIronMat, true);
            shaftKeep.Add("Shaft_CeilingSlab");

            // Sculpted hollow recessed concrete manhole riser chimney flush into the circular ceiling opening
            EnsureCustomMesh("Shaft_ManholeRiser", shaft.transform, cavern.ElPasoManholeRiserMesh,
                new Vector3(0f, ceilUnderY - 0.01f, 0f), new Vector3(1.0f, 0.52f, 1.0f),
                Quaternion.identity, cavern.ElPasoConcreteDarkMat);
            shaftKeep.Add("Shaft_ManholeRiser");

            // Structural concrete ceiling ribs across the gallery (flush below ceiling, inset 2 mm from side walls)
            float[] ribZ = { -5.70f, -4.35f, -2.25f, -1.32f };
            for (int i = 0; i < ribZ.Length; i++)
            {
                string rName = $"ElPaso_CeilRib_{i:00}";
                EnsureBox(rName, shaft.transform, new Vector3(0f, ceilUnderY - 0.07f, ribZ[i]),
                    new Vector3(5.196f, 0.14f, 0.20f), Quaternion.identity, cavern.ElPasoConcreteDarkMat, false);
                shaftKeep.Add(rName);
            }

            // --- F. Central East-West Storm-Drain Water Trough & Galvanized Steel Walk Grate ---
            const float channelZ = -3.30f; // world Z = 568.55
            EnsureBox("ElPaso_ChannelCurb_S", shaft.transform,
                new Vector3(0f, 0.032f, channelZ - 0.64f), new Vector3(5.196f, 0.064f, 0.14f),
                Quaternion.identity, cavern.ElPasoConcreteDarkMat, false);
            shaftKeep.Add("ElPaso_ChannelCurb_S");
            EnsureBox("ElPaso_ChannelCurb_N", shaft.transform,
                new Vector3(0f, 0.032f, channelZ + 0.64f), new Vector3(5.196f, 0.064f, 0.14f),
                Quaternion.identity, cavern.ElPasoConcreteDarkMat, false);
            shaftKeep.Add("ElPaso_ChannelCurb_N");

            EnsureBox("ElPaso_WaterSurface", shaft.transform,
                new Vector3(0f, 0.014f, channelZ), new Vector3(13.0f, 0.012f, 1.14f),
                Quaternion.identity, cavern.ElPasoWaterMat, false);
            shaftKeep.Add("ElPaso_WaterSurface");

            // Raised galvanized industrial steel walk grate bridging the water channel along X = 41.0
            EnsureBox("ElPaso_GrateRail_W", shaft.transform, new Vector3(-0.76f, 0.055f, channelZ), new Vector3(0.06f, 0.07f, 1.42f), Quaternion.identity, cavern.ElPasoGalvanizedMat, false);
            shaftKeep.Add("ElPaso_GrateRail_W");
            EnsureBox("ElPaso_GrateRail_E", shaft.transform, new Vector3(0.76f, 0.055f, channelZ), new Vector3(0.06f, 0.07f, 1.42f), Quaternion.identity, cavern.ElPasoGalvanizedMat, false);
            shaftKeep.Add("ElPaso_GrateRail_E");
            for (int g = 0; g < 11; g++)
            {
                float gz = channelZ - 0.60f + g * 0.12f;
                string gName = $"ElPaso_GrateBar_{g:00}";
                EnsureBox(gName, shaft.transform, new Vector3(0f, 0.065f, gz), new Vector3(1.48f, 0.022f, 0.045f), Quaternion.identity, cavern.ElPasoGalvanizedMat, false);
                shaftKeep.Add(gName);
            }

            // --- G. Municipal Wall Stencil Plaque (Z=180 cancels Unity Cube -Z UV inversion), Utility Pipes & Caged Vapor Lamp ---
            EnsureBox("ElPaso_JunctionSign", shaft.transform,
                new Vector3(-0.82f, 1.46f, 0.83f), new Vector3(0.84f, 0.34f, 0.024f),
                Quaternion.Euler(0f, 0f, 180f), cavern.ElPasoStencilSignMat, false);
            shaftKeep.Add("ElPaso_JunctionSign");

            // Overhead galvanized municipal drainage main suspended along the central gallery ceiling directly
            // above the East-West storm-drain channel (Y = 2.02, z = -3.30 — >2.4 m clear of the one-way exit door swing!)
            EnsureCylinder("ElPaso_UtilityPipe_S", shaft.transform,
                new Vector3(0f, 2.02f, channelZ), new Vector3(0.13f, 2.65f, 0.13f),
                Quaternion.Euler(0f, 0f, 90f), cavern.ElPasoGalvanizedMat, false);
            shaftKeep.Add("ElPaso_UtilityPipe_S");
            float[] hangerX = { -1.85f, 0f, 1.85f };
            for (int h = 0; h < hangerX.Length; h++)
            {
                string hName = $"ElPaso_PipeHanger_{h:00}";
                EnsureBox(hName, shaft.transform, new Vector3(hangerX[h], 2.09f, channelZ),
                    new Vector3(0.05f, 0.19f, 0.16f), Quaternion.identity, cavern.DarkMetalMat, false);
                shaftKeep.Add(hName);
            }
            EnsureCylinder("ElPaso_ConduitPipe_N", shaft.transform,
                new Vector3(0f, 2.08f, -1.26f), new Vector3(0.055f, 2.55f, 0.055f),
                Quaternion.Euler(0f, 0f, 90f), cavern.DarkMetalMat, false);
            shaftKeep.Add("ElPaso_ConduitPipe_N");

            // Caged municipal vapor lamp mounted on the ceiling (wired as independent light in the 8-light URP pool!)
            GameObject cageLamp = EnsureChild(shaft.transform, "ElPaso_CageLamp");
            cageLamp.transform.localPosition = new Vector3(0f, ceilUnderY - 0.04f, -2.05f);
            cageLamp.transform.localRotation = Quaternion.identity;
            shaftKeep.Add("ElPaso_CageLamp");
            EnsureCylinder("LampBase", cageLamp.transform, new Vector3(0f, 0f, 0f), new Vector3(0.24f, 0.03f, 0.24f), Quaternion.identity, cavern.DarkMetalMat, false);
            GameObject lampGlass = EnsureSphere("LampGlass", cageLamp.transform, new Vector3(0f, -0.09f, 0f), new Vector3(0.16f, 0.18f, 0.16f), cavern.ElPasoCageLampMat, false);
            EnsureCylinder("CageRing", cageLamp.transform, new Vector3(0f, -0.10f, 0f), new Vector3(0.21f, 0.015f, 0.21f), Quaternion.identity, cavern.ElPasoGalvanizedMat, false);

            // --- H. West & East Stubbed Future-Expansion Collector Tunnels with Locked Heavy Steel Grates ---
            BuildElPasoCollectorStub(shaft.transform, "ElPaso_WestCollector", -1, channelZ, ceilUnderY, cavern, shaftKeep);
            BuildElPasoCollectorStub(shaft.transform, "ElPaso_EastCollector", +1, channelZ, ceilUnderY, cavern, shaftKeep);

            // --- I. Galvanized Steel Ladder bolted up the North wall directly into the concrete manhole riser ---
            GameObject ladder = EnsureChild(shaft.transform, "Shaft_Ladder");
            ladder.transform.localPosition = new Vector3(0f, 0f, 0.42f);
            ladder.transform.localRotation = Quaternion.identity;
            shaftKeep.Add("Shaft_Ladder");

            EnsureCylinder("Ladder_Rail_L", ladder.transform, new Vector3(-0.22f, 1.24f, 0f), new Vector3(0.036f, 1.22f, 0.036f), Quaternion.identity, cavern.ElPasoGalvanizedMat, false);
            EnsureCylinder("Ladder_Rail_R", ladder.transform, new Vector3(0.22f, 1.24f, 0f), new Vector3(0.036f, 1.22f, 0.036f), Quaternion.identity, cavern.ElPasoGalvanizedMat, false);
            for (int r = 0; r < 9; r++)
            {
                float rungY = 0.24f + r * 0.27f;
                EnsureCylinder($"Ladder_Rung_{r:00}", ladder.transform,
                    new Vector3(0f, rungY, 0f),
                    new Vector3(0.030f, 0.22f, 0.030f),
                    Quaternion.Euler(0f, 0f, 90f), cavern.ElPasoGalvanizedMat, false);
            }

            PruneUnvisitedChildren(shaft.transform, shaftKeep);

            // Wire El Paso's independent municipal cage lamp into SewerTunnelGeneratorController's proximity light pool
            // so it illuminates the storm-drain vault in crisp cool municipal light while staying strictly <= 8 PointLights!
            SewerTunnelGeneratorController genCtrl = geo.GetComponentInChildren<SewerTunnelGeneratorController>(true);
            if (genCtrl != null && lampGlass != null)
            {
                genCtrl.bulbSockets.RemoveAll(s => s.isIndependentMunicipalLight);
                genCtrl.bulbSockets.Add(new TunnelBulbSocket
                {
                    anchor = lampGlass.transform,
                    glassRenderer = lampGlass.GetComponent<MeshRenderer>(),
                    isBurnedOut = false,
                    hasSubtleFlicker = false,
                    baseIntensity = 9.2f,
                    lightRange = 13.5f,
                    lightColor = new Color(0.76f, 0.96f, 0.86f),
                    isIndependentMunicipalLight = true
                });
                EditorUtility.SetDirty(genCtrl);
            }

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
            manhole.labelEs = "Alcantarilla — E 6th Ave, El Paso (MH-604)";
            manhole.labelEn = "Manhole — E 6th Ave, El Paso (MH-604)";
            manhole.lidPivot = lidPivot.transform;
            manhole.surfaceExitPosition = new Vector3(ExitManholeX, ElPasoSurfaceY + 0.05f, ExitManholeZ + 1.45f);
            manhole.surfaceExitYaw = 0f;
            // Climbing back down from E 6th Ave lands cleanly at the base of the ladder inside the El Paso storm-drain bay
            manhole.undergroundLandingPosition = new Vector3(ExitManholeX, ExitShaftFloorY, ExitManholeZ - 0.65f);
            manhole.undergroundLandingYaw = 180f;
            manhole.interactionRadius = 2.65f;
            manhole.triggerBackroomsNoClipTwist = false;
            EditorUtility.SetDirty(manhole);

            PruneUnvisitedChildren(manholeGo.transform, mhKeep);

            // 3. Minimal Grounded E 6th Ave (El Paso, TX) Street Environment at Y = 0.00.
            BuildElPasoStreetEnvironment(geo, cavern);
        }

        private static void BuildElPasoOneWayDoor(Transform shaft, float doorLocalZ,
            SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern, HashSet<string> shaftKeep)
        {
            GameObject doorRoot = EnsureChild(shaft, "ElPaso_OneWayExitDoor");
            doorRoot.transform.localPosition = new Vector3(0f, 0f, doorLocalZ);
            doorRoot.transform.localRotation = Quaternion.identity;
            shaftKeep.Add("ElPaso_OneWayExitDoor");

            var keep = new HashSet<string>(StringComparer.Ordinal);

            // Heavy recessed industrial steel bulkhead door frame around 1.04 x 1.94 m breach opening
            EnsureBox("Frame_L", doorRoot.transform, new Vector3(-0.54f, 0.97f, 0f), new Vector3(0.08f, 1.96f, 0.30f), Quaternion.identity, cavern.IndustrialSteelDoorMat, false);
            keep.Add("Frame_L");
            EnsureBox("Frame_R", doorRoot.transform, new Vector3(0.54f, 0.97f, 0f), new Vector3(0.08f, 1.96f, 0.30f), Quaternion.identity, cavern.IndustrialSteelDoorMat, false);
            keep.Add("Frame_R");
            EnsureBox("Frame_Top", doorRoot.transform, new Vector3(0f, 1.95f, 0f), new Vector3(1.16f, 0.08f, 0.30f), Quaternion.identity, cavern.IndustrialSteelDoorMat, false);
            keep.Add("Frame_Top");
            // Raised solid steel threshold plate bridging tunnel dirt floor cleanly with zero floor sliver clipping
            EnsureBox("Frame_Sill", doorRoot.transform, new Vector3(0f, 0.024f, -0.02f), new Vector3(1.16f, 0.048f, 0.36f), Quaternion.identity, cavern.DarkMetalMat, false);
            keep.Add("Frame_Sill");
            EnsureBox("Frame_SillRamp", doorRoot.transform, new Vector3(0f, 0.012f, -0.22f), new Vector3(1.16f, 0.028f, 0.14f), Quaternion.Euler(10f, 0f, 0f), cavern.DarkMetalMat, false);
            keep.Add("Frame_SillRamp");

            // Wide bolted steel bulkhead collar flanges sealing the tunnel (-Z) face between the door frame
            // and the timber shoring posts so ZERO pale concrete slivers or dark corner gaps ever show.
            // Vertical flanges terminate cleanly at y = 1.93 beneath Frame_FlangeTop (zero coplanar corner overlap).
            EnsureBox("Frame_FlangeL", doorRoot.transform, new Vector3(-0.70f, 0.965f, -0.135f), new Vector3(0.32f, 1.93f, 0.04f), Quaternion.identity, cavern.IndustrialSteelDoorMat, false);
            keep.Add("Frame_FlangeL");
            EnsureBox("Frame_FlangeR", doorRoot.transform, new Vector3( 0.70f, 0.965f, -0.135f), new Vector3(0.32f, 1.93f, 0.04f), Quaternion.identity, cavern.IndustrialSteelDoorMat, false);
            keep.Add("Frame_FlangeR");
            EnsureBox("Frame_FlangeTop", doorRoot.transform, new Vector3(0f, 2.04f, -0.135f), new Vector3(1.72f, 0.22f, 0.04f), Quaternion.identity, cavern.IndustrialSteelDoorMat, false);
            keep.Add("Frame_FlangeTop");

            // Hinged door leaf swinging North (+Z) into El Paso storm drain by -98 deg
            GameObject pivot = EnsureChild(doorRoot.transform, "DoorPivot");
            pivot.transform.localPosition = new Vector3(-0.50f, 0f, 0.10f);
            pivot.transform.localRotation = Quaternion.identity;
            keep.Add("DoorPivot");

            var leafKeep = new HashSet<string>(StringComparer.Ordinal);
            GameObject leaf = EnsureBox("DoorLeaf", pivot.transform,
                new Vector3(0.50f, 0.96f, 0f), new Vector3(1.00f, 1.90f, 0.07f),
                Quaternion.identity, cavern.IndustrialSteelDoorMat, true);
            leafKeep.Add("DoorLeaf");
            BoxCollider blockCol = leaf.GetComponent<BoxCollider>();
            if (blockCol == null) blockCol = leaf.AddComponent<BoxCollider>();
            blockCol.enabled = true;

            // TUNNEL SIDE (-Z): Heavy industrial security door architecture — stamped panel ribs, riveted
            // bottom kickplate, barrel hinges, overhead hydraulic closer, dark gunmetal panic push-bar & framed sign.
            // Horizontal ribs & kickplate fit cleanly between Leaf_EdgeStileL/R inner faces (0.088..0.912) for zero Z-fighting.
            EnsureBox("Leaf_Kickplate", pivot.transform, new Vector3(0.50f, 0.19f, -0.039f), new Vector3(0.822f, 0.30f, 0.010f), Quaternion.identity, cavern.RustIronMat, false);
            leafKeep.Add("Leaf_Kickplate");
            EnsureBox("Leaf_RibTop", pivot.transform, new Vector3(0.50f, 1.76f, -0.039f), new Vector3(0.822f, 0.045f, 0.012f), Quaternion.identity, cavern.DarkMetalMat, false);
            leafKeep.Add("Leaf_RibTop");
            EnsureBox("Leaf_RibMid", pivot.transform, new Vector3(0.50f, 1.15f, -0.039f), new Vector3(0.822f, 0.038f, 0.010f), Quaternion.identity, cavern.DarkMetalMat, false);
            leafKeep.Add("Leaf_RibMid");
            EnsureBox("Leaf_RibBot", pivot.transform, new Vector3(0.50f, 0.42f, -0.039f), new Vector3(0.822f, 0.038f, 0.010f), Quaternion.identity, cavern.DarkMetalMat, false);
            leafKeep.Add("Leaf_RibBot");
            EnsureBox("Leaf_EdgeStileL", pivot.transform, new Vector3(0.055f, 0.96f, -0.040f), new Vector3(0.065f, 1.82f, 0.012f), Quaternion.identity, cavern.DarkMetalMat, false);
            leafKeep.Add("Leaf_EdgeStileL");
            EnsureBox("Leaf_EdgeStileR", pivot.transform, new Vector3(0.945f, 0.96f, -0.040f), new Vector3(0.065f, 1.82f, 0.012f), Quaternion.identity, cavern.DarkMetalMat, false);
            leafKeep.Add("Leaf_EdgeStileR");

            // Heavy welded barrel hinges on left edge + upper hydraulic closer arm
            EnsureCylinder("Leaf_HingeTop", pivot.transform, new Vector3(0.018f, 1.56f, -0.048f), new Vector3(0.036f, 0.075f, 0.036f), Quaternion.identity, cavern.RustIronMat, false);
            leafKeep.Add("Leaf_HingeTop");
            EnsureCylinder("Leaf_HingeBot", pivot.transform, new Vector3(0.018f, 0.36f, -0.048f), new Vector3(0.036f, 0.075f, 0.036f), Quaternion.identity, cavern.RustIronMat, false);
            leafKeep.Add("Leaf_HingeBot");
            EnsureBox("Leaf_CloserBody", pivot.transform, new Vector3(0.24f, 1.82f, -0.058f), new Vector3(0.24f, 0.062f, 0.052f), Quaternion.identity, cavern.DarkMetalMat, false);
            leafKeep.Add("Leaf_CloserBody");
            EnsureBox("Leaf_CloserArm", pivot.transform, new Vector3(0.41f, 1.86f, -0.078f), new Vector3(0.26f, 0.022f, 0.022f), Quaternion.Euler(0f, 18f, 14f), cavern.ToolSteelMat, false);
            leafKeep.Add("Leaf_CloserArm");

            // Industrial panic push-bar mechanism (dark gunmetal housing + brushed oxidized steel bar + rubber pad)
            EnsureBox("PushBar_Chassis", pivot.transform, new Vector3(0.50f, 0.96f, -0.046f), new Vector3(0.84f, 0.088f, 0.022f), Quaternion.identity, cavern.DarkMetalMat, false);
            leafKeep.Add("PushBar_Chassis");
            EnsureBox("PushBar_MountL", pivot.transform, new Vector3(0.13f, 0.96f, -0.068f), new Vector3(0.075f, 0.125f, 0.064f), Quaternion.identity, cavern.DarkMetalMat, false);
            leafKeep.Add("PushBar_MountL");
            EnsureBox("PushBar_MountR", pivot.transform, new Vector3(0.87f, 0.96f, -0.068f), new Vector3(0.075f, 0.125f, 0.064f), Quaternion.identity, cavern.DarkMetalMat, false);
            leafKeep.Add("PushBar_MountR");
            EnsureBox("PushBar_LatchBox", pivot.transform, new Vector3(0.90f, 0.96f, -0.064f), new Vector3(0.115f, 0.155f, 0.062f), Quaternion.identity, cavern.RustIronMat, false);
            leafKeep.Add("PushBar_LatchBox");
            GameObject pushRail = EnsureBox("PushBar_Rail", pivot.transform,
                new Vector3(0.50f, 0.96f, -0.104f), new Vector3(0.74f, 0.062f, 0.036f),
                Quaternion.identity, cavern.ElPasoPushBarMat, false);
            leafKeep.Add("PushBar_Rail");
            EnsureBox("PushBar_GripPad", pivot.transform, new Vector3(0.50f, 0.96f, -0.124f), new Vector3(0.46f, 0.044f, 0.008f), Quaternion.identity, cavern.CableBlackMat, false);
            leafKeep.Add("PushBar_GripPad");

            // Beveled dark steel backing plate behind the riveted warning plaque
            EnsureBox("TunnelExitSign_Backing", pivot.transform,
                new Vector3(0.50f, 1.40f, -0.040f), new Vector3(0.68f, 0.275f, 0.012f),
                Quaternion.identity, cavern.DarkMetalMat, false);
            leafKeep.Add("TunnelExitSign_Backing");
            EnsureBox("TunnelExitSign", pivot.transform,
                new Vector3(0.50f, 1.40f, -0.048f), new Vector3(0.64f, 0.24f, 0.010f),
                Quaternion.Euler(0f, 0f, 180f), cavern.ElPasoOneWayDoorSignMat, false);
            leafKeep.Add("TunnelExitSign");

            // EL PASO SIDE (+Z): Seamless flush riveted utility maintenance panel — NO handle, NO hinges!
            EnsureBox("Panel_CamoFace", pivot.transform,
                new Vector3(0.50f, 0.96f, 0.038f), new Vector3(0.98f, 1.88f, 0.014f),
                Quaternion.identity, cavern.ElPasoConcreteDarkMat, false);
            leafKeep.Add("Panel_CamoFace");
            EnsureBox("Panel_CamoPlaque", pivot.transform,
                new Vector3(0.50f, 1.32f, 0.048f), new Vector3(0.66f, 0.24f, 0.012f),
                Quaternion.Euler(0f, 180f, 180f), cavern.ElPasoCamoPanelMat, false);
            leafKeep.Add("Panel_CamoPlaque");

            // Flush perimeter hex bolts disguising the door as a bolted storm-drain service hatch
            Vector2[] boltOffsets =
            {
                new Vector2(0.10f, 0.16f), new Vector2(0.90f, 0.16f),
                new Vector2(0.10f, 0.96f), new Vector2(0.90f, 0.96f),
                new Vector2(0.10f, 1.76f), new Vector2(0.90f, 1.76f),
            };
            for (int b = 0; b < boltOffsets.Length; b++)
            {
                string bName = $"CamoBolt_{b:00}";
                EnsureCylinder(bName, pivot.transform,
                    new Vector3(boltOffsets[b].x, boltOffsets[b].y, 0.048f),
                    new Vector3(0.030f, 0.010f, 0.030f),
                    Quaternion.Euler(90f, 0f, 0f), cavern.DarkMetalMat, false);
                leafKeep.Add(bName);
            }

            PruneUnvisitedChildren(pivot.transform, leafKeep);
            PruneUnvisitedChildren(doorRoot.transform, keep);

            var doorCtrl = doorRoot.GetComponent<SewerTunnelOneWayExitDoor>();
            if (doorCtrl == null) doorCtrl = doorRoot.AddComponent<SewerTunnelOneWayExitDoor>();
            doorCtrl.doorPivot = pivot.transform;
            doorCtrl.doorBlockingCollider = blockCol;
            doorCtrl.pushBarRail = pushRail.transform;
            doorCtrl.openAngleY = -98f;
            doorCtrl.interactionRadius = 2.45f;
            EditorUtility.SetDirty(doorCtrl);
        }

        // Future-expansion stubbed municipal storm-drain collector tunnel (West or East off El Paso junction)
        // sealed with a locked vertical-bar steel security grate & maintenance barricade plaque.
        private static void BuildElPasoCollectorStub(Transform shaft, string name, int dirSign,
            float channelZ, float ceilUnderY, SewerTunnelCavernMeshGenerator.CavernAssetBundle cavern,
            HashSet<string> shaftKeep)
        {
            GameObject stub = EnsureChild(shaft, name);
            stub.transform.localPosition = new Vector3(dirSign * 2.60f, 0f, channelZ);
            stub.transform.localRotation = Quaternion.identity;
            shaftKeep.Add(name);

            var keep = new HashSet<string>(StringComparer.Ordinal);
            const float stubLen = 4.00f;
            const float stubHalfW = 1.10f; // 2.20 m wide collector
            // Start stub shell strictly at x = +/-2.85 (local +/-0.25) — exact outer edge of Shaft_Floor
            // and ElPaso_GalleryCeiling — eliminating ALL coplanar floor/ceiling/wall Z-fighting under the grates!
            const float stubStartLocal = 0.25f;
            float stubMidX = dirSign * (stubStartLocal + stubLen * 0.5f); // +/-2.25 -> spans +/-0.25 .. +/-4.25
            float stubH = ceilUnderY;

            // Sealed concrete tunnel shell (floor, ceiling, north/south walls, dark far backstop wall)
            EnsureBox("Stub_Floor", stub.transform, new Vector3(stubMidX, -FloorThickness * 0.5f, 0f), new Vector3(stubLen, FloorThickness, stubHalfW * 2f + 0.40f), Quaternion.identity, cavern.ElPasoConcreteDarkMat, true);
            keep.Add("Stub_Floor");
            EnsureBox("Stub_Ceiling", stub.transform, new Vector3(stubMidX, stubH + 0.13f, 0f), new Vector3(stubLen, 0.26f, stubHalfW * 2f + 0.40f), Quaternion.identity, cavern.ElPasoConcreteDarkMat, true);
            keep.Add("Stub_Ceiling");
            EnsureBox("Stub_Wall_N", stub.transform, new Vector3(stubMidX, stubH * 0.5f, stubHalfW + 0.12f), new Vector3(stubLen, stubH + 0.30f, 0.24f), Quaternion.identity, cavern.ElPasoConcreteMat, true);
            keep.Add("Stub_Wall_N");
            EnsureBox("Stub_Wall_S", stub.transform, new Vector3(stubMidX, stubH * 0.5f, -(stubHalfW + 0.12f)), new Vector3(stubLen, stubH + 0.30f, 0.24f), Quaternion.identity, cavern.ElPasoConcreteMat, true);
            keep.Add("Stub_Wall_S");
            EnsureBox("Stub_BackBulkhead", stub.transform, new Vector3(dirSign * (stubStartLocal + stubLen + 0.10f), stubH * 0.5f, 0f), new Vector3(0.24f, stubH + 0.30f, stubHalfW * 2f + 0.40f), Quaternion.identity, cavern.DarkEarthBackingMat, true);
            keep.Add("Stub_BackBulkhead");

            // Heavy locked vertical-bar steel security grate at 0.85 m into the collector stub
            float grateX = dirSign * 0.85f;
            EnsureBox("Grate_Collider", stub.transform, new Vector3(grateX, stubH * 0.5f, 0f), new Vector3(0.14f, stubH, stubHalfW * 2f), Quaternion.identity, cavern.DarkMetalMat, true);
            GameObject colObj = stub.transform.Find("Grate_Collider")?.gameObject;
            if (colObj != null)
            {
                var colMr = colObj.GetComponent<MeshRenderer>();
                if (colMr != null) colMr.enabled = false; // invisible physics barrier; visible steel bars below
            }
            keep.Add("Grate_Collider");

            // Horizontal steel crossbars
            float[] crossY = { 0.12f, 1.05f, stubH - 0.12f };
            for (int c = 0; c < crossY.Length; c++)
            {
                string cName = $"Grate_Cross_{c:00}";
                EnsureBox(cName, stub.transform, new Vector3(grateX, crossY[c], 0f), new Vector3(0.07f, 0.07f, stubHalfW * 2f), Quaternion.identity, cavern.DarkMetalMat, false);
                keep.Add(cName);
            }
            // Vertical steel prison-grade drainage bars
            const int barCount = 11;
            for (int b = 0; b < barCount; b++)
            {
                float bz = Mathf.Lerp(-stubHalfW + 0.10f, stubHalfW - 0.10f, b / (float)(barCount - 1));
                string bName = $"Grate_Bar_{b:00}";
                EnsureCylinder(bName, stub.transform, new Vector3(grateX, stubH * 0.5f, bz), new Vector3(0.036f, stubH * 0.5f, 0.036f), Quaternion.identity, cavern.RustIronMat, false);
                keep.Add(bName);
            }

            // Heavy chain padlock + municipal red/yellow barricade warning plaque (Z=180 cancels Cube -Z UV inversion)
            EnsureBox("Grate_Padlock", stub.transform, new Vector3(grateX - dirSign * 0.04f, 1.02f, 0.08f), new Vector3(0.06f, 0.10f, 0.07f), Quaternion.identity, cavern.ToolSteelMat, false);
            keep.Add("Grate_Padlock");
            EnsureBox("Grate_WarningPlaque", stub.transform,
                new Vector3(grateX - dirSign * 0.05f, 1.44f, 0f), new Vector3(0.76f, 0.30f, 0.02f),
                Quaternion.Euler(0f, dirSign < 0 ? -90f : 90f, 180f), cavern.ElPasoBarricadeSignMat, false);
            keep.Add("Grate_WarningPlaque");

            PruneUnvisitedChildren(stub.transform, keep);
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
