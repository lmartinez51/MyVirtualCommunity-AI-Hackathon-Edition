using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    public enum ElevatorDoorInteractZone
    {
        LowerHallPanel,
        CabinInterior,
        UpperHallPanel,
        CabinDestinationPanel
    }

    /// <summary>
    /// Bilingual [E] player interaction point for Bay 1 South's passenger elevator doors &amp; vertical travel.
    /// Reuses FirstPersonPlayer's existing proximity/facing OnGUI HUD prompt pattern (zero modal UI).
    ///
    /// Authoritative revalidation: every prompt and every [E] activation checks live elevator &amp; door state.
    /// Strict Bay 1 scoping:
    ///   - LowerHallPanel &amp; UpperHallPanel require the player to stand East of the core (X >= +3.30),
    ///     strictly on Bay 1's South side (Z in [+4.40, +6.90]) facing Bay 1 — NEVER triggering from Bay 2!
    ///   - CabinInterior &amp; CabinDestinationPanel require the player to stand physically inside Bay 1's cabin.
    ///   - Bay 2 has zero elevator interactables.
    /// </summary>
    public sealed class RemanenciaElevatorDoorInteractable : MonoBehaviour
    {
        public RemanenciaElevatorDoorController doorController;
        public RemanenciaPassengerElevatorController elevatorController;
        public ElevatorDoorInteractZone zone = ElevatorDoorInteractZone.LowerHallPanel;
        public float interactionRadius = 2.20f;

        private string transientStatusEs = string.Empty;
        private string transientStatusEn = string.Empty;
        private float transientStatusUntil = -1f;

        public bool IsAvailableForPlayer(Vector3 playerPos, Vector3 cameraForward)
        {
            if (doorController == null) return false;
            var interlock = doorController.Interlock;
            if (interlock == null) return false;

            if (zone == ElevatorDoorInteractZone.LowerHallPanel || zone == ElevatorDoorInteractZone.UpperHallPanel)
            {
                float expectedFloorY = zone == ElevatorDoorInteractZone.LowerHallPanel ? -50.000f : -46.400f;
                if (Mathf.Abs(playerPos.y - expectedFloorY) > 1.25f) return false;
                if (playerPos.x < 3.30f) return false;
                // Strict Bay 1 gate: Z <= +6.90 prevents any accidental trigger from Bay 2 (Z in [7.16, 8.54])!
                if (playerPos.z > 6.90f || playerPos.z < 4.40f) return false;

                Vector2 d = new Vector2(playerPos.x - transform.position.x, playerPos.z - transform.position.z);
                if (d.magnitude > interactionRadius) return false;

                Vector2 flatFwd = new Vector2(cameraForward.x, cameraForward.z);
                if (flatFwd.sqrMagnitude > 0.001f)
                {
                    flatFwd.Normalize();
                    Vector2 toBay1 = new Vector2(3.15f - playerPos.x, 5.95f - playerPos.z).normalized;
                    Vector2 toPanel = new Vector2(transform.position.x - playerPos.x, transform.position.z - playerPos.z).normalized;
                    if (Vector2.Dot(flatFwd, toBay1) < 0.20f && Vector2.Dot(flatFwd, toPanel) < 0.30f)
                    {
                        return false;
                    }
                }

                return !string.IsNullOrEmpty(GetPromptText(true));
            }
            else
            {
                // CabinInterior or CabinDestinationPanel: player MUST be physically inside Bay 1 cabin
                float cabinY = doorController.cabinRoot != null
                    ? doorController.cabinRoot.position.y
                    : RemanenciaElevatorDoorInterlock.LowerStopCabinRootY;
                if (Mathf.Abs(playerPos.y - (cabinY + 0.040f)) > 0.70f) return false;
                if (playerPos.x < 1.32f || playerPos.x > 3.04f) return false;
                if (playerPos.z < 4.62f || playerPos.z > 6.56f) return false;

                // Inside the cabin, facing roughly South-East toward the control panel (Z ~ 4.99) selects
                // CabinDestinationPanel; facing East/North-East toward the portal selects CabinInterior door toggle.
                // When elevator is moving/closing, either reports non-interactive transit status cleanly.
                Vector2 flatFwd = new Vector2(cameraForward.x, cameraForward.z);
                if (flatFwd.sqrMagnitude > 0.001f)
                {
                    flatFwd.Normalize();
                    Vector2 toPanel = new Vector2(2.94f - playerPos.x, 4.99f - playerPos.z).normalized;
                    Vector2 toPortal = new Vector2(3.05f - playerPos.x, 5.85f - playerPos.z).normalized;
                    float panelScore = Vector2.Dot(flatFwd, toPanel);
                    float portalScore = Vector2.Dot(flatFwd, toPortal);

                    if (zone == ElevatorDoorInteractZone.CabinDestinationPanel)
                    {
                        // Strictly select destination panel when facing the South-East control panel
                        if (panelScore < portalScore - 0.12f)
                        {
                            return false;
                        }
                    }
                    else
                    {
                        // CabinInterior door control: strictly select when facing the doorway
                        if (panelScore >= portalScore - 0.12f && elevatorController != null)
                        {
                            return false;
                        }
                    }
                }

                return !string.IsNullOrEmpty(GetPromptText(true));
            }
        }

        public string GetPromptText(bool isSpanish)
        {
            if (doorController == null) return string.Empty;
            var interlock = doorController.Interlock;
            if (interlock == null) return string.Empty;

            if (Time.unscaledTime < transientStatusUntil && !string.IsNullOrEmpty(transientStatusEs))
            {
                return isSpanish ? transientStatusEs : transientStatusEn;
            }

            if (elevatorController != null)
            {
                if (elevatorController.IsFaulted)
                {
                    return isSpanish ? "Elevador fuera de servicio" : "Elevator unavailable";
                }
                if (elevatorController.IsMoving || elevatorController.CurrentState == ElevatorTravelState.PreparingToMove)
                {
                    return isSpanish ? "Elevador en movimiento..." : "Elevator moving...";
                }
                if (elevatorController.CurrentState == ElevatorTravelState.DoorsClosing &&
                    elevatorController.TravelMachine.PendingDestination.HasValue)
                {
                    return isSpanish ? "Cerrando puertas..." : "Doors closing...";
                }
            }

            if (interlock.IsCabinMoving)
            {
                return isSpanish ? "Elevador en movimiento..." : "Elevator moving...";
            }

            if (zone == ElevatorDoorInteractZone.LowerHallPanel || zone == ElevatorDoorInteractZone.UpperHallPanel)
            {
                ElevatorLandingId thisFloor = zone == ElevatorDoorInteractZone.LowerHallPanel
                    ? ElevatorLandingId.Lower
                    : ElevatorLandingId.Upper;

                if (interlock.IsLandingAuthorizedForCurrentPosition(thisFloor))
                {
                    ElevatorDoorState st = interlock.GetLandingState(thisFloor);
                    if (st == ElevatorDoorState.Closed)
                    {
                        return isSpanish ? "[E] Abrir puertas del elevador" : "[E] Open elevator doors";
                    }
                    if (st == ElevatorDoorState.Open)
                    {
                        return isSpanish ? "[E] Cerrar puertas" : "[E] Close doors";
                    }
                    return string.Empty;
                }

                // Cabin is at the opposite floor -> offer Hall Call if elevator controller is wired!
                if (elevatorController != null && !elevatorController.IsFaulted)
                {
                    return thisFloor == ElevatorLandingId.Upper
                        ? (isSpanish ? "[E] Llamar elevador (Nivel superior)" : "[E] Call elevator to upper floor")
                        : (isSpanish ? "[E] Llamar elevador (Nivel 0)" : "[E] Call elevator to lower floor");
                }
                return string.Empty;
            }

            if (zone == ElevatorDoorInteractZone.CabinDestinationPanel)
            {
                if (elevatorController == null || elevatorController.IsFaulted) return string.Empty;
                if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(interlock.CabinRootY, out ElevatorLandingId stop))
                {
                    return string.Empty;
                }
                return stop == ElevatorLandingId.Lower
                    ? (isSpanish ? "[E] Subir al nivel superior" : "[E] Go to upper floor")
                    : (isSpanish ? "[E] Bajar al Nivel 0" : "[E] Go to lower floor");
            }

            // CabinInterior door open/close toggle
            if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(interlock.CabinRootY, out ElevatorLandingId curStop))
            {
                return string.Empty;
            }
            if (!interlock.IsLandingAuthorizedForCurrentPosition(curStop)) return string.Empty;

            ElevatorDoorState cabState = interlock.CabinState;
            if (cabState == ElevatorDoorState.Closed)
            {
                return isSpanish ? "[E] Abrir puertas" : "[E] Open doors";
            }
            if (cabState == ElevatorDoorState.Open)
            {
                return isSpanish ? "[E] Cerrar puertas" : "[E] Close doors";
            }
            return string.Empty;
        }

        public bool Interact(CharacterController requesterCC = null)
        {
            if (doorController == null) return false;

            // Revalidate authoritative state on every press (never trust stale prompt!)
            if (elevatorController != null)
            {
                if (elevatorController.IsFaulted)
                {
                    SetTransientStatus("Elevador fuera de servicio", "Elevator unavailable");
                    return false;
                }
                if (elevatorController.IsMoving || elevatorController.CurrentState == ElevatorTravelState.PreparingToMove)
                {
                    SetTransientStatus("Elevador en movimiento...", "Elevator in transit...");
                    return false;
                }
            }

            if (zone == ElevatorDoorInteractZone.LowerHallPanel)
            {
                if (elevatorController != null)
                {
                    bool ok = elevatorController.RequestHallCall(ElevatorLandingId.Lower, out string code);
                    if (code == "in_transit") SetTransientStatus("Elevador en movimiento...", "Elevator in transit...");
                    return ok;
                }
                return doorController.RequestToggleLanding(ElevatorLandingId.Lower);
            }

            if (zone == ElevatorDoorInteractZone.UpperHallPanel)
            {
                if (elevatorController != null)
                {
                    bool ok = elevatorController.RequestHallCall(ElevatorLandingId.Upper, out string code);
                    if (code == "in_transit") SetTransientStatus("Elevador en movimiento...", "Elevator in transit...");
                    return ok;
                }
                return false;
            }

            if (zone == ElevatorDoorInteractZone.CabinDestinationPanel)
            {
                if (elevatorController == null) return false;
                CharacterController cc = requesterCC ?? FindFirstObjectByType<FirstPersonPlayer>()?.GetComponent<CharacterController>();
                bool ok = elevatorController.RequestCabinRideToOppositeFloor(cc, out string code);
                if (code == "in_transit") SetTransientStatus("Elevador en movimiento...", "Elevator in transit...");
                return ok;
            }

            return doorController.RequestToggleFromInsideCabin();
        }

        private void SetTransientStatus(string es, string en, float duration = 2.0f)
        {
            transientStatusEs = es;
            transientStatusEn = en;
            transientStatusUntil = Time.unscaledTime + duration;
        }
    }
}
