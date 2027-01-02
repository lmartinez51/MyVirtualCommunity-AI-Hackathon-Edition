using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using MyVirtualCommunity.Character;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Shared zero-allocation grounding resolver for all human NPC locomotion controllers.
    ///
    /// Uses <see cref="Physics.RaycastNonAlloc"/> backed by a reusable, dynamically-growing
    /// buffer (default 32, doubling up to 512 when saturated) so normal queries produce
    /// 0 bytes of GC allocation after warmup while never silently truncating hits.
    /// If saturation persists even at <see cref="MaxBufferCapacity"/>, logs a diagnostic
    /// warning, increments <see cref="ExceptionalOverflowFallbackCount"/>, and falls back
    /// to <see cref="Physics.RaycastAll"/> for that exceptional call.
    /// </summary>
    public static class NpcGroundingUtility
    {
        public const int InitialBufferCapacity = 32;
        public const int MaxBufferCapacity = 512;
        public const float DefaultRayOriginHeightAbove = 1.25f;
        public const float DefaultMaxStepUp = 0.75f;
        public const float DefaultMaxStepDown = 2.0f;
        public const float DefaultMinWalkableNormalY = 0.65f;

        private static RaycastHit[] _hitBuffer = new RaycastHit[InitialBufferCapacity];
        private static readonly Dictionary<int, bool> _excludedColliderCache = new Dictionary<int, bool>(128);
        private static bool _sceneHookRegistered = false;

        public static int CurrentBufferCapacity => _hitBuffer.Length;
        public static int BufferExpansionCount { get; private set; }
        public static int ExceptionalOverflowFallbackCount { get; private set; }
        public static int LastQueryHitCount { get; private set; }

        public struct GroundingResult
        {
            public bool foundSurface;
            public float surfaceY;
            public Vector3 surfaceNormal;
            public Collider hitCollider;
            public float rawHitDistance;

            /// <summary>Diagnostic helper; avoids reading GameObject.name on the zero-alloc hot path.</summary>
            public string GetColliderName()
            {
                return hitCollider != null ? hitCollider.gameObject.name : string.Empty;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitStaticState()
        {
            EnsureSceneUnloadHook();
            _excludedColliderCache.Clear();
            BufferExpansionCount = 0;
            ExceptionalOverflowFallbackCount = 0;
            LastQueryHitCount = 0;
        }

        private static void EnsureSceneUnloadHook()
        {
            if (_sceneHookRegistered) return;
            _sceneHookRegistered = true;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private static void OnSceneUnloaded(Scene _)
        {
            _excludedColliderCache.Clear();
        }

        /// <summary>
        /// Resets buffer capacity, diagnostic counters, and exclusion cache.
        /// Intended for deterministic automated tests (e.g., forcing saturation from capacity 4).
        /// </summary>
        public static void ResetForTests(int initialCapacity = InitialBufferCapacity)
        {
            EnsureSceneUnloadHook();
            int clamped = Mathf.Clamp(initialCapacity, 1, MaxBufferCapacity);
            _hitBuffer = new RaycastHit[clamped];
            _excludedColliderCache.Clear();
            BufferExpansionCount = 0;
            ExceptionalOverflowFallbackCount = 0;
            LastQueryHitCount = 0;
        }

        /// <summary>Clears cached collider classification entries (call after dynamic collider churn if desired).</summary>
        public static void ClearExclusionCache()
        {
            _excludedColliderCache.Clear();
        }

        public static bool IsExcludedStructureCollider(Collider col)
        {
            if (col == null) return true;
            string n = col.gameObject.name;
            return n.IndexOf("Roof", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Canopy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Awning", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Gantry", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Arch_", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("ArchRib", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Truss", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Fideicomiso", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Sign", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("YellowRail", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Handrail", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("ToeRail", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Guardrail", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Bollard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("LampPost", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("LightPole", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsCharacterOrPlayerCollider(Collider col)
        {
            if (col == null) return true;
            if (col is CharacterController) return true;
            Transform t = col.transform;
            return t.GetComponentInParent<BobbleheadCharacter>() != null ||
                   t.GetComponentInParent<InteractionPoint>() != null ||
                   t.GetComponentInParent<FirstPersonPlayer>() != null;
        }

        private static bool IsColliderExcludedCached(Collider col)
        {
            if (col == null || col.isTrigger) return true;
            int id = col.GetInstanceID();
            if (_excludedColliderCache.TryGetValue(id, out bool cachedExcluded))
            {
                return cachedExcluded;
            }
            bool excluded = IsCharacterOrPlayerCollider(col) || IsExcludedStructureCollider(col);
            _excludedColliderCache[id] = excluded;
            return excluded;
        }

        /// <summary>
        /// Resolves detailed walkable ground surface data beneath <paramref name="candidatePos"/>.
        /// Produces zero GC allocations in the steady state after buffer/cache warmup and
        /// automatically grows the reusable buffer if saturation is detected.
        /// </summary>
        public static GroundingResult ResolveGroundedSurface(
            Vector3 candidatePos,
            float maxStepUp = DefaultMaxStepUp,
            float maxStepDown = DefaultMaxStepDown,
            float minWalkableNormalY = DefaultMinWalkableNormalY)
        {
            EnsureSceneUnloadHook();

            float originAbove = Mathf.Max(DefaultRayOriginHeightAbove, maxStepUp + 0.50f);
            float rayDistance = originAbove + Mathf.Max(0.5f, maxStepDown);
            Vector3 origin = new Vector3(candidatePos.x, candidatePos.y + originAbove, candidatePos.z);

            RaycastHit[] activeHits = _hitBuffer;
            int hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, activeHits, rayDistance, ~0, QueryTriggerInteraction.Ignore);

            while (hitCount == activeHits.Length && activeHits.Length < MaxBufferCapacity)
            {
                int newCap = Mathf.Min(MaxBufferCapacity, activeHits.Length * 2);
                _hitBuffer = new RaycastHit[newCap];
                activeHits = _hitBuffer;
                BufferExpansionCount++;
                hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, activeHits, rayDistance, ~0, QueryTriggerInteraction.Ignore);
            }

            if (hitCount == activeHits.Length && activeHits.Length >= MaxBufferCapacity)
            {
                ExceptionalOverflowFallbackCount++;
                Debug.LogWarning(
                    $"[NpcGroundingUtility] Raycast buffer saturated at MaxBufferCapacity ({MaxBufferCapacity}) near {candidatePos}. Falling back to RaycastAll to avoid silent hit truncation.");
                activeHits = Physics.RaycastAll(origin, Vector3.down, rayDistance, ~0, QueryTriggerInteraction.Ignore);
                hitCount = activeHits.Length;
            }

            LastQueryHitCount = hitCount;

            GroundingResult best = new GroundingResult
            {
                foundSurface = false,
                surfaceY = candidatePos.y,
                surfaceNormal = Vector3.up,
                hitCollider = null,
                rawHitDistance = float.MaxValue
            };

            float bestY = float.MinValue;
            float minAllowedY = candidatePos.y - Mathf.Max(0.1f, maxStepDown);
            float maxAllowedY = candidatePos.y + Mathf.Max(0.1f, maxStepUp);

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = activeHits[i];
                if (hit.normal.y < minWalkableNormalY) continue;

                float hitY = hit.point.y;
                if (hitY < minAllowedY || hitY > maxAllowedY) continue;

                Collider col = hit.collider;
                if (IsColliderExcludedCached(col)) continue;

                if (!best.foundSurface || hitY > bestY)
                {
                    bestY = hitY;
                    best.foundSurface = true;
                    best.surfaceY = hitY;
                    best.surfaceNormal = hit.normal;
                    best.hitCollider = col;
                    best.rawHitDistance = hit.distance;
                }
            }

            return best;
        }

        public static float ResolveGroundedSurfaceY(
            Vector3 candidatePos,
            float maxStepUp = DefaultMaxStepUp,
            float maxStepDown = DefaultMaxStepDown,
            float minWalkableNormalY = DefaultMinWalkableNormalY)
        {
            GroundingResult result = ResolveGroundedSurface(candidatePos, maxStepUp, maxStepDown, minWalkableNormalY);
            return result.foundSurface ? result.surfaceY : candidatePos.y;
        }

        /// <summary>
        /// Foot-footprint grounding helper for walking NPCs crossing sloped curb ramps
        /// and sidewalk seams. Samples center plus forward/back/lateral foot offsets and
        /// takes the highest nearby walkable surface (within 0.26m above center) so feet
        /// never clip through a ramp flank or curb edge. Zero GC allocations.
        /// </summary>
        public static float ResolveStepGroundedY(
            Vector3 pos,
            Vector3 moveDirXZ,
            float maxStepUp = DefaultMaxStepUp,
            float maxStepDown = DefaultMaxStepDown)
        {
            float yCenter = ResolveGroundedSurfaceY(pos, maxStepUp, maxStepDown);
            float maxY = yCenter;
            Vector3 flatDir = new Vector3(moveDirXZ.x, 0f, moveDirXZ.z);
            if (flatDir.sqrMagnitude > 0.0001f)
            {
                flatDir.Normalize();
                Vector3 perp = new Vector3(-flatDir.z, 0f, flatDir.x);

                float yFront = ResolveGroundedSurfaceY(pos + flatDir * 0.26f, maxStepUp, maxStepDown);
                if (yFront > maxY && (yFront - yCenter) <= 0.26f) maxY = yFront;

                float yBack = ResolveGroundedSurfaceY(pos - flatDir * 0.18f, maxStepUp, maxStepDown);
                if (yBack > maxY && (yBack - yCenter) <= 0.26f) maxY = yBack;

                float yLeft = ResolveGroundedSurfaceY(pos + perp * 0.16f, maxStepUp, maxStepDown);
                if (yLeft > maxY && (yLeft - yCenter) <= 0.26f) maxY = yLeft;

                float yRight = ResolveGroundedSurfaceY(pos - perp * 0.16f, maxStepUp, maxStepDown);
                if (yRight > maxY && (yRight - yCenter) <= 0.26f) maxY = yRight;
            }
            return maxY;
        }

        private static CharacterController s_cachedPlayerCC;

        public static CharacterController ResolveCachedPlayerCC()
        {
            if (s_cachedPlayerCC == null || !s_cachedPlayerCC.gameObject.activeInHierarchy)
            {
                FirstPersonPlayer player = UnityEngine.Object.FindFirstObjectByType<FirstPersonPlayer>();
                s_cachedPlayerCC = player != null ? player.GetComponent<CharacterController>() : null;
            }
            return s_cachedPlayerCC;
        }

        /// <summary>
        /// Disables physical capsule-vs-player collision pushing while keeping raycasts for [E] Talk intact.
        /// </summary>
        public static void EnsureIgnoredAgainstPlayer(Transform npcRoot)
        {
            if (npcRoot == null) return;
            CharacterController playerCC = ResolveCachedPlayerCC();
            if (playerCC == null) return;

            Collider[] colliders = npcRoot.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider col = colliders[i];
                if (col != null && col != playerCC)
                {
                    Physics.IgnoreCollision(playerCC, col, true);
                }
            }
        }
    }
}
