using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MyVirtualCommunity.Client.Api;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Animates a commercial hinged entrance door driven by authoritative World Core
    /// business hours via GET /api/businesses/:id/status.
    ///
    /// - When the business is OPEN, swings smoothly to openLocalYaw (e.g., +88° inward).
    /// - When CLOSED, swings smoothly to closedLocalYaw (e.g., 0° flush across doorway)
    ///   blocking entry with its attached doorLeafCollider.
    /// - Player non-trap safety: if FirstPersonPlayer is physically inside the configured
    ///   interiorSafeBounds when closing time hits, holds the door open until the player exits.
    /// </summary>
    public class StorefrontDoorScheduleController : MonoBehaviour
    {
        [System.Serializable]
        public struct ManagedInteriorLight
        {
            public Light light;
            public float openIntensity;
            public float openRange;
        }

        [System.Serializable]
        public struct ManagedInteriorEmissive
        {
            public Renderer renderer;
            public Color openBaseColor;
            public Color openEmissionColor;
            public float closedBaseColorMultiplier;
            public float closedEmissionMultiplier;
            public bool fadeAlpha;
        }

        [System.Serializable]
        public struct ManagedInteriorSurface
        {
            public Renderer renderer;
            public Color openBaseColor;
        }

        [Header("Authoritative State Binding")]
        [Tooltip("Canonical backend BusinessId (e.g., 'cafe:mexico-magico') polled via GET /api/businesses/:id/status.")]
        public string linkedBusinessId = "cafe:mexico-magico";

        [Tooltip("Seconds between authoritative backend schedule status polls.")]
        public float businessStatusPollIntervalSeconds = 5.0f;

        [Header("Door Swing Geometry")]
        public float openLocalYaw = 88.0f;
        public float closedLocalYaw = 0.0f;
        public float swingSpeedDegreesPerSecond = 110.0f;
        public Collider doorLeafCollider;

        [Header("Player Exit Safety")]
        public bool protectPlayerInteriorExit = true;
        public Vector3 interiorSafeBoundsCenter = new Vector3(-18.88f, 1.50f, -14.85f);
        public Vector3 interiorSafeBoundsSize = new Vector3(13.56f, 3.00f, 2.70f);

        [Header("Interior Lighting Dimming")]
        public bool controlInteriorLighting = false;
        public Transform interiorLightingRoot;
        [Range(0.02f, 0.5f)] public float closedLightIntensityMultiplier = 0.12f;
        [Range(0.4f, 1.0f)] public float closedLightRangeMultiplier = 0.72f;
        [Range(0.01f, 0.4f)] public float closedFixtureEmissionMultiplier = 0.06f;
        [Range(0.15f, 0.7f)] public float closedFixtureBaseColorMultiplier = 0.30f;
        public Color closedInteriorSurfaceTint = new Color(0.42f, 0.44f, 0.50f, 1.0f);
        public float lightingFadeSpeed = 0.85f;
        [Header("Exterior Illuminated Signs Dimming")]
        public IlluminatedSignGlowController[] managedIlluminatedSigns;
        [Range(0.0f, 0.5f)] public float closedSignGlowMultiplier = 0.08f;
        [SerializeField] private List<ManagedInteriorLight> managedLights = new List<ManagedInteriorLight>();
        [SerializeField] private List<ManagedInteriorEmissive> managedEmissives = new List<ManagedInteriorEmissive>();
        [SerializeField] private List<ManagedInteriorSurface> managedSurfaces = new List<ManagedInteriorSurface>();
        [SerializeField] private float currentLightingOpenFactor = 1.0f;

        [Header("Runtime Inspection")]
        [SerializeField] private float currentLocalYaw = 88.0f;
        [SerializeField] private bool targetClosed = false;
        [SerializeField] private string latestBackendStatus = "unknown";
        [SerializeField] private bool heldOpenForPlayerExit = false;

        private ApiClient apiClient;
        private Coroutine pollCoroutine;
        private FirstPersonPlayer cachedPlayer;
        private bool hasAppliedInitialAuthoritativeState = false;
        private MaterialPropertyBlock emissivePropBlock;

        public bool IsClosed => targetClosed;
        public float CurrentLocalYaw => currentLocalYaw;
        public string LatestBackendStatus => latestBackendStatus;
        public bool HeldOpenForPlayerExit => heldOpenForPlayerExit;
        public float CurrentLightingOpenFactor => currentLightingOpenFactor;
        public int ManagedLightCount => managedLights != null ? managedLights.Count : 0;
        public int ManagedEmissiveCount => managedEmissives != null ? managedEmissives.Count : 0;
        public int ManagedSurfaceCount => managedSurfaces != null ? managedSurfaces.Count : 0;

        private void Awake()
        {
            ResolveDoorColliderIfMissing();
            currentLocalYaw = transform.localEulerAngles.y;
            if (currentLocalYaw > 180f) currentLocalYaw -= 360f;
            if (controlInteriorLighting && (managedLights == null || managedLights.Count == 0) && interiorLightingRoot != null)
            {
                BindInteriorLightingFromRoot(interiorLightingRoot);
            }
        }

        public void BindInteriorLightingFromRoot(Transform root, Renderer extraFloorRenderer = null, Renderer extraFloorRenderer2 = null)
        {
            if (root == null) return;
            controlInteriorLighting = true;
            interiorLightingRoot = root;

            if (managedLights == null) managedLights = new List<ManagedInteriorLight>();
            if (managedEmissives == null) managedEmissives = new List<ManagedInteriorEmissive>();
            if (managedSurfaces == null) managedSurfaces = new List<ManagedInteriorSurface>();
            managedLights.Clear();
            managedEmissives.Clear();
            managedSurfaces.Clear();

            Light[] foundLights = root.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < foundLights.Length; i++)
            {
                Light l = foundLights[i];
                if (l == null || l.type == LightType.Directional) continue;
                managedLights.Add(new ManagedInteriorLight
                {
                    light = l,
                    openIntensity = l.intensity,
                    openRange = l.range
                });
            }

            Renderer[] foundRenderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < foundRenderers.Length; i++)
            {
                Renderer r = foundRenderers[i];
                if (r == null) continue;
                Material mat = r.sharedMaterial;
                if (mat == null) continue;

                string matName = mat.name ?? string.Empty;

                // Emissive interior light fixtures, screens & backlit halos (sensor red LED & emergency signs explicitly excluded).
                bool isChihuasHalo =
                    matName.StartsWith("CH_BarEndLogoHalo", System.StringComparison.OrdinalIgnoreCase) ||
                    matName.StartsWith("CH_WestRestoBarHalo", System.StringComparison.OrdinalIgnoreCase) ||
                    matName.StartsWith("CH_VasOVienesHalo", System.StringComparison.OrdinalIgnoreCase);

                if ((mat.HasProperty("_EmissionColor") || isChihuasHalo) &&
                    !matName.StartsWith("MM_SensorRedLed", System.StringComparison.OrdinalIgnoreCase) &&
                    matName.IndexOf("CH_Exit", System.StringComparison.OrdinalIgnoreCase) < 0 &&
                    matName.IndexOf("CH_RutaEvac", System.StringComparison.OrdinalIgnoreCase) < 0)
                {
                    float closedBaseMult = -1f;
                    float closedEmMult = -1f;
                    bool fadeAlpha = false;
                    if (matName.StartsWith("MM_WarmBulb", System.StringComparison.OrdinalIgnoreCase) ||
                        matName.StartsWith("MM_CoolFluorescent", System.StringComparison.OrdinalIgnoreCase) ||
                        matName.StartsWith("CH_WarmBulb", System.StringComparison.OrdinalIgnoreCase) ||
                        matName.StartsWith("CH_CoolKitchenFluo", System.StringComparison.OrdinalIgnoreCase) ||
                        matName.StartsWith("CH_MagentaLed", System.StringComparison.OrdinalIgnoreCase) ||
                        matName.StartsWith("CH_BarRiserGlow", System.StringComparison.OrdinalIgnoreCase))
                    {
                        closedBaseMult = closedFixtureBaseColorMultiplier;
                        closedEmMult = closedFixtureEmissionMultiplier;
                    }
                    else if (matName.StartsWith("MM_LaptopScreen", System.StringComparison.OrdinalIgnoreCase) ||
                             matName.StartsWith("CH_TvSports_HD", System.StringComparison.OrdinalIgnoreCase) ||
                             matName.StartsWith("CH_TvMusic_HD", System.StringComparison.OrdinalIgnoreCase) ||
                             matName.StartsWith("CH_TvPromo_HD", System.StringComparison.OrdinalIgnoreCase) ||
                             matName.StartsWith("CH_PosScreen", System.StringComparison.OrdinalIgnoreCase) ||
                             matName.StartsWith("CH_ThermostatLcd", System.StringComparison.OrdinalIgnoreCase))
                    {
                        closedBaseMult = 0.22f;
                        closedEmMult = 0.05f;
                    }
                    else if (matName.StartsWith("CH_BanosSign", System.StringComparison.OrdinalIgnoreCase))
                    {
                        closedBaseMult = 0.28f;
                        closedEmMult = 0.06f;
                    }
                    else if (isChihuasHalo)
                    {
                        closedBaseMult = 0.08f;
                        closedEmMult = 0.04f;
                        fadeAlpha = true;
                    }

                    if (closedBaseMult >= 0f)
                    {
                        Color openBase = mat.HasProperty("_BaseColor")
                            ? mat.GetColor("_BaseColor")
                            : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white);
                        Color openEm = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;

                        managedEmissives.Add(new ManagedInteriorEmissive
                        {
                            renderer = r,
                            openBaseColor = openBase,
                            openEmissionColor = openEm,
                            closedBaseColorMultiplier = closedBaseMult,
                            closedEmissionMultiplier = closedEmMult,
                            fadeAlpha = fadeAlpha
                        });
                        continue;
                    }
                }

                // Opaque interior walls, ceiling, counters, furniture & props (skip StorefrontDoor, BaristaNpc, glass, decals, red LED).
                if (IsUnderExcludedInteriorBranch(r.transform, root)) continue;
                if (IsTransparentOrExcludedSurfaceMaterial(mat, matName)) continue;

                Color surfOpenBase = mat.HasProperty("_BaseColor")
                    ? mat.GetColor("_BaseColor")
                    : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white);
                managedSurfaces.Add(new ManagedInteriorSurface
                {
                    renderer = r,
                    openBaseColor = surfOpenBase
                });
            }

            if (extraFloorRenderer != null && extraFloorRenderer.sharedMaterial != null)
            {
                Material fm = extraFloorRenderer.sharedMaterial;
                Color fOpenBase = fm.HasProperty("_BaseColor")
                    ? fm.GetColor("_BaseColor")
                    : (fm.HasProperty("_Color") ? fm.GetColor("_Color") : Color.white);
                managedSurfaces.Add(new ManagedInteriorSurface
                {
                    renderer = extraFloorRenderer,
                    openBaseColor = fOpenBase
                });
            }

            if (extraFloorRenderer2 != null && extraFloorRenderer2.sharedMaterial != null)
            {
                Material fm2 = extraFloorRenderer2.sharedMaterial;
                Color fOpenBase2 = fm2.HasProperty("_BaseColor")
                    ? fm2.GetColor("_BaseColor")
                    : (fm2.HasProperty("_Color") ? fm2.GetColor("_Color") : Color.white);
                managedSurfaces.Add(new ManagedInteriorSurface
                {
                    renderer = extraFloorRenderer2,
                    openBaseColor = fOpenBase2
                });
            }

            currentLightingOpenFactor = 1.0f;
        }

        private static bool IsUnderExcludedInteriorBranch(Transform t, Transform root)
        {
            Transform cur = t;
            while (cur != null && cur != root)
            {
                if (string.Equals(cur.name, "StorefrontDoor", System.StringComparison.Ordinal) ||
                    string.Equals(cur.name, "BaristaNpc", System.StringComparison.Ordinal) ||
                    string.Equals(cur.name, "Chihuas_EstebanDoorman", System.StringComparison.Ordinal) ||
                    string.Equals(cur.name, "CH_Esteban_Stool", System.StringComparison.Ordinal))
                {
                    return true;
                }
                cur = cur.parent;
            }
            return false;
        }

        private static bool IsTransparentOrExcludedSurfaceMaterial(Material mat, string matName)
        {
            if (mat.HasProperty("_Surface") && mat.GetFloat("_Surface") > 0.5f) return true;
            if (mat.renderQueue >= 2900) return true;
            if (matName.IndexOf("Glass", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (matName.IndexOf("Decal", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (matName.IndexOf("Cutout", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (matName.IndexOf("Halo", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (matName.IndexOf("QR", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (matName.IndexOf("CH_Exit", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (matName.IndexOf("CH_RutaEvac", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (matName.StartsWith("MM_SensorRedLed", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (matName.StartsWith("MM_WarmBulb", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (matName.StartsWith("MM_CoolFluorescent", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (matName.StartsWith("MM_LaptopScreen", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (matName.StartsWith("CH_WarmBulb", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (matName.StartsWith("CH_CoolKitchenFluo", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (matName.StartsWith("CH_MagentaLed", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (matName.StartsWith("CH_BarRiserGlow", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (matName.StartsWith("CH_TvSports_HD", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (matName.StartsWith("CH_TvMusic_HD", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (matName.StartsWith("CH_TvPromo_HD", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (matName.StartsWith("CH_PosScreen", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (matName.StartsWith("CH_ThermostatLcd", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (matName.StartsWith("CH_BanosSign", System.StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private void ApplyInteriorLightingFactor(float openFactor)
        {
            openFactor = Mathf.Clamp01(openFactor);
            currentLightingOpenFactor = openFactor;
            if (!controlInteriorLighting) return;

            if (managedLights != null)
            {
                float intMult = Mathf.Lerp(closedLightIntensityMultiplier, 1f, openFactor);
                float rngMult = Mathf.Lerp(closedLightRangeMultiplier, 1f, openFactor);
                for (int i = 0; i < managedLights.Count; i++)
                {
                    ManagedInteriorLight entry = managedLights[i];
                    if (entry.light == null) continue;
                    entry.light.intensity = entry.openIntensity * intMult;
                    entry.light.range = entry.openRange * rngMult;
                }
            }

            if (managedEmissives != null)
            {
                for (int i = 0; i < managedEmissives.Count; i++)
                {
                    ManagedInteriorEmissive entry = managedEmissives[i];
                    if (entry.renderer == null) continue;

                    if (openFactor >= 0.999f)
                    {
                        entry.renderer.SetPropertyBlock(null);
                    }
                    else
                    {
                        if (emissivePropBlock == null) emissivePropBlock = new MaterialPropertyBlock();
                        emissivePropBlock.Clear();
                        float baseMult = Mathf.Lerp(entry.closedBaseColorMultiplier, 1f, openFactor);
                        float emMult = Mathf.Lerp(entry.closedEmissionMultiplier, 1f, openFactor);
                        Color dimBase = new Color(
                            entry.openBaseColor.r * baseMult,
                            entry.openBaseColor.g * baseMult,
                            entry.openBaseColor.b * baseMult,
                            entry.fadeAlpha ? entry.openBaseColor.a * baseMult : entry.openBaseColor.a);
                        Color dimEm = entry.openEmissionColor * emMult;
                        emissivePropBlock.SetColor("_BaseColor", dimBase);
                        emissivePropBlock.SetColor("_Color", dimBase);
                        emissivePropBlock.SetColor("_EmissionColor", dimEm);
                        entry.renderer.SetPropertyBlock(emissivePropBlock);
                    }
                }
            }

            if (managedSurfaces != null)
            {
                float tr = Mathf.Lerp(closedInteriorSurfaceTint.r, 1f, openFactor);
                float tg = Mathf.Lerp(closedInteriorSurfaceTint.g, 1f, openFactor);
                float tb = Mathf.Lerp(closedInteriorSurfaceTint.b, 1f, openFactor);
                for (int i = 0; i < managedSurfaces.Count; i++)
                {
                    ManagedInteriorSurface entry = managedSurfaces[i];
                    if (entry.renderer == null) continue;

                    if (openFactor >= 0.999f)
                    {
                        entry.renderer.SetPropertyBlock(null);
                    }
                    else
                    {
                        if (emissivePropBlock == null) emissivePropBlock = new MaterialPropertyBlock();
                        emissivePropBlock.Clear();
                        Color dimSurf = new Color(
                            entry.openBaseColor.r * tr,
                            entry.openBaseColor.g * tg,
                            entry.openBaseColor.b * tb,
                            entry.openBaseColor.a);
                        emissivePropBlock.SetColor("_BaseColor", dimSurf);
                        emissivePropBlock.SetColor("_Color", dimSurf);
                        entry.renderer.SetPropertyBlock(emissivePropBlock);
                    }
                }
            }

            if (managedIlluminatedSigns != null)
            {
                float signMult = Mathf.Lerp(closedSignGlowMultiplier, 1.0f, openFactor);
                for (int i = 0; i < managedIlluminatedSigns.Length; i++)
                {
                    if (managedIlluminatedSigns[i] != null)
                    {
                        managedIlluminatedSigns[i].SetBusinessOpenMultiplier(signMult);
                    }
                }
            }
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

        private void ResolveDoorColliderIfMissing()
        {
            if (doorLeafCollider != null) return;
            Transform glass = transform.Find("MM_DoorLeaf_Glass");
            if (glass == null) glass = transform.Find("EsqChihuas_DoorLeaf_N_Glass");
            if (glass != null)
            {
                doorLeafCollider = glass.GetComponent<Collider>();
            }
            if (doorLeafCollider == null)
            {
                doorLeafCollider = GetComponentInChildren<Collider>();
            }
        }

        private IEnumerator PollBusinessStatusLoop()
        {
            // Yield a single frame so ApiClient finishes Awake() / BaseUrl setup,
            // then query immediately so the door snaps to its authoritative state on startup.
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
                                ApplyAuthoritativeBusinessStatus(resp.status);
                            }
                            done = true;
                        },
                        onError: err =>
                        {
                            Debug.LogWarning($"[StorefrontDoorSchedule] Failed to poll status for '{linkedBusinessId}': {err}");
                            done = true;
                        });

                    float waited = 0f;
                    while (!done && waited < 8f)
                    {
                        waited += Time.deltaTime;
                        yield return null;
                    }
                }

                yield return new WaitForSeconds(Mathf.Max(3f, businessStatusPollIntervalSeconds));
            }
        }

        public void ApplyAuthoritativeBusinessStatus(BusinessOperationalStatusDto status)
        {
            if (status == null) return;
            latestBackendStatus = !string.IsNullOrEmpty(status.status) ? status.status : (status.isOpen ? "OPEN" : "CLOSED");
            targetClosed = !status.isOpen;

            if (Application.isPlaying && !hasAppliedInitialAuthoritativeState)
            {
                hasAppliedInitialAuthoritativeState = true;
                bool playerInside = IsPlayerInsideInterior(null);
                bool immediateClosed = targetClosed && !playerInside;
                SetClosedImmediate(immediateClosed);
                if (targetClosed && playerInside)
                {
                    ApplyInteriorLightingFactor(0f);
                }
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            StepDoor(Time.deltaTime, null);
        }

        public void StepDoorForVerification(float dt, Transform playerTransformOverride = null)
        {
            StepDoor(dt, playerTransformOverride);
        }

        private void StepDoor(float dt, Transform playerTransformOverride)
        {
            if (dt < 0f) dt = 0f;
            ResolveDoorColliderIfMissing();

            bool playerInside = IsPlayerInsideInterior(playerTransformOverride);
            heldOpenForPlayerExit = playerInside && targetClosed;

            float goalYaw = (targetClosed && !playerInside) ? closedLocalYaw : openLocalYaw;
            if (!Mathf.Approximately(currentLocalYaw, goalYaw))
            {
                currentLocalYaw = Mathf.MoveTowards(currentLocalYaw, goalYaw, swingSpeedDegreesPerSecond * dt);
                transform.localRotation = Quaternion.Euler(0f, currentLocalYaw, 0f);
                Physics.SyncTransforms();
            }

            if (doorLeafCollider != null)
            {
                doorLeafCollider.enabled = !playerInside;
            }

            float goalOpenFactor = targetClosed ? 0f : 1f;
            if (controlInteriorLighting && !Mathf.Approximately(currentLightingOpenFactor, goalOpenFactor))
            {
                float nextFactor = Mathf.MoveTowards(currentLightingOpenFactor, goalOpenFactor, lightingFadeSpeed * dt);
                ApplyInteriorLightingFactor(nextFactor);
            }
        }

        public void SetClosedImmediate(bool closed)
        {
            ResolveDoorColliderIfMissing();
            targetClosed = closed;
            heldOpenForPlayerExit = false;
            currentLocalYaw = closed ? closedLocalYaw : openLocalYaw;
            transform.localRotation = Quaternion.Euler(0f, currentLocalYaw, 0f);
            if (doorLeafCollider != null)
            {
                doorLeafCollider.enabled = true;
            }
            ApplyInteriorLightingFactor(closed ? 0f : 1f);
            Physics.SyncTransforms();
        }

        private bool IsPlayerInsideInterior(Transform playerTransformOverride)
        {
            if (!protectPlayerInteriorExit) return false;

            Transform playerT = playerTransformOverride;
            if (playerT == null)
            {
                if (cachedPlayer == null)
                {
                    cachedPlayer = FindAnyObjectByType<FirstPersonPlayer>();
                }
                if (cachedPlayer != null)
                {
                    playerT = cachedPlayer.transform;
                }
            }
            if (playerT == null) return false;

            Bounds safeBounds = new Bounds(interiorSafeBoundsCenter, interiorSafeBoundsSize);
            return safeBounds.Contains(playerT.position);
        }
    }
}
