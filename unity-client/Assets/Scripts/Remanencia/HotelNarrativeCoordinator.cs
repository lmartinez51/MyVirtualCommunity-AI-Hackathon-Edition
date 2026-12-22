using System;
using System.Collections;
using System.Text.RegularExpressions;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.Progression;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum HotelNarrativeState
    {
        NotStarted = 0,
        CallPending = 1,
        CallAnswered = 2,
        Submitting = 3,
        RetentionSequence = 4,
        HeldAtMonitor = 5,
        DepartureRequestReady = 6,
        SubmittingDeparture = 7,
        ExitReady = 8,
        Transitioning = 9,
        Completed = 10
    }

    /// <summary>
    /// Local Unity narrative authority for Remanencia Nivel 0 — Milestone 07.54:
    /// full Hotel telephone call, AI conversation, and one-shot surveillance monitor retention.
    ///
    /// Hard boundaries:
    /// - Three-evidence gate: PlayerProgressionService.HasCompletedPrimaryHotelEvidence() only.
    /// - Distinct from 07.53D early cue (coalesces audio to a single ring when badge is the 3rd clue).
    /// - Only UNDECIDED and RETAIN are accepted in 07.54; GRANT_ORIGIN / GRANT_OTHER_REMANENCIA
    ///   are rejected without advancing state or granting exit.
    /// - Zero exit authority: never unlocks Threshold of Trust or calls RequestExitRemanencia().
    /// - Persists minimal flags only; never stores raw conversation transcripts or player text.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HotelNarrativeCoordinator : MonoBehaviour
    {
        public const string ContractVersion = "1.0";
        public const string PhaseInitialCall = "INITIAL_CALL";
        public const string PhaseDepartureRequest = "POST_RETENTION_DEPARTURE_REQUEST";
        public const float RetentionHoldDurationSeconds = 2.60f;
        public const int MaxReplyLength = 600;
        public const int MaxPlayerMessageLength = 1000;

        private static readonly Regex MarkupTagRegex = new Regex(
            @"<[A-Za-z][A-Za-z0-9:-]*(?:=[^<>]*|\s+[^<>]*|\s*\/)?>|<\/[A-Za-z][A-Za-z0-9:-]*\s*>|<#[0-9A-Fa-f]{3,8}\s*>|<!--[\s\S]*?-->|<![\[A-Za-z][^<>]*>|<\?[^<>]*\?>",
            RegexOptions.Compiled);

        private RemanenciaAuxDeskPhone deskPhone;
        private RemanenciaTemporalOpticalReveal surveillanceMonitor;
        private PlayerProgressionService subscribedService;

        private HotelNarrativeState currentState = HotelNarrativeState.NotStarted;
        private bool isCallUiOpen;
        private bool isRetentionHoldActive;
        private bool isSpanish = true;
        private int turnCounter;
        private int activeRequestToken;
        private string activeInFlightTurnId;
        private string currentConversationId;
        private string draftMessage = string.Empty;
        private string lastHotelReplyText = string.Empty;
        private bool lastHotelWasSilent;
        private string statusFeedbackText = string.Empty;
        private Coroutine retentionCoroutine;
        private bool isTornDown;
        private bool hasInitialSyncCompleted;

        // Cached plain-text GUI styles (richText = false always)
        private GUIStyle panelStyle;
        private GUIStyle headerStyle;
        private GUIStyle bodyStyle;
        private GUIStyle feedbackStyle;
        private GUIStyle buttonStyle;
        private GUIStyle inputStyle;

        /// <summary>
        /// Optional transport override for deterministic automated tests. Remains null in production.
        /// </summary>
        public Action<RemanenciaHotelConversationRequestDto, Action<RemanenciaHotelConversationResponseDto>, Action<string>> TransportOverrideForTesting { get; set; }

        public HotelNarrativeState CurrentState => currentState;
        public bool IsCallUiOpen => isCallUiOpen;
        public bool IsRetentionHoldActive => isRetentionHoldActive;
        public bool IsSuspendingPlayerAndTimer => isCallUiOpen || isRetentionHoldActive;
        public bool CanAnswerPhone =>
            currentState == HotelNarrativeState.CallPending ||
            (currentState == HotelNarrativeState.CallAnswered && !isCallUiOpen) ||
            currentState == HotelNarrativeState.HeldAtMonitor ||
            (currentState == HotelNarrativeState.DepartureRequestReady && !isCallUiOpen);
        public bool IsDeparturePhase =>
            currentState == HotelNarrativeState.HeldAtMonitor ||
            currentState == HotelNarrativeState.DepartureRequestReady ||
            currentState == HotelNarrativeState.SubmittingDeparture;
        public string LastHotelReplyText => lastHotelReplyText;
        public bool LastHotelWasSilent => lastHotelWasSilent;
        public string StatusFeedbackText => statusFeedbackText;
        public string DraftMessage { get => draftMessage; set => draftMessage = value ?? string.Empty; }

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
            if (deskPhone != null)
            {
                deskPhone.EnsureAnswerCollider();
            }
            ResolveSurveillanceMonitor();
        }

        private void Start()
        {
            SubscribeProgression();
            if (!hasInitialSyncCompleted)
            {
                SyncFromProgression(allowAudibleRingOnNewTransition: true);
                hasInitialSyncCompleted = true;
            }
        }

        private void OnEnable()
        {
            if (subscribedService != null)
            {
                SyncFromProgression(allowAudibleRingOnNewTransition: false);
            }
        }

        private void OnDestroy()
        {
            isTornDown = true;
            InvalidateInFlightRequests();
            if (retentionCoroutine != null)
            {
                StopCoroutine(retentionCoroutine);
                retentionCoroutine = null;
            }
            isRetentionHoldActive = false;
            isCallUiOpen = false;
            UnsubscribeProgression();
        }

        public void SetLanguage(bool spanish)
        {
            isSpanish = spanish;
        }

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
            subscribedService.OnProgressionChanged += HandleProgressionChanged;
        }

        private void UnsubscribeProgression()
        {
            if (subscribedService != null)
            {
                subscribedService.OnProgressionChanged -= HandleProgressionChanged;
                subscribedService = null;
            }
        }

        private void HandleProgressionChanged(ProgressionSaveData _)
        {
            if (isTornDown) return;
            if (currentState == HotelNarrativeState.NotStarted)
            {
                EvaluateThreeEvidenceGate(allowAudibleRing: true, out bool _);
            }
        }

        /// <summary>
        /// Synchronizes local runtime state from persisted progression without replaying completed
        /// one-shot audio or retention sequences on scene reload.
        /// </summary>
        public void SyncFromProgression(bool allowAudibleRingOnNewTransition)
        {
            hasInitialSyncCompleted = true;
            var svc = PlayerProgressionService.Shared;
            if (svc == null) return;

            string persisted = svc.GetRemanenciaHotelCallState();
            currentConversationId = svc.GetRemanenciaHotelCallConversationId();

            if (string.Equals(persisted, ProgressionIds.HotelCallStateCompleted, StringComparison.Ordinal))
            {
                currentState = HotelNarrativeState.Completed;
                SyncThresholdVisibility();
                return;
            }

            if (string.Equals(persisted, ProgressionIds.HotelCallStateTransitioning, StringComparison.Ordinal))
            {
                currentState = HotelNarrativeState.Transitioning;
                SyncThresholdVisibility();
                return;
            }

            if (string.Equals(persisted, ProgressionIds.HotelCallStateExitReady, StringComparison.Ordinal) &&
                svc.HasValidUnconsumedOriginExitPermit())
            {
                currentState = HotelNarrativeState.ExitReady;
                ResolveSurveillanceMonitor();
                if (surveillanceMonitor != null && !surveillanceMonitor.IsRevealActive)
                {
                    surveillanceMonitor.PowerOnBlankDisplay();
                }
                SyncThresholdVisibility();
                return;
            }

            if (string.Equals(persisted, ProgressionIds.HotelCallStateDepartureReady, StringComparison.Ordinal))
            {
                currentState = HotelNarrativeState.DepartureRequestReady;
                currentConversationId = svc.GetRemanenciaHotelDepartureConversationId();
                ResolveSurveillanceMonitor();
                if (surveillanceMonitor != null && !surveillanceMonitor.IsRevealActive)
                {
                    surveillanceMonitor.PowerOnBlankDisplay();
                }
                return;
            }

            if (string.Equals(persisted, ProgressionIds.HotelCallStateHeldAtMonitor, StringComparison.Ordinal))
            {
                currentState = HotelNarrativeState.HeldAtMonitor;
                ResolveSurveillanceMonitor();
                if (surveillanceMonitor != null && !surveillanceMonitor.IsRevealActive)
                {
                    surveillanceMonitor.PowerOnBlankDisplay();
                }
                return;
            }

            if (string.Equals(persisted, ProgressionIds.HotelCallStateRetentionSequence, StringComparison.Ordinal))
            {
                // Commit held state cleanly after reload without replaying the one-shot intervention.
                if (svc.TryCommitRemanenciaHotelHeldAtMonitor())
                {
                    currentState = HotelNarrativeState.HeldAtMonitor;
                }
                else
                {
                    currentState = HotelNarrativeState.RetentionSequence;
                }
                ResolveSurveillanceMonitor();
                if (surveillanceMonitor != null && !surveillanceMonitor.IsRevealActive)
                {
                    surveillanceMonitor.PowerOnBlankDisplay();
                }
                return;
            }

            if (string.Equals(persisted, ProgressionIds.HotelCallStateCallAnswered, StringComparison.Ordinal))
            {
                currentState = HotelNarrativeState.CallAnswered;
                return;
            }

            if (string.Equals(persisted, ProgressionIds.HotelCallStateCallPending, StringComparison.Ordinal))
            {
                // Persisted CALL_PENDING stays answerable on reload WITHOUT replaying the ring.
                currentState = HotelNarrativeState.CallPending;
                return;
            }

            // Older saves that already have all 3 primary clues safely initialize CALL_PENDING once.
            EvaluateThreeEvidenceGate(allowAudibleRing: allowAudibleRingOnNewTransition, out _);
        }

        /// <summary>
        /// Handles the 07.53D post-Camila badge-read early cue AND checks the 07.54 three-evidence gate
        /// with audio coalescing so at most ONE audible ring plays if the badge is the third clue.
        /// </summary>
        public void TriggerPostCamilaEarlyCueWithCoalescing()
        {
            if (deskPhone == null)
            {
                deskPhone = GetComponent<RemanenciaAuxDeskPhone>();
            }
            ResolveSurveillanceMonitor();
            if (surveillanceMonitor != null)
            {
                surveillanceMonitor.PowerOnBlankDisplay();
            }

            // Always evaluate the 07.54 three-evidence gate after the badge read succeeded.
            // Whether only 07.53D fired or BOTH 07.53D and 07.54 transitioned, play exactly ONE ring.
            EvaluateThreeEvidenceGate(allowAudibleRing: false, out _);

            if (deskPhone != null)
            {
                deskPhone.TriggerRingCue();
            }
        }

        public bool EvaluateThreeEvidenceGate(bool allowAudibleRing, out bool newlyStartedFullCall)
        {
            newlyStartedFullCall = false;
            if (deskPhone == null)
            {
                deskPhone = GetComponent<RemanenciaAuxDeskPhone>();
            }
            var svc = PlayerProgressionService.Shared;
            if (svc == null) return false;
            if (!svc.HasCompletedPrimaryHotelEvidence()) return false;

            if (!svc.TryStartRemanenciaHotelFullCall(out bool newlyTransitioned))
            {
                return false;
            }

            currentConversationId = svc.GetRemanenciaHotelCallConversationId();
            string persisted = svc.GetRemanenciaHotelCallState();
            if (string.Equals(persisted, ProgressionIds.HotelCallStateCallPending, StringComparison.Ordinal))
            {
                currentState = HotelNarrativeState.CallPending;
            }

            newlyStartedFullCall = newlyTransitioned;
            if (newlyTransitioned && allowAudibleRing && deskPhone != null && !deskPhone.IsRinging)
            {
                deskPhone.TriggerRingCue();
            }
            return true;
        }

        public bool TryAnswerPhone()
        {
            if (deskPhone == null)
            {
                deskPhone = GetComponent<RemanenciaAuxDeskPhone>();
            }
            var svc = PlayerProgressionService.Shared;
            if (svc == null) return false;

            if (currentState == HotelNarrativeState.CallPending)
            {
                if (deskPhone != null)
                {
                    deskPhone.StopRing();
                }

                if (!svc.TryMarkRemanenciaHotelCallAnswered())
                {
                    statusFeedbackText = isSpanish
                        ? "No se pudo guardar el estado de la llamada. Inténtalo de nuevo."
                        : "Could not save the call state. Please try again.";
                    return false;
                }

                currentState = HotelNarrativeState.CallAnswered;
                currentConversationId = svc.GetRemanenciaHotelCallConversationId();
                statusFeedbackText = string.Empty;
                isCallUiOpen = true;
                return true;
            }

            if (currentState == HotelNarrativeState.CallAnswered)
            {
                if (deskPhone != null)
                {
                    deskPhone.StopRing();
                }
                statusFeedbackText = string.Empty;
                isCallUiOpen = true;
                return true;
            }

            if (currentState == HotelNarrativeState.HeldAtMonitor ||
                currentState == HotelNarrativeState.DepartureRequestReady)
            {
                bool enteringFreshDeparture = currentState == HotelNarrativeState.HeldAtMonitor;
                if (!svc.TryBeginRemanenciaHotelDepartureRequest(out string depConvId))
                {
                    statusFeedbackText = isSpanish
                        ? "No se pudo guardar el estado de la solicitud. Inténtalo de nuevo."
                        : "Could not save the request state. Please try again.";
                    return false;
                }
                currentConversationId = depConvId;
                currentState = HotelNarrativeState.DepartureRequestReady;
                if (enteringFreshDeparture)
                {
                    lastHotelReplyText = string.Empty;
                    lastHotelWasSilent = false;
                }
                statusFeedbackText = string.Empty;
                isCallUiOpen = true;
                return true;
            }

            return false;
        }

        public void CloseCallUi()
        {
            isCallUiOpen = false;
            if (currentState == HotelNarrativeState.Submitting)
            {
                // Invalidate in-flight callback so late responses never reopen UI or mutate state.
                InvalidateInFlightRequests();
                currentState = HotelNarrativeState.CallAnswered;
            }
            else if (currentState == HotelNarrativeState.SubmittingDeparture)
            {
                InvalidateInFlightRequests();
                currentState = HotelNarrativeState.DepartureRequestReady;
            }
        }

        public bool SubmitPlayerMessage(string rawMessage)
        {
            bool isDeparture = currentState == HotelNarrativeState.DepartureRequestReady;
            if (currentState != HotelNarrativeState.CallAnswered && !isDeparture) return false;

            string trimmed = (rawMessage ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                statusFeedbackText = isSpanish
                    ? "Escribe un mensaje antes de enviarlo."
                    : "Enter a message before sending.";
                return false;
            }
            if (trimmed.Length > MaxPlayerMessageLength)
            {
                statusFeedbackText = isSpanish
                    ? "El mensaje es demasiado largo."
                    : "The message is too long.";
                return false;
            }

            var svc = PlayerProgressionService.Shared;
            if (svc == null || !svc.HasCompletedPrimaryHotelEvidence())
            {
                return false;
            }

            string phase = isDeparture ? PhaseDepartureRequest : PhaseInitialCall;
            if (isDeparture)
            {
                currentConversationId = svc.GetRemanenciaHotelDepartureConversationId();
            }
            else if (string.IsNullOrWhiteSpace(currentConversationId))
            {
                currentConversationId = svc.GetRemanenciaHotelCallConversationId();
            }
            if (string.IsNullOrWhiteSpace(currentConversationId))
            {
                currentConversationId = (isDeparture ? "hotel-dep-" : "hotel-") + Guid.NewGuid().ToString("N");
            }

            turnCounter++;
            string turnId = $"turn-{turnCounter:D4}-{Guid.NewGuid().ToString("N").Substring(0, 8)}";
            int requestToken = ++activeRequestToken;
            activeInFlightTurnId = turnId;
            currentState = isDeparture ? HotelNarrativeState.SubmittingDeparture : HotelNarrativeState.Submitting;
            statusFeedbackText = isSpanish ? "Esperando respuesta..." : "Waiting for response...";
            draftMessage = string.Empty;

            var requestDto = new RemanenciaHotelConversationRequestDto
            {
                contractVersion = ContractVersion,
                conversationId = currentConversationId,
                turnId = turnId,
                language = isSpanish ? "es" : "en",
                message = trimmed,
                interactionPhase = phase,
                observedContext = new RemanenciaHotelObservedContextDto
                {
                    inspectedEvidenceIds = new[]
                    {
                        ProgressionIds.ClueRemanenciaHotelNewspaperQr05,
                        ProgressionIds.ClueRemanenciaHotelRiemannRemains06,
                        ProgressionIds.ClueRemanenciaHotelRiemannBadge07
                    },
                    narrativeFlags = Array.Empty<string>()
                }
            };

            Action<RemanenciaHotelConversationResponseDto> onSuccess =
                resp => HandleConversationResponse(requestToken, phase, requestDto.conversationId, requestDto.turnId, resp);
            Action<string> onError =
                err => HandleConversationError(requestToken, isDeparture, err);

            if (TransportOverrideForTesting != null)
            {
                TransportOverrideForTesting(requestDto, onSuccess, onError);
                return true;
            }

            ApiClient client = FindFirstObjectByType<ApiClient>();
            if (client == null)
            {
                HandleConversationError(requestToken, isDeparture, "ApiClient unavailable");
                return true;
            }

            client.TalkToRemanenciaHotel(requestDto, onSuccess, onError);
            return true;
        }

        private void InvalidateInFlightRequests()
        {
            activeRequestToken++;
            activeInFlightTurnId = null;
        }

        private void HandleConversationError(int requestToken, bool isDeparture, string errorMessage)
        {
            HotelNarrativeState expectedState = isDeparture ? HotelNarrativeState.SubmittingDeparture : HotelNarrativeState.Submitting;
            if (isTornDown || requestToken != activeRequestToken || currentState != expectedState)
            {
                return;
            }
            activeInFlightTurnId = null;
            currentState = isDeparture ? HotelNarrativeState.DepartureRequestReady : HotelNarrativeState.CallAnswered;
            statusFeedbackText = isSpanish
                ? "La línea no respondió. Puedes intentarlo de nuevo."
                : "The line did not respond. You may try again.";
        }

        private void HandleConversationResponse(
            int requestToken,
            string expectedPhase,
            string expectedConversationId,
            string expectedTurnId,
            RemanenciaHotelConversationResponseDto response)
        {
            bool isDeparture = string.Equals(expectedPhase, PhaseDepartureRequest, StringComparison.Ordinal);
            HotelNarrativeState expectedState = isDeparture ? HotelNarrativeState.SubmittingDeparture : HotelNarrativeState.Submitting;
            HotelNarrativeState returnState = isDeparture ? HotelNarrativeState.DepartureRequestReady : HotelNarrativeState.CallAnswered;

            if (isTornDown || requestToken != activeRequestToken || currentState != expectedState)
            {
                return;
            }
            if (!string.Equals(activeInFlightTurnId, expectedTurnId, StringComparison.Ordinal))
            {
                return;
            }

            activeInFlightTurnId = null;

            if (!ValidateResponseEnvelope(response, expectedConversationId, expectedTurnId, out string proposal, out bool isSilence, out string plainText))
            {
                currentState = returnState;
                statusFeedbackText = isSpanish
                    ? "La respuesta no pudo validarse. Puedes intentarlo de nuevo."
                    : "The response could not be validated. You may try again.";
                return;
            }

            var svc = PlayerProgressionService.Shared;
            if (svc == null)
            {
                currentState = returnState;
                return;
            }

            if (isDeparture)
            {
                if (string.Equals(proposal, "UNDECIDED", StringComparison.Ordinal))
                {
                    if (!svc.TryRecordRemanenciaHotelDepartureAcceptedTurn(expectedConversationId, expectedTurnId))
                    {
                        currentState = HotelNarrativeState.DepartureRequestReady;
                        statusFeedbackText = isSpanish
                            ? "No se pudo guardar la respuesta. Puedes intentarlo de nuevo."
                            : "Could not save the response. You may try again.";
                        return;
                    }
                    lastHotelWasSilent = isSilence;
                    lastHotelReplyText = isSilence ? string.Empty : plainText;
                    statusFeedbackText = string.Empty;
                    currentState = HotelNarrativeState.DepartureRequestReady;
                    return;
                }

                if (string.Equals(proposal, "RETAIN", StringComparison.Ordinal))
                {
                    if (!svc.TryRecordRemanenciaHotelDepartureRetain(expectedConversationId, expectedTurnId))
                    {
                        currentState = HotelNarrativeState.DepartureRequestReady;
                        statusFeedbackText = isSpanish
                            ? "No se pudo registrar el estado. Inténtalo de nuevo."
                            : "Could not record the state. Please try again.";
                        return;
                    }
                    lastHotelWasSilent = isSilence;
                    lastHotelReplyText = isSilence ? string.Empty : plainText;
                    statusFeedbackText = string.Empty;
                    isCallUiOpen = false;
                    // Return to HELD_AT_MONITOR WITHOUT replaying the one-shot 07.54 monitor retention sequence.
                    currentState = HotelNarrativeState.HeldAtMonitor;
                    return;
                }

                if (RemanenciaHotelDestinationRegistry.TryResolveProposalToDestination(proposal, out string _))
                {
                    if (!svc.TryIssueRemanenciaOriginExitPermit(expectedConversationId, expectedTurnId, out string _))
                    {
                        currentState = HotelNarrativeState.DepartureRequestReady;
                        statusFeedbackText = isSpanish
                            ? "No se pudo guardar la autorización. Inténtalo de nuevo."
                            : "Could not save the authorization. Please try again.";
                        return;
                    }
                    lastHotelWasSilent = isSilence;
                    lastHotelReplyText = isSilence ? string.Empty : plainText;
                    statusFeedbackText = string.Empty;
                    isCallUiOpen = false;
                    currentState = HotelNarrativeState.ExitReady;
                    SyncThresholdVisibility();
                    return;
                }

                // GRANT_OTHER_REMANENCIA or any unregistered destination: reject safely, NEVER convert to RETAIN.
                currentState = HotelNarrativeState.DepartureRequestReady;
                statusFeedbackText = isSpanish
                    ? "La línea se interrumpió temporalmente. Puedes intentarlo de nuevo."
                    : "The line was temporarily interrupted. You may try again.";
                return;
            }

            if (string.Equals(proposal, "UNDECIDED", StringComparison.Ordinal))
            {
                if (!svc.TryRecordRemanenciaHotelAcceptedTurn(expectedConversationId, expectedTurnId))
                {
                    currentState = HotelNarrativeState.CallAnswered;
                    statusFeedbackText = isSpanish
                        ? "No se pudo guardar la respuesta. Puedes intentarlo de nuevo."
                        : "Could not save the response. You may try again.";
                    return;
                }
                lastHotelWasSilent = isSilence;
                lastHotelReplyText = isSilence ? string.Empty : plainText;
                statusFeedbackText = string.Empty;
                currentState = HotelNarrativeState.CallAnswered;
                return;
            }

            if (string.Equals(proposal, "RETAIN", StringComparison.Ordinal))
            {
                if (!svc.TryRecordRemanenciaHotelRetain(expectedConversationId, expectedTurnId))
                {
                    currentState = HotelNarrativeState.CallAnswered;
                    statusFeedbackText = isSpanish
                        ? "No se pudo registrar el estado de la llamada. Inténtalo de nuevo."
                        : "Could not record the call state. Please try again.";
                    return;
                }
                lastHotelWasSilent = isSilence;
                lastHotelReplyText = isSilence ? string.Empty : plainText;
                statusFeedbackText = string.Empty;
                isCallUiOpen = false;
                BeginOneShotMonitorRetention();
                return;
            }

            // GRANT_ORIGIN / GRANT_OTHER_REMANENCIA are explicitly NOT supported during INITIAL_CALL.
            currentState = HotelNarrativeState.CallAnswered;
            statusFeedbackText = isSpanish
                ? "La línea se interrumpió temporalmente. Puedes intentarlo de nuevo."
                : "The line was temporarily interrupted. You may try again.";
        }

        private static void SyncThresholdVisibility()
        {
            var trigger = FindFirstObjectByType<World.RemanenciaThresholdOfTrustTrigger>();
            if (trigger != null)
            {
                trigger.SyncAuthorizationFromProgression();
            }
        }

        private static bool ValidateResponseEnvelope(
            RemanenciaHotelConversationResponseDto response,
            string expectedConversationId,
            string expectedTurnId,
            out string proposal,
            out bool isSilence,
            out string plainText)
        {
            proposal = null;
            isSilence = false;
            plainText = string.Empty;

            if (response == null || response.reply == null) return false;
            if (!string.Equals(response.contractVersion, ContractVersion, StringComparison.Ordinal)) return false;
            if (!string.Equals(response.conversationId, expectedConversationId, StringComparison.Ordinal)) return false;
            if (!string.Equals(response.turnId, expectedTurnId, StringComparison.Ordinal)) return false;

            string mode = response.reply.mode;
            if (string.Equals(mode, "SILENCE", StringComparison.Ordinal))
            {
                if (!string.IsNullOrEmpty(response.reply.text) && response.reply.text.Trim().Length > 0) return false;
                isSilence = true;
            }
            else if (string.Equals(mode, "SPEAK", StringComparison.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(response.reply.text)) return false;
                string trimmed = response.reply.text.Trim();
                if (trimmed.Length == 0 || trimmed.Length > MaxReplyLength) return false;
                if (MarkupTagRegex.IsMatch(trimmed)) return false;
                plainText = trimmed;
            }
            else
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(response.decisionProposal)) return false;
            proposal = response.decisionProposal.Trim();
            if (proposal != "UNDECIDED" &&
                proposal != "RETAIN" &&
                proposal != "GRANT_ORIGIN" &&
                proposal != "GRANT_OTHER_REMANENCIA")
            {
                return false;
            }
            return true;
        }

        private void BeginOneShotMonitorRetention()
        {
            currentState = HotelNarrativeState.RetentionSequence;
            if (retentionCoroutine != null)
            {
                StopCoroutine(retentionCoroutine);
            }
            retentionCoroutine = StartCoroutine(RunRetentionSequence());
        }

        private IEnumerator RunRetentionSequence()
        {
            isRetentionHoldActive = true;
            ResolveSurveillanceMonitor();

            if (surveillanceMonitor != null)
            {
                // Activates existing ORE-03 reveal with its preserved serialized configuration.
                surveillanceMonitor.BeginReveal();
            }

            float elapsed = 0f;
            while (elapsed < RetentionHoldDurationSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (surveillanceMonitor != null)
            {
                surveillanceMonitor.EndReveal();
                surveillanceMonitor.PowerOnBlankDisplay();
            }

            var svc = PlayerProgressionService.Shared;
            if (svc != null)
            {
                svc.TryCommitRemanenciaHotelHeldAtMonitor();
            }

            currentState = HotelNarrativeState.HeldAtMonitor;
            isRetentionHoldActive = false;
            retentionCoroutine = null;
        }

        private void EnsureStyles()
        {
            if (panelStyle != null) return;
            Texture2D bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0.05f, 0.06f, 0.07f, 0.94f));
            bg.Apply();

            panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = bg },
                padding = new RectOffset(18, 18, 16, 16)
            };
            headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                richText = false,
                normal = { textColor = new Color(0.86f, 0.90f, 0.88f) }
            };
            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                wordWrap = true,
                richText = false,
                normal = { textColor = new Color(0.80f, 0.84f, 0.82f) }
            };
            feedbackStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true,
                richText = false,
                normal = { textColor = new Color(0.92f, 0.72f, 0.42f) }
            };
            inputStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 13,
                richText = false
            };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                richText = false
            };
        }

        private void OnGUI()
        {
            if (!isCallUiOpen) return;
            EnsureStyles();

            float w = Mathf.Min(560f, Screen.width - 40f);
            float h = 260f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), GUIContent.none, panelStyle);
            string title = IsDeparturePhase
                ? (isSpanish ? "Solicitud de salida — Hotel de las Palomas" : "Departure Request — Hotel de las Palomas")
                : (isSpanish ? "Línea auxiliar — Hotel de las Palomas" : "Auxiliary Line — Hotel de las Palomas");
            GUI.Label(new Rect(x + 18f, y + 14f, w - 36f, 24f), title, headerStyle);

            string displayReply;
            if (lastHotelWasSilent)
            {
                displayReply = isSpanish ? "(Silencio en la línea.)" : "(Silence on the line.)";
            }
            else if (!string.IsNullOrEmpty(lastHotelReplyText))
            {
                displayReply = lastHotelReplyText;
            }
            else
            {
                displayReply = isSpanish ? "La línea está abierta." : "The line is open.";
            }

            GUI.Label(new Rect(x + 18f, y + 48f, w - 36f, 76f), displayReply, bodyStyle);

            if (!string.IsNullOrEmpty(statusFeedbackText))
            {
                GUI.Label(new Rect(x + 18f, y + 128f, w - 36f, 28f), statusFeedbackText, feedbackStyle);
            }

            bool prevEnabled = GUI.enabled;
            GUI.enabled = currentState == HotelNarrativeState.CallAnswered || currentState == HotelNarrativeState.DepartureRequestReady;
            draftMessage = GUI.TextField(new Rect(x + 18f, y + 162f, w - 36f, 28f), draftMessage, MaxPlayerMessageLength, inputStyle);

            if (GUI.Button(new Rect(x + 18f, y + 202f, 140f, 34f), isSpanish ? "Enviar" : "Send", buttonStyle))
            {
                SubmitPlayerMessage(draftMessage);
            }
            GUI.enabled = prevEnabled;

            if (GUI.Button(new Rect(x + w - 158f, y + 202f, 140f, 34f), isSpanish ? "Colgar" : "Hang Up", buttonStyle))
            {
                CloseCallUi();
            }
        }
    }
}
