using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Implementation 07.32 EditMode test suite covering:
    ///   - Strict separation between cabin position, manual/auto door state, and explicit travel requests.
    ///   - Manual door closing NEVER marks IsBusy or IsPhysicallyInTransit and always returns cleanly to IdleAtLower/IdleAtUpper.
    ///   - CancelPendingDeparture cleanly aborts pre-departure door closing without inventing travel.
    ///   - Serialized scene 5.0 s automatic door-close dwell configuration &amp; protected invariants.
    /// </summary>
    public class RemanenciaElevatorDoorDwellAndIdleEditModeTests
    {
        private Scene openedScene;

        [SetUp]
        public void SetUp()
        {
            openedScene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(openedScene.IsValid());
            Physics.SyncTransforms();
        }

        [Test]
        public void TravelStateMachine_ManualDoorCloseWithoutDestination_NeverBusyOrInTransit_ReturnsToIdle()
        {
            var smUpper = new RemanenciaElevatorTravelStateMachine(-46.440f, 5.0f);
            Assert.AreEqual(ElevatorTravelState.IdleAtUpper, smUpper.State);
            Assert.IsFalse(smUpper.IsBusy);
            Assert.IsFalse(smUpper.IsPhysicallyInTransit);
            Assert.IsFalse(smUpper.IsPreparingDeparture);
            Assert.IsFalse(smUpper.HasActiveTravelRequest);

            // Simulate full manual Open -> Closing -> Closed cycle at Upper WITHOUT any destination request
            smUpper.SyncIdleDoorState(ElevatorDoorState.Opening);
            Assert.AreEqual(ElevatorTravelState.DoorsOpening, smUpper.State);
            Assert.IsFalse(smUpper.IsBusy);
            Assert.IsFalse(smUpper.IsPhysicallyInTransit);

            smUpper.SyncIdleDoorState(ElevatorDoorState.Open);
            Assert.AreEqual(ElevatorTravelState.DoorsOpen, smUpper.State);
            Assert.IsFalse(smUpper.IsBusy);

            smUpper.SyncIdleDoorState(ElevatorDoorState.Closing);
            Assert.AreEqual(ElevatorTravelState.DoorsClosing, smUpper.State);
            Assert.IsFalse(smUpper.HasActiveTravelRequest);
            Assert.IsFalse(smUpper.IsPreparingDeparture);
            Assert.IsFalse(smUpper.IsPhysicallyInTransit);
            Assert.IsFalse(smUpper.IsBusy, "Manual door closing MUST NOT mark travel state machine as Busy/InTransit!");

            smUpper.SyncIdleDoorState(ElevatorDoorState.Closed);
            Assert.AreEqual(ElevatorTravelState.IdleAtUpper, smUpper.State,
                "Completing manual door close MUST return cleanly to IdleAtUpper.");
            Assert.IsFalse(smUpper.IsBusy);

            // Explicit destination request sets IsPreparingDeparture (NOT IsPhysicallyInTransit until MovingDown!)
            Assert.IsTrue(smUpper.RequestTrip(ElevatorLandingId.Lower, -46.440f));
            Assert.IsTrue(smUpper.HasActiveTravelRequest);
            Assert.IsTrue(smUpper.IsPreparingDeparture);
            Assert.IsTrue(smUpper.IsBusy);
            Assert.IsFalse(smUpper.IsPhysicallyInTransit, "Preparing departure must NOT be reported as physical transit.");

            // Canceling pending departure on manual door reopen restores idle/opening state cleanly
            Assert.IsTrue(smUpper.CancelPendingDeparture(ElevatorDoorState.Opening));
            Assert.IsFalse(smUpper.HasActiveTravelRequest);
            Assert.IsFalse(smUpper.IsPreparingDeparture);
            Assert.IsFalse(smUpper.IsBusy);
            Assert.AreEqual(ElevatorTravelState.DoorsOpening, smUpper.State);
        }

        [Test]
        public void SceneConfig_Default5sAutoCloseDwell_Bay2Independent_AndProtectedInvariants()
        {
            Assert.AreEqual(5.0f, RemanenciaElevatorDoorController.DefaultDoorOpenDwellSeconds, 0.0001f);
            Assert.AreEqual(1, ProgressionSaveData.CurrentSchemaVersion);

            var doorCtrl = Object.FindFirstObjectByType<RemanenciaElevatorDoorController>();
            Assert.IsNotNull(doorCtrl);
            Assert.AreEqual(5.0f, doorCtrl.doorOpenDwellSeconds, 0.001f);
            Assert.IsTrue(doorCtrl.enableAutoCloseDwell);
            Assert.IsFalse(doorCtrl.IsDwellTimerActive);
            Assert.AreEqual(0f, doorCtrl.CurrentDwellElapsedSeconds, 0.0001f);

            // Protected invariants
            Assert.AreEqual(18, Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
            GameObject elevCore = GameObject.Find("Hotel_Elevator_Core");
            Assert.IsNotNull(elevCore);
            Assert.AreEqual(35, elevCore.transform.childCount);
        }
    }
}
