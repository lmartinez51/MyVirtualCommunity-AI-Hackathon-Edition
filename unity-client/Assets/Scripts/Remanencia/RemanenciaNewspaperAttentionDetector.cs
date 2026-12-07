using System;
using MyVirtualCommunity.Client.Progression;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Unobtrusive visual-attention detector for El Umbral Fronterizo (07.41).
    /// Silently registers local narrative flag <see cref="ProgressionIds.FlagRemanenciaNewspaperAttended"/>
    /// once the player views the newspaper within distance, field-of-view cone, front-face alignment,
    /// and unobstructed line of sight for <see cref="requiredDwellSeconds"/>.
    /// Shows zero prompts, progress indicators, or confirmation UI and never calls RecordEvidenceInspected().
    /// </summary>
    public sealed class RemanenciaNewspaperAttentionDetector : MonoBehaviour
    {
        [Header("Target & Attention Thresholds")]
        [SerializeField] private Transform attentionTarget;
        [SerializeField] private float requiredDwellSeconds = 1.35f;
        [SerializeField] private float maxAttentionDistance = 3.25f;
        [SerializeField] private float maxViewAngleDegrees = 22.0f;
        [SerializeField] private float minFrontFaceAlignment = 0.10f;
        [SerializeField] private LayerMask obstructionMask = ~0;
        [SerializeField] private bool autoSaveOnAttention = true;

        private Camera cachedMainCamera;

        public Transform AttentionTarget
        {
            get => attentionTarget;
            set => attentionTarget = value;
        }

        public float RequiredDwellSeconds
        {
            get => requiredDwellSeconds;
            set => requiredDwellSeconds = value;
        }

        public float MaxAttentionDistance
        {
            get => maxAttentionDistance;
            set => maxAttentionDistance = value;
        }

        public float MaxViewAngleDegrees
        {
            get => maxViewAngleDegrees;
            set => maxViewAngleDegrees = value;
        }

        public float MinFrontFaceAlignment
        {
            get => minFrontFaceAlignment;
            set => minFrontFaceAlignment = value;
        }

        public LayerMask ObstructionMask
        {
            get => obstructionMask;
            set => obstructionMask = value;
        }

        public bool AutoSaveOnAttention
        {
            get => autoSaveOnAttention;
            set => autoSaveOnAttention = value;
        }

        public bool IsPlayerCurrentlyAttending { get; private set; }
        public float CurrentDwellSeconds { get; private set; }
        public int AttentionRecordCountThisSession { get; private set; }

        public event Action OnNewspaperAttended;

        public Vector3 GetTargetWorldPosition()
        {
            return attentionTarget != null
                ? attentionTarget.position
                : transform.position + Vector3.up * 1.02f;
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (cachedMainCamera == null || !cachedMainCamera.isActiveAndEnabled)
            {
                cachedMainCamera = Camera.main;
            }
            if (cachedMainCamera == null) return;

            EvaluateAttentionRay(
                cachedMainCamera.transform.position,
                cachedMainCamera.transform.forward,
                Time.deltaTime);
        }

        /// <summary>
        /// Evaluates whether the provided view ray constitutes valid, unobstructed attention
        /// toward the newspaper surface. Accumulates dwell while valid and resets when broken.
        /// Returns true on the single call that records the local attention flag for the first time.
        /// </summary>
        public bool EvaluateAttentionRay(
            Vector3 cameraOrigin,
            Vector3 cameraForward,
            float deltaTime,
            PlayerProgressionService progression = null)
        {
            bool valid = IsAttentionRayValid(cameraOrigin, cameraForward);
            IsPlayerCurrentlyAttending = valid;

            if (!valid)
            {
                CurrentDwellSeconds = 0f;
                return false;
            }

            CurrentDwellSeconds += Mathf.Max(0f, deltaTime);
            float threshold = Mathf.Max(0.05f, requiredDwellSeconds);
            if (CurrentDwellSeconds < threshold)
            {
                return false;
            }

            PlayerProgressionService svc = progression ?? PlayerProgressionService.Shared;
            if (svc != null && svc.RecordRemanenciaNewspaperAttended(autoSaveOnAttention))
            {
                AttentionRecordCountThisSession++;
                OnNewspaperAttended?.Invoke();
                return true;
            }

            return false;
        }

        private bool IsAttentionRayValid(Vector3 cameraOrigin, Vector3 cameraForward)
        {
            if (cameraForward.sqrMagnitude <= 1e-6f) return false;

            Vector3 targetPos = GetTargetWorldPosition();
            Vector3 toTarget = targetPos - cameraOrigin;
            float dist = toTarget.magnitude;
            if (dist <= 0.01f || dist > Mathf.Max(0.1f, maxAttentionDistance)) return false;

            Vector3 dirToTarget = toTarget / dist;
            float angleDeg = Vector3.Angle(cameraForward.normalized, dirToTarget);
            if (angleDeg > Mathf.Clamp(maxViewAngleDegrees, 1f, 89f)) return false;

            Vector3 frontNormal = attentionTarget != null ? attentionTarget.forward : transform.forward;
            Vector3 dirToCamera = -dirToTarget;
            if (Vector3.Dot(frontNormal.normalized, dirToCamera) < minFrontFaceAlignment) return false;

            float rayDist = Mathf.Max(0.01f, dist - 0.02f);
            if (Physics.Raycast(cameraOrigin, dirToTarget, out RaycastHit hit, rayDist, obstructionMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null &&
                    hit.collider.transform != transform &&
                    !hit.collider.transform.IsChildOf(transform))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
