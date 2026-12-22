using System;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Dedicated, reusable skeletal-remnant acquisition, mouth-socket carrying, and release
    /// controller exclusive to the Female Remanencia variant.
    /// Does not embed evasive refuge AI or autonomous remnant searching.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RemanenciaCreatureLocomotionMotor))]
    [RequireComponent(typeof(RemanenciaCreatureAnimationDriver))]
    public sealed class RemanenciaFemaleRemnantCarryBehavior : MonoBehaviour
    {
        public const string MouthSocketName = "Remanencia_MouthCarrySocket";

        [Header("Socket & Range")]
        [SerializeField] private Transform mouthCarrySocket;
        [SerializeField, Min(0.3f)] private float pickupRange = 1.45f;

        [Header("Animation Contact Timing")]
        [SerializeField, Range(0.1f, 0.9f)] private float pickupContactNormalizedTime = 0.48f;
        [SerializeField, Range(0.1f, 0.9f)] private float dropContactNormalizedTime = 0.50f;
        [SerializeField, Min(0.25f)] private float actionSpeedMultiplier = 1.0f;

        [Header("Calibrated Proximal Tibia Grip Pose (Socket Space)")]
        [SerializeField] private Vector3 calibratedLocalPosition = new Vector3(-0.025f, -0.044f, 0.036f);
        [SerializeField] private Vector3 calibratedLocalEulerAngles = new Vector3(46f, 68f, 14f);

        private enum CarryTransactionPhase
        {
            None = 0,
            PickupBeforeContact = 1,
            PickupAfterContact = 2,
            DropBeforeContact = 3,
            DropAfterContact = 4,
        }

        private RemanenciaCreatureLocomotionMotor _motor;
        private RemanenciaCreatureAnimationDriver _driver;
        private RemanenciaFemaleEvasiveBehavior _evasiveBehavior;

        private bool _initialized;
        private bool _isCarrying;
        private bool _isPickingUp;
        private bool _isDropping;
        private CarryTransactionPhase _transactionPhase = CarryTransactionPhase.None;
        private GameObject _pendingRemnant;
        private GameObject _carriedRemnant;

        // Cached remnant state for safe restore on drop / reset / cancellation
        private Transform _originalParent;
        private Collider[] _remnantColliders;
        private bool[] _savedColliderStates;
        private Rigidbody _remnantRigidbody;
        private bool _savedRbKinematic;
        private bool _savedRbUseGravity;
        private bool _savedRbDetectCollisions;
        private CollisionDetectionMode _savedRbCollisionMode;
        private RigidbodyConstraints _savedRbConstraints;

        public bool IsInitialized => _initialized;
        public bool IsCarrying => _isCarrying;
        public bool IsPickingUp => _isPickingUp;
        public bool IsDropping => _isDropping;
        public GameObject CarriedRemnant => _carriedRemnant;
        public float PickupRange => pickupRange;
        public Vector3 CalibratedLocalPosition => calibratedLocalPosition;
        public Vector3 CalibratedLocalEulerAngles => calibratedLocalEulerAngles;
        public int PickupAttachCount { get; private set; }
        public int DropDetachCount { get; private set; }

        public Transform MouthCarrySocket
        {
            get
            {
                ResolveSocketIfNeeded();
                return mouthCarrySocket;
            }
        }

        private void Awake()
        {
            _motor = GetComponent<RemanenciaCreatureLocomotionMotor>();
            _driver = GetComponent<RemanenciaCreatureAnimationDriver>();
            _evasiveBehavior = GetComponent<RemanenciaFemaleEvasiveBehavior>();
            ResolveSocketIfNeeded();
        }

        private void Update()
        {
            if (!_initialized) return;
            ReconcileDestroyedRemnantIfNeeded();
        }

        private void OnDisable()
        {
            // Never leave an object permanently parented or disabled if disabled mid-action
            if (_isCarrying || _isPickingUp || _isDropping || _transactionPhase != CarryTransactionPhase.None)
            {
                ResetCarryState();
            }
            else
            {
                UnsubscribeDriverEvents();
            }
        }

        public bool Initialize(Transform socketOverride = null)
        {
            if (_motor == null) _motor = GetComponent<RemanenciaCreatureLocomotionMotor>();
            if (_driver == null) _driver = GetComponent<RemanenciaCreatureAnimationDriver>();
            if (_evasiveBehavior == null) _evasiveBehavior = GetComponent<RemanenciaFemaleEvasiveBehavior>();
            if (socketOverride != null) mouthCarrySocket = socketOverride;
            ResolveSocketIfNeeded();

            if (mouthCarrySocket == null)
            {
                Debug.LogWarning($"[{nameof(RemanenciaFemaleRemnantCarryBehavior)}] Cannot initialize without '{MouthSocketName}'.", this);
                _initialized = false;
                return false;
            }

            _initialized = true;
            _motor.IsCarryGaitEnforced = false;
            return true;
        }

        public void ConfigureCalibratedPose(Vector3 localPos, Vector3 localEuler)
        {
            calibratedLocalPosition = localPos;
            calibratedLocalEulerAngles = localEuler;
        }

        public bool TryBeginPickup(GameObject remnant)
        {
            return TryBeginPickup(remnant, out _);
        }

        public bool TryBeginPickup(GameObject remnant, out string rejectReason)
        {
            ReconcileDestroyedRemnantIfNeeded();

            if (!_initialized)
            {
                rejectReason = "Carry behavior is not initialized.";
                return false;
            }
            if (remnant == null)
            {
                rejectReason = "No skeletal remnant target provided.";
                return false;
            }
            if (_isCarrying)
            {
                rejectReason = "Female is already carrying a remnant.";
                return false;
            }
            if (_isPickingUp || _isDropping)
            {
                rejectReason = "Another pickup or drop action is currently in progress.";
                return false;
            }
            if (MouthCarrySocket == null)
            {
                rejectReason = $"Missing '{MouthSocketName}' transform.";
                return false;
            }

            Vector3 deltaXZ = new Vector3(
                remnant.transform.position.x - transform.position.x,
                0f,
                remnant.transform.position.z - transform.position.z);
            float distXZ = deltaXZ.magnitude;
            if (distXZ > pickupRange)
            {
                rejectReason = $"Remnant out of pickup range ({distXZ:F2}m > {pickupRange:F2}m).";
                return false;
            }

            if (_driver == null || !_driver.HasValidAnimator)
            {
                rejectReason = "Female AnimatorDriver is missing a valid Animator.";
                return false;
            }
            if (_evasiveBehavior != null && !_evasiveBehavior.CanStartCarryTransaction)
            {
                rejectReason = "Cannot start pickup while Female is actively traversing an evasive or patrol route.";
                return false;
            }
            if (_motor != null && _motor.IsMoving)
            {
                rejectReason = "Cannot start pickup while locomotion motor is moving.";
                return false;
            }

            _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
            if (deltaXZ.sqrMagnitude > 1e-4f)
            {
                // Orient snout (-transform.forward) smoothly toward remnant
                transform.rotation = Quaternion.LookRotation(-deltaXZ.normalized, Vector3.up);
            }

            _pendingRemnant = remnant;
            _isPickingUp = true;
            _transactionPhase = CarryTransactionPhase.PickupBeforeContact;

            SubscribeDriverEvents();

            if (!_driver.PlayPickupRemnant(actionSpeedMultiplier, HandlePickupContact, pickupContactNormalizedTime))
            {
                UnsubscribeDriverEvents();
                _pendingRemnant = null;
                _isPickingUp = false;
                _transactionPhase = CarryTransactionPhase.None;
                rejectReason = "Failed to play RC_Pickup_Remnant animation.";
                return false;
            }

            rejectReason = string.Empty;
            return true;
        }

        public bool ReleaseRemnant()
        {
            return ReleaseRemnant(out _);
        }

        public bool ReleaseRemnant(out string rejectReason)
        {
            ReconcileDestroyedRemnantIfNeeded();

            if (!_initialized)
            {
                rejectReason = "Carry behavior is not initialized.";
                return false;
            }
            if (!_isCarrying || _carriedRemnant == null)
            {
                rejectReason = "Female is not carrying any remnant.";
                return false;
            }
            if (_isPickingUp || _isDropping)
            {
                rejectReason = "A pickup or drop action is already in progress.";
                return false;
            }
            if (_driver == null || !_driver.HasValidAnimator)
            {
                rejectReason = "Female AnimatorDriver is missing a valid Animator.";
                return false;
            }
            if (_evasiveBehavior != null && !_evasiveBehavior.CanStartCarryTransaction)
            {
                rejectReason = "Cannot start release while Female is actively traversing an evasive or patrol route.";
                return false;
            }
            if (_motor != null && _motor.IsMoving)
            {
                rejectReason = "Cannot start release while locomotion motor is moving.";
                return false;
            }

            _motor.Stop(RemanenciaCreatureLocomotionState.IdleAlert);
            _isDropping = true;
            _transactionPhase = CarryTransactionPhase.DropBeforeContact;

            SubscribeDriverEvents();

            if (!_driver.PlayDropRemnant(actionSpeedMultiplier, HandleDropContact, dropContactNormalizedTime))
            {
                UnsubscribeDriverEvents();
                _isDropping = false;
                _transactionPhase = CarryTransactionPhase.None;
                rejectReason = "Failed to play RC_Drop_Remnant animation.";
                return false;
            }

            rejectReason = string.Empty;
            return true;
        }

        public bool CancelActiveTransaction()
        {
            if (!_isPickingUp && !_isDropping && _transactionPhase == CarryTransactionPhase.None) return false;
            if (_driver != null &&
                (_driver.ActiveOneShot == RemanenciaCreatureOneShotAction.PickupRemnant ||
                 _driver.ActiveOneShot == RemanenciaCreatureOneShotAction.DropRemnant))
            {
                _driver.CancelOneShotAndReturn(commitPartialTurnYaw: false);
                return true;
            }
            UnsubscribeDriverEvents();
            ReconcileEndedTransaction(contactCommitted: false);
            return true;
        }

        public void ResetCarryState()
        {
            // Unsubscribe BEFORE CancelOneShotAndReturn to avoid reentrant event handling during reset
            UnsubscribeDriverEvents();

            if (_driver != null &&
                (_driver.ActiveOneShot == RemanenciaCreatureOneShotAction.PickupRemnant ||
                 _driver.ActiveOneShot == RemanenciaCreatureOneShotAction.DropRemnant))
            {
                _driver.CancelOneShotAndReturn(commitPartialTurnYaw: false);
            }

            if (_carriedRemnant != null)
            {
                DetachRemnantSafely();
            }
            else
            {
                ClearCachedRemnantRefs();
            }

            _pendingRemnant = null;
            _carriedRemnant = null;
            _isCarrying = false;
            _isPickingUp = false;
            _isDropping = false;
            _transactionPhase = CarryTransactionPhase.None;
            PickupAttachCount = 0;
            DropDetachCount = 0;

            if (_motor != null)
            {
                _motor.IsCarryGaitEnforced = false;
                _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
            }
        }

        private void HandlePickupContact()
        {
            if (_transactionPhase != CarryTransactionPhase.PickupBeforeContact || !_isPickingUp || MouthCarrySocket == null)
            {
                return;
            }

            if (_pendingRemnant == null)
            {
                RecoverFromDestroyedRemnant();
                return;
            }

            GameObject target = _pendingRemnant;
            _pendingRemnant = null;
            _carriedRemnant = target;
            _originalParent = target.transform.parent;

            // Cache & disable colliders and make Rigidbody kinematic while held in mouth
            _remnantColliders = target.GetComponentsInChildren<Collider>(true);
            _savedColliderStates = new bool[_remnantColliders.Length];
            for (int i = 0; i < _remnantColliders.Length; i++)
            {
                if (_remnantColliders[i] == null) continue;
                _savedColliderStates[i] = _remnantColliders[i].enabled;
                _remnantColliders[i].enabled = false;
            }

            _remnantRigidbody = target.GetComponent<Rigidbody>();
            if (_remnantRigidbody != null)
            {
                _savedRbKinematic = _remnantRigidbody.isKinematic;
                _savedRbUseGravity = _remnantRigidbody.useGravity;
                _savedRbDetectCollisions = _remnantRigidbody.detectCollisions;
                _savedRbCollisionMode = _remnantRigidbody.collisionDetectionMode;
                _savedRbConstraints = _remnantRigidbody.constraints;
                if (!_remnantRigidbody.isKinematic)
                {
                    _remnantRigidbody.linearVelocity = Vector3.zero;
                    _remnantRigidbody.angularVelocity = Vector3.zero;
                }
                _remnantRigidbody.isKinematic = true;
                _remnantRigidbody.useGravity = false;
                _remnantRigidbody.detectCollisions = false;
            }

            target.transform.SetParent(MouthCarrySocket, worldPositionStays: false);
            target.transform.localPosition = calibratedLocalPosition;
            target.transform.localRotation = Quaternion.Euler(calibratedLocalEulerAngles);

            var clue = target.GetComponent<RemanenciaPrimaryClueInteractable>();
            if (clue != null)
            {
                clue.SetTemporarilyUnavailableWhileCarried(true);
            }

            _isCarrying = true;
            _transactionPhase = CarryTransactionPhase.PickupAfterContact;
            _motor.IsCarryGaitEnforced = true;
            PickupAttachCount++;
        }

        private void HandleDropContact()
        {
            if (_transactionPhase != CarryTransactionPhase.DropBeforeContact || !_isDropping)
            {
                return;
            }

            if (_carriedRemnant == null)
            {
                RecoverFromDestroyedRemnant();
                return;
            }

            DetachRemnantSafely();
            _carriedRemnant = null;
            _isCarrying = false;
            _transactionPhase = CarryTransactionPhase.DropAfterContact;
            _motor.IsCarryGaitEnforced = false;
            DropDetachCount++;
        }

        private void DetachRemnantSafely()
        {
            if (_carriedRemnant == null)
            {
                ClearCachedRemnantRefs();
                return;
            }

            Transform remnantTr = _carriedRemnant.transform;
            var clue = _carriedRemnant.GetComponent<RemanenciaPrimaryClueInteractable>();
            if (clue != null)
            {
                clue.SetTemporarilyUnavailableWhileCarried(false);
            }
            remnantTr.SetParent(_originalParent, worldPositionStays: true);

            if (_remnantColliders != null && _savedColliderStates != null)
            {
                int count = Mathf.Min(_remnantColliders.Length, _savedColliderStates.Length);
                for (int i = 0; i < count; i++)
                {
                    if (_remnantColliders[i] != null)
                    {
                        _remnantColliders[i].enabled = _savedColliderStates[i];
                    }
                }
            }

            if (_remnantRigidbody != null)
            {
                _remnantRigidbody.detectCollisions = _savedRbDetectCollisions;
                _remnantRigidbody.collisionDetectionMode = _savedRbCollisionMode;
                _remnantRigidbody.constraints = _savedRbConstraints;
                _remnantRigidbody.isKinematic = _savedRbKinematic;
                _remnantRigidbody.useGravity = _savedRbUseGravity;
                if (!_remnantRigidbody.isKinematic)
                {
                    _remnantRigidbody.linearVelocity = Vector3.zero;
                    _remnantRigidbody.angularVelocity = Vector3.zero;
                }
            }
            else
            {
                // 07.53C.5: Narrative remains (e.g. Hotel_Evidence_RiemannRemains) have a trigger collider
                // and no Rigidbody, so they will not fall under gravity after detachment. Ground deterministically.
                if (!TryGroundReleasedRemnant(_carriedRemnant, transform, 2.2f, out string groundDiag))
                {
                    Debug.LogWarning($"[{nameof(RemanenciaFemaleRemnantCarryBehavior)}] Failed to ground released remnant '{_carriedRemnant.name}': {groundDiag}", this);
                }
            }

            ClearCachedRemnantRefs();
        }

        /// <summary>
        /// Deterministically grounds a released remnant that has no Rigidbody onto the closest valid
        /// upward-facing floor surface beneath it, ignoring triggers and the carrier hierarchy.
        /// </summary>
        public static bool TryGroundReleasedRemnant(
            GameObject target,
            Transform ignoreRoot,
            float maxDownDistance,
            out string diagnostic)
        {
            diagnostic = string.Empty;
            if (target == null)
            {
                diagnostic = "Target remnant is null.";
                return false;
            }

            Transform tr = target.transform;
            float yaw = tr.eulerAngles.y;
            Vector3 origin = tr.position + Vector3.up * 0.35f;
            RaycastHit[] hits = Physics.RaycastAll(
                origin,
                Vector3.down,
                Mathf.Max(0.5f, maxDownDistance + 0.35f),
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            float bestFloorY = float.NegativeInfinity;
            bool foundFloor = false;
            float maxValidFloorY = tr.position.y + 0.15f;

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (ignoreRoot != null && hit.collider.transform.IsChildOf(ignoreRoot)) continue;
                if (hit.collider.transform.IsChildOf(tr)) continue;
                if (hit.normal.y < 0.75f) continue;
                if (hit.point.y > maxValidFloorY) continue;

                if (!foundFloor || hit.point.y > bestFloorY)
                {
                    bestFloorY = hit.point.y;
                    foundFloor = true;
                }
            }

            if (!foundFloor)
            {
                diagnostic = $"No upward-facing floor collider found within {maxDownDistance:F2} m below {tr.position}.";
                return false;
            }

            // Restore stable horizontal orientation preserving yaw before measuring mesh bottom.
            tr.rotation = Quaternion.Euler(0f, yaw, 0f);
            float bottomOffset = 0f;
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers != null && renderers.Length > 0)
            {
                Bounds combined = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    if (renderers[i] != null) combined.Encapsulate(renderers[i].bounds);
                }
                bottomOffset = tr.position.y - combined.min.y;
            }

            const float safeFloorClearance = 0.004f;
            tr.position = new Vector3(tr.position.x, bestFloorY + bottomOffset + safeFloorClearance, tr.position.z);
            Physics.SyncTransforms();
            return true;
        }

        private void ClearCachedRemnantRefs()
        {
            _remnantColliders = null;
            _savedColliderStates = null;
            _remnantRigidbody = null;
            _originalParent = null;
        }

        private void ReconcileDestroyedRemnantIfNeeded()
        {
            switch (_transactionPhase)
            {
                case CarryTransactionPhase.PickupBeforeContact:
                    if (_pendingRemnant == null)
                    {
                        RecoverFromDestroyedRemnant();
                    }
                    break;

                case CarryTransactionPhase.PickupAfterContact:
                    if (_carriedRemnant == null)
                    {
                        RecoverFromDestroyedRemnant();
                    }
                    break;

                case CarryTransactionPhase.DropBeforeContact:
                    if (_carriedRemnant == null)
                    {
                        RecoverFromDestroyedRemnant();
                    }
                    break;

                case CarryTransactionPhase.DropAfterContact:
                    // Object was intentionally detached; destroying it later must NOT be treated as failure
                    break;

                case CarryTransactionPhase.None:
                    if (_isCarrying && _carriedRemnant == null)
                    {
                        RecoverFromDestroyedRemnant();
                    }
                    break;
            }
        }

        private void RecoverFromDestroyedRemnant()
        {
            UnsubscribeDriverEvents();

            if (_driver != null &&
                (_driver.ActiveOneShot == RemanenciaCreatureOneShotAction.PickupRemnant ||
                 _driver.ActiveOneShot == RemanenciaCreatureOneShotAction.DropRemnant))
            {
                _driver.CancelOneShotAndReturn(commitPartialTurnYaw: false);
            }

            ClearCachedRemnantRefs();
            _pendingRemnant = null;
            _carriedRemnant = null;
            _isCarrying = false;
            _isPickingUp = false;
            _isDropping = false;
            _transactionPhase = CarryTransactionPhase.None;

            if (_motor != null)
            {
                _motor.IsCarryGaitEnforced = false;
                _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
            }
        }

        private void HandleOneShotFinished(RemanenciaCreatureOneShotAction action)
        {
            if (action != RemanenciaCreatureOneShotAction.PickupRemnant &&
                action != RemanenciaCreatureOneShotAction.DropRemnant)
            {
                return;
            }

            UnsubscribeDriverEvents();
            bool contactCommitted = _transactionPhase == CarryTransactionPhase.PickupAfterContact ||
                                    _transactionPhase == CarryTransactionPhase.DropAfterContact;
            ReconcileEndedTransaction(contactCommitted);
        }

        private void HandleOneShotCancelled(RemanenciaCreatureOneShotAction action, bool contactCommitted)
        {
            if (action != RemanenciaCreatureOneShotAction.PickupRemnant &&
                action != RemanenciaCreatureOneShotAction.DropRemnant)
            {
                return;
            }

            UnsubscribeDriverEvents();
            ReconcileEndedTransaction(contactCommitted);
        }

        private void ReconcileEndedTransaction(bool contactCommitted)
        {
            if (_transactionPhase == CarryTransactionPhase.PickupBeforeContact)
            {
                _isPickingUp = false;
                _pendingRemnant = null;
                _isCarrying = false;
                _carriedRemnant = null;
                _transactionPhase = CarryTransactionPhase.None;
                if (_motor != null) _motor.IsCarryGaitEnforced = false;
            }
            else if (_transactionPhase == CarryTransactionPhase.PickupAfterContact)
            {
                _isPickingUp = false;
                _pendingRemnant = null;
                _transactionPhase = CarryTransactionPhase.None;
                if (_carriedRemnant == null)
                {
                    ClearCachedRemnantRefs();
                    _isCarrying = false;
                    if (_motor != null)
                    {
                        _motor.IsCarryGaitEnforced = false;
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                    }
                }
            }
            else if (_transactionPhase == CarryTransactionPhase.DropBeforeContact)
            {
                _isDropping = false;
                _transactionPhase = CarryTransactionPhase.None;
                if (_carriedRemnant == null)
                {
                    ClearCachedRemnantRefs();
                    _isCarrying = false;
                    if (_motor != null)
                    {
                        _motor.IsCarryGaitEnforced = false;
                        _motor.Stop(RemanenciaCreatureLocomotionState.IdleRest);
                    }
                }
                else
                {
                    // Drop interrupted/timed out before contact -> retain attached remnant cleanly
                    _isCarrying = true;
                    if (_motor != null) _motor.IsCarryGaitEnforced = true;
                }
            }
            else if (_transactionPhase == CarryTransactionPhase.DropAfterContact ||
                     (!contactCommitted && _isDropping && !_isCarrying))
            {
                _isDropping = false;
                _transactionPhase = CarryTransactionPhase.None;
            }
            else
            {
                _isPickingUp = false;
                _isDropping = false;
                _pendingRemnant = null;
                _transactionPhase = CarryTransactionPhase.None;
            }

            // Pickup completion and pre-contact drop cancellation can both leave a remnant
            // attached after the one-shot returns to its snapshot locomotion state (IdleAlert).
            // Reassert the carry-safe stationary pose after transaction reconciliation so the
            // attached fragment never remains in the lateral head-scanning IdleAlert animation.
            if (_isCarrying && _motor != null && _motor.IsCarryGaitEnforced)
            {
                _driver?.SetCarrySafeIdlePose();
            }
        }

        private void SubscribeDriverEvents()
        {
            if (_driver == null) return;
            _driver.OnOneShotCompleted -= HandleOneShotFinished;
            _driver.OnOneShotCompleted += HandleOneShotFinished;
            _driver.OnOneShotCancelled -= HandleOneShotCancelled;
            _driver.OnOneShotCancelled += HandleOneShotCancelled;
        }

        private void UnsubscribeDriverEvents()
        {
            if (_driver == null) return;
            _driver.OnOneShotCompleted -= HandleOneShotFinished;
            _driver.OnOneShotCancelled -= HandleOneShotCancelled;
        }

        private void ResolveSocketIfNeeded()
        {
            if (mouthCarrySocket == null)
            {
                mouthCarrySocket = FindChildRecursive(transform, MouthSocketName);
            }
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null || string.IsNullOrEmpty(targetName)) return null;
            if (string.Equals(root.name, targetName, StringComparison.Ordinal)) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindChildRecursive(root.GetChild(i), targetName);
                if (hit != null) return hit;
            }
            return null;
        }
    }
}
