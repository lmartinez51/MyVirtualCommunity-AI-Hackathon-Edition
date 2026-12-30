using System.Collections;
using UnityEngine;
using MyVirtualCommunity.Character;
using MyVirtualCommunity.Client.Api;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Controls Cecy (Cecilia), the virtual barista behind the counter at México Mágico:
    /// - Authoritative World Core visibility ('cafe:mexico-magico'): visible ONLY while open.
    /// - Wooden barista step support: stands elevated on MM_BaristaWoodStep (Y = 0.38m) behind
    ///   the POS counter and smoothly steps down to the tile floor (Y = 0.20m) and back up when
    ///   shifting within her bounded barista pocket.
    /// - Strictly bounded micro-mobility (zero clipping into counters, vitrine, espresso bench, or walls).
    /// - Jitter-free head-tracking (stores smoothed yaw/pitch independently of BobbleheadAnimator.LateUpdate!)
    ///   plus subtle body yaw turn when the player stands to her side inside the café.
    /// - One-time-per-visit comic welcome speech bubble ("Buen día, bienvenido, ¡pase!") triggered
    ///   after the player takes ~2 steps inside, suppressed while inside, and reset only upon exiting.
    /// - Simulated purchase counter hook ready for the future player wallet/currency system.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class MexicoMagicoBaristaController : MonoBehaviour
    {
        public const string CharacterId = "cecy-mexico-magico-attendant";
        public const string LinkedBusinessId = "cafe:mexico-magico";
        public const string WelcomeMessageEs = "Buen día, bienvenido, ¡pase!";
        public const string WelcomeMessageEn = "Good day, welcome in!";

        [Header("Dependencies")]
        [SerializeField] private BobbleheadCharacter bobbleheadCharacter;
        [SerializeField] private BobbleheadAnimator bobbleheadAnimator;
        [SerializeField] private InteractionPoint interactionPoint;
        [SerializeField] private Collider bodyCollider;

        [Header("Authoritative Schedule Binding")]
        public string linkedBusinessId = LinkedBusinessId;
        public float statusPollIntervalSeconds = 5.0f;

        [Header("Wooden Barista Step & Floor Elevation")]
        public float floorY = 0.20f;
        public float stepTopY = 0.38f;
        public float stepMinX = -13.84f;
        public float stepMaxX = -12.92f;
        public float stepMinZ = -15.54f;
        public float stepMaxZ = -15.10f;
        public float stepTransitionSpeed = 0.95f;

        [Header("Bounded Barista Pocket (World / Annex Coordinates)")]
        public Vector3 homePosition = new Vector3(-13.38f, 0.38f, -15.36f);
        public float minX = -13.78f;
        public float maxX = -13.00f;
        public float minZ = -15.88f;
        public float maxZ = -15.32f;
        public float walkSpeed = 0.42f;
        public float minIdlePauseSeconds = 8.0f;
        public float maxIdlePauseSeconds = 13.0f;

        [Header("Welcome Bubble Settings")]
        public float welcomeTriggerMaxX = -12.85f; // ~2 steps inside the doorway (door X = -11.96m)
        public float resetExitMinX = -11.65f;      // Back out on the sidewalk
        public float welcomeDurationSeconds = 5.5f;

        [Header("Runtime Inspection")]
        [SerializeField] private bool isOpenAuthoritative = true;
        [SerializeField] private bool hasGreetedThisVisit = false;
        [SerializeField] private float welcomeBubbleTimer = 0f;
        [SerializeField] private float currentHeadYaw = 0f;
        [SerializeField] private float currentHeadPitch = 0f;
        [SerializeField] private float currentBodyYawOffset = 0f;
        [SerializeField] private int simulatedPurchasesThisSession = 0;
        [SerializeField] private int totalSimulatedSpendMxn = 0;

        private ApiClient apiClient;
        private Coroutine pollCoroutine;
        private FirstPersonPlayer cachedPlayer;
        private TimeOfDayEnvironmentController cachedTimeOfDay;

        private Vector3[] pocketWaypoints;
        private int currentWaypointIndex = 0;
        private float pauseTimer = 9.0f;
        private bool isShifting = false;
        private Quaternion initHeadLocalRot = Quaternion.identity;
        private bool headInitCached = false;

        public bool IsVisible => isOpenAuthoritative;
        public bool HasGreetedThisVisit => hasGreetedThisVisit;
        public bool IsWelcomeBubbleVisible => isOpenAuthoritative && welcomeBubbleTimer > 0f;
        public float CurrentHeadYaw => currentHeadYaw;
        public float CurrentHeadPitch => currentHeadPitch;
        public float CurrentBodyYawOffset => currentBodyYawOffset;
        public int SimulatedPurchasesThisSession => simulatedPurchasesThisSession;
        public int TotalSimulatedSpendMxn => totalSimulatedSpendMxn;
        public bool IsOnWoodenStepNow => IsOnWoodenStep(transform.localPosition);

        /// <summary>
        /// Strict interior bounds check for México Mágico's real L-shaped layout
        /// (0.10m inward margin behind the storefront glass plane X = -11.96m):
        ///   - Front barista workspace (X = -15.45..-12.06): full width Z = -16.20..-13.50
        ///   - Rear gallery, stairs &amp; kitchen (X = -25.60..-15.45): real 3-tile width Z = -15.40..-13.50
        /// </summary>
        public static bool IsPointInsideMexicoMagicoInterior(Vector3 worldPos)
        {
            if (worldPos.x > -12.06f || worldPos.x < -25.60f || worldPos.z > -13.50f)
                return false;
            float minZ = worldPos.x >= -15.45f ? -16.20f : -15.40f;
            return worldPos.z >= minZ;
        }

        private void Awake()
        {
            ResolveReferences();
            BuildPocketWaypoints();
            if (bobbleheadAnimator != null)
            {
                bobbleheadAnimator.SetAttendantMode(true);
                bobbleheadAnimator.SetExternalControllerActive(false);
                bobbleheadAnimator.CacheInitialPoses();
                bobbleheadAnimator.ForcePoseDirect();
            }
            CacheHeadInit();
        }

        private void OnEnable()
        {
            if (Application.isPlaying && !string.IsNullOrEmpty(linkedBusinessId))
            {
                if (pollCoroutine != null) StopCoroutine(pollCoroutine);
                pollCoroutine = StartCoroutine(PollBusinessStatusLoop());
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
            Collider collider)
        {
            bobbleheadCharacter = bobble;
            bobbleheadAnimator = animator;
            interactionPoint = point;
            bodyCollider = collider;
            BuildPocketWaypoints();
            CacheHeadInit();
        }

        private void ResolveReferences()
        {
            if (bobbleheadCharacter == null) bobbleheadCharacter = GetComponent<BobbleheadCharacter>();
            if (bobbleheadAnimator == null) bobbleheadAnimator = GetComponent<BobbleheadAnimator>();
            if (interactionPoint == null) interactionPoint = GetComponent<InteractionPoint>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider>();
        }

        private bool IsOnWoodenStep(Vector3 localPos)
        {
            return localPos.x >= stepMinX && localPos.x <= stepMaxX &&
                   localPos.z >= stepMinZ && localPos.z <= stepMaxZ;
        }

        private void BuildPocketWaypoints()
        {
            pocketWaypoints = new[]
            {
                ClampToPocketXZ(homePosition),                                // On wooden step, center behind POS
                ClampToPocketXZ(new Vector3(-13.12f, stepTopY, -15.36f)),     // On wooden step, toward vitrine
                ClampToPocketXZ(new Vector3(-13.66f, floorY, -15.84f)),       // Stepped down onto tile floor toward espresso
            };
        }

        private void CacheHeadInit()
        {
            ResolveReferences();
            if (!headInitCached && bobbleheadCharacter != null && bobbleheadCharacter.HeadHinge != null)
            {
                initHeadLocalRot = bobbleheadCharacter.HeadHinge.localRotation;
                headInitCached = true;
            }
        }

        private Vector3 ClampToPocketXZ(Vector3 pos)
        {
            return new Vector3(
                Mathf.Clamp(pos.x, minX, maxX),
                pos.y,
                Mathf.Clamp(pos.z, minZ, maxZ));
        }

        private IEnumerator PollBusinessStatusLoop()
        {
            yield return null;
            while (true)
            {
                if (apiClient == null)
                {
                    apiClient = FindAnyObjectByType<ApiClient>();
                }
                if (apiClient != null && !string.IsNullOrEmpty(linkedBusinessId))
                {
                    bool done = false;
                    apiClient.GetBusinessStatus(linkedBusinessId,
                        onSuccess: resp =>
                        {
                            if (resp != null && resp.success && resp.status != null)
                            {
                                ApplyAuthoritativeOpenState(resp.status.isOpen);
                            }
                            done = true;
                        },
                        onError: err =>
                        {
                            Debug.LogWarning($"[MexicoMagicoBarista] Status poll failed for '{linkedBusinessId}': {err}");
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

        public void ApplyAuthoritativeOpenState(bool isOpen)
        {
            isOpenAuthoritative = isOpen;
            ResolveReferences();

            if (bodyCollider != null) bodyCollider.enabled = isOpen;
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].enabled = isOpen;
            }

            if (interactionPoint != null)
            {
                interactionPoint.isHiddenUntilAuthoritativeSync = !isOpen;
                interactionPoint.canInteract = isOpen;
                if (!isOpen)
                {
                    interactionPoint.isWorldBubbleActive = false;
                }
            }

            if (!isOpen)
            {
                welcomeBubbleTimer = 0f;
            }
        }

        public void RecordSimulatedPurchase(string itemName, int priceMxn)
        {
            simulatedPurchasesThisSession++;
            totalSimulatedSpendMxn += Mathf.Max(0, priceMxn);
            Debug.Log($"[MexicoMagicoBarista] Simulated payment recorded: {itemName} (${priceMxn} MXN) | Total session: {simulatedPurchasesThisSession} (${totalSimulatedSpendMxn} MXN)");
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonPlayer>();
            Vector3? pPos = cachedPlayer != null ? (Vector3?)cachedPlayer.transform.position : null;
            StepLogic(Time.deltaTime, pPos);
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || !isOpenAuthoritative) return;
            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonPlayer>();
            if (cachedPlayer != null)
            {
                ApplyHeadAndBodyTracking(cachedPlayer.transform.position + Vector3.up * 1.55f, Time.deltaTime);
            }
        }

        public void StepForVerification(float dt, Vector3? playerWorldPosOverride = null)
        {
            if (pocketWaypoints == null || pocketWaypoints.Length == 0) BuildPocketWaypoints();
            StepLogic(dt, playerWorldPosOverride);
            if (isOpenAuthoritative && playerWorldPosOverride.HasValue)
            {
                ApplyHeadAndBodyTracking(playerWorldPosOverride.Value + Vector3.up * 1.55f, Mathf.Max(dt, 0.5f));
            }
        }

        private void StepLogic(float dt, Vector3? playerPosOpt)
        {
            if (dt < 0f) dt = 0f;
            if (!isOpenAuthoritative) return;

            bool playerInsideCafe = false;
            bool playerNearDoor = false;
            bool talkingToCecy = cachedPlayer != null &&
                                 cachedPlayer.CurrentUIState == PrimaryUIState.Dialogue &&
                                 interactionPoint != null;

            if (playerPosOpt.HasValue)
            {
                Vector3 p = playerPosOpt.Value;
                playerInsideCafe = IsPointInsideMexicoMagicoInterior(p);
                playerNearDoor = p.x > -12.06f && p.x <= -7.80f && p.z >= -16.20f && p.z <= -12.60f;

                // Reset one-time greeting flag ONLY after player exits back outside onto the sidewalk
                if (p.x >= resetExitMinX)
                {
                    hasGreetedThisVisit = false;
                }
                // Fire once per visit after taking ~2 steps inside México Mágico
                else if (!hasGreetedThisVisit &&
                         playerInsideCafe &&
                         p.x <= welcomeTriggerMaxX)
                {
                    hasGreetedThisVisit = true;
                    welcomeBubbleTimer = welcomeDurationSeconds;
                    if (interactionPoint != null) interactionPoint.isWorldBubbleActive = true;
                }
            }

            if (interactionPoint != null)
            {
                interactionPoint.canInteract = isOpenAuthoritative && playerInsideCafe;
            }

            if (welcomeBubbleTimer > 0f)
            {
                welcomeBubbleTimer -= dt;
                if (welcomeBubbleTimer <= 0f)
                {
                    welcomeBubbleTimer = 0f;
                    if (interactionPoint != null) interactionPoint.isWorldBubbleActive = false;
                }
            }

            // Bounded pocket micro-mobility (steps smoothly down/up the wooden barista step!)
            float movedSpeed = 0f;
            Vector3 cur = transform.localPosition;
            Vector3 next = cur;

            if (playerInsideCafe || talkingToCecy || playerNearDoor)
            {
                isShifting = false;
                // When a customer enters, smoothly return onto the wooden step facing the counter
                Vector3 serveTarget = ClampToPocketXZ(homePosition);
                Vector3 towardServe = Vector3.MoveTowards(cur, new Vector3(serveTarget.x, cur.y, serveTarget.z), walkSpeed * dt);
                Vector2 move2D = new Vector2(towardServe.x - cur.x, towardServe.z - cur.z);
                if (move2D.sqrMagnitude > 1e-6f)
                {
                    next = new Vector3(towardServe.x, cur.y, towardServe.z);
                    movedSpeed = move2D.magnitude / Mathf.Max(dt, 0.001f);
                }
            }
            else if (pocketWaypoints != null && pocketWaypoints.Length > 0)
            {
                if (!isShifting)
                {
                    pauseTimer -= dt;
                    if (pauseTimer <= 0f)
                    {
                        currentWaypointIndex = (currentWaypointIndex + 1) % pocketWaypoints.Length;
                        isShifting = true;
                    }
                }
                else
                {
                    Vector3 target = pocketWaypoints[currentWaypointIndex];
                    Vector3 towardTarget = Vector3.MoveTowards(cur, new Vector3(target.x, cur.y, target.z), walkSpeed * dt);
                    Vector2 move2D = new Vector2(towardTarget.x - cur.x, towardTarget.z - cur.z);
                    if (move2D.sqrMagnitude > 1e-6f)
                    {
                        next = new Vector3(towardTarget.x, cur.y, towardTarget.z);
                        movedSpeed = move2D.magnitude / Mathf.Max(dt, 0.001f);
                        float walkYaw = Mathf.Atan2(move2D.x, move2D.y) * Mathf.Rad2Deg;
                        currentBodyYawOffset = Mathf.Lerp(currentBodyYawOffset, Mathf.Clamp(walkYaw, -42f, 42f), Mathf.Clamp01(4.5f * dt));
                    }
                    else
                    {
                        isShifting = false;
                        pauseTimer = Random.Range(minIdlePauseSeconds, maxIdlePauseSeconds);
                    }
                }
            }

            // Clamp XZ strictly inside barista pocket and smoothly interpolate Y between floor (0.20m) & step (0.38m)
            next = ClampToPocketXZ(next);
            float targetY = IsOnWoodenStep(next) ? stepTopY : floorY;
            next.y = Mathf.MoveTowards(cur.y, targetY, stepTransitionSpeed * dt);
            transform.localPosition = next;

            if (!isShifting && !(playerInsideCafe || talkingToCecy || playerNearDoor))
            {
                currentBodyYawOffset = Mathf.Lerp(currentBodyYawOffset, 0f, Mathf.Clamp01(3.5f * dt));
                transform.localRotation = Quaternion.Euler(0f, currentBodyYawOffset, 0f);
            }

            if (bobbleheadAnimator != null)
            {
                bobbleheadAnimator.SetAttendantMode(true);
                bobbleheadAnimator.UpdateLocomotionState(movedSpeed, true);
            }
        }

        private void ApplyHeadAndBodyTracking(Vector3 targetWorldPos, float dt)
        {
            CacheHeadInit();
            if (bobbleheadCharacter == null || bobbleheadCharacter.HeadHinge == null) return;

            Transform hinge = bobbleheadCharacter.HeadHinge;
            Vector3 toTarget = targetWorldPos - hinge.position;
            float dist = toTarget.magnitude;

            bool shouldTrack = dist < 9.5f &&
                               targetWorldPos.x <= -7.80f &&
                               targetWorldPos.z >= -16.30f &&
                               targetWorldPos.z <= -12.60f;

            float desiredBodyYaw = 0f;
            float desiredHeadYaw = 0f;
            float desiredHeadPitch = 0f;

            if (shouldTrack && dist > 0.1f)
            {
                // World yaw angle relative to North (+Z) base facing (parent AnnexBuilding has identity rotation)
                float worldYawFromNorth = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;

                // Subtle torso turn when customer stands off to her side (|angle| > 35°), clamped ±42°
                if (Mathf.Abs(worldYawFromNorth) > 35f && !isShifting)
                {
                    float excess = Mathf.Sign(worldYawFromNorth) * (Mathf.Abs(worldYawFromNorth) - 35f);
                    desiredBodyYaw = Mathf.Clamp(excess, -42f, 42f);
                }

                // Remaining yaw handled smoothly by HeadHinge relative to her current body orientation
                float relativeYaw = Mathf.DeltaAngle(currentBodyYawOffset, worldYawFromNorth);
                desiredHeadYaw = Mathf.Clamp(relativeYaw, -78f, 78f);

                float horizDist = Mathf.Max(0.2f, new Vector2(toTarget.x, toTarget.z).magnitude);
                desiredHeadPitch = Mathf.Clamp(-Mathf.Atan2(toTarget.y, horizDist) * Mathf.Rad2Deg, -22f, 22f);
            }

            float blend = Mathf.Clamp01(7.0f * Mathf.Max(dt, 0.016f));

            // Update our OWN smoothed state — NEVER read back hinge.localRotation (which BobbleheadAnimator resets each frame!)
            if (!isShifting)
            {
                currentBodyYawOffset = Mathf.Lerp(currentBodyYawOffset, desiredBodyYaw, Mathf.Clamp01(4.2f * Mathf.Max(dt, 0.016f)));
                transform.localRotation = Quaternion.Euler(0f, currentBodyYawOffset, 0f);
            }

            currentHeadYaw = Mathf.Lerp(currentHeadYaw, desiredHeadYaw, blend);
            currentHeadPitch = Mathf.Lerp(currentHeadPitch, desiredHeadPitch, blend);

            // Direct assignment AFTER BobbleheadAnimator.LateUpdate guarantees zero 60Hz jitter/fighting!
            hinge.localRotation = initHeadLocalRot * Quaternion.Euler(currentHeadPitch, currentHeadYaw, 0f);
        }

        private void OnGUI()
        {
            if (!IsWelcomeBubbleVisible) return;

            if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<FirstPersonPlayer>();
            if (cachedPlayer != null && !IsPointInsideMexicoMagicoInterior(cachedPlayer.transform.position))
            {
                return;
            }
            if (cachedPlayer != null &&
                (cachedPlayer.CurrentUIState != PrimaryUIState.Exploration || cachedPlayer.IsUndergroundOrTunnelHud()))
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 anchor = transform.position + Vector3.up * 2.02f;
            if (bobbleheadCharacter != null && bobbleheadCharacter.HeadHinge != null)
            {
                anchor = bobbleheadCharacter.HeadHinge.position + Vector3.up * 0.64f;
            }

            if (Vector3.Distance(cam.transform.position, anchor) > 20f) return;

            Vector3 sp = cam.WorldToScreenPoint(anchor);
            if (sp.z <= 0.2f) return;

            if (cachedTimeOfDay == null) cachedTimeOfDay = FindFirstObjectByType<TimeOfDayEnvironmentController>();
            bool isNight = cachedTimeOfDay != null && cachedTimeOfDay.IsNight;

            bool isEs = cachedPlayer == null || cachedPlayer.CurrentLanguage != "en";
            string text = isEs ? WelcomeMessageEs : WelcomeMessageEn;

            float bob = Mathf.Sin(Time.unscaledTime * 3.8f) * 2.5f;
            Vector2 guiAnchor = new Vector2(sp.x, Screen.height - sp.y);
            NpcComicBubbleRenderer.DrawWorldSpeechBubble(
                guiAnchor,
                "Cecy",
                text,
                isNight,
                bob);
        }
    }
}
