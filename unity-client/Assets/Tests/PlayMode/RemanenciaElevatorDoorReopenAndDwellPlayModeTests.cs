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
    /// Implementation 07.32 Real Unity PlayMode Verification Suite (actual FirstPersonPlayer):
    ///   - 8.1 Exact creator-reported upper-floor &amp; lower-floor manual close -> reopen &amp; idle-state reproduction.
    ///   - 8.2 Automatic 5.0 s open-door dwell closing (exact timing, cabin stationary, door audio only).
    ///   - 8.3 Manual close before timeout cancels dwell cleanly and allows immediate reopen.
    ///   - 8.4 Reopening &amp; mid-motion direction reversal with continuous leaf positions and active colliders.
    ///   - 8.5 Anti-pinch priority over automatic close + fresh 5.0 s dwell retry + cabin interior allows auto-close.
    ///   - 8.6 Pause freezes dwell timer + explicit upward/downward trips after manual or auto close.
    /// </summary>
    public class RemanenciaElevatorDoorReopenAndDwellPlayModeTests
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
        private RemanenciaElevatorDoorInteractable cabinDoor;
        private RemanenciaElevatorDoorInteractable cabinDest;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1.0f;
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadOp);
            while (!loadOp.isDone) yield return null;
            yield return null;

            elevator = Object.FindFirstObjectByType<RemanenciaPassengerElevatorController>();
            Assert.IsNotNull(elevator);
            doorCtrl = elevator.doorController;
            Assert.IsNotNull(doorCtrl);
            audioCtrl = Object.FindFirstObjectByType<RemanenciaElevatorAudioController>();
            Assert.IsNotNull(audioCtrl);

            foreach (var it in Object.FindObjectsByType<RemanenciaElevatorDoorInteractable>(FindObjectsSortMode.None))
            {
                if (it.zone == ElevatorDoorInteractZone.LowerHallPanel) lowerHall = it;
                if (it.zone == ElevatorDoorInteractZone.UpperHallPanel) upperHall = it;
                if (it.zone == ElevatorDoorInteractZone.CabinInterior) cabinDoor = it;
                if (it.zone == ElevatorDoorInteractZone.CabinDestinationPanel) cabinDest = it;
            }
            Assert.IsNotNull(lowerHall);
            Assert.IsNotNull(upperHall);
            Assert.IsNotNull(cabinDoor);
            Assert.IsNotNull(cabinDest);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1.0f;
            if (elevator != null) elevator.SetPaused(false);
            if (realPlayerGo != null) { Object.Destroy(realPlayerGo); realPlayerGo = null; realPlayer = null; realPlayerCC = null; }
            if (transitionHelperGo != null) { Object.Destroy(transitionHelperGo); transitionHelperGo = null; }
            var envCtrl = Object.FindFirstObjectByType<TimeOfDayEnvironmentController>();
            if (envCtrl != null) Object.Destroy(envCtrl.gameObject);
            var movCtrl = Object.FindFirstObjectByType<NpcWaypointMovementController>();
            if (movCtrl != null) Object.Destroy(movCtrl.gameObject);
            yield return null;
        }

        private IEnumerator SpawnActualFirstPersonPlayer(Vector3 pos)
        {
            transitionHelperGo = new GameObject("__Test0732_RemanenciaContext__");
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

            float settle = Time.time;
            while (Time.time - settle < 0.25f) yield return null;
        }

        private void RepositionRealPlayer(Vector3 pos)
        {
            realPlayerCC.enabled = false;
            realPlayerGo.transform.position = pos;
            realPlayerCC.enabled = true;
            Physics.SyncTransforms();
        }

        private IEnumerator WaitForDoorState(ElevatorLandingId landing, ElevatorDoorState expected, float timeout = 7.0f)
        {
            float start = Time.time;
            while (Time.time - start < timeout && doorCtrl.Interlock.GetLandingState(landing) != expected)
            {
                yield return null;
            }
            Assert.AreEqual(expected, doorCtrl.Interlock.GetLandingState(landing),
                $"Timed out waiting for {landing} doors to reach {expected} (actual={doorCtrl.Interlock.GetLandingState(landing)}).");
        }

        [UnityTest]
        public IEnumerator Section8_1_UpperAndLowerStop_ManualClose_ThenReopenAndOperate_NeverStuckInTransit()
        {
            // 1-3. Start at lower stop, open lower doors, board cabin with real FirstPersonPlayer
            yield return SpawnActualFirstPersonPlayer(new Vector3(4.10f, -49.96f, 5.85f));
            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.002f);
            Assert.IsTrue(lowerHall.Interact(realPlayerCC));
            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Open);

            RepositionRealPlayer(new Vector3(2.15f, -49.90f, 5.60f));
            float settle = Time.time;
            while (Time.time - settle < 0.25f) yield return null;

            // 4. Equivalent Lower-stop check: manually close lower doors -> IdleAtLower -> reopen -> close cleanly
            Assert.IsTrue(cabinDoor.Interact(realPlayerCC));
            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Closed);
            yield return null;
            yield return null;

            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.002f);
            Assert.AreEqual(ElevatorTravelState.IdleAtLower, elevator.CurrentState);
            Assert.IsFalse(elevator.IsPhysicallyInTransit);
            Assert.IsFalse(elevator.HasActiveTravelRequest);
            Assert.AreEqual("[E] Open elevator doors", cabinDoor.GetPromptText(false));

            // Reopen lower doors at Lower stop via [E]
            Assert.IsTrue(cabinDoor.Interact(realPlayerCC));
            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Open);
            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.002f);
            Assert.AreEqual("[E] Close elevator doors", cabinDoor.GetPromptText(false));

            // Close lower doors again before explicit destination request
            Assert.IsTrue(cabinDoor.Interact(realPlayerCC));
            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Closed);
            yield return null;
            Assert.AreEqual(ElevatorTravelState.IdleAtLower, elevator.CurrentState);

            // 5-10. Request Upper floor via CabinDestinationPanel -> ride to Upper -> Upper doors unlock & open
            Assert.IsTrue(cabinDest.Interact(realPlayerCC));
            float waitMove = Time.time;
            while (!elevator.IsMoving && Time.time - waitMove < 5.0f) yield return null;
            Assert.AreEqual(ElevatorTravelState.MovingUp, elevator.CurrentState);
            Assert.AreEqual("Elevator in transit", cabinDoor.GetPromptText(false));

            float waitArrive = Time.time;
            while (elevator.IsMoving && Time.time - waitArrive < 10.0f) yield return null;
            Assert.AreEqual(-46.440f, elevator.cabinRoot.position.y, 0.002f);
            yield return WaitForDoorState(ElevatorLandingId.Upper, ElevatorDoorState.Open);

            // 11-15. Manually close upper doors using [E] -> cabin stays at Upper, IdleAtUpper, NO "Elevator in transit"!
            Assert.IsTrue(cabinDoor.Interact(realPlayerCC));
            yield return WaitForDoorState(ElevatorLandingId.Upper, ElevatorDoorState.Closed);
            yield return null;
            yield return null;

            Assert.AreEqual(-46.440f, elevator.cabinRoot.position.y, 0.002f);
            Assert.IsFalse(elevator.IsMoving);
            Assert.IsFalse(elevator.IsPhysicallyInTransit);
            Assert.AreEqual(ElevatorTravelState.IdleAtUpper, elevator.CurrentState);
            Assert.IsFalse(elevator.HasActiveTravelRequest);

            string doorPrompt = cabinDoor.GetPromptText(false);
            string destPrompt = cabinDest.GetPromptText(false);
            Assert.AreEqual("[E] Open elevator doors", doorPrompt);
            Assert.AreEqual("[E] Go to lower floor", destPrompt);
            Assert.IsFalse(doorPrompt.ToLowerInvariant().Contains("transit"));
            Assert.IsFalse(destPrompt.ToLowerInvariant().Contains("transit"));

            // 16-19. Press [E] again at CabinInterior -> Upper doors MUST reopen cleanly, cabin stays at Upper!
            Assert.IsTrue(cabinDoor.Interact(realPlayerCC));
            yield return WaitForDoorState(ElevatorLandingId.Upper, ElevatorDoorState.Open);
            Assert.AreEqual(-46.440f, elevator.cabinRoot.position.y, 0.002f);
            Assert.IsFalse(elevator.IsMoving);
            Assert.IsFalse(elevator.HasActiveTravelRequest);
        }

        [UnityTest]
        public IEnumerator Section8_2_AutomaticOpenDoorDwell_5Seconds_StationaryAndDoorAudioOnly()
        {
            yield return SpawnActualFirstPersonPlayer(new Vector3(4.10f, -49.96f, 5.85f));
            audioCtrl.ResetTelemetryCountersForTest();
            Assert.AreEqual(5.0f, doorCtrl.doorOpenDwellSeconds, 0.001f);

            // 1-2. Open lower doors -> confirm dwell timer is NOT active while opening!
            Assert.IsTrue(lowerHall.Interact(realPlayerCC));
            float openMid = Time.time;
            while (doorCtrl.Interlock.LowerOpenFraction < 0.30f && Time.time - openMid < 3.0f) yield return null;
            Assert.AreEqual(ElevatorDoorState.Opening, doorCtrl.Interlock.LowerState);
            Assert.IsFalse(doorCtrl.IsDwellTimerActive, "Dwell timer MUST NOT start while doors are still opening.");

            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Open);
            yield return null;
            Assert.IsTrue(doorCtrl.IsDwellTimerActive, "Dwell timer must activate once fully open & unobstructed.");

            // 3. Remain open prior to 5.0 s (check at 3.5 s)
            float dwellStart = Time.time;
            while (Time.time - dwellStart < 3.5f)
            {
                Assert.AreEqual(ElevatorDoorState.Open, doorCtrl.Interlock.LowerState,
                    "Doors must stay open prior to 5.0 s dwell expiration.");
                yield return null;
            }

            // 4-9. Wait past 5.0 s -> auto-closes synchronously, cabin stationary, door audio only (zero motor/chime!)
            int autoBefore = doorCtrl.AutoCloseTriggerCount;
            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Closed, timeout: 6.0f);
            yield return null;

            Assert.AreEqual(autoBefore + 1, doorCtrl.AutoCloseTriggerCount, "Automatic close must fire once after 5.0 s dwell.");
            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.002f, "Auto-close must keep cabin stationary.");
            Assert.AreEqual(ElevatorTravelState.IdleAtLower, elevator.CurrentState);
            Assert.IsFalse(elevator.HasActiveTravelRequest);
            Assert.AreEqual(0, audioCtrl.MotorStartCount, "Auto-close must NOT trigger motor start.");
            Assert.AreEqual(0, audioCtrl.MotorLoopStartCount, "Auto-close must NOT trigger motor loop.");
            Assert.AreEqual(0, audioCtrl.ArrivalChimeCount, "Auto-close must NOT trigger arrival chime.");
            Assert.AreEqual(2, audioCtrl.DoorLoopStartCount, "Door slide audio must run once on open and once on auto-close.");
            Assert.AreEqual(2, audioCtrl.DoorLoopStopCount, "Door slide audio must stop cleanly after both transitions.");
        }

        [UnityTest]
        public IEnumerator Section8_3_ManualCloseBeforeDwellTimeout_CancelsTimer_NoDuplicateClose_AndReopensCleanly()
        {
            yield return SpawnActualFirstPersonPlayer(new Vector3(2.15f, -49.90f, 5.60f));
            Assert.IsTrue(cabinDoor.Interact(realPlayerCC));
            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Open);

            // Wait 1.5 s (< 5.0 s) then manually close
            float waitShort = Time.time;
            while (Time.time - waitShort < 1.5f) yield return null;
            Assert.IsTrue(doorCtrl.IsDwellTimerActive);
            Assert.Greater(doorCtrl.CurrentDwellElapsedSeconds, 1.0f);

            int autoBefore = doorCtrl.AutoCloseTriggerCount;
            Assert.IsTrue(cabinDoor.Interact(realPlayerCC));
            Assert.IsFalse(doorCtrl.IsDwellTimerActive, "Manual close must cancel dwell timer immediately.");
            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Closed);

            // Wait another 1.0 s -> confirm zero duplicate auto-close and cabin stays IdleAtLower
            float waitIdle = Time.time;
            while (Time.time - waitIdle < 1.0f) yield return null;
            Assert.AreEqual(autoBefore, doorCtrl.AutoCloseTriggerCount, "Canceled dwell must NOT trigger a duplicate auto-close.");
            Assert.AreEqual(ElevatorTravelState.IdleAtLower, elevator.CurrentState);

            // Subsequent [E] immediately reopens cleanly!
            Assert.IsTrue(cabinDoor.Interact(realPlayerCC));
            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Open);
        }

        [UnityTest]
        public IEnumerator Section8_4_ReopeningAndMidMotionReversal_ContinuousLeavesCollidersAndCoherentAudio()
        {
            yield return SpawnActualFirstPersonPlayer(new Vector3(2.15f, -49.90f, 5.60f));
            audioCtrl.ResetTelemetryCountersForTest();

            // 1. Start opening -> reverse partway through opening to Closing -> verify continuous fraction!
            Assert.IsTrue(cabinDoor.Interact(realPlayerCC));
            float waitPartOpen = Time.time;
            while (doorCtrl.Interlock.LowerOpenFraction < 0.45f && Time.time - waitPartOpen < 3.0f) yield return null;
            float fracBeforeCloseRev = doorCtrl.Interlock.LowerOpenFraction;
            Assert.IsTrue(doorCtrl.cabinDoors.AreCollidersEnabled());

            Assert.IsTrue(cabinDoor.Interact(realPlayerCC), "Mid-opening [E] must reverse to Closing.");
            Assert.AreEqual(ElevatorDoorState.Closing, doorCtrl.Interlock.LowerState);
            Assert.AreEqual(fracBeforeCloseRev, doorCtrl.Interlock.LowerOpenFraction, 0.05f,
                "Reversing mid-opening must preserve leaf position continuously without snapping.");

            // 2. Reverse partway through closing back to Opening -> continuous fraction, zero duplicate audio!
            float waitPartClose = Time.time;
            while (doorCtrl.Interlock.LowerOpenFraction > 0.25f && Time.time - waitPartClose < 3.0f) yield return null;
            float fracBeforeOpenRev = doorCtrl.Interlock.LowerOpenFraction;
            Assert.AreEqual("[E] Reopen elevator doors", cabinDoor.GetPromptText(false));

            Assert.IsTrue(cabinDoor.Interact(realPlayerCC), "Mid-closing [E] must reverse to Opening.");
            Assert.AreEqual(ElevatorDoorState.Opening, doorCtrl.Interlock.LowerState);
            Assert.AreEqual(fracBeforeOpenRev, doorCtrl.Interlock.LowerOpenFraction, 0.05f,
                "Reversing mid-closing must preserve leaf position continuously without snapping.");
            Assert.IsTrue(doorCtrl.cabinDoors.AreCollidersEnabled());

            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Open);
            Assert.AreEqual(1, audioCtrl.DoorLoopStartCount, "Continuous reversal must NOT spawn duplicate overlapping door audio.");
            Assert.AreEqual(1, audioCtrl.DoorLoopStopCount, "Door audio must stop cleanly once open.");
        }

        [UnityTest]
        public IEnumerator Section8_5_AntiPinchPriorityOverAutoClose_Fresh5sRetry_AndCabinInteriorAllowsAutoClose()
        {
            // Use shorter 1.5 s dwell for fast, deterministic PlayMode test while verifying exact dwell reset & retry
            // (default 5.0 s is already verified in Section8_2 and EditMode!)
            yield return SpawnActualFirstPersonPlayer(new Vector3(4.10f, -49.96f, 5.85f));
            doorCtrl.doorOpenDwellSeconds = 1.5f;

            // Open lower doors
            Assert.IsTrue(lowerHall.Interact(realPlayerCC));
            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Open);

            // 1. Place player INSIDE doorway threshold -> dwell MUST hold reset & doors MUST NOT close on player!
            RepositionRealPlayer(new Vector3(3.08f, -49.96f, 5.85f));
            yield return null;
            Assert.IsTrue(doorCtrl.IsThresholdObstructed(ElevatorLandingId.Lower));

            float holdObstructed = Time.time;
            while (Time.time - holdObstructed < 2.1f)
            {
                Assert.AreEqual(ElevatorDoorState.Open, doorCtrl.Interlock.LowerState,
                    "Obstructed doorway MUST block automatic closing.");
                Assert.IsFalse(doorCtrl.IsDwellTimerActive, "Dwell timer must stay reset while doorway is obstructed.");
                yield return null;
            }

            // 2. Move player safely INSIDE cabin away from doorway -> fresh dwell begins and auto-closes cleanly!
            RepositionRealPlayer(new Vector3(2.00f, -49.90f, 5.60f));
            yield return null;
            Assert.IsFalse(doorCtrl.IsThresholdObstructed(ElevatorLandingId.Lower),
                "Player standing normally inside cabin away from doorway must NOT obstruct threshold.");

            float clearStart = Time.time;
            while (Time.time - clearStart < 0.8f)
            {
                Assert.AreEqual(ElevatorDoorState.Open, doorCtrl.Interlock.LowerState,
                    "Fresh dwell must count full duration after obstruction clears.");
                yield return null;
            }

            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Closed, timeout: 4.0f);
            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.002f);
            Assert.AreEqual(ElevatorTravelState.IdleAtLower, elevator.CurrentState);
        }

        [UnityTest]
        public IEnumerator Section8_6_PauseFreezesDwellTimer_AndExplicitTripsAfterAutoCloseBothDirections()
        {
            yield return SpawnActualFirstPersonPlayer(new Vector3(2.15f, -49.90f, 5.60f));
            doorCtrl.doorOpenDwellSeconds = 2.0f;

            // 1. Open doors -> advance dwell ~0.8s -> PAUSE (Time.timeScale = 0) -> confirm dwell freezes!
            Assert.IsTrue(cabinDoor.Interact(realPlayerCC));
            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Open);
            float prePause = Time.time;
            while (Time.time - prePause < 0.8f) yield return null;

            Time.timeScale = 0f;
            yield return null;
            float frozenDwell = doorCtrl.CurrentDwellElapsedSeconds;
            Assert.Greater(frozenDwell, 0.5f);

            float realPauseStart = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - realPauseStart < 1.5f)
            {
                Assert.AreEqual(frozenDwell, doorCtrl.CurrentDwellElapsedSeconds, 0.001f,
                    "Dwell countdown MUST freeze completely while Time.timeScale == 0.");
                Assert.AreEqual(ElevatorDoorState.Open, doorCtrl.Interlock.LowerState);
                yield return null;
            }

            // Resume -> remaining dwell finishes auto-closing cleanly!
            Time.timeScale = 1.0f;
            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Closed, timeout: 5.0f);
            Assert.AreEqual(ElevatorTravelState.IdleAtLower, elevator.CurrentState);

            // 2. Explicit UPWARD trip after auto-close -> arrives Upper -> auto-closes -> explicit DOWNWARD trip!
            Assert.IsTrue(cabinDest.Interact(realPlayerCC));
            float waitUpMove = Time.time;
            while (!elevator.IsMoving && Time.time - waitUpMove < 5.0f) yield return null;
            Assert.AreEqual("Elevator in transit", cabinDest.GetPromptText(false));

            float waitUpDone = Time.time;
            while (elevator.IsMoving && Time.time - waitUpDone < 10.0f) yield return null;
            Assert.AreEqual(-46.440f, elevator.cabinRoot.position.y, 0.002f);
            yield return WaitForDoorState(ElevatorLandingId.Upper, ElevatorDoorState.Open);

            // Let Upper doors auto-close -> cabin stays stationary at Upper!
            yield return WaitForDoorState(ElevatorLandingId.Upper, ElevatorDoorState.Closed, timeout: 6.0f);
            yield return null;
            Assert.AreEqual(-46.440f, elevator.cabinRoot.position.y, 0.002f);
            Assert.AreEqual(ElevatorTravelState.IdleAtUpper, elevator.CurrentState);

            // Explicit DOWNWARD trip via CabinDestinationPanel!
            Assert.IsTrue(cabinDest.Interact(realPlayerCC));
            float waitDownMove = Time.time;
            while (!elevator.IsMoving && Time.time - waitDownMove < 5.0f) yield return null;
            Assert.AreEqual(ElevatorTravelState.MovingDown, elevator.CurrentState);
            Assert.AreEqual("Elevator in transit", cabinDest.GetPromptText(false));

            float waitDownDone = Time.time;
            while (elevator.IsMoving && Time.time - waitDownDone < 10.0f) yield return null;
            Assert.AreEqual(-50.000f, elevator.cabinRoot.position.y, 0.002f);
            yield return WaitForDoorState(ElevatorLandingId.Lower, ElevatorDoorState.Open);
            Assert.AreEqual(ElevatorDoorState.Locked, doorCtrl.Interlock.UpperState);
        }
    }
}
#endif
