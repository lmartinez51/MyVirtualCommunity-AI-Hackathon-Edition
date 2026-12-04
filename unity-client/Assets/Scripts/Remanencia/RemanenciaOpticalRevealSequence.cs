using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum RemanenciaOpticalSequencePhase
    {
        Idle = 0,
        PhoneRingingDelay = 1,
        RevealActive = 2,
        Completed = 3
    }

    /// <summary>
    /// Isolated proximity-driven sequence controller for the 07.39 Laptop Workstation Prototype.
    /// Triggers at most once per scene visit by default:
    /// 1. Player enters proximityRadius around workstation.
    /// 2. Auxiliary desk telephone plays brief ring cue.
    /// 3. After revealStartDelaySeconds, laptop emits temporal reveal for revealDurationSeconds (30s).
    /// 4. Laptop returns to ordinary inactive appearance.
    /// Zero HUD instructions, zero progression/save mutation, zero exit authorization.
    /// </summary>
    public sealed class RemanenciaOpticalRevealSequence : MonoBehaviour
    {
        [Header("Prototype References")]
        [SerializeField] private RemanenciaTemporalOpticalReveal opticalReveal;
        [SerializeField] private RemanenciaAuxDeskPhone auxDeskPhone;
        [SerializeField] private Transform proximityAnchor;

        [Header("Timing & Proximity")]
        [SerializeField] private float proximityRadius = 2.6f;
        [SerializeField] private float revealStartDelaySeconds = 2.0f;
        [SerializeField] private float revealDurationSeconds = 30.0f;
        [SerializeField] private KeyCode devCancelKey = KeyCode.F9;

        private RemanenciaOpticalSequencePhase phase = RemanenciaOpticalSequencePhase.Idle;
        private float phaseTimer;
        private bool hasTriggeredThisVisit;
        private Transform cachedPlayerTransform;

        public RemanenciaTemporalOpticalReveal OpticalReveal { get => opticalReveal; set => opticalReveal = value; }
        public RemanenciaAuxDeskPhone AuxDeskPhone { get => auxDeskPhone; set => auxDeskPhone = value; }
        public Transform ProximityAnchor { get => proximityAnchor; set => proximityAnchor = value; }
        public float ProximityRadius { get => proximityRadius; set => proximityRadius = value; }
        public float RevealStartDelaySeconds { get => revealStartDelaySeconds; set => revealStartDelaySeconds = value; }
        public float RevealDurationSeconds { get => revealDurationSeconds; set => revealDurationSeconds = value; }
        public RemanenciaOpticalSequencePhase Phase => phase;
        public bool HasTriggeredThisVisit => hasTriggeredThisVisit;

        public void ResetSequenceForTesting()
        {
            CancelSequence();
            hasTriggeredThisVisit = false;
            phase = RemanenciaOpticalSequencePhase.Idle;
            phaseTimer = 0f;
            if (auxDeskPhone != null) auxDeskPhone.ResetCueCountForTesting();
        }

        public void CancelSequence()
        {
            if (auxDeskPhone != null) auxDeskPhone.StopRing();
            if (opticalReveal != null) opticalReveal.EndReveal();
            if (phase == RemanenciaOpticalSequencePhase.PhoneRingingDelay || phase == RemanenciaOpticalSequencePhase.RevealActive)
            {
                phase = RemanenciaOpticalSequencePhase.Completed;
            }
            phaseTimer = 0f;
        }

        public bool TryTriggerSequence()
        {
            if (hasTriggeredThisVisit || phase != RemanenciaOpticalSequencePhase.Idle)
            {
                return false;
            }

            hasTriggeredThisVisit = true;
            phase = RemanenciaOpticalSequencePhase.PhoneRingingDelay;
            phaseTimer = Mathf.Max(0f, revealStartDelaySeconds);

            if (auxDeskPhone != null)
            {
                auxDeskPhone.TriggerRingCue();
            }
            return true;
        }

        public void StepSequence(float deltaTime, bool playerInRange)
        {
            if (phase == RemanenciaOpticalSequencePhase.Idle)
            {
                if (playerInRange)
                {
                    TryTriggerSequence();
                }
                return;
            }

            if (phase == RemanenciaOpticalSequencePhase.PhoneRingingDelay)
            {
                phaseTimer -= deltaTime;
                if (phaseTimer <= 0f)
                {
                    phase = RemanenciaOpticalSequencePhase.RevealActive;
                    phaseTimer = Mathf.Max(0.1f, revealDurationSeconds);
                    if (opticalReveal != null)
                    {
                        opticalReveal.BeginReveal();
                    }
                }
                return;
            }

            if (phase == RemanenciaOpticalSequencePhase.RevealActive)
            {
                phaseTimer -= deltaTime;
                if (phaseTimer <= 0f)
                {
                    if (opticalReveal != null) opticalReveal.EndReveal();
                    phase = RemanenciaOpticalSequencePhase.Completed;
                    phaseTimer = 0f;
                }
            }
        }

        private void Update()
        {
            if (devCancelKey != KeyCode.None && Input.GetKeyDown(devCancelKey))
            {
                CancelSequence();
                return;
            }

            bool inRange = IsPlayerWithinProximity();
            StepSequence(Time.unscaledDeltaTime, inRange);
        }

        private void OnDisable()
        {
            CancelSequence();
        }

        private void OnDestroy()
        {
            CancelSequence();
        }

        private bool IsPlayerWithinProximity()
        {
            if (cachedPlayerTransform == null)
            {
                GameObject playerGo = GameObject.FindWithTag("Player");
                if (playerGo != null) cachedPlayerTransform = playerGo.transform;
                else if (Camera.main != null) cachedPlayerTransform = Camera.main.transform;
            }

            if (cachedPlayerTransform == null) return false;
            Transform anchor = proximityAnchor != null ? proximityAnchor : transform;
            Vector3 diff = cachedPlayerTransform.position - anchor.position;
            diff.y = 0f;
            return diff.sqrMagnitude <= proximityRadius * proximityRadius;
        }
    }
}
