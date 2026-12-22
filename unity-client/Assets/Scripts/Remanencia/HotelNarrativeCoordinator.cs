using MyVirtualCommunity.Client.Progression;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Single authoritative runtime coordinator for the simplified Remanencia Hotel attraction flow:
    ///   1. Before post-Camila badge read: monitor stays dark, phone stays silent.
    ///   2. On first durably persisted post-Camila badge read: starts continuous spatialized
    ///      telephone ringing AND activates the ORE-03 temporal optical reveal (106-B) in the
    ///      same Unity frame.
    ///   3. On entering the actual Housekeeping Surveillance Room: stops ringing permanently
    ///      (persisted) while keeping the optical reveal active.
    ///   4. Never pauses the 15-minute survival timer, never opens a phone chat UI, never calls
    ///      the Hotel backend conversation endpoint, and never grants an AI exit permit.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HotelNarrativeCoordinator : MonoBehaviour
    {
        private RemanenciaAuxDeskPhone deskPhone;
        private RemanenciaTemporalOpticalReveal surveillanceMonitor;
        private PlayerProgressionService subscribedService;
        private bool hasInitialSyncCompleted;

        // Legacy UI/timer boundary properties kept false so no phone chat or timer pause can occur.
        public bool CanAnswerPhone => false;
        public bool IsDeparturePhase => false;
        public bool IsCallUiOpen => false;
        public bool IsRetentionHoldActive => false;
        public bool IsSuspendingPlayerAndTimer => false;

        public static HotelNarrativeCoordinator EnsureOnPhone(RemanenciaAuxDeskPhone phone, bool syncIfNeeded = true)
        {
            if (phone == null) return null;
            var existing = phone.GetComponent<HotelNarrativeCoordinator>();
            if (existing == null)
            {
                existing = phone.gameObject.AddComponent<HotelNarrativeCoordinator>();
            }
            if (syncIfNeeded && Application.isPlaying && !existing.hasInitialSyncCompleted)
            {
                existing.SyncFromProgression(allowAudibleRingOnNewTransition: true);
            }
            return existing;
        }

        private void Awake()
        {
            deskPhone = GetComponent<RemanenciaAuxDeskPhone>();
            ResolveSurveillanceMonitor();
        }

        private void Start()
        {
            SubscribeProgression();
            if (!hasInitialSyncCompleted)
            {
                SyncFromProgression(allowAudibleRingOnNewTransition: true);
            }
        }

        private void OnDestroy()
        {
            UnsubscribeProgression();
        }

        public void SetLanguage(bool _) { }

        public void ResolveSurveillanceMonitor()
        {
            if (surveillanceMonitor != null && surveillanceMonitor.IsHotelSurveillanceMonitor) return;
            var reveals = FindObjectsByType<RemanenciaTemporalOpticalReveal>(FindObjectsSortMode.None);
            for (int i = 0; i < reveals.Length; i++)
            {
                if (reveals[i] != null && reveals[i].IsHotelSurveillanceMonitor)
                {
                    surveillanceMonitor = reveals[i];
                    break;
                }
            }
        }

        private void SubscribeProgression()
        {
            var svc = PlayerProgressionService.Shared;
            if (svc == null || subscribedService == svc) return;
            UnsubscribeProgression();
            subscribedService = svc;
        }

        private void UnsubscribeProgression()
        {
            subscribedService = null;
        }

        /// <summary>
        /// Synchronizes the monitor reveal and looping phone ring from persisted progression.
        /// Ignores legacy 07.54/07.55 phone-conversation states and origin permits completely.
        /// </summary>
        public void SyncFromProgression(bool allowAudibleRingOnNewTransition)
        {
            hasInitialSyncCompleted = true;
            if (deskPhone == null)
            {
                deskPhone = GetComponent<RemanenciaAuxDeskPhone>();
            }
            ResolveSurveillanceMonitor();

            var svc = PlayerProgressionService.Shared;
            if (svc == null || !svc.HasReadRemanenciaRiemannBadgeAfterCamila())
            {
                if (deskPhone != null) deskPhone.StopRing();
                if (surveillanceMonitor != null) surveillanceMonitor.PowerOffDisplay();
                return;
            }

            if (surveillanceMonitor != null && !surveillanceMonitor.IsRevealActive)
            {
                surveillanceMonitor.BeginReveal();
            }

            if (svc.HasReachedRemanenciaSurveillanceRoom())
            {
                if (deskPhone != null) deskPhone.StopRing();
            }
            else if (allowAudibleRingOnNewTransition && deskPhone != null && !deskPhone.IsRinging)
            {
                deskPhone.StartContinuousRing();
            }
        }

        /// <summary>
        /// Single authoritative post-badge event invoked ONLY after RecordRemanenciaRiemannBadgeReadAfterCamila()
        /// succeeds durably. Starts the ORE-03 optical reveal AND continuous looping telephone ring
        /// in the exact same Unity frame.
        /// </summary>
        public void TriggerPostCamilaEarlyCueWithCoalescing()
        {
            hasInitialSyncCompleted = true;
            if (deskPhone == null)
            {
                deskPhone = GetComponent<RemanenciaAuxDeskPhone>();
            }
            ResolveSurveillanceMonitor();

            var svc = PlayerProgressionService.Shared;
            if (svc == null || !svc.HasReadRemanenciaRiemannBadgeAfterCamila())
            {
                return;
            }

            if (surveillanceMonitor != null && !surveillanceMonitor.IsRevealActive)
            {
                surveillanceMonitor.BeginReveal();
            }

            if (deskPhone != null && !svc.HasReachedRemanenciaSurveillanceRoom())
            {
                deskPhone.StartContinuousRing();
            }
        }

        /// <summary>
        /// Called when the player physically enters the Housekeeping Surveillance Room while the
        /// attraction is active. Stops the phone permanently without turning off the monitor reveal.
        /// </summary>
        public void NotifySurveillanceRoomEntered()
        {
            if (deskPhone == null)
            {
                deskPhone = GetComponent<RemanenciaAuxDeskPhone>();
            }
            if (deskPhone != null && deskPhone.IsRinging)
            {
                deskPhone.StopRing();
            }
            else if (deskPhone != null)
            {
                deskPhone.StopRing();
            }

            var svc = PlayerProgressionService.Shared;
            if (svc != null && !svc.HasReachedRemanenciaSurveillanceRoom())
            {
                svc.TryMarkRemanenciaSurveillanceRoomReached();
            }
        }

        /// <summary>
        /// Stops both telephone audio and active optical reveal cleanly upon exit, elimination, or teardown.
        /// </summary>
        public void StopAttractionOnExitOrElimination()
        {
            if (deskPhone == null)
            {
                deskPhone = GetComponent<RemanenciaAuxDeskPhone>();
            }
            ResolveSurveillanceMonitor();
            if (deskPhone != null) deskPhone.StopRing();
            if (surveillanceMonitor != null) surveillanceMonitor.EndReveal();
        }
    }
}
