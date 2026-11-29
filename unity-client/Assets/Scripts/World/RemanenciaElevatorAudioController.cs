using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Implementation 07.31: Restrained mechanical audio coordinator for Bay 1 South's passenger elevator.
    /// Subscribes idempotently to authoritative RemanenciaPassengerElevatorController and
    /// RemanenciaElevatorDoorController events (never guesses from Transform deltas, never touches Bay 2,
    /// never blocks elevator motion or door unlocking if clips are missing).
    /// </summary>
    public sealed class RemanenciaElevatorAudioController : MonoBehaviour
    {
        [Header("Authoritative Bay 1 Controllers")]
        public RemanenciaPassengerElevatorController elevatorController;
        public RemanenciaElevatorDoorController doorController;

        [Header("Bay 1 3D Spatial AudioSources (PlayOnAwake = false)")]
        public AudioSource motorLoopSource;
        public AudioSource motorOneShotSource;
        public AudioSource doorLoopSource;
        public AudioSource chimeSource;

        [Header("Original Mechanical Hotel Elevator Clips")]
        public AudioClip motorStartClip;
        public AudioClip motorLoopClip;
        public AudioClip motorStopClip;
        public AudioClip doorSlideClip;
        public AudioClip arrivalChimeClip;

        [Header("Restrained Mix Levels")]
        [Range(0f, 1f)] public float motorStartVolume = 0.34f;
        [Range(0f, 1f)] public float motorLoopVolume = 0.24f;
        [Range(0f, 1f)] public float motorStopVolume = 0.34f;
        [Range(0f, 1f)] public float doorSlideVolume = 0.28f;
        [Range(0f, 1f)] public float arrivalChimeVolume = 0.32f;

        private bool isSubscribed;
        private bool motorLoopLogicalActive;
        private bool doorLoopLogicalActive;
        private bool isAudioPaused;
        private bool missingClipWarningLogged;

        // Deterministic transition telemetry (verifiable in EditMode & headless -nographics PlayMode)
        public int MotorStartCount { get; private set; }
        public int MotorLoopStartCount { get; private set; }
        public int MotorLoopStopCount { get; private set; }
        public int MotorStopCount { get; private set; }
        public int ArrivalChimeCount { get; private set; }
        public int DoorLoopStartCount { get; private set; }
        public int DoorLoopStopCount { get; private set; }
        public int ActiveSubscriptionCount => isSubscribed ? 1 : 0;

        public bool IsMotorLoopActive => motorLoopLogicalActive && !isAudioPaused;
        public bool IsDoorLoopActive => doorLoopLogicalActive && !isAudioPaused;
        public bool IsAudioPaused => isAudioPaused;

        private void Awake()
        {
            ConfigureAudioSourceDefaults();
            ValidateClipsOnce();
        }

        private void OnEnable()
        {
            ConfigureAudioSourceDefaults();
            SubscribeAuthoritativeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeAuthoritativeEvents();
            StopAllElevatorAudio();
        }

        private void OnDestroy()
        {
            UnsubscribeAuthoritativeEvents();
            StopAllElevatorAudio();
        }

        public void ResetTelemetryCountersForTest()
        {
            MotorStartCount = 0;
            MotorLoopStartCount = 0;
            MotorLoopStopCount = 0;
            MotorStopCount = 0;
            ArrivalChimeCount = 0;
            DoorLoopStartCount = 0;
            DoorLoopStopCount = 0;
        }

        public bool HasAllClipsAssigned(out string missingSummary)
        {
            var missing = new System.Collections.Generic.List<string>();
            if (motorStartClip == null) missing.Add(nameof(motorStartClip));
            if (motorLoopClip == null) missing.Add(nameof(motorLoopClip));
            if (motorStopClip == null) missing.Add(nameof(motorStopClip));
            if (doorSlideClip == null) missing.Add(nameof(doorSlideClip));
            if (arrivalChimeClip == null) missing.Add(nameof(arrivalChimeClip));
            missingSummary = missing.Count == 0 ? string.Empty : string.Join(", ", missing);
            return missing.Count == 0;
        }

        public void SubscribeAuthoritativeEvents()
        {
            if (isSubscribed) return;

            if (elevatorController == null) elevatorController = GetComponent<RemanenciaPassengerElevatorController>();
            if (doorController == null) doorController = GetComponent<RemanenciaElevatorDoorController>();

            if (elevatorController != null)
            {
                elevatorController.OnDepartureAuthorized += HandleDepartureAuthorized;
                elevatorController.OnMotorRunningChanged += HandleMotorRunningChanged;
                elevatorController.OnArrivalConfirmed += HandleArrivalConfirmed;
                elevatorController.OnFaultEntered += HandleFaultEntered;
                elevatorController.OnPauseStateChanged += HandlePauseStateChanged;
            }

            if (doorController != null)
            {
                doorController.OnDoorMotionChanged += HandleDoorMotionChanged;
                doorController.OnPauseStateChanged += HandlePauseStateChanged;
            }

            isSubscribed = true;
        }

        public void UnsubscribeAuthoritativeEvents()
        {
            if (!isSubscribed) return;

            if (elevatorController != null)
            {
                elevatorController.OnDepartureAuthorized -= HandleDepartureAuthorized;
                elevatorController.OnMotorRunningChanged -= HandleMotorRunningChanged;
                elevatorController.OnArrivalConfirmed -= HandleArrivalConfirmed;
                elevatorController.OnFaultEntered -= HandleFaultEntered;
                elevatorController.OnPauseStateChanged -= HandlePauseStateChanged;
            }

            if (doorController != null)
            {
                doorController.OnDoorMotionChanged -= HandleDoorMotionChanged;
                doorController.OnPauseStateChanged -= HandlePauseStateChanged;
            }

            isSubscribed = false;
        }

        public void StopAllElevatorAudio()
        {
            if (motorLoopLogicalActive)
            {
                motorLoopLogicalActive = false;
                MotorLoopStopCount++;
            }
            if (doorLoopLogicalActive)
            {
                doorLoopLogicalActive = false;
                DoorLoopStopCount++;
            }
            isAudioPaused = false;

            if (motorLoopSource != null) motorLoopSource.Stop();
            if (motorOneShotSource != null) motorOneShotSource.Stop();
            if (doorLoopSource != null) doorLoopSource.Stop();
            if (chimeSource != null) chimeSource.Stop();
        }

        private void HandleDepartureAuthorized(ElevatorLandingId fromStop, ElevatorLandingId toStop)
        {
            MotorStartCount++;
            if (motorOneShotSource != null && motorStartClip != null && isActiveAndEnabled)
            {
                motorOneShotSource.PlayOneShot(motorStartClip, motorStartVolume);
            }
        }

        private void HandleMotorRunningChanged(bool running)
        {
            if (running)
            {
                if (!motorLoopLogicalActive)
                {
                    motorLoopLogicalActive = true;
                    MotorLoopStartCount++;
                    if (motorLoopSource != null && motorLoopClip != null && isActiveAndEnabled)
                    {
                        motorLoopSource.clip = motorLoopClip;
                        motorLoopSource.loop = true;
                        motorLoopSource.volume = motorLoopVolume;
                        if (!isAudioPaused && !motorLoopSource.isPlaying)
                        {
                            motorLoopSource.Play();
                        }
                    }
                }
            }
            else
            {
                if (motorLoopLogicalActive)
                {
                    motorLoopLogicalActive = false;
                    MotorLoopStopCount++;
                }
                if (motorLoopSource != null && motorLoopSource.isPlaying)
                {
                    motorLoopSource.Stop();
                }
            }
        }

        private void HandleArrivalConfirmed(ElevatorLandingId arrivedStop)
        {
            // Ensure motor loop is stopped before brake stop + chime
            HandleMotorRunningChanged(false);

            MotorStopCount++;
            if (motorOneShotSource != null && motorStopClip != null && isActiveAndEnabled)
            {
                motorOneShotSource.PlayOneShot(motorStopClip, motorStopVolume);
            }

            ArrivalChimeCount++;
            if (chimeSource != null && arrivalChimeClip != null && isActiveAndEnabled)
            {
                chimeSource.PlayOneShot(arrivalChimeClip, arrivalChimeVolume);
            }
        }

        private void HandleFaultEntered(string reason)
        {
            StopAllElevatorAudio();
        }

        private void HandleDoorMotionChanged(bool moving)
        {
            if (moving)
            {
                if (!doorLoopLogicalActive)
                {
                    doorLoopLogicalActive = true;
                    DoorLoopStartCount++;
                    if (doorLoopSource != null && doorSlideClip != null && isActiveAndEnabled)
                    {
                        doorLoopSource.clip = doorSlideClip;
                        doorLoopSource.loop = true;
                        doorLoopSource.volume = doorSlideVolume;
                        if (!isAudioPaused && !doorLoopSource.isPlaying)
                        {
                            doorLoopSource.Play();
                        }
                    }
                }
            }
            else
            {
                if (doorLoopLogicalActive)
                {
                    doorLoopLogicalActive = false;
                    DoorLoopStopCount++;
                }
                if (doorLoopSource != null && doorLoopSource.isPlaying)
                {
                    doorLoopSource.Stop();
                }
            }
        }

        private void HandlePauseStateChanged(bool paused)
        {
            bool effectivePaused = paused ||
                                   (elevatorController != null && elevatorController.IsPaused) ||
                                   (doorController != null && doorController.IsPaused);
            if (effectivePaused == isAudioPaused) return;
            isAudioPaused = effectivePaused;

            if (isAudioPaused)
            {
                if (motorLoopSource != null && motorLoopSource.isPlaying) motorLoopSource.Pause();
                if (doorLoopSource != null && doorLoopSource.isPlaying) doorLoopSource.Pause();
            }
            else
            {
                if (motorLoopLogicalActive && motorLoopSource != null && motorLoopClip != null)
                {
                    motorLoopSource.UnPause();
                    if (!motorLoopSource.isPlaying) motorLoopSource.Play();
                }
                if (doorLoopLogicalActive && doorLoopSource != null && doorSlideClip != null)
                {
                    doorLoopSource.UnPause();
                    if (!doorLoopSource.isPlaying) doorLoopSource.Play();
                }
            }
        }

        private void ConfigureAudioSourceDefaults()
        {
            Configure3DSource(motorLoopSource, motorLoopClip, motorLoopVolume, loop: true);
            Configure3DSource(motorOneShotSource, null, motorStartVolume, loop: false);
            Configure3DSource(doorLoopSource, doorSlideClip, doorSlideVolume, loop: true);
            Configure3DSource(chimeSource, null, arrivalChimeVolume, loop: false);
        }

        private static void Configure3DSource(AudioSource src, AudioClip clip, float volume, bool loop)
        {
            if (src == null) return;
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 1.0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 1.2f;
            src.maxDistance = 14.0f;
            src.volume = volume;
            if (clip != null) src.clip = clip;
        }

        private void ValidateClipsOnce()
        {
            if (missingClipWarningLogged) return;
            if (!HasAllClipsAssigned(out string missing))
            {
                missingClipWarningLogged = true;
                Debug.LogWarning($"[RemanenciaElevatorAudio] Missing optional elevator audio clip(s): {missing}. Elevator operation remains unaffected.");
            }
        }
    }
}
