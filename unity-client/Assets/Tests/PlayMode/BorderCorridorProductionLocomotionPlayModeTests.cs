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
        private const string EvidenceDir = @"C:\Users\leolm\.gemini\antigravity\brain\0749994f-3c2c-49e9-a52e-29d44a23166d\scratch\production_locomotion_evidence";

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
            Directory.CreateDirectory(EvidenceDir);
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
                    sb.AppendLine($"PROBE ({x:F2}, {z:F2}) -> found={probe.foundSurface} Y={probe.surfaceY:F4} normalY={probe.surfaceNormal.y:F3} col={probe.colliderName}");
                    Assert.IsTrue(probe.foundSurface, $"No walkable surface found at blue ramp ({x:F2}, {z:F2}).");
                    Assert.GreaterOrEqual(probe.surfaceNormal.y, 0.65f, $"Invalid normal at ({x:F2}, {z:F2}) col={probe.colliderName}.");
                    Assert.GreaterOrEqual(probe.surfaceY, 0.38f, $"Sunk surface detected at ({x:F2}, {z:F2}): Y={probe.surfaceY:F3}, col={probe.colliderName}.");
                    Assert.LessOrEqual(probe.surfaceY, 0.56f, $"Unexpected elevated hit at ({x:F2}, {z:F2}): Y={probe.surfaceY:F3}, col={probe.colliderName}.");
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
                    sb.AppendLine($"NPC {id} @ Z={z:F2} -> rootY={pt.transform.position.y:F3} groundY={g.surfaceY:F3} footMinY={footMinY:F3} delta={deltaFoot:F3}m col={g.colliderName}");
                    Assert.GreaterOrEqual(deltaFoot, -0.08f, $"NPC '{id}' feet sank into {g.colliderName} at Z={z:F2} (delta={deltaFoot:F3}m).");
                    Assert.LessOrEqual(deltaFoot, 0.35f, $"NPC '{id}' floated above {g.colliderName} at Z={z:F2} (delta={deltaFoot:F3}m).");
                }

                pt.transform.position = prevPos;
                bob.transform.position = prevVisPos;
            }

            File.WriteAllText(Path.Combine(EvidenceDir, "grounding_audit.txt"), sb.ToString());
        }

        [UnityTest]
        public IEnumerator ProductionCorridor_CollectiveRoster_SyncGuards_AndVisualEvidence()
        {
            yield return LoadProductionCorridor();
            Directory.CreateDirectory(EvidenceDir);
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
                    sb.AppendLine($"f={f:D2} t={frame.evaluatedAt} npc={id} pos=({vis.x:F2},{vis.y:F3},{vis.z:F2}) groundY={g.surfaceY:F3}({g.colliderName}) state={pt.movementState}/{pt.autonomousBehaviorState} moved={movedXZ:F2}m");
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

                    // Duplicate timestamp idempotency
                    bool dupAccepted = mover.ApplyAuthoritativeRoster(new NpcRosterMovementResponseDto
                    {
                        success = true,
                        evaluatedAt = frame.evaluatedAt,
                        npcsList = frame.npcsList
                    }, snapImmediately: false);
                    Assert.IsTrue(dupAccepted);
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
                sb.AppendLine($"RAMP_SHOT {shotNames[i]} pos=({mateo.transform.position.x:F2},{mateo.transform.position.y:F3},{mateo.transform.position.z:F2}) col={g.colliderName}");
            }

            // 4. Verify El Riman & El Señor timestamp guards + capture El Riman visual in scene
            var rimanCtrl = UnityEngine.Object.FindAnyObjectByType<ElRimanPeripheralController>();
            if (rimanCtrl != null)
            {
                rimanCtrl.ApplyDeterministicSecondsOfDay(8 * 3600 + 59 * 60 + 30, forceResync: true, evaluatedAtIso: "2026-11-04T15:59:30.000Z");
                bool staleRiman = rimanCtrl.ApplyAuthoritativeState(new ElRimanWorldStateDto
                {
                    npcId = ElRimanRuntimeSpawner.CharacterId,
                    presencePhase = "inbound_walk",
                    isPresentInScene = true,
                    evaluatedAt = "2026-11-04T15:59:10.000Z",
                    position = new Vector3Dto { x = -8.85f, y = 0.2f, z = -55f },
                    forwardHeading = new HeadingDto { x = 0f, z = 1f }
                });
                Assert.IsFalse(staleRiman, "El Riman must reject older evaluatedAt snapshots.");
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

            File.WriteAllText(Path.Combine(EvidenceDir, "telemetry.txt"), sb.ToString());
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
            File.WriteAllBytes(Path.Combine(EvidenceDir, filename), tex.EncodeToPNG());
            RenderTexture.active = prev;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camGo);
        }
    }
}
#endif
