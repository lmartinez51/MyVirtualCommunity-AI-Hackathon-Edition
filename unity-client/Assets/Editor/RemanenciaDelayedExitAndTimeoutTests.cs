#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using MyVirtualCommunity.Client.World;
using MyVirtualCommunity.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.EditorTools
{
    /// <summary>
    /// Focused 07.50 verification tests covering:
    ///   - Delayed Room 111-B threshold visibility and 20s Housekeeping Surveillance Room dwell gating
    ///   - Survival timer 00:00 control lock and system-authorized surface-start return via ExitBackroomsRoutine
    ///   - Progression preservation across timeout return and fresh 15:00 timer on subsequent visit
    /// </summary>
    public sealed class RemanenciaDelayedExitAndTimeoutTests
    {
        private const float BaseY = BackroomsLevel1Builder.BaseY;

        [Test]
        public void DelayedThreshold_RemainsHiddenUntilMonitorActivatedAnd20sSurveillanceDwellAccumulated()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());
            Physics.SyncTransforms();

            GameObject root = GameObject.Find("BackroomsLevel1_Root");
            Assert.IsNotNull(root);
            Transform thresholdGroup = root.transform.Find($"{BackroomsLevel1Builder.HotelRoom111BGuestInteriorRootName}/Room111B_ThresholdOfTrust");
            Assert.IsNotNull(thresholdGroup);
            Transform trigTf = thresholdGroup.Find("Room111B_Threshold_TriggerVolume");
            Assert.IsNotNull(trigTf);

            RemanenciaThresholdOfTrustTrigger trustTrig = trigTf.GetComponent<RemanenciaThresholdOfTrustTrigger>();
            Assert.IsNotNull(trustTrig);
            BoxCollider trigBox = trigTf.GetComponent<BoxCollider>();
            Assert.IsNotNull(trigBox);

            GameObject harness = new GameObject("__TestDelayedThresholdHarness__");
            try
            {
                SecretBackroomsTransitionController ctrl = harness.AddComponent<SecretBackroomsTransitionController>();
                ctrl.SetWorldTransitionStateForTest(inBackrooms: true, transitioning: false);

                // 1. Initial state: hidden presentation & disabled crossing even at Room 111-B crossing zone
                trustTrig.ResetVisitGateForTest();
                Assert.IsFalse(trustTrig.IsThresholdAuthorized);
                Assert.IsFalse(trigBox.enabled);
                for (int i = 0; i < thresholdGroup.childCount; i++)
                {
                    Transform child = thresholdGroup.GetChild(i);
                    if (child == trigTf) continue;
                    Assert.IsFalse(child.gameObject.activeSelf, $"Threshold visual '{child.name}' must start hidden.");
                }
                Assert.IsFalse(trustTrig.EvaluatePlayerCrossing(new Vector3(24.08f, BaseY, 22.40f), ctrl),
                    "Crossing Room 111-B threshold must be rejected before authorization.");

                // Verify room bounds strictly match Housekeeping Surveillance Room and reject adjacent spaces
                Vector3 insideSurveillance = new Vector3(-13.80f, BaseY, 15.00f);
                Vector3 inMaintCorridor = new Vector3(-11.40f, BaseY, 14.90f);
                Vector3 inUtilityRoom = new Vector3(-14.00f, BaseY, 19.50f);
                Vector3 inSouthCorridor = new Vector3(-14.00f, BaseY, 11.20f);
                Vector3 onUpperFloor = new Vector3(-13.80f, -46.40f, 15.00f);

                Assert.IsTrue(RemanenciaThresholdOfTrustTrigger.IsInsideSurveillanceRoom(insideSurveillance));
                Assert.IsFalse(RemanenciaThresholdOfTrustTrigger.IsInsideSurveillanceRoom(inMaintCorridor));
                Assert.IsFalse(RemanenciaThresholdOfTrustTrigger.IsInsideSurveillanceRoom(inUtilityRoom));
                Assert.IsFalse(RemanenciaThresholdOfTrustTrigger.IsInsideSurveillanceRoom(inSouthCorridor));
                Assert.IsFalse(RemanenciaThresholdOfTrustTrigger.IsInsideSurveillanceRoom(onUpperFloor));

                // Confirm target CCTV monitor exists in BackroomsLevel1Scene and setting evidence-activated state
                // does NOT immediately unlock Room 111-B without the 20s surveillance-room dwell.
                GameObject cctvFeedGo = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed");
                Assert.IsNotNull(cctvFeedGo);
                RemanenciaTemporalOpticalReveal monitorReveal = cctvFeedGo.GetComponent<RemanenciaTemporalOpticalReveal>();
                Assert.IsNotNull(monitorReveal);
                Assert.IsTrue(monitorReveal.IsEvidenceGated);
                monitorReveal.SetEvidenceUnlockedActivatedForTest(true);
                Assert.IsTrue(monitorReveal.IsEvidenceUnlockedActivated);
                Assert.IsFalse(trustTrig.IsThresholdAuthorized, "Activating monitor alone must not unlock Room 111-B exit.");
                monitorReveal.SetEvidenceUnlockedActivatedForTest(false);

                // 2. Before monitor activation: dwell must NOT advance even inside the room
                Assert.IsFalse(trustTrig.AdvanceSurveillanceDwell(insideSurveillance, isMonitorEvidenceActivated: false, isGamePaused: false, deltaTime: 10f));
                Assert.AreEqual(0f, trustTrig.AccumulatedSurveillanceDwellSeconds, 1e-4f);
                Assert.IsFalse(trustTrig.IsThresholdAuthorized);

                // 3. After monitor activation: dwell advances only inside room while unpaused
                Assert.IsFalse(trustTrig.AdvanceSurveillanceDwell(insideSurveillance, isMonitorEvidenceActivated: true, isGamePaused: false, deltaTime: 8f));
                Assert.AreEqual(8f, trustTrig.AccumulatedSurveillanceDwellSeconds, 1e-4f);
                Assert.IsFalse(trustTrig.IsThresholdAuthorized);

                // Pausing or leaving preserves accumulated progress without advancing
                Assert.IsFalse(trustTrig.AdvanceSurveillanceDwell(insideSurveillance, isMonitorEvidenceActivated: true, isGamePaused: true, deltaTime: 15f));
                Assert.IsFalse(trustTrig.AdvanceSurveillanceDwell(inMaintCorridor, isMonitorEvidenceActivated: true, isGamePaused: false, deltaTime: 15f));
                Assert.IsFalse(trustTrig.AdvanceSurveillanceDwell(inUtilityRoom, isMonitorEvidenceActivated: true, isGamePaused: false, deltaTime: 15f));
                Assert.AreEqual(8f, trustTrig.AccumulatedSurveillanceDwellSeconds, 1e-4f);
                Assert.IsFalse(trustTrig.IsThresholdAuthorized);

                // 4. Returning resumes and reaches 20s -> authorizes threshold and unhides presentation
                Assert.IsTrue(trustTrig.AdvanceSurveillanceDwell(insideSurveillance, isMonitorEvidenceActivated: true, isGamePaused: false, deltaTime: 12f));
                Assert.IsTrue(trustTrig.IsThresholdAuthorized);
                Assert.AreEqual(RemanenciaThresholdOfTrustTrigger.RequiredSurveillanceDwellSeconds, trustTrig.AccumulatedSurveillanceDwellSeconds, 1e-4f);
                Assert.IsTrue(trigBox.enabled);
                for (int i = 0; i < thresholdGroup.childCount; i++)
                {
                    Transform child = thresholdGroup.GetChild(i);
                    if (child == trigTf) continue;
                    Assert.IsTrue(child.gameObject.activeSelf, $"Threshold visual '{child.name}' must be visible once authorized.");
                }

                // 5. Legacy exit remains rejected; authorized threshold-of-trust remains the sole in-world exit
                Assert.IsTrue(SecretBackroomsTransitionController.IsAuthorizedInWorldExitSource(RemanenciaThresholdOfTrustTrigger.ExitSourceId));
                Assert.IsFalse(SecretBackroomsTransitionController.IsAuthorizedInWorldExitSource(SecretBackroomsTransitionController.LegacyInteriorDoorExitSource));
                Assert.IsFalse(SecretBackroomsTransitionController.IsAuthorizedInWorldExitSource(SecretBackroomsTransitionController.SurvivalTimeoutExitSource));
            }
            finally
            {
                // Restore scene visual state cleanly in EditMode
                trustTrig.SetThresholdAuthorizedForTest(true);
                trustTrig.ResetTriggerLatchForTest();
                UnityEngine.Object.DestroyImmediate(harness);
            }
        }

        [Test]
        public void TimeoutReturn_LocksControlsAtZero_ReturnsToSurfaceStart_PreservesEvidence_AndResetsNextVisitTimer()
        {
            AmbientMode savedAmbMode = RenderSettings.ambientMode;
            Color savedAmbLight = RenderSettings.ambientLight;
            bool savedFog = RenderSettings.fog;
            Color savedFogCol = RenderSettings.fogColor;
            float savedFogDens = RenderSettings.fogDensity;
            Material savedSky = RenderSettings.skybox;

            string tempDir = Path.Combine(Path.GetTempPath(), $"mvc_0750_test_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            GameObject harness = new GameObject("__TestTimeoutHarness__");
            GameObject playerGo = new GameObject("__TestTimeoutPlayer__");
            try
            {
                CharacterController cc = playerGo.AddComponent<CharacterController>();
                playerGo.transform.position = new Vector3(-13.80f, BaseY, 15.00f);

                RemanenciaHotelSurvivalTimer timer = playerGo.AddComponent<RemanenciaHotelSurvivalTimer>();
                SecretBackroomsTransitionController ctrl = harness.AddComponent<SecretBackroomsTransitionController>();

                // Seed isolated progression storage with Riemann evidence to verify preservation across timeout return
                var storage = new LocalProgressionStorage(tempDir, "progression.json");
                var progression = new PlayerProgressionService(storage);
                Assert.IsTrue(progression.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelRiemannRemains06));
                Assert.IsTrue(progression.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannRemains06));

                // Before entering Hotel, timer is inactive and timeout return is rejected
                ctrl.SetWorldTransitionStateForTest(inBackrooms: false, transitioning: false);
                IEnumerator rejectedOutside = ctrl.CreateSurvivalTimeoutReturnRoutineForTest(timer);
                Assert.IsFalse(rejectedOutside.MoveNext(), "Timeout return must be rejected outside Remanencia.");

                // Enter Hotel -> start fresh 15:00 timer
                RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);
                RenderSettings.fog = false;
                ctrl.CaptureAndApplyBackroomsAtmosphereForTest();
                timer.AdvanceCountdownForTest(0f, activelyInsideHotel: true, isPaused: false);
                Assert.IsTrue(timer.IsSessionActive);
                Assert.AreEqual(RemanenciaHotelSurvivalTimer.DefaultDurationSeconds, timer.RemainingSeconds, 1e-3f);

                // Before 00:00, timeout return must be rejected
                IEnumerator rejectedBeforeZero = ctrl.CreateSurvivalTimeoutReturnRoutineForTest(timer);
                Assert.IsFalse(rejectedBeforeZero.MoveNext(), "Timeout return must be rejected before timer reaches 00:00.");

                // Advance to 00:00 -> player controls locked, eliminated active
                timer.AdvanceCountdownForTest(RemanenciaHotelSurvivalTimer.DefaultDurationSeconds, activelyInsideHotel: true, isPaused: false);
                Assert.IsTrue(timer.IsEliminated);
                Assert.IsTrue(timer.ShouldLockPlayerControls);
                Assert.AreEqual(0f, timer.RemainingSeconds, 1e-4f);

                // Execute real ExitBackroomsRoutine via system timeout path
                IEnumerator timeoutRoutine = ctrl.CreateSurvivalTimeoutReturnRoutineForTest(timer);
                Assert.IsTrue(timeoutRoutine.MoveNext(), "Timeout return routine must start once eliminated inside Remanencia.");
                Assert.IsTrue(ctrl.IsTransitioning, "Duplicate-transition guard must engage immediately.");
                Assert.IsFalse(ctrl.RequestSurvivalTimeoutReturnToSurface(timer), "Duplicate timeout request while transitioning must be rejected.");

                int guard = 0;
                while (timeoutRoutine.MoveNext() && guard++ < 500) { }

                Assert.IsFalse(ctrl.IsTransitioning);
                Assert.IsFalse(ctrl.IsPlayerInBackrooms);
                Assert.AreEqual(PlayerWorldContext.SurfaceCorridor, ctrl.CurrentWorldContext);
                Assert.AreEqual(SecretBackroomsTransitionController.SurvivalTimeoutExitSource, ctrl.LastExitSource);
                Assert.AreEqual(0, ctrl.CompletedExitCount, "Timeout retention must not increment normal completedExitCount.");
                Assert.IsFalse(RenderSettings.fog, "Outdoor atmosphere must be restored.");
                Assert.Less(Vector3.Distance(playerGo.transform.position, SecretBackroomsTransitionController.DefaultSurfaceStartPosition), 1e-3f,
                    "Player must return to BorderCorridorScene initial surface start location.");
                Assert.AreEqual(SecretBackroomsTransitionController.DefaultSurfaceStartYaw, playerGo.transform.eulerAngles.y, 1e-2f);

                // Evidence remains preserved
                Assert.IsTrue(progression.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannRemains06));

                // Exiting clears eliminated state, and subsequent Hotel visit starts a fresh 15:00 timer
                timer.AdvanceCountdownForTest(0.1f, activelyInsideHotel: false, isPaused: false);
                Assert.IsFalse(timer.IsEliminated);
                Assert.IsFalse(timer.IsSessionActive);

                timer.AdvanceCountdownForTest(0f, activelyInsideHotel: true, isPaused: false);
                Assert.IsTrue(timer.IsSessionActive);
                Assert.AreEqual(RemanenciaHotelSurvivalTimer.DefaultDurationSeconds, timer.RemainingSeconds, 1e-3f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(harness);
                UnityEngine.Object.DestroyImmediate(playerGo);
                RenderSettings.ambientMode = savedAmbMode;
                RenderSettings.ambientLight = savedAmbLight;
                RenderSettings.fog = savedFog;
                RenderSettings.fogColor = savedFogCol;
                RenderSettings.fogDensity = savedFogDens;
                RenderSettings.skybox = savedSky;
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }
    }
}
#endif
