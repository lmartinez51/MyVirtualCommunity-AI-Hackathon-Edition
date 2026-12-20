using UnityEngine;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Reusable perception component shared by both Remanencia creature variants without embedding
    /// behavioral decisions. Evaluates visual radius, horizontal FOV around snout (-transform.forward),
    /// raycast line-of-sight with obstacle occlusion, close-range proximity, and read-only flashlight /
    /// external illumination state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RemanenciaCreaturePerceptionSensor : MonoBehaviour
    {
        [Header("Visual & Proximity Tuning")]
        [SerializeField, Min(0.5f)] private float visualDetectionRadius = 11.0f;
        [SerializeField, Range(10f, 360f)] private float horizontalFovDegrees = 110.0f;
        [SerializeField, Min(0.2f)] private float closeProximityRadius = 2.6f;

        [Header("Sampling & Occlusion")]
        [SerializeField, Min(0f)] private float perceptionUpdateInterval = 0.08f;
        [SerializeField] private LayerMask occlusionMask = Physics.DefaultRaycastLayers;
        [SerializeField] private string headBoneName = "Head";
        [SerializeField, Min(0.1f)] private float targetLookupRetryInterval = 1.0f;

        [Header("Flashlight Integration (Read-Only)")]
        [SerializeField, Min(1f)] private float flashlightDetectionRange = 16.0f;
        [SerializeField, Range(5f, 90f)] private float flashlightHalfAngleDegrees = 26.0f;

        private readonly RaycastHit[] _raycastBuffer = new RaycastHit[16];

        private Transform _headBone;
        private bool _headSearched;
        private Transform _observerTarget;
        private Transform _observerRoot;
        private bool _hasExplicitObserver;
        private float _nextTargetLookupTime = -10f;
        private float _nextEvaluateTime = -10f;

        private Light _flashlightOverride;
        private bool _hasExternalIlluminationSignal;
        private bool _externalIlluminated;
        private Vector3 _externalIlluminationSource;

        private bool _canSeePlayer;
        private bool _isPlayerNear;
        private bool _isIlluminated;
        private Vector3 _lastKnownPlayerPosition;
        private bool _hasLastKnownPlayerPosition;
        private float _lastSeenTime = float.NegativeInfinity;
        private float _distanceToPlayer = float.PositiveInfinity;

        // Track simulated/test clock accumulation so EvaluateNow() and tests remain deterministic
        private float _internalClock;

        public float VisualDetectionRadius
        {
            get => visualDetectionRadius;
            set => visualDetectionRadius = Mathf.Max(0.5f, value);
        }

        public float HorizontalFovDegrees
        {
            get => horizontalFovDegrees;
            set => horizontalFovDegrees = Mathf.Clamp(value, 10f, 360f);
        }

        public float CloseProximityRadius
        {
            get => closeProximityRadius;
            set => closeProximityRadius = Mathf.Max(0.2f, value);
        }

        public float PerceptionUpdateInterval
        {
            get => perceptionUpdateInterval;
            set => perceptionUpdateInterval = Mathf.Max(0f, value);
        }

        public LayerMask OcclusionMask
        {
            get => occlusionMask;
            set => occlusionMask = value;
        }

        public bool CanSeePlayer => _canSeePlayer;
        public bool IsPlayerNear => _isPlayerNear;
        public bool IsIlluminated => _isIlluminated;
        public Vector3 LastKnownPlayerPosition => _lastKnownPlayerPosition;
        public bool HasLastKnownPlayerPosition => _hasLastKnownPlayerPosition;
        public float TimeSinceLastSeen => _hasLastKnownPlayerPosition
            ? Mathf.Max(0f, _internalClock - _lastSeenTime)
            : float.PositiveInfinity;
        public float DistanceToPlayer => _distanceToPlayer;
        public Transform ResolvedObserverTarget => _observerTarget;
        public Transform ResolvedObserverRoot => _observerRoot;

        public Vector3 EyeWorldPosition
        {
            get
            {
                ResolveHeadBoneIfNeeded();
                return _headBone != null
                    ? _headBone.position
                    : transform.position + Vector3.up * 0.28f - transform.forward * 0.28f;
            }
        }

        /// <summary>
        /// Exported creature meshes face -transform.forward (-Z) at rest.
        /// </summary>
        public Vector3 SnoutForwardXZ
        {
            get
            {
                Vector3 fwd = Vector3.ProjectOnPlane(-transform.forward, Vector3.up);
                return fwd.sqrMagnitude > 1e-5f ? fwd.normalized : Vector3.forward;
            }
        }

        private void Awake()
        {
            ResolveHeadBoneIfNeeded();
        }

        private void OnEnable()
        {
            ResolveHeadBoneIfNeeded();
            if (!_hasExplicitObserver)
            {
                TryResolveSceneObserver(force: true);
            }
        }

        private void Update()
        {
            TickPerception(Time.deltaTime);
        }

        /// <summary>
        /// Assigns an explicit target transform (such as a dummy player eye or camera) without scene searches.
        /// </summary>
        public void SetObserverTarget(Transform observerTarget, Transform observerRootOverride = null)
        {
            _hasExplicitObserver = true;
            _observerTarget = observerTarget;
            _observerRoot = observerRootOverride != null
                ? observerRootOverride
                : (observerTarget != null ? observerTarget.root : null);
        }

        /// <summary>
        /// Clears any explicit target override so the sensor resolves the scene's FirstPersonPlayer again.
        /// </summary>
        public void ClearObserverTarget()
        {
            _hasExplicitObserver = false;
            _observerTarget = null;
            _observerRoot = null;
        }

        /// <summary>
        /// Connects a specific Spot Light (such as the BehaviorLab dummy flashlight) for beam-cone + occlusion checks.
        /// </summary>
        public void SetFlashlightOverride(Light spotLight)
        {
            _flashlightOverride = spotLight;
        }

        /// <summary>
        /// Explicit illumination notification API for harnesses, lights, or deterministic tests.
        /// </summary>
        public void NotifyIlluminated(bool illuminated, Vector3 sourcePosition)
        {
            _hasExternalIlluminationSignal = true;
            _externalIlluminated = illuminated;
            _externalIlluminationSource = sourcePosition;
            if (illuminated)
            {
                _lastKnownPlayerPosition = sourcePosition;
                _hasLastKnownPlayerPosition = true;
                _lastSeenTime = _internalClock;
            }
            _isIlluminated = illuminated;
        }

        public void ClearExternalIllumination()
        {
            _hasExternalIlluminationSignal = false;
            _externalIlluminated = false;
        }

        public void ResetPerceptionMemory()
        {
            _canSeePlayer = false;
            _isPlayerNear = false;
            _isIlluminated = false;
            _hasLastKnownPlayerPosition = false;
            _lastKnownPlayerPosition = Vector3.zero;
            _lastSeenTime = float.NegativeInfinity;
            _distanceToPlayer = float.PositiveInfinity;
            _hasExternalIlluminationSignal = false;
            _externalIlluminated = false;
        }

        public void TickPerception(float deltaTime)
        {
            if (deltaTime > 0f)
            {
                _internalClock += deltaTime;
            }

            if (_internalClock >= _nextEvaluateTime)
            {
                EvaluateNow();
                _nextEvaluateTime = _internalClock + perceptionUpdateInterval;
            }
        }

        /// <summary>
        /// Performs an immediate perception evaluation against the current observer and illumination state.
        /// Safe if no player/observer exists.
        /// </summary>
        public void EvaluateNow()
        {
            if (_hasExplicitObserver && _observerTarget == null)
            {
                ClearMissingTargetOutputs();
                return;
            }

            if (!_hasExplicitObserver)
            {
                if (_observerTarget == null && _internalClock >= _nextTargetLookupTime)
                {
                    TryResolveSceneObserver(force: false);
                }
            }

            Transform target = _observerTarget;
            if (target == null)
            {
                ClearMissingTargetOutputs();
                return;
            }

            Vector3 eyePos = EyeWorldPosition;
            Vector3 targetPos = target.position;
            Vector3 toTarget = targetPos - eyePos;
            float distance3D = toTarget.magnitude;
            _distanceToPlayer = distance3D;

            // 1. Close-range proximity awareness (works even without LOS or outside FOV)
            _isPlayerNear = distance3D <= closeProximityRadius;

            // 2. Visual cone + raycast line of sight with occlusion
            bool hasLos = false;
            if (distance3D <= visualDetectionRadius)
            {
                Vector3 toTargetXZ = new Vector3(toTarget.x, 0f, toTarget.z);
                float halfFov = horizontalFovDegrees * 0.5f;
                bool insideFov = toTargetXZ.sqrMagnitude < 1e-5f ||
                                 Vector3.Angle(SnoutForwardXZ, toTargetXZ.normalized) <= halfFov;

                if (insideFov && HasUnoccludedLineOfSight(eyePos, targetPos))
                {
                    hasLos = true;
                }
            }
            _canSeePlayer = hasLos;

            // 3. Illumination awareness (external signal OR live flashlight beam + LOS)
            bool beamLit = EvaluateFlashlightIllumination(eyePos, target);
            _isIlluminated = _hasExternalIlluminationSignal
                ? (_externalIlluminated || beamLit)
                : beamLit;

            // 4. Last-known player memory
            if (_canSeePlayer || _isPlayerNear)
            {
                _lastKnownPlayerPosition = targetPos;
                _hasLastKnownPlayerPosition = true;
                if (_canSeePlayer)
                {
                    _lastSeenTime = _internalClock;
                }
                else if (_isPlayerNear && float.IsNegativeInfinity(_lastSeenTime))
                {
                    _lastSeenTime = _internalClock;
                }
            }
            else if (_isIlluminated)
            {
                _lastKnownPlayerPosition = _hasExternalIlluminationSignal && _externalIlluminated
                    ? _externalIlluminationSource
                    : targetPos;
                _hasLastKnownPlayerPosition = true;
                _lastSeenTime = _internalClock;
            }
        }

        private void ClearMissingTargetOutputs()
        {
            _canSeePlayer = false;
            _isPlayerNear = false;
            _distanceToPlayer = float.PositiveInfinity;
            _isIlluminated = _hasExternalIlluminationSignal && _externalIlluminated;
        }

        private bool EvaluateFlashlightIllumination(Vector3 creatureEyePos, Transform target)
        {
            if (_flashlightOverride != null)
            {
                if (!_flashlightOverride.enabled || !_flashlightOverride.gameObject.activeInHierarchy)
                {
                    return false;
                }

                Transform lightTr = _flashlightOverride.transform;
                float range = Mathf.Min(flashlightDetectionRange, _flashlightOverride.range);
                float halfCone = _flashlightOverride.type == LightType.Spot
                    ? Mathf.Min(flashlightHalfAngleDegrees, _flashlightOverride.spotAngle * 0.5f)
                    : 180f;

                return IsPointInIlluminatedCone(lightTr.position, lightTr.forward, range, halfCone, creatureEyePos);
            }

            PlayerFlashlightController controller = PlayerFlashlightController.ActiveInstance;
            if (controller == null || !controller.IsFlashlightOn)
            {
                return false;
            }

            Transform origin = target;
            return IsPointInIlluminatedCone(
                origin.position,
                origin.forward,
                flashlightDetectionRange,
                flashlightHalfAngleDegrees,
                creatureEyePos);
        }

        private bool IsPointInIlluminatedCone(
            Vector3 sourcePos,
            Vector3 sourceForward,
            float maxRange,
            float halfAngleDeg,
            Vector3 creatureEyePos)
        {
            Vector3 toCreature = creatureEyePos - sourcePos;
            float dist = toCreature.magnitude;
            if (dist > maxRange || dist < 1e-4f) return false;

            float angle = Vector3.Angle(sourceForward, toCreature / dist);
            if (angle > halfAngleDeg) return false;

            return HasUnoccludedLineOfSight(sourcePos, creatureEyePos);
        }

        private bool HasUnoccludedLineOfSight(Vector3 fromPos, Vector3 toPos)
        {
            Vector3 delta = toPos - fromPos;
            float dist = delta.magnitude;
            if (dist <= 0.05f) return true;

            int hitCount = Physics.RaycastNonAlloc(
                fromPos,
                delta / dist,
                _raycastBuffer,
                dist,
                occlusionMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                Transform hitTr = _raycastBuffer[i].transform;
                if (hitTr == null) continue;
                if (hitTr.IsChildOf(transform)) continue;
                if (_observerRoot != null && hitTr.IsChildOf(_observerRoot)) continue;
                if (_observerTarget != null && hitTr.IsChildOf(_observerTarget)) continue;
                return false;
            }

            return true;
        }

        private void ResolveHeadBoneIfNeeded()
        {
            if (_headSearched) return;
            _headSearched = true;
            _headBone = FindChildRecursive(transform, headBoneName);
        }

        private void TryResolveSceneObserver(bool force)
        {
            if (!force && _internalClock < _nextTargetLookupTime) return;
            _nextTargetLookupTime = _internalClock + targetLookupRetryInterval;

            FirstPersonPlayer player = FindFirstObjectByType<FirstPersonPlayer>();
            if (player != null)
            {
                Camera cam = player.GetComponentInChildren<Camera>();
                _observerRoot = player.transform;
                _observerTarget = cam != null ? cam.transform : player.transform;
                return;
            }

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                _observerTarget = mainCam.transform;
                _observerRoot = mainCam.transform.root;
            }
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null || string.IsNullOrEmpty(targetName)) return null;
            if (string.Equals(root.name, targetName, System.StringComparison.Ordinal)) return root;

            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindChildRecursive(root.GetChild(i), targetName);
                if (hit != null) return hit;
            }
            return null;
        }
    }
}
