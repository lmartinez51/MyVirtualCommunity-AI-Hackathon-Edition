using System.Collections;
using UnityEngine;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Api;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Controls Esteban Hernández, the entrance doorman at La Esquina de Chihuas:
    /// - Authoritative World Core polling via GET /api/world/npcs/esteban-chihuas-doorman/activity.
    ///   On Duty: 13:00–01:55 daily (5 min pre-close buffer before 02:00 close).
    ///   Off Duty: 01:55–13:00 daily (visible inside Salón 1 beside Barra 2, non-interactable).
    /// - Seated on his chrome backless round barstool on the sidewalk in front of the closed
    ///   South/left glass door leaf (-11.58, 0.20, -18.44), leaving the open North doorway clear.
    /// - Stands up and steps slightly forward only when the player presses [E] to talk with him;
    ///   returns to his stool and sits back down when dialogue closes.
    /// - NO floating greeting speech bubble (serious, polite personality).
    /// - At 01:55 AM carries his stool through the still-open North glass door and pasillo
    ///   to beside Barra 2 in Salón 1; at 13:00 PM waits for the North door to open and carries
    ///   his stool back out to his entrance post.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class EstebanChihuasDoormanController : MonoBehaviour
    {
        public const string CharacterId = "esteban-chihuas-doorman";
        public const string LinkedBusinessId = "restaurant:la-esquina-de-chihuas";

        public enum DoormanState
        {
            SeatedOnDuty,
            StandingTalking,
            WalkingToOffDuty,
            OffDutyInside,
            WalkingToExterior
        }

        [Header("Dependencies")]
        [SerializeField] private BobbleheadCharacter bobbleheadCharacter;
        [SerializeField] private BobbleheadAnimator bobbleheadAnimator;
        [SerializeField] private InteractionPoint interactionPoint;
        [SerializeField] private Collider bodyCollider;
        [SerializeField] private Transform stoolTransform;
        [SerializeField] private StorefrontDoorScheduleController northDoorController;

        [Header("Schedule Polling")]
        public float statusPollIntervalSeconds = 5.0f;

        [Header("Positions & Orientation (Local to NWCorner_AnnexBuilding)")]
        public Vector3 exteriorSeatPos = new Vector3(-11.58f, 0.20f, -18.44f);
        public float exteriorFacingYaw = 90.0f; // East (+X) facing Av. Benito Juárez
        public Vector3 talkStandOffset = new Vector3(0.42f, 0f, 0f);
        public Vector3 offDutyStandPos = new Vector3(-19.15f, 0.20f, -17.25f);
        public float offDutyFacingYaw = 180.0f; // South (-Z) facing Salón 1
        public Vector3 offDutyStoolPos = new Vector3(-19.15f, 0.20f, -16.75f);

        [Header("Locomotion & Pose Tuning")]
        public float walkSpeed = 1.05f;
        public float seatedVisualLiftY = 0.18f; // Lifts hips cleanly ON TOP of Y=0.60m tall barstool cushion
        public float seatedVisualForwardZ = 0.03f;
        public float poseBlendSpeed = 4.2f;
        public float headTrackRange = 4.0f;
        public float headTrackMaxYaw = 42.0f;
        public float headTrackMaxPitch = 12.0f;

        [Header("Runtime Inspection")]
        [SerializeField] private DoormanState currentState = DoormanState.SeatedOnDuty;
        [SerializeField] private bool authoritativeOnDuty = true;
        [SerializeField] private float sitBlend = 1.0f;
        [SerializeField] private float carryBlend = 0.0f;
        [SerializeField] private float currentHeadYaw = 0f;
        [SerializeField] private float currentHeadPitch = 0f;

        private ApiClient apiClient;
        private Coroutine pollCoroutine;
        private FirstPersonPlayer cachedPlayer;
        private bool hasInitialAuthoritativeState = false;
        private float doorWaitElapsed = 0f;
        private Vector3[] routePoints;
        private int routeIndex = 0;

        // Explicit named leg pivots (avoids BobbleheadCharacter.LeftLegRoot switching between Left_Leg_Root and Thigh_L!)
        private Transform hipLeft;
        private Transform hipRight;
        private Transform thighLeft;
        private Transform thighRight;
        private Transform calfLeft;
        private Transform calfRight;

        private static Transform FindNamedChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindNamedChildRecursive(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private void ResolveExplicitLegPivots()
        {
            Transform searchRoot = (bobbleheadCharacter != null && bobbleheadCharacter.VisualRoot != null)
                ? bobbleheadCharacter.VisualRoot
                : transform;
            hipLeft = FindNamedChildRecursive(searchRoot, "Left_Leg_Root");
            hipRight = FindNamedChildRecursive(searchRoot, "Right_Leg_Root");
            thighLeft = FindNamedChildRecursive(searchRoot, "Thigh_L");
            thighRight = FindNamedChildRecursive(searchRoot, "Thigh_R");
            calfLeft = FindNamedChildRecursive(searchRoot, "Calf_L");
            calfRight = FindNamedChildRecursive(searchRoot, "Calf_R");
        }

        // Canonical neutral standing transforms (ALWAYS identity/zero so editor preview never double-transforms at runtime!)
        private void ResetLimbsToCanonicalNeutral()
        {
            if (bobbleheadCharacter == null) return;
            ResolveExplicitLegPivots();
            if (bobbleheadCharacter.VisualRoot != null)
                bobbleheadCharacter.VisualRoot.localPosition = Vector3.zero;
            if (bobbleheadCharacter.HeadHinge != null)
                bobbleheadCharacter.HeadHinge.localRotation = Quaternion.identity;
            if (hipLeft != null) hipLeft.localRotation = Quaternion.identity;
            if (hipRight != null) hipRight.localRotation = Quaternion.identity;
            if (thighLeft != null) thighLeft.localRotation = Quaternion.identity;
            if (thighRight != null) thighRight.localRotation = Quaternion.identity;
            if (calfLeft != null) calfLeft.localRotation = Quaternion.identity;
            if (calfRight != null) calfRight.localRotation = Quaternion.identity;
            if (bobbleheadCharacter.LeftArmRoot != null)
                bobbleheadCharacter.LeftArmRoot.localRotation = Quaternion.identity;
            if (bobbleheadCharacter.RightArmRoot != null)
                bobbleheadCharacter.RightArmRoot.localRotation = Quaternion.identity;
            if (bobbleheadCharacter.LeftForearm != null)
                bobbleheadCharacter.LeftForearm.localRotation = Quaternion.identity;
            if (bobbleheadCharacter.RightForearm != null)
                bobbleheadCharacter.RightForearm.localRotation = Quaternion.identity;
        }

        /// <summary>
        /// Resets all limb transforms to canonical identity before saving the Unity scene,
        /// so BorderCorridorScene.unity never serializes dirty hip/thigh rotations.
        /// </summary>
        public void ResetToNeutralStandingForSceneSave()
        {
            ResolveReferences();
            ResetLimbsToCanonicalNeutral();
            currentState = DoormanState.SeatedOnDuty;
            transform.localPosition = exteriorSeatPos;
            transform.localRotation = Quaternion.Euler(0f, exteriorFacingYaw, 0f);
            sitBlend = 1.0f;
            carryBlend = 0.0f;
            PlaceStoolOnFloor(exteriorSeatPos, exteriorFacingYaw);
            Physics.SyncTransforms();
        }

        private void Awake()
        {
            ResolveReferences();
            BuildRoutes();
            ResetLimbsToCanonicalNeutral();
            if (bobbleheadAnimator != null)
            {
                bobbleheadAnimator.SetAttendantMode(true);
                bobbleheadAnimator.SetExternalControllerActive(false);
                bobbleheadAnimator.CacheInitialPoses(forceRecache: true);
                bobbleheadAnimator.ForcePoseDirect();
            }
            ApplyPoseTransforms(immediate: true);
        }

        private void OnEnable()
        {
            if (Application.isPlaying)
            {
                if (pollCoroutine != null) StopCoroutine(pollCoroutine);
                pollCoroutine = StartCoroutine(PollNpcActivityLoop());
            }
        }

        private void OnDisable()
        {
            if (pollCoroutine != null)
            {
                StopCoroutine(pollCoroutine);
                pollCoroutine = null;
            }
        }

        public void Configure(
            BobbleheadCharacter bobble,
            BobbleheadAnimator animator,
            InteractionPoint point,
            Collider collider,
            Transform stool,
            StorefrontDoorScheduleController northDoor = null)
        {
            bobbleheadCharacter = bobble;
            bobbleheadAnimator = animator;
            interactionPoint = point;
            bodyCollider = collider;
            stoolTransform = stool;
            northDoorController = northDoor;
            BuildRoutes();
        }

        public DoormanState CurrentState => currentState;
        public bool IsOffDuty =>
            currentState == DoormanState.OffDutyInside ||
            currentState == DoormanState.WalkingToOffDuty ||
            currentState == DoormanState.WalkingToExterior;

        public bool CanAcceptPlayerInteraction()
        {
            return currentState == DoormanState.SeatedOnDuty || currentState == DoormanState.StandingTalking;
        }

        private void ResolveReferences()
        {
            if (bobbleheadCharacter == null) bobbleheadCharacter = GetComponent<BobbleheadCharacter>();
            if (bobbleheadAnimator == null) bobbleheadAnimator = GetComponent<BobbleheadAnimator>();
            if (interactionPoint == null) interactionPoint = GetComponent<InteractionPoint>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider>();
            if (northDoorController == null && transform.parent != null)
            {
                Transform dN = transform.parent.Find("EsqChihuas_DoorLeaf_N_Pivot");
                if (dN != null) northDoorController = dN.GetComponent<StorefrontDoorScheduleController>();
            }
            if (stoolTransform == null && transform.parent != null)
            {
                stoolTransform = transform.parent.Find("CH_Esteban_Stool");
            }
        }

        /// <summary>
        /// Vertical lift curve (0..1): lifts hips cleanly above the barstool cushion
        /// BEFORE sliding backward onto the seat, and keeps hips lifted while sliding forward off it.
        /// </summary>
        public static float ComputeSeatedLiftFactor(float blend)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(blend / 0.55f));
        }

        /// <summary>
        /// Horizontal slide curve (0..1): keeps Esteban cleanly in front of the stool
        /// until his hips are already raised above the cushion height, then slides onto exteriorSeatPos.
        /// </summary>
        public static float ComputeSeatSlideBackFactor(float blend)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((blend - 0.35f) / 0.65f));
        }

        private void BuildRoutes()
        {
            // Shared unobstructed path starting/ending cleanly IN FRONT of the barstool (never on its center!)
            routePoints = new[]
            {
                exteriorSeatPos + talkStandOffset,
                new Vector3(-11.20f, 0.20f, -17.33f),
                new Vector3(-12.50f, 0.20f, -17.33f),
                new Vector3(-14.00f, 0.20f, -17.72f),
                new Vector3(-15.45f, 0.20f, -17.73f),
                new Vector3(-17.85f, 0.20f, -17.73f),
                offDutyStandPos
            };
        }

        private IEnumerator PollNpcActivityLoop()
        {
            yield return null;
            while (true)
            {
                if (apiClient == null)
                {
                    apiClient = FindAnyObjectByType<ApiClient>();
                }
                if (apiClient != null)
                {
                    bool done = false;
                    apiClient.GetNpcActivity(CharacterId,
                        onSuccess: resp =>
                        {
                            if (resp != null && resp.success && resp.activity != null)
                            {
                                bool onDuty = resp.activity.canInteract &&
                                              !string.Equals(resp.activity.state, "off_duty", System.StringComparison.OrdinalIgnoreCase);
                                ApplyAuthoritativeState(onDuty, immediate: !hasInitialAuthoritativeState);
                                hasInitialAuthoritativeState = true;
                            }
                            done = true;
                        },
                        onError: err =>
                        {
                            Debug.LogWarning($"[EstebanDoorman] Failed to poll activity: {err}");
                            done = true;
                        });

                    float waited = 0f;
                    while (!done && waited < 8f)
                    {
                        waited += Time.deltaTime;
                        yield return null;
                    }
                }
                yield return new WaitForSeconds(Mathf.Max(3f, statusPollIntervalSeconds));
            }
        }

        /// <summary>
        /// Editor / automated verification hook to apply On-Duty or Off-Duty state directly.
        /// </summary>
        public void ApplyAuthoritativeStateForVerification(bool onDuty, bool immediate)
        {
            ResolveReferences();
            BuildRoutes();
            ApplyAuthoritativeState(onDuty, immediate);
        }

        /// <summary>
        /// Editor / automated verification hook to preview Esteban standing cleanly in front of his stool while talking.
        /// </summary>
        public void ApplyStandingPreviewForVerification()
        {
            ResolveReferences();
            BuildRoutes();
            currentState = DoormanState.StandingTalking;
            transform.localPosition = exteriorSeatPos + talkStandOffset;
            transform.localRotation = Quaternion.Euler(0f, exteriorFacingYaw, 0f);
            sitBlend = 0.0f;
            carryBlend = 0.0f;
            PlaceStoolOnFloor(exteriorSeatPos, exteriorFacingYaw);
            ResetLimbsToCanonicalNeutral();
            if (bobbleheadAnimator != null)
            {
                bobbleheadAnimator.UpdateLocomotionState(0f, true);
                bobbleheadAnimator.CacheInitialPoses(forceRecache: true);
                bobbleheadAnimator.ForcePoseDirect();
            }
            Physics.SyncTransforms();
        }

        private void ApplyAuthoritativeState(bool onDuty, bool immediate)
        {
            authoritativeOnDuty = onDuty;

            if (immediate)
            {
                if (onDuty)
                {
                    currentState = DoormanState.SeatedOnDuty;
                    transform.localPosition = exteriorSeatPos;
                    transform.localRotation = Quaternion.Euler(0f, exteriorFacingYaw, 0f);
                    sitBlend = 1.0f;
                    carryBlend = 0.0f;
                    PlaceStoolOnFloor(exteriorSeatPos, exteriorFacingYaw);
                    if (interactionPoint != null) { interactionPoint.canInteract = true; interactionPoint.activityState = "available"; }
                }
                else
                {
                    CloseActiveEstebanDialogueIfOpen();
                    currentState = DoormanState.OffDutyInside;
                    transform.localPosition = offDutyStandPos;
                    transform.localRotation = Quaternion.Euler(0f, offDutyFacingYaw, 0f);
                    sitBlend = 0.0f;
                    carryBlend = 0.0f;
                    PlaceStoolOnFloor(offDutyStoolPos, offDutyFacingYaw);
                    if (interactionPoint != null) { interactionPoint.canInteract = false; interactionPoint.activityState = "off_duty"; }
                }
                if (bobbleheadAnimator != null) bobbleheadAnimator.UpdateLocomotionState(0f, true);
                ApplyPoseTransforms(immediate: true);
                Physics.SyncTransforms();
                return;
            }

            if (!onDuty && (currentState == DoormanState.SeatedOnDuty || currentState == DoormanState.StandingTalking))
            {
                CloseActiveEstebanDialogueIfOpen();
                currentState = DoormanState.WalkingToOffDuty;
                routeIndex = 1;
                if (interactionPoint != null) { interactionPoint.canInteract = false; interactionPoint.activityState = "off_duty"; }
            }
            if (onDuty && currentState == DoormanState.OffDutyInside)
            {
                currentState = DoormanState.WalkingToExterior;
                routeIndex = routePoints.Length - 2;
                doorWaitElapsed = 0f;
                if (interactionPoint != null) { interactionPoint.canInteract = false; interactionPoint.activityState = "off_duty"; }
            }
        }

        private void CloseActiveEstebanDialogueIfOpen()
        {
            if (cachedPlayer == null && Application.isPlaying)
            {
                cachedPlayer = FindAnyObjectByType<FirstPersonPlayer>();
            }
            if (cachedPlayer != null &&
                string.Equals(cachedPlayer.ActiveDialogueCharacterId, CharacterId, System.StringComparison.OrdinalIgnoreCase))
            {
                cachedPlayer.CloseInteractionModal();
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            float dt = Time.deltaTime;
            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonPlayer>();

            bool playerTalkingToEsteban = cachedPlayer != null &&
                string.Equals(cachedPlayer.ActiveDialogueCharacterId, CharacterId, System.StringComparison.OrdinalIgnoreCase);

            switch (currentState)
            {
                case DoormanState.SeatedOnDuty:
                    if (interactionPoint != null) { interactionPoint.canInteract = true; interactionPoint.activityState = "available"; }
                    if (playerTalkingToEsteban)
                    {
                        currentState = DoormanState.StandingTalking;
                    }
                    else
                    {
                        sitBlend = Mathf.MoveTowards(sitBlend, 1.0f, dt * poseBlendSpeed);
                        carryBlend = Mathf.MoveTowards(carryBlend, 0.0f, dt * poseBlendSpeed);
                        Vector3 frontStandPos = exteriorSeatPos + talkStandOffset;
                        Vector3 arcTargetPos = Vector3.Lerp(frontStandPos, exteriorSeatPos, ComputeSeatSlideBackFactor(sitBlend));
                        transform.localPosition = Vector3.MoveTowards(transform.localPosition, arcTargetPos, dt * 1.4f);
                        Quaternion seatRot = Quaternion.Euler(0f, exteriorFacingYaw, 0f);
                        transform.localRotation = Quaternion.RotateTowards(transform.localRotation, seatRot, dt * 220f);
                        PlaceStoolOnFloor(exteriorSeatPos, exteriorFacingYaw);
                    }
                    if (bobbleheadAnimator != null) bobbleheadAnimator.UpdateLocomotionState(0f, true);
                    break;

                case DoormanState.StandingTalking:
                    if (interactionPoint != null) { interactionPoint.canInteract = true; interactionPoint.activityState = "available"; }
                    if (!playerTalkingToEsteban)
                    {
                        currentState = DoormanState.SeatedOnDuty;
                    }
                    else
                    {
                        sitBlend = Mathf.MoveTowards(sitBlend, 0.0f, dt * poseBlendSpeed);
                        carryBlend = Mathf.MoveTowards(carryBlend, 0.0f, dt * poseBlendSpeed);
                        Vector3 frontStandPos = exteriorSeatPos + talkStandOffset;
                        Vector3 arcTargetPos = Vector3.Lerp(frontStandPos, exteriorSeatPos, ComputeSeatSlideBackFactor(sitBlend));
                        transform.localPosition = Vector3.MoveTowards(transform.localPosition, arcTargetPos, dt * 1.25f);
                        if (cachedPlayer != null)
                        {
                            Vector3 toPlayer = cachedPlayer.transform.position - transform.position;
                            toPlayer.y = 0f;
                            if (toPlayer.sqrMagnitude > 0.01f)
                            {
                                Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, dt * 240f);
                            }
                        }
                        PlaceStoolOnFloor(exteriorSeatPos, exteriorFacingYaw);
                    }
                    if (bobbleheadAnimator != null) bobbleheadAnimator.UpdateLocomotionState(0f, true);
                    break;

                case DoormanState.WalkingToOffDuty:
                    if (interactionPoint != null) { interactionPoint.canInteract = false; interactionPoint.activityState = "off_duty"; }
                    sitBlend = Mathf.MoveTowards(sitBlend, 0.0f, dt * poseBlendSpeed);
                    carryBlend = Mathf.MoveTowards(carryBlend, 1.0f, dt * poseBlendSpeed);
                    StepRouteForward(dt);
                    AttachStoolToCarryPose();
                    break;

                case DoormanState.OffDutyInside:
                    if (interactionPoint != null) { interactionPoint.canInteract = false; interactionPoint.activityState = "off_duty"; }
                    sitBlend = Mathf.MoveTowards(sitBlend, 0.0f, dt * poseBlendSpeed);
                    carryBlend = Mathf.MoveTowards(carryBlend, 0.0f, dt * poseBlendSpeed);
                    transform.localPosition = offDutyStandPos;
                    transform.localRotation = Quaternion.Euler(0f, offDutyFacingYaw, 0f);
                    PlaceStoolOnFloor(offDutyStoolPos, offDutyFacingYaw);
                    if (bobbleheadAnimator != null) bobbleheadAnimator.UpdateLocomotionState(0f, true);
                    break;

                case DoormanState.WalkingToExterior:
                    if (interactionPoint != null) { interactionPoint.canInteract = false; interactionPoint.activityState = "off_duty"; }
                    // Wait for the North glass door to swing open before passing through X = -12.00
                    if (routeIndex <= 2 && northDoorController != null && northDoorController.CurrentLocalYaw < 45f && doorWaitElapsed < 2.2f)
                    {
                        doorWaitElapsed += dt;
                        if (bobbleheadAnimator != null) bobbleheadAnimator.UpdateLocomotionState(0f, true);
                        AttachStoolToCarryPose();
                        break;
                    }
                    sitBlend = Mathf.MoveTowards(sitBlend, 0.0f, dt * poseBlendSpeed);
                    carryBlend = Mathf.MoveTowards(carryBlend, 1.0f, dt * poseBlendSpeed);
                    StepRouteBackward(dt);
                    AttachStoolToCarryPose();
                    break;
            }
        }

        private void StepRouteForward(float dt)
        {
            if (routePoints == null || routeIndex >= routePoints.Length)
            {
                currentState = DoormanState.OffDutyInside;
                PlaceStoolOnFloor(offDutyStoolPos, offDutyFacingYaw);
                if (bobbleheadAnimator != null) bobbleheadAnimator.UpdateLocomotionState(0f, true);
                return;
            }

            Vector3 target = routePoints[routeIndex];
            Vector3 diff = target - transform.localPosition;
            diff.y = 0f;
            float dist = diff.magnitude;
            if (dist < 0.08f)
            {
                transform.localPosition = target;
                routeIndex++;
                if (routeIndex >= routePoints.Length)
                {
                    currentState = DoormanState.OffDutyInside;
                    PlaceStoolOnFloor(offDutyStoolPos, offDutyFacingYaw);
                    if (bobbleheadAnimator != null) bobbleheadAnimator.UpdateLocomotionState(0f, true);
                }
                return;
            }

            Vector3 dir = diff / dist;
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, walkSpeed * dt);
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, targetRot, 320f * dt);
            if (bobbleheadAnimator != null) bobbleheadAnimator.UpdateLocomotionState(walkSpeed, true);
        }

        private void StepRouteBackward(float dt)
        {
            if (routePoints == null || routeIndex < 0)
            {
                currentState = DoormanState.SeatedOnDuty;
                transform.localPosition = exteriorSeatPos + talkStandOffset;
                transform.localRotation = Quaternion.Euler(0f, exteriorFacingYaw, 0f);
                sitBlend = 0.0f;
                carryBlend = 0.0f;
                PlaceStoolOnFloor(exteriorSeatPos, exteriorFacingYaw);
                if (interactionPoint != null) { interactionPoint.canInteract = true; interactionPoint.activityState = "available"; }
                if (bobbleheadAnimator != null) bobbleheadAnimator.UpdateLocomotionState(0f, true);
                return;
            }

            Vector3 target = routePoints[routeIndex];
            Vector3 diff = target - transform.localPosition;
            diff.y = 0f;
            float dist = diff.magnitude;
            if (dist < 0.08f)
            {
                transform.localPosition = target;
                routeIndex--;
                if (routeIndex < 0)
                {
                    currentState = DoormanState.SeatedOnDuty;
                    transform.localPosition = exteriorSeatPos + talkStandOffset;
                    transform.localRotation = Quaternion.Euler(0f, exteriorFacingYaw, 0f);
                    sitBlend = 0.0f;
                    carryBlend = 0.0f;
                    PlaceStoolOnFloor(exteriorSeatPos, exteriorFacingYaw);
                    if (interactionPoint != null) { interactionPoint.canInteract = true; interactionPoint.activityState = "available"; }
                    if (bobbleheadAnimator != null) bobbleheadAnimator.UpdateLocomotionState(0f, true);
                }
                return;
            }

            Vector3 dir = diff / dist;
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, walkSpeed * dt);
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, targetRot, 320f * dt);
            if (bobbleheadAnimator != null) bobbleheadAnimator.UpdateLocomotionState(walkSpeed, true);
        }

        private void PlaceStoolOnFloor(Vector3 localPos, float localYaw)
        {
            if (stoolTransform == null) return;
            stoolTransform.localPosition = localPos;
            stoolTransform.localRotation = Quaternion.Euler(0f, localYaw, 0f);
        }

        private void AttachStoolToCarryPose()
        {
            if (stoolTransform == null) return;
            Vector3 forward = transform.localRotation * Vector3.forward;
            stoolTransform.localPosition = transform.localPosition + forward * 0.28f + Vector3.up * 0.18f;
            stoolTransform.localRotation = transform.localRotation * Quaternion.Euler(8f, 0f, 0f);
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            ApplyPoseTransforms(immediate: false);
        }

        private void ApplyPoseTransforms(bool immediate)
        {
            if (bobbleheadCharacter == null) return;
            ResolveExplicitLegPivots();

            // 1. Lift hips cleanly ON TOP of the tall chrome barstool cushion BEFORE sliding backward!
            if (bobbleheadCharacter.VisualRoot != null)
            {
                float liftFactor = ComputeSeatedLiftFactor(sitBlend);
                bobbleheadCharacter.VisualRoot.localPosition = new Vector3(0f, seatedVisualLiftY * liftFactor, seatedVisualForwardZ * sitBlend);
            }

            if (sitBlend > 0.01f)
            {
                Quaternion thighSit = Quaternion.Euler(-72f, 0f, 0f);
                Quaternion kneeSit = Quaternion.Euler(68f, 0f, 0f);
                Quaternion armSitL = Quaternion.Euler(-14f, 0f, -5f);
                Quaternion armSitR = Quaternion.Euler(-14f, 0f, 5f);
                Quaternion forearmSit = Quaternion.Euler(-24f, 0f, 0f);

                // Drive Left_Leg_Root / Right_Leg_Root explicitly & keep Thigh_L / Thigh_R strictly identity when seated!
                if (hipLeft != null) hipLeft.localRotation = Quaternion.Slerp(Quaternion.identity, thighSit, sitBlend);
                if (hipRight != null) hipRight.localRotation = Quaternion.Slerp(Quaternion.identity, thighSit, sitBlend);
                if (thighLeft != null) thighLeft.localRotation = Quaternion.identity;
                if (thighRight != null) thighRight.localRotation = Quaternion.identity;
                if (calfLeft != null) calfLeft.localRotation = Quaternion.Slerp(Quaternion.identity, kneeSit, sitBlend);
                if (calfRight != null) calfRight.localRotation = Quaternion.Slerp(Quaternion.identity, kneeSit, sitBlend);
                if (bobbleheadCharacter.LeftArmRoot != null)
                    bobbleheadCharacter.LeftArmRoot.localRotation = Quaternion.Slerp(
                        Quaternion.identity, armSitL, sitBlend);
                if (bobbleheadCharacter.RightArmRoot != null)
                    bobbleheadCharacter.RightArmRoot.localRotation = Quaternion.Slerp(
                        Quaternion.identity, armSitR, sitBlend);
                if (bobbleheadCharacter.LeftForearm != null)
                    bobbleheadCharacter.LeftForearm.localRotation = Quaternion.Slerp(
                        Quaternion.identity, forearmSit, sitBlend);
                if (bobbleheadCharacter.RightForearm != null)
                    bobbleheadCharacter.RightForearm.localRotation = Quaternion.Slerp(
                        Quaternion.identity, forearmSit, sitBlend);
            }
            else if (currentState == DoormanState.StandingTalking || currentState == DoormanState.OffDutyInside)
            {
                if (hipLeft != null) hipLeft.localRotation = Quaternion.identity;
                if (hipRight != null) hipRight.localRotation = Quaternion.identity;
                if (thighLeft != null) thighLeft.localRotation = Quaternion.identity;
                if (thighRight != null) thighRight.localRotation = Quaternion.identity;
                if (calfLeft != null) calfLeft.localRotation = Quaternion.identity;
                if (calfRight != null) calfRight.localRotation = Quaternion.identity;
            }
            else
            {
                // Walking states: keep hip roots strictly identity so BobbleheadAnimator's Thigh_L/Thigh_R stride is exact!
                if (hipLeft != null) hipLeft.localRotation = Quaternion.identity;
                if (hipRight != null) hipRight.localRotation = Quaternion.identity;
            }

            // 2. Carrying stool upper-body pose when transitioning between entrance and Salón 1
            if (carryBlend > 0.01f)
            {
                Quaternion armCarryL = Quaternion.Euler(-46f, 0f, 16f);
                Quaternion armCarryR = Quaternion.Euler(-46f, 0f, -16f);
                Quaternion forearmCarry = Quaternion.Euler(-34f, 0f, 0f);

                if (bobbleheadCharacter.LeftArmRoot != null)
                    bobbleheadCharacter.LeftArmRoot.localRotation = Quaternion.Slerp(
                        bobbleheadCharacter.LeftArmRoot.localRotation, armCarryL, carryBlend);
                if (bobbleheadCharacter.RightArmRoot != null)
                    bobbleheadCharacter.RightArmRoot.localRotation = Quaternion.Slerp(
                        bobbleheadCharacter.RightArmRoot.localRotation, armCarryR, carryBlend);
                if (bobbleheadCharacter.LeftForearm != null)
                    bobbleheadCharacter.LeftForearm.localRotation = Quaternion.Slerp(
                        bobbleheadCharacter.LeftForearm.localRotation, forearmCarry, carryBlend);
                if (bobbleheadCharacter.RightForearm != null)
                    bobbleheadCharacter.RightForearm.localRotation = Quaternion.Slerp(
                        bobbleheadCharacter.RightForearm.localRotation, forearmCarry, carryBlend);
            }

            // 3. Subtle head tracking toward nearby player when On Duty (no jitter!)
            if (bobbleheadCharacter.HeadHinge != null && !IsOffDuty && Application.isPlaying)
            {
                float targetYaw = 0f;
                float targetPitch = 0f;
                if (cachedPlayer != null)
                {
                    Vector3 toPlayer = (cachedPlayer.transform.position + Vector3.up * 1.55f) - (transform.position + Vector3.up * 1.48f);
                    float dist = toPlayer.magnitude;
                    if (dist <= headTrackRange && dist > 0.35f)
                    {
                        Vector3 localDir = transform.InverseTransformDirection(toPlayer.normalized);
                        if (localDir.z > 0.15f)
                        {
                            targetYaw = Mathf.Clamp(Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg, -headTrackMaxYaw, headTrackMaxYaw);
                            targetPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -1f, 1f)) * Mathf.Rad2Deg, -headTrackMaxPitch, headTrackMaxPitch);
                        }
                    }
                }
                float smooth = immediate ? 1f : Mathf.Clamp01(Time.deltaTime * 4.5f);
                currentHeadYaw = Mathf.Lerp(currentHeadYaw, targetYaw, smooth);
                currentHeadPitch = Mathf.Lerp(currentHeadPitch, targetPitch, smooth);
                bobbleheadCharacter.HeadHinge.localRotation = Quaternion.Euler(currentHeadPitch, currentHeadYaw, 0f);
            }
        }
    }
}
