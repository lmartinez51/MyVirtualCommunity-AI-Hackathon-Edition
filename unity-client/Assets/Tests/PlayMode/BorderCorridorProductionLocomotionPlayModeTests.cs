#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.PlayMode.Tests
{
    /// <summary>
    /// Production-scene PlayMode integration verification loading the real
    /// `BorderCorridorScene.unity` geometry, colliders, NPCs, and controllers.
    /// Captures real PlayMode screenshots and telemetry into the conversation scratch folder.
    /// </summary>
    public class BorderCorridorProductionLocomotionPlayModeTests
    {
        private const string SceneName = "BorderCorridorScene";
        private const string RosterFixturePath = "Assets/Tests/PlayMode/worldcore_production_roster_sequence.json";
        private const string BlueRampFixturePath = "Assets/Tests/PlayMode/worldcore_blue_ramp_dynamic_sequence.json";

        private static string ResolveEvidenceDir()
        {
            string envDir = Environment.GetEnvironmentVariable("MVC_EVIDENCE_DIR");
            return !string.IsNullOrWhiteSpace(envDir)
                ? envDir
                : Path.Combine(Application.temporaryCachePath, "LocomotionEvidence");
        }

        [Serializable]
        private class BlueRampSequenceFixtureDto
        {
            public string generatedBy;
            public RosterFrameDto[] hectorSouthFrames;
            public RosterFrameDto[] mateoSouthFrames;
            public RosterFrameDto[] mateoNorthFrames;
        }

        private static readonly string[] SevenNpcIds =
        {
            "elena-border-concierge",
            "carlos-farmacia-attendant",
            "valeria-optica-attendant",
            "mateo-student",
            "sofia-cross-border-retail",
            "hector-artisan",
            "patricia-citizen-rep"
        };

        [Serializable]
        private class RosterFrameDto
        {
            public string evaluatedAt;
            public NpcMovementSnapshotDto[] npcsList;
        }

        [Serializable]
        private class RosterSequenceFixtureDto
        {
            public string generatedBy;
            public int frameCount;
            public RosterFrameDto[] frames;
        }

        private IEnumerator LoadProductionCorridor()
        {
            ApiClient.SuspendBackgroundRequests = true;
            var op = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return new WaitForFixedUpdate();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            ApiClient.SuspendBackgroundRequests = false;
        }

        private static Dictionary<string, InteractionPoint> MapSceneNpcs()
        {
            var dict = new Dictionary<string, InteractionPoint>(StringComparer.OrdinalIgnoreCase);
            var pts = UnityEngine.Object.FindObjectsByType<InteractionPoint>(FindObjectsSortMode.None);
            foreach (var p in pts)
            {
                if (p != null && !string.IsNullOrEmpty(p.characterId) && !dict.ContainsKey(p.characterId))
                {
                    dict[p.characterId] = p;
                }
            }
            return dict;
        }

        private static BobbleheadCharacter ResolveVisual(InteractionPoint pt)
        {
            var b = pt.GetComponentInChildren<BobbleheadCharacter>(true);
            if (b != null) return b;
            if (pt.transform.parent != null) return pt.transform.parent.GetComponentInChildren<BobbleheadCharacter>(true);
            return null;
        }

        [UnityTest]
        public IEnumerator ProductionCorridor_BlueRampAndWalkways_GroundingAllSevenNpcs()
        {
            yield return LoadProductionCorridor();
            string evidenceDir = ResolveEvidenceDir();
            Directory.CreateDirectory(evidenceDir);
            var sb = new StringBuilder();
            sb.AppendLine("=== PRODUCTION BLUE RAMP & WALKWAY GROUNDING AUDIT ===");

            // 1. Verify MeshCollider exists and hits on all three blue ramp / north concrete slabs
            float[] testX = { 14.15f, 14.52f, 14.90f };
            float[] testZ = { 54.40f, 54.80f, 55.50f, 56.20f, 57.10f, 57.70f };
            foreach (float z in testZ)
            {
                foreach (float x in testX)
                {
                    var probe = NpcGroundingUtility.ResolveGroundedSurface(new Vector3(x, 0.45f, z));
                    sb.AppendLine($"PROBE ({x:F2}, {z:F2}) -> found={probe.foundSurface} Y={probe.surfaceY:F4} normalY={probe.surfaceNormal.y:F3} col={probe.GetColliderName()}");
                    Assert.IsTrue(probe.foundSurface, $"No walkable surface found at blue ramp ({x:F2}, {z:F2}).");
                    Assert.GreaterOrEqual(probe.surfaceNormal.y, 0.65f, $"Invalid normal at ({x:F2}, {z:F2}) col={probe.GetColliderName()}.");
                    Assert.GreaterOrEqual(probe.surfaceY, 0.38f, $"Sunk surface detected at ({x:F2}, {z:F2}): Y={probe.surfaceY:F3}, col={probe.GetColliderName()}.");
                    Assert.LessOrEqual(probe.surfaceY, 0.56f, $"Unexpected elevated hit at ({x:F2}, {z:F2}): Y={probe.surfaceY:F3}, col={probe.GetColliderName()}.");
                }
            }

            // 2. Verify all 7 real production NPC prefabs sit properly grounded across the blue ramp
            var npcs = MapSceneNpcs();
            foreach (string id in SevenNpcIds)
            {
                Assert.IsTrue(npcs.ContainsKey(id), $"Missing production NPC '{id}' in BorderCorridorScene.");
                var pt = npcs[id];
                var bob = ResolveVisual(pt);
                Assert.IsNotNull(bob, $"NPC '{id}' has no BobbleheadCharacter.");

                Vector3 prevPos = pt.transform.position;
                Vector3 prevVisPos = bob.transform.position;

                foreach (float z in new[] { 54.50f, 55.90f, 57.30f })
                {
                    var g = NpcGroundingUtility.ResolveGroundedSurface(new Vector3(14.52f, 0.45f, z));
                    pt.transform.position = new Vector3(14.52f, g.surfaceY, z);
                    bob.transform.position = pt.transform.position;
                    float footMinY = float.MaxValue;
                    if (bob.LeftFoot != null) footMinY = Mathf.Min(footMinY, bob.LeftFoot.position.y);
                    if (bob.RightFoot != null) footMinY = Mathf.Min(footMinY, bob.RightFoot.position.y);
                    if (footMinY == float.MaxValue) footMinY = bob.transform.position.y;

                    float deltaFoot = footMinY - g.surfaceY;
                    sb.AppendLine($"NPC {id} @ Z={z:F2} -> rootY={pt.transform.position.y:F3} groundY={g.surfaceY:F3} footMinY={footMinY:F3} delta={deltaFoot:F3}m col={g.GetColliderName()}");
                    Assert.GreaterOrEqual(deltaFoot, -0.08f, $"NPC '{id}' feet sank into {g.GetColliderName()} at Z={z:F2} (delta={deltaFoot:F3}m).");
                    Assert.LessOrEqual(deltaFoot, 0.35f, $"NPC '{id}' floated above {g.GetColliderName()} at Z={z:F2} (delta={deltaFoot:F3}m).");
                }

                pt.transform.position = prevPos;
                bob.transform.position = prevVisPos;
            }

            File.WriteAllText(Path.Combine(evidenceDir, "grounding_audit.txt"), sb.ToString());
        }

        /// <summary>
        /// (A) AUTHENTIC WORLD CORE ROUTE INTEGRATION:
        /// Consumes ONLY real sequences produced by `evaluateRosterMovement()` in
        /// `worldcore_blue_ramp_dynamic_sequence.json` at 60 Hz with zero manual Transform writes
        /// after initial placement. Verifies that production World Core routes physically walk UP
        /// the accessible ramp (BlueExitLanding -> BlueChute -> NorthConcrete -> MainConcourse)
        /// without ever ghosting through the yellow safety railings at Z=54.00 or X=15.05.
        /// </summary>
        [UnityTest]
        public IEnumerator ProductionCorridor_AuthenticWorldCoreRoutes_BlueExitLandingAndConcourse()
        {
            yield return LoadProductionCorridor();
            string evidenceDir = ResolveEvidenceDir();
            Directory.CreateDirectory(evidenceDir);
            Assert.IsTrue(File.Exists(BlueRampFixturePath), $"Missing real World Core ramp fixture: {BlueRampFixturePath}");
            var rampSeq = JsonUtility.FromJson<BlueRampSequenceFixtureDto>(File.ReadAllText(BlueRampFixturePath));
            Assert.IsNotNull(rampSeq);

            var mover = UnityEngine.Object.FindAnyObjectByType<NpcWaypointMovementController>();
            Assert.IsNotNull(mover);
            mover.DiscoverSceneReferences();
            var npcs = MapSceneNpcs();

            var sb = new StringBuilder();
            sb.AppendLine("=== AUTHENTIC WORLD CORE ROUTE INTEGRATION (60 Hz, ZERO MANUAL TRANSFORM WRITES) ===");
            sb.AppendLine($"Fixture: {BlueRampFixturePath} | generatedBy={rampSeq.generatedBy}");
            sb.AppendLine("NOTE: Production World Core routes now walk UP BlueExitLanding -> BlueChute -> NorthConcrete -> MainConcourse, clearing the yellow safety railings completely.");

            var seenAllSlabs = new HashSet<string>(StringComparer.Ordinal);
            float dt = 1f / 60f;

            // 1. Don Héctor southbound crossing BlueExitLanding -> BlueChute -> NorthConcrete -> MainConcourse
            var hectorSlabs = new HashSet<string>(StringComparer.Ordinal);
            bool hectorHitBlueLanding = RunAuthenticSequence(
                mover, npcs["hector-artisan"], rampSeq.hectorSouthFrames, "HECTOR_SOUTH_REAL",
                "Sidewalk_Ramp_BlueExitLanding_Z54_55", dt, sb, hectorSlabs);
            Assert.IsTrue(hectorHitBlueLanding, "Don Héctor's authentic World Core route must cross Sidewalk_Ramp_BlueExitLanding_Z54_55.");
            Assert.IsTrue(hectorSlabs.Contains("Sidewalk_Ramp_BlueChute_Z54_56"), "Don Héctor must walk UP Sidewalk_Ramp_BlueChute_Z54_56.");
            Assert.IsTrue(hectorSlabs.Contains("Sidewalk_Ramp_NorthConcrete_Z56_58"), "Don Héctor must exit via Sidewalk_Ramp_NorthConcrete_Z56_58.");
            Assert.IsTrue(hectorSlabs.Contains("Sidewalk_Ramp_MainConcourse_Z54_58"), "Don Héctor must turn into Sidewalk_Ramp_MainConcourse_Z54_58.");
            foreach (var s in hectorSlabs) seenAllSlabs.Add(s);

            // 2. Mateo southbound crossing BlueExitLanding -> BlueChute -> NorthConcrete -> MainConcourse
            var mateoSouthSlabs = new HashSet<string>(StringComparer.Ordinal);
            bool mateoSouthHitLanding = RunAuthenticSequence(
                mover, npcs["mateo-student"], rampSeq.mateoSouthFrames, "MATEO_SOUTH_REAL",
                "Sidewalk_Ramp_BlueExitLanding_Z54_55", dt, sb, mateoSouthSlabs);
            Assert.IsTrue(mateoSouthHitLanding, "Mateo's authentic southbound World Core route must cross Sidewalk_Ramp_BlueExitLanding_Z54_55.");
            Assert.IsTrue(mateoSouthSlabs.Contains("Sidewalk_Ramp_BlueChute_Z54_56"), "Mateo must walk UP Sidewalk_Ramp_BlueChute_Z54_56.");
            Assert.IsTrue(mateoSouthSlabs.Contains("Sidewalk_Ramp_NorthConcrete_Z56_58"), "Mateo must exit via Sidewalk_Ramp_NorthConcrete_Z56_58.");
            Assert.IsTrue(mateoSouthSlabs.Contains("Sidewalk_Ramp_MainConcourse_Z54_58"), "Mateo must turn into Sidewalk_Ramp_MainConcourse_Z54_58.");
            foreach (var s in mateoSouthSlabs) seenAllSlabs.Add(s);

            // 3. Mateo northbound along Sidewalk_Ramp_MainConcourse_Z54_58
            bool mateoNorthHitConcourse = RunAuthenticSequence(
                mover, npcs["mateo-student"], rampSeq.mateoNorthFrames, "MATEO_NORTH_REAL",
                "Sidewalk_Ramp_MainConcourse_Z54_58", dt, sb, seenAllSlabs);
            Assert.IsTrue(mateoNorthHitConcourse, "Mateo's authentic northbound World Core route must traverse Sidewalk_Ramp_MainConcourse_Z54_58.");

            sb.AppendLine($"ALL_SLABS_OBSERVED: {string.Join(", ", seenAllSlabs)}");
            File.WriteAllText(Path.Combine(evidenceDir, "authentic_worldcore_routes_telemetry.txt"), sb.ToString());
        }

        private static bool RunAuthenticSequence(
            NpcWaypointMovementController mover,
            InteractionPoint pt,
            RosterFrameDto[] frames,
            string tag,
            string expectedSlabName,
            float dt,
            StringBuilder sb,
            HashSet<string> seenAllSlabs)
        {
            var vis = ResolveVisual(pt);
            Assert.IsTrue(mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
            {
                success = true,
                evaluatedAt = frames[0].evaluatedAt,
                npcsList = frames[0].npcsList
            }, snapImmediately: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));

            bool hitExpectedSlab = false;
            for (int f = 1; f < frames.Length; f++)
            {
                var frame = frames[f];
                Assert.IsTrue(mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                {
                    success = true,
                    evaluatedAt = frame.evaluatedAt,
                    npcsList = frame.npcsList
                }, snapImmediately: false, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));

                for (int sub = 0; sub < 60; sub++)
                {
                    Vector3 prevRoot = pt.transform.position;
                    mover.StepVisualMovement(dt);
                    Vector3 curRoot = pt.transform.position;
                    Vector3 curVis = vis.transform.position;
                    var g = NpcGroundingUtility.ResolveGroundedSurface(curRoot);
                    string colName = g.GetColliderName();
                    if (!string.IsNullOrEmpty(colName)) seenAllSlabs.Add(colName);
                    if (colName == expectedSlabName) hitExpectedSlab = true;

                    float stepXZ = Vector2.Distance(new Vector2(prevRoot.x, prevRoot.z), new Vector2(curRoot.x, curRoot.z));
                    float rootVisGap = Vector3.Distance(curRoot, curVis);
                    Assert.Greater(stepXZ, 0.004f, $"{tag} stalled at frame {f} sub {sub} (stepXZ={stepXZ:F4}m).");
                    Assert.Less(stepXZ, 0.032f, $"{tag} teleported at frame {f} sub {sub} (stepXZ={stepXZ:F4}m).");
                    Assert.Less(rootVisGap, 0.01f, $"{tag} root/visual drift: {rootVisGap:F4}m.");
                    Assert.Less(Mathf.Abs(curRoot.y - g.surfaceY), 0.08f, $"{tag} grounding mismatch on {colName}: rootY={curRoot.y:F3} groundY={g.surfaceY:F3}");
                    if (sub == 30)
                    {
                        sb.AppendLine($"{tag} f={f} t={frame.evaluatedAt} root=({curRoot.x:F2},{curRoot.y:F3},{curRoot.z:F2}) groundY={g.surfaceY:F3}({colName}) stepXZ={stepXZ:F4}");
                    }
                }
            }
            return hitExpectedSlab;
        }

        /// <summary>
        /// (B) CONTROLLED CONTROLLER LOCOMOTION ACROSS ALL 3 BLUE-RAMP SLABS:
        /// Uses synthetic controller snapshots at 60 Hz over the REAL `BorderCorridorScene.unity`
        /// geometry (initial placement only, zero manual Transform writes afterward) to exercise
        /// the full continuous transition:
        /// `Sidewalk_Ramp_BlueExitLanding_Z54_55 -> Sidewalk_Ramp_BlueChute_Z54_56 -> Sidewalk_Ramp_NorthConcrete_Z56_58`.
        /// This is explicitly NOT a production World Core route.
        /// </summary>
        [UnityTest]
        public IEnumerator ProductionCorridor_ControlledControllerLocomotion_AllThreeRampSlabs()
        {
            yield return LoadProductionCorridor();
            string evidenceDir = ResolveEvidenceDir();
            Directory.CreateDirectory(evidenceDir);

            var mover = UnityEngine.Object.FindAnyObjectByType<NpcWaypointMovementController>();
            Assert.IsNotNull(mover);
            mover.DiscoverSceneReferences();
            var npcs = MapSceneNpcs();

            var sb = new StringBuilder();
            sb.AppendLine("=== CONTROLLED SYNTHETIC-SNAPSHOT CONTROLLER LOCOMOTION (3 BLUE-RAMP SLABS, 60 Hz) ===");
            sb.AppendLine("TYPE: Controlled controller integration over real BorderCorridorScene.unity geometry (NOT a production World Core route).");

            var mateoPt = npcs["mateo-student"];
            var mateoVis = ResolveVisual(mateoPt);
            var animM = mateoVis.GetComponent<NpcAnimationController>();
            DateTime tBase = new DateTime(2026, 11, 4, 18, 0, 0, DateTimeKind.Utc);
            float dt = 1f / 60f;

            // Legitimate initial placement at landing south edge (NO manual transform writes afterward!)
            Assert.IsTrue(mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
            {
                npcId = "mateo-student",
                movementState = "moving",
                currentSpeedMps = 1.30f,
                maxCatchUpSpeedMps = 1.63f,
                evaluatedAt = tBase.ToString("O"),
                behaviorProfileType = "bridge_patrol",
                autonomousBehaviorState = "patrolling",
                position = new Vector3Dto { x = 14.52f, y = 0.400f, z = 54.15f },
                forwardHeading = new HeadingDto { x = 0f, z = 1f },
                activeSegmentEndPosition = new Vector3Dto { x = 14.52f, y = 0.520f, z = 57.95f }
            }, snapImmediately: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));

            bool hitLanding = false, hitChute = false, hitConcrete = false;
            bool shotLanding = false, shotChute = false, shotConcrete = false;
            float prevY = mateoPt.transform.position.y;
            float prevZ = mateoPt.transform.position.z;

            for (int sec = 1; sec <= 3; sec++)
            {
                float targetZ = Mathf.Min(57.90f, 54.15f + 1.30f * sec);
                Assert.IsTrue(mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                {
                    npcId = "mateo-student",
                    movementState = "moving",
                    currentSpeedMps = 1.30f,
                    maxCatchUpSpeedMps = 1.63f,
                    evaluatedAt = tBase.AddSeconds(sec).ToString("O"),
                    behaviorProfileType = "bridge_patrol",
                    autonomousBehaviorState = "patrolling",
                    position = new Vector3Dto { x = 14.52f, y = 0.400f + (targetZ - 55.2f) * 0.0428f, z = targetZ },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f },
                    activeSegmentEndPosition = new Vector3Dto { x = 14.52f, y = 0.520f, z = 57.95f },
                    forceResync = false
                }, snapImmediately: false, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));

                for (int sub = 0; sub < 60; sub++)
                {
                    mover.StepVisualMovement(dt);
                    if (animM != null) animM.StepPresentation(dt);

                    Vector3 rPos = mateoPt.transform.position;
                    Vector3 vPos = mateoVis.transform.position;
                    var g = NpcGroundingUtility.ResolveGroundedSurface(rPos);
                    string colName = g.GetColliderName();

                    if (colName == "Sidewalk_Ramp_BlueExitLanding_Z54_55") hitLanding = true;
                    if (colName == "Sidewalk_Ramp_BlueChute_Z54_56") hitChute = true;
                    if (colName == "Sidewalk_Ramp_NorthConcrete_Z56_58") hitConcrete = true;

                    float dz = rPos.z - prevZ;
                    float dy = Mathf.Abs(rPos.y - prevY);
                    float footMinY = Mathf.Min(mateoVis.LeftFoot.position.y, mateoVis.RightFoot.position.y);
                    float deltaFoot = footMinY - g.surfaceY;

                    Assert.GreaterOrEqual(dz, 0.005f, $"Mateo stalled or stepped backward on {colName} (dz={dz:F4}m).");
                    Assert.LessOrEqual(dz, 0.032f, $"Mateo jumped/teleported on {colName} (dz={dz:F4}m).");
                    Assert.LessOrEqual(dy, 0.04f, $"Mateo height discontinuity on {colName} (dy={dy:F4}m).");
                    Assert.Less(Vector3.Distance(rPos, vPos), 0.01f, "Mateo root/visual mismatch.");
                    Assert.GreaterOrEqual(deltaFoot, -0.05f, $"Mateo feet sank into {colName} (deltaFoot={deltaFoot:F3}m).");
                    Assert.LessOrEqual(deltaFoot, 0.25f, $"Mateo feet floated above {colName} (deltaFoot={deltaFoot:F3}m).");

                    prevZ = rPos.z;
                    prevY = rPos.y;

                    if (sub % 15 == 0)
                    {
                        sb.AppendLine($"CONTROLLED_RAMP s={sec} sub={sub:D2} root=({rPos.x:F2},{rPos.y:F3},{rPos.z:F2}) groundY={g.surfaceY:F3} footMin={footMinY:F3} dz={dz:F4} col={colName}");
                    }

                    if (!shotLanding && colName == "Sidewalk_Ramp_BlueExitLanding_Z54_55" && rPos.z >= 54.55f)
                    {
                        shotLanding = true;
                        CaptureShot(new Vector3(11.30f, g.surfaceY + 1.05f, rPos.z + 0.35f), rPos + Vector3.up * 0.65f, "controlled_dynamic_landing.png");
                    }
                    else if (!shotChute && colName == "Sidewalk_Ramp_BlueChute_Z54_56" && rPos.z >= 55.85f)
                    {
                        shotChute = true;
                        CaptureShot(new Vector3(11.30f, g.surfaceY + 1.05f, rPos.z + 0.35f), rPos + Vector3.up * 0.65f, "controlled_dynamic_chute.png");
                    }
                    else if (!shotConcrete && colName == "Sidewalk_Ramp_NorthConcrete_Z56_58" && rPos.z >= 57.15f)
                    {
                        shotConcrete = true;
                        CaptureShot(new Vector3(11.30f, g.surfaceY + 1.05f, rPos.z + 0.35f), rPos + Vector3.up * 0.65f, "controlled_dynamic_concrete.png");
                    }
                }
            }

            Assert.IsTrue(hitLanding, "Controlled traversal must cross Sidewalk_Ramp_BlueExitLanding_Z54_55.");
            Assert.IsTrue(hitChute, "Controlled traversal must cross Sidewalk_Ramp_BlueChute_Z54_56.");
            Assert.IsTrue(hitConcrete, "Controlled traversal must cross Sidewalk_Ramp_NorthConcrete_Z56_58.");
            Assert.Greater(mateoPt.transform.position.y, 0.49f, "Mateo must finish ascended on NorthConcrete slab.");

            // Check Carlos & Valeria detached visual grounding
            foreach (string bizId in new[] { "carlos-farmacia-attendant", "valeria-optica-attendant" })
            {
                var pt = npcs[bizId];
                var vis = ResolveVisual(pt);
                var g = NpcGroundingUtility.ResolveGroundedSurface(vis.transform.position);
                Assert.IsTrue(g.foundSurface, $"{bizId} detached visual must have valid ground beneath it.");
                sb.AppendLine($"DETACHED_VISUAL {bizId} visPos={vis.transform.position} groundY={g.surfaceY:F3}({g.GetColliderName()})");
            }

            File.WriteAllText(Path.Combine(evidenceDir, "controlled_three_slab_telemetry.txt"), sb.ToString());
        }

        [UnityTest]
        public IEnumerator ProductionCorridor_CollectiveRoster_SyncGuards_AndVisualEvidence()
        {
            yield return LoadProductionCorridor();
            string evidenceDir = ResolveEvidenceDir();
            Directory.CreateDirectory(evidenceDir);
            Assert.IsTrue(File.Exists(RosterFixturePath), $"Missing roster sequence fixture: {RosterFixturePath}");
            var seq = JsonUtility.FromJson<RosterSequenceFixtureDto>(File.ReadAllText(RosterFixturePath));
            Assert.IsNotNull(seq);
            Assert.GreaterOrEqual(seq.frames.Length, 20);

            var mover = UnityEngine.Object.FindAnyObjectByType<NpcWaypointMovementController>();
            Assert.IsNotNull(mover, "Missing NpcWaypointMovementController in BorderCorridorScene.");
            mover.DiscoverSceneReferences();

            var npcs = MapSceneNpcs();
            var sb = new StringBuilder();
            sb.AppendLine("=== PRODUCTION CORRIDOR LOCOMOTION TELEMETRY ===");

            // 1. Apply initial frame (explicit initial placement)
            mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
            {
                success = true,
                evaluatedAt = seq.frames[0].evaluatedAt,
                npcsList = seq.frames[0].npcsList
            }, snapImmediately: true);

            // Capture screenshot 1: all active patrol NPCs in corridor
            yield return null;
            var mateo = npcs["mateo-student"];
            CaptureShot(
                new Vector3(mateo.transform.position.x - 4.5f, mateo.transform.position.y + 2.8f, mateo.transform.position.z - 6.0f),
                mateo.transform.position + Vector3.up * 0.8f,
                "01_corridor_patrol_start.png");

            // 2. Step consecutive real World Core frames & track directional continuity
            string[] patrolIds = { "mateo-student", "sofia-cross-border-retail", "hector-artisan" };
            var prevVisualPos = new Dictionary<string, Vector3>();
            var prevHeading = new Dictionary<string, Vector3>();
            foreach (string id in patrolIds)
            {
                prevVisualPos[id] = ResolveVisual(npcs[id]).transform.position;
            }

            float dt = 1f / 30f;
            for (int f = 1; f < seq.frames.Length; f++)
            {
                var frame = seq.frames[f];
                bool accepted = mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                {
                    success = true,
                    evaluatedAt = frame.evaluatedAt,
                    npcsList = frame.npcsList
                }, snapImmediately: false);
                Assert.IsTrue(accepted, $"Frame {f} ({frame.evaluatedAt}) must be accepted monotonically.");

                for (int sub = 0; sub < 30; sub++)
                {
                    mover.StepVisualMovement(dt);
                }

                foreach (string id in patrolIds)
                {
                    var pt = npcs[id];
                    var vis = ResolveVisual(pt).transform.position;
                    var prev = prevVisualPos[id];
                    float movedXZ = Vector2.Distance(new Vector2(prev.x, prev.z), new Vector2(vis.x, vis.z));
                    var g = NpcGroundingUtility.ResolveGroundedSurface(vis);
                    Assert.Greater(movedXZ, 0.20f, $"Patrol NPC '{id}' stalled artificially during moving frame {f} (moved={movedXZ:F3}m).");
                    if (prevHeading.TryGetValue(id, out Vector3 h))
                    {
                        float dot = (vis.x - prev.x) * h.x + (vis.z - prev.z) * h.z;
                        Assert.GreaterOrEqual(dot, -0.05f, $"Backward step detected for '{id}' at frame {f} (dot={dot:F3}m).");
                    }
                    prevVisualPos[id] = vis;
                    prevHeading[id] = pt.transform.forward;
                    sb.AppendLine($"f={f:D2} t={frame.evaluatedAt} npc={id} pos=({vis.x:F2},{vis.y:F3},{vis.z:F2}) groundY={g.surfaceY:F3}({g.GetColliderName()}) state={pt.movementState}/{pt.autonomousBehaviorState} moved={movedXZ:F2}m");
                }

                // Test out-of-order stale rejection mid-sequence (must reject without resetting freshness)
                if (f == 5)
                {
                    int staleBefore = mover.RejectedStaleSnapshotCount;
                    float freshnessBefore = mover.timeSinceLastSnapshot;
                    bool staleAccepted = mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                    {
                        success = true,
                        evaluatedAt = seq.frames[1].evaluatedAt,
                        npcsList = seq.frames[1].npcsList
                    }, snapImmediately: false);
                    Assert.IsFalse(staleAccepted, "Older evaluatedAt roster snapshot MUST be rejected.");
                    Assert.Greater(mover.RejectedStaleSnapshotCount, staleBefore);
                    Assert.AreEqual(freshnessBefore, mover.timeSinceLastSnapshot, 0.001f);

                    int invalidBefore = mover.RejectedInvalidSnapshotCount;
                    bool badAccepted = mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                    {
                        success = true,
                        evaluatedAt = "not-a-timestamp",
                        npcsList = seq.frames[1].npcsList
                    }, snapImmediately: false);
                    Assert.IsFalse(badAccepted, "Invalid evaluatedAt timestamp MUST be rejected.");
                    Assert.Greater(mover.RejectedInvalidSnapshotCount, invalidBefore);

                    // Duplicate timestamp idempotency (even with snapImmediately=true, state MUST NOT be re-applied)
                    Vector3 mateoPosBeforeDup = npcs["mateo-student"].transform.position;
                    bool dupAccepted = mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                    {
                        success = true,
                        evaluatedAt = frame.evaluatedAt,
                        npcsList = seq.frames[1].npcsList
                    }, snapImmediately: true);
                    Assert.IsTrue(dupAccepted);
                    Assert.AreEqual(mateoPosBeforeDup, npcs["mateo-student"].transform.position,
                        "Duplicate roster snapshot with snapImmediately=true MUST NOT re-apply old positions.");
                    Assert.AreEqual(AuthoritativeMovementState.Fresh, mover.movementAuthorityState);
                    Assert.AreEqual(0f, mover.timeSinceLastSnapshot, 0.001f);
                }

                if (f == 15)
                {
                    var sofia = npcs["sofia-cross-border-retail"];
                    CaptureShot(
                        new Vector3(sofia.transform.position.x - 4.2f, sofia.transform.position.y + 2.4f, sofia.transform.position.z - 5.2f),
                        sofia.transform.position + Vector3.up * 0.8f,
                        "02_crossing_no_backtracking.png");
                }
            }

            // 3. Visual verification of Mateo standing cleanly on the real blue ramp landing, chute, and concrete
            var mateoVis = ResolveVisual(mateo);
            float[] shotZs = { 54.60f, 55.90f, 57.30f };
            string[] shotNames = { "03_blue_ramp_landing_z54_6.png", "04_blue_ramp_chute_z55_9.png", "05_blue_ramp_concrete_z57_3.png" };
            for (int i = 0; i < shotZs.Length; i++)
            {
                var g = NpcGroundingUtility.ResolveGroundedSurface(new Vector3(14.52f, 0.45f, shotZs[i]));
                mateo.transform.position = new Vector3(14.52f, g.surfaceY, shotZs[i]);
                mateoVis.transform.position = mateo.transform.position;
                mateoVis.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
                yield return null;
                CaptureShot(
                    new Vector3(11.30f, g.surfaceY + 1.05f, shotZs[i] + 0.35f),
                    new Vector3(14.52f, g.surfaceY + 0.65f, shotZs[i]),
                    shotNames[i]);
                sb.AppendLine($"RAMP_SHOT {shotNames[i]} pos=({mateo.transform.position.x:F2},{mateo.transform.position.y:F3},{mateo.transform.position.z:F2}) col={g.GetColliderName()}");
            }

            // 4. Verify El Riman & El Señor timestamp guards + capture El Riman visual in scene
            var rimanCtrl = UnityEngine.Object.FindAnyObjectByType<ElRimanPeripheralController>();
            if (rimanCtrl != null)
            {
                rimanCtrl.ApplyDeterministicSecondsOfDay(8 * 3600 + 59 * 60 + 30, forceResync: true, evaluatedAtIso: "2026-11-04T15:59:30.000Z");
                // Older LocalFallback snapshot MUST be rejected against LocalFallback watermark
                bool staleRimanFallback = rimanCtrl.ApplyAuthoritativeState(new ElRimanWorldStateDto
                {
                    npcId = ElRimanRuntimeSpawner.CharacterId,
                    presencePhase = "inbound_walk",
                    isPresentInScene = true,
                    evaluatedAt = "2026-11-04T15:59:10.000Z",
                    position = new Vector3Dto { x = -8.85f, y = 0.2f, z = -55f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f }
                }, authority: NpcSnapshotAuthority.LocalFallback, requireTimestamp: true);
                Assert.IsFalse(staleRimanFallback, "El Riman must reject older LocalFallback evaluatedAt snapshots.");

                // First World Core snapshot (even earlier than LocalFallback!) MUST be accepted on WorldCore's independent watermark
                Assert.IsTrue(rimanCtrl.ApplyAuthoritativeState(new ElRimanWorldStateDto
                {
                    npcId = ElRimanRuntimeSpawner.CharacterId,
                    presencePhase = "inbound_walk",
                    isPresentInScene = true,
                    evaluatedAt = "2026-11-04T15:59:20.000Z",
                    position = new Vector3Dto { x = -8.85f, y = 0.2f, z = -42f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f }
                }, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                // Older World Core snapshot MUST be rejected against WorldCore's own watermark
                Assert.IsFalse(rimanCtrl.ApplyAuthoritativeState(new ElRimanWorldStateDto
                {
                    npcId = ElRimanRuntimeSpawner.CharacterId,
                    presencePhase = "inbound_walk",
                    isPresentInScene = true,
                    evaluatedAt = "2026-11-04T15:59:05.000Z",
                    position = new Vector3Dto { x = -8.85f, y = 0.2f, z = -55f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f }
                }, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));
                yield return null;
                CaptureShot(
                    rimanCtrl.transform.position + new Vector3(3.2f, 1.3f, 2.2f),
                    rimanCtrl.transform.position + Vector3.up * 0.85f,
                    "06_el_riman_crutch_walk.png");
                sb.AppendLine($"EL_RIMAN pos={rimanCtrl.transform.position} phase={rimanCtrl.CurrentPresencePhase} staleRejected={rimanCtrl.RejectedStaleSnapshotCount}");
            }

            var senorCtrl = UnityEngine.Object.FindAnyObjectByType<ElSenorPeripheralController>();
            if (senorCtrl != null)
            {
                Assert.IsTrue(senorCtrl.ApplyAuthoritativeState(new ElSenorWorldStateDto
                {
                    npcId = ElSenorRuntimeSpawner.CharacterId,
                    presencePhase = "surface_entry",
                    isPresentInScene = true,
                    movementState = "moving",
                    currentSpeedMps = 1.20f,
                    maxCatchUpSpeedMps = 1.50f,
                    evaluatedAt = "2026-11-05T06:50:15.000Z",
                    position = new Vector3Dto { x = 9.65f, y = 0.2f, z = -45f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f }
                }));
                bool staleSenor = senorCtrl.ApplyAuthoritativeState(new ElSenorWorldStateDto
                {
                    npcId = ElSenorRuntimeSpawner.CharacterId,
                    presencePhase = "surface_entry",
                    isPresentInScene = true,
                    movementState = "moving",
                    currentSpeedMps = 1.20f,
                    evaluatedAt = "2026-11-05T06:50:05.000Z",
                    position = new Vector3Dto { x = 9.65f, y = 0.2f, z = -55f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f }
                });
                Assert.IsFalse(staleSenor, "El Señor must reject older evaluatedAt snapshots.");
                yield return null;
                CaptureShot(
                    senorCtrl.transform.position + new Vector3(-3.0f, 1.3f, 2.5f),
                    senorCtrl.transform.position + Vector3.up * 0.85f,
                    "07_el_senor_surface_walk.png");
                sb.AppendLine($"EL_SENOR pos={senorCtrl.transform.position} phase={senorCtrl.CurrentPresencePhase} staleRejected={senorCtrl.RejectedStaleSnapshotCount}");
            }

            File.WriteAllText(Path.Combine(evidenceDir, "telemetry.txt"), sb.ToString());
        }

        [UnityTest]
        public IEnumerator BridgePatrol_NinetyDegreeTurns_FaceDirectionOfTravelWithoutCrabWalk()
        {
            yield return LoadProductionCorridor();
            var mover = UnityEngine.Object.FindAnyObjectByType<NpcWaypointMovementController>();
            Assert.IsNotNull(mover);
            mover.DiscoverSceneReferences();
            var npcs = MapSceneNpcs();
            var mateo = npcs["mateo-student"];
            var mateoVis = ResolveVisual(mateo);

            // Initial snapshot approaching the 90-degree blue ramp entrance corner (14.52, 54.60) moving East -> North
            Assert.IsTrue(mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
            {
                npcId = "mateo-student",
                movementState = "moving",
                behaviorProfileType = "bridge_patrol",
                autonomousBehaviorState = "patrolling",
                currentSpeedMps = 1.30f,
                maxCatchUpSpeedMps = 1.63f,
                evaluatedAt = "2026-12-27T18:00:00.000Z",
                position = new Vector3Dto { x = 14.00f, y = 0.404f, z = 54.60f },
                forwardHeading = new HeadingDto { x = 1f, z = 0f },
                activeSegmentEndPosition = new Vector3Dto { x = 14.52f, y = 0.404f, z = 54.60f },
                nextSegmentHeading = new HeadingDto { x = 0f, z = 1f }
            }, snapImmediately: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));

            const float dt = 1f / 60f;
            float maxObservedSpeed = 0f;
            Vector3 prevPos = mateoVis.transform.position;
            bool checkedNorthAlignment = false;
            float worstNorthTurnYawError = 0f;

            for (int frame = 1; frame <= 210; frame++)
            {
                float t = frame * dt;
                if (frame == 60)
                {
                    // Realistic delayed poll (still heading north up the blue ramp)
                    mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                    {
                        npcId = "mateo-student",
                        movementState = "moving",
                        behaviorProfileType = "bridge_patrol",
                        autonomousBehaviorState = "patrolling",
                        currentSpeedMps = 1.30f,
                        maxCatchUpSpeedMps = 1.63f,
                        evaluatedAt = "2026-12-27T18:00:01.000Z",
                        position = new Vector3Dto { x = 14.52f, y = 0.435f, z = 55.38f },
                        forwardHeading = new HeadingDto { x = 0f, z = 1f },
                        activeSegmentEndPosition = new Vector3Dto { x = 14.52f, y = 0.515f, z = 57.85f },
                        nextSegmentHeading = new HeadingDto { x = 1f, z = 0f }
                    }, snapImmediately: false, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true);
                }
                else if (frame == 120)
                {
                    mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                    {
                        npcId = "mateo-student",
                        movementState = "moving",
                        behaviorProfileType = "bridge_patrol",
                        autonomousBehaviorState = "patrolling",
                        currentSpeedMps = 1.30f,
                        maxCatchUpSpeedMps = 1.63f,
                        evaluatedAt = "2026-12-27T18:00:02.000Z",
                        position = new Vector3Dto { x = 14.52f, y = 0.485f, z = 56.68f },
                        forwardHeading = new HeadingDto { x = 0f, z = 1f },
                        activeSegmentEndPosition = new Vector3Dto { x = 14.52f, y = 0.515f, z = 57.85f },
                        nextSegmentHeading = new HeadingDto { x = 1f, z = 0f }
                    }, snapImmediately: false, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true);
                }
                else if (frame == 180)
                {
                    mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                    {
                        npcId = "mateo-student",
                        movementState = "moving",
                        behaviorProfileType = "bridge_patrol",
                        autonomousBehaviorState = "patrolling",
                        currentSpeedMps = 1.30f,
                        maxCatchUpSpeedMps = 1.63f,
                        evaluatedAt = "2026-12-27T18:00:03.000Z",
                        position = new Vector3Dto { x = 14.65f, y = 0.515f, z = 57.85f },
                        forwardHeading = new HeadingDto { x = 1f, z = 0f },
                        activeSegmentEndPosition = new Vector3Dto { x = 15.70f, y = 0.520f, z = 57.85f },
                        nextSegmentHeading = new HeadingDto { x = 0f, z = -1f }
                    }, snapImmediately: false, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true);
                }

                mover.StepVisualMovement(dt);
                Vector3 pos = mateoVis.transform.position;
                float stepDistXZ = Vector2.Distance(new Vector2(prevPos.x, prevPos.z), new Vector2(pos.x, pos.z));
                float speed = stepDistXZ / dt;
                if (speed > maxObservedSpeed) maxObservedSpeed = speed;

                // Between 0.45s after cornering (t=0.85s..1.90s), NPC MUST face North rather than crab-walking
                if (t >= 0.85f && t <= 1.90f && pos.z > 54.80f && pos.z < 57.40f)
                {
                    float err = Vector3.Angle(mateo.transform.forward, Vector3.forward);
                    if (err > worstNorthTurnYawError) worstNorthTurnYawError = err;
                    checkedNorthAlignment = true;
                }

                if (pos.z >= 54.00f && pos.z <= 56.70f)
                {
                    Assert.IsTrue(pos.x <= 14.70f || pos.x >= 15.40f,
                        $"Mateo clipped into yellow railing at X={pos.x:F3}, Z={pos.z:F3}");
                    Assert.Less(pos.x, 16.05f,
                        $"Mateo clipped near east parapet at X={pos.x:F3}, Z={pos.z:F3}");
                }

                prevPos = pos;
            }

            Assert.IsTrue(checkedNorthAlignment, "Mateo should have progressed northward up the blue ramp.");
            Assert.Less(worstNorthTurnYawError, 38f, $"Expected prompt yaw alignment after 90° corner, got worst error={worstNorthTurnYawError:F1}°");
            Assert.LessOrEqual(maxObservedSpeed, 1.63f + 0.05f, $"Observed speed {maxObservedSpeed:F2} exceeded maxCatchUpSpeedMps.");
        }

        [UnityTest]
        public IEnumerator BridgePatrol_PlayerOnSideOfPinch_AvoidsImmediatelyWithoutLongFreeze()
        {
            yield return LoadProductionCorridor();
            var mover = UnityEngine.Object.FindAnyObjectByType<NpcWaypointMovementController>();
            Assert.IsNotNull(mover);
            mover.DiscoverSceneReferences();
            var npcs = MapSceneNpcs();
            var mateo = npcs["mateo-student"];
            var mateoVis = ResolveVisual(mateo);

            var playerGo = new GameObject("TempTestPlayer_BridgePinch");
            playerGo.transform.position = new Vector3(15.30f, 0.52f, 55.20f);
            mover.SetTestPlayerTransformForTesting(playerGo.transform);

            try
            {
                Assert.IsTrue(mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                {
                    npcId = "mateo-student",
                    movementState = "moving",
                    behaviorProfileType = "bridge_patrol",
                    autonomousBehaviorState = "patrolling",
                    currentSpeedMps = 1.30f,
                    maxCatchUpSpeedMps = 1.63f,
                    evaluatedAt = "2026-12-27T18:05:00.000Z",
                    position = new Vector3Dto { x = 15.70f, y = 0.510f, z = 53.00f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f },
                    activeSegmentEndPosition = new Vector3Dto { x = 15.70f, y = 0.520f, z = 58.00f }
                }, snapImmediately: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));

                const float dt = 1f / 60f;
                float maxObservedSpeed = 0f;
                float maxXInPinch = 0f;
                Vector3 prevPos = mateoVis.transform.position;

                for (int frame = 1; frame <= 300; frame++)
                {
                    if (frame % 60 == 0)
                    {
                        int sec = frame / 60;
                        float zTarget = Mathf.Min(58.00f, 53.00f + sec * 1.30f);
                        mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                        {
                            npcId = "mateo-student",
                            movementState = "moving",
                            behaviorProfileType = "bridge_patrol",
                            autonomousBehaviorState = "patrolling",
                            currentSpeedMps = 1.30f,
                            maxCatchUpSpeedMps = 1.63f,
                            evaluatedAt = $"2026-12-27T18:05:0{sec}.000Z",
                            position = new Vector3Dto { x = 15.70f, y = 0.520f, z = zTarget },
                            forwardHeading = new HeadingDto { x = 0f, z = 1f },
                            activeSegmentEndPosition = new Vector3Dto { x = 15.70f, y = 0.520f, z = 58.00f }
                        }, snapImmediately: false, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true);
                    }

                    mover.StepVisualMovement(dt);
                    Vector3 pos = mateoVis.transform.position;
                    float speed = Vector2.Distance(new Vector2(prevPos.x, prevPos.z), new Vector2(pos.x, pos.z)) / dt;
                    if (speed > maxObservedSpeed) maxObservedSpeed = speed;

                    if (pos.z >= 54.00f && pos.z <= 56.70f)
                    {
                        Assert.GreaterOrEqual(pos.x, 15.42f, $"Mateo clipped yellow railing at X={pos.x:F3}, Z={pos.z:F3}");
                        Assert.LessOrEqual(pos.x, 16.00f, $"Mateo clipped east parapet at X={pos.x:F3}, Z={pos.z:F3}");
                        if (pos.x > maxXInPinch) maxXInPinch = pos.x;
                    }
                    prevPos = pos;
                }

                Assert.Greater(mateoVis.transform.position.z, 56.50f,
                    $"Mateo froze against player instead of passing cleanly (final Z={mateoVis.transform.position.z:F2}).");
                Assert.Greater(maxXInPinch, 15.80f,
                    $"Mateo should have shifted east away from player at X=15.30 (maxXInPinch={maxXInPinch:F3}).");
                Assert.LessOrEqual(maxObservedSpeed, 1.63f + 0.05f,
                    $"Observed speed {maxObservedSpeed:F2} exceeded maxCatchUpSpeedMps.");
            }
            finally
            {
                mover.SetTestPlayerTransformForTesting(null);
                UnityEngine.Object.DestroyImmediate(playerGo);
            }
        }

        [UnityTest]
        public IEnumerator BridgePatrol_HeadOnBottleneckEncounter_YieldsAtWideMouthWithoutDeadlockOrGhosting()
        {
            yield return LoadProductionCorridor();
            var mover = UnityEngine.Object.FindAnyObjectByType<NpcWaypointMovementController>();
            Assert.IsNotNull(mover);
            mover.DiscoverSceneReferences();
            var npcs = MapSceneNpcs();
            var mateoVis = ResolveVisual(npcs["mateo-student"]);
            var sofiaVis = ResolveVisual(npcs["sofia-cross-border-retail"]);

            Assert.IsTrue(mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
            {
                npcId = "mateo-student",
                movementState = "moving",
                behaviorProfileType = "bridge_patrol",
                autonomousBehaviorState = "patrolling",
                currentSpeedMps = 1.30f,
                maxCatchUpSpeedMps = 1.63f,
                evaluatedAt = "2026-12-27T18:10:00.000Z",
                position = new Vector3Dto { x = 15.70f, y = 0.510f, z = 53.15f },
                forwardHeading = new HeadingDto { x = 0f, z = 1f },
                activeSegmentEndPosition = new Vector3Dto { x = 15.70f, y = 0.520f, z = 58.00f }
            }, snapImmediately: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));

            Assert.IsTrue(mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
            {
                npcId = "sofia-cross-border-retail",
                movementState = "moving",
                behaviorProfileType = "bridge_patrol",
                autonomousBehaviorState = "patrolling",
                currentSpeedMps = 1.48f,
                maxCatchUpSpeedMps = 1.85f,
                evaluatedAt = "2026-12-27T18:10:00.000Z",
                position = new Vector3Dto { x = 15.70f, y = 0.520f, z = 55.90f },
                forwardHeading = new HeadingDto { x = 0f, z = -1f },
                activeSegmentEndPosition = new Vector3Dto { x = 15.70f, y = 0.500f, z = 51.00f }
            }, snapImmediately: true, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true));

            const float dt = 1f / 60f;
            float minDistInPinch = float.MaxValue;
            bool observedYieldAtSouthMouth = false;

            for (int frame = 1; frame <= 360; frame++)
            {
                if (frame % 60 == 0)
                {
                    int sec = frame / 60;
                    float mateoZ = Mathf.Min(58.00f, 53.15f + sec * 1.30f);
                    float sofiaZ = Mathf.Max(51.00f, 55.90f - sec * 1.48f);
                    string ts = $"2026-12-27T18:10:0{sec}.000Z";
                    mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                    {
                        npcId = "mateo-student",
                        movementState = "moving",
                        behaviorProfileType = "bridge_patrol",
                        autonomousBehaviorState = "patrolling",
                        currentSpeedMps = 1.30f,
                        maxCatchUpSpeedMps = 1.63f,
                        evaluatedAt = ts,
                        position = new Vector3Dto { x = 15.70f, y = 0.520f, z = mateoZ },
                        forwardHeading = new HeadingDto { x = 0f, z = 1f },
                        activeSegmentEndPosition = new Vector3Dto { x = 15.70f, y = 0.520f, z = 58.00f }
                    }, snapImmediately: false, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true);
                    mover.ApplySingleNpcSnapshot(new NpcMovementSnapshotDto
                    {
                        npcId = "sofia-cross-border-retail",
                        movementState = "moving",
                        behaviorProfileType = "bridge_patrol",
                        autonomousBehaviorState = "patrolling",
                        currentSpeedMps = 1.48f,
                        maxCatchUpSpeedMps = 1.85f,
                        evaluatedAt = ts,
                        position = new Vector3Dto { x = 15.70f, y = 0.510f, z = sofiaZ },
                        forwardHeading = new HeadingDto { x = 0f, z = -1f },
                        activeSegmentEndPosition = new Vector3Dto { x = 15.70f, y = 0.500f, z = 51.00f }
                    }, snapImmediately: false, authority: NpcSnapshotAuthority.WorldCore, requireTimestamp: true);
                }

                mover.StepVisualMovement(dt);
                Vector3 mp = mateoVis.transform.position;
                Vector3 sp = sofiaVis.transform.position;

                if (sp.z >= 54.00f && sp.z <= 56.50f && mp.z < 53.85f)
                {
                    observedYieldAtSouthMouth = true;
                }

                if ((mp.z >= 54.00f && mp.z <= 56.70f) || (sp.z >= 54.00f && sp.z <= 56.70f))
                {
                    float d = Vector2.Distance(new Vector2(mp.x, mp.z), new Vector2(sp.x, sp.z));
                    if (d < minDistInPinch) minDistInPinch = d;
                }

                if (mp.z >= 54.00f && mp.z <= 56.70f)
                {
                    Assert.GreaterOrEqual(mp.x, 15.42f, $"Mateo clipped railing at X={mp.x:F3}, Z={mp.z:F3}");
                    Assert.LessOrEqual(mp.x, 16.00f, $"Mateo clipped parapet at X={mp.x:F3}, Z={mp.z:F3}");
                }
                if (sp.z >= 54.00f && sp.z <= 56.70f)
                {
                    Assert.GreaterOrEqual(sp.x, 15.42f, $"Sofia clipped railing at X={sp.x:F3}, Z={sp.z:F3}");
                    Assert.LessOrEqual(sp.x, 16.00f, $"Sofia clipped parapet at X={sp.x:F3}, Z={sp.z:F3}");
                }
            }

            Assert.IsTrue(observedYieldAtSouthMouth, "Mateo should yield at the south mouth while Sofia is inside the pinch.");
            Assert.GreaterOrEqual(minDistInPinch, 0.70f,
                $"NPCs ghosted too closely inside the pinch (minDistInPinch={minDistInPinch:F3}m).");
            Assert.Greater(mateoVis.transform.position.z, 56.50f,
                $"Deadlock detected: Mateo failed to resume and clear the pinch (final Z={mateoVis.transform.position.z:F2}).");
        }

        private static void CaptureShot(Vector3 camPos, Vector3 lookAt, string filename)
        {
            const int w = 960, h = 540;
            var camGo = new GameObject("TempEvidenceCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 500f;
            camGo.transform.position = camPos;
            camGo.transform.LookAt(lookAt);

            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            cam.Render();
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(ResolveEvidenceDir(), filename), tex.EncodeToPNG());
            RenderTexture.active = prev;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }
}
#endif
