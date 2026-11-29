using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Implementation 07.31 EditMode test suite covering:
    ///   - Startup initialization at valid Lower (-50.000) and Upper (-46.440) stops.
    ///   - Invalid mid-shaft, out-of-range, inconsistent-door, missing-ref, and duplicate-controller faults.
    ///   - Verified endpoint recovery acknowledgment (succeeds only at safe closed endpoint, never opens doors,
    ///     fails between floors or with doors open/colliders disabled).
    ///   - Subscription idempotency on repeated OnEnable/OnDisable and passenger cleanup.
    ///   - Scene-level Bay 1 mechanical audio wiring (1 controller, 4 cabin AudioSources, 5 WAV clips,
    ///     playOnAwake=false, spatialBlend=1.0, ZERO Bay 2 audio) + save schemaVersion == 1 preservation.
    /// </summary>
    public class RemanenciaElevatorLifecycleRecoveryAudioEditModeTests
    {
        private Scene openedScene;

        [SetUp]
        public void SetUp()
        {
            openedScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(openedScene.IsValid(), "Failed to open BackroomsLevel1Scene.unity.");
            Physics.SyncTransforms();
        }

        [Test]
        public void PureCSharp_StartupEndpoints_InvalidMidShaftAndOutOfRange_AndRecoveryAcknowledgment()
        {
            // 1. Valid Lower initialization
            var smLower = new RemanenciaElevatorTravelStateMachine(-50.000f, 5.0f);
            Assert.AreEqual(ElevatorTravelState.IdleAtLower, smLower.State);
            Assert.AreEqual(ElevatorLandingId.Lower, smLower.CurrentStop);

            // 2. Valid Upper initialization
            var smUpper = new RemanenciaElevatorTravelStateMachine(-46.440f, 5.0f);
            Assert.AreEqual(ElevatorTravelState.IdleAtUpper, smUpper.State);
            Assert.AreEqual(ElevatorLandingId.Upper, smUpper.CurrentStop);

            // 3. Invalid mid-shaft initialization -> Faulted (never snaps!)
            var smMid = new RemanenciaElevatorTravelStateMachine(-48.200f, 5.0f);
            Assert.AreEqual(ElevatorTravelState.Faulted, smMid.State);
            Assert.AreEqual(-48.200f, smMid.CurrentCabinY, 0.0001f);

            // 4. Invalid out-of-range initialization -> Faulted
            var smOut = new RemanenciaElevatorTravelStateMachine(-30.000f, 5.0f);
            Assert.AreEqual(ElevatorTravelState.Faulted, smOut.State);

            // 5. Recovery between floors MUST fail!
            var il = new RemanenciaElevatorDoorInterlock(-48.200f, allowUpperLandingOperation: true);
            Assert.IsFalse(smMid.TryAcknowledgeRecovery(-48.200f, il, anyThresholdObstructed: false, out _, out _),
                "Recovery MUST fail when cabin is between floors.");
            Assert.AreEqual(ElevatorTravelState.Faulted, smMid.State);

            // 6. Fault at valid Upper endpoint with doors open -> recovery MUST fail!
            var ilUpper = new RemanenciaElevatorDoorInterlock(-46.440f, allowUpperLandingOperation: true);
            Assert.IsTrue(ilUpper.RequestOpen(ElevatorLandingId.Upper));
            ilUpper.Step(2.0f, false);
            smUpper.TriggerFault("Test fault at upper");
            Assert.IsFalse(smUpper.TryAcknowledgeRecovery(-46.440f, ilUpper, anyThresholdObstructed: false, out _, out _),
                "Recovery MUST fail when doors are open.");

            // 7. Close doors, disable a collider -> recovery MUST fail!
            Assert.IsTrue(ilUpper.RequestClose(ElevatorLandingId.Upper));
            ilUpper.Step(2.0f, false);
            ilUpper.UpdateColliderStates(true, true, false);
            Assert.IsFalse(smUpper.TryAcknowledgeRecovery(-46.440f, ilUpper, anyThresholdObstructed: false, out _, out _),
                "Recovery MUST fail when any door collider is disabled.");

            // 8. Re-enable colliders, threshold clear -> recovery succeeds at verified Upper endpoint & NEVER opens doors!
            ilUpper.UpdateColliderStates(true, true, true);
            Assert.IsTrue(smUpper.TryAcknowledgeRecovery(-46.440f, ilUpper, anyThresholdObstructed: false, out ElevatorLandingId stop, out _));
            Assert.AreEqual(ElevatorLandingId.Upper, stop);
            Assert.AreEqual(ElevatorTravelState.IdleAtUpper, smUpper.State);
            Assert.IsFalse(smUpper.OpenDoorsOnArrival, "Recovery MUST NOT auto-open doors.");
            Assert.AreEqual(ElevatorDoorState.Closed, ilUpper.UpperState);
            Assert.AreEqual(ElevatorDoorState.Locked, ilUpper.LowerState);
        }

        [Test]
        public void SceneComponents_StartupValidation_InconsistentDoor_MissingRef_DuplicateController_AndIdempotentSubscriptions()
        {
            RemanenciaPassengerElevatorController elev = Object.FindFirstObjectByType<RemanenciaPassengerElevatorController>();
            RemanenciaElevatorAudioController audio = Object.FindFirstObjectByType<RemanenciaElevatorAudioController>();
            Assert.IsNotNull(elev);
            Assert.IsNotNull(audio);

            // 1. Valid serialized baseline startup
            Assert.IsTrue(elev.doorController.ValidateStartupConsistency(out string reason), reason);
            Assert.AreEqual(ElevatorTravelState.IdleAtLower, elev.CurrentState);
            Assert.IsNull(elev.RegisteredPassenger);

            // 2. Repeated Subscribe / Unsubscribe MUST NOT duplicate subscriptions!
            audio.UnsubscribeAuthoritativeEvents();
            Assert.AreEqual(0, audio.ActiveSubscriptionCount);
            audio.SubscribeAuthoritativeEvents();
            audio.SubscribeAuthoritativeEvents();
            Assert.AreEqual(1, audio.ActiveSubscriptionCount);
            audio.UnsubscribeAuthoritativeEvents();

            // 3. Inconsistent door openFraction at startup rejected by ValidateStartupConsistency
            elev.doorController.cabinDoors.ApplyOpenFraction(0.5f);
            Assert.IsFalse(elev.doorController.ValidateStartupConsistency(out _),
                "Partially open cabin door at startup must fail startup consistency check.");
            elev.doorController.cabinDoors.ApplyOpenFraction(0f);

            // 4. Missing reference detected cleanly on isolated temporary controller
            GameObject missingGo = new GameObject("__Test0731_MissingRef__");
            GameObject dupGo = new GameObject("__Test0731_DuplicateCtrl__");
            try
            {
                var missingCtrl = missingGo.AddComponent<RemanenciaPassengerElevatorController>();
                Assert.IsTrue(missingCtrl.IsFaulted, "Controller with missing references must initialize Faulted.");
                Assert.IsFalse(missingCtrl.RequestHallCall(ElevatorLandingId.Upper, out string code));
                Assert.AreEqual("faulted", code);

                // 5. Duplicate controller detection
                var dupCtrl = dupGo.AddComponent<RemanenciaPassengerElevatorController>();
                dupCtrl.cabinRoot = elev.cabinRoot;
                dupCtrl.doorController = elev.doorController;
                Assert.IsTrue(dupCtrl.IsFaulted, "Duplicate controller instance must fail validation into Faulted.");
            }
            finally
            {
                Object.DestroyImmediate(missingGo);
                Object.DestroyImmediate(dupGo);
            }
        }

        [Test]
        public void SceneAudioWiring_Bay1FourSourcesFiveClips_ZeroBay2Audio_SchemaVersion1Intact()
        {
            // 1. Save schemaVersion == 1 strictly preserved (no mid-trip elevator persistence added!)
            Assert.AreEqual(1, ProgressionSaveData.CurrentSchemaVersion);

            // 2. Exactly 1 RemanenciaElevatorAudioController on Bay 1 DoorsRoot
            var audioCtrls = Object.FindObjectsByType<RemanenciaElevatorAudioController>(FindObjectsSortMode.None);
            Assert.AreEqual(1, audioCtrls.Length, "Expected exactly 1 RemanenciaElevatorAudioController (Bay 1 only).");

            RemanenciaElevatorAudioController audio = audioCtrls[0];
            Assert.AreEqual(UpperPassengerElevatorDoorsBuilder.DoorsRootName, audio.gameObject.name);
            Assert.IsNotNull(audio.elevatorController);
            Assert.IsNotNull(audio.doorController);

            // 3. All 4 cabin-mounted 3D AudioSources assigned, non-static, playOnAwake=false, spatialBlend=1.0
            AudioSource[] sources = { audio.motorLoopSource, audio.motorOneShotSource, audio.doorLoopSource, audio.chimeSource };
            foreach (AudioSource src in sources)
            {
                Assert.IsNotNull(src, "All 4 Bay 1 AudioSources must be assigned.");
                Assert.IsFalse(src.playOnAwake, $"{src.name} must have playOnAwake=false in serialized scene.");
                Assert.IsFalse(src.isPlaying, $"{src.name} must not be playing in serialized scene.");
                Assert.AreEqual(1.0f, src.spatialBlend, 0.001f, $"{src.name} must be 3D spatialized.");
                Assert.IsTrue(src.transform.IsChildOf(audio.elevatorController.cabinRoot),
                    $"{src.name} must be mounted under movable Bay 1 cabinRoot.");
                Assert.IsFalse(src.gameObject.isStatic, $"{src.name} must be non-static.");
            }
            Assert.IsTrue(audio.motorLoopSource.loop);
            Assert.IsFalse(audio.motorOneShotSource.loop);
            Assert.IsTrue(audio.doorLoopSource.loop);
            Assert.IsFalse(audio.chimeSource.loop);

            // 4. All 5 original mechanical WAV AudioClips assigned and non-empty
            Assert.IsTrue(audio.HasAllClipsAssigned(out string missing), $"Missing Bay 1 elevator audio clips: {missing}");
            Assert.Greater(audio.motorStartClip.length, 0.1f);
            Assert.Greater(audio.motorLoopClip.length, 1.0f);
            Assert.Greater(audio.motorStopClip.length, 0.1f);
            Assert.Greater(audio.doorSlideClip.length, 0.5f);
            Assert.Greater(audio.arrivalChimeClip.length, 0.5f);

            // 5. ZERO AudioSources or audio controllers on Bay 2!
            GameObject root = GameObject.Find("BackroomsLevel1_Root");
            Transform shell = root.transform.Find("Backrooms_Architecture");
            Transform bay2Open = shell.Find($"{UpperPassengerElevatorShaftBuilder.RootName}/{UpperPassengerElevatorDoorsBuilder.Bay2OpenShaftGroupName}");
            Assert.IsNotNull(bay2Open);
            Assert.AreEqual(0, bay2Open.GetComponentsInChildren<AudioSource>(includeInactive: true).Length,
                "Bay 2 MUST have zero AudioSources.");
            Assert.AreEqual(0, bay2Open.GetComponentsInChildren<RemanenciaElevatorAudioController>(includeInactive: true).Length,
                "Bay 2 MUST have zero audio controllers.");

            // 6. Protected invariants: exact 18 Unity Lights, exact 35 children on Hotel_Elevator_Core
            Assert.AreEqual(18, Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
            GameObject elevCore = GameObject.Find("Hotel_Elevator_Core");
            Assert.IsNotNull(elevCore);
            Assert.AreEqual(35, elevCore.transform.childCount);
        }
    }
}
