using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Dedicated, deterministic, idempotent Editor builder for Implementation 07.15:
    /// Option B — Northwest Service Staircase inside Remanencia — Nivel 0 (Hotel de las Palomas).
    ///
    /// Constructs a physically traversable 20-riser, 2-flight unfinished poured-concrete
    /// switchback staircase inside the pre-reserved Northwest Landing envelope
    /// (X in [-16.00, -9.60], Z in [+28.80, +34.00], clear 6.16m x 4.96m), rising 3.60m from
    /// lower floor Y = -50.00m via intermediate landing Y = -48.20m to a sealed, unfinished
    /// upper landing shell at Y = -46.40m (ceiling soffit Y = -43.55m, 2.85m clear height).
    ///
    /// Preserves NorthWing_CeilingSlab_North (fileID preserved in-place, trimmed strictly east
    /// of X = -9.60m), adds zero Unity Light components (retains exact 18-light budget), adds
    /// zero runtime MonoBehaviours, and leaves Elevators, Rooms 107-110, Room 111-B, the
    /// Threshold of Trust, entry-only door, and BorderCorridorScene.unity 100% untouched.
    /// </summary>
    public static class NorthwestServiceStaircaseBuilder
    {
        public const string RootName = BackroomsLevel1Builder.NorthwestServiceStaircaseRootName;

        // Authorized Northwest reserve bounds (verified from BackroomsLevel1Scene.unity)
        public const float EnvelopeMinX = -16.00f;
        public const float EnvelopeMaxX = -9.60f;
        public const float EnvelopeMinZ = 28.80f;
        public const float EnvelopeMaxZ = 34.00f;

        public const float ClearMinX = -15.87f;   // Inner East face of NorthWing_OuterWall_West (X=-16.00, t=0.26)
        public const float ClearMaxX = -9.71f;    // Inner West face of Hotel_Room110_WestServiceWall (X=-9.60, t=0.22)
        public const float ClearMinZ = 28.91f;    // Inner North face of NorthWing_Housekeeping_LinenNorthWall (Z=28.80, t=0.22)
        public const float ClearMaxZ = 33.87f;    // Inner South face of NorthWing_OuterWall_North (Z=34.00, t=0.26)

        // Exact elevations & vertical geometry
        public const float LowerFloorY = BackroomsLevel1Builder.BaseY;           // -50.00f
        public const float TotalVerticalRise = 3.60f;
        public const float IntermediateLandingY = LowerFloorY + 1.80f;           // -48.20f
        public const float UpperLandingY = LowerFloorY + TotalVerticalRise;      // -46.40f
        public const float UpperClearHeight = BackroomsLevel1Builder.ClearHeight;// 2.85f
        public const float UpperCeilingSoffitY = UpperLandingY + UpperClearHeight; // -43.55f
        public const float UpperSlabThickness = 0.20f;
        public const float UpperRoofThickness = 0.20f;

        // Exact staircase flight metrics (20 risers, 2 flights x 10 risers / 9 treads)
        public const int FlightsCount = 2;
        public const int RisersPerFlight = 10;
        public const int TreadsPerFlight = 9;
        public const int TotalRisers = FlightsCount * RisersPerFlight;           // 20
        public const int TotalTreads = FlightsCount * TreadsPerFlight;           // 18
        public const float RiserHeight = 0.18f;
        public const float TreadDepth = 0.28f;
        public const float FlightHorizontalRun = TreadsPerFlight * TreadDepth;   // 2.52f
        public const float RampHorizontalSpan = RisersPerFlight * TreadDepth;    // 2.80f (tangent to all 10 step nosings)

        // Horizontal X partitions inside ClearMinX..ClearMaxX (6.16m total):
        //   Intermediate Landing: [-15.87, -14.22] = 1.65m deep (>= 1.45m)
        //   Stair Flights Run:    [-14.22, -11.70] = 2.52m run  (exact 9 x 0.28m)
        //   East Vestibule/Upper: [-11.70,  -9.71] = 1.99m deep (>= 1.45m)
        public const float MidLandingEastX = -14.22f;
        public const float FlightsEastX = -11.70f;
        public const float MidLandingDepth = MidLandingEastX - ClearMinX;        // 1.65f
        public const float UpperLandingDepth = ClearMaxX - FlightsEastX;         // 1.99f

        // Horizontal Z partitions inside ClearMinZ..ClearMaxZ (4.96m total):
        //   Flight 1 (Lower, climbing East -> West): Z in [32.015, 33.865] = 1.85m masonry (flush to North wall, zero 9cm gap)
        //   Center concrete parapet divider:         Z in [31.83,  32.01]  = 0.18m
        //   Flight 2 (Upper, climbing West -> East): Z in [30.055, 31.825] = 1.77m masonry
        //   South lower soffit clearance slot:       Z in [28.91,  30.05]  = 1.14m
        public const float Flight1MinZ = 32.015f;
        public const float Flight1MaxZ = 33.865f;
        public const float Flight2MinZ = 30.055f;
        public const float Flight2MaxZ = 31.825f;
        public const float FlightMasonryWidth = 1.76f;
        public const float Flight1MasonryWidth = Flight1MaxZ - Flight1MinZ;      // 1.85f
        public const float Flight2MasonryWidth = Flight2MaxZ - Flight2MinZ;      // 1.77f
        public const float HandrailInset = 0.085f;
        public const float FlightClearWidth = Flight2MasonryWidth - (2f * HandrailInset); // 1.60f (>= 1.45f)
        public const float CenterParapetZ = 31.92f;
        public const float CenterParapetThickness = 0.18f;
        public const float SouthParapetZ = 29.97f;
        public const float SouthParapetThickness = 0.16f;
        public const float ParapetHeight = 1.05f;
        public const float StairWaistThickness = 0.16f;

        public const string CenterSpineF1MeshPath = "Assets/Meshes/Remanencia/Staircase/M_Remanencia_NWStair_CenterSpineF1.asset";
        public const string CenterParapetF2MeshPath = "Assets/Meshes/Remanencia/Staircase/M_Remanencia_NWStair_ParapetF2_Center.asset";
        public const string SouthParapetF2MeshPath = "Assets/Meshes/Remanencia/Staircase/M_Remanencia_NWStair_ParapetF2_South.asset";
        public const string F2SoffitMeshPath = "Assets/Meshes/Remanencia/Staircase/M_Remanencia_NWStair_F2_Soffit.asset";

        // Trimmed NorthWing_CeilingSlab_North bounds (preserving fileID=582163591 east of X = -9.60)
        public const float TrimmedCeilingNorthCenterX = 3.35f;                   // X in [-9.60, +16.30]
        public const float TrimmedCeilingNorthWidthX = 25.90f;

        private struct StairMaterials
        {
            public Material WallConcrete;
            public Material FloorConcrete;
            public Material CeilingSoffit;
            public Material ColumnConcrete;
            public Material BaseboardConcrete;
            public Material IndustrialMetal;
            public Material UtilityWarmOn;
        }

        [MenuItem("My Virtual Community/Remanencia/Migrate 07.15 Northwest Service Staircase")]
        public static void MigrateNorthwestServiceStaircaseAndSave()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {BackroomsLevel1Builder.ScenePath}.");
            }

            MigrateNorthwestServiceStaircaseInOpenScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new InvalidOperationException($"Failed to save {BackroomsLevel1Builder.ScenePath} after 07.15 migration.");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[NorthwestServiceStaircaseBuilder] Implementation 07.15 Northwest Service Staircase migrated and saved cleanly.");
        }

        /// <summary>
        /// Strictly scene-specific, idempotent migration entry point for Implementation 07.15.
        /// Rejects any scene other than BackroomsLevel1Scene.unity.
        /// </summary>
        public static void MigrateNorthwestServiceStaircaseInOpenScene(Scene scene)
        {
            if (!scene.IsValid() || !string.Equals(scene.path, BackroomsLevel1Builder.ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"NorthwestServiceStaircaseBuilder only targets '{BackroomsLevel1Builder.ScenePath}', got '{scene.path}'.");
            }

            GameObject root = GameObject.Find("BackroomsLevel1_Root");
            if (root == null)
            {
                throw new InvalidOperationException("BackroomsLevel1_Root not found in BackroomsLevel1Scene.unity.");
            }

            Transform shell = root.transform.Find("Backrooms_Architecture");
            if (shell == null)
            {
                throw new InvalidOperationException("Backrooms_Architecture not found under BackroomsLevel1_Root.");
            }

            Transform m1Root = shell.Find(BackroomsLevel1Builder.NorthWingM1RootName);
            if (m1Root == null)
            {
                throw new InvalidOperationException($"Expected '{BackroomsLevel1Builder.NorthWingM1RootName}' before running 07.15 staircase migration.");
            }

            StairMaterials mats = LoadExistingHotelMaterials();

            // 1. Trim existing NorthWing_CeilingSlab_North in-place (preserving its GameObject/Transform/BoxCollider fileIDs)
            TrimNorthCeilingSlabInPlace(m1Root);

            // 1b. Remove retired ground-floor NorthWing_FutureAnchor_NorthFrameW/E/Top that intersected
            //     Flight 1 steps & wall handrail and caused corner Z-fighting on the North stairwell wall.
            Transform housekeeping = m1Root.Find("NorthWing_HousekeepingCore");
            if (housekeeping != null)
            {
                foreach (string staleName in new[]
                {
                    "NorthWing_FutureAnchor_NorthFrameW",
                    "NorthWing_FutureAnchor_NorthFrameE",
                    "NorthWing_FutureAnchor_NorthFrameTop"
                })
                {
                    Transform stale = housekeeping.Find(staleName);
                    if (stale != null) UnityEngine.Object.DestroyImmediate(stale.gameObject);
                }
            }

            // 2. Build/update dedicated Hotel_NorthwestServiceStaircase root cleanly and idempotently
            Transform stairRoot = EnsureSubgroup(shell, RootName);

            BuildCeilingOpeningFillAndTrim(EnsureSubgroup(stairRoot, "NWStair_CeilingOpening"), mats);
            BuildFlight1Lower(EnsureSubgroup(stairRoot, "NWStair_Flight1_Lower"), mats);
            BuildIntermediateLanding(EnsureSubgroup(stairRoot, "NWStair_IntermediateLanding"), mats);
            BuildFlight2Upper(EnsureSubgroup(stairRoot, "NWStair_Flight2_Upper"), mats);
            BuildGuardrailsAndHandrails(EnsureSubgroup(stairRoot, "NWStair_GuardrailsAndHandrails"), mats);
            BuildUpperLandingShell(EnsureSubgroup(stairRoot, "NWStair_UpperLandingShell"), mats);

            Physics.SyncTransforms();
        }

        public static bool VerifyStructurePresent(Transform architectureShell)
        {
            if (architectureShell == null) return false;
            Transform root = architectureShell.Find(RootName);
            if (root == null) return false;
            return root.Find("NWStair_CeilingOpening") != null &&
                   root.Find("NWStair_Flight1_Lower") != null &&
                   root.Find("NWStair_IntermediateLanding") != null &&
                   root.Find("NWStair_Flight2_Upper") != null &&
                   root.Find("NWStair_GuardrailsAndHandrails") != null &&
                   root.Find("NWStair_UpperLandingShell") != null;
        }

        private static StairMaterials LoadExistingHotelMaterials()
        {
            var mats = new StairMaterials
            {
                WallConcrete = LoadRequiredMat(BackroomsLevel1Builder.WallConcreteMatPath),
                FloorConcrete = LoadRequiredMat(BackroomsLevel1Builder.FloorConcreteMatPath),
                CeilingSoffit = LoadRequiredMat(BackroomsLevel1Builder.CeilingSoffitMatPath),
                ColumnConcrete = LoadRequiredMat(BackroomsLevel1Builder.ColumnConcreteMatPath),
                BaseboardConcrete = LoadRequiredMat(BackroomsLevel1Builder.BaseboardMatPath),
                IndustrialMetal = LoadRequiredMat(BackroomsLevel1Builder.IndustrialMetalMatPath),
                UtilityWarmOn = LoadRequiredMat(BackroomsLevel1Builder.UtilityWarmOnMatPath)
            };
            return mats;
        }

        private static Material LoadRequiredMat(string assetPath)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                throw new InvalidOperationException($"Required existing Remanencia material missing at '{assetPath}'.");
            }
            return mat;
        }

        private static void TrimNorthCeilingSlabInPlace(Transform m1Root)
        {
            Transform ceilingNorth = m1Root.Find("NorthWing_Connection_Lobby/NorthWing_CeilingSlab_North");
            if (ceilingNorth == null)
            {
                throw new InvalidOperationException("NorthWing_CeilingSlab_North not found under Hotel_NorthWing_M1.");
            }

            ceilingNorth.position = new Vector3(
                TrimmedCeilingNorthCenterX,
                BackroomsLevel1Builder.CeilingY + 0.102f,
                30.15f);
            ceilingNorth.rotation = Quaternion.identity;
            ceilingNorth.localScale = new Vector3(TrimmedCeilingNorthWidthX, 0.20f, 8.30f);
        }

        private static void BuildCeilingOpeningFillAndTrim(Transform group, StairMaterials mats)
        {
            float ceilCenterY = BackroomsLevel1Builder.CeilingY + 0.102f;

            // Flush concrete ceiling patch covering strictly Z in [+26.00, +28.91] across X in [-16.30, -9.60]
            // (seals Maintenance Corridor North end and Linen Room overhead without re-covering the NW stairwell).
            EnsureBox(group, "NWStair_CeilingFill_SouthCorridor",
                new Vector3(-12.95f, ceilCenterY, 27.455f), Quaternion.identity,
                new Vector3(6.70f, 0.20f, 2.91f), mats.CeilingSoffit, keepCollider: true);

            // Structural raw-concrete slab reveal curbs seated strictly proud of the inner stairwell walls
            // and strictly above CeilingY (-47.15) so they never Z-fight with PortalTransom or UpperShell walls.
            EnsureBox(group, "NWStair_CeilingEdge_South",
                new Vector3(-12.79f, BackroomsLevel1Builder.CeilingY + 0.102f, ClearMinZ + 0.020f), Quaternion.identity,
                new Vector3(6.152f, 0.20f, 0.036f), mats.ColumnConcrete, keepCollider: false);
            EnsureBox(group, "NWStair_CeilingEdge_East",
                new Vector3(ClearMaxX - 0.020f, BackroomsLevel1Builder.CeilingY + 0.102f, 31.409f), Quaternion.identity,
                new Vector3(0.036f, 0.20f, 4.914f), mats.ColumnConcrete, keepCollider: false);
        }

        private static void BuildFlight1Lower(Transform group, StairMaterials mats)
        {
            float f1CenterZ = (Flight1MinZ + Flight1MaxZ) * 0.5f; // 32.94f

            // Remove obsolete under-mass block & redundant sloped soffit slab (steps are solid to floor,
            // and the old sloped soffit intersected step side faces causing Z-fighting).
            foreach (string retired in new[] { "NWStair_F1_UnderMass", "NWStair_F1_SoffitSlab" })
            {
                Transform stale = group.Find(retired);
                if (stale != null)
                {
                    UnityEngine.Object.DestroyImmediate(stale.gameObject);
                }
            }

            // Visible individual poured-concrete steps 1..9 rising monolithically from LowerFloorY
            // Exact TreadDepth (0.28m) per step with zero X overlap -> zero side/riser Z-fighting!
            for (int i = 0; i < TreadsPerFlight; i++)
            {
                float stepTopY = LowerFloorY + (i + 1) * RiserHeight;
                float stepCenterX = FlightsEastX - (i + 0.5f) * TreadDepth;
                float stepH = stepTopY - LowerFloorY;

                EnsureBox(group, $"NWStair_F1_Step_{i + 1:00}",
                    new Vector3(stepCenterX, LowerFloorY + stepH * 0.5f, f1CenterZ), Quaternion.identity,
                    new Vector3(TreadDepth, stepH, Flight1MasonryWidth), mats.FloorConcrete, keepCollider: false);

                // Crisp anti-slip nosing strip sitting 4mm proud of tread top and 6mm proud of front riser (zero Z-fighting)
                float frontRiserX = FlightsEastX - i * TreadDepth;
                EnsureBox(group, $"NWStair_F1_Nosing_{i + 1:00}",
                    new Vector3(frontRiserX - 0.012f, stepTopY - 0.008f, f1CenterZ), Quaternion.identity,
                    new Vector3(0.036f, 0.024f, Flight1MasonryWidth - 0.008f), mats.ColumnConcrete, keepCollider: false);
            }

            // Riser 10 vertical concrete closure face placed strictly East of MidLanding_Slab (X = -14.22)
            // and stopping 4mm below IntermediateLandingY so zero coplanar Z-fighting occurs on X=-14.22 or Y=-48.20!
            float riser10H = RiserHeight - 0.004f;
            EnsureBox(group, "NWStair_F1_Riser_10",
                new Vector3(MidLandingEastX + 0.008f, IntermediateLandingY - 0.004f - riser10H * 0.5f, f1CenterZ), Quaternion.identity,
                new Vector3(0.016f, riser10H, Flight1MasonryWidth - 0.008f), mats.ColumnConcrete, keepCollider: false);

            // Top landing-edge nosing strip matching steps 1..9 seamlessly
            EnsureBox(group, "NWStair_F1_Nosing_10",
                new Vector3(MidLandingEastX - 0.006f, IntermediateLandingY - 0.008f, f1CenterZ), Quaternion.identity,
                new Vector3(0.036f, 0.024f, Flight1MasonryWidth - 0.008f), mats.ColumnConcrete, keepCollider: false);

            // Continuous concealed stair-support collider tangent to all 10 step nosings (32.735 deg < 45 deg slopeLimit)
            PlaceSlopedRampBox(group, "NWStair_F1_RampCollider",
                startPoint: new Vector3(FlightsEastX + TreadDepth, LowerFloorY, f1CenterZ),
                endPoint: new Vector3(MidLandingEastX, IntermediateLandingY, f1CenterZ),
                widthZ: Flight1MasonryWidth,
                normalThickness: StairWaistThickness,
                mat: mats.FloorConcrete,
                keepCollider: true,
                visibleRenderer: false);
        }

        private static void BuildIntermediateLanding(Transform group, StairMaterials mats)
        {
            float midCenterX = (ClearMinX + MidLandingEastX) * 0.5f;  // -15.045f
            float midCenterZ = (ClearMinZ + ClearMaxZ) * 0.5f;        // 31.390f
            float midWidthZ = ClearMaxZ - ClearMinZ;                  // 4.960f

            // Walkable concrete intermediate landing slab (Y_top = -48.200, Y_bot = -48.400)
            // Inset 4mm in Z from outer walls so zero wall Z-fighting occurs while staying 100% walkable.
            EnsureBox(group, "NWStair_MidLanding_Slab",
                new Vector3(midCenterX, IntermediateLandingY - 0.10f, midCenterZ), Quaternion.identity,
                new Vector3(MidLandingDepth, 0.20f, midWidthZ - 0.008f), mats.FloorConcrete, keepCollider: true);

            // Concrete expansion-joint seam sitting cleanly proud (bottom +1mm, top +5mm above slab -> zero Z-fighting)
            EnsureBox(group, "NWStair_MidLanding_JointSeam",
                new Vector3(midCenterX, IntermediateLandingY + 0.003f, CenterParapetZ), Quaternion.identity,
                new Vector3(MidLandingDepth - 0.08f, 0.004f, 0.025f), mats.BaseboardConcrete, keepCollider: false);

            // Solid concrete masonry closure wall strictly BENEATH the mid-landing slab soffit (Y = -50.00..-48.40, H = 1.60m).
            // Stopping at Y = -48.40 completely eliminates the horizontal Z-fighting band on X = -14.22 against MidLanding_Slab!
            float underWallH = (IntermediateLandingY - 0.20f) - LowerFloorY; // 1.60f
            EnsureBox(group, "NWStair_MidLanding_UnderWall",
                new Vector3(MidLandingEastX - 0.10f, LowerFloorY + underWallH * 0.5f, midCenterZ), Quaternion.identity,
                new Vector3(0.20f, underWallH, midWidthZ - 0.008f), mats.WallConcrete, keepCollider: true);
            // Proud baseboard on East face of UnderWall (covers South half up to CenterSpineF1 at Z=31.83 cleanly)
            float underBaseMinZ = ClearMinZ + 0.012f;
            float underBaseMaxZ = CenterParapetZ - CenterParapetThickness * 0.5f - 0.002f;
            EnsureBox(group, "NWStair_MidLanding_UnderWall_Baseboard",
                new Vector3(MidLandingEastX + 0.011f, LowerFloorY + 0.061f, (underBaseMinZ + underBaseMaxZ) * 0.5f), Quaternion.identity,
                new Vector3(0.022f, 0.12f, underBaseMaxZ - underBaseMinZ), mats.BaseboardConcrete, keepCollider: false);
        }

        private static void BuildFlight2Upper(Transform group, StairMaterials mats)
        {
            float f2CenterZ = (Flight2MinZ + Flight2MaxZ) * 0.5f; // 30.94f

            // Visible individual poured-concrete steps 1..9 (global risers 11..19, treads 10..18) + riser 20 at upper landing
            // Exact TreadDepth (0.28m) per step with zero X overlap -> zero side/riser Z-fighting!
            for (int i = 0; i < TreadsPerFlight; i++)
            {
                float stepTopY = IntermediateLandingY + (i + 1) * RiserHeight;
                float stepCenterX = MidLandingEastX + (i + 0.5f) * TreadDepth;
                float stepBottomY = stepTopY - 0.185f;
                float stepH = stepTopY - stepBottomY;

                EnsureBox(group, $"NWStair_F2_Step_{i + 1:00}",
                    new Vector3(stepCenterX, stepBottomY + stepH * 0.5f, f2CenterZ), Quaternion.identity,
                    new Vector3(TreadDepth, stepH, Flight2MasonryWidth), mats.FloorConcrete, keepCollider: false);

                // Crisp anti-slip nosing strip sitting 4mm proud of tread top and 6mm proud of front riser
                float frontRiserX = MidLandingEastX + i * TreadDepth;
                EnsureBox(group, $"NWStair_F2_Nosing_{i + 1:00}",
                    new Vector3(frontRiserX + 0.012f, stepTopY - 0.008f, f2CenterZ), Quaternion.identity,
                    new Vector3(0.036f, 0.024f, Flight2MasonryWidth - 0.008f), mats.ColumnConcrete, keepCollider: false);
            }

            // Riser 20 vertical concrete closure face placed strictly West of UpperLanding_FloorSlab (X = -11.70)
            // and stopping 4mm below UpperLandingY -> zero coplanar Z-fighting on X=-11.70 or Y=-46.40!
            float riser20H = RiserHeight - 0.004f;
            EnsureBox(group, "NWStair_F2_Riser_20",
                new Vector3(FlightsEastX - 0.008f, UpperLandingY - 0.004f - riser20H * 0.5f, f2CenterZ), Quaternion.identity,
                new Vector3(0.016f, riser20H, Flight2MasonryWidth - 0.008f), mats.ColumnConcrete, keepCollider: false);

            // Upper landing-edge nosing strip matching steps 1..9 seamlessly
            EnsureBox(group, "NWStair_F2_Nosing_20",
                new Vector3(FlightsEastX + 0.006f, UpperLandingY - 0.008f, f2CenterZ), Quaternion.identity,
                new Vector3(0.036f, 0.024f, Flight2MasonryWidth - 0.008f), mats.ColumnConcrete, keepCollider: false);

            // Smooth poured-concrete sloped soffit underside of Flight 2 as a vertical-ended extruded prism
            // (eliminates the tilted-end 10cm notch at MidLanding_Slab & matches extruded parapet undersides exactly!)
            float midX = (MidLandingEastX + FlightsEastX) * 0.5f;
            float halfRun = (FlightsEastX - MidLandingEastX) * 0.5f;
            Mesh f2SoffitMesh = EnsureExtrudedPrismMeshAsset(
                F2SoffitMeshPath,
                new[]
                {
                    new Vector2(-halfRun, 1.58f), // world Y = -48.42 (flush with MidLanding_Slab soffit & F2 parapets)
                    new Vector2( halfRun, 3.20f), // world Y = -46.80 (flush with F2 parapets)
                    new Vector2( halfRun, 3.42f), // world Y = -46.58 (tucked under Step 9 / UpperLanding)
                    new Vector2(-halfRun, 1.80f)  // world Y = -48.20 (flush with MidLanding top)
                },
                Flight2MasonryWidth - 0.008f);
            EnsureExtrudedPrismObject(group, "NWStair_F2_SoffitSlab",
                new Vector3(midX, LowerFloorY, f2CenterZ),
                f2SoffitMesh, mats.ColumnConcrete, keepCollider: false);

            // Continuous concealed stair-support collider tangent to all 10 upper step nosings (32.735 deg)
            PlaceSlopedRampBox(group, "NWStair_F2_RampCollider",
                startPoint: new Vector3(MidLandingEastX - TreadDepth, IntermediateLandingY, f2CenterZ),
                endPoint: new Vector3(FlightsEastX, UpperLandingY, f2CenterZ),
                widthZ: Flight2MasonryWidth,
                normalThickness: StairWaistThickness,
                mat: mats.FloorConcrete,
                keepCollider: true,
                visibleRenderer: false);
        }

        private static void BuildGuardrailsAndHandrails(Transform group, StairMaterials mats)
        {
            // Clear any obsolete guardrail/handrail children cleanly so re-migration stays 100% deterministic & idempotent
            for (int i = group.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(group.GetChild(i).gameObject);
            }

            float midX = (MidLandingEastX + FlightsEastX) * 0.5f; // -12.96f
            float halfRun = (FlightsEastX - MidLandingEastX) * 0.5f; // 1.26f
            // Exact intersection of F1 parapet top line y1_top(x) and F2 soffit underside line y2_bot(x)
            const float xCrossLocal = -0.324f; // world X = -13.284f
            const float yCrossLocal = 2.1816f; // world Y = -47.8184f
            const float ySoffitW = 1.58f;      // world Y = -48.42f
            const float ySoffitE = 3.20f;      // world Y = -46.80f

            // 1. Solid monolithic Center Concrete Spine Wall for Flight 1 (closed all the way down to LowerFloorY!)
            //    Eliminates the incomplete gap under the lower flight AND stops strictly along F2's soffit underside
            //    so zero coplanar overlap/Z-fighting occurs with NWStair_CenterParapet_Flight2!
            Mesh centerSpineF1Mesh = EnsureExtrudedPrismMeshAsset(
                CenterSpineF1MeshPath,
                new[]
                {
                    new Vector2(-halfRun, 0.00f),
                    new Vector2( halfRun, 0.00f),
                    new Vector2( halfRun, ParapetHeight),
                    new Vector2(xCrossLocal, yCrossLocal),
                    new Vector2(-halfRun, ySoffitW)
                },
                CenterParapetThickness);
            EnsureExtrudedPrismObject(group, "NWStair_CenterParapet_Flight1",
                new Vector3(midX, LowerFloorY, CenterParapetZ),
                centerSpineF1Mesh, mats.ColumnConcrete, keepCollider: true);

            // Proud baseboard skirt along the South face of the Flight 1 Center Spine Wall (joins MidLanding_UnderWall baseboard)
            EnsureBox(group, "NWStair_CenterSpine_F1_Baseboard",
                new Vector3(midX + 0.004f, LowerFloorY + 0.061f, CenterParapetZ - CenterParapetThickness * 0.5f - 0.011f),
                Quaternion.identity,
                new Vector3(FlightHorizontalRun - 0.012f, 0.12f, 0.022f), mats.BaseboardConcrete, keepCollider: false);

            // 2. Extruded concrete Center Parapet Wall for Flight 2 (clean vertical ends meeting West & UpperEast newels)
            Vector2[] f2ParapetProfile =
            {
                new Vector2(-halfRun, ySoffitW),
                new Vector2( halfRun, ySoffitE),
                new Vector2( halfRun, TotalVerticalRise + ParapetHeight),
                new Vector2(-halfRun, (IntermediateLandingY - LowerFloorY) + ParapetHeight)
            };
            Mesh centerParapetF2Mesh = EnsureExtrudedPrismMeshAsset(
                CenterParapetF2MeshPath, f2ParapetProfile, CenterParapetThickness);
            EnsureExtrudedPrismObject(group, "NWStair_CenterParapet_Flight2",
                new Vector3(midX, LowerFloorY, CenterParapetZ),
                centerParapetF2Mesh, mats.ColumnConcrete, keepCollider: true);

            // 3. Extruded concrete South Parapet Wall along Flight 2 (Z = 29.97, clean vertical ends, zero overhang)
            Mesh southParapetF2Mesh = EnsureExtrudedPrismMeshAsset(
                SouthParapetF2MeshPath, f2ParapetProfile, SouthParapetThickness);
            EnsureExtrudedPrismObject(group, "NWStair_SouthParapet_Flight2",
                new Vector3(midX, LowerFloorY, SouthParapetZ),
                southParapetF2Mesh, mats.ColumnConcrete, keepCollider: true);

            // 4. Vertical concrete newel posts cleanly abutting (never overlapping!) the extruded parapets
            //    Flight 1 East start newel (flush widthZ = CenterParapetThickness so wall handrail flanges sit flush)
            EnsureBox(group, "NWStair_CenterNewel_Flight1Start",
                new Vector3(FlightsEastX + 0.11f, LowerFloorY + ParapetHeight * 0.5f, CenterParapetZ), Quaternion.identity,
                new Vector3(0.22f, ParapetHeight, CenterParapetThickness), mats.ColumnConcrete, keepCollider: true);
            EnsureBox(group, "NWStair_CenterNewel_Flight1Start_Cap",
                new Vector3(FlightsEastX + 0.11f, LowerFloorY + ParapetHeight + 0.018f, CenterParapetZ), Quaternion.identity,
                new Vector3(0.25f, 0.036f, CenterParapetThickness + 0.04f), mats.BaseboardConcrete, keepCollider: false);

            //    MidLanding West center newel (flush widthZ = CenterParapetThickness -> seamless concrete spine)
            EnsureBox(group, "NWStair_CenterNewel_West",
                new Vector3(MidLandingEastX - 0.11f, IntermediateLandingY + ParapetHeight * 0.5f, CenterParapetZ), Quaternion.identity,
                new Vector3(0.22f, ParapetHeight, CenterParapetThickness), mats.ColumnConcrete, keepCollider: true);

            //    MidLanding West South corner newel (X in [-14.40, -14.22], Y in [-48.20, -47.15], Z = 29.97)
            EnsureBox(group, "NWStair_SouthNewel_MidWest",
                new Vector3(MidLandingEastX - 0.09f, IntermediateLandingY + ParapetHeight * 0.5f, SouthParapetZ), Quaternion.identity,
                new Vector3(0.18f, ParapetHeight, SouthParapetThickness), mats.ColumnConcrete, keepCollider: true);

            //    Upper Landing East arrival newels (X in [-11.70, -11.50], Y in [-46.40, -45.35])
            EnsureBox(group, "NWStair_CenterNewel_UpperEast",
                new Vector3(FlightsEastX + 0.10f, UpperLandingY + ParapetHeight * 0.5f, CenterParapetZ), Quaternion.identity,
                new Vector3(0.20f, ParapetHeight, CenterParapetThickness), mats.ColumnConcrete, keepCollider: true);
            EnsureBox(group, "NWStair_SouthNewel_UpperEast",
                new Vector3(FlightsEastX + 0.10f, UpperLandingY + ParapetHeight * 0.5f, SouthParapetZ), Quaternion.identity,
                new Vector3(0.20f, ParapetHeight, SouthParapetThickness), mats.ColumnConcrete, keepCollider: true);

            // 5. Intermediate & Upper Landing Guard Parapets trimmed cleanly between newels & outer walls (ZERO overlap!)
            float southGuardMinZ = ClearMinZ + 0.004f;
            float southGuardMaxZ = SouthParapetZ - SouthParapetThickness * 0.5f; // 29.89f
            float southGuardLenZ = southGuardMaxZ - southGuardMinZ;
            float southGuardCenterZ = (southGuardMinZ + southGuardMaxZ) * 0.5f;

            EnsureBox(group, "NWStair_MidLanding_SouthGuardParapet",
                new Vector3(MidLandingEastX - 0.09f, IntermediateLandingY + ParapetHeight * 0.5f, southGuardCenterZ), Quaternion.identity,
                new Vector3(0.16f, ParapetHeight, southGuardLenZ), mats.ColumnConcrete, keepCollider: true);

            float upperNorthMinZ = CenterParapetZ + CenterParapetThickness * 0.5f; // 32.01f
            float upperNorthMaxZ = ClearMaxZ - 0.004f;
            float upperNorthLenZ = upperNorthMaxZ - upperNorthMinZ;
            float upperNorthCenterZ = (upperNorthMinZ + upperNorthMaxZ) * 0.5f;

            EnsureBox(group, "NWStair_UpperLanding_NorthGuardParapet",
                new Vector3(FlightsEastX + 0.10f, UpperLandingY + ParapetHeight * 0.5f, upperNorthCenterZ), Quaternion.identity,
                new Vector3(0.16f, ParapetHeight, upperNorthLenZ), mats.ColumnConcrete, keepCollider: true);
            EnsureBox(group, "NWStair_UpperLanding_SouthGuardParapet",
                new Vector3(FlightsEastX + 0.10f, UpperLandingY + ParapetHeight * 0.5f, southGuardCenterZ), Quaternion.identity,
                new Vector3(0.16f, ParapetHeight, southGuardLenZ), mats.ColumnConcrete, keepCollider: true);

            // 6. Real Cylindrical Dark-Steel Handrails with Wall Brackets, End Returns & Stanchion Posts (ZERO floating!)
            Mesh pipeMesh = AssetDatabase.LoadAssetAtPath<Mesh>(BackroomsLevel1Builder.PipeCylinderMeshPath);

            //    6a. Flight 1 North Wall handrail (Z = 33.795, wall face Z = 33.87, 3 intermediate L-brackets + 2 wall returns)
            const float wallStandOff = 0.075f;
            const float f1RailHeight = 0.92f;
            PlaceWallMountedHandrail(group, "NWStair_Handrail_F1_NorthWall",
                new Vector3(FlightsEastX + 0.06f, LowerFloorY + f1RailHeight, ClearMaxZ - wallStandOff),
                new Vector3(MidLandingEastX - 0.06f, IntermediateLandingY + f1RailHeight, ClearMaxZ - wallStandOff),
                wallNormal: Vector3.back,
                wallOffsetDist: wallStandOff,
                pipeMesh: pipeMesh,
                metalMat: mats.IndustrialMetal,
                intermediateBrackets: 3);

            //    6b. Flight 1 Center Spine Wall handrail (mounted cleanly on the North face of the Center Spine wall
            //        at Z = 32.085, anchored to CenterNewel_Flight1Start, CenterSpineF1 & CenterNewel_West — zero clipping!)
            float centerNorthWallZ = CenterParapetZ + CenterParapetThickness * 0.5f; // 32.01f
            PlaceWallMountedHandrail(group, "NWStair_Handrail_F1_CenterSide",
                new Vector3(FlightsEastX + 0.06f, LowerFloorY + f1RailHeight, centerNorthWallZ + wallStandOff),
                new Vector3(MidLandingEastX - 0.06f, IntermediateLandingY + f1RailHeight, centerNorthWallZ + wallStandOff),
                wallNormal: Vector3.forward,
                wallOffsetDist: wallStandOff,
                pipeMesh: pipeMesh,
                metalMat: mats.IndustrialMetal,
                intermediateBrackets: 3);

            //    6c. Intermediate Landing West Wall handrail (X = -15.795, wall face X = -15.87, 3 brackets + 2 returns)
            PlaceWallMountedHandrail(group, "NWStair_Handrail_MidLanding_WestWall",
                new Vector3(ClearMinX + wallStandOff, IntermediateLandingY + f1RailHeight, Flight2MinZ + 0.14f),
                new Vector3(ClearMinX + wallStandOff, IntermediateLandingY + f1RailHeight, Flight1MaxZ - 0.14f),
                wallNormal: Vector3.right,
                wallOffsetDist: wallStandOff,
                pipeMesh: pipeMesh,
                metalMat: mats.IndustrialMetal,
                intermediateBrackets: 3);

            //    6d. Parapet-mounted tubular steel guardrails on vertical stanchion posts + steel base plates (+0.090m above parapet)
            const float stanchionH = 0.090f;
            float midCapY = IntermediateLandingY + ParapetHeight + stanchionH;
            float upperCapY = UpperLandingY + ParapetHeight + stanchionH;

            // Mid-Landing South guard cap rail (returns into South wall at Z = 28.91 -> corner post at SouthNewel_MidWest)
            PlaceParapetMountedHandrail(group, "NWStair_Handrail_MidLanding_SouthCap",
                new Vector3(MidLandingEastX - 0.09f, midCapY, ClearMinZ + 0.06f),
                new Vector3(MidLandingEastX - 0.09f, midCapY, SouthParapetZ),
                stanchionH, pipeMesh, mats.IndustrialMetal, stanchionCount: 2,
                wallReturnStart: new Vector3(MidLandingEastX - 0.09f, midCapY, ClearMinZ + 0.005f),
                wallReturnStartNormal: Vector3.forward);

            // Flight 2 Center parapet cap rail (level stub over West newel -> sloped span -> level stub over UpperEast newel)
            PlaceTubeSegment(group, "NWStair_Handrail_F2_CenterStubW",
                new Vector3(MidLandingEastX - 0.11f, midCapY, CenterParapetZ),
                new Vector3(MidLandingEastX, midCapY, CenterParapetZ),
                0.040f, pipeMesh, mats.IndustrialMetal);
            PlaceParapetMountedHandrail(group, "NWStair_Handrail_F2_CenterCap",
                new Vector3(MidLandingEastX, midCapY, CenterParapetZ),
                new Vector3(FlightsEastX, upperCapY, CenterParapetZ),
                stanchionH, pipeMesh, mats.IndustrialMetal, stanchionCount: 3);
            PlaceTubeSegment(group, "NWStair_Handrail_F2_CenterStubE",
                new Vector3(FlightsEastX, upperCapY, CenterParapetZ),
                new Vector3(FlightsEastX + 0.10f, upperCapY, CenterParapetZ),
                0.040f, pipeMesh, mats.IndustrialMetal);
            PlaceStanchionPost(group, "NWStair_Handrail_F2_CenterNewelPostW",
                new Vector3(MidLandingEastX - 0.11f, midCapY, CenterParapetZ), stanchionH, pipeMesh, mats.IndustrialMetal);
            PlaceStanchionPost(group, "NWStair_Handrail_F2_CenterNewelPostE",
                new Vector3(FlightsEastX + 0.10f, upperCapY, CenterParapetZ), stanchionH, pipeMesh, mats.IndustrialMetal);

            // Flight 2 South parapet cap rail (level stub over MidWest newel -> sloped span -> level stub over UpperEast newel)
            PlaceTubeSegment(group, "NWStair_Handrail_F2_SouthStubW",
                new Vector3(MidLandingEastX - 0.09f, midCapY, SouthParapetZ),
                new Vector3(MidLandingEastX, midCapY, SouthParapetZ),
                0.040f, pipeMesh, mats.IndustrialMetal);
            PlaceParapetMountedHandrail(group, "NWStair_Handrail_F2_SouthCap",
                new Vector3(MidLandingEastX, midCapY, SouthParapetZ),
                new Vector3(FlightsEastX, upperCapY, SouthParapetZ),
                stanchionH, pipeMesh, mats.IndustrialMetal, stanchionCount: 3);
            PlaceTubeSegment(group, "NWStair_Handrail_F2_SouthStubE",
                new Vector3(FlightsEastX, upperCapY, SouthParapetZ),
                new Vector3(FlightsEastX + 0.10f, upperCapY, SouthParapetZ),
                0.040f, pipeMesh, mats.IndustrialMetal);
            PlaceStanchionPost(group, "NWStair_Handrail_F2_SouthNewelPostW",
                new Vector3(MidLandingEastX - 0.09f, midCapY, SouthParapetZ), stanchionH, pipeMesh, mats.IndustrialMetal);
            PlaceStanchionPost(group, "NWStair_Handrail_F2_SouthNewelPostE",
                new Vector3(FlightsEastX + 0.10f, upperCapY, SouthParapetZ), stanchionH, pipeMesh, mats.IndustrialMetal);

            // Upper Landing North & South parapet cap rails (joining corner newel posts cleanly + returning into outer walls)
            PlaceParapetMountedHandrail(group, "NWStair_Handrail_UpperLanding_NorthCap",
                new Vector3(FlightsEastX + 0.10f, upperCapY, CenterParapetZ),
                new Vector3(FlightsEastX + 0.10f, upperCapY, ClearMaxZ - 0.06f),
                stanchionH, pipeMesh, mats.IndustrialMetal, stanchionCount: 3,
                wallReturnEnd: new Vector3(FlightsEastX + 0.10f, upperCapY, ClearMaxZ - 0.005f),
                wallReturnEndNormal: Vector3.back);
            PlaceParapetMountedHandrail(group, "NWStair_Handrail_UpperLanding_SouthCap",
                new Vector3(FlightsEastX + 0.10f, upperCapY, ClearMinZ + 0.06f),
                new Vector3(FlightsEastX + 0.10f, upperCapY, SouthParapetZ),
                stanchionH, pipeMesh, mats.IndustrialMetal, stanchionCount: 2,
                wallReturnStart: new Vector3(FlightsEastX + 0.10f, upperCapY, ClearMinZ + 0.005f),
                wallReturnStartNormal: Vector3.forward);
        }

        private static void BuildUpperLandingShell(Transform group, StairMaterials mats)
        {
            float upperCenterX = (FlightsEastX + ClearMaxX) * 0.5f;   // -10.705f
            float bayCenterZ = (ClearMinZ + ClearMaxZ) * 0.5f;        // 31.390f
            float bayWidthZ = ClearMaxZ - ClearMinZ;                  // 4.960f

            // 1. Walkable concrete Upper Landing floor slab (X in [-11.70, -9.71], Z in [28.914, 33.866], Y_top = -46.40)
            EnsureBox(group, "NWStair_UpperLanding_FloorSlab",
                new Vector3(upperCenterX, UpperLandingY - UpperSlabThickness * 0.5f, bayCenterZ), Quaternion.identity,
                new Vector3(UpperLandingDepth, UpperSlabThickness, bayWidthZ - 0.008f), mats.FloorConcrete, keepCollider: true);

            // Concrete expansion-joint detail sitting cleanly proud (bottom +1mm, top +5mm -> zero floor Z-fighting)
            EnsureBox(group, "NWStair_UpperLanding_FloorJoint",
                new Vector3(upperCenterX, UpperLandingY + 0.003f, CenterParapetZ), Quaternion.identity,
                new Vector3(UpperLandingDepth - 0.08f, 0.004f, 0.025f), mats.BaseboardConcrete, keepCollider: false);

            // 2. Sealed Upper Stairwell & Landing Perimeter Walls (Y = -47.15..-43.55, height 3.60m)
            //    Trimmed strictly without corner overlap so zero vertical corner Z-fighting occurs.
            float wallBotY = BackroomsLevel1Builder.CeilingY;         // -47.15f
            float wallH = UpperCeilingSoffitY - wallBotY;             // 3.60f
            float wallMidY = wallBotY + wallH * 0.5f;                 // -45.35f

            // When Implementation 07.17 (Hotel_NorthUpperGallery) is installed, preserve the
            // authorized East opening (Z in [30.28, 32.32]) by retaining WallEast & BaseboardEast as the South pier.
            bool hasNorthUpperGallery = group.parent != null &&
                                        group.parent.parent != null &&
                                        group.parent.parent.Find(BackroomsLevel1Builder.NorthUpperGalleryRootName) != null;
            bool hasWestUpperGuestWing = group.parent != null &&
                                         group.parent.parent != null &&
                                         group.parent.parent.Find(BackroomsLevel1Builder.WestUpperGuestWingRootName) != null;

            // West wall spans strictly between South wall inner face (28.91) and North wall inner face (33.87)
            EnsureBox(group, "NWStair_UpperShell_WallWest",
                new Vector3(EnvelopeMinX, wallMidY, bayCenterZ), Quaternion.identity,
                new Vector3(0.26f, wallH, bayWidthZ), mats.WallConcrete, keepCollider: true);
            EnsureBox(group, "NWStair_UpperShell_WallEast",
                new Vector3(EnvelopeMaxX, wallMidY, hasNorthUpperGallery ? NorthUpperGalleryBuilder.TrimmedEastWallSouthCenterZ : 31.40f), Quaternion.identity,
                new Vector3(0.22f, wallH, hasNorthUpperGallery ? NorthUpperGalleryBuilder.TrimmedEastWallSouthLengthZ : 5.46f), mats.WallConcrete, keepCollider: true);
            // North & South walls span from West outer face (-16.13) to East inner face (-9.71) -> zero overlap at all 4 corners!
            float nsWallLenX = ClearMaxX - (EnvelopeMinX - 0.13f); // 6.42f
            float nsWallCenterX = (EnvelopeMinX - 0.13f + ClearMaxX) * 0.5f; // -12.92f
            EnsureBox(group, "NWStair_UpperShell_WallNorth",
                new Vector3(nsWallCenterX, wallMidY, EnvelopeMaxZ), Quaternion.identity,
                new Vector3(nsWallLenX, wallH, 0.26f), mats.WallConcrete, keepCollider: true);
            EnsureBox(group, "NWStair_UpperShell_WallSouth",
                new Vector3(hasWestUpperGuestWing ? -13.815f : nsWallCenterX, wallMidY, EnvelopeMinZ), Quaternion.identity,
                new Vector3(hasWestUpperGuestWing ? 4.630f : nsWallLenX, wallH, 0.22f), mats.WallConcrete, keepCollider: true);

            // Upper landing concrete baseboards trimmed cleanly clear of East/North/South corner overlap
            EnsureBox(group, "NWStair_UpperShell_BaseboardEast",
                new Vector3(ClearMaxX - 0.015f, UpperLandingY + 0.061f, hasNorthUpperGallery ? NorthUpperGalleryBuilder.TrimmedEastBaseboardSouthCenterZ : bayCenterZ), Quaternion.identity,
                new Vector3(0.03f, 0.12f, hasNorthUpperGallery ? NorthUpperGalleryBuilder.TrimmedEastBaseboardSouthLengthZ : bayWidthZ - 0.06f), mats.BaseboardConcrete, keepCollider: false);
            EnsureBox(group, "NWStair_UpperShell_BaseboardNorth",
                new Vector3(upperCenterX - 0.016f, UpperLandingY + 0.061f, ClearMaxZ - 0.015f), Quaternion.identity,
                new Vector3(UpperLandingDepth - 0.036f, 0.12f, 0.03f), mats.BaseboardConcrete, keepCollider: false);
            EnsureBox(group, "NWStair_UpperShell_BaseboardSouth",
                new Vector3(hasWestUpperGuestWing ? -9.811f : upperCenterX - 0.016f, UpperLandingY + 0.061f, ClearMinZ + 0.015f), Quaternion.identity,
                new Vector3(hasWestUpperGuestWing ? 0.178f : UpperLandingDepth - 0.036f, 0.12f, 0.03f), mats.BaseboardConcrete, keepCollider: false);

            // 3. Solid Sealed Upper Ceiling Slab (Y in [-43.55, -43.35], 2.85m clear height above UpperLandingY)
            EnsureBox(group, "NWStair_UpperShell_CeilingSlab",
                new Vector3(-12.80f, UpperCeilingSoffitY + UpperRoofThickness * 0.5f, 31.40f), Quaternion.identity,
                new Vector3(6.70f, UpperRoofThickness, 5.50f), mats.CeilingSoffit, keepCollider: true);

            // Overhead raw-concrete transfer beam separating stairwell shaft from upper landing bay
            EnsureBox(group, "NWStair_UpperShell_CeilingBeam",
                new Vector3(FlightsEastX, UpperCeilingSoffitY - 0.141f, bayCenterZ), Quaternion.identity,
                new Vector3(0.26f, 0.28f, bayWidthZ - 0.008f), mats.ColumnConcrete, keepCollider: false);

            // 4. Unfinished Sealed Continuation Architecture (non-colliding concrete frames, jambs trimmed strictly
            //    beneath header bottom at +2.24m so zero corner Z-fighting occurs while keeping 2.04m x 2.24m clear opening)
            EnsureBox(group, "NWStair_UpperShell_SealedEastFrameS",
                new Vector3(ClearMaxX - 0.035f, UpperLandingY + 1.12f, 30.20f), Quaternion.identity,
                new Vector3(0.07f, 2.24f, 0.16f), mats.ColumnConcrete, keepCollider: false);
            EnsureBox(group, "NWStair_UpperShell_SealedEastFrameN",
                new Vector3(ClearMaxX - 0.035f, UpperLandingY + 1.12f, 32.40f), Quaternion.identity,
                new Vector3(0.07f, 2.24f, 0.16f), mats.ColumnConcrete, keepCollider: false);
            EnsureBox(group, "NWStair_UpperShell_SealedEastFrameTop",
                new Vector3(ClearMaxX - 0.035f, UpperLandingY + 2.32f, 31.30f), Quaternion.identity,
                new Vector3(0.07f, 0.16f, 2.36f), mats.ColumnConcrete, keepCollider: false);

            //    North wall sealed continuation relief frame (jambs trimmed cleanly beneath header at +2.24m)
            EnsureBox(group, "NWStair_UpperShell_SealedNorthFrameW",
                new Vector3(-11.45f, UpperLandingY + 1.12f, ClearMaxZ - 0.035f), Quaternion.identity,
                new Vector3(0.16f, 2.24f, 0.07f), mats.ColumnConcrete, keepCollider: false);
            EnsureBox(group, "NWStair_UpperShell_SealedNorthFrameE",
                new Vector3(-9.95f, UpperLandingY + 1.12f, ClearMaxZ - 0.035f), Quaternion.identity,
                new Vector3(0.16f, 2.24f, 0.07f), mats.ColumnConcrete, keepCollider: false);
            EnsureBox(group, "NWStair_UpperShell_SealedNorthFrameTop",
                new Vector3(-10.70f, UpperLandingY + 2.32f, ClearMaxZ - 0.035f), Quaternion.identity,
                new Vector3(1.66f, 0.16f, 0.07f), mats.ColumnConcrete, keepCollider: false);

            //    Restrained unfinished vertical electrical conduit + capped formwork stub on South-East corner
            EnsureBox(group, "NWStair_UpperShell_ConduitVertical",
                new Vector3(ClearMaxX - 0.04f, UpperLandingY + 1.42f, ClearMinZ + 0.24f), Quaternion.identity,
                new Vector3(0.035f, 2.84f, 0.035f), mats.IndustrialMetal, keepCollider: false);
            EnsureBox(group, "NWStair_UpperShell_ConduitBox",
                new Vector3(ClearMaxX - 0.05f, UpperLandingY + 1.55f, ClearMinZ + 0.24f), Quaternion.identity,
                new Vector3(0.07f, 0.18f, 0.14f), mats.IndustrialMetal, keepCollider: false);

            // 5. Restrained Emissive-Only Utility Strip Fixtures (ZERO Unity Light components; preserves exact 18-light budget)
            EnsureBox(group, "NWStair_UpperLanding_StripBackplate",
                new Vector3(upperCenterX, UpperCeilingSoffitY - 0.025f, bayCenterZ), Quaternion.identity,
                new Vector3(0.14f, 0.04f, 1.32f), mats.IndustrialMetal, keepCollider: false);
            EnsureBox(group, "NWStair_UpperLanding_StripTube",
                new Vector3(upperCenterX, UpperCeilingSoffitY - 0.055f, bayCenterZ), Quaternion.identity,
                new Vector3(0.06f, 0.035f, 1.24f), mats.UtilityWarmOn, keepCollider: false);

            EnsureBox(group, "NWStair_ShaftWall_StripBackplate",
                new Vector3(ClearMinX + 0.03f, -45.60f, CenterParapetZ), Quaternion.identity,
                new Vector3(0.05f, 0.12f, 1.18f), mats.IndustrialMetal, keepCollider: false);
            EnsureBox(group, "NWStair_ShaftWall_StripTube",
                new Vector3(ClearMinX + 0.06f, -45.60f, CenterParapetZ), Quaternion.identity,
                new Vector3(0.03f, 0.05f, 1.10f), mats.UtilityWarmOn, keepCollider: false);
        }

        private static void PlaceSlopedRampBox(
            Transform parent,
            string name,
            Vector3 startPoint,
            Vector3 endPoint,
            float widthZ,
            float normalThickness,
            Material mat,
            bool keepCollider,
            bool visibleRenderer)
        {
            Vector3 delta = endPoint - startPoint;
            float runX = delta.x;
            float riseY = delta.y;
            float length = Mathf.Sqrt(runX * runX + riseY * riseY);
            float angleDeg = Mathf.Atan2(riseY, runX) * Mathf.Rad2Deg;

            // If climbing in -X (runX < 0), flip local X orientation so local +Y always points UPWARD (+Y world)
            Quaternion rot;
            if (runX < 0f)
            {
                float pitch = Mathf.Atan2(riseY, -runX) * Mathf.Rad2Deg;
                rot = Quaternion.Euler(0f, 0f, -pitch);
            }
            else
            {
                rot = Quaternion.Euler(0f, 0f, angleDeg);
            }

            Vector3 upNormal = rot * Vector3.up;
            Vector3 mid = (startPoint + endPoint) * 0.5f - upNormal * (normalThickness * 0.5f);

            GameObject go = EnsureBox(parent, name, mid, rot, new Vector3(length, normalThickness, widthZ), mat, keepCollider);
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.enabled = visibleRenderer;
            }
        }

        private static Mesh EnsureExtrudedPrismMeshAsset(string assetPath, Vector2[] ccwPolygon, float thicknessZ)
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir))
            {
                string fullDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", dir));
                Directory.CreateDirectory(fullDir);
            }

            Mesh built = BuildExtrudedPrismMesh(Path.GetFileNameWithoutExtension(assetPath), ccwPolygon, thicknessZ);
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                existing.Clear();
                existing.name = built.name;
                existing.vertices = built.vertices;
                existing.normals = built.normals;
                existing.uv = built.uv;
                existing.triangles = built.triangles;
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                UnityEngine.Object.DestroyImmediate(built);
                return existing;
            }

            AssetDatabase.CreateAsset(built, assetPath);
            return built;
        }

        private static Mesh BuildExtrudedPrismMesh(string meshName, Vector2[] ccwPoly, float thicknessZ)
        {
            int n = ccwPoly.Length;
            float halfZ = thicknessZ * 0.5f;
            var verts = new System.Collections.Generic.List<Vector3>(n * 6);
            var norms = new System.Collections.Generic.List<Vector3>(n * 6);
            var uvs = new System.Collections.Generic.List<Vector2>(n * 6);
            var tris = new System.Collections.Generic.List<int>((n - 2) * 6 + n * 6);

            // Front face (+Z, outward normal Vector3.forward)
            int frontStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(ccwPoly[i].x, ccwPoly[i].y, halfZ));
                norms.Add(Vector3.forward);
                uvs.Add(new Vector2(ccwPoly[i].x * 0.5f, ccwPoly[i].y * 0.5f));
            }
            for (int i = 1; i < n - 1; i++)
            {
                tris.Add(frontStart);
                tris.Add(frontStart + i);
                tris.Add(frontStart + i + 1);
            }

            // Back face (-Z, outward normal Vector3.back)
            int backStart = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(ccwPoly[i].x, ccwPoly[i].y, -halfZ));
                norms.Add(Vector3.back);
                uvs.Add(new Vector2(-ccwPoly[i].x * 0.5f, ccwPoly[i].y * 0.5f));
            }
            for (int i = 1; i < n - 1; i++)
            {
                tris.Add(backStart);
                tris.Add(backStart + i + 1);
                tris.Add(backStart + i);
            }

            // Perimeter side quads (each edge p0 -> p1 with exact outward normal (+dy, -dx, 0))
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = ccwPoly[i];
                Vector2 p1 = ccwPoly[(i + 1) % n];
                Vector2 edge = p1 - p0;
                float edgeLen = edge.magnitude;
                Vector3 outN = new Vector3(edge.y, -edge.x, 0f).normalized;

                int q = verts.Count;
                verts.Add(new Vector3(p0.x, p0.y,  halfZ));
                verts.Add(new Vector3(p0.x, p0.y, -halfZ));
                verts.Add(new Vector3(p1.x, p1.y, -halfZ));
                verts.Add(new Vector3(p1.x, p1.y,  halfZ));
                for (int k = 0; k < 4; k++) norms.Add(outN);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(thicknessZ * 0.5f, 0f));
                uvs.Add(new Vector2(thicknessZ * 0.5f, edgeLen * 0.5f));
                uvs.Add(new Vector2(0f, edgeLen * 0.5f));

                tris.Add(q);
                tris.Add(q + 1);
                tris.Add(q + 2);
                tris.Add(q);
                tris.Add(q + 2);
                tris.Add(q + 3);
            }

            Mesh m = new Mesh { name = meshName };
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        private static GameObject EnsureExtrudedPrismObject(
            Transform parent,
            string name,
            Vector3 worldPos,
            Mesh mesh,
            Material mat,
            bool keepCollider)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
            }

            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            go.isStatic = true;

            MeshFilter mf = go.GetComponent<MeshFilter>();
            if (mf == null) mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr == null) mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.enabled = true;

            BoxCollider oldBox = go.GetComponent<BoxCollider>();
            if (oldBox != null) UnityEngine.Object.DestroyImmediate(oldBox);

            MeshCollider mc = go.GetComponent<MeshCollider>();
            if (keepCollider)
            {
                if (mc == null) mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                mc.convex = true;
                mc.enabled = true;
                mc.isTrigger = false;
            }
            else if (mc != null)
            {
                UnityEngine.Object.DestroyImmediate(mc);
            }

            return go;
        }

        private static GameObject PlaceTubeSegment(
            Transform parent,
            string name,
            Vector3 a,
            Vector3 b,
            float diameter,
            Mesh pipeMesh,
            Material metalMat)
        {
            Vector3 delta = b - a;
            float len = delta.magnitude;
            if (len < 0.005f) return null;

            Vector3 mid = (a + b) * 0.5f;
            if (pipeMesh == null)
            {
                Quaternion qBox = Quaternion.LookRotation(delta.normalized, Vector3.up);
                return EnsureBox(parent, name, mid, qBox, new Vector3(diameter, diameter, len), metalMat, keepCollider: false);
            }

            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null) go.transform.SetParent(parent, false);

            go.transform.position = mid;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
            go.transform.localScale = new Vector3(diameter, len, diameter);
            go.isStatic = true;

            MeshFilter mf = go.GetComponent<MeshFilter>();
            if (mf == null) mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = pipeMesh;

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr == null) mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = metalMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.enabled = true;

            Collider col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);

            return go;
        }

        private static void PlaceWallFlangePlate(
            Transform parent,
            string name,
            Vector3 wallContactPos,
            Vector3 wallNormal,
            Material metalMat)
        {
            Quaternion rot = Quaternion.LookRotation(wallNormal, Vector3.up);
            EnsureBox(parent, name, wallContactPos + wallNormal * 0.005f, rot,
                new Vector3(0.072f, 0.072f, 0.010f), metalMat, keepCollider: false);
        }

        private static void PlaceWallMountedHandrail(
            Transform parent,
            string namePrefix,
            Vector3 a,
            Vector3 b,
            Vector3 wallNormal,
            float wallOffsetDist,
            Mesh pipeMesh,
            Material metalMat,
            int intermediateBrackets)
        {
            const float railDiameter = 0.038f;
            const float bracketDiameter = 0.018f;
            const float dropY = 0.055f;

            // Main continuous cylindrical handrail bar
            PlaceTubeSegment(parent, namePrefix, a, b, railDiameter, pipeMesh, metalMat);

            // End 90-degree horizontal wall returns + wall mounting flanges (zero floating ends!)
            Vector3 wallA = a - wallNormal * wallOffsetDist;
            Vector3 wallB = b - wallNormal * wallOffsetDist;
            PlaceTubeSegment(parent, $"{namePrefix}_ReturnA", a, wallA, railDiameter * 0.88f, pipeMesh, metalMat);
            PlaceWallFlangePlate(parent, $"{namePrefix}_FlangeA", wallA, wallNormal, metalMat);
            PlaceTubeSegment(parent, $"{namePrefix}_ReturnB", b, wallB, railDiameter * 0.88f, pipeMesh, metalMat);
            PlaceWallFlangePlate(parent, $"{namePrefix}_FlangeB", wallB, wallNormal, metalMat);

            // Evenly spaced architectural L-brackets (wall flange -> horizontal standoff -> vertical cradle neck)
            for (int i = 1; i <= intermediateBrackets; i++)
            {
                float t = (float)i / (intermediateBrackets + 1);
                Vector3 railPt = Vector3.Lerp(a, b, t);
                Vector3 elbowPt = railPt - Vector3.up * dropY;
                Vector3 wallPt = elbowPt - wallNormal * wallOffsetDist;

                PlaceWallFlangePlate(parent, $"{namePrefix}_BracketFlange_{i:00}", wallPt, wallNormal, metalMat);
                PlaceTubeSegment(parent, $"{namePrefix}_BracketArm_{i:00}", wallPt, elbowPt, bracketDiameter, pipeMesh, metalMat);
                PlaceTubeSegment(parent, $"{namePrefix}_BracketNeck_{i:00}", elbowPt, railPt, bracketDiameter, pipeMesh, metalMat);
            }
        }

        private static void PlaceStanchionPost(
            Transform parent,
            string namePrefix,
            Vector3 railCenterPos,
            float stanchionHeight,
            Mesh pipeMesh,
            Material metalMat,
            Quaternion? basePlateRot = null)
        {
            Vector3 basePos = railCenterPos - Vector3.up * stanchionHeight;
            Quaternion plateRot = basePlateRot ?? Quaternion.identity;
            Vector3 plateUp = plateRot * Vector3.up;
            PlaceTubeSegment(parent, $"{namePrefix}_Stem", basePos, railCenterPos, 0.022f, pipeMesh, metalMat);
            EnsureBox(parent, $"{namePrefix}_BasePlate",
                basePos + plateUp * 0.005f, plateRot,
                new Vector3(0.072f, 0.010f, 0.072f), metalMat, keepCollider: false);
        }

        private static void PlaceParapetMountedHandrail(
            Transform parent,
            string namePrefix,
            Vector3 a,
            Vector3 b,
            float stanchionHeight,
            Mesh pipeMesh,
            Material metalMat,
            int stanchionCount,
            Vector3? wallReturnStart = null,
            Vector3? wallReturnStartNormal = null,
            Vector3? wallReturnEnd = null,
            Vector3? wallReturnEndNormal = null)
        {
            const float railDiameter = 0.040f;
            PlaceTubeSegment(parent, namePrefix, a, b, railDiameter, pipeMesh, metalMat);

            if (wallReturnStart.HasValue && wallReturnStartNormal.HasValue)
            {
                PlaceTubeSegment(parent, $"{namePrefix}_WallReturnStart", a, wallReturnStart.Value, railDiameter * 0.88f, pipeMesh, metalMat);
                PlaceWallFlangePlate(parent, $"{namePrefix}_WallFlangeStart", wallReturnStart.Value, wallReturnStartNormal.Value, metalMat);
            }
            if (wallReturnEnd.HasValue && wallReturnEndNormal.HasValue)
            {
                PlaceTubeSegment(parent, $"{namePrefix}_WallReturnEnd", b, wallReturnEnd.Value, railDiameter * 0.88f, pipeMesh, metalMat);
                PlaceWallFlangePlate(parent, $"{namePrefix}_WallFlangeEnd", wallReturnEnd.Value, wallReturnEndNormal.Value, metalMat);
            }

            Vector3 spanDelta = b - a;
            Quaternion plateRot = Quaternion.identity;
            if (Mathf.Abs(spanDelta.y) > 0.01f && Mathf.Abs(spanDelta.x) > 0.01f)
            {
                float slopeDeg = Mathf.Atan2(spanDelta.y, spanDelta.x) * Mathf.Rad2Deg;
                plateRot = Quaternion.Euler(0f, 0f, slopeDeg);
            }

            for (int i = 0; i < stanchionCount; i++)
            {
                float t = stanchionCount == 1 ? 0.5f : Mathf.Lerp(0.16f, 0.84f, (float)i / (stanchionCount - 1));
                Vector3 pt = Vector3.Lerp(a, b, t);
                PlaceStanchionPost(parent, $"{namePrefix}_Post_{i + 1:00}", pt, stanchionHeight, pipeMesh, metalMat, plateRot);
            }
        }

        private static Transform EnsureSubgroup(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return existing;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go.transform;
        }

        private static GameObject EnsureBox(
            Transform parent,
            string name,
            Vector3 worldPos,
            Quaternion worldRot,
            Vector3 localScale,
            Material mat,
            bool keepCollider)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent, false);
            }

            go.transform.position = worldPos;
            go.transform.rotation = worldRot;
            go.transform.localScale = localScale;
            go.isStatic = true;

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.enabled = true;
            }

            BoxCollider col = go.GetComponent<BoxCollider>();
            if (keepCollider)
            {
                if (col == null) col = go.AddComponent<BoxCollider>();
                col.enabled = true;
                col.isTrigger = false;
            }
            else if (col != null)
            {
                UnityEngine.Object.DestroyImmediate(col);
            }

            return go;
        }

        /// <summary>
        /// Read-only Editor verification camera utility for Implementation 07.15.
        /// Captures diagnostic views without modifying scene state.
        /// </summary>
        public static void RenderNorthwestStaircaseVerificationViews()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Could not open {BackroomsLevel1Builder.ScenePath}.");
            }

            string outDir = Environment.GetEnvironmentVariable("MVC_NWSTAIR_0715_RENDER_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
            {
                outDir = Path.Combine(Path.GetTempPath(), "MVC_NWStair_0715_Renders");
            }
            Directory.CreateDirectory(outDir);

            AmbientMode prevAmbMode = RenderSettings.ambientMode;
            Color prevAmbLight = RenderSettings.ambientLight;
            bool prevFog = RenderSettings.fog;
            FogMode prevFogMode = RenderSettings.fogMode;
            Color prevFogColor = RenderSettings.fogColor;
            float prevFogDensity = RenderSettings.fogDensity;
            Material prevSkybox = RenderSettings.skybox;

            GameObject camGo = new GameObject("__TempNWStair0715VerifyCam__");
            RenderTexture rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            Texture2D readTex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

            try
            {
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = SecretBackroomsTransitionController.RemanenciaLevel0AmbientLight;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = SecretBackroomsTransitionController.RemanenciaLevel0FogColor;
                RenderSettings.fogDensity = SecretBackroomsTransitionController.RemanenciaLevel0FogDensity;

                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = SecretBackroomsTransitionController.RemanenciaLevel0FogColor;
                cam.fieldOfView = 64f;
                cam.nearClipPlane = 0.04f;
                cam.farClipPlane = 60f;
                cam.targetTexture = rt;

                (string fileName, Vector3 pos, Vector3 lookAt)[] shots =
                {
                    ("verify_0715_01_lower_portal_entry.png",     new Vector3(-10.75f, LowerFloorY + 1.58f, 27.90f), new Vector3(-13.20f, LowerFloorY + 1.95f, 32.50f)),
                    ("verify_0715_02_flight1_ascent.png",         new Vector3(-10.55f, LowerFloorY + 1.56f, 32.90f), new Vector3(-14.80f, IntermediateLandingY + 0.90f, 32.60f)),
                    ("verify_0715_03_midlanding_turn_flight2.png",new Vector3(-15.20f, IntermediateLandingY + 1.56f, 31.10f), new Vector3(-10.60f, UpperLandingY + 0.70f, 30.94f)),
                    ("verify_0715_04_upper_landing_shell.png",    new Vector3(-11.45f, UpperLandingY + 1.56f, 30.94f), new Vector3(-9.75f, UpperLandingY + 1.25f, 32.20f)),
                    ("verify_0715_05_upper_looking_down.png",     new Vector3(-10.30f, UpperLandingY + 1.56f, 32.60f), new Vector3(-14.60f, IntermediateLandingY + 0.50f, 31.40f))
                };

                foreach (var shot in shots)
                {
                    cam.transform.position = shot.pos;
                    cam.transform.LookAt(shot.lookAt, Vector3.up);
                    cam.Render();

                    RenderTexture.active = rt;
                    readTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    readTex.Apply();
                    RenderTexture.active = null;

                    string fullFile = Path.Combine(outDir, shot.fileName);
                    File.WriteAllBytes(fullFile, readTex.EncodeToPNG());
                    Debug.Log($"[NorthwestServiceStaircaseBuilder] Rendered 07.15 verification view: {fullFile}");
                }
            }
            finally
            {
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(camGo);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(readTex);

                RenderSettings.skybox = prevSkybox;
                RenderSettings.ambientMode = prevAmbMode;
                RenderSettings.ambientLight = prevAmbLight;
                RenderSettings.fog = prevFog;
                RenderSettings.fogMode = prevFogMode;
                RenderSettings.fogColor = prevFogColor;
                RenderSettings.fogDensity = prevFogDensity;
            }
        }
    }
}
