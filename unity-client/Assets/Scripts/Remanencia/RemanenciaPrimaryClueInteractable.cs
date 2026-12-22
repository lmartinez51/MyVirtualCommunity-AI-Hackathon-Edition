using MyVirtualCommunity.Client.Progression;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum PrimaryClueKind
    {
        NewspaperQr = 0,
        RiemannRemains = 1,
        RiemannBadge = 2
    }

    public enum PrimaryClueScanState
    {
        Idle = 0,
        Inspecting = 1,
        Scanning = 2,
        Completed = 3,
        Cancelled = 4
    }

    /// <summary>
    /// Diegetic, 100% offline primary Hotel de las Palomas evidence interactable (07.40).
    /// Note (07.41): Physical newspaper observation now uses silent visual attention detection
    /// (<see cref="RemanenciaNewspaperAttentionDetector"/>), so <see cref="PrimaryClueKind.NewspaperQr"/>
    /// is no longer an active in-game E/R scanning interaction. <see cref="PrimaryClueKind.RiemannRemains"/>
    /// remains active for recording clue:remanencia-hotel-riemann-remains-06.
    /// </summary>
    public sealed class RemanenciaPrimaryClueInteractable : MonoBehaviour
    {
        public const float QrScanDurationSeconds = 1.20f;
        public const float MaxInteractionDistance = 2.60f;

        [SerializeField] private PrimaryClueKind clueKind = PrimaryClueKind.RiemannRemains;
        [SerializeField] private string qrPayloadText = string.Empty;

        [Header("1990s UACJ Badge Card Fields (07.53D)")]
        [SerializeField] private string badgeInstitution = "UNIVERSIDAD AUTÓNOMA DE CIUDAD JUÁREZ";
        [SerializeField] private string badgeDocumentType = "IDENTIFICACIÓN INSTITUCIONAL";
        [SerializeField] private string badgeRole = "INVESTIGADOR";
        [SerializeField] private string badgeFullName = "JORGE BERNARDO RIEMANN";
        [SerializeField] private string badgeIssueDate = "1994";
        [SerializeField] private string badgeExpirationDate = "1998";
        [SerializeField] private Texture2D badgePortraitTexture;

        public string BadgeInstitution => badgeInstitution;
        public string BadgeDocumentType => badgeDocumentType;
        public string BadgeRole => badgeRole;
        public string BadgeFullName => badgeFullName;
        public string BadgeIssueDate => badgeIssueDate;
        public string BadgeExpirationDate => badgeExpirationDate;
        public Texture2D BadgePortraitTexture => badgePortraitTexture;

        private PrimaryClueScanState state = PrimaryClueScanState.Idle;
        private float scanProgress;
        private bool legExamined;
        private bool isTemporarilyUnavailableWhileCarried;

        public PrimaryClueKind ClueKind => clueKind;
        public bool IsTemporarilyUnavailableWhileCarried => isTemporarilyUnavailableWhileCarried;
        public bool IsActiveGameplayInteractable
        {
            get
            {
                if (isTemporarilyUnavailableWhileCarried) return false;
                if (clueKind == PrimaryClueKind.RiemannRemains) return true;
                if (clueKind == PrimaryClueKind.RiemannBadge)
                {
                    return PlayerProgressionService.Shared != null &&
                           PlayerProgressionService.Shared.HasDisclosedRemanenciaLaptopLegMemory();
                }
                return false;
            }
        }

        public void SetTemporarilyUnavailableWhileCarried(bool unavailable)
        {
            isTemporarilyUnavailableWhileCarried = unavailable;
            if (unavailable && state != PrimaryClueScanState.Idle)
            {
                state = PrimaryClueScanState.Idle;
                scanProgress = 0f;
            }
        }
        public PrimaryClueScanState State => state;
        public float ScanProgress => scanProgress;
        public bool IsOpen => state != PrimaryClueScanState.Idle;
        public string QrPayloadText => qrPayloadText;

        public string EvidenceId => clueKind switch
        {
            PrimaryClueKind.NewspaperQr => ProgressionIds.ClueRemanenciaHotelNewspaperQr05,
            PrimaryClueKind.RiemannBadge => ProgressionIds.ClueRemanenciaHotelRiemannBadge07,
            _ => ProgressionIds.ClueRemanenciaHotelRiemannRemains06
        };

        public void Configure(PrimaryClueKind kind, string offlineQrPayload = null)
        {
            clueKind = kind;
            if (!string.IsNullOrEmpty(offlineQrPayload))
            {
                qrPayloadText = offlineQrPayload;
            }
        }

        public bool IsWithinInteractionRange(Vector3 playerPosition)
        {
            return Vector3.Distance(transform.position, playerPosition) <= MaxInteractionDistance;
        }

        public string GetPromptText(bool isEs)
        {
            if (clueKind == PrimaryClueKind.NewspaperQr)
            {
                return isEs
                    ? "Presiona [E] — Leer El Umbral Fronterizo"
                    : "Press [E] — Read El Umbral Fronterizo";
            }
            if (clueKind == PrimaryClueKind.RiemannBadge)
            {
                return isEs
                    ? "Presiona [E] — Leer gafete de identificación"
                    : "Press [E] — Read identification badge";
            }
            return isEs
                ? "Presiona [E] — Examinar pierna esquelética"
                : "Press [E] — Examine skeletal leg";
        }

        public void OpenInspection()
        {
            if (clueKind == PrimaryClueKind.RiemannBadge && !IsActiveGameplayInteractable)
            {
                return;
            }
            scanProgress = 0f;
            legExamined = false;
            state = PrimaryClueScanState.Inspecting;
        }

        public bool BeginQrScan()
        {
            if (clueKind != PrimaryClueKind.NewspaperQr) return false;
            if (state != PrimaryClueScanState.Inspecting && state != PrimaryClueScanState.Cancelled) return false;
            scanProgress = 0f;
            state = PrimaryClueScanState.Scanning;
            return true;
        }

        public bool AdvanceQrScan(float deltaTime, bool recordToProgression = true)
        {
            if (clueKind != PrimaryClueKind.NewspaperQr || state != PrimaryClueScanState.Scanning)
            {
                return false;
            }

            scanProgress = Mathf.Clamp01(scanProgress + Mathf.Max(0f, deltaTime) / QrScanDurationSeconds);
            if (scanProgress < 1.0f)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(qrPayloadText))
            {
                state = PrimaryClueScanState.Cancelled;
                scanProgress = 0f;
                return false;
            }

            state = PrimaryClueScanState.Completed;
            if (recordToProgression && Application.isPlaying)
            {
                PlayerProgressionService.Shared.RecordEvidenceInspected(EvidenceId);
            }
            return true;
        }

        public bool CompleteLegExamination(bool recordToProgression = true)
        {
            if (clueKind != PrimaryClueKind.RiemannRemains) return false;
            if (state != PrimaryClueScanState.Inspecting) return false;

            legExamined = true;
            state = PrimaryClueScanState.Completed;
            if (recordToProgression && Application.isPlaying)
            {
                PlayerProgressionService.Shared.RecordEvidenceInspected(EvidenceId);
            }
            return true;
        }

        /// <summary>Completes examination of the worn Riemann identification badge (07.53C / 07.53D).</summary>
        public bool CompleteRiemannBadgeExamination(bool recordToProgression = true)
        {
            return CompleteRiemannBadgeExamination(out _, recordToProgression);
        }

        public bool CompleteRiemannBadgeExamination(out bool triggeredFirstPostCamilaRead, bool recordToProgression = true)
        {
            triggeredFirstPostCamilaRead = false;
            if (clueKind != PrimaryClueKind.RiemannBadge) return false;
            if (!IsActiveGameplayInteractable) return false;
            if (state != PrimaryClueScanState.Inspecting) return false;

            legExamined = true;
            state = PrimaryClueScanState.Completed;
            if (recordToProgression && Application.isPlaying)
            {
                triggeredFirstPostCamilaRead = PlayerProgressionService.Shared.RecordRemanenciaRiemannBadgeReadAfterCamila();
            }
            return true;
        }

        /// <summary>Compatibility wrapper; badge is no longer required for RiemannRemains.</summary>
        public bool CompleteBadgeExamination(bool recordToProgression = true)
        {
            return CompleteLegExamination(recordToProgression);
        }

        public void CancelOrClose()
        {
            scanProgress = 0f;
            legExamined = false;
            state = PrimaryClueScanState.Idle;
        }

        public bool HasCompletedExamination => state == PrimaryClueScanState.Completed &&
            (clueKind == PrimaryClueKind.NewspaperQr ? scanProgress >= 1.0f : legExamined);
    }
}
