using System;
using UnityEngine;
using MyVirtualCommunity.Character;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Shared robust grounding resolver for all human NPC locomotion controllers.
    ///
    /// Eliminates silent truncation from fixed-size RaycastHit[16] buffers by using
    /// Physics.RaycastAll, validates walkable surface normals (hit.normal.y >= 0.65),
    /// and excludes characters, triggers, overhead structures, and vertical fixtures.
    /// </summary>
    public static class NpcGroundingUtility
    {
        public const float DefaultRayOriginHeightAbove = 1.25f;
        public const float DefaultMaxStepUp = 0.75f;
        public const float DefaultMaxStepDown = 2.0f;
        public const float DefaultMinWalkableNormalY = 0.65f;

        public struct GroundingResult
        {
            public bool foundSurface;
            public float surfaceY;
            public Vector3 surfaceNormal;
            public string colliderName;
            public float rawHitDistance;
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

        /// <summary>
        /// Resolves detailed walkable ground surface data beneath <paramref name="candidatePos"/>.
        /// Never silently drops hits due to fixed buffer saturation.
        /// </summary>
        public static GroundingResult ResolveGroundedSurface(
            Vector3 candidatePos,
            float maxStepUp = DefaultMaxStepUp,
            float maxStepDown = DefaultMaxStepDown,
            float minWalkableNormalY = DefaultMinWalkableNormalY)
        {
            float originAbove = Mathf.Max(DefaultRayOriginHeightAbove, maxStepUp + 0.50f);
            float rayDistance = originAbove + Mathf.Max(0.5f, maxStepDown);
            Vector3 origin = new Vector3(candidatePos.x, candidatePos.y + originAbove, candidatePos.z);

            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, rayDistance, ~0, QueryTriggerInteraction.Ignore);

            GroundingResult best = new GroundingResult
            {
                foundSurface = false,
                surfaceY = candidatePos.y,
                surfaceNormal = Vector3.up,
                colliderName = "",
                rawHitDistance = float.MaxValue
            };

            float bestY = float.MinValue;
            float minAllowedY = candidatePos.y - Mathf.Max(0.1f, maxStepDown);
            float maxAllowedY = candidatePos.y + Mathf.Max(0.1f, maxStepUp);

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];
                Collider col = hit.collider;
                if (col == null || col.isTrigger) continue;
                if (IsCharacterOrPlayerCollider(col)) continue;
                if (IsExcludedStructureCollider(col)) continue;
                if (hit.normal.y < minWalkableNormalY) continue;

                float hitY = hit.point.y;
                if (hitY < minAllowedY || hitY > maxAllowedY) continue;

                if (!best.foundSurface || hitY > bestY)
                {
                    bestY = hitY;
                    best.foundSurface = true;
                    best.surfaceY = hitY;
                    best.surfaceNormal = hit.normal;
                    best.colliderName = col.gameObject.name;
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
    }
}
