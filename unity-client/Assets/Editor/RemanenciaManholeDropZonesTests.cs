using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Verifies that every curated manhole no-clip ceiling drop zone in
    /// SecretBackroomsTransitionController spans all expanded hotel areas
    /// (Ground Floor South/Main, North Wing M1, and First Floor), obeys all
    /// strict exclusion zones (Room 111-B, Bay 2 shaft, NW Staircase, NE vestibule,
    /// and open Courtyard skylight well), passes live physics clearance,
    /// walkable floor elevation, and sealed overhead ceiling raycasts in
    /// BackroomsLevel1Scene.unity, and completes the full PlayMode manhole
    /// transition without sticking isTransitioning or CharacterController.
    /// </summary>
    [TestFixture]
    public class RemanenciaManholeDropZonesTests
    {
        [Test]
        public void AllCuratedManholeDropZones_ArePhysicallySafeSpanAllHotelSectorsAndObeyExclusions()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "Failed to open BackroomsLevel1Scene.unity.");
            Physics.SyncTransforms();

            var zones = SecretBackroomsTransitionController.CeilingDropZones;
            Assert.IsNotNull(zones);
            Assert.GreaterOrEqual(zones.Length, 20, "Expanded hotel should expose at least 20 distinct ceiling drop zones.");

            int groundMainCount = 0;
            int northWingCount = 0;
            int firstFloorCount = 0;
            var seenNames = new HashSet<string>();
            var failures = new List<string>();

            for (int i = 0; i < zones.Length; i++)
            {
                var z = zones[i];
                Assert.IsFalse(string.IsNullOrWhiteSpace(z.ZoneName), $"Drop zone #{i} has an empty name.");
                Assert.IsTrue(seenNames.Add(z.ZoneName), $"Duplicate drop zone name '{z.ZoneName}'.");

                // Sector classification
                bool isFirstFloor = Mathf.Abs(z.FloorY - SecretBackroomsTransitionController.FirstFloorY) < 0.1f;
                bool isGroundFloor = Mathf.Abs(z.FloorY - SecretBackroomsTransitionController.GroundFloorY) < 0.1f;
                Assert.IsTrue(isGroundFloor || isFirstFloor,
                    $"Drop zone '{z.ZoneName}' has unexpected FloorY={z.FloorY:F2}.");

                if (isFirstFloor)
                {
                    firstFloorCount++;
                }
                else if (z.Z >= 12.0f)
                {
                    northWingCount++;
                }
                else
                {
                    groundMainCount++;
                }

                // Drop start height invariant (+2.08m above floor so player emerges cleanly out of sealed ceiling)
                float dropHeight = z.CeilingDropStartY - z.FloorY;
                Assert.That(dropHeight, Is.InRange(1.90f, 2.25f),
                    $"Drop zone '{z.ZoneName}' CeilingDropStartY offset ({dropHeight:F2}m) out of safe range.");

                // Strict exclusion zones
                bool inRoom111B = isGroundFloor && z.X > 16.0f && z.Z > 12.0f;
                Assert.IsFalse(inRoom111B, $"Drop zone '{z.ZoneName}' must NEVER be inside Room 111-B.");

                bool inNeArrivalVestibule = isGroundFloor && z.X > 15.0f && z.Z > 7.0f;
                Assert.IsFalse(inNeArrivalVestibule, $"Drop zone '{z.ZoneName}' must NEVER be inside the NE arrival vestibule.");

                bool inBay2Shaft = z.X >= 1.8f && z.X <= 3.45f && z.Z >= 6.8f && z.Z <= 8.8f;
                Assert.IsFalse(inBay2Shaft, $"Drop zone '{z.ZoneName}' must NEVER overlap the Bay 2 open elevator shaft.");

                bool inNwStaircase = z.X < -9.5f && z.Z > 28.6f;
                Assert.IsFalse(inNwStaircase, $"Drop zone '{z.ZoneName}' must NEVER be inside the NW Service Staircase.");

                bool inCourtyardSkylightWell = isGroundFloor && z.X >= -5.2f && z.X <= 5.2f && z.Z >= 17.8f && z.Z <= 26.2f;
                Assert.IsFalse(inCourtyardSkylightWell,
                    $"Drop zone '{z.ZoneName}' must NEVER be beneath the open Courtyard skylight well.");

                // Live physics validation (capsule clearance + floor elevation + sealed overhead ceiling)
                if (!SecretBackroomsTransitionController.IsDropZonePhysicallySafe(z, out string reason))
                {
                    failures.Add($"[{i}] {z.ZoneName} ({z.X:F2}, {z.FloorY:F2}, {z.Z:F2}): {reason}");
                }
            }

            Assert.IsEmpty(failures, "One or more manhole drop zones failed live physics safety checks:\n" + string.Join("\n", failures));
            Assert.GreaterOrEqual(groundMainCount, 8, "Ground Floor South/Main should have at least 8 drop zones.");
            Assert.GreaterOrEqual(northWingCount, 8, "North Wing M1 should have at least 8 drop zones.");
            Assert.GreaterOrEqual(firstFloorCount, 5, "First Floor should have at least 5 drop zones.");

            // Negative safety test: open Courtyard skylight center MUST be rejected (no low sealed ceiling)
            var skylightSpot = new SecretBackroomsTransitionController.CeilingDropZone(
                "Invalid_CourtyardSkylightCenter", 0.0f, 22.0f,
                SecretBackroomsTransitionController.GroundFloorY,
                SecretBackroomsTransitionController.GroundFloorCeilingDropStartY);
            Assert.IsFalse(
                SecretBackroomsTransitionController.IsDropZonePhysicallySafe(skylightSpot, out _),
                "IsDropZonePhysicallySafe must reject spots beneath the open Courtyard skylight well.");
        }

        [UnityTest]
        public IEnumerator ManholeDrop_CompletesTransitionAndRestoresMovementAndCamera()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/BorderCorridorScene.unity", OpenSceneMode.Single);
            yield return new EnterPlayMode();
            LogAssert.ignoreFailingMessages = true;

            yield return null;
            yield return null;

            FirstPersonPlayer player = Object.FindFirstObjectByType<FirstPersonPlayer>();
            Assert.IsNotNull(player, "FirstPersonPlayer not found in PlayMode.");
            CharacterController cc = player.GetComponent<CharacterController>();
            Assert.IsNotNull(cc, "CharacterController not found.");
            SecretBackroomsTransitionController ctrl = Object.FindFirstObjectByType<SecretBackroomsTransitionController>();
            Assert.IsNotNull(ctrl, "SecretBackroomsTransitionController not found.");

            player.CloseControlsGuide();
            yield return null;

            SewerManholeInteractable targetManhole = null;
            foreach (var m in Object.FindObjectsByType<SewerManholeInteractable>(FindObjectsSortMode.None))
            {
                if (m.triggerBackroomsNoClipTwist)
                {
                    targetManhole = m;
                    break;
                }
            }
            Assert.IsNotNull(targetManhole, "Manhole with triggerBackroomsNoClipTwist not found.");

            targetManhole.TriggerClimb(player, true);

            float startTime = Time.realtimeSinceStartup;
            bool sawTransitionStart = false;
            bool sawBackroomsLoaded = false;
            bool sawTransitionEnd = false;

            while (Time.realtimeSinceStartup - startTime < 6.0f)
            {
                if (ctrl.IsTransitioning) sawTransitionStart = true;
                if (ctrl.IsPlayerInBackrooms) sawBackroomsLoaded = true;
                if (sawTransitionStart && sawBackroomsLoaded && !ctrl.IsTransitioning)
                {
                    sawTransitionEnd = true;
                    break;
                }
                yield return null;
            }

            bool ccEnabledAfterDrop = cc.enabled;
            bool canMoveAfterDrop = player.CanPlayerMove;
            bool cursorLockedAfterDrop = player.IsCursorLocked;
            bool isTransAfterDrop = ctrl.IsTransitioning;
            Vector3 posBefore = player.transform.position;
            if (cc.enabled)
            {
                cc.Move(player.transform.forward * 0.5f);
            }
            yield return null;
            float movedDist = Vector3.Distance(posBefore, player.transform.position);

            LogAssert.ignoreFailingMessages = false;
            yield return new ExitPlayMode();

            Assert.IsTrue(sawTransitionStart, "Manhole ceiling drop transition never started.");
            Assert.IsTrue(sawBackroomsLoaded, "BackroomsLevel1Scene never loaded.");
            Assert.IsTrue(sawTransitionEnd, $"Manhole ceiling drop stuck with isTransitioning={isTransAfterDrop}.");
            Assert.IsTrue(ccEnabledAfterDrop, "CharacterController remained disabled after landing.");
            Assert.IsTrue(canMoveAfterDrop, "Player movement state was not Exploration after landing.");
            Assert.IsTrue(cursorLockedAfterDrop, "Cursor lock was lost during manhole drop.");
            Assert.Greater(movedDist, 0.1f, "CharacterController could not walk after landing.");
        }
    }
}
