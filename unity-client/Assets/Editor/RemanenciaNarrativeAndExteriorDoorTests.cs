#if UNITY_EDITOR
using System.Collections;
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
    /// Focused 07.51 verification tests covering:
    ///   A. CCTV monitor room identifier alignment (111-B) with all optical parameters and separate reveal objects preserved.
    ///   B. Post-escape exterior door presentation, veil suppression across occupancy polling, scoped keypad lockout,
    ///      timeout non-lockout retryability, and new-game/session reset.
    /// </summary>
    public sealed class RemanenciaNarrativeAndExteriorDoorTests
    {
        [Test]
        public void CctvMonitor_ExposesRoom111BPayload_AndSeparateOpticalRevealRemainsUnchanged()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject cctvFeed = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed");
            Assert.IsNotNull(cctvFeed);
            RemanenciaTemporalOpticalReveal cctvReveal = cctvFeed.GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsNotNull(cctvReveal);

            // 1. CCTV monitor exposes 111-B with all validated optical settings preserved
            Assert.AreEqual("111-B", cctvReveal.MessagePayload);
            Assert.IsTrue(cctvReveal.enabled);
            Assert.IsTrue(cctvReveal.AutoStartOnLoad);
            Assert.AreEqual(0.150f, cctvReveal.ModulationDepthM, 1e-4f);
            Assert.IsFalse(cctvReveal.FlipHorizontalUv);
            Assert.AreEqual(0.50f, cctvReveal.BackgroundLumaSrgb, 1e-4f);
            Assert.IsTrue(cctvReveal.LinearAverage);
            Assert.AreEqual(2, cctvReveal.FramesPerCycleN);
            Assert.AreEqual(1.0f, cctvReveal.FrontFaceNormalSign, 1e-4f);

            // 2. Separate optical reveal object (RealityBridge_Laptop) remains untouched
            GameObject laptopGo = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation/RealityBridge_Laptop");
            Assert.IsNotNull(laptopGo);
            RemanenciaTemporalOpticalReveal laptopReveal = laptopGo.GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsNotNull(laptopReveal);
            Assert.IsFalse(laptopReveal.enabled);
            Assert.IsFalse(laptopReveal.AutoStartOnLoad);
            Assert.AreEqual("111-B", laptopReveal.MessagePayload);
            Assert.AreEqual(0.174f, laptopReveal.ModulationDepthM, 1e-4f);
        }

        [Test]
        public void ExteriorDoorPresentation_HidesVeilAndLocksOnlyExteriorKeypadAfterEscape_NotTimeout_AndResetsOnNewSession()
        {
            AmbientMode savedAmbMode = RenderSettings.ambientMode;
            Color savedAmbLight = RenderSettings.ambientLight;
            bool savedFog = RenderSettings.fog;
            Color savedFogCol = RenderSettings.fogColor;
            float savedFogDens = RenderSettings.fogDensity;
            Material savedSky = RenderSettings.skybox;

            GameObject harness = new GameObject("__Test0751TransitionHarness__");
            GameObject veilGo = new GameObject("SecretRoom_ThresholdVeil");
            GameObject outerDoorGo = new GameObject("BuildingA_SouthBay_StorageDoor");
            GameObject otherSafeGo = new GameObject("InteriorSafe_Unrelated");
            GameObject playerGo = new GameObject("__Test0751Player__");
            try
            {
                playerGo.AddComponent<CharacterController>();
                RemanenciaHotelSurvivalTimer timer = playerGo.AddComponent<RemanenciaHotelSurvivalTimer>();

                SecretKeypadDoorController outerDoor = outerDoorGo.AddComponent<SecretKeypadDoorController>();
                outerDoor.doorId = ProgressionIds.DoorBuildingASouth;
                outerDoor.allowInteriorSafetyBypass = true;
                outerDoor.keypadInteractionAnchor = new Vector3(-11.94f, 1.18f, -12.86f);
                outerDoor.interactionRadius = 2.65f;
                outerDoor.interiorThresholdX = -12.04f;
                outerDoor.SetAuthoritativeDailyCode(ProgressionIds.DefaultBuildingASouthAccessCode);

                SecretKeypadDoorController otherSafe = otherSafeGo.AddComponent<SecretKeypadDoorController>();
                otherSafe.doorId = ProgressionIds.SafeBackroomsOmegaVault;
                otherSafe.allowInteriorSafetyBypass = false;
                otherSafe.keypadInteractionAnchor = new Vector3(0f, 1.0f, 0f);
                otherSafe.interactionRadius = 2.65f;
                otherSafe.SetAuthoritativeDailyCode("654321");

                SecretBackroomsTransitionController ctrl = harness.AddComponent<SecretBackroomsTransitionController>();
                ctrl.outerStreetDoor = outerDoor;
                ctrl.thresholdVeilObject = veilGo;

                Vector3 outsideNearDoor = new Vector3(-11.20f, 0.24f, -12.50f);
                Vector3 insideRoomSafety = new Vector3(-12.50f, 0.24f, -12.20f);

                // Initial state on surface: veil visible, door interactive
                ctrl.SetWorldTransitionStateForTest(inBackrooms: false, transitioning: false);
                Assert.IsTrue(veilGo.activeSelf);
                Assert.IsFalse(ctrl.HasCompletedSuccessfulEscape);
                Assert.IsFalse(outerDoor.IsSessionEntryDisabled);
                Assert.IsTrue(outerDoor.IsWithinInteractionRange(outsideNearDoor));

                // --- Timeout return MUST NOT disable future entry or hide veil ---
                RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);
                RenderSettings.fog = false;
                ctrl.CaptureAndApplyBackroomsAtmosphereForTest();
                timer.AdvanceCountdownForTest(RemanenciaHotelSurvivalTimer.DefaultDurationSeconds, activelyInsideHotel: true, isPaused: false);
                Assert.IsTrue(timer.IsEliminated);

                IEnumerator timeoutRoutine = ctrl.CreateSurvivalTimeoutReturnRoutineForTest(timer);
                int guard = 0;
                while (timeoutRoutine.MoveNext() && guard++ < 500) { }

                Assert.IsFalse(ctrl.IsPlayerInBackrooms);
                Assert.IsFalse(ctrl.HasCompletedSuccessfulEscape, "Timeout return must not set successful-escape lockout.");
                Assert.IsTrue(veilGo.activeSelf, "Veil must remain available after timeout so player can retry.");
                Assert.IsTrue(outerDoorGo.activeSelf);
                Assert.IsFalse(outerDoor.IsSessionEntryDisabled);
                Assert.IsTrue(outerDoor.IsWithinInteractionRange(outsideNearDoor));
                Assert.IsTrue(outerDoor.TrySubmitCode(ProgressionIds.DefaultBuildingASouthAccessCode),
                    "Player returned by timeout must still be able to unlock the door and retry.");
                outerDoor.CloseAndRelock();

                // --- Successful normal escape via threshold-of-trust ---
                ctrl.CaptureAndApplyBackroomsAtmosphereForTest();
                IEnumerator escapeRoutine = ctrl.CreateExitRemanenciaRoutineForTest(RemanenciaThresholdOfTrustTrigger.ExitSourceId);
                guard = 0;
                while (escapeRoutine.MoveNext() && guard++ < 500) { }

                Assert.IsFalse(ctrl.IsPlayerInBackrooms);
                Assert.IsTrue(ctrl.HasCompletedSuccessfulEscape, "Normal threshold exit must mark session escape completed.");
                Assert.IsFalse(veilGo.activeSelf, "Threshold veil must be hidden after successful escape.");
                Assert.IsTrue(outerDoorGo.activeSelf, "Exterior door object must remain active and visually intact.");
                Assert.IsFalse(outerDoor.IsOpen);
                Assert.IsFalse(outerDoor.IsUnlocked);
                Assert.IsTrue(outerDoor.IsSessionEntryDisabled);

                // Keypad interaction disabled from outside; code submission rejected; safety exit from inside preserved
                Assert.IsFalse(outerDoor.IsWithinInteractionRange(outsideNearDoor), "Exterior keypad prompt/range must be disabled after escape.");
                Assert.IsFalse(outerDoor.TrySubmitCode(ProgressionIds.DefaultBuildingASouthAccessCode), "Code submission must be rejected after escape.");
                Assert.IsFalse(outerDoor.IsUnlocked);
                Assert.IsTrue(outerDoor.IsWithinInteractionRange(insideRoomSafety), "Interior safety bypass must remain intact.");
                outerDoor.OpenFromInside();
                Assert.IsTrue(outerDoor.IsOpen, "OpenFromInside safety guarantee must remain intact.");
                outerDoor.CloseAndRelock();

                // Unrelated keypad door / interior safe is NOT affected
                Assert.IsFalse(otherSafe.IsSessionEntryDisabled);
                Assert.IsTrue(otherSafe.IsWithinInteractionRange(new Vector3(0.5f, 1.0f, 0f)));
                Assert.IsTrue(otherSafe.TrySubmitCode("654321"));

                // Subsequent occupancy polling cannot reactivate the veil during the same session
                ctrl.SetOccupiedByOtherForTest(true);
                Assert.IsFalse(veilGo.activeSelf);
                ctrl.SetOccupiedByOtherForTest(false);
                Assert.IsFalse(veilGo.activeSelf, "Occupancy polling must not reactivate the veil after successful escape.");

                // --- Starting a genuinely new game/session resets local lockout ---
                ctrl.ResetSessionEscapeLockout();
                Assert.IsFalse(ctrl.HasCompletedSuccessfulEscape);
                Assert.IsFalse(outerDoor.IsSessionEntryDisabled);
                Assert.IsTrue(outerDoor.IsWithinInteractionRange(outsideNearDoor));
                Assert.IsTrue(veilGo.activeSelf, "Veil must return to normal availability after session reset.");
                Assert.IsTrue(outerDoor.TrySubmitCode(ProgressionIds.DefaultBuildingASouthAccessCode));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(harness);
                UnityEngine.Object.DestroyImmediate(veilGo);
                UnityEngine.Object.DestroyImmediate(outerDoorGo);
                UnityEngine.Object.DestroyImmediate(otherSafeGo);
                UnityEngine.Object.DestroyImmediate(playerGo);
                RenderSettings.ambientMode = savedAmbMode;
                RenderSettings.ambientLight = savedAmbLight;
                RenderSettings.fog = savedFog;
                RenderSettings.fogColor = savedFogCol;
                RenderSettings.fogDensity = savedFogDens;
                RenderSettings.skybox = savedSky;
            }
        }
    }
}
#endif
