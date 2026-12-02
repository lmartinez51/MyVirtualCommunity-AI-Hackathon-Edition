using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    public enum ElevatorIndicatorMode
    {
        LiveFloorTracking = 0,
        OutOfServiceAlternating = 1
    }

    /// <summary>
    /// Lightweight runtime controller for Remanencia Hotel elevator LED indicator displays.
    ///   - LiveFloorTracking (Bay 1): tracks the actual Y elevation of the movable passenger cabin
    ///     and switches the emissive LED material to the nearest floor ("PB", "1", "2", "3", "4"),
    ///     scalable directly as future upper floors are added.
    ///   - OutOfServiceAlternating (Bay 2): alternates every few seconds between bilingual
    ///     "SIN SERVICIO" and "NO SERVICE" LED indicator materials.
    /// Zero per-frame allocations and zero extra Unity Lights.
    /// </summary>
    public sealed class RemanenciaElevatorIndicatorController : MonoBehaviour
    {
        public ElevatorIndicatorMode mode = ElevatorIndicatorMode.LiveFloorTracking;

        [Header("Target Display Renderer")]
        public Renderer targetRenderer;

        [Header("Bay 1 Live Floor Tracking (PB + up to 5 total floors)")]
        public Transform trackedCabinRoot;
        public string cabinRootSearchName = "Hotel_UpperPassengerElevatorCabin";
        public float[] floorElevationsY = { -50.000f, -46.440f, -42.880f, -39.320f, -35.760f };
        public Material[] floorMaterials;

        [Header("Bay 2 Alternating Out-of-Service LED")]
        public Material sinServicioMaterial;
        public Material noServiceMaterial;
        public float alternateIntervalSeconds = 3.0f;

        private int lastAppliedIndex = -1;
        private float nextCabinResolveTime = 0f;

        private void Awake()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<Renderer>();
            }
            ApplyImmediate();
        }

        private void OnEnable()
        {
            lastAppliedIndex = -1;
            ApplyImmediate();
        }

        private void Update()
        {
            if (targetRenderer == null) return;

            if (mode == ElevatorIndicatorMode.OutOfServiceAlternating)
            {
                float interval = Mathf.Max(0.5f, alternateIntervalSeconds);
                int idx = Mathf.FloorToInt(Time.time / interval) % 2;
                if (idx != lastAppliedIndex)
                {
                    Material chosen = (idx == 0) ? sinServicioMaterial : noServiceMaterial;
                    if (chosen != null)
                    {
                        targetRenderer.sharedMaterial = chosen;
                    }
                    lastAppliedIndex = idx;
                }
                return;
            }

            // LiveFloorTracking mode
            if (trackedCabinRoot == null && Time.unscaledTime >= nextCabinResolveTime)
            {
                nextCabinResolveTime = Time.unscaledTime + 1.0f;
                GameObject go = GameObject.Find(cabinRootSearchName);
                if (go != null) trackedCabinRoot = go.transform;
            }

            int floorIdx = ResolveCurrentFloorIndex();
            if (floorIdx != lastAppliedIndex && floorMaterials != null && floorIdx >= 0 && floorIdx < floorMaterials.Length)
            {
                Material mat = floorMaterials[floorIdx];
                if (mat != null)
                {
                    targetRenderer.sharedMaterial = mat;
                }
                lastAppliedIndex = floorIdx;
            }
        }

        public void ApplyImmediate()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
            if (targetRenderer == null) return;

            if (mode == ElevatorIndicatorMode.OutOfServiceAlternating)
            {
                Material chosen = sinServicioMaterial != null ? sinServicioMaterial : noServiceMaterial;
                if (chosen != null) targetRenderer.sharedMaterial = chosen;
                lastAppliedIndex = 0;
                return;
            }

            if (trackedCabinRoot == null && !string.IsNullOrEmpty(cabinRootSearchName))
            {
                GameObject go = GameObject.Find(cabinRootSearchName);
                if (go != null) trackedCabinRoot = go.transform;
            }

            int floorIdx = ResolveCurrentFloorIndex();
            if (floorMaterials != null && floorIdx >= 0 && floorIdx < floorMaterials.Length && floorMaterials[floorIdx] != null)
            {
                targetRenderer.sharedMaterial = floorMaterials[floorIdx];
                lastAppliedIndex = floorIdx;
            }
        }

        public int ResolveCurrentFloorIndex()
        {
            if (floorElevationsY == null || floorElevationsY.Length == 0) return 0;
            if (trackedCabinRoot == null) return 0;

            float cabinY = trackedCabinRoot.position.y;
            int bestIdx = 0;
            float bestDist = Mathf.Abs(cabinY - floorElevationsY[0]);
            for (int i = 1; i < floorElevationsY.Length; i++)
            {
                float d = Mathf.Abs(cabinY - floorElevationsY[i]);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }
    }
}
