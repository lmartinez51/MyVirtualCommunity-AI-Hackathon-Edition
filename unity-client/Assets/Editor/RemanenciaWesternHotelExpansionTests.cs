using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public class RemanenciaWesternHotelExpansionTests
    {
        private const string ScenePath = BackroomsLevel1Builder.ScenePath;

        [Test]
        public void WesternExpansion_HierarchyLightsClearancesAndProtectedContentPreserved()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "Failed to open BackroomsLevel1Scene.");
            Physics.SyncTransforms();

            GameObject root = GameObject.Find("BackroomsLevel1_Root");
            Assert.IsNotNull(root, "BackroomsLevel1_Root missing.");
            Transform shell = root.transform.Find("Backrooms_Architecture");
            Assert.IsNotNull(shell, "Backrooms_Architecture missing.");

            Assert.IsTrue(WestServiceAnnexBuilder.VerifyStructurePresent(shell),
                "Hotel_WestServiceAnnex structure missing or incomplete.");
            Assert.IsTrue(WestUpperGuestWingBuilder.VerifyStructurePresent(shell),
                "Hotel_WestUpperGuestWing structure missing or incomplete.");

            // Protected landmark & narrative objects must remain intact
            GameObject surveil = GameObject.Find("Housekeeping_SurveillanceConsole");
            Assert.IsNotNull(surveil, "Housekeeping_SurveillanceConsole must be preserved.");
            Assert.Less(Vector3.Distance(surveil.transform.position, new Vector3(-15.48f, -49.62f, 15.00f)), 0.05f,
                "Housekeeping_SurveillanceConsole moved unexpectedly.");

            GameObject cctv = GameObject.Find("RealityBridge_CctvPhotoFrame");
            Assert.IsNotNull(cctv, "RealityBridge_CctvPhotoFrame must be preserved.");
            Assert.Less(Vector3.Distance(cctv.transform.position, new Vector3(-15.8475f, -48.50f, 15.00f)), 0.05f,
                "RealityBridge_CctvPhotoFrame moved unexpectedly.");

            Assert.IsNotNull(GameObject.Find("NorthWing_FutureAnchor_WestFrameS"), "FutureAnchor WestFrameS missing.");
            Assert.IsNotNull(GameObject.Find("NorthWing_FutureAnchor_WestFrameN"), "FutureAnchor WestFrameN missing.");
            Assert.IsNotNull(GameObject.Find("NorthWing_FutureAnchor_WestFrameTop"), "FutureAnchor WestFrameTop missing.");
            Assert.IsNotNull(GameObject.Find("Hotel_CourtyardLightwellOverlook"), "Hotel_CourtyardLightwellOverlook missing.");
            Assert.IsNotNull(GameObject.Find("ElRiman_AbandonedLeftShoe"), "ElRiman_AbandonedLeftShoe must be preserved.");

            // Strict 18-light scene budget with LightShadows.None
            Light[] allLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(18, allLights.Length, $"Expected exact 18 lights, found {allLights.Length}.");
            for (int i = 0; i < allLights.Length; i++)
            {
                Assert.AreEqual(LightShadows.None, allLights[i].shadows, $"Light {allLights[i].name} must have LightShadows.None.");
            }

            Transform annexRoot = shell.Find(WestServiceAnnexBuilder.RootName);
            Transform upperWingRoot = shell.Find(WestUpperGuestWingBuilder.RootName);
            Assert.IsNotNull(annexRoot);
            Assert.IsNotNull(upperWingRoot);

            Assert.AreEqual(0, annexRoot.GetComponentsInChildren<Light>(true).Length, "Hotel_WestServiceAnnex must add 0 Light components.");
            Assert.AreEqual(0, upperWingRoot.GetComponentsInChildren<Light>(true).Length, "Hotel_WestUpperGuestWing must add 0 Light components.");
            Assert.AreEqual(0, annexRoot.GetComponentsInChildren<MonoBehaviour>(true).Length, "Hotel_WestServiceAnnex must add 0 MonoBehaviours.");
            Assert.AreEqual(0, upperWingRoot.GetComponentsInChildren<MonoBehaviour>(true).Length, "Hotel_WestUpperGuestWing must add 0 MonoBehaviours.");

            // Verify West Mechanical reserve (Z <= 4.8m) untouched by Annex
            foreach (Renderer r in annexRoot.GetComponentsInChildren<Renderer>(true))
            {
                Assert.GreaterOrEqual(r.bounds.min.z, 12.70f,
                    $"WestServiceAnnex object {r.name} encroaches toward West Mechanical reserve (minZ={r.bounds.min.z:F3}).");
            }

            // Verify >= 0.480 m clearance around NorthWing_Lightwell_SkylightCap & zero overlap with lower ceilings
            GameObject skylightCap = GameObject.Find("NorthWing_Lightwell_SkylightCap");
            Assert.IsNotNull(skylightCap, "NorthWing_Lightwell_SkylightCap missing.");
            Bounds capBounds = skylightCap.GetComponent<Renderer>().bounds;
            float capMinX = capBounds.min.x;
            float capMaxX = capBounds.max.x;
            float capMinZ = capBounds.min.z;
            float capMaxZ = capBounds.max.z;

            foreach (Renderer r in upperWingRoot.GetComponentsInChildren<Renderer>(true))
            {
                Bounds b = r.bounds;
                Assert.GreaterOrEqual(b.min.y, -46.942f,
                    $"Upper wing object {r.name} drops into lower ceiling stratum (minY={b.min.y:F3}).");

                float dx = Mathf.Max(0f, Mathf.Max(capMinX - b.max.x, b.min.x - capMaxX));
                float dz = Mathf.Max(0f, Mathf.Max(capMinZ - b.max.z, b.min.z - capMaxZ));
                float xzDist = Mathf.Sqrt(dx * dx + dz * dz);
                Assert.GreaterOrEqual(xzDist, 0.479f,
                    $"Upper wing object {r.name} violates 0.480m Lightwell SkylightCap clearance (XZ dist={xzDist:F3}m).");
            }

            // Sealed Future Room 205 Bay must remain solid
            Assert.IsTrue(Physics.Linecast(new Vector3(-10.50f, -45.00f, 18.80f), new Vector3(-8.50f, -45.00f, 18.80f), ~0, QueryTriggerInteraction.Ignore),
                "Sealed Future Room 205 Bay on West Upper East wall must remain closed.");
        }

        [Test]
        public void WesternExpansion_ModuleA_ServiceAnnex_FullCharacterControllerTraversal()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            Physics.SyncTransforms();

            // Check Utility Portal clear doorway & headroom
            Assert.IsFalse(Physics.Linecast(new Vector3(-14.80f, -48.60f, 20.70f), new Vector3(-17.20f, -48.60f, 20.70f), ~0, QueryTriggerInteraction.Ignore),
                "Utility -> West Service Annex portal must be open.");
            Assert.IsTrue(SampleFloorAndHeadroom(-20.50f, 20.70f, -50.000f, 0.02f, out _, out float corrHr),
                "Missing floor/ceiling at West Annex Spine junction.");
            Assert.GreaterOrEqual(corrHr, 2.30f, $"Spine headroom too low ({corrHr:F2}m).");

            // Continuous player traversal from Utility Room through every Module A bay and back
            Vector3[] waypoints =
            {
                new Vector3(-14.60f, -50.00f, 20.70f), // Inside Utility Room
                new Vector3(-16.00f, -50.00f, 20.70f), // West Anchor Portal
                new Vector3(-20.50f, -50.00f, 20.70f), // Spine Corridor center
                // SE Maintenance Workshop
                new Vector3(-20.50f, -50.00f, 16.90f),
                new Vector3(-17.80f, -50.00f, 16.90f),
                new Vector3(-17.80f, -50.00f, 18.20f),
                new Vector3(-17.80f, -50.00f, 16.90f),
                new Vector3(-20.50f, -50.00f, 16.90f),
                // NE Supply / Equipment Storage
                new Vector3(-20.50f, -50.00f, 24.30f),
                new Vector3(-17.80f, -50.00f, 24.30f),
                new Vector3(-18.20f, -50.00f, 27.00f),
                new Vector3(-17.80f, -50.00f, 24.30f),
                new Vector3(-20.50f, -50.00f, 24.30f),
                // NW Electrical / Mechanical Support
                new Vector3(-23.60f, -50.00f, 24.30f),
                new Vector3(-23.60f, -50.00f, 26.80f),
                new Vector3(-23.60f, -50.00f, 24.30f),
                new Vector3(-20.50f, -50.00f, 24.30f),
                // SW Unfinished Secondary Construction Bay
                new Vector3(-20.50f, -50.00f, 17.60f),
                new Vector3(-23.10f, -50.00f, 17.60f),
                new Vector3(-23.10f, -50.00f, 14.80f),
                new Vector3(-23.10f, -50.00f, 17.60f),
                new Vector3(-20.50f, -50.00f, 17.60f),
                // Return to Spine & exit to Utility Room
                new Vector3(-20.50f, -50.00f, 20.70f),
                new Vector3(-14.60f, -50.00f, 20.70f),
            };

            AssertWalkablePolyline(waypoints, "Module A West Service Annex", expectedFloorY: -50.000f, floorTolerance: 0.05f);
        }

        [Test]
        public void WesternExpansion_ModuleB_UpperGuestWingAndReversibleLoop_FullCharacterControllerTraversal()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            Physics.SyncTransforms();

            // Check both loop connection portals are physically open
            Assert.IsFalse(Physics.Linecast(new Vector3(-10.70f, -45.00f, 29.80f), new Vector3(-10.70f, -45.00f, 27.60f), ~0, QueryTriggerInteraction.Ignore),
                "NW Staircase Upper Landing South portal must be open.");
            Assert.IsFalse(Physics.Linecast(new Vector3(4.50f, -45.00f, 16.00f), new Vector3(7.40f, -45.00f, 16.00f), ~0, QueryTriggerInteraction.Ignore),
                "Transverse Connector East portal to Upper Elevator Approach must be open.");

            // Check headroom in rooms & transverse connector
            Vector3[] headroomChecks =
            {
                new Vector3(-10.50f, -46.40f, 27.50f),
                new Vector3(-14.00f, -46.40f, 26.75f), // Room 201
                new Vector3(-14.00f, -46.40f, 22.25f), // Room 202
                new Vector3(-14.00f, -46.40f, 17.75f), // Room 203
                new Vector3(-7.60f, -46.40f, 22.95f),  // Room 204
                new Vector3(-7.60f, -46.40f, 26.95f),  // Support Room
                new Vector3(-1.80f, -46.40f, 16.00f),  // Transverse Connector
            };
            for (int i = 0; i < headroomChecks.Length; i++)
            {
                Vector3 p = headroomChecks[i];
                Assert.IsTrue(SampleFloorAndHeadroom(p.x, p.z, -46.400f, 0.03f, out _, out float hr),
                    $"Missing upper floor/ceiling at ({p.x:F2}, {p.z:F2}).");
                Assert.GreaterOrEqual(hr, 2.35f, $"Upper headroom too low ({hr:F2}m) at ({p.x:F2}, {p.z:F2}).");
            }

            // 1. Traverse all 4 guest rooms (201-204) + Support Room + full Counter-Clockwise Loop back to NW Stair Landing
            Vector3[] loopAndRoomsWaypoints =
            {
                new Vector3(-10.70f, -46.40f, 30.80f), // NW Stair Upper Landing
                new Vector3(-10.50f, -46.40f, 26.95f), // Through Stair Portal into West Upper Corridor
                // Support Room
                new Vector3(-7.60f, -46.40f, 26.95f),
                new Vector3(-10.50f, -46.40f, 26.95f),
                // Guest Room 201
                new Vector3(-10.50f, -46.40f, 26.75f),
                new Vector3(-14.30f, -46.40f, 26.75f),
                new Vector3(-10.50f, -46.40f, 26.75f),
                // Guest Room 204
                new Vector3(-10.50f, -46.40f, 22.95f),
                new Vector3(-7.50f, -46.40f, 22.95f),
                new Vector3(-10.50f, -46.40f, 22.95f),
                // Guest Room 202
                new Vector3(-10.50f, -46.40f, 22.25f),
                new Vector3(-14.30f, -46.40f, 22.25f),
                new Vector3(-10.50f, -46.40f, 22.25f),
                // Guest Room 203
                new Vector3(-10.50f, -46.40f, 17.75f),
                new Vector3(-14.30f, -46.40f, 17.75f),
                new Vector3(-10.50f, -46.40f, 17.75f),
                // Transverse Connector South -> East -> Upper Elevator East Corridor -> North -> Gallery -> NW Stair Landing
                new Vector3(-10.50f, -46.40f, 16.00f),
                new Vector3(0.00f, -46.40f, 16.00f),
                new Vector3(7.20f, -46.40f, 16.00f),
                new Vector3(7.20f, -46.40f, 31.30f),
                new Vector3(-10.70f, -46.40f, 30.80f),
            };
            // floorTolerance 0.05f: the CharacterController rests at floorY + skinWidth
            // (0.04), so a 0.04 tolerance sits exactly on the boundary and the strict
            // Assert.Less rejects it. 0.05 gives 1 cm of margin and still catches real
            // floor errors (a missing floor, a 6 cm step, or a wrong floor level).
            AssertWalkablePolyline(loopAndRoomsWaypoints, "Module B Rooms + Upper Loop (CCW)", expectedFloorY: -46.400f, floorTolerance: 0.05f);

            // 2. Verify full Reverse Direction Loop (CW): NW Landing -> Gallery East -> East Corridor South -> Connector West -> West Corridor North -> NW Landing
            Vector3[] reverseLoopWaypoints =
            {
                new Vector3(-10.70f, -46.40f, 30.80f),
                new Vector3(7.20f, -46.40f, 31.30f),
                new Vector3(7.20f, -46.40f, 16.00f),
                new Vector3(-10.50f, -46.40f, 16.00f),
                new Vector3(-10.50f, -46.40f, 26.95f),
                new Vector3(-10.70f, -46.40f, 30.80f),
            };
            AssertWalkablePolyline(reverseLoopWaypoints, "Module B Reverse Upper Loop (CW)", expectedFloorY: -46.400f, floorTolerance: 0.05f);
        }

        [Test]
        public void WesternExpansion_BuildersAreIdempotent()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject root = GameObject.Find("BackroomsLevel1_Root");
            Transform shell = root.transform.Find("Backrooms_Architecture");
            Transform annexBefore = shell.Find(WestServiceAnnexBuilder.RootName);
            Transform wingBefore = shell.Find(WestUpperGuestWingBuilder.RootName);

            int annexChildCount = annexBefore.GetComponentsInChildren<Transform>(true).Length;
            int wingChildCount = wingBefore.GetComponentsInChildren<Transform>(true).Length;
            int lightCountBefore = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

            // Run both migrations a second time without duplicating children or adding lights
            WestServiceAnnexBuilder.MigrateWestServiceAnnexInOpenScene(scene);
            WestUpperGuestWingBuilder.MigrateWestUpperGuestWingInOpenScene(scene);

            int annexChildCountAfter = shell.Find(WestServiceAnnexBuilder.RootName).GetComponentsInChildren<Transform>(true).Length;
            int wingChildCountAfter = shell.Find(WestUpperGuestWingBuilder.RootName).GetComponentsInChildren<Transform>(true).Length;
            int lightCountAfter = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

            Assert.AreEqual(annexChildCount, annexChildCountAfter, "WestServiceAnnexBuilder must be strictly idempotent.");
            Assert.AreEqual(wingChildCount, wingChildCountAfter, "WestUpperGuestWingBuilder must be strictly idempotent.");
            Assert.AreEqual(lightCountBefore, lightCountAfter, "Idempotent re-run must not alter total scene lights.");
        }

        [Test]
        public void WesternExpansion_CriticalMaterialsRetainEmissionBlendingAndQueues()
        {
            string[] emissiveMatPaths =
            {
                BackroomsLevel1Builder.UtilityWarmOnMatPath,
                BackroomsLevel1Builder.FluorOnMatPath,
                BackroomsLevel1Builder.ElevatorCallButtonLitMatPath,
                BackroomsLevel1Builder.ElevatorIndicatorActiveMatPath,
                BackroomsLevel1Builder.ElevatorIndicatorSinServicioMatPath,
                BackroomsLevel1Builder.LightwellDiffuserMatPath,
                BackroomsLevel1Builder.ThresholdOvercastMatPath,
                "Assets/Settings/West_SecretVault_SafeLedAmber.mat",
            };

            foreach (string path in emissiveMatPaths)
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                Assert.IsNotNull(mat, $"Expected critical emissive material at '{path}'.");
                Assert.IsTrue(mat.IsKeywordEnabled("_EMISSION"),
                    $"Material '{mat.name}' lost _EMISSION keyword.");
                if (mat.HasProperty("_EmissionColor"))
                {
                    Color ec = mat.GetColor("_EmissionColor");
                    Assert.Greater(ec.r + ec.g + ec.b, 0.01f,
                        $"Material '{mat.name}' has unexpectedly black _EmissionColor ({ec}).");
                }
            }

            Material safetyGlass = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.OverlookSafetyGlassMatPath);
            Assert.IsNotNull(safetyGlass);
            Assert.IsFalse(safetyGlass.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON"),
                "Remanencia_Level0_OverlookSafetyGlass must preserve straight Alpha blending, not premultiply.");
            Assert.AreEqual(5, Mathf.RoundToInt(safetyGlass.GetFloat("_SrcBlend")),
                "Remanencia_Level0_OverlookSafetyGlass _SrcBlend must remain 5 (SrcAlpha).");
            Assert.AreEqual(10, Mathf.RoundToInt(safetyGlass.GetFloat("_DstBlend")),
                "Remanencia_Level0_OverlookSafetyGlass _DstBlend must remain 10 (OneMinusSrcAlpha).");

            var expectedQueues = new Dictionary<string, int>
            {
                { BackroomsLevel1Builder.EcologyMyceliumMatPath, 3005 },
                { BackroomsLevel1Builder.DampStainFloorPoolMatPath, 3001 },
                { BackroomsLevel1Builder.DampStainWallRunoffMatPath, 3001 },
                { BackroomsLevel1Builder.AnomalyMineralJointMatPath, 3002 },
                { BackroomsLevel1Builder.AnomalySurfaceStainMatPath, 3001 },
                { BackroomsLevel1Builder.ElevatorPitStainMatPath, 3001 },
            };
            foreach (var kv in expectedQueues)
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(kv.Key);
                Assert.IsNotNull(mat, $"Expected queue-sensitive material at '{kv.Key}'.");
                Assert.AreEqual(kv.Value, mat.renderQueue,
                    $"Material '{mat.name}' renderQueue drifted (expected {kv.Value}, got {mat.renderQueue}).");
            }
        }

        [Test]
        public void WesternExpansion_NoCoplanarFloorThresholdOverlaps()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            Physics.SyncTransforms();

            GameObject root = GameObject.Find("BackroomsLevel1_Root");
            Transform shell = root.transform.Find("Backrooms_Architecture");
            Transform annexRoot = shell.Find(WestServiceAnnexBuilder.RootName);
            Transform upperWingRoot = shell.Find(WestUpperGuestWingBuilder.RootName);
            Assert.IsNotNull(annexRoot);
            Assert.IsNotNull(upperWingRoot);

            // Verify zero duplicate *_SubfloorKick meshes exist where a continuous floor slab already spans
            Transform roomsGroup = upperWingRoot.Find("WestUpper_GuestRooms_201_204");
            Transform supportGroup = upperWingRoot.Find("WestUpper_SupportRoom");
            Transform eastPortalGroup = upperWingRoot.Find("WestUpper_EastCorrPortal");
            Assert.IsNotNull(roomsGroup);
            Assert.IsNotNull(supportGroup);
            Assert.IsNotNull(eastPortalGroup);
            foreach (Transform g in new[] { roomsGroup, supportGroup, eastPortalGroup })
            {
                foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                {
                    Assert.IsFalse(t.name.EndsWith("_SubfloorKick"),
                        $"Duplicate coplanar subfloor kick '{t.name}' must not exist over continuous upper slab.");
                }
            }

            // Verify zero coplanar XZ-overlapping floor/threshold surfaces (|deltaY| < 0.002 m) on both floors
            var upperFloors = new List<Renderer>();
            upperFloors.AddRange(upperWingRoot.GetComponentsInChildren<Renderer>(true));
            GameObject stairFloor = GameObject.Find("NWStair_UpperLanding_FloorSlab");
            GameObject eastFloor = GameObject.Find("UpperElev_EastCorr_FloorSlab");
            if (stairFloor != null) upperFloors.Add(stairFloor.GetComponent<Renderer>());
            if (eastFloor != null) upperFloors.Add(eastFloor.GetComponent<Renderer>());
            AssertNoCoplanarTopSurfaces(upperFloors, targetY: -46.400f, label: "Upper Floor");

            var groundFloors = new List<Renderer>();
            groundFloors.AddRange(annexRoot.GetComponentsInChildren<Renderer>(true));
            GameObject northWingFloor = GameObject.Find("NorthWing_FloorSlab");
            if (northWingFloor != null) groundFloors.Add(northWingFloor.GetComponent<Renderer>());
            AssertNoCoplanarTopSurfaces(groundFloors, targetY: -50.000f, label: "Ground Floor");
        }

        [Test]
        public void WesternExpansion_RoomNumberingAndSignageAreUniqueAndComplete()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            // Build complete scene-wide name-to-Transform index so duplicate GameObjects sharing a name are caught
            var nameIndex = new Dictionary<string, List<Transform>>();
            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                foreach (Transform t in rootGo.GetComponentsInChildren<Transform>(true))
                {
                    if (!nameIndex.TryGetValue(t.name, out List<Transform> list))
                    {
                        list = new List<Transform>();
                        nameIndex[t.name] = list;
                    }
                    list.Add(t);
                }
            }

            // 1. All canonical guest room numbers exist exactly once (101-110, 111-B, 201-204); Future Room 205 has no plaque
            string[] expectedPlaques =
            {
                "Hotel_Room101_CorridorWall_RoomPlaque",
                "Hotel_Room102_CorridorWall_RoomPlaque",
                "Hotel_Room103_CorridorWall_RoomPlaque",
                "Hotel_Room104_CorridorWall_RoomPlaque",
                "Hotel_Room105_CorridorWall_RoomPlaque",
                "Hotel_Room106_CorridorWall_RoomPlaque",
                "Hotel_Room107_CorridorWall_RoomPlaque",
                "Hotel_Room108_CorridorWall_RoomPlaque",
                "Hotel_Room109_CorridorWall_RoomPlaque",
                "Hotel_Room110_CorridorWall_RoomPlaque",
                "Room111B_Plaque_111B",
                "WestUpper_Room201_RoomPlaque",
                "WestUpper_Room202_RoomPlaque",
                "WestUpper_Room203_RoomPlaque",
                "WestUpper_Room204_RoomPlaque",
            };
            var allowedPlaqueNames = new HashSet<string>(expectedPlaques);
            foreach (string plaqueName in expectedPlaques)
            {
                Assert.IsTrue(nameIndex.TryGetValue(plaqueName, out List<Transform> matches) && matches.Count == 1,
                    $"Expected exactly 1 instance of guest room plaque '{plaqueName}', found {(matches != null ? matches.Count : 0)}.");
                Transform t = matches[0];
                Assert.IsNull(t.GetComponent<Collider>(), $"Room plaque '{plaqueName}' must not have a collider.");
                Assert.Greater(Vector3.Dot(t.up, Vector3.up), 0.99f, $"Plaque '{plaqueName}' must be upright.");
                Renderer mr = t.GetComponent<Renderer>();
                Assert.IsNotNull(mr);
                Assert.IsNotNull(mr.sharedMaterial);
                Assert.IsNotNull(mr.sharedMaterial.mainTexture, $"Plaque '{plaqueName}' material missing texture.");
            }

            // Ensure no unexpected or duplicate RoomPlaque objects exist anywhere in the scene
            foreach (var kv in nameIndex)
            {
                if (kv.Key.IndexOf("RoomPlaque", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Assert.IsTrue(allowedPlaqueNames.Contains(kv.Key),
                        $"Unexpected room plaque '{kv.Key}' found in scene (not in authoritative inventory).");
                }
            }
            Assert.IsFalse(nameIndex.ContainsKey("WestUpper_Room205_RoomPlaque"),
                "Reserved Future Room 205 Bay must remain unnumbered.");
            Assert.IsTrue(nameIndex.ContainsKey("WestUpper_FutureRoom205Bay_SealedFrame_Header"),
                "Reserved Future Room 205 Bay sealed frame must remain present.");

            // 2. Every inventory entry requiring physical signage references a unique, valid scene object
            string[] existingLegacySigns =
            {
                "Hotel_Sign_EntranceMarquee",
                "Hotel_Sign_ReceptionBackdrop",
                "Hotel_Sign_ElevatorsHeader",
                "Hotel_Sign_GuestRoomsWayfinding",
                "Hotel_Sign_ServiceWing",
                "Hotel_Sign_SWMaintenance",
                "Hotel_NorthCorridor_PublicDirectory",
                "Room111B_NorthCorridorDirectory",
                "Hotel_Sign_SurveillanceRoom",
            };
            foreach (string legacySign in existingLegacySigns)
            {
                Assert.IsTrue(nameIndex.TryGetValue(legacySign, out List<Transform> matches) && matches.Count == 1,
                    $"Expected exactly 1 instance of existing inventory sign '{legacySign}', found {(matches != null ? matches.Count : 0)}.");
                Transform s = matches[0];
                Assert.IsNull(s.GetComponent<Collider>(), $"Sign '{legacySign}' must not block movement.");
                Assert.Greater(Vector3.Dot(s.up, Vector3.up), 0.99f, $"Sign '{legacySign}' must be upright.");
                Renderer mr = s.GetComponentInChildren<Renderer>(true);
                Assert.IsNotNull(mr?.sharedMaterial?.mainTexture, $"Sign '{legacySign}' missing readable texture.");
            }

            string[] groundSigns =
            {
                "Hotel_Sign_BanquetHall",
                "Hotel_Sign_HousekeepingUtility",
                "Hotel_Sign_HousekeepingLinen",
                "Hotel_Sign_NWServiceStaircase",
                "WestAnnex_Sign_EntryPortal",
                "WestAnnex_Sign_MaintenanceWorkshop",
                "WestAnnex_Sign_SupplyStorage",
                "WestAnnex_Sign_ElectricalMechanical",
                "WestAnnex_Sign_UnfinishedBay",
            };
            Transform annexSignGroup = GameObject.Find(WestServiceAnnexBuilder.RootName)?.transform.Find("WestAnnex_Signage");
            Assert.IsNotNull(annexSignGroup, "WestAnnex_Signage subgroup missing.");
            foreach (string signName in groundSigns)
            {
                Assert.IsTrue(nameIndex.TryGetValue(signName, out List<Transform> matches) && matches.Count == 1,
                    $"Expected exactly 1 instance of Ground-Floor sign '{signName}', found {(matches != null ? matches.Count : 0)}.");
                Transform s = matches[0];
                Assert.AreEqual(annexSignGroup, s.parent, $"Ground-Floor sign '{signName}' must live under WestAnnex_Signage.");
                Assert.IsNull(s.GetComponent<Collider>(), $"Sign '{signName}' must not block movement.");
                Assert.Greater(Vector3.Dot(s.up, Vector3.up), 0.99f, $"Sign '{signName}' must be upright.");
                Renderer mr = s.GetComponent<Renderer>();
                Assert.IsNotNull(mr?.sharedMaterial?.mainTexture, $"Sign '{signName}' missing readable texture.");
            }

            string[] upperSigns =
            {
                "WestUpper_Sign_StairToWestWing",
                "WestUpper_Sign_StairToNorthGallery",
                "WestUpper_Sign_SupportRoom",
                "WestUpper_Sign_LightwellOverlook",
                "WestUpper_Sign_NorthGalleryToElevators",
                "WestUpper_Sign_TransverseToElevators",
                "WestUpper_Sign_EastCorrToWestWing",
                "WestUpper_Sign_UpperElevatorsHeader",
            };
            Transform upperSignGroup = GameObject.Find(WestUpperGuestWingBuilder.RootName)?.transform.Find("WestUpper_Signage");
            Assert.IsNotNull(upperSignGroup, "WestUpper_Signage subgroup missing.");
            foreach (string signName in upperSigns)
            {
                Assert.IsTrue(nameIndex.TryGetValue(signName, out List<Transform> matches) && matches.Count == 1,
                    $"Expected exactly 1 instance of Upper-Floor sign '{signName}', found {(matches != null ? matches.Count : 0)}.");
                Transform s = matches[0];
                Assert.AreEqual(upperSignGroup, s.parent, $"Upper-Floor sign '{signName}' must live under WestUpper_Signage.");
                Assert.IsNull(s.GetComponent<Collider>(), $"Sign '{signName}' must not block movement.");
                Assert.Greater(Vector3.Dot(s.up, Vector3.up), 0.99f, $"Sign '{signName}' must be upright.");
                Renderer mr = s.GetComponent<Renderer>();
                Assert.IsNotNull(mr?.sharedMaterial?.mainTexture, $"Sign '{signName}' missing readable texture.");
            }
        }

        private static void AssertNoCoplanarTopSurfaces(List<Renderer> renderers, float targetY, string label)
        {
            var topSurfaces = new List<Renderer>();
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                Bounds b = r.bounds;
                if (b.size.y < 0.001f) continue;
                // Only surfaces whose top face sits at/near floor elevation (not vertical walls/columns extending high above)
                if (Mathf.Abs(b.max.y - targetY) <= 0.015f && b.size.y <= 0.50f)
                {
                    topSurfaces.Add(r);
                }
            }

            for (int i = 0; i < topSurfaces.Count; i++)
            {
                Bounds a = topSurfaces[i].bounds;
                for (int j = i + 1; j < topSurfaces.Count; j++)
                {
                    Bounds b = topSurfaces[j].bounds;
                    float overlapX = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
                    float overlapZ = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z);
                    if (overlapX > 0.02f && overlapZ > 0.02f)
                    {
                        float deltaTopY = Mathf.Abs(a.max.y - b.max.y);
                        Assert.GreaterOrEqual(deltaTopY, 0.002f,
                            $"{label} Z-fighting risk: '{topSurfaces[i].name}' (maxY={a.max.y:F4}) overlaps coplanarly in XZ ({overlapX:F2}x{overlapZ:F2}m) with '{topSurfaces[j].name}' (maxY={b.max.y:F4}).");
                    }
                }
            }
        }

        private static bool SampleFloorAndHeadroom(float x, float z, float expectedFloorY, float floorTol, out float hitFloorY, out float headroom)
        {
            hitFloorY = 0f;
            headroom = 0f;

            Vector3 origin = new Vector3(x, expectedFloorY + 1.20f, z);
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit floorHit, 2.50f, ~0, QueryTriggerInteraction.Ignore))
                return false;

            hitFloorY = floorHit.point.y;
            if (Mathf.Abs(hitFloorY - expectedFloorY) > floorTol)
                return false;

            if (Physics.Raycast(new Vector3(x, hitFloorY + 0.10f, z), Vector3.up, out RaycastHit ceilHit, 6.00f, ~0, QueryTriggerInteraction.Ignore))
            {
                headroom = ceilHit.point.y - hitFloorY;
                return true;
            }

            return false;
        }

        private static void AssertWalkablePolyline(Vector3[] waypoints, string label, float expectedFloorY, float floorTolerance)
        {
            GameObject dummy = new GameObject($"TempCC_{label}");
            CharacterController cc = dummy.AddComponent<CharacterController>();
            cc.height = 1.80f;
            cc.radius = 0.28f;
            cc.skinWidth = 0.04f;
            cc.slopeLimit = 45f;
            cc.stepOffset = 0.30f;
            cc.center = new Vector3(0f, 0.90f, 0f);
            dummy.transform.position = new Vector3(waypoints[0].x, expectedFloorY + 0.05f, waypoints[0].z);
            Physics.SyncTransforms();

            try
            {
                for (int w = 1; w < waypoints.Length; w++)
                {
                    Vector3 target = waypoints[w];
                    float stepLen = 0.14f;
                    Vector3 flatCur = new Vector3(dummy.transform.position.x, 0f, dummy.transform.position.z);
                    Vector3 flatTarget = new Vector3(target.x, 0f, target.z);
                    float totalDist = Vector3.Distance(flatCur, flatTarget);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(totalDist / stepLen) + 2);

                    for (int s = 0; s < steps; s++)
                    {
                        flatCur = new Vector3(dummy.transform.position.x, 0f, dummy.transform.position.z);
                        Vector3 toTarget = flatTarget - flatCur;
                        float rem = toTarget.magnitude;
                        if (rem < 0.08f) break;

                        Vector3 moveHoriz = toTarget.normalized * Mathf.Min(stepLen, rem);
                        cc.Move(moveHoriz + Vector3.down * 0.10f);
                    }

                    Vector3 endXZ = new Vector3(dummy.transform.position.x, 0f, dummy.transform.position.z);
                    float distLeft = Vector3.Distance(endXZ, flatTarget);
                    Assert.Less(distLeft, 0.15f,
                        $"{label} blocked between {waypoints[w - 1]} and {target}: stopped at {dummy.transform.position} (rem={distLeft:F2}m).");
                    Assert.Less(Mathf.Abs(dummy.transform.position.y - expectedFloorY), floorTolerance,
                        $"{label} unexpected elevation at {target}: y={dummy.transform.position.y:F3} (expected {expectedFloorY:F3}).");
                }
            }
            finally
            {
                Object.DestroyImmediate(dummy);
            }
        }
    }
}
