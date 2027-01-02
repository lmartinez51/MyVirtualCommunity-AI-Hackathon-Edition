using System.Collections;
using UnityEngine;
using MyVirtualCommunity.Client.Progression;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Interactive cast-iron manhole access linking the surface streets of Ciudad Juarez
    /// to the underground storm-drain collector network via a smooth lid slide + ladder climb.
    /// Also carries the Phase-2-ready flag (triggerBackroomsNoClipTwist) for the Av. Benito Juarez
    /// x Calle Azucenas manhole Easter Egg.
    /// </summary>
    public class SewerManholeInteractable : MonoBehaviour
    {
        [Header("Identity")]
        public string manholeId = "manhole_juarez_azucenas";
        public string labelEs = "Alcantarilla (Av. Juárez × Azucenas)";
        public string labelEn = "Storm Drain Manhole (Av. Juarez x Azucenas)";

        [Header("Surface & Underground Anchors")]
        public Transform lidPivot;
        public Vector3 surfaceExitPosition;
        public float surfaceExitYaw = 0f;
        public Vector3 undergroundLandingPosition;
        public float undergroundLandingYaw = 0f;
        public float interactionRadius = 2.65f;

        [Header("Phase 2 Hook (Legacy Dimensional Transition)")]
        [Tooltip("Left false in Phase 1 so all manholes access the underground storm-drain network. Phase 2 flips this on the Av. Juarez x Azucenas manhole.")]
        public bool triggerBackroomsNoClipTwist = false;

        private bool isTransitioning = false;
        private Vector3 lidClosedLocalPos;
        private bool hasSavedLidPos = false;
        private AudioSource audioSource;
        private AudioClip ironScrapeClip;

        private void Awake()
        {
            if (lidPivot != null)
            {
                lidClosedLocalPos = lidPivot.localPosition;
                hasSavedLidPos = true;
            }
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1.0f;
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            audioSource.minDistance = 1.5f;
            audioSource.maxDistance = 14.0f;
            audioSource.dopplerLevel = 0f;
            audioSource.volume = 0.55f;
            ironScrapeClip = CreateIronScrapeClip();
        }

        public bool IsPlayerNearSurface(Vector3 playerPos)
        {
            if (playerPos.y < -1.2f) return false;
            Vector3 center = (lidPivot != null && !isTransitioning) ? lidPivot.position : transform.position;
            Vector2 d = new Vector2(playerPos.x - center.x, playerPos.z - center.z);
            return d.magnitude <= interactionRadius;
        }

        /// <summary>
        /// Camera-aware surface proximity check (Option A): prevents the [E] prompt from firing
        /// when the manhole is behind the player or off-screen below their feet while staring
        /// straight ahead at the horizon, while allowing a natural look-down extension up to 1.45 m
        /// when actively aiming toward the cover.
        /// </summary>
        public bool IsPlayerNearSurfaceForPlayer(Vector3 playerPos, Transform cameraTransform)
        {
            if (playerPos.y < -1.2f || isTransitioning) return false;
            Vector3 center = lidPivot != null ? lidPivot.position : transform.position;
            Vector2 d = new Vector2(playerPos.x - center.x, playerPos.z - center.z);
            float planarDist = d.magnitude;

            if (cameraTransform == null)
            {
                return planarDist <= interactionRadius;
            }

            float lookDownRadius = Mathf.Max(interactionRadius, 1.45f);
            if (planarDist > lookDownRadius) return false;

            Vector3 camPos = cameraTransform.position;
            Vector3 camFwd = cameraTransform.forward;
            Vector3 delta = center - camPos;
            if (delta.sqrMagnitude < 1e-6f) return false;
            Vector3 toCover = delta.normalized;
            float lookDot = Vector3.Dot(camFwd, toCover);

            if (cameraTransform.TryGetComponent<Camera>(out Camera cam))
            {
                Vector3 vp = cam.WorldToViewportPoint(center);
                bool inViewport = vp.z > 0.05f && vp.x >= 0.05f && vp.x <= 0.95f && vp.y >= -0.04f && vp.y <= 0.95f;
                if (!inViewport) return false;

                if (planarDist <= interactionRadius)
                {
                    return lookDot >= 0.65f;
                }
                return lookDot >= 0.88f && camFwd.y <= -0.35f && vp.x >= 0.15f && vp.x <= 0.85f && vp.y >= 0.04f && vp.y <= 0.88f;
            }

            if (planarDist <= interactionRadius)
            {
                return lookDot >= 0.72f;
            }
            return lookDot >= 0.88f && camFwd.y <= -0.35f;
        }

        public bool IsPlayerNearUndergroundLadder(Vector3 playerPos)
        {
            if (playerPos.y >= -1.2f) return false;
            Vector2 d = new Vector2(playerPos.x - undergroundLandingPosition.x, playerPos.z - undergroundLandingPosition.z);
            float undergroundRadius = Mathf.Max(interactionRadius + 0.35f, 2.20f);
            return d.magnitude <= undergroundRadius && Mathf.Abs(playerPos.y - undergroundLandingPosition.y) <= 2.4f;
        }

        public string GetPromptTextForDirection(bool goingDown, bool isSpanish)
        {
            if (isTransitioning) return "";
            if (goingDown)
            {
                return isSpanish
                    ? $"[E] Abrir y bajar por {labelEs}"
                    : $"[E] Open & descend {labelEn}";
            }
            return isSpanish
                ? $"[E] Subir a la calle ({labelEs})"
                : $"[E] Climb to street ({labelEn})";
        }

        public string GetPromptText(Vector3 playerPos, bool isSpanish)
        {
            if (isTransitioning) return "";
            if (IsPlayerNearSurface(playerPos))
            {
                return GetPromptTextForDirection(true, isSpanish);
            }
            if (IsPlayerNearUndergroundLadder(playerPos))
            {
                return GetPromptTextForDirection(false, isSpanish);
            }
            return "";
        }

        public void TriggerClimb(FirstPersonPlayer player, bool goingDown)
        {
            if (isTransitioning || player == null) return;
            StartCoroutine(ClimbRoutine(player, goingDown));
        }

        /// <summary>
        /// Allows an autonomous NPC (e.g., El Señor de Los Suelos) to smoothly slide the
        /// cast-iron manhole cover open (1) or shut (0) without interrupting a player climb.
        /// </summary>
        public void SetNpcLidOpenAmount(float open01)
        {
            if (isTransitioning || lidPivot == null) return;
            if (!hasSavedLidPos)
            {
                lidClosedLocalPos = lidPivot.localPosition;
                hasSavedLidPos = true;
            }
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(open01));
            Vector3 openPos = lidClosedLocalPos + new Vector3(0.55f, 0.03f, 0.15f);
            lidPivot.localPosition = Vector3.Lerp(lidClosedLocalPos, openPos, k);
        }

        /// <summary>
        /// Plays the spatial cast-iron lid scrape sound for NPC manhole opening/closing.
        /// Only audible when the listener is physically near this manhole (and not inside the tunnel).
        /// </summary>
        public void PlayNpcLidScrape(float volumeScale = 0.55f)
        {
            if (isTransitioning || ironScrapeClip == null || audioSource == null) return;
            if (SewerTunnelDoorController.IsPlayerInTunnel) return;

            Camera cam = Camera.main;
            if (cam != null)
            {
                float dist = Vector3.Distance(cam.transform.position, transform.position);
                if (dist > audioSource.maxDistance) return;
            }
            audioSource.PlayOneShot(ironScrapeClip, Mathf.Clamp01(volumeScale));
        }

        private IEnumerator ClimbRoutine(FirstPersonPlayer player, bool goingDown)
        {
            isTransitioning = true;

            if (ironScrapeClip != null && audioSource != null)
            {
                audioSource.PlayOneShot(ironScrapeClip, 0.6f);
            }

            // Slide heavy cast-iron lid open smoothly (identical on every manhole — zero hint!)
            if (lidPivot != null && hasSavedLidPos)
            {
                Vector3 openPos = lidClosedLocalPos + new Vector3(0.55f, 0.03f, 0.15f);
                float t = 0f;
                while (t < 0.32f)
                {
                    t += Time.deltaTime;
                    float k = Mathf.SmoothStep(0f, 1f, t / 0.32f);
                    lidPivot.localPosition = Vector3.Lerp(lidClosedLocalPos, openPos, k);
                    yield return null;
                }
            }

            // Phase 2 Silent Easter Egg: Descending Manhole #1 triggers an unexpected dimensional
            // ceiling drop into a random disorienting spot inside BackroomsLevel1Scene!
            if (goingDown && triggerBackroomsNoClipTwist)
            {
                var backroomsCtrl = FindFirstObjectByType<SecretBackroomsTransitionController>();
                if (backroomsCtrl != null)
                {
                    if (lidPivot != null && hasSavedLidPos)
                    {
                        lidPivot.localPosition = lidClosedLocalPos;
                    }
                    backroomsCtrl.TriggerManholeNoClipDropToBackrooms(player.transform);
                    isTransitioning = false;
                    yield break;
                }
            }

            // Brief fade via UndergroundSewerAtmosphereController
            var atmos = UndergroundSewerAtmosphereController.ActiveInstance;
            if (atmos != null) yield return atmos.FadeScreen(0f, 1f, 0.24f);

            // Teleport player cleanly to destination landing with CharacterController disabled
            CharacterController cc = player.GetComponent<CharacterController>();
            Vector3 targetPos = goingDown ? undergroundLandingPosition : surfaceExitPosition;
            float targetYaw = goingDown ? undergroundLandingYaw : surfaceExitYaw;

            if (cc != null) cc.enabled = false;
            player.transform.position = targetPos;
            player.transform.rotation = Quaternion.Euler(0f, targetYaw, 0f);
            Physics.SyncTransforms();
            if (cc != null) cc.enabled = true;

            if (goingDown && Application.isPlaying)
            {
                PlayerProgressionService.Shared.RecordUndergroundEntered();
            }
            else if (!goingDown && Application.isPlaying &&
                     string.Equals(manholeId, "manhole_elpaso_e6th_ave", System.StringComparison.OrdinalIgnoreCase))
            {
                PlayerProgressionService.Shared.RecordElPasoE6thAveReached();
            }

            // Close lid back flush with street so traffic/pedestrians never see an open pit
            if (lidPivot != null && hasSavedLidPos)
            {
                lidPivot.localPosition = lidClosedLocalPos;
            }

            if (atmos != null)
            {
                atmos.SnapAtmosphereForCurrentPosition(targetPos);
                yield return atmos.FadeScreen(1f, 0f, 0.28f);
            }

            isTransitioning = false;
        }

        private static AudioClip CreateIronScrapeClip()
        {
            int sr = 22050;
            float dur = 0.42f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];
            System.Random rng = new System.Random(9011);
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI);
                float freq = Mathf.Lerp(145f, 92f, t / dur);
                phase += 2f * Mathf.PI * freq / sr;
                float metal = Mathf.Sin(phase) * 0.40f + Mathf.Sin(phase * 2.7f) * 0.22f;
                float grit = ((float)rng.NextDouble() * 2f - 1f) * 0.38f;
                data[i] = (metal + grit) * env * 0.65f;
            }
            AudioClip clip = AudioClip.Create("ManholeIronScrape", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
