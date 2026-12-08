using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace MyVirtualCommunity.Client.Remanencia
{
    public sealed class LaptopChatMessageEntry
    {
        public string Speaker { get; }
        public string Text { get; }

        public LaptopChatMessageEntry(string speaker, string text)
        {
            Speaker = speaker;
            Text = text ?? string.Empty;
        }
    }

    public sealed class LaptopSidebarItem
    {
        public string Id { get; }
        public string Title { get; }
        public string Kind { get; }

        public LaptopSidebarItem(string id, string title, string kind)
        {
            Id = id ?? string.Empty;
            Title = title ?? string.Empty;
            Kind = kind ?? string.Empty;
        }
    }

    /// <summary>
    /// Interactive conversational terminal attached to the physical 17.8-inch laptop display (07.42 / 07.42A / 07.42B).
    /// - Locked until <see cref="RemanenciaLaptopActivationController.IsScreenVisuallyIlluminated"/> is true.
    /// - Evaluates player-submitted text locally via <see cref="RemanenciaLaptopArticleVerifier"/> without
    ///   sending answers, article text, or hidden progression flags to the backend LLM character.
    /// - Records <see cref="ProgressionIds.ClueRemanenciaHotelNewspaperQr05"/> and unlocks the one-time
    ///   narrative memory fragment strictly when deterministic F1 + F3 + F_DATE verification succeeds.
    /// </summary>
    public sealed class RemanenciaLaptopChatController : MonoBehaviour
    {
        public const float MaxInteractionDistance = 2.60f;
        public const int MaxTransientMessages = 24;
        public const int MaxShadowPlayerMessages = 12;
        public const float SidebarWidthFraction = 0.22f;
        public const string DefaultShadowSourceId = "remanencia-tvazteca-hotel-cobalt-2024";

        private static readonly HashSet<string> AllowedShadowStatuses = new HashSet<string>(StringComparer.Ordinal)
        {
            "not_indicated",
            "source_access_indicated"
        };

        private static readonly HashSet<string> AllowedEvaluatorModes = new HashSet<string>(StringComparer.Ordinal)
        {
            "live",
            "mock",
            "custom"
        };

        private static readonly HashSet<string> AllowedShadowConceptsForDefaultSource = new HashSet<string>(StringComparer.Ordinal)
        {
            "hotel_cobalt60_rumor",
            "lack_of_official_support",
            "abandoned_since_1990s",
            "sold_2024_to_resume_project",
            "article_places_hotel_in_pronaf"
        };

        [Header("Scene References")]
        [SerializeField] private RemanenciaLaptopActivationController activationController;
        [SerializeField] private MeshRenderer displayScreenRenderer;

        [Header("Developer Diagnostics")]
        [Tooltip("When enabled, saves player-visible Camila transcripts locally as JSONL under Application.persistentDataPath/Remanencia/CamilaLogs/. Disable for release builds.")]
        [SerializeField] private bool enableLocalConversationLogging = true;

        private CamilaConversationTranscriptLogger transcriptLogger = new CamilaConversationTranscriptLogger();

        private readonly List<LaptopChatMessageEntry> sessionMessages = new List<LaptopChatMessageEntry>();
        private readonly List<LaptopSidebarItem> sidebarEntries = new List<LaptopSidebarItem>();
        private string conversationId = string.Empty;
        private int turnCounter;
        private string draftInput = string.Empty;
        private Vector2 scrollPosition = Vector2.zero;
        private Vector2 sidebarScrollPosition = Vector2.zero;
        private bool requestInFlight;
        private bool shadowEvaluationInFlight;
        private QueuedShadowEvaluation queuedShadowEvaluation;
        private readonly List<string> accumulatedShadowConcepts = new List<string>();
        private string accumulatedShadowStatus = "not_indicated";
        private bool hasValidatedLiveShadowPositive;
        private int highestCompletedShadowTurnNumber;

        private sealed class QueuedShadowEvaluation
        {
            public string ConversationId;
            public string TurnId;
            public int TurnNumber;
            public List<string> PlayerMessages;
            public ApiClient Client;
            public PlayerProgressionService Svc;
        }
        private string statusBanner = string.Empty;
        private bool isOfflineFallbackActive;
        private bool isChatOpen;
        private bool shouldFocusInputField;

        private Canvas worldSpaceMirrorCanvas;
        private Text worldSpaceMessagesText;

        private GUIStyle panelBgStyle;
        private GUIStyle sidebarBgStyle;
        private GUIStyle sidebarHeaderStyle;
        private GUIStyle dividerStyle;
        private GUIStyle headerStyle;
        private GUIStyle messageViewportStyle;
        private GUIStyle assistantCardStyle;
        private GUIStyle userCardStyle;
        private GUIStyle roleLabelStyle;
        private GUIStyle messageTextStyle;
        private GUIStyle inputFieldStyle;
        private GUIStyle placeholderStyle;
        private GUIStyle sendButtonStyle;
        private GUIStyle closeButtonStyle;
        private GUIStyle statusTextStyle;
        private readonly List<Texture2D> guiTextures = new List<Texture2D>();

        public Action<RemanenciaSourceEvidenceRequestDto, Action<RemanenciaSourceEvidenceResponseDto>, Action<string>> ShadowEvaluatorOverride { get; set; }
        public RemanenciaSourceEvidenceResponseDto LastValidatedShadowResponse { get; private set; }
        public string LastShadowFailureCategory { get; private set; } = string.Empty;
        public string AccumulatedShadowStatus => accumulatedShadowStatus;
        public bool HasValidatedLiveShadowPositive => hasValidatedLiveShadowPositive;
        public IReadOnlyList<string> AccumulatedShadowConcepts => accumulatedShadowConcepts;

        public RemanenciaLaptopActivationController ActivationController
        {
            get => activationController;
            set => activationController = value;
        }

        public MeshRenderer DisplayScreenRenderer
        {
            get => displayScreenRenderer;
            set => displayScreenRenderer = value;
        }

        public bool IsChatOpen => isChatOpen;
        public bool IsRequestInFlight => requestInFlight;
        public bool IsOfflineFallbackActive => isOfflineFallbackActive;
        public string StatusBanner => statusBanner;
        public string DraftInput { get => draftInput; set => draftInput = value ?? string.Empty; }
        public IReadOnlyList<LaptopChatMessageEntry> SessionMessages => sessionMessages;
        public IReadOnlyList<LaptopSidebarItem> SidebarEntries => sidebarEntries;
        public string ConversationId => conversationId;
        public bool EnableLocalConversationLogging { get => enableLocalConversationLogging; set => enableLocalConversationLogging = value; }
        public CamilaConversationTranscriptLogger TranscriptLogger
        {
            get => transcriptLogger;
            set => transcriptLogger = value ?? new CamilaConversationTranscriptLogger();
        }

        public static string GetSidebarHeaderText(bool isEs) => isEs ? "Historial" : "History";
        public static string GetAssistantDisplayName(bool isEs) => isEs ? "Camila IA" : "Camila AI";

        public static void ComputeSidebarAndMainRects(
            Rect innerRect,
            out Rect sidebarRect,
            out Rect dividerRect,
            out Rect mainRect)
        {
            float gap = 6f;
            float dividerW = 1f;
            float sidebarW = Mathf.Clamp(Mathf.Round(innerRect.width * SidebarWidthFraction), 92f, 210f);
            float mainX = innerRect.x + sidebarW + gap + dividerW + gap;
            float mainW = Mathf.Max(180f, innerRect.xMax - mainX);

            sidebarRect = new Rect(innerRect.x, innerRect.y, sidebarW, innerRect.height);
            dividerRect = new Rect(sidebarRect.xMax + gap, innerRect.y, dividerW, innerRect.height);
            mainRect = new Rect(mainX, innerRect.y, mainW, innerRect.height);
        }

        public bool CanInteract =>
            activationController != null && activationController.IsScreenVisuallyIlluminated;

        private void Awake()
        {
            if (activationController == null)
            {
                activationController = GetComponent<RemanenciaLaptopActivationController>();
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < guiTextures.Count; i++)
            {
                if (guiTextures[i] == null) continue;
                if (Application.isPlaying) Destroy(guiTextures[i]);
                else DestroyImmediate(guiTextures[i]);
            }
            guiTextures.Clear();
        }

        public Vector3 GetScreenWorldCenter()
        {
            return displayScreenRenderer != null
                ? displayScreenRenderer.transform.position
                : transform.position + Vector3.up * 0.90f;
        }

        public Vector3 GetScreenOutwardNormal()
        {
            // Laptop_DisplayScreen front face points along lidPivot's -Z; because DisplayScreen has a 180 deg Z roll
            // (preserving -Z normal), -displayScreenRenderer.transform.forward points outward toward the user.
            return displayScreenRenderer != null
                ? -displayScreenRenderer.transform.forward.normalized
                : -transform.forward.normalized;
        }

        public bool IsWithinInteractionRange(Vector3 playerPosition)
        {
            return Vector3.Distance(GetScreenWorldCenter(), playerPosition) <= MaxInteractionDistance;
        }

        public string GetPromptText(bool isEs)
        {
            return isEs
                ? "Presiona [E] — Usar terminal"
                : "Press [E] — Use Terminal";
        }

        public void GetFocusedCameraPose(out Vector3 targetWorldPos, out Quaternion targetWorldRot)
        {
            Vector3 center = GetScreenWorldCenter();
            Vector3 outward = GetScreenOutwardNormal();
            Vector3 upRef = displayScreenRenderer != null ? displayScreenRenderer.transform.up : Vector3.up;
            // Account for 180 deg Z roll so up points toward sky
            if (upRef.y < 0f) upRef = -upRef;

            targetWorldPos = center + outward * 0.46f + upRef * 0.015f;
            targetWorldRot = Quaternion.LookRotation((center - targetWorldPos).normalized, Vector3.up);
        }

        public bool OpenChat(bool isEs, PlayerProgressionService progression = null)
        {
            if (!CanInteract) return false;

            isChatOpen = true;
            shouldFocusInputField = true;
            if (string.IsNullOrEmpty(conversationId))
            {
                conversationId = "laptop-" + Guid.NewGuid().ToString("N").Substring(0, 12);
            }

            PlayerProgressionService svc = progression ?? PlayerProgressionService.Shared;
            if (svc != null)
            {
                svc.RecordRemanenciaLaptopConversationStarted(autoSave: true);
            }

            scrollPosition.y = float.MaxValue;
            RefreshWorldSpaceScreenMirror();
            return true;
        }

        public void StartNewConversation()
        {
            transcriptLogger.ResetSession();
            sessionMessages.Clear();
            conversationId = string.Empty;
            turnCounter = 0;
            draftInput = string.Empty;
            statusBanner = string.Empty;
            isOfflineFallbackActive = false;
            requestInFlight = false;
            shadowEvaluationInFlight = false;
            queuedShadowEvaluation = null;
            accumulatedShadowConcepts.Clear();
            accumulatedShadowStatus = "not_indicated";
            hasValidatedLiveShadowPositive = false;
            highestCompletedShadowTurnNumber = 0;
            LastValidatedShadowResponse = null;
            LastShadowFailureCategory = string.Empty;
            scrollPosition = Vector2.zero;
            RefreshWorldSpaceScreenMirror();
        }

        public void CloseChat()
        {
            isChatOpen = false;
            shouldFocusInputField = false;
            RefreshWorldSpaceScreenMirror();
        }

        public ArticleVerificationResult SubmitPlayerMessage(
            string rawMessage,
            bool isEs,
            PlayerProgressionService progression = null,
            ApiClient apiClientOverride = null,
            bool sendToBackend = true)
        {
            if (!CanInteract || requestInFlight) return null;
            if (string.IsNullOrWhiteSpace(rawMessage)) return null;

            string clean = rawMessage.Replace("\r\n", "\n").Trim();
            if (clean.Length == 0) return null;
            if (clean.Length > 1000) clean = clean.Substring(0, 1000);

            if (string.IsNullOrEmpty(conversationId))
            {
                conversationId = "laptop-" + Guid.NewGuid().ToString("N").Substring(0, 12);
            }

            AppendTransientMessage("player", clean);
            draftInput = string.Empty;
            scrollPosition.y = float.MaxValue;

            PlayerProgressionService svc = progression ?? PlayerProgressionService.Shared;
            List<string> priorFacts = svc != null ? svc.GetRemanenciaLaptopVerifiedFacts() : new List<string>();
            ArticleVerificationResult result = RemanenciaLaptopArticleVerifier.EvaluatePlayerMessage(clean, priorFacts);

            if (svc != null)
            {
                svc.RecordRemanenciaLaptopConversationStarted(autoSave: false);
                if (result.NewlyMatchedFacts.Count > 0)
                {
                    svc.RecordRemanenciaLaptopVerifiedFacts(result.NewlyMatchedFacts, autoSave: true);
                }
                if (result.IsThresholdMet)
                {
                    svc.TryCompleteRemanenciaNewspaperEvidenceFromVerifiedFacts(autoSave: true);
                }
                else if (svc.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05))
                {
                    // Existing 07.42 saves that already completed evidence unlock the memory fragment cleanly
                    svc.UnlockRemanenciaLaptopLegMemory(autoSave: true);
                }
            }

            string pendingMemory = (svc != null && svc.HasPendingRemanenciaLaptopLegMemory())
                ? ProgressionIds.MemoryFragmentReportedMissingLeg
                : string.Empty;

            turnCounter++;
            bool effectiveIsEs = DetectSpanishMessage(clean, isEs);
            string langCode = effectiveIsEs ? "es" : "en";
            string turnId = "turn-" + turnCounter + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            transcriptLogger.LogPlayerMessage(enableLocalConversationLogging, conversationId, turnId, turnCounter, langCode, clean);

            int capturedTurnNumber = turnCounter;
            if (ShadowEvaluatorOverride != null)
            {
                TryDispatchShadowSourceEvaluation(clean, conversationId, turnId, capturedTurnNumber, null, svc);
            }

            if (!sendToBackend)
            {
                isOfflineFallbackActive = true;
                statusBanner = effectiveIsEs ? "Modo local" : "Local mode";
                string offlineReply = BuildOfflineFallbackReply(clean, effectiveIsEs, pendingMemory);
                AppendTransientMessage("assistant", offlineReply);
                transcriptLogger.LogCamilaMessage(enableLocalConversationLogging, conversationId, turnId, turnCounter, langCode, offlineReply, "local_fallback");
                if (!string.IsNullOrEmpty(pendingMemory) && svc != null)
                {
                    svc.MarkRemanenciaLaptopLegMemoryDisclosed(autoSave: true);
                }
                scrollPosition.y = float.MaxValue;
                RefreshWorldSpaceScreenMirror();
                return result;
            }

            ApiClient client = apiClientOverride ?? FindFirstObjectByType<ApiClient>();
            if (client == null)
            {
                isOfflineFallbackActive = true;
                statusBanner = effectiveIsEs ? "Modo local" : "Local mode";
                string noClientReply = BuildOfflineFallbackReply(clean, effectiveIsEs, pendingMemory);
                AppendTransientMessage("assistant", noClientReply);
                transcriptLogger.LogCamilaMessage(enableLocalConversationLogging, conversationId, turnId, turnCounter, langCode, noClientReply, "local_fallback");
                if (!string.IsNullOrEmpty(pendingMemory) && svc != null)
                {
                    svc.MarkRemanenciaLaptopLegMemoryDisclosed(autoSave: true);
                }
                scrollPosition.y = float.MaxValue;
                RefreshWorldSpaceScreenMirror();
                return result;
            }

            bool newspaperClueCompleted = svc != null && svc.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05);
            string effectiveVerificationState = (newspaperClueCompleted || result.IsThresholdMet)
                ? "information_sufficient"
                : result.VerificationState;

            var requestDto = new RemanenciaLaptopConversationRequestDto
            {
                contractVersion = "1.0",
                conversationId = conversationId,
                turnId = turnId,
                language = langCode,
                message = clean,
                verificationState = effectiveVerificationState,
                memoryFragment = pendingMemory
            };

            requestInFlight = true;
            isOfflineFallbackActive = false;
            statusBanner = string.Empty;
            RefreshWorldSpaceScreenMirror();

            if (ShadowEvaluatorOverride == null)
            {
                TryDispatchShadowSourceEvaluation(clean, conversationId, turnId, capturedTurnNumber, client, svc);
            }

            client.ChatWithRemanenciaLaptop(
                requestDto,
                response =>
                {
                    requestInFlight = false;
                    string replyText = response?.reply?.text;
                    bool disclosedPendingMemory = false;
                    if (!string.IsNullOrWhiteSpace(replyText))
                    {
                        string trimmed = replyText.Trim();
                        if (!string.IsNullOrEmpty(pendingMemory))
                        {
                            if (response.memoryFragmentDisclosed)
                            {
                                disclosedPendingMemory = true;
                            }
                            else
                            {
                                string localizedDisclosure = GetLocalizedMissingLegDisclosure(effectiveIsEs);
                                if (!trimmed.Contains(localizedDisclosure))
                                {
                                    trimmed = $"{trimmed}\n\n{localizedDisclosure}";
                                }
                                disclosedPendingMemory = true;
                            }
                        }
                        AppendTransientMessage("assistant", trimmed);
                        transcriptLogger.LogCamilaMessage(enableLocalConversationLogging, conversationId, turnId, capturedTurnNumber, langCode, trimmed, "live_provider");
                    }
                    else
                    {
                        isOfflineFallbackActive = true;
                        statusBanner = effectiveIsEs ? "Respuesta local" : "Local fallback";
                        string emptyFallback = BuildOfflineFallbackReply(clean, effectiveIsEs, pendingMemory);
                        AppendTransientMessage("assistant", emptyFallback);
                        transcriptLogger.LogCamilaMessage(enableLocalConversationLogging, conversationId, turnId, capturedTurnNumber, langCode, emptyFallback, "local_fallback");
                        disclosedPendingMemory = !string.IsNullOrEmpty(pendingMemory);
                    }
                    if (disclosedPendingMemory && svc != null)
                    {
                        svc.MarkRemanenciaLaptopLegMemoryDisclosed(autoSave: true);
                    }
                    scrollPosition.y = float.MaxValue;
                    RefreshWorldSpaceScreenMirror();
                },
                _err =>
                {
                    requestInFlight = false;
                    isOfflineFallbackActive = true;
                    statusBanner = effectiveIsEs ? "Modo local" : "Local mode";
                    transcriptLogger.LogProviderDiagnostic(enableLocalConversationLogging, conversationId, turnId, capturedTurnNumber, langCode, "provider_unavailable");
                    string errFallback = BuildOfflineFallbackReply(clean, effectiveIsEs, pendingMemory);
                    AppendTransientMessage("assistant", errFallback);
                    transcriptLogger.LogCamilaMessage(enableLocalConversationLogging, conversationId, turnId, capturedTurnNumber, langCode, errFallback, "local_fallback");
                    if (!string.IsNullOrEmpty(pendingMemory) && svc != null)
                    {
                        svc.MarkRemanenciaLaptopLegMemoryDisclosed(autoSave: true);
                    }
                    scrollPosition.y = float.MaxValue;
                    RefreshWorldSpaceScreenMirror();
                });

            return result;
        }

        public void DrawAttachedChatOverlay(Camera viewCamera, bool isEs)
        {
            if (!isChatOpen) return;

            EnsureGuiStyles();
            Rect panelRect = ComputeAttachedScreenRect(viewCamera);

            // Handle Enter to send and Shift+Enter for newline before TextArea eats key
            Event ev = Event.current;
            bool submitPressed = false;
            if (ev != null && ev.type == EventType.KeyDown &&
                (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter))
            {
                if (!ev.shift)
                {
                    submitPressed = true;
                    ev.Use();
                }
            }

            GUI.Box(panelRect, GUIContent.none, panelBgStyle);

            float pad = Mathf.Clamp(panelRect.width * 0.022f, 8f, 12f);
            Rect inner = new Rect(
                panelRect.x + pad,
                panelRect.y + pad,
                panelRect.width - pad * 2f,
                panelRect.height - pad * 2f);

            ComputeSidebarAndMainRects(inner, out Rect sidebarRect, out Rect dividerRect, out Rect mainRect);

            // Left-side History sidebar (intentionally empty for 07.42B; future-compatible container)
            GUILayout.BeginArea(sidebarRect, sidebarBgStyle);
            GUILayout.Label(GetSidebarHeaderText(isEs), sidebarHeaderStyle);
            GUILayout.Space(4f);
            GUILayout.Box(GUIContent.none, dividerStyle, GUILayout.ExpandWidth(true), GUILayout.Height(1f));
            GUILayout.Space(4f);
            sidebarScrollPosition = GUILayout.BeginScrollView(sidebarScrollPosition, false, false, GUILayout.ExpandHeight(true));
            for (int i = 0; i < sidebarEntries.Count; i++)
            {
                GUILayout.Label(sidebarEntries[i].Title, statusTextStyle);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            // Subtle vertical divider separating sidebar and main conversation column
            GUI.Box(dividerRect, GUIContent.none, dividerStyle);

            // Right-side Main conversation column
            GUILayout.BeginArea(mainRect);

            // Restrained header bar
            GUILayout.BeginHorizontal(headerStyle, GUILayout.Height(30f));
            GUILayout.Label(
                "● " + GetAssistantDisplayName(isEs),
                roleLabelStyle);
            GUILayout.FlexibleSpace();
            if (!string.IsNullOrEmpty(statusBanner))
            {
                GUILayout.Label(statusBanner, statusTextStyle);
                GUILayout.Space(8f);
            }
            if (GUILayout.Button(isEs ? "Cerrar [Esc]" : "Close [Esc]", closeButtonStyle, GUILayout.Width(96f), GUILayout.Height(24f)))
            {
                CloseChat();
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
                return;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);

            // Scrollable message history (intentionally clean and empty before the first player message)
            scrollPosition = GUILayout.BeginScrollView(
                scrollPosition,
                false,
                true,
                GUI.skin.horizontalScrollbar,
                GUI.skin.verticalScrollbar,
                messageViewportStyle,
                GUILayout.ExpandHeight(true));
            for (int i = 0; i < sessionMessages.Count; i++)
            {
                LaptopChatMessageEntry entry = sessionMessages[i];
                bool isUser = entry.Speaker == "player";

                GUILayout.BeginHorizontal();
                if (isUser) GUILayout.Space(mainRect.width * 0.16f);

                GUILayout.BeginVertical(isUser ? userCardStyle : assistantCardStyle);
                GUILayout.Label(isUser ? (isEs ? "TÚ" : "YOU") : GetAssistantDisplayName(isEs), roleLabelStyle);
                GUILayout.Label(entry.Text, messageTextStyle);
                GUILayout.EndVertical();

                if (!isUser) GUILayout.Space(mainRect.width * 0.12f);
                GUILayout.EndHorizontal();
                GUILayout.Space(6f);
            }

            if (requestInFlight)
            {
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical(assistantCardStyle);
                GUILayout.Label(GetAssistantDisplayName(isEs), roleLabelStyle);
                GUILayout.Label(isEs ? "Procesando respuesta..." : "Thinking...", statusTextStyle);
                GUILayout.EndVertical();
                GUILayout.Space(mainRect.width * 0.25f);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();

            GUILayout.Space(6f);

            // Bottom composer bar
            GUILayout.BeginHorizontal(GUILayout.Height(52f));
            GUI.SetNextControlName("RemanenciaLaptopChatInput");
            GUI.enabled = !requestInFlight;
            draftInput = GUILayout.TextArea(draftInput, 1000, inputFieldStyle, GUILayout.ExpandWidth(true), GUILayout.Height(48f));
            Rect inputRect = GUILayoutUtility.GetLastRect();
            if (string.IsNullOrEmpty(draftInput) && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                GUI.Label(inputRect, isEs ? "Escribe un mensaje..." : "Write a message...", placeholderStyle);
            }
            GUI.enabled = true;

            if (shouldFocusInputField)
            {
                GUI.FocusControl("RemanenciaLaptopChatInput");
                shouldFocusInputField = false;
            }

            GUILayout.Space(6f);
            GUI.enabled = !requestInFlight && !string.IsNullOrWhiteSpace(draftInput);
            if (GUILayout.Button(isEs ? "Enviar" : "Send", sendButtonStyle, GUILayout.Width(84f), GUILayout.Height(48f)))
            {
                submitPressed = true;
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.EndArea();

            if (submitPressed && !requestInFlight && !string.IsNullOrWhiteSpace(draftInput))
            {
                SubmitPlayerMessage(draftInput, isEs);
                shouldFocusInputField = true;
            }
        }

        private Rect ComputeAttachedScreenRect(Camera viewCamera)
        {
            if (viewCamera != null && displayScreenRenderer != null)
            {
                Transform t = displayScreenRenderer.transform;
                // DisplayScreen local quad bounds [-0.5..0.5] in X and Y, at front face Z = -0.5
                Vector3[] corners =
                {
                    t.TransformPoint(new Vector3(-0.5f, -0.5f, -0.5f)),
                    t.TransformPoint(new Vector3( 0.5f, -0.5f, -0.5f)),
                    t.TransformPoint(new Vector3(-0.5f,  0.5f, -0.5f)),
                    t.TransformPoint(new Vector3( 0.5f,  0.5f, -0.5f))
                };

                float minX = float.MaxValue, minY = float.MaxValue;
                float maxX = float.MinValue, maxY = float.MinValue;
                bool allInFront = true;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 sp = viewCamera.WorldToScreenPoint(corners[i]);
                    if (sp.z <= 0.05f) { allInFront = false; break; }
                    float guiY = Screen.height - sp.y;
                    if (sp.x < minX) minX = sp.x;
                    if (guiY < minY) minY = guiY;
                    if (sp.x > maxX) maxX = sp.x;
                    if (guiY > maxY) maxY = guiY;
                }

                if (allInFront)
                {
                    float w = maxX - minX;
                    float h = maxY - minY;
                    if (w >= 260f && h >= 180f)
                    {
                        float x = Mathf.Clamp(minX, 12f, Mathf.Max(12f, Screen.width - w - 12f));
                        float y = Mathf.Clamp(minY, 12f, Mathf.Max(12f, Screen.height - h - 12f));
                        return new Rect(x, y, Mathf.Min(w, Screen.width - 24f), Mathf.Min(h, Screen.height - 24f));
                    }
                }
            }

            float fw = Mathf.Clamp(Screen.width * 0.62f, 440f, 760f);
            float fh = fw / 1.6f;
            return new Rect((Screen.width - fw) * 0.5f, (Screen.height - fh) * 0.5f, fw, fh);
        }

        private void RefreshWorldSpaceScreenMirror()
        {
            // Keep the fixed idle laptop screen displaying the OS wallpaper/screensaver
            // whenever the player is not actively interacting with the chat overlay.
            if (worldSpaceMirrorCanvas != null)
            {
                worldSpaceMirrorCanvas.gameObject.SetActive(false);
            }
            if (worldSpaceMessagesText != null)
            {
                worldSpaceMessagesText.text = string.Empty;
            }
        }

        private void AppendTransientMessage(string speaker, string text)
        {
            sessionMessages.Add(new LaptopChatMessageEntry(speaker, text));
            while (sessionMessages.Count > MaxTransientMessages)
            {
                sessionMessages.RemoveAt(0);
            }
        }

        public static bool DetectSpanishMessage(string message, bool fallbackIsEs)
        {
            if (string.IsNullOrWhiteSpace(message)) return fallbackIsEs;
            string lower = message.ToLowerInvariant();
            if (Regex.IsMatch(lower, @"[áéíóúñ¿¡]|\b(hola|estoy|tengo|puedo|pero|para|como|donde|porque|algo|aqui|cerca|buenas|buenos|dias|tardes|noches|periodico|nota|articulo|codigo|fecha|escan|gracias|no\s+se|salir|salida|puerta|sellada|internet|enlace|llamas|nombre|cobalto|un\s+hotel|del\s+hotel|el\s+hotel|habla|menciona|encontre|viejo|leyenda|rumor|dice|dicen|creo|parecer|sobre|esta|este|unos|unas|que|con|del|una|hay|pierna)\b"))
            {
                return true;
            }
            if (Regex.IsMatch(lower, @"\b(hello|hi|hey|good\s+(?:morning|afternoon|evening)|i\s+am|i'm|the\s+hotel|this\s+hotel|newspaper|article|found|date|published|scan|scanned|later|no\s+thanks|leave|exit|door|sealed|internet|link|what\s+is|what's|who\s+are\s+you|suggest|about|property|changed\s+hands)\b"))
            {
                return false;
            }
            return fallbackIsEs;
        }

        public static string GetLocalizedMissingLegDisclosure(bool isEs)
        {
            return isEs
                ? "Ahora que tengo algunas referencias más concretas del Hotel, quise revisar unos registros que conservo. Encontré una mención bastante imprecisa a un accidente que podría estar relacionado con ese lugar: según ese relato, una persona habría perdido una pierna. No hay nada que permita confirmarlo ni saber exactamente dónde, cuándo o cómo ocurrió; circula casi como una leyenda urbana, aunque si sigues recorriendo el edificio quizá valga la pena fijarte bien en lo que haya quedado por ahí."
                : "Now that I have a bit more context about the Hotel, I looked through some records I keep. I found a rather vague mention of an accident that might relate to that place: according to that account, someone may have lost a leg. There is nothing to confirm it reliably or clarify where, when, or how it happened; it reads almost like an urban legend, though if you keep looking around the building it might be worth paying close attention to whatever was left behind.";
        }

        public static string ClassifyShadowFailureCategory(string errorMessage)
        {
            if (string.IsNullOrWhiteSpace(errorMessage)) return "evaluator_unavailable";
            string lower = errorMessage.ToLowerInvariant();
            if (lower.Contains("timeout") || lower.Contains("timed out")) return "timeout";
            if (lower.Contains("connection failed") || lower.Contains("cannot connect")) return "connection_error";
            if (lower.Contains("http 400") || lower.Contains("(400)")) return "http_400";
            if (lower.Contains("http 404") || lower.Contains("(404)")) return "http_404";
            if (lower.Contains("http 502") || lower.Contains("(502)")) return "http_502";
            if (lower.Contains("http 503") || lower.Contains("(503)")) return "http_503";
            if (lower.Contains("parse json") || lower.Contains("empty response") || lower.Contains("invalid_dto")) return "invalid_dto";
            if (lower.Contains("unavailable")) return "evaluator_unavailable";
            return "unknown_error";
        }

        public static bool ShouldActivateShadowSourceEvaluation(string playerMessage)
        {
            // 07.45: lexical trigger requirement removed; evaluate from the first non-empty player message.
            return !string.IsNullOrWhiteSpace(playerMessage);
        }

        public List<string> ExtractActivePlayerMessagesForShadow(int maxMessages = MaxShadowPlayerMessages)
        {
            int cap = Mathf.Clamp(maxMessages, 1, MaxShadowPlayerMessages);
            var playerOnly = new List<string>();
            for (int i = 0; i < sessionMessages.Count; i++)
            {
                LaptopChatMessageEntry entry = sessionMessages[i];
                if (entry != null && entry.Speaker == "player" && !string.IsNullOrWhiteSpace(entry.Text))
                {
                    playerOnly.Add(entry.Text);
                }
            }
            if (playerOnly.Count > cap)
            {
                playerOnly.RemoveRange(0, playerOnly.Count - cap);
            }
            return playerOnly;
        }

        public static bool ValidateShadowEvidenceResponse(
            RemanenciaSourceEvidenceResponseDto response,
            string expectedConversationId,
            string expectedTurnId,
            string expectedSourceId,
            IReadOnlyList<string> submittedPlayerMessages,
            bool hasPriorPositiveState = false,
            IReadOnlyCollection<string> priorAcceptedConcepts = null)
        {
            if (response == null) return false;
            if (!string.Equals(response.contractVersion, "1.0", StringComparison.Ordinal)) return false;
            if (!string.Equals(response.conversationId, expectedConversationId, StringComparison.Ordinal)) return false;
            if (!string.Equals(response.turnId, expectedTurnId, StringComparison.Ordinal)) return false;
            if (!string.Equals(response.sourceId, expectedSourceId, StringComparison.Ordinal)) return false;
            if (string.IsNullOrEmpty(response.status) || !AllowedShadowStatuses.Contains(response.status)) return false;
            if (string.IsNullOrEmpty(response.evaluatorMode) || !AllowedEvaluatorModes.Contains(response.evaluatorMode))
                return false;
            if (response.newlySupportedConcepts == null || response.accumulatedSupportedConcepts == null)
                return false;

            var priorSet = new HashSet<string>(StringComparer.Ordinal);
            if (priorAcceptedConcepts != null)
            {
                foreach (string priorId in priorAcceptedConcepts)
                {
                    if (!string.IsNullOrEmpty(priorId))
                    {
                        priorSet.Add(priorId);
                    }
                }
            }

            // 1. Validate all validatedEvidence concept entries and verbatim quotes
            var evidenceSupportedConcepts = new HashSet<string>(StringComparer.Ordinal);
            if (response.validatedEvidence != null)
            {
                for (int i = 0; i < response.validatedEvidence.Length; i++)
                {
                    RemanenciaSupportedConceptDto concept = response.validatedEvidence[i];
                    if (concept == null ||
                        string.IsNullOrEmpty(concept.conceptId) ||
                        !AllowedShadowConceptsForDefaultSource.Contains(concept.conceptId) ||
                        !evidenceSupportedConcepts.Add(concept.conceptId))
                    {
                        return false;
                    }
                    if (concept.evidence == null || concept.evidence.Length == 0)
                        return false;
                    for (int j = 0; j < concept.evidence.Length; j++)
                    {
                        RemanenciaSourceEvidenceExcerptDto excerpt = concept.evidence[j];
                        if (excerpt == null ||
                            excerpt.messageIndex < 0 ||
                            submittedPlayerMessages == null ||
                            excerpt.messageIndex >= submittedPlayerMessages.Count ||
                            string.IsNullOrEmpty(excerpt.quote) ||
                            submittedPlayerMessages[excerpt.messageIndex] == null ||
                            submittedPlayerMessages[excerpt.messageIndex].IndexOf(excerpt.quote, StringComparison.Ordinal) < 0)
                        {
                            return false;
                        }
                    }
                }
            }

            // 2. Every newlySupportedConcepts ID must be valid, unique, backed by validatedEvidence,
            // and must not re-classify a concept already accepted in priorSet.
            var newlySet = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < response.newlySupportedConcepts.Length; i++)
            {
                string cid = response.newlySupportedConcepts[i];
                if (string.IsNullOrEmpty(cid) ||
                    !AllowedShadowConceptsForDefaultSource.Contains(cid) ||
                    !newlySet.Add(cid) ||
                    !evidenceSupportedConcepts.Contains(cid) ||
                    priorSet.Contains(cid))
                {
                    return false;
                }
            }

            // 3. Every accumulatedSupportedConcepts ID must be valid, unique, and backed by prior state or current evidence
            var accumulatedSet = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < response.accumulatedSupportedConcepts.Length; i++)
            {
                string cid = response.accumulatedSupportedConcepts[i];
                if (string.IsNullOrEmpty(cid) ||
                    !AllowedShadowConceptsForDefaultSource.Contains(cid) ||
                    !accumulatedSet.Add(cid))
                {
                    return false;
                }
                if (!priorSet.Contains(cid) && !evidenceSupportedConcepts.Contains(cid))
                {
                    return false;
                }
            }

            // Ensure evidence-backed, newly-supported, and prior concepts are all represented in accumulatedSet
            foreach (string evId in evidenceSupportedConcepts)
            {
                if (!accumulatedSet.Contains(evId)) return false;
            }
            foreach (string newId in newlySet)
            {
                if (!accumulatedSet.Contains(newId)) return false;
            }
            foreach (string priorId in priorSet)
            {
                if (!accumulatedSet.Contains(priorId)) return false;
            }

            // 4. Status consistency rules
            if (string.Equals(response.status, "not_indicated", StringComparison.Ordinal))
            {
                if (hasPriorPositiveState || priorSet.Count > 0) return false;
                if (evidenceSupportedConcepts.Count > 0 || newlySet.Count > 0 || accumulatedSet.Count > 0)
                    return false;
                return true;
            }

            // status == "source_access_indicated"
            if (!hasPriorPositiveState)
            {
                // Rule A: Initial positive transition MUST include validated evidence for at least one qualifying concept
                if (evidenceSupportedConcepts.Count == 0 || accumulatedSet.Count == 0) return false;
            }
            else
            {
                // Subsequent positive response may omit old evidence when rolling window moved past it,
                // provided prior positive state already holds valid accepted concepts.
                if (priorSet.Count == 0 && evidenceSupportedConcepts.Count == 0) return false;
                if (accumulatedSet.Count == 0) return false;
            }

            return true;
        }

        private void TryDispatchShadowSourceEvaluation(
            string latestPlayerMessage,
            string expectedConversationId,
            string expectedTurnId,
            int capturedTurnNumber,
            ApiClient client,
            PlayerProgressionService svc)
        {
            if (svc != null && svc.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05))
            {
                queuedShadowEvaluation = null;
                transcriptLogger.LogSourceEvidenceShadowSkipped(
                    enableLocalConversationLogging,
                    expectedConversationId,
                    expectedTurnId,
                    capturedTurnNumber,
                    DefaultShadowSourceId);
                return;
            }
            if (!ShouldActivateShadowSourceEvaluation(latestPlayerMessage))
            {
                return;
            }

            List<string> playerMessages = ExtractActivePlayerMessagesForShadow(MaxShadowPlayerMessages);
            if (playerMessages.Count == 0) return;

            if (shadowEvaluationInFlight)
            {
                queuedShadowEvaluation = new QueuedShadowEvaluation
                {
                    ConversationId = expectedConversationId,
                    TurnId = expectedTurnId,
                    TurnNumber = capturedTurnNumber,
                    PlayerMessages = playerMessages,
                    Client = client,
                    Svc = svc
                };
                return;
            }

            ExecuteShadowEvaluation(
                expectedConversationId,
                expectedTurnId,
                capturedTurnNumber,
                playerMessages,
                client,
                svc);
        }

        private void ExecuteShadowEvaluation(
            string expectedConversationId,
            string expectedTurnId,
            int capturedTurnNumber,
            List<string> playerMessages,
            ApiClient client,
            PlayerProgressionService svc)
        {
            if (svc != null && svc.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05))
            {
                queuedShadowEvaluation = null;
                shadowEvaluationInFlight = false;
                transcriptLogger.LogSourceEvidenceShadowSkipped(
                    enableLocalConversationLogging,
                    expectedConversationId,
                    expectedTurnId,
                    capturedTurnNumber,
                    DefaultShadowSourceId);
                return;
            }

            var shadowReq = new RemanenciaSourceEvidenceRequestDto
            {
                contractVersion = "1.0",
                conversationId = expectedConversationId,
                turnId = expectedTurnId,
                sourceId = DefaultShadowSourceId,
                playerMessages = playerMessages.ToArray()
            };

            shadowEvaluationInFlight = true;
            transcriptLogger.LogSourceEvidenceShadowDispatched(
                enableLocalConversationLogging,
                expectedConversationId,
                expectedTurnId,
                capturedTurnNumber,
                DefaultShadowSourceId);

            Action drainQueued = () =>
            {
                QueuedShadowEvaluation next = queuedShadowEvaluation;
                queuedShadowEvaluation = null;
                if (next == null) return;
                if (!string.Equals(conversationId, next.ConversationId, StringComparison.Ordinal)) return;
                if (next.Svc != null && next.Svc.HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05))
                {
                    return;
                }
                ExecuteShadowEvaluation(
                    next.ConversationId,
                    next.TurnId,
                    next.TurnNumber,
                    next.PlayerMessages,
                    next.Client,
                    next.Svc);
            };

            Action<RemanenciaSourceEvidenceResponseDto> onSuccess = response =>
            {
                if (!string.Equals(conversationId, expectedConversationId, StringComparison.Ordinal))
                {
                    transcriptLogger.LogSourceEvidenceShadowIgnored(
                        enableLocalConversationLogging,
                        expectedConversationId,
                        expectedTurnId,
                        capturedTurnNumber,
                        DefaultShadowSourceId,
                        "obsolete_conversation");
                    return;
                }

                shadowEvaluationInFlight = false;

                if (capturedTurnNumber < highestCompletedShadowTurnNumber)
                {
                    transcriptLogger.LogSourceEvidenceShadowIgnored(
                        enableLocalConversationLogging,
                        expectedConversationId,
                        expectedTurnId,
                        capturedTurnNumber,
                        DefaultShadowSourceId,
                        "out_of_order_turn");
                    drainQueued();
                    return;
                }

                bool hasPriorPositive = string.Equals(accumulatedShadowStatus, "source_access_indicated", StringComparison.Ordinal);
                if (!ValidateShadowEvidenceResponse(
                    response,
                    expectedConversationId,
                    expectedTurnId,
                    DefaultShadowSourceId,
                    playerMessages,
                    hasPriorPositive,
                    accumulatedShadowConcepts))
                {
                    highestCompletedShadowTurnNumber = Math.Max(highestCompletedShadowTurnNumber, capturedTurnNumber);
                    LastShadowFailureCategory = "invalid_shadow_response";
                    transcriptLogger.LogSourceEvidenceShadowFailure(
                        enableLocalConversationLogging,
                        expectedConversationId,
                        expectedTurnId,
                        capturedTurnNumber,
                        DefaultShadowSourceId,
                        "invalid_shadow_response",
                        accumulatedShadowStatus,
                        accumulatedShadowConcepts.ToArray(),
                        response?.evaluatorMode,
                        "evaluation_rejected");
                    drainQueued();
                    return;
                }

                highestCompletedShadowTurnNumber = Math.Max(highestCompletedShadowTurnNumber, capturedTurnNumber);

                if (response.accumulatedSupportedConcepts != null)
                {
                    for (int i = 0; i < response.accumulatedSupportedConcepts.Length; i++)
                    {
                        string cid = response.accumulatedSupportedConcepts[i];
                        if (!string.IsNullOrEmpty(cid) && !accumulatedShadowConcepts.Contains(cid))
                        {
                            accumulatedShadowConcepts.Add(cid);
                        }
                    }
                }
                if (response.newlySupportedConcepts != null)
                {
                    for (int i = 0; i < response.newlySupportedConcepts.Length; i++)
                    {
                        string cid = response.newlySupportedConcepts[i];
                        if (!string.IsNullOrEmpty(cid) && !accumulatedShadowConcepts.Contains(cid))
                        {
                            accumulatedShadowConcepts.Add(cid);
                        }
                    }
                }
                if (string.Equals(response.status, "source_access_indicated", StringComparison.Ordinal) ||
                    accumulatedShadowConcepts.Count > 0)
                {
                    accumulatedShadowStatus = "source_access_indicated";
                }

                bool hasCurrentValidatedEvidence = response.validatedEvidence != null && response.validatedEvidence.Length > 0;
                if (string.Equals(response.status, "source_access_indicated", StringComparison.Ordinal) &&
                    string.Equals(response.evaluatorMode, "live", StringComparison.Ordinal) &&
                    hasCurrentValidatedEvidence)
                {
                    hasValidatedLiveShadowPositive = true;
                }

                string progressionOutcome = string.Equals(accumulatedShadowStatus, "source_access_indicated", StringComparison.Ordinal)
                    ? "diagnostic_only"
                    : "none";

                if (hasValidatedLiveShadowPositive && svc != null)
                {
                    bool mutated = svc.TryCompleteRemanenciaNewspaperEvidenceFromSemanticSourceAccess(autoSave: true);
                    progressionOutcome = mutated ? "completed" : "already_completed";
                }

                LastValidatedShadowResponse = response;
                LastShadowFailureCategory = string.Empty;
                transcriptLogger.LogSourceEvidenceShadowResult(
                    enableLocalConversationLogging,
                    expectedConversationId,
                    expectedTurnId,
                    capturedTurnNumber,
                    DefaultShadowSourceId,
                    accumulatedShadowStatus,
                    response.newlySupportedConcepts,
                    accumulatedShadowConcepts.ToArray(),
                    accumulatedShadowStatus,
                    response.evaluatorMode,
                    progressionOutcome);

                drainQueued();
            };

            Action<string> onError = err =>
            {
                if (!string.Equals(conversationId, expectedConversationId, StringComparison.Ordinal))
                {
                    transcriptLogger.LogSourceEvidenceShadowIgnored(
                        enableLocalConversationLogging,
                        expectedConversationId,
                        expectedTurnId,
                        capturedTurnNumber,
                        DefaultShadowSourceId,
                        "obsolete_conversation");
                    return;
                }

                shadowEvaluationInFlight = false;

                if (capturedTurnNumber < highestCompletedShadowTurnNumber)
                {
                    transcriptLogger.LogSourceEvidenceShadowIgnored(
                        enableLocalConversationLogging,
                        expectedConversationId,
                        expectedTurnId,
                        capturedTurnNumber,
                        DefaultShadowSourceId,
                        "out_of_order_turn");
                    drainQueued();
                    return;
                }

                highestCompletedShadowTurnNumber = Math.Max(highestCompletedShadowTurnNumber, capturedTurnNumber);
                string failureCategory = ClassifyShadowFailureCategory(err);
                LastShadowFailureCategory = failureCategory;
                transcriptLogger.LogSourceEvidenceShadowFailure(
                    enableLocalConversationLogging,
                    expectedConversationId,
                    expectedTurnId,
                    capturedTurnNumber,
                    DefaultShadowSourceId,
                    failureCategory,
                    accumulatedShadowStatus,
                    accumulatedShadowConcepts.ToArray(),
                    "unknown",
                    "evaluation_failed");

                drainQueued();
            };

            if (ShadowEvaluatorOverride != null)
            {
                ShadowEvaluatorOverride(shadowReq, onSuccess, onError);
            }
            else if (client != null)
            {
                client.EvaluateRemanenciaSourceEvidence(shadowReq, onSuccess, onError);
            }
            else
            {
                shadowEvaluationInFlight = false;
            }
        }

        private string BuildOfflineFallbackReply(string playerMsg, bool isEs, string pendingMemoryFragment)
        {
            bool replyEs = DetectSpanishMessage(playerMsg, isEs);

            if (pendingMemoryFragment == ProgressionIds.MemoryFragmentReportedMissingLeg)
            {
                return GetLocalizedMissingLegDisclosure(replyEs);
            }

            string lower = playerMsg.ToLowerInvariant();
            bool notScannedYet = Regex.IsMatch(lower, @"\b(not\s+scan(?:ned)?|haven'?t\s+scan(?:ned)?|no\s+(?:lo\s+|la\s+)?(?:he\s+)?escan|sin\s+escan|a[uú]n\s+no)\b");
            bool mentionsQr = Regex.IsMatch(lower, @"\b(qr|bidimensional)\b");
            bool mentionsArticle = !notScannedYet && Regex.IsMatch(lower, @"\b(escan|scanned|opened|abrio|abrió|nota|art[ií]culo|article|report|reportaje)\b");
            bool mentionsNewspaper = Regex.IsMatch(lower, @"\b(peri[oó]dico|diario|newspaper|paper|umbral)\b");
            bool asksAboutInternet = Regex.IsMatch(lower, @"\b(internet|navegar|buscar\s+en\s+l[ií]nea|puedes\s+ver\s+el\s+enlace|browse|open\s+links?|check\s+online|web\s+access)\b");
            bool asksName = Regex.IsMatch(lower, @"\b(c[oó]mo\s+te\s+llamas|cu[aá]l\s+es\s+tu\s+nombre|qui[eé]n\s+eres|what\s+is\s+your\s+name|what's\s+your\s+name|who\s+are\s+you)\b");
            bool mentionsSealedOrDoor = Regex.IsMatch(lower, @"\b(puerta|sellada|cerrada|sealed|locked|door|bloqueada|entrance)\b");
            bool mentionsHotelOrLeaving = Regex.IsMatch(lower, @"\b(?:hotel\b|salir\s+de\s+aqu[ií](?!\w)|quiero\s+salir\b|ay[uú]dame\s+a\s+salir\b|salida\b|get\s+out\b|leave\s+this\s+place\b|exit\b)");
            bool declines = Regex.IsMatch(lower, @"\b(no quiero|despu[eé]s|luego|later|bye|goodbye|decline|no recuerdo)\b");
            bool isGreeting = Regex.IsMatch(lower, @"\b(hola|buenas|buenos\s+d[ií]as|buenas\s+tardes|buenas\s+noches|hello|hi|hey|good\s+(?:morning|afternoon|evening))\b");

            if (asksName)
            {
                return replyEs ? "Me llamo Camila." : "My name is Camila.";
            }

            if (declines)
            {
                return replyEs
                    ? "Está bien, no pasa nada. Podemos retomarlo en otro momento si quieres."
                    : "That is completely fine. We can pick this back up anytime you want.";
            }

            if (asksAboutInternet)
            {
                return replyEs
                    ? "No tengo forma de consultar páginas o enlaces externos directamente, así que solo puedo ayudarte con lo que tú compartas aquí."
                    : "I cannot browse external pages or verify live links directly, so I can only work with what you share with me.";
            }

            if (mentionsQr && !mentionsArticle)
            {
                return replyEs
                    ? "¿En serio? ¿A dónde lleva ese código?"
                    : "Really? Where does it lead?";
            }

            if (mentionsArticle)
            {
                bool alreadyAskedDate = false;
                for (int i = 0; i < sessionMessages.Count; i++)
                {
                    if (sessionMessages[i].Speaker == "assistant" &&
                        (sessionMessages[i].Text.IndexOf("fecha", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         sessionMessages[i].Text.IndexOf("publication date", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        alreadyAskedDate = true;
                        break;
                    }
                }

                if (!alreadyAskedDate)
                {
                    return replyEs
                        ? "¿Qué dice exactamente esa nota? Si aparece la fecha de publicación o los detalles principales, cuéntame y lo revisamos."
                        : "What does that report actually say? If you share the main details and the publication date shown on it, we can look through them together.";
                }

                return replyEs
                    ? "Gracias por compartirlo. ¿Menciona algún nombre, el lugar que describe o si el tema aparece confirmado o solo como rumor?"
                    : "Thank you for sharing that. Does it mention a specific name, the place it describes, or whether the claim is confirmed or treated as a rumor?";
            }

            if (mentionsNewspaper)
            {
                return replyEs
                    ? "Qué interesante. ¿Qué fue lo que te llamó la atención en ese periódico?"
                    : "Interesting. What caught your attention in it?";
            }

            if (mentionsSealedOrDoor)
            {
                return replyEs
                    ? "Entiendo que la entrada está sellada. Si quieres, podemos repasar lo que ya encontraste o leíste para ver si algún detalle encaja."
                    : "I understand the entrance is sealed. If you want, we can go over what you have already found or read to see whether any detail connects.";
            }

            if (mentionsHotelOrLeaving)
            {
                return replyEs
                    ? "Entiendo que quieres encontrar la manera de salir. Podemos ordenar la información que ya tienes y ver qué detalles podrían estar relacionados."
                    : "I understand you want to find a way out. We can organize the information you already have and see which details might connect.";
            }

            if (isGreeting)
            {
                return replyEs
                    ? "¡Hola! ¿Cómo estás? ¿En qué puedo ayudarte?"
                    : "Hello! How are you doing? How can I help you?";
            }

            return replyEs
                ? "Cuéntame qué has encontrado hasta ahora. Podemos intentar darle sentido juntos."
                : "Tell me what you have found so far. We can try to make sense of it together.";
        }

        private void EnsureGuiStyles()
        {
            if (panelBgStyle != null) return;

            panelBgStyle = MakeBoxStyle(new Color(0.063f, 0.078f, 0.102f, 0.96f), 4);
            sidebarBgStyle = MakeBoxStyle(new Color(0.043f, 0.055f, 0.074f, 1f), 6);
            dividerStyle = MakeBoxStyle(new Color(0.18f, 0.23f, 0.30f, 0.85f), 0);
            sidebarHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.68f, 0.76f, 0.84f, 1f) }
            };
            headerStyle = MakeBoxStyle(new Color(0.086f, 0.110f, 0.145f, 1f), 4);
            messageViewportStyle = MakeBoxStyle(new Color(0.047f, 0.060f, 0.080f, 1f), 8);
            assistantCardStyle = MakeBoxStyle(new Color(0.106f, 0.137f, 0.184f, 1f), 8);
            userCardStyle = MakeBoxStyle(new Color(0.141f, 0.220f, 0.302f, 1f), 8);

            roleLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.31f, 0.65f, 0.77f, 1f) }
            };
            messageTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                wordWrap = true,
                normal = { textColor = new Color(0.91f, 0.94f, 0.97f, 1f) }
            };
            statusTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Italic,
                normal = { textColor = new Color(0.62f, 0.71f, 0.80f, 1f) }
            };

            inputFieldStyle = MakeBoxStyle(new Color(0.055f, 0.071f, 0.094f, 1f), 6);
            inputFieldStyle.fontSize = 13;
            inputFieldStyle.wordWrap = true;
            inputFieldStyle.normal.textColor = new Color(0.92f, 0.95f, 0.98f, 1f);
            inputFieldStyle.focused.textColor = inputFieldStyle.normal.textColor;

            placeholderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                padding = new RectOffset(8, 6, 8, 6),
                normal = { textColor = new Color(0.50f, 0.58f, 0.67f, 0.85f) }
            };

            sendButtonStyle = MakeBoxStyle(new Color(0.23f, 0.43f, 0.55f, 1f), 6);
            sendButtonStyle.alignment = TextAnchor.MiddleCenter;
            sendButtonStyle.fontStyle = FontStyle.Bold;
            sendButtonStyle.fontSize = 12;
            sendButtonStyle.normal.textColor = Color.white;

            closeButtonStyle = MakeBoxStyle(new Color(0.16f, 0.20f, 0.27f, 1f), 4);
            closeButtonStyle.alignment = TextAnchor.MiddleCenter;
            closeButtonStyle.fontSize = 11;
            closeButtonStyle.normal.textColor = new Color(0.84f, 0.88f, 0.93f, 1f);
        }

        private GUIStyle MakeBoxStyle(Color bg, int padding)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, bg);
            tex.Apply();
            guiTextures.Add(tex);
            return new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(padding, padding, padding, padding),
                normal = { background = tex, textColor = Color.white },
                hover = { background = tex, textColor = Color.white },
                active = { background = tex, textColor = Color.white },
                focused = { background = tex, textColor = Color.white }
            };
        }
    }
}
