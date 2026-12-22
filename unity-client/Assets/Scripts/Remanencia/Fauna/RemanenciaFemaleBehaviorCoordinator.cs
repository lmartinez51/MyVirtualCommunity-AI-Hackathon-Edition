using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum RemanenciaFemaleLocomotionOwner
    {
        None = 0,
        NarrativeCarry = 1,
        Evasive = 2,
        GenericScavenging = 3,
    }

    /// <summary>
    /// Single authoritative high-level decision coordinator for the production Female Remanencia creature (07.53C.5).
    /// Eliminates split-brain Update() races between EvasiveBehavior, NarrativeCarryController, and
    /// ScavengingBehavior while keeping all three subordinate components standalone-compatible in BehaviorLab.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RemanenciaFemaleBehaviorCoordinator : MonoBehaviour
    {
        private RemanenciaFemaleEvasiveBehavior _evasive;
        private RemanenciaFemaleNarrativeCarryController _narrativeCarry;
        private RemanenciaFemaleScavengingBehavior _scavenging;
        private RemanenciaCreatureLocomotionMotor _motor;
        private RemanenciaCreaturePerceptionSensor _sensor;
        private bool _initialized;

        public RemanenciaFemaleLocomotionOwner CurrentOwner { get; private set; } = RemanenciaFemaleLocomotionOwner.None;
        public bool IsInitialized => _initialized;
        public bool IsNarrativeCustodyActive =>
            _narrativeCarry != null &&
            _narrativeCarry.IsInitialized &&
            _narrativeCarry.AutoAcquireEnabled &&
            !_narrativeCarry.IsEvidenceDiscoveredByPlayer &&
            !_narrativeCarry.HasAbandonedRemains &&
            _narrativeCarry.CurrentPhase != RemanenciaNarrativeCarryPhase.Abandoned;

        public int AuthoritativeRefugeIndex =>
            _narrativeCarry != null ? _narrativeCarry.ActiveRefugeIndex : 0;

        public RemanenciaFemaleRefugeStage AuthoritativeRefugeStage =>
            (RemanenciaFemaleRefugeStage)Mathf.Clamp(AuthoritativeRefugeIndex, 0, 3);

        public bool Initialize(
            RemanenciaFemaleEvasiveBehavior evasive,
            RemanenciaFemaleNarrativeCarryController narrativeCarry,
            RemanenciaFemaleScavengingBehavior scavenging,
            RemanenciaCreatureLocomotionMotor motor,
            RemanenciaCreaturePerceptionSensor sensor)
        {
            _evasive = evasive;
            _narrativeCarry = narrativeCarry;
            _scavenging = scavenging;
            _motor = motor;
            _sensor = sensor;

            if (_evasive != null) _evasive.SetCoordinatedMode(true);
            if (_narrativeCarry != null) _narrativeCarry.SetCoordinatedMode(true);
            if (_scavenging != null) _scavenging.SetCoordinatedMode(true);

            CurrentOwner = RemanenciaFemaleLocomotionOwner.None;
            _initialized = true;
            return true;
        }

        public bool AcquireLocomotion(RemanenciaFemaleLocomotionOwner owner)
        {
            if (owner == RemanenciaFemaleLocomotionOwner.None) return false;
            if (CurrentOwner == owner) return true;
            if (CurrentOwner == RemanenciaFemaleLocomotionOwner.None ||
                owner == RemanenciaFemaleLocomotionOwner.NarrativeCarry)
            {
                CurrentOwner = owner;
                return true;
            }
            return false;
        }

        public void ReleaseLocomotion(RemanenciaFemaleLocomotionOwner owner)
        {
            if (CurrentOwner == owner)
            {
                CurrentOwner = RemanenciaFemaleLocomotionOwner.None;
            }
        }

        public bool HasLocomotionAuthority(RemanenciaFemaleLocomotionOwner owner)
        {
            return CurrentOwner == owner;
        }

        private void OnDisable()
        {
            CurrentOwner = RemanenciaFemaleLocomotionOwner.None;
        }

        private void Update()
        {
            if (!_initialized) return;
            StepCoordinator(Time.deltaTime);
        }

        public void StepCoordinator(float dt)
        {
            if (!_initialized) return;

            if (IsNarrativeCustodyActive)
            {
                // Ensure generic scavenging never competes while narrative custody is active.
                if (CurrentOwner == RemanenciaFemaleLocomotionOwner.GenericScavenging)
                {
                    _scavenging?.AbortByThreat();
                    ReleaseLocomotion(RemanenciaFemaleLocomotionOwner.GenericScavenging);
                }

                AcquireLocomotion(RemanenciaFemaleLocomotionOwner.NarrativeCarry);
                _narrativeCarry.StepNarrative(dt);

                // Keep EvasiveBehavior's stage mirror aligned to the single authoritative refuge index.
                if (_evasive != null)
                {
                    _evasive.SyncRefugeStageFromCoordinator(AuthoritativeRefugeStage);
                }
                return;
            }

            // Narrative custody has ended (discovered or abandoned): transfer authority cleanly.
            ReleaseLocomotion(RemanenciaFemaleLocomotionOwner.NarrativeCarry);

            if (_evasive != null && _evasive.IsInitialized)
            {
                if (_evasive.HasQualifyingDenThreat ||
                    _evasive.CurrentState != RemanenciaFemaleBehaviorState.DenObserving)
                {
                    if (CurrentOwner == RemanenciaFemaleLocomotionOwner.GenericScavenging)
                    {
                        _scavenging?.AbortByThreat();
                        ReleaseLocomotion(RemanenciaFemaleLocomotionOwner.GenericScavenging);
                    }
                    AcquireLocomotion(RemanenciaFemaleLocomotionOwner.Evasive);
                    _evasive.StepBehavior(dt);
                    return;
                }
                ReleaseLocomotion(RemanenciaFemaleLocomotionOwner.Evasive);
            }

            if (_scavenging != null && _scavenging.IsInitialized)
            {
                AcquireLocomotion(RemanenciaFemaleLocomotionOwner.GenericScavenging);
                _scavenging.StepScavenging(dt);
            }
        }
    }
}
