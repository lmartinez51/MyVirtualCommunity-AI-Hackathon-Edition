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
    /// Implementation 07.32:
    ///   - Strictly separates cabin position, door state, and explicit travel requests.
    ///   - Shows "Elevator in transit" ONLY when the cabin is physically traveling between floors.
    ///   - Allows manual door reopening at both verified endpoints (from Closed or mid-Closing) without
    ///     creating any travel request.
    ///   - Strict Bay 1 scoping (Z &lt;= +6.90; Bay 2 has zero elevator interactables).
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
                        if (panelScore < portalScore - 0.12f)
                        {
                            return false;
                        }
                    }
                    else
                    {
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
                // Show transit status ONLY when physically traveling between floors!
                if (elevatorController.IsPhysicallyInTransit)
                {
                    return isSpanish ? "Elevador en movimiento" : "Elevator in transit";
                }
                if (elevatorController.IsPreparingDeparture)
                {
                    return isSpanish ? "Cerrando puertas..." : "Preparing to depart...";
                }
            }

            if (interlock.IsCabinMoving)
            {
                return isSpanish ? "Elevador en movimiento" : "Elevator in transit";
            }

            if (zone == ElevatorDoorInteractZone.LowerHallPanel || zone == ElevatorDoorInteractZone.UpperHallPanel)
            {
                ElevatorLandingId thisFloor = zone == ElevatorDoorInteractZone.LowerHallPanel
                    ? ElevatorLandingId.Lower
                    : ElevatorLandingId.Upper;

                if (interlock.IsLandingAuthorizedForCurrentPosition(thisFloor))
                {
                    return FormatStationaryDoorPrompt(interlock.GetLandingState(thisFloor), isSpanish);
                }

                // Cabin is at the opposite floor -> offer Hall Call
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

            // CabinInterior door open/close/reopen control at verified stationary endpoint
            if (!RemanenciaElevatorDoorInterlock.TryDetectAuthorizedStop(interlock.CabinRootY, out ElevatorLandingId curStop))
            {
                return string.Empty;
            }
            if (!interlock.IsLandingAuthorizedForCurrentPosition(curStop)) return string.Empty;

            return FormatStationaryDoorPrompt(interlock.CabinState, isSpanish);
        }

        private static string FormatStationaryDoorPrompt(ElevatorDoorState state, bool isSpanish)
        {
            switch (state)
            {
                case ElevatorDoorState.Closed:
                    return isSpanish ? "[E] Abrir puertas del elevador" : "[E] Open elevator doors";
                case ElevatorDoorState.Open:
                    return isSpanish ? "[E] Cerrar puertas del elevador" : "[E] Close elevator doors";
                case ElevatorDoorState.Closing:
                    return isSpanish ? "[E] Reabrir puertas del elevador" : "[E] Reopen elevator doors";
                case ElevatorDoorState.Opening:
                case ElevatorDoorState.Blocked:
                    return isSpanish ? "Abriendo puertas..." : "Doors opening...";
                default:
                    return string.Empty;
            }
        }

        public bool Interact(CharacterController requesterCC = null)
        {
            if (doorController == null) return false;

            // Revalidate authoritative state on every [E] press (never trust stale prompt!)
            if (elevatorController != null)
            {
                if (elevatorController.IsFaulted)
                {
                    SetTransientStatus("Elevador fuera de servicio", "Elevator unavailable");
                    return false;
                }
                if (elevatorController.IsPhysicallyInTransit)
                {
                    SetTransientStatus("Elevador en movimiento", "Elevator in transit");
                    return false;
                }
            }

            if (zone == ElevatorDoorInteractZone.LowerHallPanel)
            {
                if (elevatorController != null)
                {
                    bool ok = elevatorController.RequestHallCall(ElevatorLandingId.Lower, out string code);
                    ApplyCodeFeedback(ok, code);
                    return ok;
                }
                bool toggleOk = doorController.RequestToggleLanding(ElevatorLandingId.Lower);
                if (toggleOk) ClearTransientStatus();
                return toggleOk;
            }

            if (zone == ElevatorDoorInteractZone.UpperHallPanel)
            {
                if (elevatorController != null)
                {
                    bool ok = elevatorController.RequestHallCall(ElevatorLandingId.Upper, out string code);
                    ApplyCodeFeedback(ok, code);
                    return ok;
                }
                return false;
            }

            if (zone == ElevatorDoorInteractZone.CabinDestinationPanel)
            {
                if (elevatorController == null) return false;
                CharacterController cc = requesterCC ?? FindFirstObjectByType<FirstPersonPlayer>()?.GetComponent<CharacterController>();
                bool ok = elevatorController.RequestCabinRideToOppositeFloor(cc, out string code);
                ApplyCodeFeedback(ok, code);
                return ok;
            }

            // CabinInterior manual door control: if departure is still preparing (doors closing before movement),
            // explicit manual door press cancels pending departure and reopens doors safely at the current floor!
            if (elevatorController != null && elevatorController.IsPreparingDeparture)
            {
                elevatorController.CancelPendingDepartureForManualDoorReopen();
            }

            bool cabinToggleOk = doorController.RequestToggleFromInsideCabin();
            if (cabinToggleOk) ClearTransientStatus();
            return cabinToggleOk;
        }

        private void ApplyCodeFeedback(bool accepted, string code)
        {
            if (accepted)
            {
                ClearTransientStatus();
                return;
            }
            if (code == "in_transit")
            {
                SetTransientStatus("Elevador en movimiento", "Elevator in transit");
            }
            else if (code == "preparing_departure")
            {
                SetTransientStatus("Cerrando puertas...", "Preparing to depart...");
            }
            else if (code == "faulted")
            {
                SetTransientStatus("Elevador fuera de servicio", "Elevator unavailable");
            }
            else if (code == "obstructed")
            {
                SetTransientStatus("Puerta obstruida", "Doorway obstructed");
            }
        }

        private void SetTransientStatus(string es, string en, float duration = 2.0f)
        {
            transientStatusEs = es;
            transientStatusEn = en;
            transientStatusUntil = Time.unscaledTime + duration;
        }

        private void ClearTransientStatus()
        {
            transientStatusEs = string.Empty;
            transientStatusEn = string.Empty;
            transientStatusUntil = -1f;
        }
    }
}
