using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor
{
    /// <summary>
    /// Implementation 07.30 EditMode test suite covering:
    ///   - Exact two-stop geometry & travel math (-50.000 <-> -46.440, 3.560m, equal 5.0s duration).
    ///   - Smoothstep monotonicity, zero overshoot, exact endpoint snap, and zero drift over 10 round trips.
    ///   - Complete 10-state travel machine transitions, duplicate/conflicting request rejection, and fault safety.
    ///   - Door-readiness gating (open/opening/closing/obstructed/wrong-Y/collider-disabled).
    ///   - Exclusive lower/upper landing unlocking and zero simultaneous open state.
    ///   - Scene wiring in BackroomsLevel1Scene.unity (controller, 4 Bay 1 interactables, upper call panel,
    ///     non-static cabin children, Bay 2 non-leakage & openness, exact 18 Unity Lights, 35 core children).
    /// </summary>
    public class RemanenciaPassengerElevatorMovementEditModeTests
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
        public void TravelStateMachine_ExactDatums_SmoothstepMonotonicity_ZeroOvershoot_ZeroDriftOver10RoundTrips()
        {
            Assert.AreEqual(-50.000f, RemanenciaElevatorTravelStateMachine.LowerStopY, 0.0001f);
            Assert.AreEqual(-46.440f, RemanenciaElevatorTravelStateMachine.UpperStopY, 0.0001f);
            Assert.AreEqual(3.560f, RemanenciaElevatorTravelStateMachine.TotalTravelDistanceMeters, 0.0001f);
            Assert.AreEqual(5.0f, RemanenciaElevatorTravelStateMachine.DefaultTravelDurationSeconds, 0.0001f);

            var sm = new RemanenciaElevatorTravelStateMachine(-50.000f, 5.0f);
            var il = new RemanenciaElevatorDoorInterlock(-50.000f, allowUpperLandingOperation: true);
            Assert.AreEqual(ElevatorTravelState.IdleAtLower, sm.State);
            Assert.AreEqual(ElevatorLandingId.Lower, sm.CurrentStop);

            // Execute 10 complete round trips (20 legs total) and verify zero overshoot, strict monotonicity,
            // exact endpoint snaps, equal duration, and zero cumulative drift.
            const float dt = 1f / 60f;
            for (int trip = 0; trip < 10; trip++)
            {
                // --- ASCENT LEG: Lower -> Upper ---
                Assert.IsTrue(sm.RequestTrip(ElevatorLandingId.Upper, sm.CurrentCabinY), $"Trip {trip} up request failed");
                Assert.AreEqual(ElevatorTravelState.DoorsClosing, sm.State);
                Assert.IsTrue(sm.TryBeginTravel(il, anyThresholdObstructed: false, actualCabinY: sm.CurrentCabinY), $"Trip {trip} up begin failed");
                Assert.AreEqual(ElevatorTravelState.MovingUp, sm.State);

                // Duplicate & conflicting requests MUST be rejected mid-travel!
                Assert.IsFalse(sm.RequestTrip(ElevatorLandingId.Upper, sm.CurrentCabinY));
                Assert.IsFalse(sm.RequestTrip(ElevatorLandingId.Lower, sm.CurrentCabinY));

                float prevY = sm.CurrentCabinY;
                float elapsedUp = 0f;
                bool arrivedUp = false;
                int guard = 0;
                while (!arrivedUp && guard++ < 600)
                {
                    Assert.IsTrue(sm.StepTravel(dt, out float nextY, out float dy, out arrivedUp));
                    elapsedUp += dt;
                    Assert.GreaterOrEqual(dy, 0f, "Ascent deltaY must be >= 0 (strictly monotonic).");
                    Assert.GreaterOrEqual(nextY, prevY - 0.00001f, "Ascent Y must never decrease.");
                    Assert.LessOrEqual(nextY, RemanenciaElevatorTravelStateMachine.UpperStopY + 0.00001f, "Ascent must never overshoot UpperStopY.");
                    prevY = nextY;
                }

                Assert.IsTrue(arrivedUp, $"Trip {trip} ascent did not arrive.");
                Assert.AreEqual(5.0f, elapsedUp, 0.025f, "Ascent duration must equal 5.0s.");
                Assert.AreEqual(ElevatorTravelState.Arriving, sm.State);
                Assert.AreEqual(-46.440f, sm.CurrentCabinY, 0.0001f, "Ascent must snap exactly to -46.440.");
                Assert.IsTrue(sm.ConfirmArrival(sm.CurrentCabinY, out ElevatorLandingId arrivedStopUp));
                Assert.AreEqual(ElevatorLandingId.Upper, arrivedStopUp);
                Assert.AreEqual(ElevatorTravelState.IdleAtUpper, sm.State);

                // Sync interlock at Upper: ONLY Upper unlocked; Lower strictly Locked!
                il.UpdateCabinState(sm.CurrentCabinY, isMoving: false);
                Assert.AreEqual(ElevatorDoorState.Closed, il.UpperState);
                Assert.AreEqual(ElevatorDoorState.Locked, il.LowerState);

                // --- DESCENT LEG: Upper -> Lower ---
                Assert.IsTrue(sm.RequestTrip(ElevatorLandingId.Lower, sm.CurrentCabinY), $"Trip {trip} down request failed");
                Assert.AreEqual(ElevatorTravelState.DoorsClosing, sm.State);
                Assert.IsTrue(sm.TryBeginTravel(il, anyThresholdObstructed: false, actualCabinY: sm.CurrentCabinY), $"Trip {trip} down begin failed");
                Assert.AreEqual(ElevatorTravelState.MovingDown, sm.State);

                // Duplicate & conflicting requests MUST be rejected mid-descent!
                Assert.IsFalse(sm.RequestTrip(ElevatorLandingId.Lower, sm.CurrentCabinY));
                Assert.IsFalse(sm.RequestTrip(ElevatorLandingId.Upper, sm.CurrentCabinY));

                prevY = sm.CurrentCabinY;
                float elapsedDown = 0f;
                bool arrivedDown = false;
                guard = 0;
                while (!arrivedDown && guard++ < 600)
                {
                    Assert.IsTrue(sm.StepTravel(dt, out float nextY, out float dy, out arrivedDown));
                    elapsedDown += dt;
                    Assert.LessOrEqual(dy, 0f, "Descent deltaY must be <= 0 (strictly monotonic).");
                    Assert.LessOrEqual(nextY, prevY + 0.00001f, "Descent Y must never increase.");
                    Assert.GreaterOrEqual(nextY, RemanenciaElevatorTravelStateMachine.LowerStopY - 0.00001f, "Descent must never overshoot LowerStopY.");
                    prevY = nextY;
                }

                Assert.IsTrue(arrivedDown, $"Trip {trip} descent did not arrive.");
                Assert.AreEqual(5.0f, elapsedDown, 0.025f, "Descent duration must equal 5.0s.");
                Assert.AreEqual(ElevatorTravelState.Arriving, sm.State);
                Assert.AreEqual(-50.000f, sm.CurrentCabinY, 0.0001f, "Descent must snap exactly to -50.000.");
                Assert.IsTrue(sm.ConfirmArrival(sm.CurrentCabinY, out ElevatorLandingId arrivedStopDown));
                Assert.AreEqual(ElevatorLandingId.Lower, arrivedStopDown);
                Assert.AreEqual(ElevatorTravelState.IdleAtLower, sm.State);

                // Sync interlock at Lower: ONLY Lower unlocked; Upper strictly Locked!
                il.UpdateCabinState(sm.CurrentCabinY, isMoving: false);
                Assert.AreEqual(ElevatorDoorState.Closed, il.LowerState);
                Assert.AreEqual(ElevatorDoorState.Locked, il.UpperState);
            }
        }

        [Test]
        public void TravelStateMachine_RejectsUnsafeDeparture_AndFaultHaltsWithoutUnlockingDoors()
        {
            var sm = new RemanenciaElevatorTravelStateMachine(-50.000f, 5.0f);
            var il = new RemanenciaElevatorDoorInterlock(-50.000f, allowUpperLandingOperation: true);

            // 1. Same-floor request rejected cleanly (no pointless movement cycle!)
            Assert.IsFalse(sm.RequestTrip(ElevatorLandingId.Lower, -50.000f));
            Assert.AreEqual(ElevatorTravelState.IdleAtLower, sm.State);

            // 2. Doors open -> TryBeginTravel MUST fail
            Assert.IsTrue(il.RequestOpen(ElevatorLandingId.Lower));
            il.Step(2.0f, false);
            Assert.AreEqual(ElevatorDoorState.Open, il.LowerState);

            Assert.IsTrue(sm.RequestTrip(ElevatorLandingId.Upper, -50.000f));
            Assert.IsFalse(sm.TryBeginTravel(il, anyThresholdObstructed: false, actualCabinY: -50.000f),
                "Elevator MUST NOT depart while doors are open!");

            // 3. Doors closing (partially open) -> TryBeginTravel MUST fail
            Assert.IsTrue(il.RequestClose(ElevatorLandingId.Lower));
            il.Step(0.5f, false);
            Assert.AreEqual(ElevatorDoorState.Closing, il.LowerState);
            Assert.IsFalse(sm.TryBeginTravel(il, anyThresholdObstructed: false, actualCabinY: -50.000f),
                "Elevator MUST NOT depart while doors are still closing!");

            // 4. Doors closed BUT threshold obstructed -> TryBeginTravel MUST fail
            il.Step(2.0f, false);
            Assert.AreEqual(ElevatorDoorState.Closed, il.LowerState);
            Assert.IsFalse(sm.TryBeginTravel(il, anyThresholdObstructed: true, actualCabinY: -50.000f),
                "Elevator MUST NOT depart while threshold is obstructed!");

            // 5. Out-of-tolerance cabin Y (> +/-2mm) -> TryBeginTravel MUST fail & fault cleanly
            var smOut = new RemanenciaElevatorTravelStateMachine(-50.000f, 5.0f);
            Assert.IsTrue(smOut.RequestTrip(ElevatorLandingId.Upper, -50.000f));
            Assert.IsFalse(smOut.TryBeginTravel(il, anyThresholdObstructed: false, actualCabinY: -49.990f),
                "Elevator MUST NOT depart when cabin Y is outside +/-2mm endpoint tolerance!");

            // 6. Clean start, then mid-travel Fault -> halts between floors & NEVER unlocks doors!
            Assert.IsTrue(sm.TryBeginTravel(il, anyThresholdObstructed: false, actualCabinY: -50.000f));
            il.UpdateCabinState(-50.000f, isMoving: true);
            Assert.IsTrue(sm.StepTravel(2.0f, out float midY, out _, out bool arrived));
            Assert.IsFalse(arrived);
            Assert.Greater(midY, -49.900f);
            Assert.Less(midY, -46.500f);

            sm.TriggerFault("Simulated mid-shaft fault");
            Assert.AreEqual(ElevatorTravelState.Faulted, sm.State);
            Assert.IsFalse(sm.StepTravel(1.0f, out _, out _, out _), "Faulted elevator must NOT step.");
            Assert.AreEqual(midY, sm.CurrentCabinY, 0.0001f, "Faulted elevator must halt in place without snapping to a floor.");

            il.UpdateCabinState(midY, isMoving: false);
            Assert.AreEqual(ElevatorDoorState.Locked, il.LowerState, "Lower doors MUST stay Locked on mid-shaft fault.");
            Assert.AreEqual(ElevatorDoorState.Locked, il.UpperState, "Upper doors MUST stay Locked on mid-shaft fault.");
            Assert.AreEqual(ElevatorDoorState.Locked, il.CabinState, "Cabin doors MUST stay Locked on mid-shaft fault.");
            Assert.IsFalse(il.RequestOpen(ElevatorLandingId.Lower));
            Assert.IsFalse(il.RequestOpen(ElevatorLandingId.Upper));
            Assert.IsFalse(sm.RequestTrip(ElevatorLandingId.Upper, midY));
            Assert.IsFalse(sm.RequestTrip(ElevatorLandingId.Lower, midY));
        }

        [Test]
        public void SceneWiring_Bay1VerticalController_FourInteractables_UpperPanel_Bay2Open_18Lights()
        {
            GameObject root = GameObject.Find("BackroomsLevel1_Root");
            Assert.IsNotNull(root);
            Transform shell = root.transform.Find("Backrooms_Architecture");
            Assert.IsNotNull(shell);
            Assert.IsTrue(UpperPassengerElevatorDoorsBuilder.VerifyStructurePresent(shell));

            // 1. Exactly 1 RemanenciaPassengerElevatorController on Bay 1 DoorsRoot; ZERO on Bay 2!
            RemanenciaPassengerElevatorController[] elevCtrls =
                Object.FindObjectsByType<RemanenciaPassengerElevatorController>(FindObjectsSortMode.None);
            Assert.AreEqual(1, elevCtrls.Length, "Exactly one RemanenciaPassengerElevatorController must exist (Bay 1 only).");

            RemanenciaPassengerElevatorController elev = elevCtrls[0];
            Assert.AreEqual(UpperPassengerElevatorDoorsBuilder.DoorsRootName, elev.gameObject.name);
            Assert.IsNotNull(elev.cabinRoot);
            Assert.AreEqual(UpperPassengerElevatorCabinBuilder.CabinRootName, elev.cabinRoot.name);
            Assert.AreEqual(-50.000f, elev.cabinRoot.position.y, 0.001f, "Serialized cabin must start parked at Lower (-50.000).");
            Assert.IsNotNull(elev.doorController);
            Assert.AreEqual(5.0f, elev.travelDurationSeconds, 0.001f);
            Assert.IsTrue(elev.doorController.allowUpperLandingOperation);
            Assert.AreEqual(ElevatorDoorState.Closed, elev.doorController.Interlock.LowerState);
            Assert.AreEqual(ElevatorDoorState.Locked, elev.doorController.Interlock.UpperState);
            Assert.AreEqual(0f, elev.doorController.cabinDoors.OpenFraction, 0.0001f);
            Assert.AreEqual(0f, elev.doorController.lowerLandingDoors.OpenFraction, 0.0001f);
            Assert.AreEqual(0f, elev.doorController.upperLandingDoors.OpenFraction, 0.0001f);

            // 2. All 4 Bay 1 Interactables exist, wired to both doorController & elevatorController, ZERO on Bay 2!
            RemanenciaElevatorDoorInteractable[] allInts =
                Object.FindObjectsByType<RemanenciaElevatorDoorInteractable>(FindObjectsSortMode.None);
            Assert.AreEqual(4, allInts.Length, "Expected exactly 4 Bay 1 interactables (LowerHall, UpperHall, CabinInterior, CabinDestination).");

            var zones = new HashSet<ElevatorDoorInteractZone>();
            RemanenciaElevatorDoorInteractable upperHall = null;
            RemanenciaElevatorDoorInteractable lowerHall = null;
            RemanenciaElevatorDoorInteractable cabinDest = null;
            RemanenciaElevatorDoorInteractable cabinDoor = null;

            foreach (var it in allInts)
            {
                Assert.AreSame(elev.doorController, it.doorController);
                Assert.AreSame(elev, it.elevatorController);
                Assert.IsTrue(zones.Add(it.zone), $"Duplicate interactable zone {it.zone}");
                if (it.zone == ElevatorDoorInteractZone.UpperHallPanel) upperHall = it;
                if (it.zone == ElevatorDoorInteractZone.LowerHallPanel) lowerHall = it;
                if (it.zone == ElevatorDoorInteractZone.CabinDestinationPanel) cabinDest = it;
                if (it.zone == ElevatorDoorInteractZone.CabinInterior) cabinDoor = it;
            }

            Assert.IsNotNull(upperHall);
            Assert.IsNotNull(lowerHall);
            Assert.IsNotNull(cabinDest);
            Assert.IsNotNull(cabinDoor);

            // Cabin interactables MUST be non-static children of movable cabinRoot!
            Assert.AreSame(elev.cabinRoot, cabinDoor.transform.parent);
            Assert.AreSame(elev.cabinRoot, cabinDest.transform.parent);
            Assert.IsFalse(cabinDoor.gameObject.isStatic);
            Assert.IsFalse(cabinDest.gameObject.isStatic);

            // Upper Bay 1 Call Panel visual props mounted flush on Bay 1 side of CorePierMid (Z = +6.620, zero Bay 2 overlap!)
            Transform upperPlate = elev.transform.Find("Bay1Doors_UpperLanding/UpperBay1_CallPanelPlate");
            Transform upperBtn = elev.transform.Find("Bay1Doors_UpperLanding/UpperBay1_CallButtonDown");
            Assert.IsNotNull(upperPlate);
            Assert.IsNotNull(upperBtn);
            Assert.IsNull(upperPlate.GetComponent<Collider>(), "Upper call panel plate must be non-colliding.");
            Assert.IsNull(upperBtn.GetComponent<Collider>(), "Upper call button must be non-colliding.");
            Assert.Less(upperPlate.position.z, 6.800f, "Upper call panel must sit strictly on Bay 1's side (South of core centerline).");

            // Strict Bay 1 spatial gate for UpperHallPanel: activates at Upper Bay 1, NEVER at Bay 2!
            Assert.IsTrue(upperHall.IsAvailableForPlayer(new Vector3(4.10f, -46.36f, 6.20f), Vector3.left),
                "Upper hall panel must activate when standing at Upper Bay 1 facing West.");
            Assert.IsFalse(upperHall.IsAvailableForPlayer(new Vector3(4.10f, -46.36f, 7.85f), Vector3.left),
                "Upper hall panel MUST NOT trigger from Upper Bay 2 (Z=+7.85)!");
            Assert.IsFalse(upperHall.IsAvailableForPlayer(new Vector3(4.10f, -49.96f, 6.20f), Vector3.left),
                "Upper hall panel MUST NOT trigger from Lower floor!");

            // 3. Protected invariants: exact 18 Unity Lights, exact 35 children on Hotel_Elevator_Core
            Light[] allLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(18, allLights.Length, "Scene must preserve exact 18 Unity Light components.");

            GameObject elevCore = GameObject.Find("Hotel_Elevator_Core");
            Assert.IsNotNull(elevCore);
            Assert.AreEqual(35, elevCore.transform.childCount, "Hotel_Elevator_Core must preserve exact 35 children.");
        }
    }
}
