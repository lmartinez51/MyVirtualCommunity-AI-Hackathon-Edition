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
        private const float EntranceFloorY = -3.20f;   // floor at Gardenias (Z = 28)
        private const float DeepFloorY = -7.85f;       // deep flat floor
        private const float ExitFloorY = 0.00f;        // El Paso exit floor
        private const float RampDownEndZ = 53.00f;     // end of entrance ramp
        private const float UnderpassEndZ = 66.00f;    // end of underpass section
        private const float DeepEndZ = 450.00f;        // end of deep flat section
        private const float AscentEndZ = 571.00f;      // exit Z
        private const float UnderpassSlabY = -5.35f;   // Av. Abasolo slab (crown must stay below)
        private const float EastLegLength = 17.00f;    // X 24 -> 41
        private const float NorthRampLength = 25.00f;  // Z 28 -> 53
        private const float NorthDeepLength = 397.00f; // Z 53 -> 450
        private const float NorthAscentLength = 121.00f; // Z 450 -> 571

        // --- Section (hand-dug, irregular) ---
        private const float NominalWidth = 1.40f;
        private const float WidthJitter = 0.20f;       // free width 1.2-1.6 m
        private const float NominalHeight = 2.00f;
        private const float HeightJitter = 0.20f;      // free height 1.8-2.2 m
        private const float AxisJitter = 0.05f;        // lateral deviation +/-5 cm
        private const float YawJitterDeg = 1.5f;
        private const float FloorYJitter = 0.01f;      // +/-1 cm (also breaks coplanar floor tops)
        private const float MinAdjacentWidthDiff = 0.02f; // adjacent segments never coplanar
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

        // --- Materials (created by code, no large textures; scene stays light) ---
        private const string DirtMatPath = "Assets/Settings/SewerTunnel_Dirt.mat";
        private const string DirtDarkMatPath = "Assets/Settings/SewerTunnel_DirtDark.mat";
        private const string TimberMatPath = "Assets/Settings/SewerTunnel_Timber.mat";

        // --- Seeds (fixed, deterministic: same tunnel on every migrate) ---
        private const int EastLegSeed = 1101;
        private const int NorthRampSeed = 2202;
        private const int NorthDeepSeed = 3303;
        private const int NorthAscentSeed = 4404;
        private const int ShoringSeed = 5505;
        private const int PropSeed = 6606;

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

            // Materials (created by code, deterministic values).
            Material dirtMat = CreateOrGetColorMat(DirtMatPath, new Color(0.25f, 0.19f, 0.13f), 0.05f, 0f);
            Material dirtDarkMat = CreateOrGetColorMat(DirtDarkMatPath, new Color(0.18f, 0.13f, 0.09f), 0.05f, 0f);
            Material timberMat = CreateOrGetColorMat(TimberMatPath, new Color(0.32f, 0.26f, 0.19f), 0.35f, 0f);

            BuildTunnelGeometry(root.transform, dirtMat, dirtDarkMat, timberMat);
        }

        // Floor Y along the north leg for a given Z (piecewise linear profile).
        private static float FloorYAt(float z)
        {
            if (z <= GardeniasZ) return EntranceFloorY;
            if (z <= RampDownEndZ)
                return Mathf.Lerp(EntranceFloorY, DeepFloorY, (z - GardeniasZ) / (RampDownEndZ - GardeniasZ));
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

        private static Material CreateOrGetColorMat(string path, Color color, float smoothness, float metallic)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                string dir = System.IO.Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildTunnelGeometry(Transform root, Material dirtMat, Material dirtDarkMat, Material timberMat)
        {
            GameObject geo = EnsureChild(root, "Tunnel_Geometry");
            GameObject eastLeg = EnsureChild(geo.transform, "Tunnel_EastLeg");
            GameObject northLeg = EnsureChild(geo.transform, "Tunnel_NorthLeg");

            // East leg: X 24 -> 41, Z = 28, floor -3.20 (level).
            BuildStraightRun(eastLeg.transform, "Seg_E_", EastLegSeed,
                new Vector3(GardeniasEastX, EntranceFloorY, GardeniasZ), Vector3.right,
                EastLegLength, EntranceFloorY, EntranceFloorY, dirtMat);

            // North leg in three constant-slope sub-runs so no segment straddles a kink.
            // Ramp down: Z 28 -> 53, floor -3.20 -> -7.85.
            BuildStraightRun(northLeg.transform, "Seg_NA_", NorthRampSeed,
                new Vector3(TunnelAxisX, EntranceFloorY, GardeniasZ), Vector3.forward,
                NorthRampLength, EntranceFloorY, DeepFloorY, dirtMat);
            // Deep flat: Z 53 -> 450, floor -7.85.
            BuildStraightRun(northLeg.transform, "Seg_NB_", NorthDeepSeed,
                new Vector3(TunnelAxisX, DeepFloorY, RampDownEndZ), Vector3.forward,
                NorthDeepLength, DeepFloorY, DeepFloorY, dirtMat);
            // Ascent: Z 450 -> 571, floor -7.85 -> 0.00.
            BuildStraightRun(northLeg.transform, "Seg_NC_", NorthAscentSeed,
                new Vector3(TunnelAxisX, DeepFloorY, DeepEndZ), Vector3.forward,
                NorthAscentLength, DeepFloorY, ExitFloorY, dirtMat);

            BuildShoring(geo.transform, timberMat);
            BuildRampStepsAndHandrail(geo.transform, timberMat);
            BuildProps(geo.transform, dirtMat, dirtDarkMat, timberMat);
            BuildNorthEndBulkhead(geo.transform, dirtMat);
            BuildReturnTrigger(geo.transform);
        }

        // One straight run of irregular hand-dug segments. The run direction is a
        // horizontal unit vector (+X east leg, +Z north leg); the floor slopes linearly
        // from startFloorY to endFloorY. Segment lengths vary 4-6 m (seeded, then
        // normalised so they sum exactly to the run length); width, height, axis and
        // yaw vary per segment (seeded). Adjacent widths are forced to differ by at
        // least MinAdjacentWidthDiff so no two neighbouring faces are coplanar.
        private static void BuildStraightRun(Transform legParent, string prefix, int seed,
            Vector3 start, Vector3 dir, float runLength, float startFloorY, float endFloorY,
            Material dirtMat)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(runLength / 5.0f));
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
                    w = (w + MinAdjacentWidthDiff + 0.01f <= NominalWidth + WidthJitter)
                        ? w + MinAdjacentWidthDiff + 0.01f
                        : w - MinAdjacentWidthDiff - 0.01f;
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
                EnsureSegment(legParent, $"{prefix}{i:000}", pos, rot,
                    widths[i], heights[i], segLen, floorYJitters[i], dirtMat);
                s += segLen;
            }
        }

        // One irregular segment: a rotated parent (pitch + yaw jitter) with four
        // axis-aligned dirt boxes in local space. Local origin is at floor level,
        // local +Z runs along the tunnel. Walls run from below the floor to above
        // the ceiling so the section is sealed even where the floor slopes.
        private static void EnsureSegment(Transform legParent, string name, Vector3 worldPos,
            Quaternion worldRot, float width, float height, float length, float floorYJitter,
            Material dirtMat)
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
                Quaternion.identity, dirtMat, true);
            // Walls: from below the floor to above the ceiling.
            float wallH = height + FloorThickness + CeilingThickness;
            float wallCenterY = height * 0.5f + (CeilingThickness - FloorThickness) * 0.5f;
            EnsureBox("Wall_West", segGo.transform,
                new Vector3(-(halfW + WallThickness * 0.5f), wallCenterY, 0f),
                new Vector3(WallThickness, wallH, boxLen),
                Quaternion.identity, dirtMat, true);
            EnsureBox("Wall_East", segGo.transform,
                new Vector3(halfW + WallThickness * 0.5f, wallCenterY, 0f),
                new Vector3(WallThickness, wallH, boxLen),
                Quaternion.identity, dirtMat, true);
            // Ceiling: flat-irregular slab, bottom at local Y = height.
            EnsureBox("Ceiling", segGo.transform,
                new Vector3(0f, height + CeilingThickness * 0.5f, 0f),
                new Vector3(width + 2f * WallThickness, CeilingThickness, boxLen),
                Quaternion.identity, dirtMat, true);
        }

        // Centerline point for an arc length s along the whole route (s = 0 at X = 24,
        // Z = 28; s = 17 at the corner X = 41, Z = 28; s = 560 at the exit X = 41, Z = 571).
        private static void CenterlinePoint(float s, out Vector3 pos, out Vector3 dir, out float slope)
        {
            if (s <= EastLegLength)
            {
                pos = new Vector3(GardeniasEastX + s, EntranceFloorY, GardeniasZ);
                dir = Vector3.right;
                slope = 0f;
            }
            else
            {
                float z = GardeniasZ + (s - EastLegLength);
                pos = new Vector3(TunnelAxisX, FloorYAt(z), z);
                dir = Vector3.forward;
                slope = (FloorYAt(z + 0.5f) - FloorYAt(z - 0.5f)) / 1.0f;
            }
        }

        // Timber shoring: two posts + one crossbeam every ~4 m (20% skipped, seeded),
        // plus an extra frame wherever a segment ceiling is low (< 1.90 m). Posts are
        // tall enough to always reach the ceiling; the beam sits just under the nominal
        // ceiling. No per-frame parent (posts/beam are axis-aligned, slope-independent).
        private static void BuildShoring(Transform geo, Material timberMat)
        {
            GameObject shorings = EnsureChild(geo, "Tunnel_Shorings");
            System.Random rng = new System.Random(ShoringSeed);
            int frameIndex = 0;
            for (float s = 2.0f; s <= 559.0f; s += ShoringSpacing)
            {
                // Irregular spacing: jitter the position and skip ~20% of frames.
                float sj = s + ((float)rng.NextDouble() * 2f - 1f) * 0.3f;
                if (rng.NextDouble() < ShoringSkipChance) continue;
                CenterlinePoint(sj, out Vector3 pos, out Vector3 dir, out float slope);
                string prefix = $"Shore_{frameIndex:000}_";
                BuildShoringFrame(shorings.transform, prefix, pos, dir, timberMat);
                frameIndex++;
            }

            // Extra frames where the ceiling is low: one at the middle of every
            // north-leg segment whose height is below LowCeilingHeight.
            Transform northLeg = geo.Find("Tunnel_NorthLeg");
            if (northLeg != null)
            {
                foreach (Transform seg in northLeg)
                {
                    Transform ceil = seg.Find("Ceiling");
                    if (ceil == null) continue;
                    float height = ceil.localPosition.y - CeilingThickness * 0.5f;
                    if (height >= LowCeilingHeight) continue;
                    Vector3 pos = seg.position;
                    Vector3 dir = seg.rotation * Vector3.forward;
                    dir.y = 0f;
                    dir.Normalize();
                    string prefix = $"ShoreLow_{frameIndex:000}_";
                    BuildShoringFrame(shorings.transform, prefix, pos, dir, timberMat);
                    frameIndex++;
                }
            }
        }

        private static void BuildShoringFrame(Transform parent, string prefix, Vector3 pos, Vector3 dir, Material timberMat)
        {
            // Posts at +/-0.55 m lateral (inside the narrowest 1.20 m width), 2.30 m
            // tall so they always reach the ceiling; beam across at 1.95 m.
            Vector3 lateralDir = Vector3.Cross(Vector3.up, dir);
            Vector3 beamDir = lateralDir; // beam spans the width
            float postH = 2.30f;
            float beamLen = 1.30f;
            EnsureBox(prefix + "PostW", parent,
                pos + lateralDir * -0.55f + Vector3.up * (postH * 0.5f),
                new Vector3(PostSize, postH, PostSize),
                Quaternion.identity, timberMat, true);
            EnsureBox(prefix + "PostE", parent,
                pos + lateralDir * 0.55f + Vector3.up * (postH * 0.5f),
                new Vector3(PostSize, postH, PostSize),
                Quaternion.identity, timberMat, true);
            // Beam: long axis along the width (lateral). Build it as an axis-aligned
            // box: for the north leg the width is along X, for the east leg along Z.
            Vector3 beamScale = Mathf.Abs(beamDir.x) > 0.5f
                ? new Vector3(beamLen, BeamSize, BeamSize)
                : new Vector3(BeamSize, BeamSize, beamLen);
            EnsureBox(prefix + "Beam", parent,
                pos + Vector3.up * 1.95f,
                beamScale,
                Quaternion.identity, timberMat, false);
        }

        // Entrance ramp (Z 28 -> 53, 18.6% down): wooden steps + a handrail on the
        // west side. The steps are horizontal timber treads on the sloping dirt floor;
        // the handrail is a single sloped timber rail on short posts.
        private static void BuildRampStepsAndHandrail(Transform geo, Material timberMat)
        {
            GameObject ramp = EnsureChild(geo, "Tunnel_RampSteps");
            float stepRise = 0.12f;
            int stepIndex = 0;
            for (float z = 29.0f; z <= 52.0f; z += 1.0f)
            {
                float floorY = FloorYAt(z);
                EnsureBox($"Step_{stepIndex:00}", ramp.transform,
                    new Vector3(TunnelAxisX, floorY + stepRise * 0.5f, z),
                    new Vector3(1.20f, stepRise, 0.40f),
                    Quaternion.identity, timberMat, true);
                stepIndex++;
            }

            // Handrail: sloped rail along the west side (X = 41 - 0.55), ~0.90 m above
            // the floor, following the ramp slope; 5 short support posts.
            // NOTE: the Euler X angle is the NEGATIVE of Atan(slope): Rx(theta) maps
            // local +Z to (0, -sin(theta), cos(theta)), so a ramp that descends toward
            // +Z needs a positive theta. (A negative angle would slope the rail up
            // toward the north, the wrong way.)
            float rampSlope = (DeepFloorY - EntranceFloorY) / (RampDownEndZ - GardeniasZ);
            float railLen = Mathf.Sqrt(NorthRampLength * NorthRampLength + (DeepFloorY - EntranceFloorY) * (DeepFloorY - EntranceFloorY));
            float railMidZ = (GardeniasZ + RampDownEndZ) * 0.5f;
            float railMidY = (EntranceFloorY + DeepFloorY) * 0.5f + 0.90f;
            Quaternion railRot = Quaternion.Euler(-Mathf.Atan(rampSlope) * Mathf.Rad2Deg, 0f, 0f);
            EnsureBox("Handrail_Rail", ramp.transform,
                new Vector3(TunnelAxisX - 0.55f, railMidY, railMidZ),
                new Vector3(0.08f, 0.08f, railLen),
                railRot, timberMat, false);
            for (int i = 0; i < 5; i++)
            {
                float z = GardeniasZ + 2.5f + i * 5.0f;
                float floorY = FloorYAt(z);
                EnsureBox($"Handrail_Post_{i}", ramp.transform,
                    new Vector3(TunnelAxisX - 0.55f, floorY + 0.45f, z),
                    new Vector3(0.08f, 0.90f, 0.08f),
                    Quaternion.identity, timberMat, false);
            }
        }

        // Excavation props: few, asymmetric, "menos es mas" (nothing repetitive or
        // symmetric). Built from plain boxes/cylinders, no brands or logos.
        // NOT included (Phase 2-4): metal door, key, generator, rest chamber, bulbs.
        private static void BuildProps(Transform geo, Material dirtMat, Material dirtDarkMat, Material timberMat)
        {
            GameObject props = EnsureChild(geo, "Tunnel_Props");

            // Shovels (handle + blade, leaning on a wall).
            BuildShovel(props.transform, "Prop_Shovel_E00", new Vector3(30.0f, EntranceFloorY, 28.55f), 18f, timberMat, dirtDarkMat);
            BuildShovel(props.transform, "Prop_Shovel_N00", new Vector3(40.62f, DeepFloorY, 150.0f), -14f, timberMat, dirtDarkMat);
            BuildShovel(props.transform, "Prop_Shovel_N01", new Vector3(41.32f, -1.36f, 550.0f), 12f, timberMat, dirtDarkMat);

            // Picks (handle + head).
            BuildPick(props.transform, "Prop_Pick_N00", new Vector3(40.70f, DeepFloorY, 152.0f), -20f, timberMat, dirtDarkMat);
            BuildPick(props.transform, "Prop_Pick_N01", new Vector3(41.25f, -4.61f, 500.0f), 16f, timberMat, dirtDarkMat);

            // Wheelbarrow (basin + wheel + handles + legs), deep section, west side.
            BuildWheelbarrow(props.transform, "Prop_Wheelbarrow_N00", new Vector3(40.70f, DeepFloorY, 200.0f), 8f, timberMat, dirtDarkMat);

            // Buckets (short cylinders).
            EnsureCylinder("Prop_Bucket_N00", props.transform, new Vector3(41.40f, DeepFloorY + 0.14f, 63.0f), new Vector3(0.28f, 0.28f, 0.28f), Quaternion.identity, dirtDarkMat, false);
            EnsureCylinder("Prop_Bucket_N01", props.transform, new Vector3(41.42f, DeepFloorY + 0.14f, 220.0f), new Vector3(0.28f, 0.28f, 0.28f), Quaternion.identity, dirtDarkMat, false);
            EnsureCylinder("Prop_Bucket_N02", props.transform, new Vector3(40.68f, DeepFloorY + 0.14f, 350.0f), new Vector3(0.28f, 0.28f, 0.28f), Quaternion.identity, dirtDarkMat, false);

            // Dirt sacks (squashed boxes, slightly rotated).
            BuildSack(props.transform, "Prop_Sack_E00", new Vector3(35.5f, EntranceFloorY + 0.09f, 27.62f), 24f, dirtDarkMat);
            BuildSack(props.transform, "Prop_Sack_N00", new Vector3(40.80f, DeepFloorY + 0.09f, 250.0f), -18f, dirtDarkMat);
            BuildSack(props.transform, "Prop_Sack_N01", new Vector3(40.95f, DeepFloorY + 0.27f, 250.3f), 40f, dirtDarkMat);
            BuildSack(props.transform, "Prop_Sack_N02", new Vector3(40.72f, DeepFloorY + 0.09f, 250.8f), 70f, dirtDarkMat);
            BuildSack(props.transform, "Prop_Sack_N03", new Vector3(40.85f, -3.31f + 0.09f, 520.0f), -30f, dirtDarkMat);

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

            // Rope/cable hanging from the ceiling (thin tilted cylinders). Tops are
            // set above the highest ceiling so the rope always reaches the ceiling.
            BuildRope(props.transform, "Prop_Rope_N00", new Vector3(41.0f, -5.25f, 50.0f), 6f, dirtDarkMat);
            BuildRope(props.transform, "Prop_Rope_N01", new Vector3(41.0f, DeepFloorY + 2.30f, 100.0f), -8f, dirtDarkMat);
            BuildRope(props.transform, "Prop_Rope_N02", new Vector3(41.0f, DeepFloorY + 2.30f, 300.0f), 5f, dirtDarkMat);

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
            // One post still standing (tilted), one fallen across the floor, beam down.
            EnsureBox("PostStanding", prop.transform,
                new Vector3(-0.55f, 1.05f, 0f),
                new Vector3(PostSize, 2.10f, PostSize),
                Quaternion.Euler(0f, 0f, 14f), timberMat, true);
            EnsureBox("PostFallen", prop.transform,
                new Vector3(0.10f, 0.08f, 0.20f),
                new Vector3(PostSize, 0.10f, 2.10f),
                Quaternion.Euler(0f, 28f, 0f), timberMat, false);
            EnsureBox("BeamDown", prop.transform,
                new Vector3(0.05f, 0.18f, 0f),
                new Vector3(1.20f, BeamSize, BeamSize),
                Quaternion.Euler(0f, 0f, -6f), timberMat, false);
        }

        // North end: clean dirt bulkhead at Z = 571. The El Paso manhole and the
        // E 6th Ave street above it are Phase 4; this bulkhead is a deliberate
        // placeholder so the tunnel does not open into the void.
        private static void BuildNorthEndBulkhead(Transform geo, Material dirtMat)
        {
            GameObject bulk = EnsureChild(geo, "Tunnel_NorthEnd_Bulkhead_Phase4Exit");
            bulk.transform.position = new Vector3(TunnelAxisX, ExitFloorY + 1.00f, AscentEndZ + 0.15f);
            bulk.transform.rotation = Quaternion.identity;
            EnsureBox("Bulkhead", bulk.transform,
                new Vector3(0f, 0f, 0f),
                new Vector3(2.20f, 2.50f, 0.30f),
                Quaternion.identity, dirtMat, true);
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
