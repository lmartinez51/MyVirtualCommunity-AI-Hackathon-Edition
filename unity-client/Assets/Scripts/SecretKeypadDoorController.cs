using System;
using UnityEngine;
using MyVirtualCommunity.Client.Progression;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Controls a double-leaf metal door equipped with a 6-digit electronic keypad lock.
    /// Defaults to "581926" (assembled from the three underground maintenance markings)
    /// while preserving the optional <see cref="SetAuthoritativeDailyCode"/> hook.
    /// </summary>
    public class SecretKeypadDoorController : MonoBehaviour
    {
        [Header("Door Identity & Access Code")]
        [Tooltip("Canonical identifier for this keypad-locked door.")]
        public string doorId = "door:building-a-south-secret-wedge";

        [Tooltip("Localized display title shown on the HUD prompt and keypad modal.")]
        public string doorTitleEs = "Puerta misteriosa";
        public string doorTitleEn = "Mysterious Door";

        [Tooltip("Active 6-digit access code (default '581926' from underground maintenance clue chain).")]
        public string activeAccessCode = ProgressionIds.DefaultBuildingASouthAccessCode;

        [Tooltip("Exact number of digits required by the electronic keypad.")]
        public int requiredCodeLength = 6;

        [Header("Door Mechanics")]
        [Tooltip("South leaf hinge pivot (swings outward +Y toward street).")]
        public Transform southLeafPivot;

        [Tooltip("North leaf hinge pivot (swings outward -Y toward street).")]
        public Transform northLeafPivot;

        [Tooltip("Solid doorway blocker collider enabled while closed/locked and disabled once open.")]
        public BoxCollider closedDoorBlockerCollider;

        [Tooltip("Outward swing angle in degrees for each leaf (clears adjacent walls cleanly).")]
        public float openAngleDegrees = 88f;

        [Tooltip("When true on a double-leaf door (both southLeafPivot and northLeafPivot assigned), keeps the south passive leaf latched shut and swings ONLY the north handle/keypad leaf outward (avoids interfering with El Riman beside the south jamb).")]
        public bool keepSouthLeafLatchedWhenDouble = true;

        [Tooltip("Door open/close interpolation speed (units/sec in 0..1 progress).")]
        public float doorSwingSpeed = 2.8f;

        [Header("Interaction & Keypad Visual Feedback")]
        [Tooltip("World-space point near the keypad used for proximity detection.")]
        public Vector3 keypadInteractionAnchor = new Vector3(-11.94f, 1.18f, -12.86f);

        [Tooltip("Maximum distance in meters at which the player can interact with the door/keypad.")]
        public float interactionRadius = 2.65f;

        [Header("Stealth Exterior Keypad Mode")]
        [Tooltip("When true (or for the exterior mysterious door while locked), suppresses all HUD text prompts and only responds to [E]/click when aiming directly at the keypad up close.")]
        public bool stealthKeypadAimOnly = false;

        [Tooltip("Tight horizontal (XZ) distance in meters required to interact with the stealth keypad.")]
        public float stealthInteractionRadius = 1.45f;

        [Tooltip("Maximum 3D distance in meters from the raycast hit point to keypadInteractionAnchor for direct keypad aim.")]
        public float stealthKeypadHitTolerance = 0.26f;

        [Tooltip("Interior threshold X coordinate: player west of this X is inside the room and can always exit.")]
        public float interiorThresholdX = -12.04f;

        [Tooltip("True for room entrance doors (allows safety exit from inside); false for interior safes/vaults that always require their code.")]
        public bool allowInteriorSafetyBypass = true;

        [Tooltip("Renderer for the 3D status LED bar on the electronic keypad.")]
        public Renderer statusLedRenderer;

        [Tooltip("Optional short-range point light reflecting the keypad lock status at night.")]
        public Light statusLedLight;

        [Header("Runtime State (Read-Only)")]
        [SerializeField] private bool isUnlocked = false;
        [SerializeField] private bool isOpen = false;
        [SerializeField, Range(0f, 1f)] private float openProgress = 0f;
        [SerializeField] private bool isSessionEntryDisabled = false;

        private float errorFlashUntilTime = -1f;
        private Material runtimeLedMat;
        private PlayerProgressionService progressionServiceOverride;

        private static readonly Color LockedLedColor = new Color(0.95f, 0.12f, 0.12f);
        private static readonly Color UnlockedLedColor = new Color(0.14f, 0.95f, 0.36f);
        private static readonly Color ErrorLedColor = new Color(1.0f, 0.58f, 0.08f);

        public bool IsUnlocked => isUnlocked;
        public bool IsOpen => isOpen;
        public float OpenProgress => openProgress;
        public bool IsSessionEntryDisabled => isSessionEntryDisabled;

        /// <summary>
        /// Session-scoped entry lockout (07.51): disables exterior keypad interaction and code
        /// submission without altering the door/keypad visuals or interior safety exit behavior.
        /// </summary>
        public void SetSessionEntryDisabled(bool disabled)
        {
            isSessionEntryDisabled = disabled;
            if (disabled && (isOpen || isUnlocked))
            {
                CloseAndRelock();
            }
        }
        public int RequiredCodeLength => Mathf.Clamp(requiredCodeLength, 4, 8);

        public void SetProgressionServiceForTesting(PlayerProgressionService service)
        {
            progressionServiceOverride = service;
        }

        private PlayerProgressionService GetActiveProgressionService()
        {
            if (progressionServiceOverride != null) return progressionServiceOverride;
            return Application.isPlaying ? PlayerProgressionService.Shared : null;
        }

        /// <summary>
        /// Restores persisted unlocked/open state for interior safes/vaults (allowInteriorSafetyBypass == false)
        /// without altering the locked exterior street doorway behavior.
        /// </summary>
        public void ApplyProgressionState(PlayerProgressionService progression)
        {
            if (progression == null || allowInteriorSafetyBypass) return;
            if (progression.IsDoorPuzzleSolved(doorId))
            {
                RestorePersistedUnlockedOpenState();
            }
        }

        /// <summary>
        /// Immediately snaps this keypad door/safe to its unlocked & open pose after restoring persisted progress.
        /// </summary>
        public void RestorePersistedUnlockedOpenState()
        {
            isUnlocked = true;
            isOpen = true;
            openProgress = 1f;
            errorFlashUntilTime = -1f;
            ApplyDoorVisuals();
            UpdateLedVisuals();
        }

        private void Start()
        {
            ApplyProgressionState(GetActiveProgressionService());
            ApplyDoorVisuals();
            UpdateLedVisuals();
        }

        private void Update()
        {
            StepDoor(Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (runtimeLedMat != null)
            {
                Destroy(runtimeLedMat);
                runtimeLedMat = null;
            }
        }

        public string GetLocalizedTitle(bool isEs)
        {
            return isEs
                ? (!string.IsNullOrEmpty(doorTitleEs) ? doorTitleEs : "Puerta misteriosa")
                : (!string.IsNullOrEmpty(doorTitleEn) ? doorTitleEn : "Mysterious Door");
        }

        public bool IsStealthExteriorKeypad =>
            stealthKeypadAimOnly ||
            string.Equals(doorId, "door:building-a-south-secret-wedge", StringComparison.OrdinalIgnoreCase);

        public bool ShouldUseStealthPromptMode(Vector3 playerWorldPos)
        {
            return IsStealthExteriorKeypad && !isUnlocked && !IsPlayerInsideRoom(playerWorldPos);
        }

        public bool IsDirectStealthKeypadAim(Vector3 playerWorldPos, Vector3 hitPoint)
        {
            if (isSessionEntryDisabled && !IsPlayerInsideRoom(playerWorldPos)) return false;
            float dx = playerWorldPos.x - keypadInteractionAnchor.x;
            float dz = playerWorldPos.z - keypadInteractionAnchor.z;
            float horizDist = Mathf.Sqrt(dx * dx + dz * dz);
            if (horizDist > stealthInteractionRadius) return false;
            return Vector3.Distance(hitPoint, keypadInteractionAnchor) <= stealthKeypadHitTolerance;
        }

        public bool IsPlayerInsideRoom(Vector3 playerWorldPos)
        {
            if (!allowInteriorSafetyBypass) return false;
            return playerWorldPos.x < interiorThresholdX &&
                   playerWorldPos.z >= -13.55f &&
                   playerWorldPos.z <= -11.15f;
        }

        public bool IsWithinInteractionRange(Vector3 playerWorldPos)
        {
            if (isSessionEntryDisabled && !IsPlayerInsideRoom(playerWorldPos))
            {
                return false;
            }
            Vector2 pXZ = new Vector2(playerWorldPos.x, playerWorldPos.z);
            Vector2 aXZ = new Vector2(keypadInteractionAnchor.x, keypadInteractionAnchor.z);
            return Vector2.Distance(pXZ, aXZ) <= interactionRadius;
        }

        /// <summary>
        /// Hook for future increments to supply a deterministic daily random 6-digit code
        /// discovered elsewhere in the world without modifying the door controller contract.
        /// </summary>
        public bool SetAuthoritativeDailyCode(string sixDigitCode)
        {
            if (string.IsNullOrEmpty(sixDigitCode) || sixDigitCode.Length != RequiredCodeLength)
            {
                return false;
            }
            for (int i = 0; i < sixDigitCode.Length; i++)
            {
                if (!char.IsDigit(sixDigitCode[i])) return false;
            }
            activeAccessCode = sixDigitCode;
            return true;
        }

        /// <summary>
        /// Validates an entered code string against <see cref="activeAccessCode"/>.
        /// Unlocks and opens the double door on exact match; triggers an error LED flash otherwise.
        /// </summary>
        public bool TrySubmitCode(string enteredCode)
        {
            if (isSessionEntryDisabled)
            {
                return false;
            }

            string expected = string.IsNullOrEmpty(activeAccessCode) ? ProgressionIds.DefaultBuildingASouthAccessCode : activeAccessCode.Trim();
            string candidate = string.IsNullOrEmpty(enteredCode) ? "" : enteredCode.Trim();

            if (string.Equals(candidate, expected, StringComparison.Ordinal))
            {
                isUnlocked = true;
                isOpen = true;
                errorFlashUntilTime = -1f;
                UpdateLedVisuals();
                GetActiveProgressionService()?.RecordKeypadDoorUnlocked(doorId);
                return true;
            }

            errorFlashUntilTime = Time.unscaledTime + 1.15f;
            UpdateLedVisuals();
            return false;
        }

        /// <summary>
        /// Closes the door and immediately relocks the electronic keypad so reopening from outside
        /// requires entering the 6-digit access code again.
        /// </summary>
        public void CloseAndRelock()
        {
            isOpen = false;
            isUnlocked = false;
            errorFlashUntilTime = -1f;
            UpdateLedVisuals();
        }

        /// <summary>
        /// Closes and relocks the door when open. Re-opening from outside always requires re-entering the code.
        /// </summary>
        public void ToggleDoorOpen()
        {
            if (isOpen)
            {
                CloseAndRelock();
                return;
            }
            if (isSessionEntryDisabled || !isUnlocked) return;
            isOpen = true;
            UpdateLedVisuals();
        }

        /// <summary>
        /// Safety exit guarantee: a player already inside the secret room can always open the door
        /// from the interior side without getting trapped.
        /// </summary>
        public void OpenFromInside()
        {
            isUnlocked = true;
            isOpen = true;
            UpdateLedVisuals();
        }

        /// <summary>
        /// Deterministic stepping method for EditMode/batchmode automated verification suites.
        /// </summary>
        public void StepDoorForVerification(float deltaTime)
        {
            StepDoor(deltaTime);
        }

        private void StepDoor(float dt)
        {
            float target = isOpen ? 1f : 0f;
            if (!Mathf.Approximately(openProgress, target))
            {
                openProgress = Mathf.MoveTowards(openProgress, target, Mathf.Max(0.01f, doorSwingSpeed) * Mathf.Max(0f, dt));
                ApplyDoorVisuals();
            }
            UpdateLedVisuals();
        }

        private void ApplyDoorVisuals()
        {
            // Smoothstep easing for natural heavy steel door swing
            float eased = openProgress * openProgress * (3f - 2f * openProgress);
            float angle = openAngleDegrees * eased;

            // On double-leaf entrance doors with keepSouthLeafLatchedWhenDouble enabled, keep the passive
            // south leaf latched shut (0 deg) so it never swings into El Riman beside the south jamb,
            // and swing ONLY the north active leaf (which carries the keypad & lever handle) outward.
            bool latchSouthLeaf = keepSouthLeafLatchedWhenDouble && southLeafPivot != null && northLeafPivot != null;

            // South leaf extends +Z from south hinge -> positive Y rotation swings outward (+X) unless latched
            if (southLeafPivot != null)
            {
                southLeafPivot.localRotation = latchSouthLeaf
                    ? Quaternion.identity
                    : Quaternion.Euler(0f, angle, 0f);
            }

            // North leaf (handle & keypad leaf) extends -Z from north hinge -> negative Y rotation swings outward (+X)
            if (northLeafPivot != null)
            {
                northLeafPivot.localRotation = Quaternion.Euler(0f, -angle, 0f);
            }

            if (closedDoorBlockerCollider != null)
            {
                closedDoorBlockerCollider.enabled = openProgress < 0.60f;
            }

            // Immediately sync rotated door-leaf & keypad BoxColliders with PhysX so CharacterController.Move()
            // never collides with stale closed-pose leaf colliders on the same frame.
            Physics.SyncTransforms();
        }

        private void UpdateLedVisuals()
        {
            bool flashingError = !isUnlocked && Time.unscaledTime < errorFlashUntilTime;
            Color targetColor = isUnlocked
                ? UnlockedLedColor
                : (flashingError ? ErrorLedColor : LockedLedColor);

            if (statusLedRenderer != null)
            {
                Material mat = Application.isPlaying ? EnsureRuntimeLedMaterial() : statusLedRenderer.sharedMaterial;
                if (mat != null)
                {
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", targetColor);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", targetColor);
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", targetColor * 2.4f);
                    }
                }
            }

            if (statusLedLight != null)
            {
                statusLedLight.color = targetColor;
                statusLedLight.intensity = isUnlocked ? 0.045f : (flashingError ? 0.06f : 0.03f);
            }
        }

        private Material EnsureRuntimeLedMaterial()
        {
            if (runtimeLedMat == null && statusLedRenderer != null && statusLedRenderer.sharedMaterial != null)
            {
                runtimeLedMat = new Material(statusLedRenderer.sharedMaterial);
                statusLedRenderer.sharedMaterial = runtimeLedMat;
            }
            return runtimeLedMat;
        }
    }
}
