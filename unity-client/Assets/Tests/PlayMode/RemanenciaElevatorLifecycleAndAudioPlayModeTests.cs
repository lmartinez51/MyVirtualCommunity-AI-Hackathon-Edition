#if UNITY_INCLUDE_TESTS
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using MyVirtualCommunity.Client;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Tests.PlayMode
{
    /// <summary>
    /// Implementation 07.31 Real Unity PlayMode Lifecycle, Recovery &amp; Mechanical Audio Tests:
    ///   1. Pause/resume during upward travel, downward travel, and door motion (Time.timeScale == 0 &amp; SetPaused).
    ///   2. Passenger disabled/destroyed mid-travel safely releases latch and completes empty dispatch.
    ///   3. Mid-shaft fault keeps all doors locked &amp; rejects recovery; verified-endpoint fault recovers cleanly without opening doors.
    ///   4. Real additive scene unload (both stopped and mid-travel) &amp; clean reload at IdleAtLower without leaks.
    ///   5. Mechanical audio transition event mapping (motor start, motor loop, stop, door slide, single arrival chime,
    ///      rejected requests silent, zero duplicate subscriptions, zero Bay 2 audio).
    /// </summary>
    public class RemanenciaElevatorLifecycleAndAudioPlayModeTests
    {
        private const string SceneName = "BackroomsLevel1Scene";

        private GameObject realPlayerGo;
        private FirstPersonPlayer realPlayer;
        private CharacterController realPlayerCC;
        private GameObject transitionHelperGo;

        private RemanenciaPassengerElevatorController elevator;
        private RemanenciaElevatorDoorController doorCtrl;
        private RemanenciaElevatorAudioController audioCtrl;
        private RemanenciaElevatorDoorInteractable lowerHall;
        private RemanenciaElevatorDoorInteractable upperHall;
        private RemanenciaElevatorDoorInteractable cabinDest;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1.0f;
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone) yield return null;
            yield return null;

            BindSceneReferences();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1.0f;
            if (elevator != null) elevator.SetPaused(false);
            CleanupHelperObjects();
            yield return null;
        }

        private void BindSceneReferences()
        {
            elevator = Object.FindFirstObjectByType<RemanenciaPassengerElevatorController>();
            Assert.IsNotNull(elevator);
            doorCtrl = elevator.doorController;
            Assert.IsNotNull(doorCtrl);
            audioCtrl = Object.FindFirstObjectByType<RemanenciaElevatorAudioController>();
            Assert.IsNotNull(audioCtrl);

            lowerHall = null;
            upperHall = null;
            cabinDest = null;
            foreach (var it in Object.FindObjectsByType<RemanenciaElevatorDoorInteractable>(FindObjectsSortMode.None))
            {
                if (it.zone == ElevatorDoorInteractZone.LowerHallPanel) lowerHall = it;
                if (it.zone == ElevatorDoorInteractZone.UpperHallPanel) upperHall = it;
                if (it.zone == ElevatorDoorInteractZone.CabinDestinationPanel) cabinDest = it;
            }
            Assert.IsNotNull(lowerHall);
            Assert.IsNotNull(upperHall);
            Assert.IsNotNull(cabinDest);
        }

        private void CleanupHelperObjects()
        {
            if (realPlayerGo != null) { Object.Destroy(realPlayerGo); realPlayerGo = null; realPlayer = null; realPlayerCC = null; }
            if (transitionHelperGo != null) { Object.Destroy(transitionHelperGo); transitionHelperGo = null; }
            var envCtrl = Object.FindFirstObjectByType<TimeOfDayEnvironmentController>();
            if (envCtrl != null) Object.Destroy(envCtrl.gameObject);
            var movCtrl = Object.FindFirstObjectByType<NpcWaypointMovementController>();
            if (movCtrl != null) Object.Destroy(movCtrl.gameObject);
        }

        private IEnumerator SpawnRealPlayerInCabin(Vector3 pos)
        {
            transitionHelperGo = new GameObject("__Test0731_RemanenciaContext__");
            var tc = transitionHelperGo.AddComponent<SecretBackroomsTransitionController>();
            tc.SetWorldTransitionStateForTest(inBackrooms: true, transitioning: false);

            realPlayerGo = new GameObject("Player");
            realPlayerGo.transform.position = pos;
            realPlayerCC = realPlayerGo.AddComponent<CharacterController>();
            realPlayerCC.height = 1.80f;
            realPlayerCC.radius = 0.28f;
            realPlayerCC.center = new Vector3(0f, 0.90f, 0f);
            realPlayerCC.skinWidth = 0.04f;
            realPlayerCC.stepOffset = 0.30f;
            realPlayerCC.slopeLimit = 45f;
            realPlayerCC.minMoveDistance = 0.001f;

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(realPlayerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.60f, 0f);
            camGo.AddComponent<Camera>();

            realPlayer = realPlayerGo.AddComponent<FirstPersonPlayer>();
            yield return null;
            realPlayer.ShowControlsOverlay = false;
            yield return null;

            float settleStart = Time.time;
            while (Time.time - settleStart < 0.25f) yield return null;
        }

        [UnityTest]
        public IEnumerator Section0731_PauseResume_UpwardDownwardAndDoorMotion_FreezesAndResumesCleanly()
        {
            yield return SpawnRealPlayerInCabin(new Vector3(2.15f, -49.90f, 5.60f));
            audioCtrl.ResetTelemetryCountersForTest();

            // 1. Start UPWARD travel and pause mid-ascent via Time.timeScale = 0!
            Assert.IsTrue(cabinDest.Interact(realPlayerCC));
            float waitUp = Time.time;
            while (!elevator.IsMoving && Time.time - waitUp < 5.0f) yield return null;
            Assert.AreEqual(ElevatorTravelState.MovingUp, elevator.CurrentState);
            Assert.IsTrue(audioCtrl.IsMotorLoopActive, "Motor loop must be active while moving up.");

            float runUp = Time.time;
            while (Time.time - runUp < 1.2f) yield return null;

            // PAUSE via Time.timeScale = 0
            Time.timeScale = 0f;
            yield return null; // Allow Update() to observe Time.timeScale == 0
            float pausedCabinY = elevator.cabinRoot.position.y;
            Assert.IsTrue(elevator.IsPaused);
            Assert.IsTrue(audioCtrl.IsAudioPaused, "Elevator audio must pause when Time.timeScale == 0.");
            Assert.IsFalse(audioCtrl.IsMotorLoopActive, "Motor loop must not report active while paused.");

            float pausedRealStart = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - pausedRealStart < 0.35f)
            {
                Assert.AreEqual(pausedCabinY, elevator.cabinRoot.position.y, 0.0001f,
                    "Cabin Y MUST remain completely frozen while Time.timeScale == 0.");
                Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.UpperState,
                    "No arrival or door unlock may be fabricated while paused.");
                yield return null;
            }

            // RESUME via Time.timeScale = 1
            Time.timeScale = 1.0f;
            yield return null;
            Assert.IsFalse(elevator.IsPaused);
            Assert.IsFalse(audioCtrl.IsAudioPaused);
            Assert.IsTrue(audioCtrl.IsMotorLoopActive, "Motor loop must resume seamlessly without duplicating start.");

            float finishUp = Time.time;
            while (elevator.IsMoving && Time.time - finishUp < 10.0f) yield return null;
            Assert.AreEqual(-46.440f, elevator.cabinRoot.position.y, 0.001f);
            Assert.AreEqual(1, audioCtrl.MotorStartCount, "Pause/resume must NOT duplicate motor start.");
            Assert.AreEqual(1, audioCtrl.ArrivalChimeCount, "Arrival chime must fire exactly once after verified Upper arrival.");
            Assert.IsFalse(audioCtrl.IsMotorLoopActive, "Motor loop must stop on verified Upper arrival.");

            // 2. PAUSE DURING DOOR OPENING -> freeze openFraction -> RESUME cleanly!
            float waitDoorStart = Time.time;
            while (doorCtrl.Interlock.UpperOpenFraction < 0.15f && Time.time - waitDoorStart < 3.0f) yield return null;
            Assert.IsTrue(doorCtrl.IsDoorMotionActive);
            Assert.IsTrue(audioCtrl.IsDoorLoopActive);

            Time.timeScale = 0f;
            yield return null;
            float frozenOpenFrac = doorCtrl.Interlock.UpperOpenFraction;
            float doorPauseStart = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - doorPauseStart < 0.30f)
            {
                Assert.AreEqual(frozenOpenFrac, doorCtrl.Interlock.UpperOpenFraction, 0.0001f,
                    "Door openFraction MUST stay frozen while paused.");
                Assert.IsFalse(audioCtrl.IsDoorLoopActive, "Door audio loop must pause when paused.");
                yield return null;
            }

            Time.timeScale = 1.0f;
            float waitOpenDone = Time.time;
            while (doorCtrl.Interlock.UpperState != ElevatorDoorState.Open && Time.time - waitOpenDone < 5.0f) yield return null;
            Assert.AreEqual(ElevatorDoorState.Open, doorCtrl.Interlock.UpperState);
            Assert.IsFalse(audioCtrl.IsDoorLoopActive, "Door audio loop must stop once doors finish opening.");

            // 3. Start DOWNWARD travel and pause via SetPaused(true) -> freeze -> resume -> Lower arrival!
            Assert.IsTrue(cabinDest.Interact(realPlayerCC));
            float waitDown = Time.time;
            while (elevator.CurrentState != ElevatorTravelState.MovingDown && Time.time - waitDown < 6.0f) yield return null;
            float runDown = Time.time;
            while (Time.time - runDown < 1.0f) yield return null;

            elevator.SetPaused(true);
            yield return null;
            float pausedDownY = elevator.cabinRoot.position.y;
            float downPauseStart = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - downPauseStart < 0.30f)
            {
                Assert.AreEqual(pausedDownY, elevator.cabinRoot.position.y, 0.0001f,
                    "Cabin Y MUST freeze during SetPaused(true) on descent.");
                yield return null;
            }

            elevator.SetPaused(false);
            float finishDown = Time.time;
            while (elevator.IsMoving && Time.time - finishDown < 10.0f) yield return null;
            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.001f);
            Assert.AreEqual(2, audioCtrl.ArrivalChimeCount, "Arrival chime must fire once on Upper and once on Lower.");
        }

        [UnityTest]
        public IEnumerator Section0731_PassengerDestroyedMidTravel_ReleasesLatchAndCompletesEmptyDispatch()
        {
            yield return SpawnRealPlayerInCabin(new Vector3(2.15f, -49.90f, 5.60f));
            audioCtrl.ResetTelemetryCountersForTest();

            Assert.IsTrue(cabinDest.Interact(realPlayerCC));
            float waitMove = Time.time;
            while (!elevator.IsMoving && Time.time - waitMove < 5.0f) yield return null;
            Assert.AreSame(realPlayerCC, elevator.RegisteredPassenger);

            float partWay = Time.time;
            while (Time.time - partWay < 1.0f) yield return null;

            // Destroy passenger GameObject mid-travel!
            Object.Destroy(realPlayerGo);
            realPlayerGo = null;
            realPlayer = null;
            realPlayerCC = null;
            yield return null;
            yield return null;

            Assert.IsNull(elevator.RegisteredPassenger, "Destroyed passenger reference MUST be released immediately.");
            Assert.IsFalse(elevator.IsFaulted, "Passenger disappearance must NOT cause a spurious fault.");
            Assert.IsTrue(elevator.IsMoving, "Cabin must safely continue scheduled travel as empty dispatch.");
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.UpperState, "Doors must remain locked until verified arrival.");

            float waitArrive = Time.time;
            while (elevator.IsMoving && Time.time - waitArrive < 10.0f) yield return null;
            Assert.AreEqual(-46.440f, elevator.cabinRoot.position.y, 0.001f);
            Assert.AreEqual(1, audioCtrl.ArrivalChimeCount);
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.LowerState);
        }

        [UnityTest]
        public IEnumerator Section0731_FaultAndRecovery_EndpointRecoverySucceedsNoAutoOpen_MidShaftRecoveryRejected()
        {
            audioCtrl.ResetTelemetryCountersForTest();

            // 1. Trigger fault while stationary at verified Lower endpoint (-50.000, doors closed)
            elevator.TriggerFault("Simulated endpoint fault");
            Assert.IsTrue(elevator.IsFaulted);
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.LowerState);
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.UpperState);
            Assert.IsFalse(lowerHall.Interact(null), "Requests must be rejected while Faulted.");
            Assert.AreEqual(0, audioCtrl.MotorStartCount, "Faulted rejected requests must NOT trigger motor sound.");

            // Acknowledge recovery at verified Lower endpoint -> succeeds WITHOUT opening any doors!
            Assert.IsTrue(elevator.TryAcknowledgeRecovery(out string recMsg), recMsg);
            Assert.IsFalse(elevator.IsFaulted);
            Assert.AreEqual(ElevatorTravelState.IdleAtLower, elevator.CurrentState);
            Assert.AreEqual(ElevatorDoorState.Closed, doorCtrl.Interlock.LowerState,
                "Recovery MUST NOT automatically open Lower doors.");
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.UpperState);
            Assert.AreEqual(0f, doorCtrl.lowerLandingDoors.OpenFraction, 0.0001f);

            // 2. Dispatch empty trip to Upper, then fault mid-shaft -> recovery MUST fail & doors stay Locked!
            Assert.IsTrue(upperHall.Interact(null));
            float waitMove = Time.time;
            while (!elevator.IsMoving && Time.time - waitMove < 5.0f) yield return null;
            float runMid = Time.time;
            while (Time.time - runMid < 1.5f) yield return null;

            Assert.IsTrue(audioCtrl.IsMotorLoopActive);
            elevator.TriggerFault("Simulated mid-shaft fault");
            float faultY = elevator.cabinRoot.position.y;
            Assert.Greater(faultY, -49.90f);
            Assert.Less(faultY, -46.50f);
            Assert.IsFalse(audioCtrl.IsMotorLoopActive, "Motor loop MUST stop immediately on fault.");
            Assert.AreEqual(0, audioCtrl.ArrivalChimeCount, "Arrival chime MUST NOT fire on fault.");

            Assert.IsFalse(elevator.TryAcknowledgeRecovery(out string midMsg),
                "Recovery MUST be rejected when cabin is between floors.");
            Assert.IsTrue(elevator.IsFaulted);
            Assert.AreEqual(faultY, elevator.cabinRoot.position.y, 0.0001f, "Mid-shaft fault must never snap cabin.");
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.LowerState);
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.UpperState);
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.CabinState);
        }

        [UnityTest]
        public IEnumerator Section0731_RealAdditiveSceneUnload_StoppedAndMidTravel_AndReloadAtSafeBaseline()
        {
            // Create a minimal host scene so BackroomsLevel1Scene can be loaded & unloaded additively like production!
            Scene hostScene = SceneManager.CreateScene("__Test0731_AdditiveHost__");
            SceneManager.SetActiveScene(hostScene);

            // Unload the initial Single-loaded BackroomsLevel1Scene
            AsyncOperation unloadInitial = SceneManager.UnloadSceneAsync(SceneName);
            while (unloadInitial != null && !unloadInitial.isDone) yield return null;

            // 1. Additive load -> verify safe startup -> unload while STOPPED
            AsyncOperation load1 = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
            while (!load1.isDone) yield return null;
            yield return null;

            BindSceneReferences();
            Assert.AreEqual(ElevatorTravelState.IdleAtLower, elevator.CurrentState);
            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.001f);

            AsyncOperation unloadStopped = SceneManager.UnloadSceneAsync(SceneName);
            while (!unloadStopped.isDone) yield return null;
            yield return null;

            Assert.AreEqual(0, Object.FindObjectsByType<RemanenciaElevatorAudioController>(FindObjectsSortMode.None).Length,
                "No persistent DontDestroyOnLoad elevator audio controller may remain after unload.");

            // 2. Additive load -> start real upward movement -> unload MID-TRAVEL!
            AsyncOperation load2 = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
            while (!load2.isDone) yield return null;
            yield return null;

            BindSceneReferences();
            Assert.IsTrue(upperHall.Interact(null));
            float waitMove = Time.time;
            while (!elevator.IsMoving && Time.time - waitMove < 5.0f) yield return null;
            float runPart = Time.time;
            while (Time.time - runPart < 1.0f) yield return null;
            Assert.IsTrue(audioCtrl.IsMotorLoopActive);

            AsyncOperation unloadMoving = SceneManager.UnloadSceneAsync(SceneName);
            while (!unloadMoving.isDone) yield return null;
            yield return null;

            Assert.AreEqual(0, Object.FindObjectsByType<RemanenciaPassengerElevatorController>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(0, Object.FindObjectsByType<RemanenciaElevatorAudioController>(FindObjectsSortMode.None).Length);

            // 3. Reload fresh -> MUST initialize cleanly at canonical IdleAtLower (-50.000, doors closed, zero audio playing)!
            AsyncOperation load3 = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
            while (!load3.isDone) yield return null;
            yield return null;

            BindSceneReferences();
            Assert.AreEqual(ElevatorTravelState.IdleAtLower, elevator.CurrentState);
            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.001f);
            Assert.AreEqual(0f, doorCtrl.lowerLandingDoors.OpenFraction, 0.0001f);
            Assert.IsFalse(audioCtrl.IsMotorLoopActive);
            Assert.IsFalse(audioCtrl.IsDoorLoopActive);

            // Clean up additive scene before teardown
            AsyncOperation finalUnload = SceneManager.UnloadSceneAsync(SceneName);
            while (finalUnload != null && !finalUnload.isDone) yield return null;
        }

        [UnityTest]
        public IEnumerator Section0731_MechanicalAudioEvents_ExactMapping_RejectedRequestsSilent_AndZeroBay2Audio()
        {
            audioCtrl.ResetTelemetryCountersForTest();

            // 1. Repeated OnDisable / OnEnable must NEVER duplicate event subscriptions
            audioCtrl.enabled = false;
            yield return null;
            Assert.AreEqual(0, audioCtrl.ActiveSubscriptionCount);
            audioCtrl.enabled = true;
            yield return null;
            Assert.AreEqual(1, audioCtrl.ActiveSubscriptionCount);

            // 2. Same-floor no-op at Lower must NOT trigger motor start or arrival chime (only door motion!)
            Assert.IsTrue(lowerHall.Interact(null));
            float openWait = Time.time;
            while (doorCtrl.Interlock.LowerState != ElevatorDoorState.Open && Time.time - openWait < 5.0f) yield return null;
            Assert.AreEqual(0, audioCtrl.MotorStartCount, "Same-floor door open must NOT trigger motor start.");
            Assert.AreEqual(0, audioCtrl.ArrivalChimeCount, "Same-floor door open must NOT trigger arrival chime.");
            Assert.GreaterOrEqual(audioCtrl.DoorLoopStartCount, 1, "Door slide audio must activate during opening.");
            Assert.AreEqual(audioCtrl.DoorLoopStartCount, audioCtrl.DoorLoopStopCount, "Door slide audio must stop once open.");

            // 3. Dispatch empty ride Lower -> Upper, spam conflicting calls mid-travel -> ZERO duplicate audio!
            Assert.IsTrue(upperHall.Interact(null));
            float waitMove = Time.time;
            while (!elevator.IsMoving && Time.time - waitMove < 6.0f) yield return null;

            Assert.AreEqual(1, audioCtrl.MotorStartCount);
            Assert.AreEqual(1, audioCtrl.MotorLoopStartCount);
            Assert.IsTrue(audioCtrl.IsMotorLoopActive);

            // Spam conflicting / duplicate calls mid-travel
            Assert.IsFalse(lowerHall.Interact(null));
            Assert.IsFalse(upperHall.Interact(null));
            Assert.IsFalse(upperHall.Interact(null));
            Assert.AreEqual(1, audioCtrl.MotorStartCount, "Rejected mid-travel requests must NOT trigger extra motor starts.");

            float waitArrive = Time.time;
            while (elevator.IsMoving && Time.time - waitArrive < 10.0f) yield return null;
            float waitUpperOpen = Time.time;
            while (doorCtrl.Interlock.UpperState != ElevatorDoorState.Open && Time.time - waitUpperOpen < 5.0f) yield return null;

            Assert.AreEqual(1, audioCtrl.MotorStartCount);
            Assert.AreEqual(1, audioCtrl.MotorLoopStartCount);
            Assert.AreEqual(1, audioCtrl.MotorLoopStopCount);
            Assert.AreEqual(1, audioCtrl.MotorStopCount);
            Assert.AreEqual(1, audioCtrl.ArrivalChimeCount);
            Assert.IsFalse(audioCtrl.IsMotorLoopActive);
            Assert.IsFalse(audioCtrl.IsDoorLoopActive);

            // 4. Confirm Bay 2 has ZERO AudioSources in live PlayMode scene
            GameObject bay2Open = GameObject.Find("Bay2Shaft_OpenUnfinished");
            Assert.IsNotNull(bay2Open);
            Assert.AreEqual(0, bay2Open.GetComponentsInChildren<AudioSource>(includeInactive: true).Length,
                "Bay 2 must have ZERO AudioSources in PlayMode.");
        }
    }
}
#endif
