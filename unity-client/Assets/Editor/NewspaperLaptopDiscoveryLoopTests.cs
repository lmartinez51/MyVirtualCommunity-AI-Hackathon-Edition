using System;
using System.Collections.Generic;
using System.IO;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor.Tests
{
    public sealed class NewspaperLaptopDiscoveryLoopTests
    {
        private string tempDir;
        private PlayerProgressionService testService;
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "mvc_0741_loop_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            testService = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
            PlayerProgressionService.SetSharedForTesting(testService);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            PlayerProgressionService.ResetSharedForTesting();
            if (!string.IsNullOrEmpty(tempDir) && Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }

        private (GameObject pedestal, GameObject target, RemanenciaNewspaperAttentionDetector detector) CreateTestPedestal()
        {
            var pedestal = new GameObject("TestPedestal");
            pedestal.transform.position = Vector3.zero;
            pedestal.transform.rotation = Quaternion.identity;
            createdObjects.Add(pedestal);

            var target = new GameObject("TestFrontPage");
            target.transform.SetParent(pedestal.transform, false);
            target.transform.localPosition = new Vector3(0f, 1.02f, 0.03f);
            target.transform.localRotation = Quaternion.identity; // +Z faces viewer at +Z

            var detector = pedestal.AddComponent<RemanenciaNewspaperAttentionDetector>();
            detector.AttentionTarget = target.transform;
            detector.RequiredDwellSeconds = 1.35f;
            detector.MaxAttentionDistance = 3.25f;
            detector.MaxViewAngleDegrees = 22.0f;
            detector.MinFrontFaceAlignment = 0.10f;
            detector.AutoSaveOnAttention = true;

            return (pedestal, target, detector);
        }

        private (GameObject laptopRoot, MeshRenderer screenMr, RemanenciaLaptopActivationController controller) CreateTestLaptop(
            RemanenciaNewspaperAttentionDetector detector)
        {
            var laptopRoot = new GameObject("TestLaptopWorkstation");
            createdObjects.Add(laptopRoot);

            var screenGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            screenGo.name = "TestLaptopScreen";
            screenGo.transform.SetParent(laptopRoot.transform, false);
            var mr = screenGo.GetComponent<MeshRenderer>();

            var controller = laptopRoot.AddComponent<RemanenciaLaptopActivationController>();
            controller.TargetScreenRenderer = mr;
            controller.NewspaperAttentionDetector = detector;
            controller.ActivationDelaySeconds = 4.0f;
            controller.BootVisualDurationSeconds = 1.6f;
            controller.WaitUntilPlayerLooksAwayFromNewspaper = true;
            controller.EnableProceduralStartupAudio = false;
            controller.AutoSaveOnActivation = true;

            return (laptopRoot, mr, controller);
        }

        [Test]
        public void Attention_BelowDwellThreshold_DoesNotRegister_AndLookAwayResetsDwell()
        {
            var (_, target, detector) = CreateTestPedestal();
            Vector3 targetPos = target.transform.position;
            Vector3 camOrigin = targetPos + new Vector3(0f, 0f, 1.8f);
            Vector3 camLookAtNewspaper = (targetPos - camOrigin).normalized;

            Assert.IsFalse(detector.EvaluateAttentionRay(camOrigin, camLookAtNewspaper, 0.60f, testService));
            Assert.IsFalse(detector.EvaluateAttentionRay(camOrigin, camLookAtNewspaper, 0.60f, testService));
            Assert.IsTrue(detector.IsPlayerCurrentlyAttending);
            Assert.AreEqual(1.20f, detector.CurrentDwellSeconds, 1e-4f);
            Assert.IsFalse(testService.HasAttendedRemanenciaNewspaper());
            Assert.AreEqual(0, detector.AttentionRecordCountThisSession);

            // Looking away resets dwell timer cleanly
            Assert.IsFalse(detector.EvaluateAttentionRay(camOrigin, Vector3.right, 0.20f, testService));
            Assert.IsFalse(detector.IsPlayerCurrentlyAttending);
            Assert.AreEqual(0f, detector.CurrentDwellSeconds, 1e-4f);
            Assert.IsFalse(testService.HasAttendedRemanenciaNewspaper());
        }

        [Test]
        public void Attention_SustainedValidDwell_RegistersOnceIdempotently()
        {
            var (_, target, detector) = CreateTestPedestal();
            int eventCount = 0;
            detector.OnNewspaperAttended += () => eventCount++;

            Vector3 targetPos = target.transform.position;
            Vector3 camOrigin = targetPos + new Vector3(0f, 0f, 1.8f);
            Vector3 camForward = (targetPos - camOrigin).normalized;

            Assert.IsFalse(detector.EvaluateAttentionRay(camOrigin, camForward, 0.70f, testService));
            Assert.IsTrue(detector.EvaluateAttentionRay(camOrigin, camForward, 0.70f, testService));
            Assert.IsTrue(testService.HasAttendedRemanenciaNewspaper());
            Assert.AreEqual(1, detector.AttentionRecordCountThisSession);
            Assert.AreEqual(1, eventCount);

            // Continued / repeated observation never re-triggers
            Assert.IsFalse(detector.EvaluateAttentionRay(camOrigin, camForward, 2.0f, testService));
            Assert.AreEqual(1, detector.AttentionRecordCountThisSession);
            Assert.AreEqual(1, eventCount);
        }

        [Test]
        public void Attention_ThroughSolidObstruction_OrFromBehind_DoesNotRegister()
        {
            var (_, target, detector) = CreateTestPedestal();
            Vector3 targetPos = target.transform.position;
            Vector3 camOrigin = targetPos + new Vector3(0f, 0f, 2.2f);
            Vector3 camForward = (targetPos - camOrigin).normalized;

            // Place a solid wall collider between camera and newspaper
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            createdObjects.Add(wall);
            wall.transform.position = targetPos + new Vector3(0f, 0f, 1.0f);
            wall.transform.localScale = new Vector3(3.0f, 3.0f, 0.25f);
            Physics.SyncTransforms();

            Assert.IsFalse(detector.EvaluateAttentionRay(camOrigin, camForward, 2.5f, testService));
            Assert.IsFalse(detector.IsPlayerCurrentlyAttending);
            Assert.AreEqual(0f, detector.CurrentDwellSeconds, 1e-4f);
            Assert.IsFalse(testService.HasAttendedRemanenciaNewspaper());

            // Also verify viewing from behind the lectern is rejected by front-face alignment
            UnityEngine.Object.DestroyImmediate(wall);
            Physics.SyncTransforms();
            Vector3 behindOrigin = targetPos + new Vector3(0f, 0f, -1.8f);
            Vector3 behindForward = (targetPos - behindOrigin).normalized;
            Assert.IsFalse(detector.EvaluateAttentionRay(behindOrigin, behindForward, 2.5f, testService));
            Assert.IsFalse(testService.HasAttendedRemanenciaNewspaper());
        }

        [Test]
        public void Attention_DoesNotRecordEvidenceOrEmitJournalNotification()
        {
            var (_, target, detector) = CreateTestPedestal();
            var notifications = new List<ProgressionDiscoveryNotification>();
            testService.OnNewDiscoveryRecorded += n => notifications.Add(n);

            Vector3 targetPos = target.transform.position;
            Vector3 camOrigin = targetPos + new Vector3(0f, 0f, 1.5f);
            Vector3 camForward = (targetPos - camOrigin).normalized;

            Assert.IsTrue(detector.EvaluateAttentionRay(camOrigin, camForward, 1.50f, testService));
            Assert.IsTrue(testService.HasAttendedRemanenciaNewspaper());

            Assert.AreEqual(0, notifications.Count, "Silent attention must never emit a discovery journal toast.");
            Assert.IsFalse(testService.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05),
                "Attention alone must never record newspaper QR evidence discovery.");
            Assert.IsFalse(testService.HasCompletedPrimaryHotelEvidence());

            DiscoveryJournalSnapshot snap = DiscoveryJournalPresenter.BuildSnapshot(testService, isEs: true);
            Assert.AreEqual(0, snap.EvidenceEntries.Count);
        }

        [Test]
        public void LaptopActivation_DormantBeforeAttention_ActivatesOnceAfterDelay_AndNeverReplays()
        {
            var (_, target, detector) = CreateTestPedestal();
            var (_, _, controller) = CreateTestLaptop(detector);
            int activationEvents = 0;
            controller.OnLaptopActivated += () => activationEvents++;
            controller.SyncFromProgression(testService);

            // Scenario 5: Before newspaper attention, laptop stays dormant indefinitely
            for (int i = 0; i < 10; i++)
            {
                Assert.IsFalse(controller.StepActivation(1.5f, testService, overridePlayerAttendingNewspaper: false));
            }
            Assert.AreEqual(LaptopActivationState.Dormant, controller.State);
            Assert.AreEqual(0, controller.ActivationTriggerCount);
            Assert.IsFalse(controller.IsScreenVisuallyIlluminated);
            Assert.IsFalse(testService.HasRemanenciaLaptopActivated());

            // Player observes newspaper silently
            Vector3 targetPos = target.transform.position;
            Vector3 camOrigin = targetPos + new Vector3(0f, 0f, 1.8f);
            Vector3 camForward = (targetPos - camOrigin).normalized;
            Assert.IsTrue(detector.EvaluateAttentionRay(camOrigin, camForward, 1.5f, testService));

            // While still looking at newspaper, delayed activation waits cleanly
            Assert.IsFalse(controller.StepActivation(6.0f, testService));
            Assert.AreEqual(LaptopActivationState.PendingDelay, controller.State);
            Assert.AreEqual(0f, controller.DelayElapsedSeconds, 1e-4f);
            Assert.AreEqual(0, controller.ActivationTriggerCount);

            // Player looks away -> delay counts up, activates once after activationDelaySeconds (4.0 s)
            Assert.IsFalse(detector.EvaluateAttentionRay(camOrigin, Vector3.left, 0.1f, testService));
            Assert.IsFalse(controller.StepActivation(2.0f, testService));
            Assert.AreEqual(LaptopActivationState.PendingDelay, controller.State);
            Assert.AreEqual(2.0f, controller.DelayElapsedSeconds, 1e-4f);

            // Scenario 6: Crosses delay threshold -> triggers activation once
            Assert.IsTrue(controller.StepActivation(2.1f, testService));
            Assert.AreEqual(LaptopActivationState.Activating, controller.State);
            Assert.AreEqual(1, controller.ActivationTriggerCount);
            Assert.AreEqual(1, activationEvents);
            Assert.IsTrue(controller.IsScreenVisuallyIlluminated);
            Assert.IsTrue(testService.HasRemanenciaLaptopActivated());

            // Completes boot ramp -> Active
            Assert.IsFalse(controller.StepActivation(2.0f, testService));
            Assert.AreEqual(LaptopActivationState.Active, controller.State);
            Assert.IsTrue(controller.IsScreenVisuallyIlluminated);

            // Scenario 7: Repeated newspaper observation does not replay activation
            Assert.IsFalse(detector.EvaluateAttentionRay(camOrigin, camForward, 2.0f, testService));
            Assert.IsFalse(controller.StepActivation(10.0f, testService));
            Assert.AreEqual(LaptopActivationState.Active, controller.State);
            Assert.AreEqual(1, controller.ActivationTriggerCount);
            Assert.AreEqual(1, activationEvents);
        }

        [Test]
        public void LaptopActivation_SaveLoadBetweenAttentionAndActivation_NeverGetsStuck_AndActiveSaveNeverReplays()
        {
            var (_, target, detector) = CreateTestPedestal();
            Vector3 targetPos = target.transform.position;
            Vector3 camOrigin = targetPos + new Vector3(0f, 0f, 1.8f);
            Vector3 camForward = (targetPos - camOrigin).normalized;

            // Player attends newspaper and game is saved BEFORE laptop activates
            Assert.IsTrue(detector.EvaluateAttentionRay(camOrigin, camForward, 1.5f, testService));
            Assert.IsTrue(testService.HasAttendedRemanenciaNewspaper());
            Assert.IsFalse(testService.HasRemanenciaLaptopActivated());

            // Simulate quit + reload with fresh progression service & controller
            var reloadedBeforeActivation = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
            var (_, _, controllerAfterReload) = CreateTestLaptop(detector);
            controllerAfterReload.SyncFromProgression(reloadedBeforeActivation);

            Assert.AreEqual(LaptopActivationState.PendingDelay, controllerAfterReload.State,
                "Saving after attention but before laptop activation must resume in PendingDelay on reload.");
            Assert.IsTrue(controllerAfterReload.StepActivation(4.1f, reloadedBeforeActivation, overridePlayerAttendingNewspaper: false));
            Assert.AreEqual(1, controllerAfterReload.ActivationTriggerCount);
            Assert.IsTrue(reloadedBeforeActivation.HasRemanenciaLaptopActivated());

            // Simulate another quit + reload AFTER laptop activation -> restores steady Active without replaying startup
            var reloadedAfterActivation = new PlayerProgressionService(new LocalProgressionStorage(tempDir));
            var (_, _, controllerFinal) = CreateTestLaptop(detector);
            controllerFinal.SyncFromProgression(reloadedAfterActivation);
            Assert.AreEqual(LaptopActivationState.Active, controllerFinal.State);
            Assert.IsTrue(controllerFinal.IsScreenVisuallyIlluminated);
            Assert.AreEqual(0, controllerFinal.ActivationTriggerCount,
                "Already-activated save must restore illuminated state quietly without replaying startup.");
        }

        [Test]
        public void BackroomsScene_Has0741NewspaperLaptopWiring_OpticalRevealDisabled_AndPreserves18Lights()
        {
            Scene scene = EditorSceneManager.OpenScene(PrimaryHotelEvidenceMigration.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject pedestal = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_UmbralFronterizoPedestal");
            Assert.IsNotNull(pedestal);
            var detector = pedestal.GetComponent<RemanenciaNewspaperAttentionDetector>();
            Assert.IsNotNull(detector);
            Assert.IsNotNull(detector.AttentionTarget);
            Assert.IsNull(pedestal.GetComponent<RemanenciaPrimaryClueInteractable>(),
                "Explicit E/R newspaper scanner must be removed from pedestal.");

            GameObject workstation = GameObject.Find("BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_LaptopWorkstation");
            Assert.IsNotNull(workstation);
            var activation = workstation.GetComponent<RemanenciaLaptopActivationController>();
            Assert.IsNotNull(activation);
            Assert.IsNotNull(activation.TargetScreenRenderer);
            Assert.AreEqual("Laptop_DisplayScreen", activation.TargetScreenRenderer.name);
            Assert.AreSame(detector, activation.NewspaperAttentionDetector);

            // Preserve 07.39 optical prototype disabled state & calibration
            var opticalSeq = workstation.GetComponent<RemanenciaOpticalRevealSequence>();
            Assert.IsNotNull(opticalSeq);
            Assert.IsFalse(opticalSeq.enabled, "07.39 optical reveal sequence on laptop must remain disabled.");
            GameObject laptopChild = workstation.transform.Find("RealityBridge_Laptop")?.gameObject;
            Assert.IsNotNull(laptopChild);
            var laptopOptical = laptopChild.GetComponent<RemanenciaTemporalOpticalReveal>();
            Assert.IsNotNull(laptopOptical);
            Assert.IsFalse(laptopOptical.AutoStartOnLoad);

            // Preserve ElRiman_AbandonedLeftShoe & exact 18-light invariant
            Assert.IsNotNull(GameObject.Find("ElRiman_AbandonedLeftShoe"));
            Assert.AreEqual(18, UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        }
    }
}
