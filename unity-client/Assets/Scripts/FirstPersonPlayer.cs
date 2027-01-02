using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using MyVirtualCommunity.Client.Api;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.Remanencia;
using MyVirtualCommunity.Client.Util;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Authoritative mutually exclusive primary UI states.
    /// Invariant: Exactly one primary UI state is active at any time.
    /// </summary>
    public enum PrimaryUIState
    {
        Exploration,
        ControlsGuide,
        PauseMenu,
        Dialogue,
        Journal
    }

    /// <summary>
    /// Represents an in-dialogue message with provenance metadata.
    /// </summary>
    public class DialogueMessage
    {
        public bool isUser;
        public string senderName;
        public string avatar;
        public string text;
        public string provenanceBadge;
        public string timestamp;
    }

    /// <summary>
    /// Smooth, reliable First-Person exploration controller and conversational NPC dialogue manager.
    /// Connects the 3D Avenida Benito Juárez corridor to the authoritative Node.js backend:
    /// - Live Border Intelligence (GET /api/border/wait-times)
    /// - Elena Ramos Border Concierge (POST /api/border/concierge/chat)
    /// - Synthetic Community Witnesses (POST /api/border/witnesses/chat)
    /// - Grounded Storefront Attendants (POST /api/businesses/attendants/chat)
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonPlayer : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 4.5f;
        [SerializeField] private float sprintSpeed = 7.0f;
        [SerializeField] private float gravity = 18.0f;

        [Header("Mouse Look")]
        [SerializeField] private Transform playerCamera;
        [SerializeField] private float mouseSensitivity = 2.0f;
        [SerializeField] private float upDownLookLimit = 80.0f;

        [Header("Interactions")]
        [SerializeField] private float maxInteractionDistance = 5.0f;

        [Header("API Client")]
        [SerializeField] private ApiClient apiClient;

        [Header("Localization")]
        [SerializeField] private string currentLanguage = "en"; // "en" or "es"

        private CharacterController characterController;
        private float verticalVelocity = 0f;
        private float verticalRotation = 0f;
        private bool isCursorLocked = false;

        private InteractionPoint currentNearbyPoint = null;
        private InteractionPoint currentAimedInteractionPoint = null;
        private InteractionPoint activeModalPoint = null;

        // Secret Keypad Door State (6-Digit Electronic Code Lock)
        private SecretKeypadDoorController[] cachedKeypadDoors = null;
        private SecretKeypadDoorController currentNearbyKeypadDoor = null;
        private SecretKeypadDoorController currentAimedKeypadDoor = null;
        private SecretKeypadDoorController activeKeypadDoor = null;
        private string keypadEnteredDigits = "";
        private string keypadStatusMessage = "";
        private Color keypadStatusColor = new Color(0.95f, 0.30f, 0.30f);
        private float keypadStatusUntilTime = -1f;
        private float keypadModalMeasuredHeight = 528f;
        private SecretContainmentArtifactDescriptor currentAimedArtifact = null;
        private RemanenciaPrimaryClueInteractable[] cachedPrimaryClues = null;
        private RemanenciaPrimaryClueInteractable currentAimedPrimaryClue = null;
        private RemanenciaPrimaryClueInteractable activePrimaryClueModal = null;
        private RemanenciaAuxDeskPhone currentAimedAuxPhone = null;
        private HotelNarrativeCoordinator cachedHotelCoordinator = null;
        public RemanenciaPrimaryClueInteractable CurrentAimedPrimaryClue => currentAimedPrimaryClue;
        public RemanenciaPrimaryClueInteractable ActivePrimaryClueModal => activePrimaryClueModal;
        public RemanenciaAuxDeskPhone CurrentAimedAuxPhone => currentAimedAuxPhone;
        public HotelNarrativeCoordinator HotelCoordinator => cachedHotelCoordinator;
        public bool IsHotelCallActive => cachedHotelCoordinator != null && cachedHotelCoordinator.IsSuspendingPlayerAndTimer;
        public Transform PlayerCameraTransform => playerCamera;
        private RemanenciaHotelSurvivalTimer hotelSurvivalTimer = null;
        private RemanenciaLaptopChatController currentAimedLaptopChat = null;
        private RemanenciaLaptopChatController activeLaptopChat = null;
        private Vector3 laptopCamPrevLocalPos;
        private Quaternion laptopCamPrevLocalRot;
        private SecretBackroomsTransitionController cachedBackroomsTransition = null;
        private BackroomsExitDoorTrigger currentNearbyBackroomsExit = null;
        private RemanenciaElevatorDoorInteractable currentNearbyElevatorDoor = null;
        private RemanenciaPassengerElevatorController activePassengerElevator = null;
        private bool lastKnownInBackrooms = false;
        private string lastRecordedArtifactId = null;
        private bool confirmNewGameReset = false;
        private string pauseProgressionFeedback = "";
        private Color pauseProgressionFeedbackColor = new Color(0.32f, 0.96f, 0.52f);
        private float pauseProgressionFeedbackUntilTime = -1f;

        // Underground Storm-Drain Network & Handheld Flashlight State
        private PlayerFlashlightController playerFlashlight = null;
        private SewerManholeInteractable[] cachedSewerManholes = null;
        private SewerManholeInteractable currentNearbyManhole = null;
        private bool currentManholeGoingDown = true;
        private SewerOutflowGateController cachedOutflowGate = null;
        private SewerOutflowGateController currentNearbyOutflowGate = null;
        private ChihuasEmergencyExitDoorController cachedChihuasEmergencyDoor = null;
        private ChihuasEmergencyExitDoorController currentNearbyChihuasEmergencyDoor = null;
        private SewerTunnelDoorController cachedTunnelDoor = null;
        private SewerTunnelDoorController currentNearbyTunnelDoor = null;
        private SewerTunnelGeneratorController cachedTunnelGenerator = null;
        private SewerTunnelGeneratorController currentNearbyTunnelGenerator = null;
        private SewerTunnelFuelCanInteractable[] cachedTunnelFuelCans = null;
        private SewerTunnelFuelCanInteractable currentNearbyTunnelFuelCan = null;
        private SewerTunnelOneWayExitDoor cachedElPasoOneWayDoor = null;
        private SewerTunnelOneWayExitDoor currentNearbyElPasoOneWayDoor = null;
        private SewerManholeInteractable cachedTunnelExitManhole = null;

        private bool IsInBackroomsMode()
        {
            if (cachedBackroomsTransition == null)
            {
                cachedBackroomsTransition = FindFirstObjectByType<SecretBackroomsTransitionController>();
            }
            return cachedBackroomsTransition != null && cachedBackroomsTransition.IsPlayerInBackrooms;
        }

        private bool IsActivelyInRemanenciaWorld()
        {
            if (cachedBackroomsTransition == null)
            {
                cachedBackroomsTransition = FindFirstObjectByType<SecretBackroomsTransitionController>();
            }
            return cachedBackroomsTransition != null && cachedBackroomsTransition.IsPlayerActivelyInRemanencia;
        }

        private bool IsInBackroomsOrTransitioning()
        {
            if (cachedBackroomsTransition == null)
            {
                cachedBackroomsTransition = FindFirstObjectByType<SecretBackroomsTransitionController>();
            }
            return cachedBackroomsTransition != null &&
                   (cachedBackroomsTransition.IsPlayerInBackrooms || cachedBackroomsTransition.IsTransitioning);
        }

        public bool ShouldSuppressSurfaceHudAndAerialModes()
        {
            return IsInBackroomsOrTransitioning() || transform.position.y < -35.0f;
        }

        public bool IsUndergroundOrTunnelHud()
        {
            return SewerTunnelDoorController.IsPlayerInTunnel || IsPlayerInUndergroundSewer();
        }

        public bool IsAerialViewSuppressed()
        {
            return ShouldSuppressSurfaceHudAndAerialModes() || IsUndergroundOrTunnelHud();
        }

        // UI & State Machine (Authoritative mutually exclusive primary states)
        private PrimaryUIState currentState = PrimaryUIState.ControlsGuide; // Active on first launch
        private PrimaryUIState controlsGuideOrigin = PrimaryUIState.Exploration;
        private PrimaryUIState journalOrigin = PrimaryUIState.Exploration;
        private readonly DiscoveryJournalOverlay discoveryJournalOverlay = new DiscoveryJournalOverlay();
        private PlayerProgressionService subscribedProgressionService = null;
        private string discoveryToastMessage = "";
        private string discoveryToastSecondaryMessage = "";
        private float discoveryToastUntilTime = -1f;

        // Dynamic Modal Auto-Height & Scroll State
        private float dynamicControlsHeight = 520f;
        private Vector2 controlsGuideScrollPos = Vector2.zero;
        private float dynamicPauseMenuHeight = 420f;
        private Vector2 pauseMenuScrollPos = Vector2.zero;
        private float dynamicSettingsHeight = 650f;
        private Vector2 settingsDrawerScrollPos = Vector2.zero;

        // Backend Diagnostics
        private string serverStatusText = "Checking server...";
        private Color serverStatusColor = Color.yellow;

        public enum NpcDialogueLayoutMode
        {
            HybridBubbleAndKioskSidePanel = 0, // Opción 2 (Activa): Burbuja flotante + barra inferior para NPCs casuales, panel lateral para kioskos
            RightSidePanelAll = 1              // Opción 1 (En reserva): Panel lateral derecho tipo chat para todos los NPCs
        }

        [Header("Dialogue UI Layout")]
        [SerializeField] private NpcDialogueLayoutMode dialogueLayoutMode = NpcDialogueLayoutMode.HybridBubbleAndKioskSidePanel;

        // Dialogue State per Character (Isolated histories)
        private readonly Dictionary<string, List<DialogueMessage>> dialogueHistories = new Dictionary<string, List<DialogueMessage>>();
        private string currentInputText = "";
        private bool isRequestPending = false;
        private string requestErrorMessage = null;
        private string lastFailedMessage = null;
        private Vector2 dialogueScrollPosition = Vector2.zero;
        private Vector2 speechBubbleScrollPosition = Vector2.zero;
        private bool isDialogueHistoryDrawerOpen = false;

        // Server-Authoritative Movement & Interaction Validation State (Increments 5.18.0 & 5.18.0.1)
        private const string AuthoritativePlayerId = "player-1";
        private const float MovementSyncIntervalSeconds = 0.1f;
        private const float MaxServerReconciliationDriftMeters = 2.5f;
        private bool isInteractionValidationPending = false;
        private string pendingInteractionNpcId = null;
        private string interactionFeedbackMessage = null;
        private Color interactionFeedbackColor = new Color(1f, 0.72f, 0.25f);
        private float interactionFeedbackUntilTime = -1f;
        private int movementSequenceNumber = 0;
        private int lastAcknowledgedMovementSeq = 0;
        private float lastMovementIntentSendTime = -10f;
        private bool isMovementIntentInFlight = false;
        private bool wasMovingLastTick = false;
        private Vector2 lastPlanarMoveDirection = Vector2.zero;
        private Vector2 lastActualPlanarMoveDirection = Vector2.zero;
        private bool lastSprintState = false;
        private Vector3 lastReconciledServerPosition = new Vector3(0f, 1f, -15f);
        private bool hasReconciledServerPosition = false;
        private Vector3 lastSafeGroundedPosition = new Vector3(0f, 1f, -15f);
        private bool hasSafeGroundedPosition = false;

        // Live Border Intelligence Cache (Elena's Kiosk)
        private BorderWaitTimesResponseDto liveBorderWaitTimes = null;
        private bool isBorderWaitTimesLoading = false;
        private string borderWaitTimesError = null;
        private string selectedCrossingIntent = null; // Session-local: "paso-del-norte" | "bridge-of-the-americas" | null

        public enum BorderConciergeViewMode
        {
            Conversation,
            OfficialWaitTimes
        }
        private BorderConciergeViewMode borderConciergeViewMode = BorderConciergeViewMode.Conversation;

        public string SelectedCrossingIntent => selectedCrossingIntent;
        public void SetSelectedCrossingIntent(string intent) => selectedCrossingIntent = intent;

        // Citizen Issue Reporting State (Increment 5.11 & 5.11.3 Generalized Municipal Scope)
        public enum CitizenReportWorkflowStep
        {
            Consultation,
            FormInput,
            Analyzing,
            DraftReview,
            ReceiptSuccess
        }

        public enum CitizenReportFormSubStep
        {
            Details,
            LocationAndEvidence
        }

        private CitizenReportWorkflowStep citizenReportStep = CitizenReportWorkflowStep.Consultation;
        private CitizenReportFormSubStep citizenReportFormSubStep = CitizenReportFormSubStep.Details;
        private string reportDescriptionInput = "";
        private string reportLocationInput = "Avenida Benito Juárez (sector virtual)";
        private int selectedCategoryIndex = 0;
        private bool externalAiConsent = true;
        private string selectedImagePath = null;
        private byte[] selectedImageBytes = null;
        private Texture2D selectedImagePreview = null;
        private string selectedImageBase64 = null;
        private string selectedImageMime = null;
        private string selectedImageFileName = null;
        private CitizenReportDraftDataDto currentReportDraft = null;
        private CitizenReportReceiptDto currentReportReceipt = null;
        private string citizenReportErrorMessage = null;

        // Increment 5.11.4: Form Layout & Bounded Scroll Region (Objective B)
        private Vector2 citizenReportFormScrollPos = Vector2.zero;
        private float currentModalInnerHeight = 600f;

        // Increment 5.11.4: Visual Evidence Inspection & SAM Overlay (Objective A)
        private bool isEnlargedPhotoViewerOpen = false;
        private int photoViewerDisplayMode = 2; // 0: Original Photo, 1: Segmentation Mask Only, 2: Combined (Photo + Mask)
        private bool showBoundingBoxesOverlay = true;
        private Texture2D segmentationOverlayTexture = null;
        private string loadedOverlayBase64 = null;

        // Authoritative NPC Activity & Routine Tracking (Increment 5.14.0)
        private float lastNpcActivityRefreshTime = -999f;
        private const float NPC_ACTIVITY_REFRESH_INTERVAL = 30f;

        // Authoritative Time-of-Day Environmental Controller (Increment 5.15.0)
        private TimeOfDayEnvironmentController environmentController;

        // Authoritative NPC Waypoint Movement Controller (Increment 5.16.0)
        private NpcWaypointMovementController movementController;

        // Secret Fideicomiso Surveillance Camera Easter Eggs (Vista Sur & rear Vista Norte -> YouTube Live)
        private sealed class FideicomisoCameraFeedConfig
        {
            public readonly string ObjectName;
            public readonly string YoutubeLiveUrl;
            public readonly string YoutubeThumbUrl;
            public readonly string YoutubeShortLabel;
            public readonly string OsdCameraName;
            public readonly string MirrorHintEs;
            public readonly string MirrorHintEn;
            public readonly Vector3 TriggerWorldPos;
            public readonly Vector3 RuntimeCameraPos;
            public readonly Quaternion RuntimeCameraRot;
            public readonly float RuntimeCameraFov;

            public FideicomisoCameraFeedConfig(
                string objectName,
                string youtubeLiveUrl,
                string youtubeThumbUrl,
                string youtubeShortLabel,
                string osdCameraName,
                string mirrorHintEs,
                string mirrorHintEn,
                Vector3 triggerWorldPos,
                Vector3 runtimeCameraPos,
                Quaternion runtimeCameraRot,
                float runtimeCameraFov)
            {
                ObjectName = objectName;
                YoutubeLiveUrl = youtubeLiveUrl;
                YoutubeThumbUrl = youtubeThumbUrl;
                YoutubeShortLabel = youtubeShortLabel;
                OsdCameraName = osdCameraName;
                MirrorHintEs = mirrorHintEs;
                MirrorHintEn = mirrorHintEn;
                TriggerWorldPos = triggerWorldPos;
                RuntimeCameraPos = runtimeCameraPos;
                RuntimeCameraRot = runtimeCameraRot;
                RuntimeCameraFov = runtimeCameraFov;
            }
        }

        private static readonly FideicomisoCameraFeedConfig[] FideicomisoCameraFeeds = new FideicomisoCameraFeedConfig[]
        {
            new FideicomisoCameraFeedConfig(
                objectName: "Bridge_Fideicomiso_Camera_VistaSur",
                youtubeLiveUrl: "https://www.youtube.com/watch?v=IcvugJWPXz8",
                youtubeThumbUrl: "https://i.ytimg.com/vi/IcvugJWPXz8/hqdefault.jpg",
                youtubeShortLabel: "youtu.be/IcvugJWPXz8",
                osdCameraName: "Paso del Norte (Vista Sur)",
                mirrorHintEs: "🎥 Espejo CCTV Activo: Camina con WASD frente al puente para verte en cámara",
                mirrorHintEn: "🎥 Live CCTV Mirror: Walk with WASD in front of the bridge to see yourself",
                triggerWorldPos: new Vector3(2.40f, 8.20f, 40.65f),
                runtimeCameraPos: new Vector3(2.40f, 8.15f, 40.20f),
                runtimeCameraRot: Quaternion.Euler(28f, 180f, 0f),
                runtimeCameraFov: 55f),
            new FideicomisoCameraFeedConfig(
                objectName: "Bridge_Fideicomiso_Camera_VistaNorte",
                youtubeLiveUrl: "https://www.youtube.com/watch?v=0Pg3S6s76IE",
                youtubeThumbUrl: "https://i.ytimg.com/vi/0Pg3S6s76IE/hqdefault.jpg",
                youtubeShortLabel: "youtu.be/0Pg3S6s76IE",
                osdCameraName: "Paso del Norte (Vista Norte)",
                mirrorHintEs: "🎥 Espejo CCTV Activo: Cruza el puente o el paso peatonal para verte en cámara",
                mirrorHintEn: "🎥 Live CCTV Mirror: Walk onto the bridge or crosswalk to see yourself",
                triggerWorldPos: new Vector3(6.00f, 8.30f, 50.98f),
                runtimeCameraPos: new Vector3(5.96f, 8.14f, 51.32f),
                runtimeCameraRot: Quaternion.Euler(27f, 356f, 0f),
                runtimeCameraFov: 74f)
        };

        private int activeFideicomisoFeedIndex = 0;
        private bool isFideicomisoCameraPipOpen = false;
        private bool fideicomisoPipShowRealYoutubeThumb = false; // false = Live 3D CCTV Mirror + Overlay, true = Real YouTube Stream Thumbnail
        private Camera fideicomisoCctvCamera = null;
        private RenderTexture fideicomisoCctvRenderTexture = null;
        private readonly Texture2D[] fideicomisoYoutubeThumbTexByFeed = new Texture2D[2];
        private readonly bool[] isFetchingFideicomisoYoutubeThumbByFeed = new bool[2];
        private GameObject playerSelfCctvProxy = null;
        private Rect fideicomisoPipWindowRect = new Rect(0, 0, 540, 368);

        // Dual Aerial Inspection System: Modalidad 1 (3D Free Drone) & Modalidad 2 (Google Maps Satellite View)
        public enum AerialViewMode
        {
            GroundFirstPerson = 0,
            DroneFreeFlight = 1,
            SatelliteTopDown = 2
        }

        private AerialViewMode currentAerialMode = AerialViewMode.GroundFirstPerson;
        public AerialViewMode CurrentAerialMode => currentAerialMode;
        private Camera aerialCamera = null;
        private RenderTexture miniSatellitePreviewRT = null;
        private float lastMiniPreviewRenderTime = -999f;
        private Rect googleMapsLauncherRect = new Rect(0, 0, 114, 128);
        private Rect minimapCardRect = new Rect(0, 0, 160, 266);

        // Modalidad 1: 3D Free-Flying Drone State
        private Vector3 dronePosition = new Vector3(0f, 20f, -8f);
        private Vector3 droneVelocity = Vector3.zero;
        private float droneVerticalVelocity = 0f;
        private float droneYaw = 0f;
        private float dronePitch = 24f; // Positive pitch looks downward (89.9 = 90 deg sky-to-ground)
        private float droneCurrentFov = 60f;
        private float droneTargetFov = 60f;
        private bool droneThirdPersonChaseView = false;
        private bool droneShowWorldMarkers = true;
        private GameObject droneVisualModel = null;
        private Transform[] droneRotorTransforms = null;
        private Vector3? droneAutoTargetPosition = null;

        // Modalidad 2: Google Maps / Earth Satellite View State
        private Vector2 satelliteFocusXZ = new Vector2(0f, 20f);
        private Vector2 satelliteTargetFocusXZ = new Vector2(0f, 20f);
        private float satelliteHeight = 68f;
        private float satelliteTargetHeight = 68f;
        private float satelliteYaw = 0f;
        private float satelliteTargetYaw = 0f;
        private bool satellite3DObliqueTilt = false;
        private bool satelliteShowHybridLabels = true;
        private bool isSatelliteDragging = false;
        private Vector2 satelliteDragLastMousePos = Vector2.zero;

        private static readonly string[] CategoryIds = new string[]
        {
            "road-surface-damage",
            "sidewalk-obstruction",
            "cleaning-and-waste",
            "water-and-drainage",
            "public-lighting",
            "traffic-signage",
            "parks-and-public-spaces",
            "trees-and-green-areas",
            "other"
        };

        private static readonly string[] CategoryNamesEs = new string[]
        {
            "Bacheo y Asfalto",
            "Banquetas / Paso",
            "Limpia y Basura",
            "Agua / Drenaje",
            "Alumbrado Público",
            "Señalización Vial",
            "Parques y Plazas",
            "Arbolado Urbano",
            "Otro Asunto Cívico"
        };

        private static readonly string[] CategoryNamesEn = new string[]
        {
            "Roads & Potholes",
            "Sidewalks & Access",
            "Waste & Cleaning",
            "Water & Drainage",
            "Public Lighting",
            "Traffic Signs",
            "Parks & Plazas",
            "Urban Trees",
            "Other Civic Issue"
        };

        public string CurrentLanguage
        {
            get => currentLanguage;
            set => currentLanguage = (value == "es") ? "es" : "en";
        }

        public PrimaryUIState CurrentUIState => currentState;
        public PrimaryUIState ControlsGuideOrigin => controlsGuideOrigin;
        public bool IsDialogueOpen => currentState == PrimaryUIState.Dialogue;
        public bool IsLaptopChatOpen => activeLaptopChat != null && activeLaptopChat.IsChatOpen;
        public bool IsPauseMenuOpen => currentState == PrimaryUIState.PauseMenu;
        public bool IsControlsGuideOpen => currentState == PrimaryUIState.ControlsGuide;
        public bool IsDiscoveryJournalOpen => currentState == PrimaryUIState.Journal;
        public bool IsCursorLocked => isCursorLocked;
        public bool CanPlayerMove => currentState == PrimaryUIState.Exploration;

        public bool ShowControlsOverlay
        {
            get => currentState == PrimaryUIState.ControlsGuide;
            set
            {
                if (value)
                {
                    if (currentState != PrimaryUIState.ControlsGuide)
                    {
                        OpenControlsGuide(currentState == PrimaryUIState.PauseMenu ? PrimaryUIState.PauseMenu : PrimaryUIState.Exploration);
                    }
                }
                else
                {
                    if (currentState == PrimaryUIState.ControlsGuide)
                    {
                        CloseControlsGuide();
                    }
                }
            }
        }

        // Ambient & Navigation Settings (Increment 5.13.4)
        private float masterVolume = 1.0f;
        private bool isAudioMuted = false;
        private bool isSettingsDrawerOpen = false;
        private bool showCompass = true;
        private bool showMinimap = true;
        private bool showLandmarkHUD = true;
        private InteractionPoint[] cachedInteractionPoints = null;

        public float MasterVolume
        {
            get => masterVolume;
            set
            {
                masterVolume = Mathf.Clamp01(value);
                ApplyAudioSettings();
                SaveAudioSettings();
            }
        }

        public bool IsAudioMuted
        {
            get => isAudioMuted;
            set
            {
                isAudioMuted = value;
                ApplyAudioSettings();
                SaveAudioSettings();
            }
        }

        public bool IsSettingsDrawerOpen => isSettingsDrawerOpen;

        public bool ShowCompass
        {
            get => showCompass;
            set
            {
                showCompass = value;
                PlayerPrefs.SetInt("mvc_show_compass", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public bool ShowMinimap
        {
            get => showMinimap;
            set
            {
                showMinimap = value;
                PlayerPrefs.SetInt("mvc_show_minimap", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public bool ShowLandmarkHUD
        {
            get => showLandmarkHUD;
            set
            {
                showLandmarkHUD = value;
                PlayerPrefs.SetInt("mvc_show_landmarks", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public void OpenSettingsDrawer() => isSettingsDrawerOpen = true;
        public void CloseSettingsDrawer() => isSettingsDrawerOpen = false;

        // Performance & Hardware Safety Settings (Thermal Emergency Protection)
        private int targetFramerate = 30;
        private float fpsMeasurementTimer = 0f;
        private int fpsFrameCount = 0;
        private int currentFpsDisplay = 30;
        private Vector3 lastMiniPreviewPlayerPos = new Vector3(9999f, 9999f, 9999f);
        private float lastMiniPreviewForcedTime = -999f;

        public int TargetFramerate
        {
            get => targetFramerate;
            set
            {
                if (value == 30 && RemanenciaTemporalOpticalReveal.IsAnySurveillanceMonitorBlocking30Fps)
                {
                    Debug.Log("[FirstPersonPlayer] 30 FPS blocked while inside the surveillance room with active optical reveal.");
                    return;
                }
                targetFramerate = (value == 30) ? 30 : 60;
                ApplyThermalSafeFramerateCap(targetFramerate);
                PlayerPrefs.SetInt("mvc_target_fps", targetFramerate);
                PlayerPrefs.SetInt("mvc_target_fps_user_set", 1);
                PlayerPrefs.Save();
            }
        }

        private static void ApplyThermalSafeFramerateCap(int fps)
        {
            // Unity ignores Application.targetFrameRate when vSyncCount == 1;
            // vSyncCount = 2 locks cleanly to half refresh rate (30 FPS on 60 Hz laptop displays) with zero tearing.
            // Pure VSync (-1) at 60 Hz matches ORE-03 display pacing.
            QualitySettings.vSyncCount = (fps <= 30) ? 2 : 1;
            Application.targetFrameRate = (fps <= 30) ? 30 : -1;
        }
        public int CurrentFpsDisplay => currentFpsDisplay;
        private GUIStyle cachedHudTimeStyle;
        private GUIStyle cachedHudFpsStyle;
        private GUIStyle cachedHudStatusStyle;
        private GUIStyle cachedNameplateStyle;
        private int cachedFpsLabelValue = -1;
        private string cachedFpsLabelText = "[30 FPS]";

        public void ApplyPlayerDisplayMode(bool useBorderlessFullscreen, bool persistPreference = true)
        {
#if !UNITY_EDITOR
            if (useBorderlessFullscreen)
            {
                int w = Display.main != null && Display.main.systemWidth > 0 ? Display.main.systemWidth : 1920;
                int h = Display.main != null && Display.main.systemHeight > 0 ? Display.main.systemHeight : 1080;
                Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow, Screen.currentResolution.refreshRateRatio);
            }
            else
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed, Screen.currentResolution.refreshRateRatio);
            }
#endif
            if (persistPreference)
            {
                PlayerPrefs.SetString("mvc_display_mode", useBorderlessFullscreen ? "borderless" : "windowed");
                PlayerPrefs.Save();
            }
        }

        public void TogglePlayerDisplayMode()
        {
            bool currentlyFullscreen = Screen.fullScreenMode == FullScreenMode.FullScreenWindow ||
                                       Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen;
            ApplyPlayerDisplayMode(!currentlyFullscreen, persistPreference: true);
        }

        public string GetCurrentLocationContext(bool isEs) => GetDynamicLocationContext(isEs);

        /// <summary>
        /// Pure bilingual location header formatter for the clandestine Sewer Tunnel
        /// and the E 6th Ave, El Paso emergence block (Phase 5 integration).
        /// </summary>
        public static string FormatTunnelLocationContext(Vector3 pos, bool isEs)
        {
            if (pos.y > -0.85f)
            {
                return isEs
                    ? "El Paso, TX • E 6th Ave (Segundo Barrio)"
                    : "El Paso, TX • E 6th Ave (Segundo Barrio)";
            }

            if (pos.z >= 565.05f)
            {
                return isEs
                    ? "Drenaje Pluvial El Paso • Pozo de Salida (E 6th Ave • MH-604)"
                    : "El Paso Storm Drain • Exit Shaft (E 6th Ave • MH-604)";
            }

            if (pos.x < 39.8f && Mathf.Abs(pos.z - 300f) < 6f)
            {
                return isEs
                    ? "Túnel Clandestino • Cámara de Descanso (Bajo el Río Bravo)"
                    : "Clandestine Tunnel • Rest Chamber (Beneath Rio Grande)";
            }

            if (pos.z >= 450f)
            {
                return isEs
                    ? "Túnel Clandestino • Ascenso Norte (Hacia El Paso)"
                    : "Clandestine Tunnel • North Ascent (Toward El Paso)";
            }

            if (pos.z >= 66f)
            {
                return isEs
                    ? "Túnel Clandestino • Tramo Profundo (Bajo el Río Bravo)"
                    : "Clandestine Tunnel • Deep Section (Beneath Rio Grande)";
            }

            if (pos.z >= 53f)
            {
                return isEs
                    ? "Túnel Clandestino • Bajo Paso Desnivel Av. Abasolo"
                    : "Clandestine Tunnel • Under Av. Abasolo Underpass";
            }

            return isEs
                ? "Túnel Clandestino • Acceso Gardenias Este"
                : "Clandestine Tunnel • Gardenias East Entry";
        }

        private string GetDynamicLocationContext(bool isEs)
        {
            if (SewerTunnelDoorController.IsPlayerInTunnel && currentAerialMode == AerialViewMode.GroundFirstPerson)
            {
                return FormatTunnelLocationContext(transform.position, isEs);
            }

            Vector3 pos = (currentAerialMode == AerialViewMode.DroneFreeFlight)
                ? dronePosition
                : (currentAerialMode == AerialViewMode.SatelliteTopDown ? new Vector3(satelliteFocusXZ.x, satelliteHeight, satelliteFocusXZ.y) : transform.position);

            string sidewalk;
            if (currentAerialMode == AerialViewMode.DroneFreeFlight)
            {
                sidewalk = isEs ? $"Dron Aéreo ({pos.y:F0}m)" : $"Aerial Drone ({pos.y:F0}m)";
            }
            else if (currentAerialMode == AerialViewMode.SatelliteTopDown)
            {
                sidewalk = isEs ? $"Satélite ({pos.y:F0}m)" : $"Satellite ({pos.y:F0}m)";
            }
            else if (pos.x < -4.5f)
            {
                sidewalk = isEs ? "Acera Poniente (Oeste)" : "West Sidewalk";
            }
            else if (pos.x > 4.5f)
            {
                sidewalk = isEs ? "Acera Oriente (Este)" : "East Sidewalk";
            }
            else
            {
                sidewalk = isEs ? "Arroyo Vehicular" : "Roadway";
            }

            string zone;
            if (pos.z > 69f)
            {
                zone = isEs ? "Río Bravo • Ferrocarril • Loop 375" : "Rio Grande • Railway • Loop 375";
            }
            else if (pos.z > 30f)
            {
                zone = isEs ? "Puente Internacional Paso del Norte (Kiosco CBP)" : "Paso del Norte Bridge Entrance (CBP)";
            }
            else if (pos.z >= 10f)
            {
                zone = isEs ? "Sector Atención Ciudadana" : "Citizen Service Sector";
            }
            else if (pos.z >= -10f)
            {
                zone = isEs ? "Sector Comercial Central" : "Central Commercial Sector";
            }
            else
            {
                zone = isEs ? "Entrada Sur (Zona de Inicio)" : "South Entrance (Spawn Zone)";
            }

            return $"Av. Benito Juárez • {sidewalk} • {zone}";
        }
        public float GetPlayerHeading()
        {
            float y;
            if (currentAerialMode == AerialViewMode.DroneFreeFlight)
            {
                y = droneYaw;
            }
            else if (currentAerialMode == AerialViewMode.SatelliteTopDown)
            {
                y = satelliteYaw;
            }
            else
            {
                y = playerCamera != null ? playerCamera.eulerAngles.y : transform.eulerAngles.y;
            }
            return (y % 360f + 360f) % 360f;
        }

        private void ApplyAudioSettings()
        {
            AudioListener.volume = isAudioMuted ? 0.0f : masterVolume;
            AudioListener.pause = isAudioMuted;
        }

        private void SaveAudioSettings()
        {
            PlayerPrefs.SetFloat("mvc_master_volume", masterVolume);
            PlayerPrefs.SetInt("mvc_audio_muted", isAudioMuted ? 1 : 0);
            PlayerPrefs.Save();
        }

        public InteractionPoint ActiveModalPoint => activeModalPoint;

        /// <summary>
        /// Clears the cached InteractionPoint array so dynamically spawned runtime NPCs
        /// (such as El Riman) are discovered cleanly on the next proximity/radar pass.
        /// </summary>
        public void InvalidateCachedInteractionPoints()
        {
            cachedInteractionPoints = null;
        }
        public int GetDialogueMessageCount(string characterId) => dialogueHistories.ContainsKey(characterId) ? dialogueHistories[characterId].Count : 0;
        public DialogueMessage GetLastMessage(string characterId) => (dialogueHistories.ContainsKey(characterId) && dialogueHistories[characterId].Count > 0) ? dialogueHistories[characterId][dialogueHistories[characterId].Count - 1] : null;
        public string RequestErrorMessage => requestErrorMessage;
        public bool IsRequestPending => isRequestPending;
        public string FormatProviderBadgePublic(string provider, string categoryBadge, string language) => FormatProviderBadge(provider, categoryBadge, language);

        private void Awake()
        {
            // Hardware thermal safeguard: on <= 2.5 GB VRAM laptop GPUs (e.g. MX150 / Intel UHD),
            // default to true 30 FPS (vSyncCount = 2) to cut GPU+CPU thermal load in half and prevent Event 41 cutoffs.
            bool lowVramLaptopGpu = SystemInfo.graphicsMemorySize > 0 && SystemInfo.graphicsMemorySize <= 2560;
            bool userExplicitlySetFps = PlayerPrefs.GetInt("mvc_target_fps_user_set", 0) == 1;
            int defaultFps = lowVramLaptopGpu ? 30 : 60;
            targetFramerate = userExplicitlySetFps ? PlayerPrefs.GetInt("mvc_target_fps", defaultFps) : defaultFps;
            if (targetFramerate != 30 && targetFramerate != 60) targetFramerate = defaultFps;
            PlayerPrefs.SetInt("mvc_target_fps", targetFramerate);
            PlayerPrefs.Save();
            ApplyThermalSafeFramerateCap(targetFramerate);

            characterController = GetComponent<CharacterController>();
            if (characterController != null)
            {
                // Realistic human shoulder clearance (0.28m radius + 0.04m skinWidth = 0.32m effective)
                // so the player glides smoothly through historic doorways and deep inside the Cuarto Secreto.
                characterController.radius = 0.28f;
                characterController.skinWidth = 0.04f;
            }

            if (playerCamera == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null) playerCamera = cam.transform;
            }

            // Always enforce adult standing eye-level height (1.60m) on player camera
            if (playerCamera != null)
            {
                playerCamera.localPosition = new Vector3(0f, 1.60f, 0f);
                playerCamera.localRotation = Quaternion.identity;
            }
        }

        private void Start()
        {
#if !UNITY_EDITOR
            // Heal any poisoned ExclusiveFullScreen state stored in Windows Registry by earlier builds
            bool migratedDisplayV2 = PlayerPrefs.GetInt("mvc_display_mode_v2", 0) == 1;
            string savedDisplayMode = migratedDisplayV2 ? PlayerPrefs.GetString("mvc_display_mode", "windowed") : "windowed";
            if (!migratedDisplayV2 || Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen)
            {
                ApplyPlayerDisplayMode(useBorderlessFullscreen: savedDisplayMode == "borderless", persistPreference: true);
                PlayerPrefs.SetInt("mvc_display_mode_v2", 1);
                PlayerPrefs.Save();
            }
#endif
            // Load audio & navigation preferences
            masterVolume = PlayerPrefs.GetFloat("mvc_master_volume", 1.0f);
            isAudioMuted = PlayerPrefs.GetInt("mvc_audio_muted", 0) == 1;
            showCompass = PlayerPrefs.GetInt("mvc_show_compass", 1) == 1;
            showMinimap = PlayerPrefs.GetInt("mvc_show_minimap", 1) == 1;
            showLandmarkHUD = PlayerPrefs.GetInt("mvc_show_landmarks", 1) == 1;
            ApplyAudioSettings();

            cachedInteractionPoints = FindObjectsByType<InteractionPoint>(FindObjectsSortMode.None);

            // If starting with ControlsGuide open, keep cursor unlocked; otherwise lock for exploration
            if (currentState == PrimaryUIState.ControlsGuide)
            {
                LockCursor(false);
            }
            else
            {
                LockCursor(true);
            }
            InitializeLocalProgression();
            CheckBackendConnection();
            RefreshNpcRosterActivity();
            EnsureEnvironmentController();
            EnsureMovementController();
            EnsureHotelSurvivalTimer();
        }

        private void EnsureHotelSurvivalTimer()
        {
            if (hotelSurvivalTimer == null)
            {
                hotelSurvivalTimer = GetComponent<RemanenciaHotelSurvivalTimer>();
                if (hotelSurvivalTimer == null)
                {
                    hotelSurvivalTimer = gameObject.AddComponent<RemanenciaHotelSurvivalTimer>();
                }
            }
            hotelSurvivalTimer.Initialize(this, cachedBackroomsTransition);
        }

        public void HandleHotelSurvivalEliminated()
        {
            if (activePrimaryClueModal != null)
            {
                activePrimaryClueModal.CancelOrClose();
                activePrimaryClueModal = null;
            }
            if (activeLaptopChat != null)
            {
                CloseLaptopChatSession();
            }
            activeKeypadDoor = null;
            activeModalPoint = null;
            isEnlargedPhotoViewerOpen = false;
            isSettingsDrawerOpen = false;
            currentAimedPrimaryClue = null;
            currentAimedLaptopChat = null;
            currentAimedArtifact = null;
            currentState = PrimaryUIState.Exploration;
            LockCursor(false);
        }

        public void RestoreExplorationAfterSurfaceReturn()
        {
            if (activePrimaryClueModal != null)
            {
                activePrimaryClueModal.CancelOrClose();
                activePrimaryClueModal = null;
            }
            if (activeLaptopChat != null)
            {
                CloseLaptopChatSession();
            }
            activeKeypadDoor = null;
            activeModalPoint = null;
            isEnlargedPhotoViewerOpen = false;
            isSettingsDrawerOpen = false;
            currentAimedPrimaryClue = null;
            currentAimedLaptopChat = null;
            currentAimedArtifact = null;
            verticalVelocity = 0f;
            verticalRotation = 0f;
            wasMovingLastTick = false;
            lastPlanarMoveDirection = Vector2.zero;
            lastActualPlanarMoveDirection = Vector2.zero;
            lastSprintState = false;
            hasReconciledServerPosition = false;

            if (playerCamera != null)
            {
                playerCamera.localPosition = new Vector3(0f, 1.60f, 0f);
                playerCamera.localRotation = Quaternion.identity;
            }

            currentState = PrimaryUIState.Exploration;
            if (Application.isPlaying)
            {
                LockCursor(true);
            }
        }

        private void InitializeLocalProgression()
        {
            PlayerProgressionService progression = PlayerProgressionService.Shared;
            if (subscribedProgressionService != progression)
            {
                if (subscribedProgressionService != null)
                {
                    subscribedProgressionService.OnNewDiscoveryRecorded -= HandleNewDiscoveryRecorded;
                }
                subscribedProgressionService = progression;
                subscribedProgressionService.OnNewDiscoveryRecorded += HandleNewDiscoveryRecorded;
            }

            ProgressionLoadResult loadResult = progression.EnsureInitialized();
            if (loadResult == null) return;

            bool isEs = currentLanguage == "es";
            if (loadResult.Status == ProgressionLoadStatus.LoadedFromBackup)
            {
                ShowInteractionFeedback(
                    isEs
                        ? "Progreso local recuperado desde copia de respaldo."
                        : "Local progress recovered from backup save.",
                    new Color(1.0f, 0.82f, 0.32f),
                    4.5f);
            }
            else if (loadResult.Status == ProgressionLoadStatus.Corrupted ||
                     loadResult.Status == ProgressionLoadStatus.UnsupportedVersion ||
                     loadResult.Status == ProgressionLoadStatus.IoError)
            {
                ShowInteractionFeedback(
                    isEs
                        ? "No se pudo cargar el guardado local (archivo conservado intacto). Usa 'Nueva Partida' en Pausa para reiniciar."
                        : "Could not load local save (original file preserved). Use 'New Game' in Pause Menu to start fresh.",
                    new Color(1.0f, 0.45f, 0.35f),
                    6.0f);
            }
        }

        /// <summary>
        /// Ensures Remanencia Nivel 0 hotel narrative discovery toast notifications only display while
        /// the player is actively inside Remanencia, preventing dimensional transient HUD leakage onto
        /// the Avenida Benito Juárez surface world while preserving permanent Discovery Journal records.
        /// </summary>
        public static bool ShouldShowDiscoveryNotificationToast(
            ProgressionDiscoveryNotification notification,
            SecretBackroomsTransitionController transitionController)
        {
            if (notification == null) return false;
            if (ProgressionIds.IsRemanenciaHotelNarrativeClue(notification.EntryId))
            {
                return transitionController != null && transitionController.IsPlayerActivelyInRemanencia;
            }
            return true;
        }

        private void HandleNewDiscoveryRecorded(ProgressionDiscoveryNotification notification)
        {
            if (!ShouldShowDiscoveryNotificationToast(notification, cachedBackroomsTransition)) return;
            string formatted = DiscoveryJournalPresenter.FormatNewDiscoveryFeedback(notification, currentLanguage == "es");
            if (string.IsNullOrEmpty(formatted)) return;

            // If a second genuinely new notification arrives while one is already active on the same
            // action (e.g. third underground clue completing the learned access sequence), show both cleanly.
            if (!string.IsNullOrEmpty(discoveryToastMessage) &&
                Time.unscaledTime < discoveryToastUntilTime &&
                !string.Equals(discoveryToastMessage, formatted, StringComparison.Ordinal))
            {
                discoveryToastSecondaryMessage = formatted;
                discoveryToastUntilTime = Time.unscaledTime + 4.8f;
            }
            else
            {
                discoveryToastMessage = formatted;
                discoveryToastSecondaryMessage = "";
                discoveryToastUntilTime = Time.unscaledTime + 3.8f;
            }
        }

        private void FlushLocalProgressionOnExit()
        {
            if (PlayerProgressionService.HasSharedInstance &&
                PlayerProgressionService.Shared.HasUnsavedChanges &&
                !PlayerProgressionService.Shared.IsWriteProtectedDueToLoadFailure)
            {
                PlayerProgressionService.Shared.SaveNow();
            }
        }

        private void SetPauseProgressionFeedback(string message, Color color, float durationSeconds = 4.0f)
        {
            pauseProgressionFeedback = message ?? "";
            pauseProgressionFeedbackColor = color;
            pauseProgressionFeedbackUntilTime = Time.unscaledTime + Mathf.Max(1.0f, durationSeconds);
            ShowInteractionFeedback(message, color, durationSeconds);
        }

        private void StartNewLocalGame()
        {
            ProgressionSaveResult result = PlayerProgressionService.Shared.StartNewGame(archiveExisting: true);
            confirmNewGameReset = false;
            lastRecordedArtifactId = null;

            SecretKeypadDoorController[] doors = FindObjectsByType<SecretKeypadDoorController>(FindObjectsSortMode.None);
            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i] == null) continue;
                doors[i].SetSessionEntryDisabled(false);
                if (doors[i].IsOpen || doors[i].IsUnlocked)
                {
                    doors[i].CloseAndRelock();
                }
            }
            SecretBackroomsTransitionController backroomsCtrl = cachedBackroomsTransition != null
                ? cachedBackroomsTransition
                : FindFirstObjectByType<SecretBackroomsTransitionController>();
            if (backroomsCtrl != null)
            {
                backroomsCtrl.ResetSessionEscapeLockout();
            }
            SewerOutflowGateController gate = FindFirstObjectByType<SewerOutflowGateController>();
            if (gate != null)
            {
                gate.ResetRuntimeStateToDefault();
            }
            SewerTunnelDoorController tunnelDoor = FindFirstObjectByType<SewerTunnelDoorController>();
            if (tunnelDoor != null)
            {
                tunnelDoor.ResetRuntimeStateToDefault();
            }

            bool isEs = currentLanguage == "es";
            SetPauseProgressionFeedback(
                result.Success
                    ? (isEs ? "Nueva partida iniciada y guardada localmente." : "New game started and saved locally.")
                    : (isEs ? $"Error al crear nueva partida: {result.ErrorMessage}" : $"Failed to start new game: {result.ErrorMessage}"),
                result.Success ? new Color(0.32f, 0.96f, 0.52f) : new Color(1.0f, 0.40f, 0.35f),
                4.0f);
        }

        private void Update()
        {
            fpsFrameCount++;
            fpsMeasurementTimer += Time.unscaledDeltaTime;
            if (fpsMeasurementTimer >= 0.5f)
            {
                currentFpsDisplay = Mathf.RoundToInt(fpsFrameCount / fpsMeasurementTimer);
                fpsFrameCount = 0;
                fpsMeasurementTimer = 0f;
            }

            if (Time.time - lastNpcActivityRefreshTime >= NPC_ACTIVITY_REFRESH_INTERVAL)
            {
                lastNpcActivityRefreshTime = Time.time;
                RefreshNpcRosterActivity();
            }

            if (WasKeyPressed(KeyCode.F11))
            {
                TogglePlayerDisplayMode();
            }

            if (hotelSurvivalTimer != null && hotelSurvivalTimer.ShouldLockPlayerControls)
            {
                if (isCursorLocked)
                {
                    LockCursor(false);
                }
                return;
            }

            if (IsHotelCallActive)
            {
                return;
            }

            switch (currentState)
            {
                case PrimaryUIState.Dialogue:
                    if (WasEscapePressed())
                    {
                        if (isEnlargedPhotoViewerOpen)
                        {
                            CloseEnlargedImageViewer();
                        }
                        else
                        {
                            CloseInteractionModal();
                        }
                    }
                    return;

                case PrimaryUIState.PauseMenu:
                    if (WasEscapePressed())
                    {
                        if (isSettingsDrawerOpen)
                        {
                            isSettingsDrawerOpen = false;
                        }
                        else
                        {
                            ResumeFromPauseMenu();
                        }
                        return;
                    }
                    if (WasF1Pressed())
                    {
                        OpenControlsGuide(PrimaryUIState.PauseMenu);
                        return;
                    }
                    if (!isSettingsDrawerOpen && WasJournalKeyPressed())
                    {
                        OpenDiscoveryJournal(PrimaryUIState.PauseMenu);
                        return;
                    }
                    return;

                case PrimaryUIState.ControlsGuide:
                    if (WasEscapePressed() || WasF1Pressed())
                    {
                        CloseControlsGuide();
                        return;
                    }
                    return;

                case PrimaryUIState.Journal:
                    if (WasEscapePressed() || WasJournalKeyPressed())
                    {
                        CloseDiscoveryJournal();
                        return;
                    }
                    return;

                case PrimaryUIState.Exploration:
                default:
                    if (activePrimaryClueModal != null)
                    {
                        if (!activePrimaryClueModal.IsActiveGameplayInteractable || WasEscapePressed() || WasKeyPressed(KeyCode.Tab))
                        {
                            activePrimaryClueModal.CancelOrClose();
                            activePrimaryClueModal = null;
                            LockCursor(true);
                        }
                        else if (activePrimaryClueModal.ClueKind == PrimaryClueKind.RiemannRemains && WasInteractPressed())
                        {
                            if (activePrimaryClueModal.State == PrimaryClueScanState.Inspecting)
                            {
                                activePrimaryClueModal.CompleteLegExamination();
                            }
                            else if (activePrimaryClueModal.State == PrimaryClueScanState.Completed)
                            {
                                activePrimaryClueModal.CancelOrClose();
                                activePrimaryClueModal = null;
                                LockCursor(true);
                            }
                        }
                        else if (activePrimaryClueModal.ClueKind == PrimaryClueKind.RiemannBadge && WasInteractPressed())
                        {
                            activePrimaryClueModal.CancelOrClose();
                            activePrimaryClueModal = null;
                            LockCursor(true);
                        }
                        return;
                    }
                    else if (activeKeypadDoor != null)
                    {
                        HandleActiveKeypadKeyboardInput();
                        return;
                    }
                    else if (activeLaptopChat != null)
                    {
                        if (!activeLaptopChat.IsChatOpen || !activeLaptopChat.CanInteract || WasEscapePressed())
                        {
                            CloseLaptopChatSession();
                        }
                        return;
                    }
                    if (WasEscapePressed())
                    {
                        if (currentAerialMode != AerialViewMode.GroundFirstPerson)
                        {
                            SetAerialViewMode(AerialViewMode.GroundFirstPerson);
                            return;
                        }
                        if (isFideicomisoCameraPipOpen)
                        {
                            CloseFideicomisoCameraEasterEgg();
                            return;
                        }
                        OpenPauseMenu();
                        return;
                    }
                    if (WasF1Pressed())
                    {
                        OpenControlsGuide(PrimaryUIState.Exploration);
                        return;
                    }
                    if (WasJournalKeyPressed())
                    {
                        OpenDiscoveryJournal(PrimaryUIState.Exploration);
                        return;
                    }
                    bool inBackroomsNow = IsInBackroomsMode();
                    if (inBackroomsNow != lastKnownInBackrooms)
                    {
                        lastKnownInBackrooms = inBackroomsNow;
                        cachedKeypadDoors = null;
                        cachedPrimaryClues = null;
                        currentAimedArtifact = null;
                        currentAimedPrimaryClue = null;
                        currentAimedLaptopChat = null;
                        currentNearbyBackroomsExit = null;
                        currentNearbyElevatorDoor = null;
                        activePassengerElevator = null;
                        if (!inBackroomsNow)
                        {
                            if (activePrimaryClueModal != null)
                            {
                                activePrimaryClueModal.CancelOrClose();
                                activePrimaryClueModal = null;
                            }
                            if (activeLaptopChat != null)
                            {
                                CloseLaptopChatSession();
                            }
                            // Clear any transient Remanencia in-world feedback banner when returning to the surface world
                            interactionFeedbackMessage = null;
                            interactionFeedbackUntilTime = -1f;
                        }
                    }

                    bool suppressSurface = IsAerialViewSuppressed();
                    if (suppressSurface && currentAerialMode != AerialViewMode.GroundFirstPerson)
                    {
                        SetAerialViewMode(AerialViewMode.GroundFirstPerson);
                    }

                    if (!suppressSurface && WasDroneKeyPressed())
                    {
                        if (currentAerialMode == AerialViewMode.DroneFreeFlight)
                        {
                            SetAerialViewMode(AerialViewMode.GroundFirstPerson);
                        }
                        else
                        {
                            SetAerialViewMode(AerialViewMode.DroneFreeFlight);
                        }
                        return;
                    }
                    if (!suppressSurface && WasSatelliteKeyPressed())
                    {
                        if (currentAerialMode == AerialViewMode.SatelliteTopDown)
                        {
                            SetAerialViewMode(AerialViewMode.GroundFirstPerson);
                        }
                        else
                        {
                            SetAerialViewMode(AerialViewMode.SatelliteTopDown);
                        }
                        return;
                    }

                    // Modalidad 1: 3D Free-Flying Drone Update
                    if (currentAerialMode == AerialViewMode.DroneFreeFlight)
                    {
                        HandleDroneFreeFlightUpdate();
                        UpdateFideicomisoPlayerSelfAvatarProxy();
                        return;
                    }

                    // Modalidad 2: Google Maps Satellite Top-Down Update
                    if (currentAerialMode == AerialViewMode.SatelliteTopDown)
                    {
                        HandleSatelliteTopDownUpdate();
                        UpdateFideicomisoPlayerSelfAvatarProxy();
                        return;
                    }

                    if (!inBackroomsNow && !IsAerialViewSuppressed() && WasToggleMapPressed())
                    {
                        ShowMinimap = !showMinimap;
                    }

                    if (WasTogglePipCursorKeyPressed())
                    {
                        LockCursor(!isCursorLocked);
                    }

                    // Secret Easter Egg: clicking on Bridge_Fideicomiso_Camera_VistaSur opens the live CCTV / YouTube PiP monitor
                    if (WasMouseClickPressed())
                    {
                        if (TryTriggerFideicomisoCameraEasterEggClick())
                        {
                            break;
                        }
                        if (TryTriggerKeypadDoorClick())
                        {
                            break;
                        }

                        if (!isCursorLocked)
                        {
                            // Keep cursor unlocked if the player clicked inside the open CCTV PiP window, Google Maps Launcher card, or Minimap card
                            bool clickedInteractiveHud =
                                (isFideicomisoCameraPipOpen && IsMouseInsideFideicomisoPipWindow()) ||
                                IsMouseInsideGoogleMapsLauncherCard() ||
                                (showMinimap && IsMouseInsideMinimapCard());

                            if (!clickedInteractiveHud)
                            {
                                LockCursor(true);
                            }
                        }
                    }

                    bool isBackroomsTrans = cachedBackroomsTransition != null && cachedBackroomsTransition.IsTransitioning;
                    if (!isBackroomsTrans)
                    {
                        HandleLook();
                        HandleMovement();
                    }
                    HandleFlashlightToggleAndSewerProximity();
                    if (!IsInBackroomsOrTransitioning() && !SewerTunnelDoorController.IsPlayerInTunnel)
                    {
                        SyncAuthoritativeMovementIntentIfNeeded();
                        UpdateFideicomisoPlayerSelfAvatarProxy();
                        UpdateMiniSatellitePreviewRender();
                    }
                    HandleInteractionProximity();

                    if (WasInteractPressed())
                    {
                        if (inBackroomsNow && currentNearbyBackroomsExit != null)
                        {
                            // Implementation 07.13: Remanencia interior entrance is entry-only; pressing [E] never triggers exit.
                            currentNearbyBackroomsExit.TriggerEntryOnlyFeedback(currentLanguage == "es");
                        }
                        else if (inBackroomsNow && currentNearbyElevatorDoor != null)
                        {
                            // Implementation 07.29 / 07.30: Bay 1 passenger elevator doors, hall calls & cabin destination.
                            currentNearbyElevatorDoor.Interact(characterController);
                        }
                        else if (inBackroomsNow && currentAimedLaptopChat != null)
                        {
                            OpenLaptopChatSession(currentAimedLaptopChat);
                        }
                        else if (inBackroomsNow && currentAimedPrimaryClue != null)
                        {
                            if (!currentAimedPrimaryClue.IsActiveGameplayInteractable)
                            {
                                // Locked clue (e.g., RiemannBadge before Camila disclosure)
                            }
                            else
                            {
                                activePrimaryClueModal = currentAimedPrimaryClue;
                                activePrimaryClueModal.OpenInspection();
                                if (activePrimaryClueModal.ClueKind == PrimaryClueKind.RiemannBadge &&
                                    activePrimaryClueModal.IsOpen)
                                {
                                    if (activePrimaryClueModal.CompleteRiemannBadgeExamination(out bool firstPostCamilaRead) &&
                                        firstPostCamilaRead)
                                    {
                                        TriggerPostCamilaBadgeResponseCue();
                                    }
                                }
                                LockCursor(false);
                            }
                        }
                        else if (!inBackroomsNow && currentNearbyManhole != null)
                        {
                            currentNearbyManhole.TriggerClimb(this, currentManholeGoingDown);
                        }
                        else if (!inBackroomsNow && currentNearbyOutflowGate != null)
                        {
                            currentNearbyOutflowGate.ToggleGate();
                        }
                        else if (!inBackroomsNow && currentNearbyChihuasEmergencyDoor != null)
                        {
                            currentNearbyChihuasEmergencyDoor.TryOpenFromInside(transform.position);
                        }
                        else if (!inBackroomsNow && currentNearbyTunnelDoor != null)
                        {
                            currentNearbyTunnelDoor.ToggleDoor();
                        }
                        else if (!inBackroomsNow && currentNearbyTunnelGenerator != null)
                        {
                            currentNearbyTunnelGenerator.Interact();
                        }
                        else if (!inBackroomsNow && currentNearbyTunnelFuelCan != null)
                        {
                            currentNearbyTunnelFuelCan.Collect();
                        }
                        else if (!inBackroomsNow && currentNearbyElPasoOneWayDoor != null)
                        {
                            currentNearbyElPasoOneWayDoor.TryInteractFromPosition(transform.position, playSound: true);
                        }
                        else if (!inBackroomsNow && ShouldPreferKeypadDoorOverNpc())
                        {
                            InteractWithKeypadDoor(currentNearbyKeypadDoor);
                        }
                        else if (!inBackroomsNow && currentNearbyPoint != null)
                        {
                            OpenInteractionModal(currentNearbyPoint);
                        }
                        else if (currentNearbyKeypadDoor != null)
                        {
                            InteractWithKeypadDoor(currentNearbyKeypadDoor);
                        }
                    }
                    break;
            }
        }

        #region Movement & Exploration

        private void HandleMovement()
        {
            Vector2 input = GetMovementInput();
            bool isSprinting = IsSprintPressed();
            float currentSpeed = isSprinting ? sprintSpeed : walkSpeed;

            Vector3 moveDirection = transform.forward * input.y + transform.right * input.x;
            if (moveDirection.sqrMagnitude > 1.0f)
            {
                moveDirection.Normalize();
            }

            bool ridingPassengerElevator = false;
            float elevatorDeltaY = 0f;
            bool elevatorNeedsCommit = false;
            if (IsInBackroomsMode() || transform.position.y < -35.0f)
            {
                if (activePassengerElevator == null)
                {
                    activePassengerElevator = FindFirstObjectByType<RemanenciaPassengerElevatorController>();
                }
                if (activePassengerElevator != null &&
                    activePassengerElevator.TryConsumePassengerTransportForPlayer(
                        characterController, out elevatorDeltaY, out bool suppressGravity, out elevatorNeedsCommit))
                {
                    ridingPassengerElevator = suppressGravity;
                }
            }

            Vector3 preMovePos = transform.position;
            if (ridingPassengerElevator)
            {
                // Implementation 07.30: Synchronized passenger vertical transport via the single CharacterController.Move()
                // call per frame (zero transform teleport, zero reparenting, preserves WASD + cabin collision).
                verticalVelocity = 0f;
                float appliedElevatorY = elevatorDeltaY < 0f ? elevatorDeltaY - 0.005f : elevatorDeltaY;
                Vector3 frameDisplacement = (moveDirection * currentSpeed * Time.deltaTime) + (Vector3.up * appliedElevatorY);
                characterController.Move(frameDisplacement);
                if (elevatorNeedsCommit && activePassengerElevator != null)
                {
                    activePassengerElevator.CommitAfterPlayerMove();
                }
            }
            else
            {
                if (characterController.isGrounded)
                {
                    verticalVelocity = -1.5f; // Snap to ground and curbs
                    if (transform.position.y >= -10.5f)
                    {
                        lastSafeGroundedPosition = transform.position;
                        hasSafeGroundedPosition = true;
                    }
                }
                else
                {
                    verticalVelocity -= gravity * Time.deltaTime;
                }

                Vector3 finalVelocity = (moveDirection * currentSpeed) + (Vector3.up * verticalVelocity);
                characterController.Move(finalVelocity * Time.deltaTime);
            }

            // Compute actual collision-resolved horizontal displacement so pushing against solid walls
            // never sends phantom forward movement intent to the backend integrator.
            Vector2 actualDeltaXZ = new Vector2(transform.position.x - preMovePos.x, transform.position.z - preMovePos.z);
            float expectedMoveDist = moveDirection.magnitude * currentSpeed * Time.deltaTime;
            if (expectedMoveDist > 0.0001f && actualDeltaXZ.magnitude > expectedMoveDist * 0.15f)
            {
                float ratio = Mathf.Clamp01(actualDeltaXZ.magnitude / expectedMoveDist);
                lastActualPlanarMoveDirection = actualDeltaXZ.normalized * ratio;
            }
            else
            {
                lastActualPlanarMoveDirection = Vector2.zero;
            }

            // Void-fall recovery safety guard (bypassed while exploring Backrooms at Y=-50m & allows underground sewers/vault down to Y=-10m!)
            if (!IsInBackroomsOrTransitioning() && transform.position.y < -13.0f && hasSafeGroundedPosition && characterController != null)
            {
                bool wasEnabled = characterController.enabled;
                characterController.enabled = false;
                transform.position = lastSafeGroundedPosition + Vector3.up * 0.1f;
                verticalVelocity = 0f;
                lastActualPlanarMoveDirection = Vector2.zero;
                characterController.enabled = wasEnabled;
            }
        }

        private void HandleLook()
        {
            if (!isCursorLocked) return;

            Vector2 look = GetLookInput();

            // Horizontal rotation (player body)
            transform.Rotate(0f, look.x * mouseSensitivity, 0f);

            // Vertical rotation (camera pitch)
            if (playerCamera != null)
            {
                verticalRotation -= look.y * mouseSensitivity;
                verticalRotation = Mathf.Clamp(verticalRotation, -upDownLookLimit, upDownLookLimit);
                playerCamera.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
            }
        }

        private bool IsPlayerInUndergroundSewer()
        {
            if (UndergroundSewerAtmosphereController.ActiveInstance != null &&
                UndergroundSewerAtmosphereController.ActiveInstance.IsPlayerUnderground)
            {
                return true;
            }
            float py = transform.position.y;
            return py < -0.95f && py > -20f;
        }

        private bool ShouldHideNpcForCurrentElevation(InteractionPoint pt)
        {
            if (pt == null) return true;
            float npcY = pt.transform.position.y;
            float playerY = transform.position.y;
            // While inside the underground storm-drain network, never leak surface NPC nameplates, radar, or prompts through the ceiling!
            if (IsPlayerInUndergroundSewer() && npcY > -0.85f) return true;
            // Also guard in reverse (or across major elevation separation > 2.6m)
            if (Mathf.Abs(npcY - playerY) > 2.6f) return true;
            return false;
        }

        private void HandleInteractionProximity()
        {
            if (cachedInteractionPoints == null || cachedInteractionPoints.Length == 0)
            {
                cachedInteractionPoints = FindObjectsByType<InteractionPoint>(FindObjectsSortMode.None);
            }
            InteractionPoint[] points = cachedInteractionPoints;
            InteractionPoint nearest = null;
            float nearestDist = float.MaxValue;

            Vector3 playerPos = transform.position;

            foreach (var point in points)
            {
                if (point == null || point.interactionTemporarilyDisabled || point.IsSuppressedOutsideServiceHours() || ShouldHideNpcForCurrentElevation(point)) continue;
                if (!CanPlayerInteractWithPointAtPosition(point, playerPos)) continue;
                float dist = Vector3.Distance(point.transform.position, playerPos);
                float radius = GetEffectiveInteractionRadius(point);

                if (dist <= radius && dist < nearestDist)
                {
                    nearest = point;
                    nearestDist = dist;
                }
            }

            if (currentNearbyPoint != nearest)
            {
                if (currentNearbyPoint != null) currentNearbyPoint.SetHighlighted(false);
                currentNearbyPoint = nearest;
                if (currentNearbyPoint != null) currentNearbyPoint.SetHighlighted(true);
            }

            // Detect nearby 6-digit electronic keypad doors & interior artifacts
            if (cachedKeypadDoors == null || cachedKeypadDoors.Length == 0)
            {
                cachedKeypadDoors = FindObjectsByType<SecretKeypadDoorController>(FindObjectsSortMode.None);
            }

            // Player can inspect Backrooms/Secret Room artifacts inside those spaces,
            // and underground maintenance clues strictly when physically inside the underground sewer.
            bool inBackrooms = IsInBackroomsMode();
            bool inUndergroundSewer = !inBackrooms && IsPlayerInUndergroundSewer();
            bool isInsideSecretRoom = inBackrooms || (playerPos.x < -12.02f && playerPos.z >= -13.52f && playerPos.z <= -11.15f);

            currentNearbyBackroomsExit = null;
            currentNearbyElevatorDoor = null;
            if (inBackrooms)
            {
                BackroomsExitDoorTrigger exitDoor = FindFirstObjectByType<BackroomsExitDoorTrigger>();
                if (exitDoor != null && exitDoor.IsWithinRange(playerPos))
                {
                    currentNearbyBackroomsExit = exitDoor;
                }

                Vector3 camFwd = playerCamera != null ? playerCamera.forward : transform.forward;
                RemanenciaElevatorDoorInteractable[] elevInteractables =
                    FindObjectsByType<RemanenciaElevatorDoorInteractable>(FindObjectsSortMode.None);
                float bestElevDist = float.MaxValue;
                for (int i = 0; i < elevInteractables.Length; i++)
                {
                    var ei = elevInteractables[i];
                    if (ei == null || !ei.isActiveAndEnabled) continue;
                    if (!ei.IsAvailableForPlayer(playerPos, camFwd)) continue;
                    float d = Vector3.Distance(playerPos, ei.transform.position);
                    if (d < bestElevDist)
                    {
                        bestElevDist = d;
                        currentNearbyElevatorDoor = ei;
                    }
                }
            }

            currentAimedArtifact = null;
            currentAimedPrimaryClue = null;
            currentAimedAuxPhone = null;
            currentAimedLaptopChat = null;
            SecretKeypadDoorController aimedDoor = null;
            InteractionPoint aimedPoint = null;
            if (playerCamera != null)
            {
                Camera cam = playerCamera.GetComponent<Camera>();
                if (cam != null)
                {
                    Ray centerRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

                    // Measure closest solid obstacle along ray so triggers behind closed doors or walls can NEVER be seen or clicked!
                    float maxSolidDist = 2.75f;
                    if (Physics.Raycast(centerRay, out RaycastHit solidHit, 2.75f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        maxSolidDist = solidHit.distance + 0.05f;
                    }

                    RaycastHit[] hits = Physics.RaycastAll(centerRay, 2.75f, ~0, QueryTriggerInteraction.Collide);
                    float bestArtDist = float.MaxValue;
                    float bestPrimaryClueDist = float.MaxValue;
                    float bestAuxPhoneDist = float.MaxValue;
                    float bestLaptopDist = float.MaxValue;
                    float bestAimDoorDist = float.MaxValue;
                    float bestAimPointDist = float.MaxValue;
                    for (int i = 0; i < hits.Length; i++)
                    {
                        Collider c = hits[i].collider;
                        if (c == null) continue;
                        if (hits[i].distance > maxSolidDist) continue;

                        // Scope-gated artifact & environmental clue inspection (protected by solid-obstacle maxSolidDist!)
                        var art = c.GetComponentInParent<SecretContainmentArtifactDescriptor>();
                        if (art != null && !ProgressionIds.IsRetiredRealityBridgeEvidence(art.artifactId) && hits[i].distance < bestArtDist)
                        {
                            bool scopeAllowed = art.inspectionScope == ArtifactInspectionScope.UndergroundSewer
                                ? inUndergroundSewer
                                : isInsideSecretRoom;
                            if (scopeAllowed)
                            {
                                bestArtDist = hits[i].distance;
                                currentAimedArtifact = art;
                            }
                        }

                        var pc = c.GetComponentInParent<RemanenciaPrimaryClueInteractable>();
                        if (pc != null && pc.IsActiveGameplayInteractable && isInsideSecretRoom && pc.IsWithinInteractionRange(playerPos) && hits[i].distance < bestPrimaryClueDist)
                        {
                            bestPrimaryClueDist = hits[i].distance;
                            currentAimedPrimaryClue = pc;
                        }

                        var auxPhone = c.GetComponentInParent<RemanenciaAuxDeskPhone>();
                        if (auxPhone != null && isInsideSecretRoom && auxPhone.IsWithinInteractionRange(playerPos) && hits[i].distance < bestAuxPhoneDist)
                        {
                            var coord = HotelNarrativeCoordinator.EnsureOnPhone(auxPhone);
                            if (coord != null && coord.CanAnswerPhone)
                            {
                                bestAuxPhoneDist = hits[i].distance;
                                currentAimedAuxPhone = auxPhone;
                                cachedHotelCoordinator = coord;
                            }
                        }

                        var laptopChat = c.GetComponentInParent<RemanenciaLaptopChatController>();
                        if (laptopChat != null && laptopChat.CanInteract && isInsideSecretRoom && laptopChat.IsWithinInteractionRange(playerPos) && hits[i].distance < bestLaptopDist)
                        {
                            bestLaptopDist = hits[i].distance;
                            currentAimedLaptopChat = laptopChat;
                        }

                        var kd = c.GetComponentInParent<SecretKeypadDoorController>();
                        if (kd != null && hits[i].distance < bestAimDoorDist)
                        {
                            // Never target interior safes (allowInteriorSafetyBypass == false) while standing outside on the street
                            if (!kd.allowInteriorSafetyBypass && !isInsideSecretRoom) continue;

                            bool validDoorTarget = kd.ShouldUseStealthPromptMode(playerPos)
                                ? kd.IsDirectStealthKeypadAim(playerPos, hits[i].point)
                                : kd.IsWithinInteractionRange(playerPos);

                            if (validDoorTarget)
                            {
                                bestAimDoorDist = hits[i].distance;
                                aimedDoor = kd;
                            }
                        }

                        var ip = c.GetComponentInParent<InteractionPoint>();
                        if (ip != null && !ip.IsSuppressedOutsideServiceHours() && !ShouldHideNpcForCurrentElevation(ip) &&
                            CanPlayerInteractWithPointAtPosition(ip, playerPos) && hits[i].distance < bestAimPointDist)
                        {
                            float ipRadius = GetEffectiveInteractionRadius(ip);
                            if (Vector3.Distance(ip.transform.position, playerPos) <= ipRadius)
                            {
                                bestAimPointDist = hits[i].distance;
                                aimedPoint = ip;
                            }
                        }
                    }
                }
            }
            // Wall-safe proximity + look-cone assist for small floor-level Remanencia primary clues (e.g. Hotel_Evidence_RiemannRemains)
            if (isInsideSecretRoom && currentAimedPrimaryClue == null && playerCamera != null)
            {
                if (cachedPrimaryClues == null)
                {
                    cachedPrimaryClues = FindObjectsByType<RemanenciaPrimaryClueInteractable>(FindObjectsSortMode.None);
                }
                if (cachedPrimaryClues != null && cachedPrimaryClues.Length > 0)
                {
                    Vector3 camOrigin = playerCamera.position;
                    Vector3 camForward = playerCamera.forward;
                    float bestScore = float.MaxValue;
                    for (int i = 0; i < cachedPrimaryClues.Length; i++)
                    {
                        RemanenciaPrimaryClueInteractable pc = cachedPrimaryClues[i];
                        if (pc == null || !pc.isActiveAndEnabled || !pc.IsActiveGameplayInteractable) continue;
                        if (!pc.IsWithinInteractionRange(playerPos)) continue;

                        Vector3 targetPoint = pc.transform.position + Vector3.up * 0.14f;
                        Vector3 toTarget = targetPoint - camOrigin;
                        float dist = toTarget.magnitude;
                        if (dist < 0.05f || dist > 3.10f) continue;

                        float lookDot = Vector3.Dot(camForward, toTarget / dist);
                        if (lookDot < 0.80f) continue;

                        // Confirm no solid wall/furniture blocks line of sight to the remains
                        bool occluded = false;
                        if (Physics.Linecast(camOrigin, targetPoint, out RaycastHit losHit, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (losHit.collider != null &&
                                !losHit.collider.transform.IsChildOf(transform) &&
                                !losHit.collider.transform.IsChildOf(pc.transform) &&
                                Vector3.Distance(losHit.point, targetPoint) > 0.25f)
                            {
                                occluded = true;
                            }
                        }
                        if (occluded) continue;

                        float score = dist * (1.5f - lookDot);
                        if (score < bestScore)
                        {
                            bestScore = score;
                            currentAimedPrimaryClue = pc;
                        }
                    }
                }
            }

            currentAimedKeypadDoor = aimedDoor;
            currentAimedInteractionPoint = aimedPoint;

            if (currentAimedArtifact != null &&
                !string.IsNullOrEmpty(currentAimedArtifact.artifactId) &&
                !ProgressionIds.IsRetiredRealityBridgeEvidence(currentAimedArtifact.artifactId) &&
                currentAimedArtifact.artifactId != lastRecordedArtifactId)
            {
                lastRecordedArtifactId = currentAimedArtifact.artifactId;
                if (Application.isPlaying)
                {
                    PlayerProgressionService.Shared.RecordEvidenceInspected(currentAimedArtifact.artifactId);
                }
            }
            else if (currentAimedArtifact == null)
            {
                lastRecordedArtifactId = null;
            }

            SecretKeypadDoorController nearestDoor = aimedDoor;
            if (nearestDoor == null && cachedKeypadDoors != null)
            {
                float bestScore = float.MaxValue;
                Vector3 lookFwd = playerCamera != null ? playerCamera.forward : transform.forward;
                foreach (var door in cachedKeypadDoors)
                {
                    if (door == null) continue;
                    if (!door.allowInteriorSafetyBypass && !isInsideSecretRoom) continue;
                    if (door.ShouldUseStealthPromptMode(playerPos)) continue;
                    if (!door.IsWithinInteractionRange(playerPos)) continue;
                    float d = Vector3.Distance(door.keypadInteractionAnchor, playerPos);
                    Vector3 toDoor = (door.keypadInteractionAnchor - (playerPos + Vector3.up * 1.1f)).normalized;
                    float alignmentBonus = Vector3.Dot(lookFwd, toDoor) > 0.35f ? -0.55f : 0f;
                    float score = d + alignmentBonus;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        nearestDoor = door;
                    }
                }
            }
            currentNearbyKeypadDoor = nearestDoor;
        }

        /// <summary>
        /// Decides whether the nearby SecretKeypadDoorController should take [E] and HUD prompt priority
        /// over a co-located NPC InteractionPoint (e.g., El Riman standing beside the Mysterious Door)
        /// strictly based on where the player's reticle / camera gaze is pointed.
        /// </summary>
        private bool ShouldPreferKeypadDoorOverNpc()
        {
            if (currentNearbyKeypadDoor == null) return false;
            if (currentNearbyPoint == null) return true;

            Vector3 eyeOrigin = playerCamera != null ? playerCamera.position : (transform.position + Vector3.up * 1.55f);
            Vector3 lookFwd = playerCamera != null ? playerCamera.forward : transform.forward;
            bool aimingDoor = (currentAimedKeypadDoor != null && currentAimedKeypadDoor == currentNearbyKeypadDoor);
            bool aimingNpc = (currentAimedInteractionPoint != null && currentAimedInteractionPoint == currentNearbyPoint);

            return EvaluatePreferKeypadDoorOverNpc(
                eyeOrigin,
                lookFwd,
                currentNearbyKeypadDoor.keypadInteractionAnchor,
                currentNearbyPoint.transform.position + Vector3.up * 1.15f,
                aimingDoor,
                aimingNpc);
        }

        /// <summary>
        /// Pure deterministic gaze-priority resolver shared by HUD prompts, [E] handling, and automated tests.
        /// </summary>
        public static bool EvaluatePreferKeypadDoorOverNpc(
            Vector3 eyeOrigin,
            Vector3 lookForward,
            Vector3 doorAnchorPos,
            Vector3 npcLookPos,
            bool aimingAtDoorDirectly,
            bool aimingAtNpcDirectly)
        {
            if (aimingAtDoorDirectly && !aimingAtNpcDirectly) return true;
            if (aimingAtNpcDirectly && !aimingAtDoorDirectly) return false;

            Vector3 fwd = lookForward.sqrMagnitude > 0.0001f ? lookForward.normalized : Vector3.forward;
            Vector3 toDoor = doorAnchorPos - eyeOrigin;
            Vector3 toNpc = npcLookPos - eyeOrigin;
            float dotDoor = toDoor.sqrMagnitude > 0.0001f ? Vector3.Dot(fwd, toDoor.normalized) : -1f;
            float dotNpc = toNpc.sqrMagnitude > 0.0001f ? Vector3.Dot(fwd, toNpc.normalized) : -1f;
            return dotDoor > dotNpc + 0.03f;
        }

        #endregion

        #region Modal & Dialogue Flow

        public void OpenInteractionModal(InteractionPoint point)
        {
            if (point == null || point.interactionTemporarilyDisabled || point.IsSuppressedOutsideServiceHours()) return;
            if (!CanPlayerInteractWithPointAtPosition(point, transform.position)) return;
            if (currentState == PrimaryUIState.PauseMenu ||
                currentState == PrimaryUIState.ControlsGuide ||
                currentState == PrimaryUIState.Journal) return;

            if (point.category == InteractionCategory.Informational || string.IsNullOrEmpty(point.characterId))
            {
                OpenAuthorizedInteractionModal(point);
                return;
            }

            // El Señor de Los Suelos operates underground in the 1958 sewer collector
            // (where World Core's 2D surface player movement model does not track
            // vertical manhole climbs or staircase slopes) and follows an offline-first
            // contract for payment. Authorize directly against his controller state
            // (already synced from /api/world/peripheral-npcs/el-senor-de-los-suelos/state
            // with deterministic fallback) and 3D Unity proximity.
            if (string.Equals(point.characterId, ElSenorRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                var senorCtrl = point.GetComponent<ElSenorPeripheralController>() ?? FindFirstObjectByType<ElSenorPeripheralController>();
                bool isEsSenor = currentLanguage == "es";
                if (senorCtrl == null || !senorCtrl.IsPresentInScene || !point.canInteract)
                {
                    ShowInteractionFeedback(
                        isEsSenor
                            ? "El Señor de Los Suelos no está disponible para conversar en este momento."
                            : "El Señor de Los Suelos is not available to talk right now.",
                        new Color(1f, 0.72f, 0.25f));
                    return;
                }

                float distToSenor = Vector3.Distance(transform.position, point.transform.position);
                float maxLocalDist = Mathf.Max(point.interactionRadius + 1.75f, 4.25f);
                if (distToSenor > maxLocalDist)
                {
                    ShowInteractionFeedback(
                        isEsSenor
                            ? $"Estás demasiado lejos de El Señor de Los Suelos ({distToSenor:F1} m). Acércate para hablar."
                            : $"Too far from El Señor de Los Suelos ({distToSenor:F1} m). Move closer to talk.",
                        new Color(1f, 0.72f, 0.25f));
                    return;
                }

                OpenAuthorizedInteractionModal(point);
                return;
            }

            if (isInteractionValidationPending)
            {
                return;
            }

            EnsureApiClient();
            if (apiClient == null)
            {
                bool isEs = currentLanguage == "es";
                ShowInteractionFeedback(
                    isEs
                        ? "No se pudo validar la interacción: ApiClient no disponible."
                        : "Unable to validate interaction: ApiClient is unavailable.",
                    new Color(1f, 0.42f, 0.42f));
                return;
            }

            isInteractionValidationPending = true;
            pendingInteractionNpcId = point.characterId;
            StartCoroutine(ValidateAndOpenNpcInteractionRoutine(point));
        }

        private IEnumerator ValidateAndOpenNpcInteractionRoutine(InteractionPoint point)
        {
            // Wait for any active movement intent request to finish first to preserve strict ordering
            float inFlightWait = 0f;
            while (isMovementIntentInFlight && inFlightWait < 3.0f)
            {
                inFlightWait += Time.unscaledDeltaTime;
                yield return null;
            }

            // Flush final movement intent (or idle anchor) and reconcile canonical World Core position
            Vector2 flushDir = wasMovingLastTick ? lastPlanarMoveDirection : Vector2.zero;
            bool flushSprint = wasMovingLastTick && lastSprintState;
            wasMovingLastTick = false;

            bool moveSyncDone = false;
            string moveSyncError = null;
            int seq = ++movementSequenceNumber;
            isMovementIntentInFlight = true;

            apiClient.SendPlayerMovementIntent(
                AuthoritativePlayerId,
                flushDir,
                flushSprint,
                seq,
                res =>
                {
                    isMovementIntentInFlight = false;
                    ApplyAuthoritativeMovementResponse(res);
                    moveSyncDone = true;
                },
                err =>
                {
                    isMovementIntentInFlight = false;
                    moveSyncError = err;
                    moveSyncDone = true;
                });

            float syncWait = 0f;
            while (!moveSyncDone && syncWait < 3.0f)
            {
                syncWait += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!string.IsNullOrEmpty(moveSyncError))
            {
                isInteractionValidationPending = false;
                pendingInteractionNpcId = null;
                bool isEsErr = currentLanguage == "es";
                ShowInteractionFeedback(
                    isEsErr
                        ? $"Error al sincronizar movimiento con el servidor: {moveSyncError}"
                        : $"Server movement sync error: {moveSyncError}",
                    new Color(1f, 0.42f, 0.42f));
                yield break;
            }

            string requestId = Guid.NewGuid().ToString("N");
            bool validationDone = false;
            NpcInteractionValidationResponseDto validationResponse = null;
            string validationError = null;

            apiClient.ValidateNpcInteraction(
                AuthoritativePlayerId,
                point.characterId,
                "talk",
                requestId,
                res =>
                {
                    validationResponse = res;
                    validationDone = true;
                },
                err =>
                {
                    validationError = err;
                    validationDone = true;
                });

            while (!validationDone)
            {
                yield return null;
            }

            isInteractionValidationPending = false;
            pendingInteractionNpcId = null;

            bool isEs = currentLanguage == "es";

            if (!string.IsNullOrEmpty(validationError))
            {
                ShowInteractionFeedback(
                    isEs
                        ? $"Error del servidor al validar interacción: {validationError}"
                        : $"Server validation error: {validationError}",
                    new Color(1f, 0.42f, 0.42f));
                yield break;
            }

            if (validationResponse == null || !validationResponse.allowed)
            {
                string serverMsg = "";
                if (validationResponse?.message != null)
                {
                    serverMsg = isEs
                        ? (!string.IsNullOrEmpty(validationResponse.message.es) ? validationResponse.message.es : validationResponse.message.en)
                        : (!string.IsNullOrEmpty(validationResponse.message.en) ? validationResponse.message.en : validationResponse.message.es);
                }

                if (string.IsNullOrEmpty(serverMsg))
                {
                    serverMsg = isEs
                        ? "Interacción rechazada por el servidor autoritativo."
                        : "Interaction rejected by the authoritative server.";
                }

                ShowInteractionFeedback(serverMsg, new Color(1f, 0.72f, 0.25f));
                yield break;
            }

            if (validationResponse.interactionContext != null)
            {
                ApplyInteractionContextToPoint(point, validationResponse.interactionContext);
            }

            OpenAuthorizedInteractionModal(point);
        }

        private void OpenAuthorizedInteractionModal(InteractionPoint point)
        {
            if (currentState == PrimaryUIState.PauseMenu ||
                currentState == PrimaryUIState.ControlsGuide ||
                currentState == PrimaryUIState.Journal) return;

            activeModalPoint = point;
            currentState = PrimaryUIState.Dialogue;
            requestErrorMessage = null;
            interactionFeedbackMessage = null;
            currentInputText = "";
            isDialogueHistoryDrawerOpen = false;
            speechBubbleScrollPosition = Vector2.zero;
            LockCursor(false);

            EnsureMovementController();
            if (movementController != null)
            {
                movementController.SetActivePlayerInteractionNpc(point.characterId ?? "");
            }

            // El Señor and El Riman share the PeripheralResident category but
            // have separate controllers: branch on characterId first, so opening
            // El Señor's dialogue never notifies El Riman's controller (and
            // vice versa). Without this, talking to El Señor would freeze El Riman.
            if (string.Equals(point.characterId, ElSenorRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                var senorCtrl = point.GetComponent<ElSenorPeripheralController>() ?? FindFirstObjectByType<ElSenorPeripheralController>();
                if (senorCtrl != null)
                {
                    senorCtrl.NotifyDialogueState(true);
                }
            }
            else if (string.Equals(point.characterId, ElYuriRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                var yuriCtrl = point.GetComponent<ElYuriPeripheralController>() ?? FindFirstObjectByType<ElYuriPeripheralController>();
                if (yuriCtrl != null)
                {
                    yuriCtrl.NotifyDialogueState(true);
                }
            }
            else if (string.Equals(point.characterId, ElGueroMustangRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                var mustangCtrl = point.GetComponent<ElGueroMustangPeripheralController>() ?? FindFirstObjectByType<ElGueroMustangPeripheralController>();
                if (mustangCtrl != null)
                {
                    mustangCtrl.NotifyDialogueState(true);
                }
            }
            else if (string.Equals(point.characterId, ElRimanRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase) ||
                point.category == InteractionCategory.PeripheralResident)
            {
                var rimanCtrl = point.GetComponent<ElRimanPeripheralController>() ?? FindFirstObjectByType<ElRimanPeripheralController>();
                if (rimanCtrl != null)
                {
                    rimanCtrl.NotifyDialogueState(true);
                }
            }

            RefreshIndividualNpcActivity(point);
            RefreshIndividualNpcInteractionContext(point);
            if (apiClient != null && !string.IsNullOrEmpty(point.characterId))
            {
                apiClient.GetNpcMovement(
                    point.characterId,
                    res =>
                    {
                        if (res != null && res.success && res.movement != null && movementController != null)
                        {
                            movementController.ApplySingleNpcSnapshot(res.movement, snapImmediately: false);
                        }
                    },
                    _ => { });
            }
            EnsureInitialGreeting(point);
            if (movementController != null && !string.IsNullOrEmpty(point.characterId))
            {
                movementController.TriggerNpcGreeting(point.characterId);
            }

            // If opening Elena's Kiosk, fetch fresh official wait times
            if (point.category == InteractionCategory.BorderConcierge)
            {
                FetchLiveBorderWaitTimes(false);
            }
            else if (point.category == InteractionCategory.CitizenService)
            {
                if (citizenReportStep == CitizenReportWorkflowStep.ReceiptSuccess)
                {
                    citizenReportStep = CitizenReportWorkflowStep.Consultation;
                }
            }
        }

        private void ShowInteractionFeedback(string message, Color color, float durationSeconds = 5.0f)
        {
            interactionFeedbackMessage = message;
            interactionFeedbackColor = color;
            interactionFeedbackUntilTime = Time.unscaledTime + durationSeconds;
        }

        private void SyncAuthoritativeMovementIntentIfNeeded()
        {
            if (apiClient == null || isMovementIntentInFlight) return;

            bool isSprinting = IsSprintPressed();
            // Use collision-resolved horizontal motion from CharacterController.Move so pushing
            // against any solid wall (e.g. inside Óptica Fashion) sends zero movement intent.
            Vector2 planarDir = lastActualPlanarMoveDirection;
            bool isMovingNow = planarDir.sqrMagnitude > 0.0001f;

            // Transition idle -> moving: send zero-direction anchor to start server delta measurement accurately
            if (isMovingNow && !wasMovingLastTick)
            {
                wasMovingLastTick = true;
                lastPlanarMoveDirection = planarDir;
                lastSprintState = isSprinting;
                DispatchMovementIntent(Vector2.zero, false);
                return;
            }

            // Transition moving -> idle: flush last active direction once to conclude segment
            if (!isMovingNow && wasMovingLastTick)
            {
                Vector2 closingDir = lastPlanarMoveDirection;
                bool closingSprint = lastSprintState;
                wasMovingLastTick = false;
                lastPlanarMoveDirection = Vector2.zero;
                lastSprintState = false;
                DispatchMovementIntent(closingDir, closingSprint);
                return;
            }

            if (!isMovingNow)
            {
                return;
            }

            float elapsed = Time.unscaledTime - lastMovementIntentSendTime;
            bool directionChanged = (planarDir - lastPlanarMoveDirection).sqrMagnitude > 0.04f || isSprinting != lastSprintState;

            if (elapsed >= MovementSyncIntervalSeconds || directionChanged)
            {
                lastPlanarMoveDirection = planarDir;
                lastSprintState = isSprinting;
                DispatchMovementIntent(planarDir, isSprinting);
            }
        }

        private void DispatchMovementIntent(Vector2 planarDir, bool isSprinting)
        {
            int seq = ++movementSequenceNumber;
            isMovementIntentInFlight = true;
            lastMovementIntentSendTime = Time.unscaledTime;

            apiClient.SendPlayerMovementIntent(
                AuthoritativePlayerId,
                planarDir,
                isSprinting,
                seq,
                res =>
                {
                    isMovementIntentInFlight = false;
                    ApplyAuthoritativeMovementResponse(res);
                },
                _ =>
                {
                    isMovementIntentInFlight = false;
                });
        }

        private void ApplyAuthoritativeMovementResponse(PlayerMovementIntentResponseDto res)
        {
            if (IsInBackroomsOrTransitioning() || SewerTunnelDoorController.IsPlayerInTunnel)
            {
                return;
            }
            if (res == null || !res.accepted || res.outOfOrder || res.player?.position == null)
            {
                return;
            }

            if (res.player.lastSequenceNumber < lastAcknowledgedMovementSeq)
            {
                return;
            }

            lastAcknowledgedMovementSeq = res.player.lastSequenceNumber;
            Vector3 serverPos = new Vector3(res.player.position.x, res.player.position.y, res.player.position.z);
            lastReconciledServerPosition = serverPos;
            hasReconciledServerPosition = true;

            float planarDrift = Vector2.Distance(
                new Vector2(transform.position.x, transform.position.z),
                new Vector2(serverPos.x, serverPos.z));

            if (planarDrift > MaxServerReconciliationDriftMeters && characterController != null)
            {
                // Safety guards: NEVER teleport the player through a solid wall or onto empty void
                // (e.g. if server drift occurred while pushing against an interior room wall).
                Vector3 candidateGroundProbe = new Vector3(serverPos.x, transform.position.y + 1.0f, serverPos.z);
                bool hasSolidGround = Physics.Raycast(
                    candidateGroundProbe,
                    Vector3.down,
                    out RaycastHit groundHit,
                    2.5f,
                    ~0,
                    QueryTriggerInteraction.Ignore);

                Vector3 currentChest = transform.position + Vector3.up * 0.9f;
                Vector3 targetChest = new Vector3(serverPos.x, transform.position.y + 0.9f, serverPos.z);
                bool pathBlockedByWall = Physics.Linecast(
                    currentChest,
                    targetChest,
                    ~0,
                    QueryTriggerInteraction.Ignore);

                if (hasSolidGround && !pathBlockedByWall)
                {
                    bool wasEnabled = characterController.enabled;
                    characterController.enabled = false;
                    float safeY = Mathf.Max(groundHit.point.y + 0.05f, transform.position.y);
                    transform.position = new Vector3(serverPos.x, safeY, serverPos.z);
                    characterController.enabled = wasEnabled;
                }
            }
        }

        public void CloseInteractionModal()
        {
            string closingCharId = activeModalPoint != null ? activeModalPoint.characterId : null;
            activeModalPoint = null;
            currentState = PrimaryUIState.Exploration;
            requestErrorMessage = null;
            currentInputText = "";
            isDialogueHistoryDrawerOpen = false;
            speechBubbleScrollPosition = Vector2.zero;
            CloseEnlargedImageViewer();
            DestroyOverlayTexture();
            LockCursor(true);

            EnsureMovementController();
            if (movementController != null)
            {
                movementController.SetActivePlayerInteractionNpc("");
            }

            if (string.Equals(closingCharId, ElSenorRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                var senorCtrl = FindFirstObjectByType<ElSenorPeripheralController>();
                if (senorCtrl != null)
                {
                    senorCtrl.NotifyDialogueState(false);
                }
            }

            if (string.Equals(closingCharId, ElYuriRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                var yuriCtrl = FindFirstObjectByType<ElYuriPeripheralController>();
                if (yuriCtrl != null)
                {
                    yuriCtrl.NotifyDialogueState(false);
                }
            }

            if (string.Equals(closingCharId, ElGueroMustangRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                var mustangCtrl = FindFirstObjectByType<ElGueroMustangPeripheralController>();
                if (mustangCtrl != null)
                {
                    mustangCtrl.NotifyDialogueState(false);
                }
            }

            if (string.Equals(closingCharId, ElRimanRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                var rimanCtrl = FindFirstObjectByType<ElRimanPeripheralController>();
                if (rimanCtrl != null)
                {
                    rimanCtrl.NotifyDialogueState(false);
                }
            }

            EnsureApiClient();
            if (apiClient != null && !string.IsNullOrEmpty(closingCharId))
            {
                apiClient.EndNpcInteraction(
                    AuthoritativePlayerId,
                    closingCharId,
                    res =>
                    {
                        if (res != null && res.success && res.movement != null && movementController != null)
                        {
                            movementController.ApplySingleNpcSnapshot(res.movement, snapImmediately: false);
                        }
                    },
                    _ => { });
            }
        }

        private void CloseEnlargedImageViewer()
        {
            isEnlargedPhotoViewerOpen = false;
        }

        private void DestroyOverlayTexture()
        {
            if (segmentationOverlayTexture != null)
            {
                Destroy(segmentationOverlayTexture);
                segmentationOverlayTexture = null;
                loadedOverlayBase64 = null;
            }
        }

        private void EnsureInitialGreeting(InteractionPoint point)
        {
            if (point == null || string.IsNullOrEmpty(point.characterId)) return;

            string key = point.characterId;
            if (!dialogueHistories.ContainsKey(key))
            {
                dialogueHistories[key] = new List<DialogueMessage>();
            }

            var history = dialogueHistories[key];
            if (history.Count == 0)
            {
                string ctxGreeting = point.GetContextualGreeting(currentLanguage);
                string greeting = !string.IsNullOrEmpty(ctxGreeting) ? ctxGreeting : GetDefaultGreeting(point);

                // Last call: if the player opens El Señor's chat in the final
                // 30 s of his wait, the greeting IS the warning, so it is
                // seen even if the player never looked at the [E] prompt.
                if (string.Equals(point.characterId, ElSenorRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
                {
                    var senorCtrl = FindFirstObjectByType<ElSenorPeripheralController>();
                    if (senorCtrl != null && senorCtrl.IsLastCallWindow)
                    {
                        greeting = (currentLanguage == "es")
                            ? "Me voy en treinta segundos. Si vienes, paga ahora."
                            : "I'm leaving in thirty seconds. If you're coming, pay now.";
                    }
                }
                string badge = GetProvenanceBadge(point);

                history.Add(new DialogueMessage
                {
                    isUser = false,
                    senderName = !string.IsNullOrEmpty(point.characterName) ? point.characterName : point.title,
                    avatar = point.avatar,
                    text = greeting,
                    provenanceBadge = badge,
                    timestamp = DateTime.Now.ToString("HH:mm")
                });
            }
        }

        private string GetDefaultGreeting(InteractionPoint point)
        {
            bool isEs = currentLanguage == "es";

            // El Señor shares the PeripheralResident category with El Riman:
            // check characterId first, or he would greet as El Riman.
            if (string.Equals(point.characterId, ElSenorRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                return isEs
                    ? "*Se ajusta el polo azul marino y mira hacia la puerta metálica.* \"Buenas noches. Un cruce, un precio. Yo abro, tú pasas, yo cierro.\""
                    : "*Straightens his navy polo and glances at the steel door.* \"Good evening. One crossing, one price. I open, you pass, I close.\"";
            }

            if (string.Equals(point.characterId, ElYuriRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                return isEs
                    ? "¡¿Qué rollo, carnal?! ¿Van a querer o qué? A treinta pesitos el algodón bien esponjadito, o nomás échate la platicada, no hay pedo."
                    : "What's the word, carnal?! ¿Van a querer o qué? Thirty pesos for a fluffy cotton candy, or just hang out and chat, no pressure!";
            }

            if (string.Equals(point.characterId, ElGueroMustangRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                return isEs
                    ? "*¡BRRROOOM-brrr-VRRRRM!* *¡piii-piii!*"
                    : "*VRRROOOM-brrr-VRRRRM!* *beep-beep!*";
            }

            switch (point.category)
            {
                case InteractionCategory.BorderConcierge:
                    return isEs
                        ? "¡Hola! Soy Elena Ramos, conserje virtual del cruce Paso del Norte. Le asisto con tiempos oficiales de espera peatonal del CBP, comparaciones con el puente Córdova-Américas y horarios de cruce. ¿Hacia dónde se dirige hoy?"
                        : "Hello! I'm Elena Ramos, virtual concierge at the Paso del Norte crossing. I provide grounded guidance on official CBP pedestrian wait times, comparisons with Bridge of the Americas (BOTA), and operational hours. Where are you heading today?";

                case InteractionCategory.SyntheticWitness:
                    return isEs
                        ? $"Hola, soy {point.characterName}. Estoy aquí en la fila peatonal esperando cruzar el puente hacia El Paso. Puedo contarte sobre mi experiencia en la fila y mis razones de cruce."
                        : $"Hi, I'm {point.characterName}. I'm waiting in the pedestrian queue to cross into El Paso. I can share my experience in line and my regular travel routine.";

                case InteractionCategory.StorefrontAttendant:
                    return isEs
                        ? $"¡Hola! Soy {point.characterName}, encargado virtual de {point.title}. Le puedo orientar con nuestros horarios verificados de atención y la ubicación exacta del establecimiento en Avenida Juárez."
                        : $"Hello! I'm {point.characterName}, virtual attendant at {point.title}. I'm here to assist you with our confirmed business hours and store location on Avenida Juárez.";

                case InteractionCategory.CitizenService:
                    return isEs
                        ? "¡Buen día! Soy la Lic. Patricia Morales, enlace de atención ciudadana municipal. Le asisto como canal de recepción y canalización de reportes sobre cualquier sector de Ciudad Juárez (bacheo, banquetas, limpia y residuos, fugas de agua, alumbrado, semáforos, parques, arbolado y más). Puede formular sus inquietudes o hacer clic en 'Registrar Reporte Ciudadano' para iniciar su trámite (la fotografía es opcional)."
                        : "Good day! I'm Lic. Patricia Morales, municipal citizen service representative. I serve as your intake channel for issues across Ciudad Juárez (potholes, sidewalks, sanitation & waste, water leaks, lighting, signals, parks, urban trees, and more). You can ask questions or click 'Register Citizen Report' to submit your report (photo is optional).";

                case InteractionCategory.PeripheralResident:
                    return isEs
                        ? "*Baja con suavidad la mano derecha hacia la empuñadura de su muleta de aluminio y se acomoda los lentes redondos.* \"Buen día... gracias por detenerse un instante y no pasarme de largo como si fuera un conjunto de medida cero. Aquí en la Juárez todos me dicen El Riman.\""
                        : "*Lowers his right hand smoothly onto his aluminum crutch grip and adjusts his round glasses.* \"Good day... thank you for stopping instead of walking past me like a set of measure zero. Around Avenida Juárez everyone calls me El Riman.\"";

                default:
                    return point.description;
            }
        }

        private string GetProvenanceBadge(InteractionPoint point)
        {
            bool isEs = currentLanguage == "es";

            // El Señor shares the PeripheralResident category with El Riman:
            // check characterId first, or he would carry El Riman's badge.
            if (string.Equals(point.characterId, ElSenorRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                return isEs
                    ? "[Señor] Habitante IA Periférico · Alcantarillado (11:50 PM – 12:00 AM)"
                    : "[Señor] Peripheral AI Resident · Sewer (11:50 PM – 12:00 AM)";
            }

            if (string.Equals(point.characterId, ElYuriRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                return isEs
                    ? "[Yuri] Vendedor Ambulante · Algodones ($30 MXN)"
                    : "[Yuri] Street Vendor · Cotton Candy ($30 MXN)";
            }

            if (string.Equals(point.characterId, ElGueroMustangRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                return isEs
                    ? "[Mustang] Habitante IA Periférico · Mustang Imaginario (10:00 AM)"
                    : "[Mustang] Peripheral AI Resident · Imaginary Mustang (10:00 AM)";
            }

            switch (point.category)
            {
                case InteractionCategory.BorderConcierge:
                    return isEs
                        ? "[CBP] Conserje Fronterizo Virtual · Basado en datos oficiales CBP"
                        : "[CBP] AI Border Concierge · Grounded in official CBP observations";

                case InteractionCategory.SyntheticWitness:
                    return isEs
                        ? "[Testigo] Testigo Comunitario Sintético · Simulación de escenario local"
                        : "[Witness] Synthetic Community Witness · Simulated local scenario";

                case InteractionCategory.StorefrontAttendant:
                    return isEs
                        ? "[Comercio] Encargado Virtual · Basado en horarios verificados de World Core"
                        : "[Storefront] AI Storefront Attendant · Grounded in verified World Core snapshot";

                case InteractionCategory.CitizenService:
                    return isEs
                        ? "[Atención] Enlace de Atención Ciudadana · Servicio Municipal Simulado (Demostración)"
                        : "[Service] Citizen Service Representative · Simulated Municipal Demonstration";

                case InteractionCategory.PeripheralResident:
                    return isEs
                        ? "[Riman] Habitante IA Periférico · Avenida Benito Juárez (9:00 AM – 8:00 PM)"
                        : "[Riman] Peripheral AI Resident · Avenida Benito Juárez (9:00 AM – 8:00 PM)";

                default:
                    return isEs ? "[Lugar] Información del Lugar" : "[Landmark] Landmark Information";
            }
        }

        #endregion

        #region API Integrations & Actions

        public void SendUserMessage()
        {
            if (activeModalPoint == null || isRequestPending) return;

            string msg = currentInputText?.Trim();
            if (string.IsNullOrEmpty(msg)) return;

            string charKey = activeModalPoint.characterId;
            if (!dialogueHistories.ContainsKey(charKey))
            {
                dialogueHistories[charKey] = new List<DialogueMessage>();
            }

            // Record user message
            dialogueHistories[charKey].Add(new DialogueMessage
            {
                isUser = true,
                senderName = (currentLanguage == "es") ? "Tú" : "You",
                avatar = (currentLanguage == "es") ? "[Tú]" : "[You]",
                text = msg,
                provenanceBadge = (currentLanguage == "es") ? "Consulta del Usuario" : "Player Inquiry",
                timestamp = DateTime.Now.ToString("HH:mm")
            });

            currentInputText = "";
            requestErrorMessage = null;
            lastFailedMessage = msg;
            isRequestPending = true;

            // Auto-scroll to bottom
            dialogueScrollPosition.y = float.MaxValue;

            EnsureApiClient();
            if (apiClient == null)
            {
                HandleApiError("ApiClient component is missing from scene.");
                return;
            }

            switch (activeModalPoint.category)
            {
                case InteractionCategory.BorderConcierge:
                    ExecuteConciergeChat(msg, charKey);
                    break;

                case InteractionCategory.SyntheticWitness:
                    ExecuteWitnessChat(msg, charKey);
                    break;

                case InteractionCategory.StorefrontAttendant:
                    ExecuteAttendantChat(msg, charKey);
                    break;

                case InteractionCategory.CitizenService:
                    ExecuteCitizenServiceChat(msg, charKey);
                    break;

                case InteractionCategory.PeripheralResident:
                    // El Señor and El Riman share the category: route by
                    // characterId, or El Señor's messages would go to El Riman.
                    if (string.Equals(activeModalPoint.characterId, ElSenorRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
                    {
                        ExecuteElSenorChat(msg, charKey);
                    }
                    else if (string.Equals(activeModalPoint.characterId, ElYuriRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
                    {
                        ExecuteElYuriChat(msg, charKey);
                    }
                    else if (string.Equals(activeModalPoint.characterId, ElGueroMustangRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
                    {
                        ExecuteElGueroMustangChat(msg, charKey);
                    }
                    else
                    {
                        ExecuteElRimanChat(msg, charKey);
                    }
                    break;

                default:
                    isRequestPending = false;
                    break;
            }
        }

        private string FormatSafeAvatar(string rawAvatar, string characterName = null)
        {
            if (string.IsNullOrEmpty(rawAvatar)) return "[NPC]";
            string trimmed = rawAvatar.Trim();

            if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
            {
                return trimmed;
            }

            switch (trimmed)
            {
                case "👤":
                case "User":
                case "Player":
                    return (currentLanguage == "es") ? "[Tú]" : "[You]";
                case "💊":
                    return "[Farmacia]";
                case "👓":
                    return "[Óptica]";
                case "🛂":
                    return "[CBP]";
                case "🎒":
                case "🎓":
                    return "[Testigo]";
                case "💼":
                    return "[Comercio]";
                case "🪵":
                case "👴":
                    return "[Testigo]";
                case "📋":
                    return "[Atención]";
                case "🏪":
                    return "[Comercio]";
                default:
                    foreach (char c in trimmed)
                    {
                        if (c > 127) return "[NPC]";
                    }
                    return trimmed;
            }
        }

        private string FormatProviderBadge(string provider, string categoryBadge, string language)
        {
            bool isEs = string.Equals(language, "es", StringComparison.OrdinalIgnoreCase);
            string providerLabel;
            if (string.Equals(provider, "meta-muse-spark-1.3", StringComparison.OrdinalIgnoreCase))
            {
                providerLabel = "Meta Muse Spark 1.3";
            }
            else if (string.Equals(provider, "deterministic-fallback", StringComparison.OrdinalIgnoreCase))
            {
                providerLabel = isEs ? "Regla Determinista (Fallback)" : "Deterministic Fallback";
            }
            else if (string.Equals(provider, "mock-meta", StringComparison.OrdinalIgnoreCase))
            {
                providerLabel = isEs ? "Mock Meta" : "Mock Meta Provider";
            }
            else if (!string.IsNullOrEmpty(provider))
            {
                providerLabel = provider;
            }
            else
            {
                providerLabel = isEs ? "Servicio Local" : "Local Service";
            }

            return $"{categoryBadge} [{providerLabel}]";
        }

        private void ExecuteConciergeChat(string message, string expectedCharKey)
        {
            var req = new AskConciergeRequestDto
            {
                message = message,
                language = currentLanguage
            };

            apiClient.AskConcierge(req,
                response =>
                {
                    isRequestPending = false;
                    if (response == null || !response.success)
                    {
                        HandleApiError(response?.error?.message ?? "Concierge returned empty or unsuccessful response.");
                        return;
                    }

                    // Append character response to the correct isolated thread
                    if (!dialogueHistories.ContainsKey(expectedCharKey))
                    {
                        dialogueHistories[expectedCharKey] = new List<DialogueMessage>();
                    }

                    string baseBadge = (currentLanguage == "es")
                        ? "[CBP] Conserje Fronterizo Virtual · Basado en observaciones oficiales CBP"
                        : "[CBP] AI Border Concierge · Grounded in official CBP observations";
                    string badge = FormatProviderBadge(response.provider, baseBadge, currentLanguage);

                    dialogueHistories[expectedCharKey].Add(new DialogueMessage
                    {
                        isUser = false,
                        senderName = response.concierge?.name ?? "Elena Ramos",
                        avatar = FormatSafeAvatar(response.concierge?.avatar, "Elena Ramos"),
                        text = response.text,
                        provenanceBadge = badge,
                        timestamp = DateTime.Now.ToString("HH:mm")
                    });

                    dialogueScrollPosition.y = float.MaxValue;
                },
                error => HandleApiError(error)
            );
        }

        private void ExecuteCitizenServiceChat(string message, string expectedCharKey)
        {
            isRequestPending = false;
            bool isEs = currentLanguage == "es";

            string replyText;
            string lower = message.ToLower();
            if (lower.Contains("bache") || lower.Contains("pothole") || lower.Contains("report") || lower.Contains("incidencia") || lower.Contains("daño"))
            {
                replyText = isEs
                    ? $"He tomado nota de su consulta sobre: \"{message}\". Para canalizar formalmente esta incidencia simulada a la Dirección de Obras Públicas y procesar su fotografía con segmentación SAM 3.1, seleccione la pestaña '[Reporte] Registrar Reporte Ciudadano' arriba."
                    : $"I've noted your inquiry regarding: \"{message}\". To formally route this simulated issue to Public Works and process your photograph with SAM 3.1 visual segmentation, please select the '[Report] Register Citizen Report' tab above.";
            }
            else if (lower.Contains("cruce") || lower.Contains("border") || lower.Contains("puente") || lower.Contains("bridge") || lower.Contains("espera") || lower.Contains("wait"))
            {
                replyText = isEs
                    ? "Para tiempos oficiales de espera del cruce peatonal y orientación de viaje a El Paso, le sugiero consultar con Elena Ramos en el Kiosko de Información Fronteriza unos metros adelante hacia el norte."
                    : "For official pedestrian border wait times and travel guidance to El Paso, please consult with Elena Ramos at the Border Information Kiosk just a few meters ahead to the north.";
            }
            else
            {
                replyText = isEs
                    ? "Como Enlace de Atención Ciudadana para el corredor Avenida Benito Juárez, recibo reportes simulados sobre baches, banquetas y alumbrado para su canalización. Puede describir la afectación y adjuntar una fotografía del escritorio para su análisis con SAM 3.1 y Muse Spark."
                    : "As Citizen Service Representative for the Avenida Benito Juárez corridor, I receive simulated reports on potholes, sidewalks, and lighting. You can describe the issue and attach a desktop photo for analysis with SAM 3.1 and Muse Spark.";
            }

            if (!dialogueHistories.ContainsKey(expectedCharKey))
            {
                dialogueHistories[expectedCharKey] = new List<DialogueMessage>();
            }

            string baseBadge = isEs
                ? "[Atención] Enlace de Atención Ciudadana · Servicio Municipal Simulado"
                : "[Service] Citizen Service Representative · Simulated Municipal Service";

            dialogueHistories[expectedCharKey].Add(new DialogueMessage
            {
                isUser = false,
                senderName = "Lic. Patricia Morales",
                avatar = "[Atención]",
                text = replyText,
                provenanceBadge = $"{baseBadge} [Meta Muse Spark 1.3]",
                timestamp = DateTime.Now.ToString("HH:mm")
            });

            dialogueScrollPosition.y = float.MaxValue;
        }

        private void ExecuteWitnessChat(string message, string expectedCharKey)
        {
            var req = new WitnessChatRequestDto
            {
                npcId = expectedCharKey,
                message = message,
                language = currentLanguage
            };

            apiClient.ChatWithWitness(req,
                response =>
                {
                    isRequestPending = false;
                    if (response == null || !response.success || response.response == null)
                    {
                        HandleApiError(response?.error?.message ?? "Witness returned empty response.");
                        return;
                    }

                    if (!dialogueHistories.ContainsKey(expectedCharKey))
                    {
                        dialogueHistories[expectedCharKey] = new List<DialogueMessage>();
                    }

                    string baseBadge = (currentLanguage == "es")
                        ? "[Testigo] Perspectiva de testigo simulado ficticio — no es una medición oficial"
                        : "[Witness] Fictional simulated witness perspective — not an official measurement";
                    string badge = FormatProviderBadge(response.response.provenance?.provider, baseBadge, currentLanguage);

                    dialogueHistories[expectedCharKey].Add(new DialogueMessage
                    {
                        isUser = false,
                        senderName = response.response.witnessName ?? expectedCharKey,
                        avatar = FormatSafeAvatar(response.response.avatar, response.response.witnessName ?? expectedCharKey),
                        text = response.response.text,
                        provenanceBadge = badge,
                        timestamp = DateTime.Now.ToString("HH:mm")
                    });

                    dialogueScrollPosition.y = float.MaxValue;
                },
                error => HandleApiError(error)
            );
        }

        private void ExecuteElRimanChat(string message, string expectedCharKey)
        {
            var req = new ElRimanChatRequestDto
            {
                playerId = AuthoritativePlayerId,
                message = message,
                language = currentLanguage
            };

            apiClient.ChatWithElRiman(req,
                response =>
                {
                    isRequestPending = false;
                    if (response == null || !response.success || response.response == null)
                    {
                        HandleApiError(response?.error?.message ?? "El Riman returned an empty response.");
                        return;
                    }

                    if (!dialogueHistories.ContainsKey(expectedCharKey))
                    {
                        dialogueHistories[expectedCharKey] = new List<DialogueMessage>();
                    }

                    string baseBadge = (currentLanguage == "es")
                        ? "[Riman] Habitante IA Periférico · Avenida Benito Juárez"
                        : "[Riman] Peripheral AI Resident · Avenida Benito Juárez";
                    string badge = FormatProviderBadge(response.response.provenance?.provider, baseBadge, currentLanguage);

                    dialogueHistories[expectedCharKey].Add(new DialogueMessage
                    {
                        isUser = false,
                        senderName = response.response.characterName ?? "El Riman",
                        avatar = FormatSafeAvatar(response.response.avatar, response.response.characterName ?? "El Riman"),
                        text = response.response.text,
                        provenanceBadge = badge,
                        timestamp = DateTime.Now.ToString("HH:mm")
                    });

                    dialogueScrollPosition.y = float.MaxValue;
                },
                error => HandleApiError(error)
            );
        }

        private void ExecuteElSenorChat(string message, string expectedCharKey)
        {
            var req = new ElSenorChatRequestDto
            {
                playerId = AuthoritativePlayerId,
                message = message,
                language = currentLanguage
            };

            apiClient.ChatWithElSenor(req,
                response =>
                {
                    isRequestPending = false;
                    if (response == null || !response.success || response.response == null)
                    {
                        HandleApiError(response?.error?.message ?? "El Señor de Los Suelos returned an empty response.");
                        return;
                    }

                    if (!dialogueHistories.ContainsKey(expectedCharKey))
                    {
                        dialogueHistories[expectedCharKey] = new List<DialogueMessage>();
                    }

                    string baseBadge = (currentLanguage == "es")
                        ? "[Señor] Habitante IA Periférico · Alcantarillado (11:50 PM – 12:00 AM)"
                        : "[Señor] Peripheral AI Resident · Sewer (11:50 PM – 12:00 AM)";
                    string badge = FormatProviderBadge(response.response.provenance?.provider, baseBadge, currentLanguage);

                    dialogueHistories[expectedCharKey].Add(new DialogueMessage
                    {
                        isUser = false,
                        senderName = response.response.characterName ?? "El Señor de Los Suelos",
                        avatar = FormatSafeAvatar(response.response.avatar, response.response.characterName ?? "El Señor de Los Suelos"),
                        text = response.response.text,
                        provenanceBadge = badge,
                        timestamp = DateTime.Now.ToString("HH:mm")
                    });

                    dialogueScrollPosition.y = float.MaxValue;
                },
                error => HandleApiError(error)
            );
        }

        private void ExecuteElYuriChat(string message, string expectedCharKey)
        {
            var yuriCtrl = FindFirstObjectByType<ElYuriPeripheralController>();
            var req = new ElYuriChatRequestDto
            {
                playerId = AuthoritativePlayerId,
                message = message,
                language = currentLanguage,
                presencePhase = yuriCtrl != null ? yuriCtrl.CurrentPresencePhase : ""
            };

            apiClient.ChatWithElYuri(req,
                response =>
                {
                    isRequestPending = false;
                    if (response == null || !response.success || response.response == null)
                    {
                        AppendElYuriOfflineFallbackReply(message, expectedCharKey);
                        return;
                    }

                    if (yuriCtrl != null)
                    {
                        yuriCtrl.ApplyAuthoritativeStock(
                            response.response.cottonCandiesBoughtByPlayer,
                            response.response.cottonCandiesRemaining);
                    }

                    if (!dialogueHistories.ContainsKey(expectedCharKey))
                    {
                        dialogueHistories[expectedCharKey] = new List<DialogueMessage>();
                    }
                    dialogueHistories[expectedCharKey].Add(new DialogueMessage
                    {
                        isUser = false,
                        senderName = response.response.characterName ?? "El Yuri",
                        avatar = FormatSafeAvatar(response.response.avatar, "El Yuri"),
                        text = response.response.text,
                        provenanceBadge = currentLanguage == "es" ? "[Yuri] Algodones ($30 MXN)" : "[Yuri] Cotton Candy ($30 MXN)",
                        timestamp = DateTime.Now.ToString("HH:mm")
                    });
                    dialogueScrollPosition.y = float.MaxValue;
                },
                _ =>
                {
                    isRequestPending = false;
                    AppendElYuriOfflineFallbackReply(message, expectedCharKey);
                }
            );
        }

        private void ExecuteElGueroMustangChat(string message, string expectedCharKey)
        {
            var mustangCtrl = FindFirstObjectByType<ElGueroMustangPeripheralController>();
            var req = new ElGueroMustangChatRequestDto
            {
                playerId = AuthoritativePlayerId,
                message = message,
                language = currentLanguage,
                presencePhase = mustangCtrl != null ? mustangCtrl.CurrentPresencePhase : ""
            };

            apiClient.ChatWithElGueroMustang(req,
                response =>
                {
                    isRequestPending = false;
                    if (response == null || !response.success || response.response == null)
                    {
                        AppendElGueroMustangOfflineFallbackReply(expectedCharKey);
                        return;
                    }

                    if (!dialogueHistories.ContainsKey(expectedCharKey))
                    {
                        dialogueHistories[expectedCharKey] = new List<DialogueMessage>();
                    }
                    dialogueHistories[expectedCharKey].Add(new DialogueMessage
                    {
                        isUser = false,
                        senderName = response.response.characterName ?? "El Güero Mustang",
                        avatar = FormatSafeAvatar(response.response.avatar, "El Güero Mustang"),
                        text = response.response.text,
                        provenanceBadge = currentLanguage == "es" ? "[Mustang] Mustang V8 Imaginario" : "[Mustang] Imaginary V8 Mustang",
                        timestamp = DateTime.Now.ToString("HH:mm")
                    });
                    dialogueScrollPosition.y = float.MaxValue;
                },
                _ =>
                {
                    isRequestPending = false;
                    AppendElGueroMustangOfflineFallbackReply(expectedCharKey);
                }
            );
        }

        private void AppendElGueroMustangOfflineFallbackReply(string expectedCharKey)
        {
            if (!dialogueHistories.ContainsKey(expectedCharKey))
            {
                dialogueHistories[expectedCharKey] = new List<DialogueMessage>();
            }
            bool isEs = currentLanguage == "es";
            dialogueHistories[expectedCharKey].Add(new DialogueMessage
            {
                isUser = false,
                senderName = "El Güero Mustang",
                avatar = "[Mustang]",
                text = isEs
                    ? "*¡BRRROOOM-brrr-VRRRRM!* *rrrmmm-CLACK-VRRROOOM!* *¡piii-piii!*"
                    : "*VRRROOOM-brrr-VRRRRM!* *rrrmmm-CLACK-VRRROOOM!* *beep-beep!*",
                provenanceBadge = isEs ? "[Mustang] Mustang V8 Imaginario" : "[Mustang] Imaginary V8 Mustang",
                timestamp = DateTime.Now.ToString("HH:mm")
            });
            dialogueScrollPosition.y = float.MaxValue;
        }

        private void AppendElYuriOfflineFallbackReply(string userMessage, string expectedCharKey)
        {
            string lower = (userMessage ?? "").ToLowerInvariant();
            bool isEs = currentLanguage == "es";
            string reply;
            if (lower.Contains("algod") || lower.Contains("precio") || lower.Contains("30") || lower.Contains("cuanto") || lower.Contains("cuánto") || lower.Contains("buy") || lower.Contains("price"))
            {
                reply = isEs
                    ? "A treinta pesitos nomás, carnal, rosa, azul o morado. Sin presión, eh: si te animas ahí pícale pa' agarrarte uno, y si no, no hay pedo."
                    : "Thirty pesos each, carnal — pink, blue, or purple. No pressure at all, grab one below if you feel like it!";
            }
            else if (lower.Contains("palo") || lower.Contains("albur") || lower.Contains("pesado") || lower.Contains("stick") || lower.Contains("pole"))
            {
                reply = isEs
                    ? "¡Órale, malpensado! Cargo el palo bien lleno y paradito todo el día... ¡de algodones, wey, no me alburees!"
                    : "Careful, carnal, this big stick stays loaded all day... with cotton candy, don't get dirty ideas!";
            }
            else
            {
                reply = isEs
                    ? "¿Qué rollo, carnal? Aquí andando en chinga por la Juárez. Si quieres un algodón son treinta varos, y si no, aquí nomás cotorreamos a gusto."
                    : "What's up, carnal? Just cruising la Juárez. Thirty pesos if you crave cotton candy, otherwise let's just chat.";
            }

            if (!dialogueHistories.ContainsKey(expectedCharKey))
            {
                dialogueHistories[expectedCharKey] = new List<DialogueMessage>();
            }
            dialogueHistories[expectedCharKey].Add(new DialogueMessage
            {
                isUser = false,
                senderName = "El Yuri",
                avatar = "[Yuri]",
                text = reply,
                provenanceBadge = isEs ? "[Yuri] Algodones ($30 MXN)" : "[Yuri] Cotton Candy ($30 MXN)",
                timestamp = DateTime.Now.ToString("HH:mm")
            });
            dialogueScrollPosition.y = float.MaxValue;
        }

        private float GetEffectiveInteractionRadius(InteractionPoint point)
        {
            if (point == null) return maxInteractionDistance;
            if (point.category == InteractionCategory.PeripheralResident || IsCecyMexicoMagico(point) || IsEstebanChihuas(point))
            {
                return point.interactionRadius;
            }
            return Mathf.Max(point.interactionRadius, maxInteractionDistance);
        }

        public string ActiveDialogueCharacterId =>
            (currentState == PrimaryUIState.Dialogue && activeModalPoint != null) ? activeModalPoint.characterId : null;

        private bool CanPlayerInteractWithPointAtPosition(InteractionPoint point, Vector3 playerPos)
        {
            if (point == null) return false;
            if (IsCecyMexicoMagico(point))
            {
                return MexicoMagicoBaristaController.IsPointInsideMexicoMagicoInterior(playerPos);
            }
            if (IsEstebanChihuas(point))
            {
                var estebanCtrl = point.GetComponent<EstebanChihuasDoormanController>();
                return estebanCtrl == null || estebanCtrl.CanAcceptPlayerInteraction();
            }
            return true;
        }

        private bool IsCecyMexicoMagico(InteractionPoint point)
        {
            return point != null &&
                   string.Equals(point.characterId, MexicoMagicoBaristaController.CharacterId, StringComparison.OrdinalIgnoreCase);
        }

        private bool IsEstebanChihuas(InteractionPoint point)
        {
            return point != null &&
                   string.Equals(point.characterId, EstebanChihuasDoormanController.CharacterId, StringComparison.OrdinalIgnoreCase);
        }

        private void DoCecySimulatedPayment(InteractionPoint point, string itemNameEs, string itemNameEn, int priceMxn)
        {
            if (point == null) return;

            // Hook point for future PlayerWalletService / persistent currency integration
            var cecyCtrl = FindFirstObjectByType<MexicoMagicoBaristaController>();
            if (cecyCtrl != null)
            {
                cecyCtrl.RecordSimulatedPurchase(itemNameEs, priceMxn);
            }

            string charKey = point.characterId;
            if (!dialogueHistories.ContainsKey(charKey))
            {
                dialogueHistories[charKey] = new List<DialogueMessage>();
            }
            bool isEs = currentLanguage == "es";
            string itemLabel = isEs ? itemNameEs : itemNameEn;
            dialogueHistories[charKey].Add(new DialogueMessage
            {
                isUser = false,
                senderName = "Cecy",
                avatar = "[Cecy]",
                text = isEs
                    ? $"¡Muchísimas gracias! Aquí tienes tu {itemLabel} (${priceMxn} MXN — pago simulado registrado). ¡Que lo disfrutes mucho!"
                    : $"Thank you so much! Here's your {itemLabel} (${priceMxn} MXN — simulated payment recorded). Enjoy!",
                provenanceBadge = isEs
                    ? "[Comercio] México Mágico · Pago simulado (cartera futura)"
                    : "[Storefront] México Mágico · Simulated payment (future wallet)",
                timestamp = DateTime.Now.ToString("HH:mm")
            });
            dialogueScrollPosition.y = float.MaxValue;
        }

        private void DrawCecyPaymentButtons(InteractionPoint point, bool isEs, float height)
        {
            GUILayout.BeginHorizontal();
            GUI.color = new Color(1f, 0.72f, 0.88f);
            if (GUILayout.Button(isEs ? "[Pagar] Café de Olla ($35)" : "[Pay] Café de Olla ($35)", GUILayout.Height(height)))
            {
                DoCecySimulatedPayment(point, "Café de Olla", "Café de Olla", 35);
            }
            GUI.color = new Color(0.62f, 0.94f, 0.92f);
            if (GUILayout.Button(isEs ? "[Pagar] Frappé ($55)" : "[Pay] Frappé ($55)", GUILayout.Height(height)))
            {
                DoCecySimulatedPayment(point, "Frappé", "Frappé", 55);
            }
            GUI.color = new Color(1f, 0.86f, 0.56f);
            if (GUILayout.Button(isEs ? "[Pagar] Pan de Muerto ($30)" : "[Pay] Pan de Muerto ($30)", GUILayout.Height(height)))
            {
                DoCecySimulatedPayment(point, "Pan de Muerto", "Pan de Muerto", 30);
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();
        }

        private bool IsElYuriBuyAvailable(InteractionPoint point)
        {
            if (point == null || !string.Equals(point.characterId, ElYuriRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            var yuriCtrl = FindFirstObjectByType<ElYuriPeripheralController>();
            return yuriCtrl != null && yuriCtrl.CottonCandiesRemaining > 0;
        }

        private void DoElYuriPurchase(InteractionPoint point)
        {
            if (point == null) return;
            var yuriCtrl = FindFirstObjectByType<ElYuriPeripheralController>();
            if (yuriCtrl == null || !yuriCtrl.NotifyLocalCottonCandyPurchased()) return;

            string charKey = point.characterId;
            if (!dialogueHistories.ContainsKey(charKey))
            {
                dialogueHistories[charKey] = new List<DialogueMessage>();
            }
            bool isEs = currentLanguage == "es";
            int rem = yuriCtrl.CottonCandiesRemaining;
            dialogueHistories[charKey].Add(new DialogueMessage
            {
                isUser = false,
                senderName = "El Yuri",
                avatar = "[Yuri]",
                text = isEs
                    ? $"¡A huevo, carnal! Ahí te va tu algodón bien esponjadito por $30 pesitos — agárralo del palo con confianza, ¡hablo del dulce, malpensado! (Me quedan {rem} en el palo)."
                    : $"Heck yeah, carnal! Here's your fluffy cotton candy for $30 pesos — grab the stick right there, the candy stick! ({rem} left on the pole).",
                provenanceBadge = GetProvenanceBadge(point),
                timestamp = DateTime.Now.ToString("HH:mm")
            });
            dialogueScrollPosition.y = float.MaxValue;

            EnsureApiClient();
            if (apiClient != null)
            {
                apiClient.BuyElYuriCottonCandy(
                    new ElYuriBuyRequestDto { playerId = AuthoritativePlayerId },
                    res =>
                    {
                        if (res != null && res.success)
                        {
                            yuriCtrl.ApplyAuthoritativeStock(res.cottonCandiesBoughtByPlayer, res.cottonCandiesRemaining);
                        }
                    },
                    err => Debug.LogWarning($"[FirstPersonPlayer] El Yuri /buy sync failed (local purchase stands): {err}"));
            }
        }

        /// <summary>
        /// Pay affordance for El Señor de Los Suelos: visible only while
        /// talking to him during wait_at_nudo and before paying
        /// (controller.CanPay). Records the simulated payment locally FIRST
        /// (offline-first: the local fallback is the contract when the server
        /// is unreachable) and then syncs it to the server with POST /pay;
        /// a failed sync only logs a warning — the local payment stands.
        /// The payment buys ONE crossing, never the tunnel key.
        /// </summary>
        private bool IsElSenorPayAvailable(InteractionPoint point)
        {
            if (point == null ||
                !string.Equals(point.characterId, ElSenorRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            var senorCtrl = FindFirstObjectByType<ElSenorPeripheralController>();
            // Fail closed: without the controller the phase is unknown, so no Pay button.
            return senorCtrl != null && senorCtrl.CanPay;
        }

        private bool HasElSenorBeenPaid(InteractionPoint point)
        {
            if (point == null ||
                !string.Equals(point.characterId, ElSenorRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            var senorCtrl = FindFirstObjectByType<ElSenorPeripheralController>();
            if (senorCtrl != null)
            {
                if (!senorCtrl.HasPaidSenor) return false;
                string phase = senorCtrl.CurrentPresencePhase;
                return string.Equals(phase, "wait_at_nudo", StringComparison.Ordinal) ||
                       string.Equals(phase, "walk_to_door", StringComparison.Ordinal) ||
                       string.Equals(phase, "door_open_window", StringComparison.Ordinal);
            }
            return false;
        }

        private void DoElSenorPayment(InteractionPoint point)
        {
            if (point == null) return;

            PlayerProgressionService.Shared.RecordSenorPaymentSimulated();

            var senorCtrl = FindFirstObjectByType<ElSenorPeripheralController>();
            if (senorCtrl != null)
            {
                senorCtrl.NotifyLocalPaymentRecorded();
            }

            string charKey = point.characterId;
            if (!dialogueHistories.ContainsKey(charKey))
            {
                dialogueHistories[charKey] = new List<DialogueMessage>();
            }
            bool isEs = currentLanguage == "es";
            dialogueHistories[charKey].Add(new DialogueMessage
            {
                isUser = false,
                senderName = point.characterName,
                avatar = point.avatar,
                text = isEs
                    ? "\"Pagado. Un cruce. Cuando abra, pasas y no te detienes.\""
                    : "\"Paid. One crossing. When I open, you walk through and don't stop.\"",
                provenanceBadge = GetProvenanceBadge(point),
                timestamp = DateTime.Now.ToString("HH:mm")
            });
            dialogueScrollPosition.y = float.MaxValue;

            EnsureApiClient();
            if (apiClient != null)
            {
                apiClient.SetElSenorMoney(
                    new ElSenorPayRequestDto { playerId = AuthoritativePlayerId },
                    _ => { },
                    error => Debug.LogWarning($"[FirstPersonPlayer] El Señor /pay sync failed (local payment stands): {error}"));
            }
        }

        /// <summary>
        /// Last-call warning for the proximity [E] prompt: true only while
        /// talking distance applies — El Señor in his final 30 s of waiting
        /// (waitElapsedSeconds &gt;= 270) and the player within ~15 m. The prompt
        /// itself only renders inside the interaction radius (2.15 m), so the
        /// 15 m check is subsumed in practice but kept explicit so the rule
        /// survives any future radius change.
        /// </summary>
        private bool IsElSenorLastCall(InteractionPoint point)
        {
            if (point == null ||
                !string.Equals(point.characterId, ElSenorRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            var senorCtrl = FindFirstObjectByType<ElSenorPeripheralController>();
            if (senorCtrl == null || !senorCtrl.IsLastCallWindow) return false;
            return Vector3.Distance(transform.position, senorCtrl.transform.position) < 15f;
        }

        private void ExecuteAttendantChat(string message, string expectedCharKey)
        {
            var req = new BusinessAttendantChatRequestDto
            {
                attendantId = expectedCharKey,
                message = message,
                language = currentLanguage
            };

            apiClient.ChatWithAttendant(req,
                response =>
                {
                    isRequestPending = false;
                    if (response == null || !response.success || response.response == null)
                    {
                        HandleApiError(response?.error?.message ?? "Storefront attendant returned empty response.");
                        return;
                    }

                    if (!dialogueHistories.ContainsKey(expectedCharKey))
                    {
                        dialogueHistories[expectedCharKey] = new List<DialogueMessage>();
                    }

                    string baseBadge = (currentLanguage == "es")
                        ? "[Comercio] Encargado Virtual · Basado en horarios verificados de World Core (Rechaza recetas/inventario)"
                        : "[Storefront] AI Storefront Attendant · Grounded in verified World Core snapshot (Refuses medical/inventory)";
                    string badge = FormatProviderBadge(response.response.provider, baseBadge, currentLanguage);

                    dialogueHistories[expectedCharKey].Add(new DialogueMessage
                    {
                        isUser = false,
                        senderName = response.response.attendantName ?? expectedCharKey,
                        avatar = FormatSafeAvatar(activeModalPoint != null ? activeModalPoint.avatar : "[Comercio]", response.response.attendantName ?? expectedCharKey),
                        text = response.response.text,
                        provenanceBadge = badge,
                        timestamp = DateTime.Now.ToString("HH:mm")
                    });

                    dialogueScrollPosition.y = float.MaxValue;
                },
                error => HandleApiError(error)
            );
        }

        private void HandleApiError(string error)
        {
            isRequestPending = false;
            bool isEs = currentLanguage == "es";

            if (string.IsNullOrEmpty(error))
            {
                requestErrorMessage = isEs
                    ? "Error de comunicación con el servicio de atención."
                    : "Attendant service communication error.";
                return;
            }

            string lower = error.ToLowerInvariant();
            if (lower.Contains("502") || lower.Contains("badgateway") || lower.Contains("bad gateway") ||
                lower.Contains("unavailable") || lower.Contains("business-source-unavailable") || lower.Contains("world-core-unavailable"))
            {
                requestErrorMessage = isEs
                    ? "El servicio de atención está temporalmente no disponible. Por favor, reintenta en un momento."
                    : "The attendant service is temporarily unavailable. Please try again in a moment.";
            }
            else if (lower.Contains("connection failed") || lower.Contains("refused") || lower.Contains("timeout"))
            {
                requestErrorMessage = isEs
                    ? "No se pudo conectar con el servidor local. Verifica que el servidor de IA esté en ejecución."
                    : "Could not connect to the local server. Ensure the AI backend is running.";
            }
            else if (lower.Contains("404") || lower.Contains("not found") || lower.Contains("attendant-not-found"))
            {
                requestErrorMessage = isEs
                    ? "El encargado comercial solicitado no se encuentra registrado."
                    : "The requested attendant is not registered.";
            }
            else if (lower.Contains("400") || lower.Contains("invalid"))
            {
                requestErrorMessage = isEs
                    ? "No se pudo procesar la consulta. Por favor, verifica el mensaje e intenta nuevamente."
                    : "Unable to process inquiry. Please check your message and try again.";
            }
            else
            {
                requestErrorMessage = isEs
                    ? "Error al procesar la consulta con el servidor de atención."
                    : "Error processing inquiry with the attendant service.";
            }
        }

        public void RetryLastMessage()
        {
            if (!string.IsNullOrEmpty(lastFailedMessage))
            {
                currentInputText = lastFailedMessage;
                requestErrorMessage = null;
                SendUserMessage();
            }
        }

        public void FetchLiveBorderWaitTimes(bool bypassCache)
        {
            EnsureApiClient();
            if (apiClient == null) return;

            isBorderWaitTimesLoading = true;
            borderWaitTimesError = null;

            apiClient.GetBorderWaitTimes(bypassCache,
                result =>
                {
                    isBorderWaitTimesLoading = false;
                    if (result != null && result.success && result.comparison != null)
                    {
                        liveBorderWaitTimes = result;
                    }
                    else
                    {
                        borderWaitTimesError = result?.error?.message ?? "Unable to parse border wait times response.";
                    }
                },
                error =>
                {
                    isBorderWaitTimesLoading = false;
                    borderWaitTimesError = error;
                }
            );
        }

        private void CheckBackendConnection()
        {
            EnsureApiClient();
            if (apiClient == null)
            {
                serverStatusText = "ApiClient not present";
                serverStatusColor = Color.gray;
                return;
            }

            apiClient.GetHealth(
                health =>
                {
                    serverStatusText = $"Server: [CONNECTED] ({apiClient.BaseUrl}) • Model: {health.model} ({health.metaProvider})";
                    serverStatusColor = new Color(0.2f, 0.9f, 0.3f);
                },
                error =>
                {
                    serverStatusText = $"Server: [OFFLINE] ({apiClient.BaseUrl})";
                    serverStatusColor = new Color(1.0f, 0.4f, 0.4f);
                }
            );
        }

        private void EnsureApiClient()
        {
            if (apiClient == null)
            {
                apiClient = GetComponent<ApiClient>() ?? FindAnyObjectByType<ApiClient>();
            }
        }

        public void RefreshNpcRosterActivity()
        {
            EnsureApiClient();
            if (apiClient == null) return;

            InteractionPoint[] points = (cachedInteractionPoints != null && cachedInteractionPoints.Length > 0)
                ? cachedInteractionPoints
                : FindObjectsByType<InteractionPoint>(FindObjectsSortMode.None);

            if (points == null || points.Length == 0) return;

            string activePlayerNpcId = (IsDialogueOpen && activeModalPoint != null) ? activeModalPoint.characterId : null;
            EnsureMovementController();
            if (movementController != null)
            {
                movementController.SetActivePlayerInteractionNpc(activePlayerNpcId ?? "");
            }

            // Use a single aggregate World Core request instead of per-NPC HTTP fan-out (Increment 5.20.0 / 5.21.0).
            apiClient.GetNpcRosterInteractionContext(
                res =>
                {
                    if (res == null || !res.success || res.npcsList == null) return;

                    foreach (var ctx in res.npcsList)
                    {
                        if (ctx == null || string.IsNullOrEmpty(ctx.npcId)) continue;
                        for (int i = 0; i < points.Length; i++)
                        {
                            InteractionPoint pt = points[i];
                            if (pt != null && string.Equals(pt.characterId, ctx.npcId, StringComparison.OrdinalIgnoreCase))
                            {
                                ApplyInteractionContextToPoint(pt, ctx);
                            }
                        }
                    }

                    EnsureMovementController();
                    if (movementController != null)
                    {
                        movementController.ApplyAuthoritativeInteractionContextRoster(res);
                    }
                },
                err =>
                {
                    if (movementController != null)
                    {
                        movementController.ClearAllSocialAwareness();
                        movementController.ClearAllSocialInteractions();
                    }
                },
                playerId: "player-1",
                activePlayerInteractionNpcId: activePlayerNpcId
            );
        }

        public void RefreshIndividualNpcInteractionContext(InteractionPoint pt)
        {
            if (pt == null || string.IsNullOrEmpty(pt.characterId)) return;
            EnsureApiClient();
            if (apiClient == null) return;

            string charId = pt.characterId;
            apiClient.GetNpcInteractionContext(
                charId,
                res =>
                {
                    var ctx = res != null ? (res.context ?? res.interactionContext) : null;
                    if (ctx != null && pt != null)
                    {
                        ApplyInteractionContextToPoint(pt, ctx);
                    }
                },
                err =>
                {
                    // Fail gracefully: retain existing local or default state
                }
            );
        }

        private static void ApplyInteractionContextToPoint(InteractionPoint pt, NpcInteractionContextDto ctx)
        {
            if (pt == null || ctx == null) return;
            pt.interactionAvailability = ctx.interactionAvailability ?? "available_normal";
            pt.interactionMode = ctx.interactionMode ?? "normal_service";
            pt.isAvailableForNormalService = ctx.isAvailableForNormalService;
            pt.canInteract = ctx.canInitiateConversation;
            if (!string.IsNullOrEmpty(ctx.actorArchetype))
            {
                pt.actorArchetype = ctx.actorArchetype;
                pt.hasEmploymentSchedule = ctx.hasEmploymentSchedule;
                pt.canEnterOffDuty = ctx.canEnterOffDuty;
                pt.isWitness = ctx.isWitness;
                pt.witnessClassification = string.IsNullOrEmpty(ctx.witnessClassification) ? "none" : ctx.witnessClassification;
                pt.witnessId = ctx.witnessId ?? "";
            }
            if (!string.IsNullOrEmpty(ctx.activityState))
            {
                pt.activityState = ctx.activityState;
            }
            if (ctx.activityTitle != null)
            {
                pt.activityTitleEn = ctx.activityTitle.en ?? pt.activityTitleEn;
                pt.activityTitleEs = ctx.activityTitle.es ?? pt.activityTitleEs;
            }
            if (ctx.activityDescription != null)
            {
                pt.activityDescriptionEn = ctx.activityDescription.en ?? pt.activityDescriptionEn;
                pt.activityDescriptionEs = ctx.activityDescription.es ?? pt.activityDescriptionEs;
            }
            if (ctx.decisionReason != null)
            {
                pt.decisionReasonEn = ctx.decisionReason.en ?? "";
                pt.decisionReasonEs = ctx.decisionReason.es ?? "";
            }
            if (ctx.dialogueGuidance != null)
            {
                pt.dialogueGuidanceEn = ctx.dialogueGuidance.en ?? "";
                pt.dialogueGuidanceEs = ctx.dialogueGuidance.es ?? "";
            }
            if (ctx.contextualGreeting != null)
            {
                pt.contextualGreetingEn = ctx.contextualGreeting.en ?? "";
                pt.contextualGreetingEs = ctx.contextualGreeting.es ?? "";
            }
            if (!string.IsNullOrEmpty(ctx.movementState))
            {
                pt.movementState = ctx.movementState;
            }
            if (!string.IsNullOrEmpty(ctx.currentWaypointId))
            {
                pt.currentWaypointId = ctx.currentWaypointId;
            }
            if (!string.IsNullOrEmpty(ctx.destinationWaypointId))
            {
                pt.destinationWaypointId = ctx.destinationWaypointId;
            }
            pt.progression = ctx.progression;
            if (ctx.socialAwareness != null)
            {
                pt.socialAwarenessState = string.IsNullOrEmpty(ctx.socialAwareness.awarenessState) ? "unaware" : ctx.socialAwareness.awarenessState;
                pt.socialTargetEntityType = string.IsNullOrEmpty(ctx.socialAwareness.targetEntityType) ? "none" : ctx.socialAwareness.targetEntityType;
                pt.socialTargetEntityId = ctx.socialAwareness.targetEntityId ?? "";
                pt.socialPairedPartnerNpcId = ctx.socialAwareness.pairedPartnerNpcId ?? "";
                pt.socialTargetHorizontalDistanceMeters = ctx.socialAwareness.spatialRelation != null
                    ? ctx.socialAwareness.spatialRelation.horizontalDistanceMeters
                    : -1f;
                pt.socialCanOrientTowardTarget = ctx.socialAwareness.canOrientTowardTarget;
                pt.socialRetainsContextualActivity = ctx.socialAwareness.retainsContextualActivity;
                pt.socialEligible = ctx.socialAwareness.socialEligible;
                pt.socialAwarenessAvailable = true;
            }
            if (ctx.socialInteraction != null)
            {
                pt.socialInteractionSessionId = ctx.socialInteraction.sessionId ?? "";
                pt.socialInteractionPhase = ctx.socialInteraction.phase ?? "";
                pt.socialInteractionType = ctx.socialInteraction.interactionType ?? "";
                pt.socialInteractionPartnerNpcId = ctx.socialInteraction.partnerNpcId ?? "";
                pt.socialInteractionConversationalRole = string.IsNullOrEmpty(ctx.socialInteraction.conversationalRole) ? "none" : ctx.socialInteraction.conversationalRole;
                pt.socialInteractionTurnIndex = ctx.socialInteraction.turnIndex;
                pt.socialInteractionStartedAt = ctx.socialInteraction.sessionStartedAt ?? "";
                pt.socialInteractionExpectedEndAt = ctx.socialInteraction.sessionExpectedEndAt ?? "";
                pt.socialInteractionCooldownUntil = ctx.socialInteraction.cooldownUntil ?? "";
                pt.socialInteractionInCooldown = ctx.socialInteraction.inCooldown;
                pt.socialInteractionActive = ctx.socialInteraction.inActiveInteraction;
                pt.socialInteractionAvailable = true;
            }
        }

        public void RefreshIndividualNpcActivity(InteractionPoint pt)
        {
            if (pt == null || string.IsNullOrEmpty(pt.characterId)) return;
            EnsureApiClient();
            if (apiClient == null) return;

            string charId = pt.characterId;
            apiClient.GetNpcActivity(
                charId,
                res =>
                {
                    if (res != null && res.success && res.activity != null && pt != null)
                    {
                        if (!string.IsNullOrEmpty(res.activity.actorArchetype))
                        {
                            pt.actorArchetype = res.activity.actorArchetype;
                            pt.hasEmploymentSchedule = res.activity.hasEmploymentSchedule;
                            pt.canEnterOffDuty = res.activity.canEnterOffDuty;
                            pt.isWitness = res.activity.isWitness;
                            pt.witnessClassification = string.IsNullOrEmpty(res.activity.witnessClassification) ? "none" : res.activity.witnessClassification;
                            pt.witnessId = res.activity.witnessId ?? "";
                        }
                        pt.activityState = res.activity.state ?? "available";
                        pt.canInteract = res.activity.canInteract;
                        if (res.activity.activityTitle != null)
                        {
                            pt.activityTitleEn = res.activity.activityTitle.en ?? "";
                            pt.activityTitleEs = res.activity.activityTitle.es ?? "";
                        }
                        if (res.activity.activityDescription != null)
                        {
                            pt.activityDescriptionEn = res.activity.activityDescription.en ?? "";
                            pt.activityDescriptionEs = res.activity.activityDescription.es ?? "";
                        }
                        if (res.activity.interactionNotice != null)
                        {
                            pt.interactionNoticeEn = res.activity.interactionNotice.en ?? "";
                            pt.interactionNoticeEs = res.activity.interactionNotice.es ?? "";
                        }
                    }
                },
                err =>
                {
                    // Fail gracefully: retain existing local or default state
                }
            );
        }

        public void EnsureEnvironmentController()
        {
            if (environmentController == null)
            {
                environmentController = FindAnyObjectByType<TimeOfDayEnvironmentController>();
                if (environmentController == null)
                {
                    GameObject envGo = new GameObject("TimeOfDayEnvironmentController");
                    environmentController = envGo.AddComponent<TimeOfDayEnvironmentController>();
                }
            }
        }

        public void EnsureMovementController()
        {
            if (movementController == null)
            {
                movementController = FindAnyObjectByType<NpcWaypointMovementController>();
                if (movementController == null)
                {
                    GameObject movGo = new GameObject("NpcWaypointMovementController");
                    movementController = movGo.AddComponent<NpcWaypointMovementController>();
                }
            }
        }

        #endregion

        #region Input Dual-Compatibility Helpers

        public void OpenPauseMenu()
        {
            if (currentState == PrimaryUIState.Dialogue) return;
            isSettingsDrawerOpen = false;
            confirmNewGameReset = false;
            currentState = PrimaryUIState.PauseMenu;
            LockCursor(false);
        }

        public void ResumeFromPauseMenu()
        {
            isSettingsDrawerOpen = false;
            confirmNewGameReset = false;
            currentState = PrimaryUIState.Exploration;
            LockCursor(currentAerialMode != AerialViewMode.SatelliteTopDown);
        }

        public void OpenControlsGuide(PrimaryUIState origin)
        {
            if (currentState == PrimaryUIState.Dialogue) return;
            controlsGuideOrigin = origin;
            currentState = PrimaryUIState.ControlsGuide;
            LockCursor(false);
        }

        public void CloseControlsGuide()
        {
            if (controlsGuideOrigin == PrimaryUIState.PauseMenu)
            {
                currentState = PrimaryUIState.PauseMenu;
                LockCursor(false);
            }
            else if (controlsGuideOrigin == PrimaryUIState.Journal)
            {
                currentState = PrimaryUIState.Journal;
                LockCursor(false);
            }
            else
            {
                currentState = PrimaryUIState.Exploration;
                LockCursor(currentAerialMode != AerialViewMode.SatelliteTopDown);
            }
        }

        public void OpenDiscoveryJournal(PrimaryUIState origin)
        {
            if (currentState == PrimaryUIState.Dialogue) return;
            isSettingsDrawerOpen = false;
            confirmNewGameReset = false;
            journalOrigin = origin == PrimaryUIState.PauseMenu
                ? PrimaryUIState.PauseMenu
                : PrimaryUIState.Exploration;
            currentState = PrimaryUIState.Journal;
            discoveryJournalOverlay.ResetScroll();
            LockCursor(false);
        }

        public void CloseDiscoveryJournal()
        {
            if (journalOrigin == PrimaryUIState.PauseMenu)
            {
                currentState = PrimaryUIState.PauseMenu;
                LockCursor(false);
            }
            else
            {
                currentState = PrimaryUIState.Exploration;
                LockCursor(currentAerialMode != AerialViewMode.SatelliteTopDown);
            }
        }

        public void QuitGame()
        {
            FlushLocalProgressionOnExit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void LockCursor(bool locked)
        {
            isCursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private Vector2 GetMovementInput()
        {
            Vector2 input = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            if (input == Vector2.zero)
            {
                try
                {
                    input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                }
                catch { }
            }
#endif
            return input;
        }

        private Vector2 GetLookInput()
        {
            Vector2 look = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                look = Mouse.current.delta.ReadValue() * 0.1f;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            if (look == Vector2.zero)
            {
                try
                {
                    look = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
                }
                catch { }
            }
#endif
            return look;
        }

        private bool IsSprintPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed))
            {
                return true;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) return true;
            }
            catch { }
#endif
            return false;
        }

        private bool WasInteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) return true;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetKeyDown(KeyCode.E)) return true;
            }
            catch { }
#endif
            return false;
        }

        private bool WasEscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetKeyDown(KeyCode.Escape)) return true;
            }
            catch { }
#endif
            return false;
        }

        private bool WasF1Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) return true;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetKeyDown(KeyCode.F1)) return true;
            }
            catch { }
#endif
            return false;
        }

        private bool WasMouseClickPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetMouseButtonDown(0)) return true;
            }
            catch { }
#endif
            return false;
        }

        private bool WasToggleMapPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) return true;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetKeyDown(KeyCode.M)) return true;
            }
            catch { }
#endif
            return false;
        }

        private bool WasJournalKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame) return true;
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetKeyDown(KeyCode.J)) return true;
            }
            catch { }
#endif
            return false;
        }

        #endregion

        #region In-World UI & Modal Rendering

        private void OnGUI()
        {
            if (WasKeyPressed(KeyCode.F11))
            {
                TogglePlayerDisplayMode();
            }

            if (hotelSurvivalTimer != null && hotelSurvivalTimer.ShouldLockPlayerControls)
            {
                return;
            }

            switch (currentState)
            {
                case PrimaryUIState.Dialogue:
                    DrawHUD();
                    bool needsDialogueScrim =
                        isEnlargedPhotoViewerOpen ||
                        (activeModalPoint != null &&
                         ((activeModalPoint.category == InteractionCategory.CitizenService && citizenReportStep != CitizenReportWorkflowStep.Consultation) ||
                          (activeModalPoint.category == InteractionCategory.BorderConcierge && borderConciergeViewMode == BorderConciergeViewMode.OfficialWaitTimes)));
                    if (needsDialogueScrim)
                    {
                        DrawModalScrim();
                    }
                    if (activeModalPoint != null)
                    {
                        DrawActiveDialogue(activeModalPoint);
                    }
                    if (isEnlargedPhotoViewerOpen)
                    {
                        DrawEnlargedPhotoViewerModal(currentLanguage == "es");
                    }
                    break;

                case PrimaryUIState.PauseMenu:
                    DrawHUD();
                    DrawModalScrim();
                    if (isSettingsDrawerOpen)
                    {
                        DrawSettingsDrawer();
                    }
                    else
                    {
                        DrawPauseMenu();
                    }
                    break;

                case PrimaryUIState.ControlsGuide:
                    DrawHUD();
                    DrawModalScrim();
                    DrawControlsOverlay();
                    break;

                case PrimaryUIState.Journal:
                    DrawHUD();
                    DrawModalScrim();
                    DrawDiscoveryJournalModal();
                    break;

                case PrimaryUIState.Exploration:
                default:
                    if (currentAerialMode == AerialViewMode.DroneFreeFlight)
                    {
                        DrawHUD();
                        if (showCompass) DrawCompassStrip();
                        DrawDroneFlightHUD();
                        break;
                    }
                    if (currentAerialMode == AerialViewMode.SatelliteTopDown)
                    {
                        DrawHUD();
                        DrawSatelliteMapHUD();
                        break;
                    }

                    DrawReticle();
                    DrawHUD();
                    bool inBackroomsHud = IsInBackroomsMode();
                    bool inUndergroundHud = IsUndergroundOrTunnelHud();
                    if (!inBackroomsHud)
                    {
                        if (showCompass) DrawCompassStrip();
                        if (!inUndergroundHud)
                        {
                            if (showLandmarkHUD) DrawNearbyLandmarksHUD();
                            if (showMinimap) DrawCorridorMinimap();
                            DrawGoogleMapsLayerSwitcherCard();
                            DrawWorldSpaceNPCNameplates();
                        }
                    }
                    if (activePrimaryClueModal != null)
                    {
                        DrawModalScrim();
                        DrawPrimaryClueModal(activePrimaryClueModal);
                    }
                    else if (activeKeypadDoor != null)
                    {
                        DrawModalScrim();
                        DrawSecretKeypadModal();
                    }
                    else if (activeLaptopChat != null)
                    {
                        Camera viewCam = playerCamera != null ? playerCamera.GetComponent<Camera>() : Camera.main;
                        activeLaptopChat.DrawAttachedChatOverlay(viewCam, currentLanguage == "es");
                        if (!activeLaptopChat.IsChatOpen)
                        {
                            CloseLaptopChatSession();
                        }
                    }
                    else
                    {
                        if (inBackroomsHud && currentNearbyBackroomsExit != null && currentNearbyBackroomsExit.ShouldDisplayPrompt() && isCursorLocked)
                        {
                            DrawBackroomsExitPrompt(currentNearbyBackroomsExit);
                        }
                        else if (inBackroomsHud && currentNearbyElevatorDoor != null && isCursorLocked)
                        {
                            string elevPrompt = currentNearbyElevatorDoor.GetPromptText(currentLanguage == "es");
                            if (!string.IsNullOrEmpty(elevPrompt))
                            {
                                DrawSewerInteractPrompt(elevPrompt);
                            }
                        }
                        else if (!inBackroomsHud && currentNearbyManhole != null && isCursorLocked)
                        {
                            DrawSewerInteractPrompt(currentNearbyManhole.GetPromptTextForDirection(currentManholeGoingDown, currentLanguage == "es"));
                        }
                        else if (!inBackroomsHud && currentNearbyOutflowGate != null && isCursorLocked)
                        {
                            DrawSewerInteractPrompt(currentNearbyOutflowGate.GetPromptText(currentLanguage == "es"));
                        }
                        else if (!inBackroomsHud && currentNearbyChihuasEmergencyDoor != null && isCursorLocked)
                        {
                            DrawSewerInteractPrompt(currentNearbyChihuasEmergencyDoor.GetPromptText(currentLanguage == "es"));
                        }
                        else if (!inBackroomsHud && currentNearbyTunnelDoor != null && isCursorLocked)
                        {
                            DrawSewerInteractPrompt(currentNearbyTunnelDoor.GetPromptText(currentLanguage == "es"));
                        }
                        else if (!inBackroomsHud && currentNearbyTunnelGenerator != null && isCursorLocked)
                        {
                            DrawSewerInteractPrompt(currentNearbyTunnelGenerator.GetPromptText(currentLanguage == "es"));
                        }
                        else if (!inBackroomsHud && currentNearbyTunnelFuelCan != null && isCursorLocked)
                        {
                            DrawSewerInteractPrompt(currentNearbyTunnelFuelCan.GetPromptText(currentLanguage == "es"));
                        }
                        else if (!inBackroomsHud && currentNearbyElPasoOneWayDoor != null && isCursorLocked)
                        {
                            DrawSewerInteractPrompt(currentNearbyElPasoOneWayDoor.GetPromptText(transform.position, currentLanguage == "es"));
                        }
                        else if (!inBackroomsHud && ShouldPreferKeypadDoorOverNpc() && isCursorLocked)
                        {
                            if (!currentNearbyKeypadDoor.ShouldUseStealthPromptMode(transform.position))
                            {
                                DrawKeypadDoorPrompt(currentNearbyKeypadDoor);
                            }
                        }
                        else if (!inBackroomsHud && currentNearbyPoint != null && isCursorLocked)
                        {
                            DrawInteractionPrompt(currentNearbyPoint);
                        }
                        else if (inBackroomsHud && currentAimedLaptopChat != null && isCursorLocked)
                        {
                            DrawSewerInteractPrompt(currentAimedLaptopChat.GetPromptText(currentLanguage == "es"));
                        }
                        else if (inBackroomsHud && currentAimedAuxPhone != null && cachedHotelCoordinator != null && cachedHotelCoordinator.CanAnswerPhone && isCursorLocked)
                        {
                            DrawSewerInteractPrompt(currentAimedAuxPhone.GetAnswerPromptText(
                                currentLanguage == "es",
                                cachedHotelCoordinator.IsDeparturePhase));
                        }
                        else if (inBackroomsHud && currentAimedPrimaryClue != null && isCursorLocked)
                        {
                            DrawSewerInteractPrompt(currentAimedPrimaryClue.GetPromptText(currentLanguage == "es"));
                        }
                        else if (currentAimedArtifact != null && isCursorLocked)
                        {
                            DrawSecretVaultArtifactDossierHUD(currentAimedArtifact);
                        }
                        else if (currentNearbyKeypadDoor != null && isCursorLocked)
                        {
                            if (!currentNearbyKeypadDoor.ShouldUseStealthPromptMode(transform.position))
                            {
                                DrawKeypadDoorPrompt(currentNearbyKeypadDoor);
                            }
                        }
                        DrawFlashlightStatusBadgeHUD();
                    }
                    if (!string.IsNullOrEmpty(interactionFeedbackMessage) && Time.unscaledTime < interactionFeedbackUntilTime)
                    {
                        DrawInteractionFeedbackBanner();
                    }
                    if (activeKeypadDoor == null && !string.IsNullOrEmpty(discoveryToastMessage) && Time.unscaledTime < discoveryToastUntilTime)
                    {
                        DrawDiscoveryToastHUD();
                    }
                    if (isFideicomisoCameraPipOpen)
                    {
                        DrawFideicomisoCameraEasterEggPiP();
                    }
                    break;
            }
        }

        private Texture2D stealthReticleRingTex;

        private Texture2D GetStealthReticleRingTexture()
        {
            if (stealthReticleRingTex != null) return stealthReticleRingTex;
            const int s = 32;
            stealthReticleRingTex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float c = (s - 1) * 0.5f;
            float outerR = 13.5f;
            float innerR = 10.0f;
            Color[] px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float aOut = Mathf.Clamp01(outerR - d + 0.5f);
                    float aIn = Mathf.Clamp01(d - innerR + 0.5f);
                    float a = Mathf.Min(aOut, aIn);
                    px[y * s + x] = new Color(1f, 0.24f, 0.24f, a);
                }
            }
            stealthReticleRingTex.SetPixels(px);
            stealthReticleRingTex.Apply(false, false);
            return stealthReticleRingTex;
        }

        private void DrawReticle()
        {
            if (currentState != PrimaryUIState.Exploration || !isCursorLocked) return;

            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.5f;
            const float size = 6f;

            Color oldColor = GUI.color;
            bool stealthCue = currentAimedKeypadDoor != null &&
                              currentAimedKeypadDoor.ShouldUseStealthPromptMode(transform.position);
            if (stealthCue)
            {
                // Variant B: zero text, subtle crimson pulsing micro-ring around the center dot
                float pulse = 0.62f + 0.30f * Mathf.Sin(Time.unscaledTime * 4.2f);
                float ringSz = 18f + 2f * Mathf.Sin(Time.unscaledTime * 4.2f);
                GUI.color = new Color(1f, 0.28f, 0.28f, pulse);
                GUI.DrawTexture(new Rect(centerX - ringSz * 0.5f, centerY - ringSz * 0.5f, ringSz, ringSz), GetStealthReticleRingTexture(), ScaleMode.ScaleToFit, true);
                GUI.color = new Color(1f, 0.32f, 0.28f, 0.96f);
                GUI.Box(new Rect(centerX - (size * 0.5f), centerY - (size * 0.5f), size, size), GUIContent.none);
            }
            else
            {
                GUI.color = new Color(1f, 1f, 1f, 0.75f);
                GUI.Box(new Rect(centerX - (size * 0.5f), centerY - (size * 0.5f), size, size), GUIContent.none);
            }
            GUI.color = oldColor;
        }

        private void DrawHUD()
        {
            bool isEs = currentLanguage == "es";
            bool suppressSurfaceHud = ShouldSuppressSurfaceHudAndAerialModes();

            // Top Bar: Location & Directional Context & Language Switcher & Diagnostics
            Rect topBarRect = new Rect(14, 10, Screen.width - 28, 30);
            GUILayout.BeginArea(topBarRect);
            GUILayout.BeginHorizontal();

            if (!suppressSurfaceHud)
            {
                // Dynamic Location Header with directional guide (surface Juárez corridor only)
                string locationText = GetDynamicLocationContext(isEs);
                GUILayout.Label(locationText, GetLocationHeaderStyle());

                // Time-of-Day Environmental HUD Indicator (Increment 5.15.0)
                if (environmentController != null)
                {
                    GUILayout.Space(8);
                    if (cachedHudTimeStyle == null)
                    {
                        cachedHudTimeStyle = new GUIStyle(GUI.skin.label)
                        {
                            fontSize = 11,
                            fontStyle = FontStyle.Bold
                        };
                    }
                    cachedHudTimeStyle.normal.textColor = environmentController.GetHUDColor();
                    GUILayout.Label(environmentController.GetFormattedHUDString(isEs), cachedHudTimeStyle);
                }
            }

            GUILayout.FlexibleSpace();

            // Quick Top-Bar Aerial Mode Toggles (Drone 3D [V] & Satellite [G]) - disabled/hidden inside Hotel world and Sewer Tunnel/El Paso
            if (currentState == PrimaryUIState.Exploration && !IsAerialViewSuppressed())
            {
                Color prevBg = GUI.backgroundColor;

                if (currentAerialMode == AerialViewMode.DroneFreeFlight)
                {
                    GUI.backgroundColor = new Color(0.25f, 0.95f, 0.65f);
                }
                string droneBtnLabel = isEs ? "Dron 3D [V]" : "3D Drone [V]";
                if (GUILayout.Button(droneBtnLabel, GUILayout.Width(90), GUILayout.Height(24)))
                {
                    SetAerialViewMode(currentAerialMode == AerialViewMode.DroneFreeFlight ? AerialViewMode.GroundFirstPerson : AerialViewMode.DroneFreeFlight);
                }
                GUI.backgroundColor = prevBg;

                GUILayout.Space(4);

                if (currentAerialMode == AerialViewMode.SatelliteTopDown)
                {
                    GUI.backgroundColor = new Color(0.35f, 0.85f, 1f);
                }
                string satBtnLabel = isEs ? "Satélite [G]" : "Satellite [G]";
                if (GUILayout.Button(satBtnLabel, GUILayout.Width(92), GUILayout.Height(24)))
                {
                    SetAerialViewMode(currentAerialMode == AerialViewMode.SatelliteTopDown ? AerialViewMode.GroundFirstPerson : AerialViewMode.SatelliteTopDown);
                }
                GUI.backgroundColor = prevBg;

                GUILayout.Space(6);
            }

            // Discovery Journal [J] & Help [F1] Toggles in HUD (hidden during dialogue to prevent interruption)
            if (currentState != PrimaryUIState.Dialogue)
            {
                string journalBtnLabel = (currentState == PrimaryUIState.Journal)
                    ? (isEs ? "Diario [J] [OK]" : "Journal [J] [OK]")
                    : (isEs ? "Diario [J]" : "Journal [J]");

                if (GUILayout.Button(journalBtnLabel, GUILayout.Width(96), GUILayout.Height(24)))
                {
                    if (currentState == PrimaryUIState.Journal)
                    {
                        CloseDiscoveryJournal();
                    }
                    else
                    {
                        OpenDiscoveryJournal(currentState);
                    }
                }

                GUILayout.Space(4);

                string helpBtnLabel = (currentState == PrimaryUIState.ControlsGuide)
                    ? (isEs ? "Ayuda [F1] [OK]" : "Help [F1] [OK]")
                    : (isEs ? "Ayuda [F1]" : "Help [F1]");

                if (GUILayout.Button(helpBtnLabel, GUILayout.Width(82), GUILayout.Height(24)))
                {
                    if (currentState == PrimaryUIState.ControlsGuide)
                    {
                        CloseControlsGuide();
                    }
                    else
                    {
                        OpenControlsGuide(currentState);
                    }
                }

                GUILayout.Space(6);
            }

            // Language Switcher in HUD
            if (GUILayout.Button(isEs ? "ES" : "EN", GUILayout.Width(45), GUILayout.Height(24)))
            {
                CurrentLanguage = isEs ? "en" : "es";
            }

            GUILayout.Space(10);

            // FPS Counter badge (Thermal Health indicator)
            if (cachedHudFpsStyle == null)
            {
                cachedHudFpsStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.45f, 0.85f, 1f) }
                };
            }
            if (currentFpsDisplay != cachedFpsLabelValue)
            {
                cachedFpsLabelValue = currentFpsDisplay;
                cachedFpsLabelText = $"[{currentFpsDisplay} FPS]";
            }
            GUILayout.Label(cachedFpsLabelText, cachedHudFpsStyle);

            GUILayout.Space(10);

            // Server Diagnostics Pill
            if (cachedHudStatusStyle == null)
            {
                cachedHudStatusStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold
                };
            }
            cachedHudStatusStyle.normal.textColor = serverStatusColor;
            GUILayout.Label(serverStatusText, cachedHudStatusStyle);

            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            // Bottom-Left Navigation Hints (Ground Exploration only)
            if (currentState == PrimaryUIState.Exploration && currentAerialMode == AerialViewMode.GroundFirstPerson && isCursorLocked)
            {
                Rect hintsRect = new Rect(15, Screen.height - 34, 960, 26);
                string hints;
                if (IsUndergroundOrTunnelHud())
                {
                    hints = isEs
                        ? "WASD: Caminar | Shift: Correr | F: Linterna | E: Interactuar | J: Diario | Tab: Ratón | F11: Pantalla | F1: Guía"
                        : "WASD: Walk | Shift: Sprint | F: Flashlight | E: Interact | J: Journal | Tab: Cursor | F11: Screen | F1: Guide";
                }
                else if (suppressSurfaceHud)
                {
                    hints = isEs
                        ? "WASD: Caminar | Shift: Correr | E: Interactuar | Tab: Ratón | F11: Pantalla | F1: Guía"
                        : "WASD: Walk | Shift: Sprint | E: Interact | Tab: Cursor | F11: Screen | F1: Guide";
                }
                else
                {
                    hints = isEs
                        ? "WASD: Caminar | Shift: Correr | E: Hablar | V: Dron 3D | G: Vista Satelital | M: Minimapa | Tab: Ratón | F11: Pantalla | F1: Guía"
                        : "WASD: Walk | Shift: Sprint | E: Talk | V: 3D Drone | G: Satellite View | M: Minimap | Tab: Cursor | F11: Screen | F1: Guide";
                }
                GUI.Label(hintsRect, hints, GetMutedStyle());
            }
        }

        private bool ShouldSuppressNpcNameplate(InteractionPoint pt)
        {
            if (pt == null) return true;
            if (currentState == PrimaryUIState.Dialogue) return true;
            if (activeModalPoint != null && pt == activeModalPoint) return true;
            if (pt.isWorldBubbleActive) return true;
            if (IsEstebanChihuas(pt))
            {
                // Strictly prevent nameplate leaking outside the glass storefront when Esteban is indoors
                if (pt.transform.position.x < -12.00f && transform.position.x > -12.00f) return true;
                var estebanCtrl = pt.GetComponent<EstebanChihuasDoormanController>();
                // When Off Duty, only allow his [Off Duty] nameplate once the player is physically inside La Esquina de Chihuas
                if (estebanCtrl != null && estebanCtrl.IsOffDuty && transform.position.x > -12.05f) return true;
            }
            return false;
        }

        private bool IsNpcVisibleThroughOpaqueWalls(Vector3 camPos, InteractionPoint pt)
        {
            if (pt == null) return false;
            Vector3[] samplePoints =
            {
                pt.transform.position + Vector3.up * 1.65f,
                pt.transform.position + Vector3.up * 1.25f,
            };

            for (int s = 0; s < samplePoints.Length; s++)
            {
                Vector3 samplePoint = samplePoints[s];
                Vector3 toTarget = samplePoint - camPos;
                float dist = toTarget.magnitude;
                if (dist <= 0.45f) return true;

                RaycastHit[] hits = Physics.RaycastAll(camPos, toTarget / dist, dist, ~0, QueryTriggerInteraction.Ignore);
                bool blocked = false;
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider col = hits[i].collider;
                    if (col == null) continue;
                    if (col.transform.IsChildOf(transform) || col.transform.IsChildOf(pt.transform)) continue;
                    if (Vector3.Distance(hits[i].point, samplePoint) <= 0.35f) continue;

                    Renderer r = col.GetComponent<Renderer>();
                    if (r == null || !r.enabled) continue;
                    Material mat = r.sharedMaterial;
                    if (mat != null && (mat.renderQueue >= 3000 || (mat.HasProperty("_Surface") && mat.GetFloat("_Surface") >= 0.5f)))
                        continue;
                    if (col.gameObject.name.IndexOf("Glass", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        continue;

                    blocked = true;
                    break;
                }

                if (!blocked) return true;
            }

            return false;
        }

        private void DrawWorldSpaceNPCNameplates()
        {
            if (currentState != PrimaryUIState.Exploration || playerCamera == null) return;

            Camera cam = playerCamera.GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            InteractionPoint[] points = (cachedInteractionPoints != null && cachedInteractionPoints.Length > 0)
                ? cachedInteractionPoints
                : FindObjectsByType<InteractionPoint>(FindObjectsSortMode.None);
            Vector3 camPos = cam.transform.position;

            foreach (var pt in points)
            {
                if (pt == null || pt.IsSuppressedOutsideServiceHours() || ShouldHideNpcForCurrentElevation(pt) || ShouldSuppressNpcNameplate(pt)) continue;
                Vector3 targetPos = pt.transform.position + Vector3.up * 2.15f;
                float dist = Vector3.Distance(camPos, targetPos);
                if (dist > 25f) continue; // Visible within 25 meters

                Vector3 screenPos = cam.WorldToScreenPoint(targetPos);
                if (screenPos.z < 0.5f) continue; // Behind camera
                if (!IsNpcVisibleThroughOpaqueWalls(camPos, pt)) continue;

                float screenY = Screen.height - screenPos.y;
                float screenX = screenPos.x;

                // Screen bounds safety
                if (screenX < 40 || screenX > Screen.width - 40 || screenY < 35 || screenY > Screen.height - 35)
                    continue;

                bool isNearby = (pt == currentNearbyPoint);
                string charName = !string.IsNullOrEmpty(pt.characterName) ? pt.characterName : pt.title;
                string safeAv = FormatSafeAvatar(pt.avatar, charName);
                bool isEs = (currentLanguage == "es");

                string actBadge = "";
                Color nameplateTextColor;

                bool isOffDutyOrClosed = !pt.IsCommunityPlayerProxy() &&
                    (pt.interactionAvailability == "off_duty" || pt.activityState == "off_duty" ||
                     pt.interactionAvailability == "unavailable" || pt.activityState == "unavailable");

                if (pt.IsStorefrontAttendant() && !isOffDutyOrClosed)
                {
                    if (pt.IsStorefrontAttendantServingCustomer())
                    {
                        actBadge = isEs ? " [Ocupado]" : " [Busy]";
                        nameplateTextColor = isNearby ? new Color(1f, 0.95f, 0.2f) : new Color(1f, 0.85f, 0.35f);
                    }
                    else
                    {
                        actBadge = isEs ? " [Disponible]" : " [Available]";
                        nameplateTextColor = isNearby ? new Color(0.35f, 1f, 0.45f) : new Color(0.9f, 0.95f, 1f, 0.92f);
                    }
                }
                else if (pt.interactionAvailability == "available_in_transit" || pt.movementState == "moving")
                {
                    actBadge = isEs ? " [En tránsito]" : " [In Transit]";
                    nameplateTextColor = isNearby ? new Color(0.4f, 0.95f, 1f) : new Color(0.5f, 0.85f, 0.95f);
                }
                else if (pt.interactionAvailability == "available_contextual" || pt.movementState == "arrived" || pt.movementState == "waiting")
                {
                    actBadge = isEs ? " [Descanso / Actividad]" : " [Break / Activity]";
                    nameplateTextColor = isNearby ? new Color(1f, 0.95f, 0.35f) : new Color(1f, 0.85f, 0.45f);
                }
                else if (pt.interactionAvailability == "busy" || pt.activityState == "busy")
                {
                    actBadge = isEs ? " [Ocupado]" : " [Busy]";
                    nameplateTextColor = isNearby ? new Color(1f, 0.95f, 0.2f) : new Color(1f, 0.85f, 0.35f);
                }
                else if (!pt.IsCommunityPlayerProxy() && (pt.interactionAvailability == "off_duty" || pt.activityState == "off_duty"))
                {
                    actBadge = isEs ? " [Fuera de turno]" : " [Off Duty]";
                    nameplateTextColor = isNearby ? new Color(1f, 0.85f, 0.4f) : new Color(0.72f, 0.76f, 0.82f);
                }
                else if (!pt.IsCommunityPlayerProxy() && (pt.interactionAvailability == "unavailable" || pt.activityState == "unavailable"))
                {
                    actBadge = isEs ? " [Cerrado]" : " [Closed]";
                    nameplateTextColor = isNearby ? new Color(0.85f, 0.85f, 0.85f) : new Color(0.6f, 0.6f, 0.65f);
                }
                else
                {
                    actBadge = isEs ? " [Disponible]" : " [Available]";
                    nameplateTextColor = isNearby ? new Color(0.35f, 1f, 0.45f) : new Color(0.9f, 0.95f, 1f, 0.92f);
                }

                string labelText = isNearby
                    ? $"[E] {safeAv} {charName}{actBadge}"
                    : $"{safeAv} {charName}{actBadge}";

                float badgeWidth = Mathf.Clamp(labelText.Length * 8f + 22f, 120f, 320f);
                float badgeHeight = 22f;
                Rect badgeRect = new Rect(screenX - (badgeWidth * 0.5f), screenY - (badgeHeight * 0.5f), badgeWidth, badgeHeight);

                if (cachedNameplateStyle == null)
                {
                    cachedNameplateStyle = new GUIStyle(GUI.skin.box)
                    {
                        fontSize = 11,
                        alignment = TextAnchor.MiddleCenter
                    };
                }
                cachedNameplateStyle.fontStyle = isNearby ? FontStyle.Bold : FontStyle.Normal;
                cachedNameplateStyle.normal.textColor = nameplateTextColor;

                GUI.Box(badgeRect, labelText, cachedNameplateStyle);
            }
        }

        private void DrawInteractionPrompt(InteractionPoint point)
        {
            bool elSenorLastCall = IsElSenorLastCall(point);
            float width = 560;
            float height = elSenorLastCall ? 78f : 54f;
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height - 105;

            Rect rect = new Rect(x, y, width, height);
            GUI.Box(rect, GUIContent.none, GetOpaquePromptStyle());

            GUILayout.BeginArea(new Rect(x + 12, y + 8, width - 24, height - 16));
            GUILayout.BeginHorizontal();

            GUIStyle promptStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.9f, 0.2f) }
            };

            bool isEs = currentLanguage == "es";
            string actionVerb = isEs ? "Hablar con" : "Talk to";
            string charName = !string.IsNullOrEmpty(point.characterName) ? point.characterName : point.title;
            string safePromptAv = FormatSafeAvatar(point.avatar, charName);
            string avatarPrefix = !string.IsNullOrEmpty(safePromptAv) ? $"{safePromptAv} " : "";
            GUILayout.Label($"[E] {actionVerb} {avatarPrefix}{charName}", promptStyle);

            GUILayout.FlexibleSpace();

            GUIStyle subStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = new Color(0.85f, 0.85f, 0.85f) }
            };
            string statusTag = "";
            string promptBadge = point.GetInteractionAvailabilityBadge(currentLanguage);
            string act = point.GetActivityTitle(currentLanguage);

            if (point.interactionAvailability == "available_in_transit" || point.movementState == "moving")
            {
                statusTag = $" • {promptBadge} ({act})";
            }
            else if (point.interactionAvailability == "available_contextual" || point.movementState == "arrived" || point.movementState == "waiting")
            {
                statusTag = $" • {promptBadge} ({act})";
            }
            else if (point.interactionAvailability == "busy" || point.activityState == "busy")
            {
                statusTag = $" • {promptBadge} ({act})";
            }
            else if (point.interactionAvailability == "off_duty" || point.activityState == "off_duty")
            {
                statusTag = $" • {promptBadge}";
            }
            else if (point.interactionAvailability == "unavailable" || point.activityState == "unavailable")
            {
                statusTag = $" • {promptBadge}";
            }
            else
            {
                statusTag = $" • {promptBadge}";
            }

            string subText = isInteractionValidationPending
                ? (isEs ? "Validando con el servidor..." : "Validating with server...")
                : (isEs ? $"{point.subtitle}{statusTag} • Presiona E" : $"{point.subtitle}{statusTag} • Press E");
            GUILayout.Label(subText, subStyle);

            // Last call: in the final 30 s of his wait, the proximity prompt
            // itself carries the warning (primary hook; the chat greeting
            // carries it as well — see EnsureInitialGreeting).
            if (elSenorLastCall)
            {
                GUIStyle lastCallStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(1f, 0.55f, 0.25f) }
                };
                GUILayout.Label(isEs
                    ? "Me voy en treinta segundos. Si vienes, paga ahora."
                    : "I'm leaving in thirty seconds. If you're coming, pay now.", lastCallStyle);
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawInteractionFeedbackBanner()
        {
            float width = Mathf.Min(640f, Screen.width - 40f);
            float height = 56f;
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height - 172f;

            GUI.Box(new Rect(x, y, width, height), GUIContent.none, GetOpaquePromptStyle());
            GUIStyle feedbackStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { textColor = interactionFeedbackColor }
            };
            GUI.Label(new Rect(x + 12f, y + 6f, width - 24f, height - 12f), interactionFeedbackMessage, feedbackStyle);
        }

        private void DrawPauseMenu()
        {
            bool isEs = currentLanguage == "es";
            const float width = 460;
            float maxHeight = Mathf.Max(300f, Screen.height - 40f);
            float desiredHeight = (dynamicPauseMenuHeight > 0f) ? dynamicPauseMenuHeight : 420f;
            float height = Mathf.Min(desiredHeight, maxHeight);

            float x = (Screen.width - width) * 0.5f;
            float y = (Screen.height - height) * 0.5f;

            Rect modalRect = new Rect(x, y, width, height);
            GUI.Box(modalRect, GUIContent.none, GetOpaqueCardStyle());

            GUILayout.BeginArea(new Rect(x + 24, y + 20, width - 48, height - 40));
            GUILayout.BeginVertical();

            bool needsScroll = desiredHeight > maxHeight;
            if (needsScroll)
            {
                pauseMenuScrollPos = GUILayout.BeginScrollView(pauseMenuScrollPos, false, false);
            }

            GUILayout.Label(isEs ? "[Pausa] Menú de Pausa" : "[Pause] Pause Menu", GetModalTitleStyle());
            GUILayout.Label(isEs ? "Avenida Benito Juárez • Paso del Norte" : "Avenida Benito Juárez • Paso del Norte Corridor", GetModalSubtitleStyle());
            GUILayout.Space(14);

            if (GUILayout.Button(isEs ? "> Reanudar Exploración [Esc]" : "> Resume Exploration [Esc]", GUILayout.Height(36)))
            {
                ResumeFromPauseMenu();
            }

            GUILayout.Space(6);

            if (GUILayout.Button(isEs ? "[?] Guía de Controles [F1]" : "[?] Controls Guide [F1]", GUILayout.Height(32)))
            {
                OpenControlsGuide(PrimaryUIState.PauseMenu);
            }

            GUILayout.Space(6);

            if (GUILayout.Button(isEs ? "[J] Diario de Descubrimientos [J]" : "[J] Discovery Journal [J]", GUILayout.Height(32)))
            {
                OpenDiscoveryJournal(PrimaryUIState.PauseMenu);
            }

            GUILayout.Space(6);

            if (GUILayout.Button(isEs ? "[*] Ajustes de Audio, Navegación y Rendimiento" : "[*] Audio, Navigation & Performance Settings", GUILayout.Height(34)))
            {
                isSettingsDrawerOpen = true;
            }

            GUILayout.Space(6);

            string langToggleLabel = isEs ? "[ES] Idioma: Español [Cambiar a EN]" : "[EN] Language: English [Switch to ES]";
            if (GUILayout.Button(langToggleLabel, GUILayout.Height(32)))
            {
                CurrentLanguage = isEs ? "en" : "es";
            }

            GUILayout.Space(10);

            PlayerProgressionService progression = PlayerProgressionService.Shared;
            string checkpointLabel = progression.GetLocalizedCheckpointLabel(isEs);
            int evidenceCount = progression.CurrentData.permanent.discoveredEvidenceIds.Count;
            GUILayout.Label(
                isEs
                    ? $"Progreso local: {checkpointLabel} • Evidencias: {evidenceCount}"
                    : $"Local Progress: {checkpointLabel} • Evidence: {evidenceCount}",
                GetMutedStyle());

            if (progression.IsWriteProtectedDueToLoadFailure)
            {
                Color warnPrev = GUI.color;
                GUI.color = new Color(1f, 0.72f, 0.30f);
                GUILayout.Label(
                    isEs
                        ? "Aviso: archivo de guardado previo ilegible/no compatible (conservado intacto)."
                        : "Notice: previous save unreadable/unsupported (preserved untouched).",
                    GetMutedStyle());
                GUI.color = warnPrev;
            }

            GUILayout.BeginHorizontal();
            if (!confirmNewGameReset)
            {
                if (GUILayout.Button(isEs ? "Guardar Progreso" : "Save Progress", GUILayout.Height(30)))
                {
                    ProgressionSaveResult saveRes = progression.SaveNow();
                    SetPauseProgressionFeedback(
                        saveRes.Success
                            ? (isEs ? "Progreso guardado localmente." : "Progress saved locally.")
                            : (isEs ? $"No se guardó: {saveRes.ErrorMessage}" : $"Save skipped: {saveRes.ErrorMessage}"),
                        saveRes.Success ? new Color(0.32f, 0.96f, 0.52f) : new Color(1.0f, 0.62f, 0.30f),
                        3.5f);
                }
                if (GUILayout.Button(isEs ? "Nueva Partida" : "New Game", GUILayout.Height(30)))
                {
                    confirmNewGameReset = true;
                }
            }
            else
            {
                Color cPrev = GUI.color;
                GUI.color = new Color(1f, 0.75f, 0.35f);
                if (GUILayout.Button(isEs ? "Confirmar Nueva Partida" : "Confirm New Game", GUILayout.Height(30)))
                {
                    StartNewLocalGame();
                }
                GUI.color = cPrev;
                if (GUILayout.Button(isEs ? "Cancelar" : "Cancel", GUILayout.Height(30), GUILayout.Width(100)))
                {
                    confirmNewGameReset = false;
                }
            }
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(pauseProgressionFeedback) && Time.unscaledTime < pauseProgressionFeedbackUntilTime)
            {
                Color fbPrev = GUI.color;
                GUI.color = pauseProgressionFeedbackColor;
                GUILayout.Label(pauseProgressionFeedback, GetMutedStyle());
                GUI.color = fbPrev;
            }

            GUILayout.Space(10);

            Color prevColor = GUI.color;
            GUI.color = new Color(1f, 0.55f, 0.55f);
            if (GUILayout.Button(isEs ? "[X] Salir al Escritorio [Alt+F4]" : "[X] Quit to Desktop [Alt+F4]", GUILayout.Height(34)))
            {
                QuitGame();
            }
            GUI.color = prevColor;

            GUILayout.Space(10);
            GUILayout.Label(isEs ? "Presiona Esc para reanudar el juego" : "Press Escape to resume gameplay", GetMutedStyle());

            if (needsScroll)
            {
                GUILayout.EndScrollView();
            }

            GUILayout.EndVertical();

            if (Event.current.type == EventType.Repaint)
            {
                float measured = GUILayoutUtility.GetLastRect().height;
                if (measured > 50f)
                {
                    float totalNeeded = measured + 48f;
                    if (Mathf.Abs(totalNeeded - dynamicPauseMenuHeight) > 2f)
                    {
                        dynamicPauseMenuHeight = totalNeeded;
                    }
                }
            }

            GUILayout.EndArea();
        }

        private void DrawSettingsDrawer()
        {
            bool isEs = currentLanguage == "es";
            const float width = 560;
            float maxHeight = Mathf.Max(300f, Screen.height - 40f);
            float desiredHeight = (dynamicSettingsHeight > 0f) ? dynamicSettingsHeight : 650f;
            float height = Mathf.Min(desiredHeight, maxHeight);

            float x = (Screen.width - width) * 0.5f;
            float y = (Screen.height - height) * 0.5f;

            Rect modalRect = new Rect(x, y, width, height);
            GUI.Box(modalRect, GUIContent.none, GetOpaqueCardStyle());

            GUILayout.BeginArea(new Rect(x + 24, y + 18, width - 48, height - 36));
            GUILayout.BeginVertical();

            bool needsScroll = desiredHeight > maxHeight;
            if (needsScroll)
            {
                settingsDrawerScrollPos = GUILayout.BeginScrollView(settingsDrawerScrollPos, false, false);
            }

            // Header
            GUILayout.BeginHorizontal();
            GUILayout.Label(isEs ? "[Ajustes] Sistema, Sonido y Rendimiento" : "[Settings] System, Audio & Performance", GetModalTitleStyle());
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(isEs ? "[X] Volver [Esc]" : "[X] Back [Esc]", GUILayout.Width(110), GUILayout.Height(24)))
            {
                isSettingsDrawerOpen = false;
            }
            GUILayout.EndHorizontal();

            GUILayout.Label(isEs ? "Avenida Benito Juárez • Preferencias de Usuario" : "Avenida Benito Juárez • User Preferences", GetModalSubtitleStyle());
            GUILayout.Space(10);

            // Section 1: Audio System
            GUIStyle sectionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.85f, 0.3f) }
            };

            GUILayout.Label(isEs ? "Audio y Salida Maestra:" : "Audio & Master Output:", sectionStyle);

            GUILayout.BeginHorizontal();
            GUILayout.Label(isEs ? $"Volumen Master: {(int)(masterVolume * 100f)}%" : $"Master Volume: {(int)(masterVolume * 100f)}%", GUILayout.Width(160));
            float newVolume = GUILayout.HorizontalSlider(masterVolume, 0.0f, 1.0f);
            if (Mathf.Abs(newVolume - masterVolume) > 0.005f)
            {
                MasterVolume = newVolume;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);

            GUILayout.BeginHorizontal();
            string muteText = isAudioMuted
                ? (isEs ? "[Silenciado] Audio Desactivado [Reactivar]" : "[Muted] Audio Off [Unmute]")
                : (isEs ? "[Activo] Audio Habilitado [Silenciar]" : "[Active] Audio On [Mute]");

            Color prevBtnColor = GUI.color;
            if (isAudioMuted) GUI.color = new Color(1f, 0.6f, 0.6f);
            if (GUILayout.Button(muteText, GUILayout.Height(30)))
            {
                IsAudioMuted = !isAudioMuted;
            }
            GUI.color = prevBtnColor;
            GUILayout.EndHorizontal();

            GUILayout.Space(6);

            // Truthful technical disclosure
            string audioDisclosure = isEs
                ? "<b>Aviso de Sistema:</b> La escena modula la ganancia global mediante AudioListener de Unity. La versión actual no distribuye archivos de audio estáticos en disco; este regulador controla la escucha del ejecutable."
                : "<b>System Disclosure:</b> The scene modulates global gain via Unity's AudioListener. The current release bundles no static audio files on disk; this control manages executable listener gain.";
            GUILayout.Label(audioDisclosure, GetMutedStyle());

            GUILayout.Space(12);

            // Section 2: Navigation & HUD Visual Aids
            GUILayout.Label(isEs ? "Ayudas Visuales de Navegación:" : "Navigation & HUD Visual Aids:", sectionStyle);

            bool newCompass = GUILayout.Toggle(showCompass, isEs ? " Mostrar Brújula de Orientación (Ribbon Superior)" : " Show Orientation Compass (Top Ribbon)");
            if (newCompass != showCompass)
            {
                ShowCompass = newCompass;
            }

            bool newLandmarks = GUILayout.Toggle(showLandmarkHUD, isEs ? " Mostrar Indicador de Puntos de Interés Cercanos (Radar)" : " Show Nearby Landmarks Radar HUD");
            if (newLandmarks != showLandmarkHUD)
            {
                ShowLandmarkHUD = newLandmarks;
            }

            bool newMinimap = GUILayout.Toggle(showMinimap, isEs ? " Mostrar Minimapa 2D del Corredor (Tecla M)" : " Show 2D Corridor Minimap (Key M)");
            if (newMinimap != showMinimap)
            {
                ShowMinimap = newMinimap;
            }

            GUILayout.Space(12);

            // Section 3: Performance & Thermal Safeguard (Protección contra apagones por sobrecalentamiento)
            GUILayout.Label(isEs ? "Rendimiento y Protección Térmica (Límite FPS):" : "Performance & Thermal Safeguard (FPS Cap):", sectionStyle);

            GUILayout.BeginHorizontal();
            Color prevBg = GUI.backgroundColor;
            if (targetFramerate == 60) GUI.backgroundColor = new Color(0.4f, 0.9f, 0.5f);
            if (GUILayout.Button(isEs ? "60 FPS (Estándar Recomendado)" : "60 FPS (Standard Recommended)", GUILayout.Height(28)))
            {
                TargetFramerate = 60;
            }
            GUI.backgroundColor = prevBg;

            GUILayout.Space(10);

            bool block30FpsHere = RemanenciaTemporalOpticalReveal.IsAnySurveillanceMonitorBlocking30Fps;
            bool prevGuiEnabled = GUI.enabled;
            if (block30FpsHere) GUI.enabled = false;
            if (targetFramerate == 30) GUI.backgroundColor = new Color(0.4f, 0.9f, 0.5f);
            if (GUILayout.Button(isEs ? "30 FPS (Modo Laptop Fría / Batería)" : "30 FPS (Cool Laptop / Eco Mode)", GUILayout.Height(28)))
            {
                TargetFramerate = 30;
            }
            GUI.enabled = prevGuiEnabled;
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            if (block30FpsHere)
            {
                GUILayout.Space(2);
                GUILayout.Label(
                    isEs
                        ? "60 FPS requerido temporalmente dentro de la sala de vigilancia."
                        : "60 FPS temporarily required inside the surveillance room.",
                    GetMutedStyle());
            }

            GUILayout.Space(4);
            string fpsExplanation = isEs
                ? $"<b>Protección Activa:</b> VSync [1: Sincronizado] • Límite [{targetFramerate} FPS] • Medición: [{currentFpsDisplay} FPS]. Limita el uso de GPU/CPU para evitar sobrecalentamiento y apagones térmicos."
                : $"<b>Active Protection:</b> VSync [1: Synced] • Cap [{targetFramerate} FPS] • Current: [{currentFpsDisplay} FPS]. Restricts GPU/CPU usage to prevent thermal saturation and emergency shutdowns.";
            GUILayout.Label(fpsExplanation, GetMutedStyle());

            // Section 3B: Display Mode (Windowed vs Borderless Fullscreen - never ExclusiveFullScreen)
            GUILayout.Space(10);
            GUILayout.Label(isEs ? "Modo de Pantalla (Windows):" : "Display Mode (Windows):", sectionStyle);

            bool isBorderlessNow = Screen.fullScreenMode == FullScreenMode.FullScreenWindow ||
                                   Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen;
            GUILayout.BeginHorizontal();
            if (!isBorderlessNow) GUI.backgroundColor = new Color(0.4f, 0.9f, 0.5f);
            if (GUILayout.Button(isEs ? "Ventana [F11] (Recomendado)" : "Windowed [F11] (Recommended)", GUILayout.Height(28)))
            {
                ApplyPlayerDisplayMode(useBorderlessFullscreen: false, persistPreference: true);
            }
            GUI.backgroundColor = prevBg;

            GUILayout.Space(10);

            if (isBorderlessNow) GUI.backgroundColor = new Color(0.4f, 0.9f, 0.5f);
            if (GUILayout.Button(isEs ? "Pantalla Completa Sin Bordes [F11]" : "Borderless Fullscreen [F11]", GUILayout.Height(28)))
            {
                ApplyPlayerDisplayMode(useBorderlessFullscreen: true, persistPreference: true);
            }
            GUI.backgroundColor = prevBg;
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.Label(isEs
                ? "Ambos modos permiten minimizar, usar Alt+Tab, ver la barra de Windows y tomar capturas de pantalla."
                : "Both modes support minimizing, Alt+Tab, accessing the Windows taskbar, and taking screenshots.", GetMutedStyle());

            // Section 4: Control de Plumas Vehiculares de Peaje (Arcos 1 - 4)
            GUILayout.Space(10);
            GUILayout.Label(isEs ? "Plumas Vehiculares de Peaje (Arco 1 - 4):" : "Bridge Toll Barrier Gates (Arch 1 - 4):", sectionStyle);

            TollBarrierController barriers = TollBarrierController.Instance ?? FindFirstObjectByType<TollBarrierController>();
            if (barriers != null)
            {
                GUILayout.BeginHorizontal();
                for (int i = 1; i <= 4; i++)
                {
                    bool isOpen = barriers.IsBarrierOpen(i);
                    Color oldBg = GUI.backgroundColor;
                    GUI.backgroundColor = isOpen ? new Color(0.4f, 0.95f, 0.5f) : new Color(0.95f, 0.4f, 0.4f);
                    string btnText = isEs
                        ? $"Arco {i}: {(isOpen ? "Abierta [✓]" : "Cerrada [✕]")}"
                        : $"Arch {i}: {(isOpen ? "Open [✓]" : "Closed [✕]")}";
                    if (GUILayout.Button(btnText, GUILayout.Height(28)))
                    {
                        barriers.ToggleBarrier(i);
                    }
                    GUI.backgroundColor = oldBg;
                    if (i < 4) GUILayout.Space(6);
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label(isEs ? "Controlador de plumas disponible en escena." : "Barrier controller active in scene.", GetMutedStyle());
            }

            GUILayout.Space(10);

            // Bottom Return Button
            if (GUILayout.Button(isEs ? "<- Volver al Menú de Pausa [Esc]" : "<- Back to Pause Menu [Esc]", GUILayout.Height(34)))
            {
                isSettingsDrawerOpen = false;
            }

            if (needsScroll)
            {
                GUILayout.EndScrollView();
            }

            GUILayout.EndVertical();

            if (Event.current.type == EventType.Repaint)
            {
                float measured = GUILayoutUtility.GetLastRect().height;
                if (measured > 50f)
                {
                    float totalNeeded = measured + 44f;
                    if (Mathf.Abs(totalNeeded - dynamicSettingsHeight) > 2f)
                    {
                        dynamicSettingsHeight = totalNeeded;
                    }
                }
            }

            GUILayout.EndArea();
        }

        private void DrawCompassStrip()
        {
            if (currentState != PrimaryUIState.Exploration) return;

            bool isEs = currentLanguage == "es";
            float heading = GetPlayerHeading(); // 0 to 359 degrees
            int headingInt = Mathf.RoundToInt(heading) % 360;

            string cardinal;
            string destHint;

            if (SewerTunnelDoorController.IsPlayerInTunnel)
            {
                bool onElPasoSurface = transform.position.y > -0.85f;
                if (heading >= 337.5f || heading < 22.5f)
                {
                    cardinal = "N";
                    destHint = onElPasoSurface
                        ? (isEs ? "Hacia Segundo Barrio (El Paso, TX)" : "Towards Segundo Barrio (El Paso, TX)")
                        : (isEs ? "Hacia El Paso, TX (Salida Norte)" : "Towards El Paso, TX (North Exit)");
                }
                else if (heading >= 22.5f && heading < 67.5f)
                {
                    cardinal = "NE";
                    destHint = onElPasoSurface
                        ? (isEs ? "Hacia E 6th Ave / Segundo Barrio" : "Towards E 6th Ave / Segundo Barrio")
                        : (isEs ? "Hacia El Paso, TX (Noreste)" : "Towards El Paso, TX (Northeast)");
                }
                else if (heading >= 67.5f && heading < 112.5f)
                {
                    cardinal = "E";
                    destHint = onElPasoSurface
                        ? (isEs ? "A lo largo de E 6th Ave (Este)" : "Along E 6th Ave (East)")
                        : (isEs ? "Túnel subterráneo (Dirección Este)" : "Underground tunnel (East)");
                }
                else if (heading >= 112.5f && heading < 157.5f)
                {
                    cardinal = "SE";
                    destHint = onElPasoSurface
                        ? (isEs ? "Hacia el bordo fronterizo (Sureste)" : "Towards border levee (Southeast)")
                        : (isEs ? "Hacia Ciudad Juárez (Sureste)" : "Towards Ciudad Juárez (Southeast)");
                }
                else if (heading >= 157.5f && heading < 202.5f)
                {
                    cardinal = "S";
                    destHint = onElPasoSurface
                        ? (isEs ? "Hacia el Río Bravo y Ciudad Juárez" : "Towards Rio Grande & Ciudad Juárez")
                        : (isEs ? "Hacia Ciudad Juárez (Puerta Metálica)" : "Towards Ciudad Juárez (Steel Door)");
                }
                else if (heading >= 202.5f && heading < 247.5f)
                {
                    cardinal = "SW";
                    destHint = onElPasoSurface
                        ? (isEs ? "Hacia el bordo fronterizo (Suroeste)" : "Towards border levee (Southwest)")
                        : (isEs ? "Hacia Ciudad Juárez (Suroeste)" : "Towards Ciudad Juárez (Southwest)");
                }
                else if (heading >= 247.5f && heading < 292.5f)
                {
                    cardinal = "W";
                    destHint = onElPasoSurface
                        ? (isEs ? "A lo largo de E 6th Ave (Oeste)" : "Along E 6th Ave (West)")
                        : (isEs ? "Túnel subterráneo (Dirección Oeste)" : "Underground tunnel (West)");
                }
                else
                {
                    cardinal = "NW";
                    destHint = onElPasoSurface
                        ? (isEs ? "Hacia E 6th Ave / Segundo Barrio" : "Towards E 6th Ave / Segundo Barrio")
                        : (isEs ? "Hacia El Paso, TX (Noroeste)" : "Towards El Paso, TX (Northwest)");
                }
            }
            else if (heading >= 337.5f || heading < 22.5f)
            {
                cardinal = "N";
                destHint = isEs ? "Hacia Puente Internacional Paso del Norte / Kiosco CBP" : "Towards Paso del Norte Bridge / CBP Kiosk";
            }
            else if (heading >= 22.5f && heading < 67.5f)
            {
                cardinal = "NE";
                destHint = isEs ? "Hacia Fila Peatonal y Kiosco CBP" : "Towards Pedestrian Queue & CBP Kiosk";
            }
            else if (heading >= 67.5f && heading < 112.5f)
            {
                cardinal = "E";
                destHint = isEs ? "Hacia Comercios Acera Este (Farmacia Benavides)" : "Towards East Sidewalk (Farmacias Benavides)";
            }
            else if (heading >= 112.5f && heading < 157.5f)
            {
                cardinal = "SE";
                destHint = isEs ? "Hacia Sector Comercial Este" : "Towards South-East Commercial Zone";
            }
            else if (heading >= 157.5f && heading < 202.5f)
            {
                cardinal = "S";
                destHint = isEs ? "Hacia Entrada Sur / Centro de Ciudad Juárez" : "Towards South Entrance / Downtown Ciudad Juárez";
            }
            else if (heading >= 202.5f && heading < 247.5f)
            {
                cardinal = "SW";
                destHint = isEs ? "Hacia Entrada Sur / Acera Poniente" : "Towards South Entrance / West Sidewalk";
            }
            else if (heading >= 247.5f && heading < 292.5f)
            {
                cardinal = "W";
                destHint = isEs ? "Hacia Acera Poniente (Óptica Fashion, Atención Ciudadana)" : "Towards West Sidewalk (Óptica Fashion, Citizen Service)";
            }
            else
            {
                cardinal = "NW";
                destHint = isEs ? "Hacia Módulo Atención Ciudadana / Puente" : "Towards Citizen Service Desk / Bridge";
            }

            const float ribbonW = 380f;
            const float ribbonH = 26f;
            float ribbonX = (Screen.width - ribbonW) * 0.5f;
            float ribbonY = 42f;

            GUI.Box(new Rect(ribbonX, ribbonY, ribbonW, ribbonH), GUIContent.none, GetNavCardStyle());

            GUIStyle compassTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.MiddleCenter,
                richText = true,
                normal = { textColor = Color.white }
            };

            string stripText = $"<color=#ffcc33>[{cardinal} {headingInt:000}°]</color> <color=#99bbdd>{destHint}</color>";
            GUI.Label(new Rect(ribbonX + 4, ribbonY + 2, ribbonW - 8, ribbonH - 4), stripText, compassTextStyle);
        }

        private void DrawNearbyLandmarksHUD()
        {
            if (currentState != PrimaryUIState.Exploration) return;

            bool isEs = currentLanguage == "es";
            InteractionPoint[] points = (cachedInteractionPoints != null && cachedInteractionPoints.Length > 0)
                ? cachedInteractionPoints
                : FindObjectsByType<InteractionPoint>(FindObjectsSortMode.None);

            if (points == null || points.Length == 0) return;

            Vector3 playerPos = transform.position;
            Vector3 forward = transform.forward;
            forward.y = 0;
            forward.Normalize();

            // Find up to 3 closest points
            var sortedPoints = new List<Tuple<float, InteractionPoint, string, string>>();

            foreach (var pt in points)
            {
                if (pt == null || pt.IsSuppressedOutsideServiceHours() || ShouldHideNpcForCurrentElevation(pt)) continue;
                float dist = Vector3.Distance(playerPos, pt.transform.position);

                Vector3 toTarget = pt.transform.position - playerPos;
                toTarget.y = 0;
                float angle = Vector3.SignedAngle(forward, toTarget.normalized, Vector3.up);

                string dirArrow;
                if (Mathf.Abs(angle) <= 35f)
                {
                    dirArrow = "[^] " + (isEs ? "Frente" : "Ahead");
                }
                else if (angle > 35f && angle <= 145f)
                {
                    dirArrow = "[>] " + (isEs ? "Der" : "Right");
                }
                else if (angle < -35f && angle >= -145f)
                {
                    dirArrow = "[<] " + (isEs ? "Izq" : "Left");
                }
                else
                {
                    dirArrow = "[v] " + (isEs ? "Atrás" : "Back");
                }

                string catBadge = "";
                switch (pt.category)
                {
                    case InteractionCategory.BorderConcierge:
                        catBadge = "[CBP]";
                        break;
                    case InteractionCategory.CitizenService:
                        catBadge = "[Muni]";
                        break;
                    case InteractionCategory.StorefrontAttendant:
                        catBadge = isEs ? "[Comercio]" : "[Store]";
                        break;
                    case InteractionCategory.SyntheticWitness:
                        catBadge = isEs ? "[Fila]" : "[Queue]";
                        break;
                    case InteractionCategory.PeripheralResident:
                        catBadge = isEs ? "[Calle]" : "[Street]";
                        break;
                }

                sortedPoints.Add(new Tuple<float, InteractionPoint, string, string>(dist, pt, dirArrow, catBadge));
            }

            sortedPoints.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            if (sortedPoints.Count == 0) return;

            const float cardW = 280f;
            int count = Mathf.Min(3, sortedPoints.Count);
            float cardH = 28f + count * 22f;
            float cardX = 14f;
            float cardY = 44f;

            GUI.Box(new Rect(cardX, cardY, cardW, cardH), GUIContent.none, GetNavCardStyle());

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.4f, 0.85f, 1f) }
            };

            GUIStyle itemStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                richText = true,
                normal = { textColor = Color.white }
            };

            GUI.Label(new Rect(cardX + 8, cardY + 4, cardW - 16, 18), isEs ? "[Radar] Puntos Cercanos:" : "[Radar] Nearby Points:", titleStyle);

            for (int i = 0; i < count; i++)
            {
                var entry = sortedPoints[i];
                float dist = entry.Item1;
                InteractionPoint pt = entry.Item2;
                string dir = entry.Item3;
                string badge = entry.Item4;
                string name = !string.IsNullOrEmpty(pt.characterName) ? pt.characterName : pt.title;

                float ptEffectiveRadius = GetEffectiveInteractionRadius(pt);
                bool inRange = dist <= ptEffectiveRadius && CanPlayerInteractWithPointAtPosition(pt, playerPos);
                string rangeHint = inRange ? " <color=#44ffbb>[E: Hablar]</color>" : $" <color=#bbccdd>({(int)dist}m)</color>";

                string actBadge = "";
                if (pt.IsStorefrontAttendant())
                {
                    if (pt.activityState == "off_duty" || pt.activityState == "unavailable")
                    {
                        actBadge = " <color=#8899aa>[Fuera]</color>";
                    }
                    else if (pt.IsStorefrontAttendantServingCustomer())
                    {
                        actBadge = " <color=#ffd700>[Ocupado]</color>";
                    }
                    else
                    {
                        actBadge = " <color=#55ff77>[Disp]</color>";
                    }
                }
                else if (pt.activityState == "busy")
                {
                    actBadge = " <color=#ffd700>[Ocupado]</color>";
                }
                else if (!pt.IsCommunityPlayerProxy() && pt.activityState == "off_duty")
                {
                    actBadge = " <color=#8899aa>[Fuera]</color>";
                }
                else if (pt.activityState == "available" || pt.IsCommunityPlayerProxy())
                {
                    actBadge = " <color=#55ff77>[Disp]</color>";
                }

                string line = $"<color=#ffcc33>{dir}</color> {badge} <b>{name}</b>{actBadge}{rangeHint}";
                GUI.Label(new Rect(cardX + 8, cardY + 24 + (i * 22), cardW - 16, 20), line, itemStyle);
            }
        }

        private void DrawCorridorMinimap()
        {
            if (currentState != PrimaryUIState.Exploration) return;

            bool isEs = currentLanguage == "es";

            const float cardW = 160f;
            const float cardH = 262f;
            float cardX = Screen.width - cardW - 14f;
            float cardY = 44f;
            minimapCardRect = new Rect(cardX, cardY, cardW, cardH);

            GUI.Box(minimapCardRect, GUIContent.none, GetNavCardStyle());

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.4f, 0.85f, 1f) }
            };
            GUI.Label(new Rect(cardX, cardY + 4, cardW, 16), isEs ? "Minimapa Corredor [M]" : "Corridor Minimap [M]", titleStyle);

            // Inner map area
            float mapX = cardX + 10f;
            float mapY = cardY + 22f;
            float mapW = cardW - 20f; // 140
            float mapH = 175f;

            // Geometry bounds: X in [-16, +22] (width 38m), Z in [-25, +65] (length 90m)
            const float minX = -16f;
            const float maxX = 22f;
            const float minZ = -25f;
            const float maxZ = 65f;

            Color prevColor = GUI.color;

            // 1. Sidewalk & plaza background (entire corridor width)
            GUI.color = new Color(0.18f, 0.20f, 0.24f, 0.95f);
            GUI.DrawTexture(new Rect(mapX, mapY, mapW, mapH), Texture2D.whiteTexture);

            // 2. Central roadway: X from -7 to +12 (north approach) / -7 to +7 (avenue)
            float roadX = mapX + mapW * ((-7f - minX) / (maxX - minX));
            float roadW = mapW * (14f / (maxX - minX));
            GUI.color = new Color(0.11f, 0.13f, 0.16f, 0.95f);
            GUI.DrawTexture(new Rect(roadX, mapY, roadW, mapH), Texture2D.whiteTexture);

            // 3. Bridge canopy zone at North end: Z from 50 to 65 -> top portion of map
            float bridgeH = mapH * (15f / 90f);
            GUI.color = new Color(0.15f, 0.25f, 0.35f, 0.70f);
            GUI.DrawTexture(new Rect(mapX, mapY, mapW, bridgeH), Texture2D.whiteTexture);

            // North and South labels
            GUIStyle mapNoteStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 9,
                fontStyle = FontStyle.Normal,
                normal = { textColor = new Color(0.8f, 0.9f, 1f, 0.8f) }
            };
            GUI.color = Color.white;
            GUI.Label(new Rect(mapX + 2, mapY, mapW - 4, 14), isEs ? "[N] Puente CBP" : "[N] CBP Bridge", mapNoteStyle);
            GUI.Label(new Rect(mapX + 2, mapY + mapH - 14, mapW - 4, 14), isEs ? "[S] Entrada Sur" : "[S] South Spawn", mapNoteStyle);

            // 4. Draw Landmark blips
            InteractionPoint[] points = (cachedInteractionPoints != null && cachedInteractionPoints.Length > 0)
                ? cachedInteractionPoints
                : FindObjectsByType<InteractionPoint>(FindObjectsSortMode.None);

            if (points != null)
            {
                foreach (var pt in points)
                {
                    if (pt == null || pt.IsSuppressedOutsideServiceHours() || ShouldHideNpcForCurrentElevation(pt)) continue;
                    Vector3 ptPos = pt.transform.position;
                    float nx = Mathf.Clamp01((ptPos.x - minX) / (maxX - minX));
                    float nz = Mathf.Clamp01((ptPos.z - minZ) / (maxZ - minZ));

                    float px = mapX + nx * mapW;
                    float py = mapY + (1.0f - nz) * mapH;

                    Color blipColor;
                    switch (pt.category)
                    {
                        case InteractionCategory.BorderConcierge:
                            blipColor = new Color(0.2f, 0.85f, 1f, 1f); // Cyan
                            break;
                        case InteractionCategory.CitizenService:
                            blipColor = new Color(1f, 0.8f, 0.2f, 1f); // Gold
                            break;
                        case InteractionCategory.StorefrontAttendant:
                            blipColor = new Color(0.4f, 0.95f, 0.4f, 1f); // Green
                            break;
                        case InteractionCategory.PeripheralResident:
                            blipColor = new Color(0.95f, 0.62f, 0.28f, 1f); // Warm Amber (El Riman)
                            break;
                        default:
                            blipColor = new Color(0.7f, 0.7f, 1f, 1f); // Lavender
                            break;
                    }

                    GUI.color = blipColor;
                    GUI.DrawTexture(new Rect(px - 2.5f, py - 2.5f, 5f, 5f), Texture2D.whiteTexture);
                }
            }

            // 5. Draw Player position & heading cone
            Vector3 playerPos = transform.position;
            float pnx = Mathf.Clamp01((playerPos.x - minX) / (maxX - minX));
            float pnz = Mathf.Clamp01((playerPos.z - minZ) / (maxZ - minZ));
            float ppx = mapX + pnx * mapW;
            float ppy = mapY + (1.0f - pnz) * mapH;

            // Heading pointer
            Vector3 fwd = transform.forward;
            float dirX = fwd.x;
            float dirZ = fwd.z;
            float ptrX = ppx + dirX * 6f;
            float ptrY = ppy - dirZ * 6f;

            // Player dot
            GUI.color = new Color(1f, 0.95f, 0.2f, 1f);
            GUI.DrawTexture(new Rect(ppx - 3f, ppy - 3f, 6f, 6f), Texture2D.whiteTexture);

            // Heading dot
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(ptrX - 1.5f, ptrY - 1.5f, 3f, 3f), Texture2D.whiteTexture);

            // Reset GUI color
            GUI.color = prevColor;

            // Map legend footer
            GUIStyle legendStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.7f, 0.7f, 0.7f) }
            };
            GUI.Label(new Rect(cardX, mapY + mapH + 3, cardW, 15), isEs ? "● Tú  ● CBP  ● Muni  ● Tienda" : "● You ● CBP ● Muni ● Store", legendStyle);

            // Quick Aerial Mode Buttons inside Minimap Footer
            GUIStyle miniBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 9,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.88f, 0.96f, 1f) }
            };
            if (GUI.Button(new Rect(cardX + 8f, mapY + mapH + 20f, 70f, 20f), isEs ? "Satélite [G]" : "Sat [G]", miniBtnStyle))
            {
                SetAerialViewMode(AerialViewMode.SatelliteTopDown);
            }
            if (GUI.Button(new Rect(cardX + 82f, mapY + mapH + 20f, 70f, 20f), isEs ? "Dron 3D [V]" : "Drone [V]", miniBtnStyle))
            {
                SetAerialViewMode(AerialViewMode.DroneFreeFlight);
            }
        }

        private void DrawControlsOverlay()
        {
            bool isEs = currentLanguage == "es";
            const float width = 540;
            float maxHeight = Mathf.Max(300f, Screen.height - 40f);
            float desiredHeight = (dynamicControlsHeight > 0f) ? dynamicControlsHeight : 520f;
            float height = Mathf.Min(desiredHeight, maxHeight);
            float x = (Screen.width - width) * 0.5f;
            float y = (Screen.height - height) * 0.5f;

            Rect cardRect = new Rect(x, y, width, height);
            GUI.Box(cardRect, GUIContent.none, GetOpaqueCardStyle());

            GUILayout.BeginArea(new Rect(x + 18, y + 14, width - 36, height - 28));
            GUILayout.BeginVertical();

            bool needsScroll = desiredHeight > maxHeight;
            if (needsScroll)
            {
                controlsGuideScrollPos = GUILayout.BeginScrollView(controlsGuideScrollPos, false, false);
            }

            GUILayout.BeginHorizontal();
            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.3f, 0.9f, 1f) }
            };
            GUILayout.Label(isEs ? "[Guía] Controles y Exploración" : "[Guide] Controls & Exploration Guide", titleStyle);

            GUILayout.FlexibleSpace();

            string topCloseText = (controlsGuideOrigin == PrimaryUIState.PauseMenu)
                ? (isEs ? "[X] Volver [Esc]" : "[X] Back [Esc]")
                : (isEs ? "[X] Cerrar [Esc/F1]" : "[X] Close [Esc/F1]");

            if (GUILayout.Button(topCloseText, GUILayout.Width(110), GUILayout.Height(24)))
            {
                CloseControlsGuide();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);

            GUIStyle sectionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.85f, 0.3f) }
            };

            GUILayout.Label(isEs ? "Movimiento y Navegación:" : "Movement & Navigation:", sectionStyle);
            GUILayout.Label(isEs ? "• WASD / Flechas: Caminar por la avenida" : "• WASD / Arrow Keys: Walk along the avenue", GetMutedStyle());
            GUILayout.Label(isEs ? "• Shift: Correr (Sprint) | Ratón: Mirar alrededor" : "• Shift: Sprint | Mouse: Look around", GetMutedStyle());
            GUILayout.Label(isEs ? "• V: Pilotar Dron Aéreo 3D | G: Vista Satelital estilo Google Maps" : "• V: Fly 3D Aerial Drone | G: Google Maps Satellite View", GetMutedStyle());
            GUILayout.Label(isEs ? "• M: Mostrar / ocultar minimapa 2D del corredor" : "• M: Toggle 2D corridor minimap", GetMutedStyle());
            GUILayout.Label(isEs ? "• Clic en la ventana: Capturar ratón para explorar" : "• Click in window: Capture mouse for first-person exploration", GetMutedStyle());

            GUILayout.Space(6);
            GUILayout.Label(isEs ? "Interacción con Personajes:" : "NPC & Landmark Interaction:", sectionStyle);
            GUILayout.Label(isEs ? "• E: Hablar con personajes al ver el aviso [E]" : "• E: Talk to characters when [E] prompt appears", GetMutedStyle());
            GUILayout.Label(isEs ? "• J: Abrir / cerrar Diario de Descubrimientos" : "• J: Open / close Discovery Journal", GetMutedStyle());
            GUILayout.Label(isEs ? "• Esc: Menú de Pausa y Ajustes (o cerrar diálogo activo)" : "• Esc: Open Pause Menu & Settings (or close active dialogue)", GetMutedStyle());
            GUILayout.Label(isEs ? "• F11: Alternar Ventana / Pantalla Completa Sin Bordes (minimizar, barra de Windows y capturas)" : "• F11: Toggle Windowed / Borderless Fullscreen (minimize, Windows taskbar & screenshots)", GetMutedStyle());
            GUILayout.Label(isEs ? "• F1: Mostrar / ocultar esta guía en cualquier momento" : "• F1: Toggle this controls guide anytime", GetMutedStyle());

            GUILayout.Space(6);
            GUILayout.Label(isEs ? "Puntos de Interés en Avenida Juárez:" : "Inhabitants & Points along Avenida Juárez:", sectionStyle);
            GUILayout.Label(isEs ? "• [Farmacia] Carlos Méndez (Farmacia Benavides, Acera Este)" : "• [Pharmacy] Carlos Méndez (Farmacias Benavides, East sidewalk)", GetMutedStyle());
            GUILayout.Label(isEs ? "• [Óptica] Valeria Domínguez (Óptica Fashion, Acera Poniente)" : "• [Optical] Valeria Domínguez (Óptica Fashion, West sidewalk)", GetMutedStyle());
            GUILayout.Label(isEs ? "• [Atención Ciudadana] Lic. Patricia Morales (Acera Poniente)" : "• [Citizen Service] Lic. Patricia Morales (West sidewalk)", GetMutedStyle());
            GUILayout.Label(isEs ? "• [Testigos] Mateo, Sofía, Héctor (Fila peatonal al puente)" : "• [Witnesses] Mateo, Sofia, Hector (Pedestrian queue to bridge)", GetMutedStyle());
            GUILayout.Label(isEs ? "• [CBP] Elena Ramos (Kiosco oficial de información CBP)" : "• [CBP] Elena Ramos (Official CBP Border Concierge Kiosk)", GetMutedStyle());

            GUILayout.Space(10);

            // Clear bottom navigation button
            if (controlsGuideOrigin == PrimaryUIState.PauseMenu)
            {
                if (GUILayout.Button(isEs ? "<- Volver al Menú de Pausa [Esc]" : "<- Back to Pause Menu [Esc]", GUILayout.Height(34)))
                {
                    CloseControlsGuide();
                }
            }
            else
            {
                if (GUILayout.Button(isEs ? "> Reanudar Exploración [Esc/F1]" : "> Resume Exploration [Esc/F1]", GUILayout.Height(34)))
                {
                    CloseControlsGuide();
                }
            }

            if (needsScroll)
            {
                GUILayout.EndScrollView();
            }

            GUILayout.EndVertical();

            if (Event.current.type == EventType.Repaint)
            {
                float measured = GUILayoutUtility.GetLastRect().height;
                if (measured > 50f)
                {
                    float totalNeeded = measured + 36f;
                    if (Mathf.Abs(totalNeeded - dynamicControlsHeight) > 2f)
                    {
                        dynamicControlsHeight = totalNeeded;
                    }
                }
            }

            GUILayout.EndArea();
        }

        private bool ShouldUseFloatingBubbleDialogue(InteractionPoint point)
        {
            if (point == null) return false;
            if (dialogueLayoutMode == NpcDialogueLayoutMode.RightSidePanelAll) return false;
            if (point.category == InteractionCategory.BorderConcierge ||
                point.category == InteractionCategory.CitizenService)
            {
                return false;
            }
            return true;
        }

        private string GetCompactDialogueStatusText(InteractionPoint point, bool isEs, out Color statusColor)
        {
            switch (point.interactionAvailability)
            {
                case "available_in_transit":
                    statusColor = new Color(0.4f, 0.95f, 1f);
                    return isEs ? "En tránsito" : "In transit";
                case "busy":
                    statusColor = point.IsStorefrontAttendant() ? new Color(0.35f, 0.95f, 0.45f) : new Color(1f, 0.85f, 0.3f);
                    return point.IsStorefrontAttendant()
                        ? (isEs ? "En servicio" : "On duty")
                        : (isEs ? "Ocupado" : "Busy");
                case "off_duty":
                    if (point.IsCommunityPlayerProxy())
                    {
                        statusColor = new Color(0.35f, 0.95f, 0.45f);
                        return isEs ? "Disponible" : "Available";
                    }
                    statusColor = new Color(0.75f, 0.8f, 0.85f);
                    return isEs ? "Fuera de turno" : "Off duty";
                case "unavailable":
                    statusColor = new Color(0.7f, 0.7f, 0.72f);
                    return isEs ? "Cerrado" : "Closed";
                case "available_contextual":
                    statusColor = point.IsStorefrontAttendant() ? new Color(0.35f, 0.95f, 0.45f) : new Color(1f, 0.85f, 0.35f);
                    return point.IsStorefrontAttendant()
                        ? (isEs ? "En servicio" : "On duty")
                        : (isEs ? "Actividad" : "Break");
                case "available_normal":
                default:
                    statusColor = new Color(0.35f, 0.95f, 0.45f);
                    return isEs ? "Disponible" : "Available";
            }
        }

        private void DrawActiveDialogue(InteractionPoint point)
        {
            // Enter key submission detection
            Event e = Event.current;
            if (e.isKey && e.keyCode == KeyCode.Return && e.type == EventType.KeyDown)
            {
                if (!string.IsNullOrEmpty(currentInputText.Trim()) && !isRequestPending)
                {
                    SendUserMessage();
                    e.Use();
                }
            }

            if (ShouldUseFloatingBubbleDialogue(point))
            {
                DrawFloatingBubbleDialogue(point);
            }
            else
            {
                DrawSidePanelDialogue(point);
            }
        }

        /// <summary>
        /// Opción 2 (Activa): Burbuja flotante estilo cómic sobre la cabeza del NPC +
        /// barra inferior compacta para preguntar, dejando ~75% de la escena despejada.
        /// Tema día/noche sincronizado con World Core (crema/marfil de día con sol,
        /// oscuro coherente de noche o bajo tierra).
        /// </summary>
        private void DrawFloatingBubbleDialogue(InteractionPoint point)
        {
            bool isEs = currentLanguage == "es";
            string charKey = point.characterId ?? "";
            List<DialogueMessage> history = dialogueHistories.ContainsKey(charKey) ? dialogueHistories[charKey] : null;
            int msgCount = history != null ? history.Count : 0;

            string displayName = !string.IsNullOrEmpty(point.characterName) ? point.characterName : point.title;

            // Compute compact bottom dock dimensions first so the floating bubble never overlaps it
            string[] prompts = isEs ? point.suggestedPromptsEs : point.suggestedPromptsEn;
            bool hasPrompts = prompts != null && prompts.Length > 0;
            bool isElSenor = string.Equals(point.characterId, ElSenorRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase);
            bool showSenorPay = isElSenor && IsElSenorPayAvailable(point);
            bool showSenorPaid = isElSenor && !showSenorPay && HasElSenorBeenPaid(point);
            bool showYuriBuy = IsElYuriBuyAvailable(point);
            bool showCecyPay = IsCecyMexicoMagico(point);
            bool hasError = !isRequestPending && !string.IsNullOrEmpty(requestErrorMessage);

            float dockWidth = Mathf.Min(Screen.width - 36f, 760f);
            float promptExtra = hasPrompts ? (prompts.Length > 2 ? 62f : 34f) : 0f;
            float payExtra = (showSenorPay || showYuriBuy || showCecyPay) ? 38f : (showSenorPaid ? 24f : 0f);
            float errExtra = hasError ? 30f : 0f;
            float dockHeight = 90f + promptExtra + payExtra + errExtra;
            float dockX = (Screen.width - dockWidth) * 0.5f;
            float dockY = Screen.height - dockHeight - 18f;

            // --- A. Floating Comic Speech Bubble anchored above the NPC's head ---
            DialogueMessage lastNpcMsg = null;
            DialogueMessage lastUserMsg = null;
            if (history != null)
            {
                for (int i = history.Count - 1; i >= 0; i--)
                {
                    if (lastNpcMsg == null && !history[i].isUser) lastNpcMsg = history[i];
                    if (lastUserMsg == null && history[i].isUser) lastUserMsg = history[i];
                    if (lastNpcMsg != null && lastUserMsg != null) break;
                }
            }

            bool useNightTheme = ShouldUseNightComicBubbleTheme();
            int variant = GetComicBubbleArchetypeVariant(point);
            GetComicBubblePalette(
                variant,
                useNightTheme,
                out Color fillColor,
                out Color borderColor,
                out Color shadowColor,
                out Color speakerColor,
                out Color bodyColor,
                out Color pendingBodyColor,
                out Color youColor,
                out int cornerRadius,
                out float borderThickness);

            const int shadowPad = 6;
            const float padX = 24f;
            const float padY = 14f;

            // Trigger gentle pop-in when character, pending state, or latest NPC message changes
            string animKey = $"{charKey}|{(isRequestPending ? "pending" : "idle")}|{(lastNpcMsg != null ? lastNpcMsg.text.GetHashCode() : 0)}";
            if (animKey != lastComicBubbleAnimKey)
            {
                lastComicBubbleAnimKey = animKey;
                comicBubblePopStartTime = Time.unscaledTime;
            }
            float popT = Mathf.Clamp01((Time.unscaledTime - comicBubblePopStartTime) / 0.18f);
            float easeOut = 1f - Mathf.Pow(1f - popT, 3f);
            float popOffsetY = (1f - easeOut) * 8f;
            float floatOffsetY = (variant == 3) ? 0f : Mathf.Sin(Time.unscaledTime * 2.1f) * 2.0f;

            Vector3 anchorWorld = point.transform.position + Vector3.up * 2.15f;
            var bob = point.GetComponentInChildren<MyVirtualCommunity.Character.BobbleheadCharacter>(true)
                ?? (point.transform.parent != null ? point.transform.parent.GetComponentInChildren<MyVirtualCommunity.Character.BobbleheadCharacter>(true) : null);
            if (bob != null && bob.HeadHinge != null)
            {
                anchorWorld = bob.HeadHinge.position + Vector3.up * 0.62f;
            }

            float tailClearance = isRequestPending ? 40f : 26f;
            float bubbleWidth = Mathf.Clamp(Screen.width * 0.34f, 340f, 480f);
            float bubbleCenterX = Screen.width * 0.5f;
            float bubbleBottomY = dockY - tailClearance - 10f;

            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(anchorWorld);
                if (sp.z > 0.1f)
                {
                    bubbleCenterX = sp.x;
                    float guiAnchorY = Screen.height - sp.y;
                    bubbleBottomY = Mathf.Clamp(guiAnchorY - tailClearance, 160f, dockY - tailClearance - 6f);
                }
            }

            NpcBubbleStyle effectiveStyle = isRequestPending ? NpcBubbleStyle.Thought : point.dialogueBubbleStyle;
            bool useThoughtStyle = effectiveStyle == NpcBubbleStyle.Thought;
            bool useShoutStyle = effectiveStyle == NpcBubbleStyle.Shout;

            string speakerLabel = useThoughtStyle
                ? (isRequestPending
                    ? (isEs ? $"{displayName} piensa..." : $"{displayName} is thinking...")
                    : (isEs ? $"{displayName} piensa..." : $"{displayName} thinks..."))
                : displayName;

            string bubbleBody;
            if (isRequestPending)
            {
                int dotCount = 1 + (Mathf.FloorToInt(Time.unscaledTime * 2.5f) % 3);
                bubbleBody = dotCount == 1 ? "•" : (dotCount == 2 ? "•  •" : "•  •  •");
            }
            else
            {
                bubbleBody = lastNpcMsg != null ? lastNpcMsg.text : "...";
            }

            GUIStyle speakerStyle = GetComicSpeakerStyle(speakerColor);
            GUIStyle youStyle = GetComicYouLineStyle(youColor);
            GUIStyle bodyStyle = GetComicBodyStyle(isRequestPending ? pendingBodyColor : bodyColor, useThoughtStyle);

            float effPadX = useShoutStyle ? 62f : padX;
            float effPadY = useShoutStyle ? 34f : padY;
            float innerW = bubbleWidth - (shadowPad * 2f) - (effPadX * 2f);
            float speakerH = Mathf.Max(18f, speakerStyle.CalcHeight(new GUIContent(speakerLabel), innerW));
            float youH = (!isRequestPending && lastUserMsg != null && !string.IsNullOrEmpty(lastUserMsg.text))
                ? Mathf.Min(34f, youStyle.CalcHeight(new GUIContent($"{(isEs ? "Tú" : "You")}: {lastUserMsg.text}"), innerW) + 3f)
                : 0f;

            float bodyTextH = bodyStyle.CalcHeight(new GUIContent(bubbleBody), innerW);
            bool needsScroll = !isRequestPending && bodyTextH > 165f;
            float visibleBodyH = needsScroll ? 165f : Mathf.Max(22f, bodyTextH + 2f);
            float bubbleInnerH = speakerH + (youH > 0f ? youH + 2f : 0f) + 4f + visibleBodyH;
            float bubbleHeight = bubbleInnerH + (shadowPad * 2f) + (effPadY * 2f);

            float bubbleMaxRight = isDialogueHistoryDrawerOpen ? (Screen.width - 392f) : (Screen.width - 18f);
            float bubbleX = Mathf.Clamp(bubbleCenterX - bubbleWidth * 0.5f, 18f, Mathf.Max(18f, bubbleMaxRight - bubbleWidth));
            float bubbleY = Mathf.Clamp(bubbleBottomY - bubbleHeight, 56f, Mathf.Max(56f, dockY - bubbleHeight - tailClearance)) + popOffsetY + floatOffsetY;
            bubbleY = Mathf.Clamp(bubbleY, 50f, Mathf.Max(50f, dockY - bubbleHeight - 16f));

            Rect bubbleRect = new Rect(bubbleX, bubbleY, bubbleWidth, bubbleHeight);
            if (useShoutStyle)
            {
                Texture2D burstTex = NpcComicBubbleRenderer.GetShoutBurstTexture(useNightTheme);
                GUI.DrawTexture(bubbleRect, burstTex, ScaleMode.StretchToFill, true);
            }
            else
            {
                GUIStyle comicStyle = GetComicBubbleStyle(variant, useNightTheme, cornerRadius, borderThickness, shadowPad, fillColor, borderColor, shadowColor);
                GUI.Box(bubbleRect, GUIContent.none, comicStyle);

                // Tail (speaking) or 3 descending comic thought circles (thinking / mute inner thought)
                float anchorTailCenterX = Mathf.Clamp(bubbleCenterX, bubbleX + cornerRadius + shadowPad + 20f, bubbleX + bubbleWidth - cornerRadius - shadowPad - 20f);
                float borderBottomY = bubbleY + bubbleHeight - shadowPad;
                if (useThoughtStyle)
                {
                    int[] dotSizes = { 14, 10, 6 };
                    float dotY = borderBottomY + 4f;
                    float tNow = Time.unscaledTime;
                    for (int d = 0; d < dotSizes.Length; d++)
                    {
                        int sz = dotSizes[d];
                        float pad = 4f;
                        float wave = Mathf.Sin(tNow * 3.8f - d * 0.9f) * 1.4f;
                        float texSize = sz + pad * 2f;
                        Texture2D dotTex = GetComicBubbleDotTexture(variant, useNightTheme, d, sz, Mathf.Max(1.6f, borderThickness * 0.72f), fillColor, borderColor, shadowColor);
                        float dx = anchorTailCenterX - texSize * 0.5f + d * 2f;
                        GUI.DrawTexture(new Rect(dx, dotY + wave, texSize, texSize), dotTex, ScaleMode.ScaleToFit, true);
                        dotY += sz + 4f;
                    }
                }
                else
                {
                    const float tailW = 36f;
                    const float tailH = 24f;
                    Texture2D tailTex = GetComicBubbleTailTexture(variant, useNightTheme, borderThickness, fillColor, borderColor, shadowColor);
                    float tailX = anchorTailCenterX - tailW * 0.5f;
                    float tailY = borderBottomY - Mathf.CeilToInt(borderThickness) - 1.5f;
                    GUI.DrawTexture(new Rect(tailX, tailY, tailW, tailH), tailTex, ScaleMode.StretchToFill, true);
                }
            }

            GUILayout.BeginArea(new Rect(bubbleX + shadowPad + effPadX, bubbleY + shadowPad + effPadY, innerW, bubbleInnerH + 4f));
            GUILayout.Label($"<b>{speakerLabel}</b>", speakerStyle);

            if (youH > 0f && lastUserMsg != null)
            {
                string youPrefix = isEs ? "Tú" : "You";
                GUILayout.Label($"{youPrefix}: {lastUserMsg.text}", youStyle, GUILayout.MaxHeight(youH));
            }

            GUILayout.Space(4);
            if (needsScroll)
            {
                speechBubbleScrollPosition = GUILayout.BeginScrollView(speechBubbleScrollPosition, GUILayout.Height(visibleBodyH));
                GUILayout.Label(bubbleBody, bodyStyle);
                GUILayout.EndScrollView();
            }
            else
            {
                GUILayout.Label(bubbleBody, bodyStyle);
            }
            GUILayout.EndArea();

            // --- B. Optional Collapsible Right-Hand History Drawer ---
            if (isDialogueHistoryDrawerOpen)
            {
                float hw = 360f;
                float hh = Mathf.Min(Screen.height - 96f, 520f);
                float hx = Screen.width - hw - 16f;
                float hy = 58f;
                Rect histRect = new Rect(hx, hy, hw, hh);
                GUI.Box(histRect, GUIContent.none, GetOpaqueCardStyle());

                GUILayout.BeginArea(new Rect(hx + 12f, hy + 10f, hw - 24f, hh - 20f));
                GUILayout.BeginHorizontal();
                GUILayout.Label(isEs ? $"<b>Historial ({msgCount})</b>" : $"<b>History ({msgCount})</b>", GetSpeechBubbleHeaderStyle());
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("✕", GUILayout.Width(26), GUILayout.Height(22)))
                {
                    isDialogueHistoryDrawerOpen = false;
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(6);

                dialogueScrollPosition = GUILayout.BeginScrollView(dialogueScrollPosition, GUILayout.Height(hh - 54f));
                if (history != null)
                {
                    foreach (var msg in history)
                    {
                        DrawMessageBubble(msg, compactWidth: hw - 48f);
                    }
                }
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }

            // --- C. Compact Bottom Interactive Dock ---
            Rect dockRect = new Rect(dockX, dockY, dockWidth, dockHeight);
            GUI.Box(dockRect, GUIContent.none, GetOpaqueCardStyle());

            GUILayout.BeginArea(new Rect(dockX + 14f, dockY + 8f, dockWidth - 28f, dockHeight - 16f));

            // Compact header bar: Name · Subtitle | History | ES/EN | Close
            GUILayout.BeginHorizontal();
            GUILayout.Label($"<b>{displayName}</b>", GetSpeechBubbleHeaderStyle());
            if (!string.IsNullOrEmpty(point.subtitle))
            {
                GUILayout.Space(8);
                GUILayout.Label($"· {point.subtitle}", GetMutedStyle());
            }
            GUILayout.FlexibleSpace();

            Color origColor = GUI.color;
            GUI.color = isDialogueHistoryDrawerOpen ? new Color(0.25f, 0.95f, 0.85f) : Color.white;
            string histBtn = isEs ? $"Historial ({msgCount})" : $"History ({msgCount})";
            if (GUILayout.Button(histBtn, GUILayout.Width(104), GUILayout.Height(22)))
            {
                isDialogueHistoryDrawerOpen = !isDialogueHistoryDrawerOpen;
            }
            GUI.color = isEs ? new Color(0.25f, 0.95f, 0.85f) : new Color(0.65f, 0.72f, 0.82f);
            if (GUILayout.Button("ES", GUILayout.Width(30), GUILayout.Height(22))) CurrentLanguage = "es";
            GUI.color = !isEs ? new Color(0.25f, 0.95f, 0.85f) : new Color(0.65f, 0.72f, 0.82f);
            if (GUILayout.Button("EN", GUILayout.Width(30), GUILayout.Height(22))) CurrentLanguage = "en";
            GUI.color = origColor;
            GUILayout.Space(6);
            if (GUILayout.Button(isEs ? "Cerrar [Esc]" : "Close [Esc]", GUILayout.Width(96), GUILayout.Height(22)))
            {
                CloseInteractionModal();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);

            // Quick prompt chips (compact)
            if (hasPrompts)
            {
                DrawSuggestedPromptChips(point, overrideWidth: dockWidth - 32f, showLabel: false);
                GUILayout.Space(4);
            }

            // El Yuri 30-peso cotton candy purchase button
            if (showYuriBuy)
            {
                GUI.color = new Color(1f, 0.72f, 0.88f);
                if (GUILayout.Button(isEs ? "[Comprar] Algodón de azúcar ($30 MXN)" : "[Buy] Cotton candy ($30 MXN)", GUILayout.Height(26)))
                {
                    DoElYuriPurchase(point);
                }
                GUI.color = Color.white;
                GUILayout.Space(4);
            }

            // Cecy (México Mágico) quick simulated payment buttons (future wallet hook)
            if (IsCecyMexicoMagico(point))
            {
                DrawCecyPaymentButtons(point, isEs, 26f);
                GUILayout.Space(4);
            }

            // El Señor payment action
            if (showSenorPay)
            {
                GUI.color = new Color(1f, 0.85f, 0.3f);
                if (GUILayout.Button(isEs ? "[Pagar] Pagar un cruce" : "[Pay] Pay for one crossing", GUILayout.Height(26)))
                {
                    DoElSenorPayment(point);
                }
                GUI.color = Color.white;
                GUILayout.Space(4);
            }
            else if (showSenorPaid)
            {
                GUIStyle paidStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.4f, 1f, 0.5f) }
                };
                GUILayout.Label(isEs ? "[OK] Cruce pagado — El Señor abrirá la puerta." : "[OK] Crossing paid — El Señor will open the door.", paidStyle);
                GUILayout.Space(2);
            }

            // Error banner (only when needed)
            if (hasError)
            {
                GUILayout.BeginHorizontal();
                GUIStyle errorStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 11,
                    alignment = TextAnchor.MiddleLeft,
                    normal = { textColor = new Color(1f, 0.45f, 0.45f) }
                };
                GUILayout.Box($"[!] {requestErrorMessage}", errorStyle, GUILayout.Height(22));
                if (GUILayout.Button(isEs ? "Reintentar" : "Retry", GUILayout.Width(86), GUILayout.Height(22)))
                {
                    RetryLastMessage();
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(4);
            }

            // Single-line composer
            GUILayout.BeginHorizontal();
            GUI.SetNextControlName("ChatInputField");
            GUI.enabled = !isRequestPending;
            currentInputText = GUILayout.TextField(currentInputText, GUILayout.Height(30));
            string sendBtnLabel = isRequestPending
                ? (isEs ? "Enviando..." : "Sending...")
                : (isEs ? "Enviar [Enter]" : "Send [Enter]");
            if (GUILayout.Button(sendBtnLabel, GUILayout.Width(124), GUILayout.Height(30)))
            {
                SendUserMessage();
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }

        /// <summary>
        /// Opción 1 (Kioskos + Reserva para todos si se activa RightSidePanelAll):
        /// Panel lateral derecho limpio estilo chat (NPC a la izquierda, jugador a la derecha),
        /// dejando al personaje visible en los dos tercios izquierdos de la pantalla.
        /// </summary>
        private void DrawSidePanelDialogue(InteractionPoint point)
        {
            bool isEs = currentLanguage == "es";
            bool isWideTab =
                (point.category == InteractionCategory.CitizenService && citizenReportStep != CitizenReportWorkflowStep.Consultation) ||
                (point.category == InteractionCategory.BorderConcierge && borderConciergeViewMode == BorderConciergeViewMode.OfficialWaitTimes);

            float width = isWideTab
                ? Mathf.Min(Screen.width - 28f, (point.category == InteractionCategory.CitizenService) ? 840f : 740f)
                : Mathf.Clamp(Screen.width * 0.38f, 410f, 520f);
            float height = isWideTab
                ? Mathf.Min(Screen.height - 28f, 700f)
                : Mathf.Min(Screen.height - 76f, 640f);
            float x = isWideTab ? (Screen.width - width) * 0.5f : (Screen.width - width - 16f);
            float y = isWideTab ? (Screen.height - height) * 0.5f : 56f;

            Rect modalRect = new Rect(x, y, width, height);
            GUI.Box(modalRect, GUIContent.none, GetOpaqueCardStyle());

            currentModalInnerHeight = height - 24f;
            GUILayout.BeginArea(new Rect(x + 14, y + 12, width - 28, currentModalInnerHeight));

            // 1. Clean Header (Name + Status Dot + ES/EN + Close)
            GUILayout.BeginHorizontal();
            string displayName = !string.IsNullOrEmpty(point.characterName) ? point.characterName : point.title;
            GUILayout.Label(displayName, GetModalTitleStyle());
            GUILayout.FlexibleSpace();

            Color origColor = GUI.color;
            GUI.color = isEs ? new Color(0.25f, 0.95f, 0.85f) : new Color(0.65f, 0.72f, 0.82f);
            if (GUILayout.Button("ES", GUILayout.Width(30), GUILayout.Height(24))) CurrentLanguage = "es";
            GUI.color = !isEs ? new Color(0.25f, 0.95f, 0.85f) : new Color(0.65f, 0.72f, 0.82f);
            if (GUILayout.Button("EN", GUILayout.Width(30), GUILayout.Height(24))) CurrentLanguage = "en";
            GUI.color = origColor;
            GUILayout.Space(8);
            if (GUILayout.Button(isEs ? "Cerrar [Esc]" : "Close [Esc]", GUILayout.Width(98), GUILayout.Height(24)))
            {
                CloseInteractionModal();
            }
            GUILayout.EndHorizontal();

            // Compact subtitle + status indicator
            string statusText = GetCompactDialogueStatusText(point, isEs, out Color statusColor);
            GUILayout.BeginHorizontal();
            GUILayout.Label(point.subtitle, GetModalSubtitleStyle());
            GUILayout.FlexibleSpace();
            GUIStyle dotStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                normal = { textColor = statusColor }
            };
            GUILayout.Label($"● {statusText}", dotStyle);
            GUILayout.EndHorizontal();
            GUILayout.Space(4);

            // 2. Citizen Service Mode Selector
            if (point.category == InteractionCategory.CitizenService)
            {
                GUILayout.BeginHorizontal();
                bool isConsultation = (citizenReportStep == CitizenReportWorkflowStep.Consultation);
                GUI.color = isConsultation ? new Color(0.4f, 0.95f, 0.85f) : Color.white;
                if (GUILayout.Button(isEs ? "[Q&A] Orientación y Consultas" : "[Q&A] Inquiries & Guidance", GUILayout.Height(26)))
                {
                    citizenReportStep = CitizenReportWorkflowStep.Consultation;
                }
                GUI.color = !isConsultation ? new Color(0.4f, 0.95f, 0.85f) : Color.white;
                if (GUILayout.Button(isEs ? "[Reporte] Registrar Reporte" : "[Report] Register Report", GUILayout.Height(26)))
                {
                    if (citizenReportStep == CitizenReportWorkflowStep.Consultation)
                    {
                        citizenReportStep = CitizenReportWorkflowStep.FormInput;
                    }
                }
                GUI.color = Color.white;
                GUILayout.EndHorizontal();
                GUILayout.Space(6);

                if (citizenReportStep != CitizenReportWorkflowStep.Consultation)
                {
                    DrawCitizenReportWorkflowSection(isEs);
                    GUILayout.EndArea();
                    return;
                }
            }

            // 3. Border Concierge Mode Selector & Summary Bar
            if (point.category == InteractionCategory.BorderConcierge)
            {
                GUILayout.BeginHorizontal();
                bool isChat = (borderConciergeViewMode == BorderConciergeViewMode.Conversation);
                GUI.color = isChat ? new Color(0.25f, 0.95f, 0.85f) : Color.white;
                if (GUILayout.Button(isEs ? "[Chat] Diálogo" : "[Chat] Dialogue", GUILayout.Height(26)))
                {
                    borderConciergeViewMode = BorderConciergeViewMode.Conversation;
                }
                GUI.color = !isChat ? new Color(0.25f, 0.95f, 0.85f) : Color.white;
                if (GUILayout.Button(isEs ? "[CBP] Tiempos de Espera" : "[CBP] Wait Times", GUILayout.Height(26)))
                {
                    borderConciergeViewMode = BorderConciergeViewMode.OfficialWaitTimes;
                }
                GUI.color = Color.white;
                GUILayout.EndHorizontal();
                GUILayout.Space(4);

                if (borderConciergeViewMode == BorderConciergeViewMode.OfficialWaitTimes)
                {
                    DrawOfficialBorderIntelligenceSection();
                    GUILayout.EndArea();
                    return;
                }
                else
                {
                    DrawCompactBorderSummaryBar(isEs);
                    GUILayout.Space(4);
                }
            }

            // 4. Differentiated Chat Thread (User Right, NPC Left)
            float reservedBottom = 158f;
            float chatBoxHeight = Mathf.Max(180f, currentModalInnerHeight - reservedBottom - ((point.category == InteractionCategory.BorderConcierge || point.category == InteractionCategory.CitizenService) ? 88f : 32f));
            GUILayout.BeginVertical(GetChatFrameStyle());
            dialogueScrollPosition = GUILayout.BeginScrollView(dialogueScrollPosition, GUILayout.Height(chatBoxHeight));

            string charKey = point.characterId;
            if (dialogueHistories.ContainsKey(charKey))
            {
                foreach (var msg in dialogueHistories[charKey])
                {
                    DrawMessageBubble(msg, compactWidth: width - 54f);
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.Space(6);

            // 5. Quick Prompt Chips
            DrawSuggestedPromptChips(point, overrideWidth: width - 32f, showLabel: false);

            // 5.5 El Yuri 30-peso cotton candy purchase when RightSidePanelAll mode is active
            if (IsElYuriBuyAvailable(point))
            {
                GUILayout.Space(6);
                GUI.color = new Color(1f, 0.72f, 0.88f);
                if (GUILayout.Button(isEs ? "[Comprar] Algodón de azúcar ($30 MXN)" : "[Buy] Cotton candy ($30 MXN)", GUILayout.Height(28)))
                {
                    DoElYuriPurchase(point);
                }
                GUI.color = Color.white;
            }

            // 5.5b Cecy (México Mágico) quick simulated payment buttons when RightSidePanelAll mode is active
            if (IsCecyMexicoMagico(point))
            {
                GUILayout.Space(6);
                DrawCecyPaymentButtons(point, isEs, 28f);
            }

            // 5.6 El Señor payment support when RightSidePanelAll mode is active
            if (string.Equals(point.characterId, ElSenorRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                if (IsElSenorPayAvailable(point))
                {
                    GUILayout.Space(6);
                    GUI.color = new Color(1f, 0.85f, 0.3f);
                    if (GUILayout.Button(isEs ? "[Pagar] Pagar un cruce" : "[Pay] Pay for one crossing", GUILayout.Height(28)))
                    {
                        DoElSenorPayment(point);
                    }
                    GUI.color = Color.white;
                }
                else if (HasElSenorBeenPaid(point))
                {
                    GUILayout.Space(4);
                    GUIStyle paidStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 11,
                        fontStyle = FontStyle.Bold,
                        normal = { textColor = new Color(0.4f, 1f, 0.5f) }
                    };
                    GUILayout.Label(isEs ? "[OK] Cruce pagado — El Señor abrirá la puerta." : "[OK] Crossing paid — El Señor will open the door.", paidStyle);
                }
            }

            GUILayout.Space(6);

            // 6. Loading / Error banner
            if (isRequestPending)
            {
                GUIStyle loadingStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Italic,
                    normal = { textColor = new Color(1f, 0.85f, 0.35f) }
                };
                GUILayout.Label(isEs ? $"{displayName} está respondiendo..." : $"{displayName} is replying...", loadingStyle);
            }
            else if (!string.IsNullOrEmpty(requestErrorMessage))
            {
                GUILayout.BeginHorizontal();
                GUIStyle errorStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 11,
                    alignment = TextAnchor.MiddleLeft,
                    normal = { textColor = new Color(1f, 0.45f, 0.45f) }
                };
                GUILayout.Box($"[!] {requestErrorMessage}", errorStyle, GUILayout.Height(24));
                if (GUILayout.Button(isEs ? "Reintentar" : "Retry", GUILayout.Width(86), GUILayout.Height(24)))
                {
                    RetryLastMessage();
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(4);
            }

            // 7. Composer
            GUILayout.BeginHorizontal();
            GUI.SetNextControlName("ChatInputField");
            GUI.enabled = !isRequestPending;
            currentInputText = GUILayout.TextField(currentInputText, GUILayout.Height(30));

            string sendBtnLabel = isRequestPending
                ? (isEs ? "Enviando..." : "Sending...")
                : (isEs ? "Enviar [Enter]" : "Send [Enter]");

            if (GUILayout.Button(sendBtnLabel, GUILayout.Width(120), GUILayout.Height(30)))
            {
                SendUserMessage();
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }

        private void DrawCompactBorderSummaryBar(bool isEs)
        {
            GUILayout.BeginHorizontal(GetTableCardStyle(), GUILayout.Height(28));

            if (isBorderWaitTimesLoading)
            {
                GUILayout.Label(isEs ? "[CBP] Actualizando observaciones oficiales en vivo..." : "[CBP] Updating live official observations...", GetMutedStyle());
            }
            else if (liveBorderWaitTimes?.comparison?.observations != null)
            {
                var obs = liveBorderWaitTimes.comparison.observations;
                var pdn = obs.pasoDelNorte;
                var bota = obs.bridgeOfTheAmericas;

                string pdnDelay = pdn != null ? pdn.FormatDelay(currentLanguage) : "N/A";
                string pdnStatus = pdn != null ? pdn.portStatus : "N/A";
                string botaDelay = bota != null ? bota.FormatDelay(currentLanguage) : "N/A";
                string botaStatus = bota != null ? bota.portStatus : "N/A";

                string pdnFresh = (pdn != null && pdn.freshness == "fresh")
                    ? (isEs ? "[Vigente]" : "[Fresh]")
                    : (isEs ? "[Desactualizado]" : "[Stale]");

                string summaryText = isEs
                    ? $"[CBP] Paso del Norte: <color=#55FF66>{pdnDelay}</color> ({pdnStatus}) • BOTA: <color=#FFDD55>{botaDelay}</color> ({botaStatus}) • {pdnFresh}"
                    : $"[CBP] Paso del Norte: <color=#55FF66>{pdnDelay}</color> ({pdnStatus}) • BOTA: <color=#FFDD55>{botaDelay}</color> ({botaStatus}) • {pdnFresh}";

                GUIStyle sumStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    richText = true,
                    normal = { textColor = new Color(0.9f, 0.95f, 1f) }
                };
                GUILayout.Label(summaryText, sumStyle);
            }
            else
            {
                GUILayout.Label(isEs ? "[CBP] Tiempos oficiales de espera peatonal disponibles." : "[CBP] Official pedestrian wait times available.", GetMutedStyle());
            }

            GUILayout.FlexibleSpace();

            if (GUILayout.Button(isEs ? "[Ver Tabla Completa ->]" : "[View Full Table ->]", GUILayout.Width(165), GUILayout.Height(20)))
            {
                borderConciergeViewMode = BorderConciergeViewMode.OfficialWaitTimes;
            }

            GUILayout.EndHorizontal();
        }

        private void DrawOfficialBorderIntelligenceSection()
        {
            bool isEs = currentLanguage == "es";

            GUIStyle boxStyle = GetTableCardStyle();

            GUILayout.BeginVertical(boxStyle);

            GUILayout.BeginHorizontal();
            GUIStyle headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.2f, 0.85f, 1f) }
            };
            GUILayout.Label(isEs ? "[CBP] Tiempos Oficiales de Espera Peatonal (CBP / Fila General)" : "[CBP] Official CBP Pedestrian Wait Times (General Lane)", headerStyle);

            GUILayout.FlexibleSpace();

            if (GUILayout.Button(isEs ? "[->] Actualizar" : "[->] Refresh", GUILayout.Width(105), GUILayout.Height(22)))
            {
                FetchLiveBorderWaitTimes(true);
            }
            GUILayout.EndHorizontal();

            if (isBorderWaitTimesLoading)
            {
                GUILayout.Label(isEs ? "Cargando observaciones oficiales de CBP..." : "Fetching official CBP observations...", GetMutedStyle());
            }
            else if (!string.IsNullOrEmpty(borderWaitTimesError))
            {
                GUILayout.Label($"[!] {borderWaitTimesError}", GetMutedStyle());
            }
            else if (liveBorderWaitTimes?.comparison?.observations != null)
            {
                var obs = liveBorderWaitTimes.comparison.observations;
                var pdn = obs.pasoDelNorte;
                var bota = obs.bridgeOfTheAmericas;

                GUILayout.Space(4);
                GUILayout.BeginHorizontal();

                // PDN Column
                if (pdn != null)
                {
                    string delay = pdn.FormatDelay(currentLanguage);
                    string fresh = (pdn.freshness == "fresh")
                        ? (isEs ? "[Vigente] (<60m)" : "[Fresh] (<60m)")
                        : (isEs ? "[Desactualizado]" : "[Stale]");

                    string obsTime = !string.IsNullOrEmpty(pdn.sourceObservationTime) ? pdn.sourceObservationTime : "N/A";
                    string laneCat = isEs ? "Carril Peatonal Estándar / General" : "Standard / General Pedestrian Lane";

                    GUILayout.BeginVertical(GetTableCardStyle(), GUILayout.Width(330));
                    GUILayout.Label("<b>Paso del Norte (Santa Fe)</b>", GetSubheadingStyle());
                    GUILayout.Label(isEs ? $"Demora: <color=#55FF66>{delay}</color> ({pdn.portStatus}) • {fresh}" : $"Wait: <color=#55FF66>{delay}</color> ({pdn.portStatus}) • {fresh}", GetObservationStyle());
                    GUILayout.Label(isEs ? $"Obs. CBP: {obsTime} • Carriles: {pdn.lanesOpen}/{pdn.maximumLanes}" : $"CBP Obs: {obsTime} • Lanes: {pdn.lanesOpen}/{pdn.maximumLanes}", GetMutedStyle());
                    GUILayout.Label($"[*] {laneCat}", GetMutedStyle());
                    GUILayout.EndVertical();
                }

                GUILayout.Space(8);

                // BOTA Column
                if (bota != null)
                {
                    string delay = bota.FormatDelay(currentLanguage);
                    string fresh = (bota.freshness == "fresh")
                        ? (isEs ? "[Vigente] (<60m)" : "[Fresh] (<60m)")
                        : (isEs ? "[Desactualizado]" : "[Stale]");

                    string obsTime = !string.IsNullOrEmpty(bota.sourceObservationTime) ? bota.sourceObservationTime : "N/A";
                    string laneCat = isEs ? "Carril Peatonal Estándar / General" : "Standard / General Pedestrian Lane";

                    GUILayout.BeginVertical(GetTableCardStyle(), GUILayout.Width(330));
                    GUILayout.Label(isEs ? "<b>Puente de las Américas (BOTA)</b>" : "<b>Bridge of the Americas (BOTA)</b>", GetSubheadingStyle());
                    GUILayout.Label(isEs ? $"Demora: <color=#FFDD55>{delay}</color> ({bota.portStatus}) • {fresh}" : $"Wait: <color=#FFDD55>{delay}</color> ({bota.portStatus}) • {fresh}", GetObservationStyle());
                    GUILayout.Label(isEs ? $"Obs. CBP: {obsTime} • Carriles: {bota.lanesOpen}/{bota.maximumLanes}" : $"CBP Obs: {obsTime} • Lanes: {bota.lanesOpen}/{bota.maximumLanes}", GetMutedStyle());
                    GUILayout.Label($"[*] {laneCat}", GetMutedStyle());
                    GUILayout.EndVertical();
                }

                GUILayout.EndHorizontal();

                // Authoritative Comparison Statement if eligible
                if (liveBorderWaitTimes.comparison.comparison != null && liveBorderWaitTimes.comparison.comparison.canCompare)
                {
                    string compStatement = liveBorderWaitTimes.comparison.comparison.statement?.Get(currentLanguage);
                    if (!string.IsNullOrEmpty(compStatement))
                    {
                        GUILayout.Space(4);
                        GUILayout.Label($"[Comparativa] {compStatement}", GetComparisonStatementStyle());
                    }
                }

                // Official Reference Video Cameras Link & Disclaimer
                GUILayout.Space(2);
                string camNotice = isEs
                    ? "[Cámaras] Referencia visual en vivo: puentesfronterizos.gob.mx (Referencia visual únicamente; no calcula estimaciones de espera)"
                    : "[Cameras] Official live video reference: puentesfronterizos.gob.mx (Visual reference only; does not calculate wait estimates)";
                GUILayout.Label(camNotice, GetMutedStyle());

                // Player Crossing Intent Selection (Session-Local Decision)
                DrawPlayerCrossingIntentSection(isEs);
            }
            else
            {
                GUILayout.Label(isEs ? "Presione 'Actualizar' para consultar CBP." : "Click 'Refresh' to fetch official CBP wait times.", GetMutedStyle());
            }

            GUILayout.EndVertical();

            // Return to Chat button
            GUILayout.Space(8);
            if (GUILayout.Button(isEs ? "[<-] Volver al Diálogo con Elena" : "[<-] Return to Dialogue with Elena", GUILayout.Height(30)))
            {
                borderConciergeViewMode = BorderConciergeViewMode.Conversation;
            }
        }

        private void DrawPlayerCrossingIntentSection(bool isEs)
        {
            GUILayout.Space(4);
            GUIStyle boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(6, 6, 4, 4)
            };
            GUILayout.BeginVertical(boxStyle);

            GUILayout.BeginHorizontal();
            GUIStyle intentHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.85f, 0.3f) }
            };
            GUILayout.Label(isEs ? "[Decisión] Intención de Cruce del Jugador (Decisión Local de Sesión):" : "[Intent] Player Crossing Intent (Local Session Decision):", intentHeaderStyle);
            GUILayout.FlexibleSpace();

            if (!string.IsNullOrEmpty(selectedCrossingIntent))
            {
                if (GUILayout.Button(isEs ? "[X] Cambiar" : "[X] Change", GUILayout.Width(85), GUILayout.Height(18)))
                {
                    selectedCrossingIntent = null;
                }
            }
            GUILayout.EndHorizontal();

            if (string.IsNullOrEmpty(selectedCrossingIntent))
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(isEs ? "[->] Optar por Paso del Norte (Centro)" : "[->] Choose Paso del Norte (Downtown)", GUILayout.Height(24)))
                {
                    selectedCrossingIntent = "paso-del-norte";
                }
                GUILayout.Space(6);
                if (GUILayout.Button(isEs ? "[->] Optar por Puente de las Américas (BOTA)" : "[->] Choose Bridge of the Americas (BOTA)", GUILayout.Height(24)))
                {
                    selectedCrossingIntent = "bridge-of-the-americas";
                }
                GUILayout.EndHorizontal();

                string promptNotice = isEs
                    ? "Elija un cruce tras comparar los datos oficiales de CBP. Esta elección es local a la sesión de juego."
                    : "Select a crossing after reviewing official CBP wait data. This selection is session-local.";
                GUILayout.Label(promptNotice, GetMutedStyle());
            }
            else
            {
                string chosenTitle = (selectedCrossingIntent == "paso-del-norte")
                    ? (isEs ? "Paso del Norte / Santa Fe (Centro)" : "Paso del Norte / Santa Fe (Downtown)")
                    : (isEs ? "Puente de las Américas / BOTA (Puente Libre)" : "Bridge of the Americas / BOTA");

                GUIStyle chosenStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.4f, 1f, 0.5f) }
                };
                GUILayout.Label(isEs ? $"[OK] Decisión seleccionada: {chosenTitle}" : $"[OK] Selected Intent: {chosenTitle}", chosenStyle);

                string disclaimer = isEs
                    ? "[i] Decisión local de sesión dentro de la experiencia virtual. No inicia un viaje real, no crea reservaciones ni altera el estado persistente del mundo."
                    : "[i] Session-local intent within this virtual experience. Does not initiate a real-world trip, create reservations, or modify persistent World Core state.";
                GUILayout.Label(disclaimer, GetMutedStyle());
            }

            GUILayout.EndVertical();
        }

        private void DrawMessageBubble(DialogueMessage msg, float compactWidth = 0f)
        {
            float maxBubbleW = compactWidth > 60f ? compactWidth * 0.88f : 0f;
            GUILayout.BeginHorizontal();
            if (msg.isUser) GUILayout.FlexibleSpace();

            if (maxBubbleW > 0f)
            {
                GUILayout.BeginVertical(GetMessageContainerStyle(msg.isUser), GUILayout.MaxWidth(maxBubbleW));
            }
            else
            {
                GUILayout.BeginVertical(GetMessageContainerStyle(msg.isUser));
            }

            // Clean header line (Short Name + Timestamp, no repeated technical provenance noise)
            GUILayout.BeginHorizontal();
            string senderText = msg.isUser
                ? $"<b>{(currentLanguage == "es" ? "Tú" : "You")}</b>"
                : $"<b>{msg.senderName}</b>";
            GUILayout.Label(senderText, GetMessageHeaderStyle(msg.isUser));
            GUILayout.FlexibleSpace();
            GUILayout.Label(msg.timestamp, GetMutedStyle());
            GUILayout.EndHorizontal();

            // Body text
            GUILayout.Label(msg.text, GetMessageBodyStyle(msg.isUser));

            GUILayout.EndVertical();
            if (!msg.isUser) GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
        }

        private void DrawSuggestedPromptChips(InteractionPoint point, float overrideWidth = 0f, bool showLabel = true)
        {
            string[] prompts = (currentLanguage == "es") ? point.suggestedPromptsEs : point.suggestedPromptsEn;
            if (prompts == null || prompts.Length == 0) return;

            bool isEs = currentLanguage == "es";
            GUILayout.BeginVertical();
            if (showLabel)
            {
                GUILayout.Label(isEs ? "[*] Preguntas sugeridas (haz clic para consultar):" : "[*] Quick prompts (click to ask):", GetMutedStyle());
            }

            GUIStyle chipStyle = GetPromptChipStyle();
            float availableWidth = overrideWidth > 100f
                ? overrideWidth
                : ((point.category == InteractionCategory.CitizenService) ? 816f : 676f);
            float halfWidth = (availableWidth - 8f) * 0.5f;

            // Multi-row adaptive flow layout with word wrapping
            for (int i = 0; i < prompts.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                string p1 = prompts[i];
                bool hasP2 = (i + 1 < prompts.Length);
                string p2 = hasP2 ? prompts[i + 1] : null;

                // Calculate heights dynamically for chips in this row
                float h1 = chipStyle.CalcHeight(new GUIContent(p1), hasP2 ? halfWidth : availableWidth);
                float h2 = hasP2 ? chipStyle.CalcHeight(new GUIContent(p2), halfWidth) : 0f;
                float rowHeight = Mathf.Max(26f, Mathf.Max(h1, h2));

                if (hasP2)
                {
                    if (GUILayout.Button(p1, chipStyle, GUILayout.Width(halfWidth), GUILayout.Height(rowHeight)))
                    {
                        currentInputText = p1;
                        if (!isRequestPending)
                        {
                            SendUserMessage();
                        }
                    }
                    GUILayout.Space(8);
                    if (GUILayout.Button(p2, chipStyle, GUILayout.Width(halfWidth), GUILayout.Height(rowHeight)))
                    {
                        currentInputText = p2;
                        if (!isRequestPending)
                        {
                            SendUserMessage();
                        }
                    }
                }
                else
                {
                    float singleW = Mathf.Min(halfWidth, chipStyle.CalcSize(new GUIContent(p1)).x + 24f);
                    if (singleW < 240f) singleW = 240f;
                    if (GUILayout.Button(p1, chipStyle, GUILayout.Width(singleW), GUILayout.Height(rowHeight)))
                    {
                        currentInputText = p1;
                        if (!isRequestPending)
                        {
                            SendUserMessage();
                        }
                    }
                    GUILayout.FlexibleSpace();
                }

                GUILayout.EndHorizontal();
                if (i + 2 < prompts.Length)
                {
                    GUILayout.Space(4);
                }
            }
            GUILayout.EndVertical();
        }

        #endregion

        #region GUI Styles Cache

        private static Texture2D speechBubbleCardTex;
        private GUIStyle speechBubbleCardStyle;
        private GUIStyle speechBubbleHeaderStyle;
        private GUIStyle speechBubbleYouLineStyle;
        private GUIStyle speechBubbleBodyStyle;
        private GUIStyle speechBubblePendingBodyStyle;

        // World Core day/night comic bubble caches
        private TimeOfDayEnvironmentController cachedTimeOfDayController;
        private readonly Dictionary<int, Texture2D> comicBubbleTexCache = new Dictionary<int, Texture2D>();
        private readonly Dictionary<int, GUIStyle> comicBubbleStyleCache = new Dictionary<int, GUIStyle>();
        private readonly Dictionary<int, Texture2D> comicTailTexCache = new Dictionary<int, Texture2D>();
        private readonly Dictionary<int, Texture2D> comicDotTexCache = new Dictionary<int, Texture2D>();
        private GUIStyle comicSpeakerStyle;
        private GUIStyle comicYouStyle;
        private GUIStyle comicBodyStyle;
        private GUIStyle comicPendingBodyStyle;
        private string lastComicBubbleAnimKey = "";
        private float comicBubblePopStartTime = -10f;

        private bool ShouldUseNightComicBubbleTheme()
        {
            if (IsUndergroundOrTunnelHud()) return true;
            if (cachedTimeOfDayController == null)
            {
                cachedTimeOfDayController = FindFirstObjectByType<TimeOfDayEnvironmentController>();
            }
            return cachedTimeOfDayController == null || cachedTimeOfDayController.IsNight;
        }

        private int GetComicBubbleArchetypeVariant(InteractionPoint point)
        {
            if (point == null) return 0;
            string id = point.characterId ?? "";
            if (string.Equals(id, ElRimanRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase) ||
                id.IndexOf("riman", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 1; // El Riman
            }
            if (string.Equals(id, ElSenorRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                return 2; // El Señor de los Suelos
            }
            if (string.Equals(id, ElYuriRuntimeSpawner.CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                return 4; // El Yuri (cotton candy rose/gold)
            }
            if (point.IsStorefrontAttendant())
            {
                return 3; // Storefront attendants (Carlos, Valeria)
            }
            return 0; // Bridge / street informals (Sofía, Mateo, Don Héctor, generic NPCs)
        }

        private void GetComicBubblePalette(
            int variant,
            bool useNightTheme,
            out Color fillColor,
            out Color borderColor,
            out Color shadowColor,
            out Color speakerColor,
            out Color bodyColor,
            out Color pendingBodyColor,
            out Color youColor,
            out int cornerRadius,
            out float borderThickness)
        {
            bool isStorefront = variant == 3;
            cornerRadius = isStorefront ? 14 : 24;
            borderThickness = isStorefront ? 2.2f : 3.0f;

            if (!useNightTheme)
            {
                // Day theme (sun out on surface): warm cream/ivory with crisp ink border
                fillColor = new Color(0.955f, 0.945f, 0.905f, 0.97f);
                borderColor = new Color(0.14f, 0.17f, 0.23f, 0.96f);
                shadowColor = new Color(0.03f, 0.05f, 0.10f, 0.34f);
                bodyColor = new Color(0.12f, 0.14f, 0.19f, 1f);
                pendingBodyColor = new Color(0.28f, 0.32f, 0.39f, 0.95f);
                youColor = new Color(0.36f, 0.42f, 0.50f, 0.95f);

                switch (variant)
                {
                    case 1: speakerColor = new Color(0.68f, 0.42f, 0.05f, 1f); break; // El Riman ochre
                    case 2: speakerColor = new Color(0.66f, 0.30f, 0.12f, 1f); break; // El Señor terracotta
                    case 3: speakerColor = new Color(0.10f, 0.40f, 0.50f, 1f); break; // Storefront slate-teal
                    case 4: speakerColor = new Color(0.76f, 0.16f, 0.44f, 1f); break; // El Yuri cotton-candy rose
                    default: speakerColor = new Color(0.07f, 0.47f, 0.44f, 1f); break; // Informal teal-emerald
                }
            }
            else
            {
                // Night / Underground theme: coherent nocturnal slate with refined character accent
                fillColor = new Color(0.08f, 0.11f, 0.17f, 0.95f);
                shadowColor = new Color(0.0f, 0.0f, 0.02f, 0.48f);
                bodyColor = new Color(0.95f, 0.96f, 0.99f, 1f);
                pendingBodyColor = new Color(0.76f, 0.84f, 0.94f, 0.95f);
                youColor = new Color(0.62f, 0.74f, 0.86f, 0.90f);

                switch (variant)
                {
                    case 1:
                        borderColor = new Color(0.95f, 0.78f, 0.34f, 0.92f);
                        speakerColor = new Color(1.0f, 0.84f, 0.38f, 1f);
                        break;
                    case 2:
                        borderColor = new Color(0.86f, 0.52f, 0.28f, 0.92f);
                        speakerColor = new Color(0.96f, 0.64f, 0.38f, 1f);
                        break;
                    case 3:
                        borderColor = new Color(0.42f, 0.74f, 0.88f, 0.86f);
                        speakerColor = new Color(0.55f, 0.88f, 0.98f, 1f);
                        break;
                    case 4:
                        borderColor = new Color(0.98f, 0.56f, 0.78f, 0.92f);
                        speakerColor = new Color(1.0f, 0.72f, 0.88f, 1f);
                        break;
                    default:
                        borderColor = new Color(0.34f, 0.82f, 0.76f, 0.88f);
                        speakerColor = new Color(0.42f, 0.92f, 0.84f, 1f);
                        break;
                }
            }
        }

        private GUIStyle GetComicSpeakerStyle(Color color)
        {
            if (comicSpeakerStyle == null)
            {
                comicSpeakerStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    richText = true,
                    wordWrap = true,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
            }
            comicSpeakerStyle.normal.textColor = color;
            return comicSpeakerStyle;
        }

        private GUIStyle GetComicYouLineStyle(Color color)
        {
            if (comicYouStyle == null)
            {
                comicYouStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Italic,
                    wordWrap = true,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
            }
            comicYouStyle.normal.textColor = color;
            return comicYouStyle;
        }

        private GUIStyle GetComicBodyStyle(Color color, bool isPending)
        {
            if (isPending)
            {
                if (comicPendingBodyStyle == null)
                {
                    comicPendingBodyStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 14,
                        fontStyle = FontStyle.Italic,
                        wordWrap = true,
                        padding = new RectOffset(0, 0, 0, 0),
                        margin = new RectOffset(0, 0, 0, 0)
                    };
                }
                comicPendingBodyStyle.normal.textColor = color;
                return comicPendingBodyStyle;
            }
            if (comicBodyStyle == null)
            {
                comicBodyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    wordWrap = true,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
            }
            comicBodyStyle.normal.textColor = color;
            return comicBodyStyle;
        }

        private GUIStyle GetComicBubbleStyle(
            int variant,
            bool useNightTheme,
            int cornerRadius,
            float borderThickness,
            int shadowPad,
            Color fill,
            Color border,
            Color shadow)
        {
            int key = variant * 2 + (useNightTheme ? 1 : 0);
            if (comicBubbleStyleCache.TryGetValue(key, out GUIStyle cached) && cached != null &&
                comicBubbleTexCache.TryGetValue(key, out Texture2D cachedTex) && cachedTex != null)
            {
                return cached;
            }

            Texture2D tex = CreateComicBubbleTexture(cornerRadius, borderThickness, shadowPad, fill, border, shadow);
            int slice = cornerRadius + shadowPad + 2;
            GUIStyle style = new GUIStyle(GUI.skin.box)
            {
                normal = { background = tex },
                border = new RectOffset(slice, slice, slice, slice),
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            if (comicBubbleTexCache.TryGetValue(key, out Texture2D oldTex) && oldTex != null)
            {
                Destroy(oldTex);
            }
            comicBubbleTexCache[key] = tex;
            comicBubbleStyleCache[key] = style;
            return style;
        }

        private Texture2D GetComicBubbleTailTexture(
            int variant,
            bool useNightTheme,
            float borderThickness,
            Color fill,
            Color border,
            Color shadow)
        {
            int key = variant * 2 + (useNightTheme ? 1 : 0);
            if (comicTailTexCache.TryGetValue(key, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = CreateComicSpeechTailTexture(borderThickness, fill, border, shadow);
            comicTailTexCache[key] = tex;
            return tex;
        }

        private Texture2D GetComicBubbleDotTexture(
            int variant,
            bool useNightTheme,
            int dotIndex,
            int diameter,
            float borderThickness,
            Color fill,
            Color border,
            Color shadow)
        {
            int key = (variant * 2 + (useNightTheme ? 1 : 0)) * 10 + dotIndex;
            if (comicDotTexCache.TryGetValue(key, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = CreateComicDotTexture(diameter, borderThickness, fill, border, shadow);
            comicDotTexCache[key] = tex;
            return tex;
        }

        private static Color AlphaBlendOver(Color dst, Color src)
        {
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return Color.clear;
            return new Color(
                (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA,
                (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA,
                (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA,
                outA);
        }

        private static Texture2D CreateComicBubbleTexture(
            int cornerRadius,
            float borderThickness,
            int shadowPad,
            Color fill,
            Color border,
            Color shadow)
        {
            int dim = (cornerRadius + shadowPad + 4) * 2 + 8;
            Texture2D tex = new Texture2D(dim, dim, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float halfW = (dim - shadowPad * 2f) * 0.5f;
            float halfH = (dim - shadowPad * 2f) * 0.5f;
            float cx = dim * 0.5f;
            float cy = dim * 0.5f;
            float r = Mathf.Min(cornerRadius, Mathf.Min(halfW, halfH) - 1f);
            float shadowOffsetY = -2.2f; // Unity Texture2D Y=0 is bottom, so shadow shifts downward
            float shadowSoftness = shadowPad * 0.9f;

            Color[] pixels = new Color[dim * dim];
            for (int y = 0; y < dim; y++)
            {
                for (int x = 0; x < dim; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;

                    float sd = SignedDistRoundedRect(px - cx, py - cy, halfW, halfH, r);
                    float sdShadow = SignedDistRoundedRect(px - cx, py - (cy + shadowOffsetY), halfW, halfH, r);

                    Color outCol = Color.clear;
                    if (sdShadow < shadowSoftness)
                    {
                        float sAlpha = 1f - Mathf.SmoothStep(-1f, shadowSoftness, sdShadow);
                        outCol = AlphaBlendOver(outCol, new Color(shadow.r, shadow.g, shadow.b, shadow.a * sAlpha));
                    }

                    // Outer border coverage (smooth 1.25px AA)
                    float outerMask = Mathf.Clamp01(0.7f - sd);
                    if (outerMask > 0.001f)
                    {
                        float innerMask = Mathf.Clamp01(0.7f - (sd + borderThickness));
                        Color shapeCol = Color.Lerp(border, fill, innerMask);
                        shapeCol.a *= outerMask;
                        outCol = AlphaBlendOver(outCol, shapeCol);
                    }

                    pixels[y * dim + x] = outCol;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static float SignedDistRoundedRect(float dx, float dy, float halfW, float halfH, float r)
        {
            float qx = Mathf.Abs(dx) - (halfW - r);
            float qy = Mathf.Abs(dy) - (halfH - r);
            float outLen = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            return outLen + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        private static Texture2D CreateComicSpeechTailTexture(
            float borderThickness,
            Color fill,
            Color border,
            Color shadow)
        {
            const int w = 36;
            const int h = 24;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Unity Texture2D Y=0 is bottom (tip) and Y=h-1 is top (attaches into bubble interior)
            Vector2 pLeft = new Vector2(8f, h + 1f);
            Vector2 pRight = new Vector2(28f, h + 1f);
            Vector2 pTip = new Vector2(12f, 4.5f);

            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    // Signed cross products (positive = inside counter-clockwise or clockwise test)
                    float dL = ((pTip.x - pLeft.x) * (p.y - pLeft.y) - (pTip.y - pLeft.y) * (p.x - pLeft.x));
                    float dR = ((pRight.x - pTip.x) * (p.y - pTip.y) - (pRight.y - pTip.y) * (p.x - pTip.x));
                    bool inside = dL >= 0f && dR >= 0f;

                    float distLeftEdge = DistancePointToSegment(p, pLeft, pTip);
                    float distRightEdge = DistancePointToSegment(p, pTip, pRight);
                    float edgeDist = Mathf.Min(distLeftEdge, distRightEdge);
                    float sd = inside ? -edgeDist : edgeDist;

                    // Drop shadow below the slanted edges only (fade near top seam)
                    float seamFade = Mathf.Clamp01((h - 3f - p.y) / 6f);
                    Color outCol = Color.clear;
                    if (sd > -1f && sd < 5f && seamFade > 0.01f)
                    {
                        float sDist = Vector2.Distance(p, pTip + new Vector2(0f, -2f));
                        float sEdge = Mathf.Min(
                            DistancePointToSegment(p + new Vector2(0f, 2f), pLeft, pTip),
                            DistancePointToSegment(p + new Vector2(0f, 2f), pTip, pRight));
                        float sAlpha = (1f - Mathf.SmoothStep(0f, 4.5f, sEdge)) * seamFade;
                        if (sDist < 6f) sAlpha = Mathf.Max(sAlpha, (1f - Mathf.SmoothStep(0f, 6f, sDist)) * seamFade);
                        outCol = AlphaBlendOver(outCol, new Color(shadow.r, shadow.g, shadow.b, shadow.a * sAlpha));
                    }

                    // Keep top border open so fill merges seamlessly into the bubble body
                    float outerMask = Mathf.Clamp01(0.7f - sd);
                    if (outerMask > 0.001f)
                    {
                        float innerMask = Mathf.Clamp01(0.7f - (sd + borderThickness));
                        // Near the very top row (inside bubble), fade border out completely inside the mouth
                        Color shapeCol = Color.Lerp(border, fill, innerMask);
                        shapeCol.a *= outerMask;
                        outCol = AlphaBlendOver(outCol, shapeCol);
                    }

                    pixels[y * w + x] = outCol;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateComicDotTexture(
            int diameter,
            float borderThickness,
            Color fill,
            Color border,
            Color shadow)
        {
            const int pad = 4;
            int dim = diameter + pad * 2;
            Texture2D tex = new Texture2D(dim, dim, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float cx = dim * 0.5f;
            float cy = dim * 0.5f;
            float radius = diameter * 0.5f;

            Color[] pixels = new Color[dim * dim];
            for (int y = 0; y < dim; y++)
            {
                for (int x = 0; x < dim; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float sd = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy)) - radius;
                    float sdShadow = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy - 1.4f)) - radius;

                    Color outCol = Color.clear;
                    if (sdShadow < pad)
                    {
                        float sAlpha = 1f - Mathf.SmoothStep(-0.5f, pad * 0.9f, sdShadow);
                        outCol = AlphaBlendOver(outCol, new Color(shadow.r, shadow.g, shadow.b, shadow.a * sAlpha));
                    }

                    float outerMask = Mathf.Clamp01(0.7f - sd);
                    if (outerMask > 0.001f)
                    {
                        float innerMask = Mathf.Clamp01(0.7f - (sd + borderThickness));
                        Color shapeCol = Color.Lerp(border, fill, innerMask);
                        shapeCol.a *= outerMask;
                        outCol = AlphaBlendOver(outCol, shapeCol);
                    }

                    pixels[y * dim + x] = outCol;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private GUIStyle GetSpeechBubbleCardStyle()
        {
            if (speechBubbleCardStyle == null)
            {
                speechBubbleCardStyle = new GUIStyle(GUI.skin.box);
                if (speechBubbleCardTex == null)
                {
                    speechBubbleCardTex = CreateBorderedTexture(16, 16,
                        new Color(0.06f, 0.08f, 0.12f, 0.94f),
                        new Color(0.95f, 0.80f, 0.25f, 0.90f));
                }
                speechBubbleCardStyle.normal.background = speechBubbleCardTex;
                speechBubbleCardStyle.border = new RectOffset(2, 2, 2, 2);
            }
            return speechBubbleCardStyle;
        }

        private GUIStyle GetSpeechBubbleHeaderStyle()
        {
            if (speechBubbleHeaderStyle == null)
            {
                speechBubbleHeaderStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    richText = true,
                    normal = { textColor = new Color(1f, 0.88f, 0.42f) }
                };
            }
            return speechBubbleHeaderStyle;
        }

        private GUIStyle GetSpeechBubbleYouLineStyle()
        {
            if (speechBubbleYouLineStyle == null)
            {
                speechBubbleYouLineStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Italic,
                    wordWrap = true,
                    normal = { textColor = new Color(0.55f, 0.85f, 1f, 0.92f) }
                };
            }
            return speechBubbleYouLineStyle;
        }

        private GUIStyle GetSpeechBubbleBodyStyle(bool isPending)
        {
            if (isPending)
            {
                if (speechBubblePendingBodyStyle == null)
                {
                    speechBubblePendingBodyStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 13,
                        fontStyle = FontStyle.Italic,
                        wordWrap = true,
                        normal = { textColor = new Color(0.95f, 0.85f, 0.45f) }
                    };
                }
                return speechBubblePendingBodyStyle;
            }
            if (speechBubbleBodyStyle == null)
            {
                speechBubbleBodyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    wordWrap = true,
                    normal = { textColor = new Color(0.96f, 0.97f, 0.99f) }
                };
            }
            return speechBubbleBodyStyle;
        }

        private static Texture2D navCardTex;
        private GUIStyle navCardStyle;

        private GUIStyle GetNavCardStyle()
        {
            if (navCardStyle == null)
            {
                navCardStyle = new GUIStyle(GUI.skin.box);
                if (navCardTex == null)
                {
                    navCardTex = CreateBorderedTexture(16, 16,
                        new Color(0.08f, 0.10f, 0.14f, 0.88f),
                        new Color(0.25f, 0.35f, 0.48f, 0.90f)
                    );
                }
                navCardStyle.normal.background = navCardTex;
                navCardStyle.border = new RectOffset(2, 2, 2, 2);
            }
            return navCardStyle;
        }

        private static Texture2D opaqueDarkBackgroundTex;
        private static Texture2D opaquePromptBackgroundTex;
        private GUIStyle opaqueCardStyle;
        private GUIStyle opaquePromptStyle;

        private GUIStyle GetOpaqueCardStyle()
        {
            if (opaqueCardStyle == null)
            {
                opaqueCardStyle = new GUIStyle(GUI.skin.box);
                if (opaqueDarkBackgroundTex == null)
                {
                    opaqueDarkBackgroundTex = CreateBorderedTexture(16, 16,
                        new Color(0.07f, 0.09f, 0.13f, 0.94f),
                        new Color(0.20f, 0.28f, 0.38f, 0.95f)
                    );
                }
                opaqueCardStyle.normal.background = opaqueDarkBackgroundTex;
                opaqueCardStyle.border = new RectOffset(2, 2, 2, 2);
            }
            return opaqueCardStyle;
        }

        private GUIStyle GetOpaquePromptStyle()
        {
            if (opaquePromptStyle == null)
            {
                opaquePromptStyle = new GUIStyle(GUI.skin.box);
                if (opaquePromptBackgroundTex == null)
                {
                    opaquePromptBackgroundTex = CreateBorderedTexture(16, 16,
                        new Color(0.06f, 0.08f, 0.12f, 0.94f),
                        new Color(0.95f, 0.80f, 0.20f, 0.85f)
                    );
                }
                opaquePromptStyle.normal.background = opaquePromptBackgroundTex;
                opaquePromptStyle.border = new RectOffset(2, 2, 2, 2);
            }
            return opaquePromptStyle;
        }

        private static Texture2D CreateBorderedTexture(int width, int height, Color fillColor, Color borderColor)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool isBorder = (x == 0 || x == width - 1 || y == 0 || y == height - 1);
                    tex.SetPixel(x, y, isBorder ? borderColor : fillColor);
                }
            }
            tex.Apply();
            return tex;
        }

        private GUIStyle locationHeaderStyle;
        private GUIStyle GetLocationHeaderStyle()
        {
            if (locationHeaderStyle == null)
            {
                locationHeaderStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.95f, 0.95f, 0.95f) }
                };
            }
            return locationHeaderStyle;
        }

        private GUIStyle modalTitleStyle;
        private GUIStyle GetModalTitleStyle()
        {
            if (modalTitleStyle == null)
            {
                modalTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.white }
                };
            }
            return modalTitleStyle;
        }

        private GUIStyle modalSubtitleStyle;
        private GUIStyle GetModalSubtitleStyle()
        {
            if (modalSubtitleStyle == null)
            {
                modalSubtitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Italic,
                    normal = { textColor = new Color(0.3f, 0.8f, 1f) }
                };
            }
            return modalSubtitleStyle;
        }

        private GUIStyle mutedStyle;
        private GUIStyle GetMutedStyle()
        {
            if (mutedStyle == null)
            {
                mutedStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    wordWrap = true,
                    normal = { textColor = new Color(0.7f, 0.7f, 0.7f) }
                };
            }
            return mutedStyle;
        }

        private GUIStyle observationStyle;
        private GUIStyle GetObservationStyle()
        {
            if (observationStyle == null)
            {
                observationStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    richText = true,
                    normal = { textColor = Color.white }
                };
            }
            return observationStyle;
        }

        private GUIStyle comparisonStatementStyle;
        private GUIStyle GetComparisonStatementStyle()
        {
            if (comparisonStatementStyle == null)
            {
                comparisonStatementStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Italic,
                    normal = { textColor = new Color(0.95f, 0.9f, 0.5f) }
                };
            }
            return comparisonStatementStyle;
        }

        private GUIStyle subheadingStyle;
        private GUIStyle GetSubheadingStyle()
        {
            if (subheadingStyle == null)
            {
                subheadingStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    richText = true,
                    normal = { textColor = Color.white }
                };
            }
            return subheadingStyle;
        }

        private Texture2D userBubbleTex;
        private Texture2D npcBubbleTex;
        private Texture2D chatFrameTex;
        private Texture2D tableCardTex;
        private GUIStyle userMessageContainerStyle;
        private GUIStyle npcMessageContainerStyle;
        private GUIStyle userMessageHeaderStyle;
        private GUIStyle npcMessageHeaderStyle;
        private GUIStyle userMessageBodyStyle;
        private GUIStyle npcMessageBodyStyle;
        private GUIStyle chatFrameStyle;
        private GUIStyle promptChipStyle;
        private GUIStyle tableCardStyle;

        private GUIStyle GetChatFrameStyle()
        {
            if (chatFrameStyle == null)
            {
                chatFrameStyle = new GUIStyle(GUI.skin.box);
                if (chatFrameTex == null)
                {
                    chatFrameTex = CreateBorderedTexture(16, 16,
                        new Color(11f / 255f, 16f / 255f, 24f / 255f, 0.90f),
                        new Color(35f / 255f, 50f / 255f, 70f / 255f, 0.85f)
                    );
                }
                chatFrameStyle.normal.background = chatFrameTex;
                chatFrameStyle.border = new RectOffset(2, 2, 2, 2);
                chatFrameStyle.padding = new RectOffset(6, 6, 6, 6);
            }
            return chatFrameStyle;
        }

        private GUIStyle GetTableCardStyle()
        {
            if (tableCardStyle == null)
            {
                tableCardStyle = new GUIStyle(GUI.skin.box);
                if (tableCardTex == null)
                {
                    tableCardTex = CreateBorderedTexture(16, 16,
                        new Color(18f / 255f, 25f / 255f, 35f / 255f, 0.92f),
                        new Color(45f / 255f, 65f / 255f, 90f / 255f, 0.90f)
                    );
                }
                tableCardStyle.normal.background = tableCardTex;
                tableCardStyle.border = new RectOffset(2, 2, 2, 2);
                tableCardStyle.padding = new RectOffset(8, 8, 6, 6);
            }
            return tableCardStyle;
        }

        private GUIStyle GetPromptChipStyle()
        {
            if (promptChipStyle == null)
            {
                promptChipStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 11,
                    wordWrap = true,
                    alignment = TextAnchor.MiddleCenter,
                    padding = new RectOffset(8, 8, 4, 4)
                };
                promptChipStyle.normal.textColor = new Color(0.85f, 0.93f, 1f);
                promptChipStyle.hover.textColor = Color.white;
            }
            return promptChipStyle;
        }

        private GUIStyle GetMessageContainerStyle(bool isUser)
        {
            if (isUser)
            {
                if (userMessageContainerStyle == null)
                {
                    userMessageContainerStyle = new GUIStyle(GUI.skin.box);
                    if (userBubbleTex == null)
                    {
                        userBubbleTex = CreateBorderedTexture(16, 16,
                            new Color(18f / 255f, 32f / 255f, 48f / 255f, 0.90f),
                            new Color(40f / 255f, 75f / 255f, 105f / 255f, 0.90f)
                        );
                    }
                    userMessageContainerStyle.normal.background = userBubbleTex;
                    userMessageContainerStyle.border = new RectOffset(2, 2, 2, 2);
                    userMessageContainerStyle.padding = new RectOffset(10, 10, 6, 6);
                }
                return userMessageContainerStyle;
            }
            else
            {
                if (npcMessageContainerStyle == null)
                {
                    npcMessageContainerStyle = new GUIStyle(GUI.skin.box);
                    if (npcBubbleTex == null)
                    {
                        npcBubbleTex = CreateBorderedTexture(16, 16,
                            new Color(22f / 255f, 28f / 255f, 38f / 255f, 0.90f),
                            new Color(50f / 255f, 65f / 255f, 85f / 255f, 0.90f)
                        );
                    }
                    npcMessageContainerStyle.normal.background = npcBubbleTex;
                    npcMessageContainerStyle.border = new RectOffset(2, 2, 2, 2);
                    npcMessageContainerStyle.padding = new RectOffset(10, 10, 6, 6);
                }
                return npcMessageContainerStyle;
            }
        }

        private GUIStyle GetMessageHeaderStyle(bool isUser)
        {
            if (isUser)
            {
                if (userMessageHeaderStyle == null)
                {
                    userMessageHeaderStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 11,
                        richText = true,
                        normal = { textColor = new Color(0.4f, 0.85f, 1f) }
                    };
                }
                return userMessageHeaderStyle;
            }
            else
            {
                if (npcMessageHeaderStyle == null)
                {
                    npcMessageHeaderStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 11,
                        richText = true,
                        normal = { textColor = new Color(1f, 0.85f, 0.3f) }
                    };
                }
                return npcMessageHeaderStyle;
            }
        }

        private GUIStyle GetMessageBodyStyle(bool isUser)
        {
            if (isUser)
            {
                if (userMessageBodyStyle == null)
                {
                    userMessageBodyStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 12,
                        wordWrap = true,
                        normal = { textColor = new Color(0.92f, 0.96f, 1f) }
                    };
                }
                return userMessageBodyStyle;
            }
            else
            {
                if (npcMessageBodyStyle == null)
                {
                    npcMessageBodyStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 12,
                        wordWrap = true,
                        normal = { textColor = new Color(0.96f, 0.96f, 0.98f) }
                    };
                }
                return npcMessageBodyStyle;
            }
        }

        #endregion

        #region Citizen Issue Reporting Workflow (Increment 5.11: SAM 3.1 + Muse Spark 1.3)

        private void DrawCitizenReportWorkflowSection(bool isEs)
        {
            if (!string.IsNullOrEmpty(citizenReportErrorMessage))
            {
                GUIStyle errStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 11,
                    alignment = TextAnchor.MiddleLeft,
                    normal = { textColor = new Color(1f, 0.4f, 0.4f) }
                };
                GUILayout.BeginHorizontal();
                GUILayout.Box($"[!] {citizenReportErrorMessage}", errStyle, GUILayout.Height(24));
                if (GUILayout.Button("[X]", GUILayout.Width(24), GUILayout.Height(24)))
                {
                    citizenReportErrorMessage = null;
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(4);
            }

            switch (citizenReportStep)
            {
                case CitizenReportWorkflowStep.FormInput:
                    DrawCitizenReportFormInput(isEs);
                    break;

                case CitizenReportWorkflowStep.Analyzing:
                    DrawCitizenReportAnalyzing(isEs);
                    break;

                case CitizenReportWorkflowStep.DraftReview:
                    DrawCitizenReportDraftReview(isEs);
                    break;

                case CitizenReportWorkflowStep.ReceiptSuccess:
                    DrawCitizenReportReceiptSuccess(isEs);
                    break;

                default:
                    citizenReportStep = CitizenReportWorkflowStep.FormInput;
                    break;
            }
        }

        private void DrawCitizenReportFormInput(bool isEs)
        {
            GUILayout.Label(isEs ? "[Atención] Atención Ciudadana Municipal · Registro Simulado de Incidencias" : "[Service] Municipal Citizen Service · Simulated Issue Intake", GetModalSubtitleStyle());
            GUILayout.Space(2);

            // Step Indicator Header: Guided 2-Phase SubStep Bar for Form Intake
            GUILayout.BeginHorizontal();
            bool isSubStep1 = (citizenReportFormSubStep == CitizenReportFormSubStep.Details);
            GUI.color = isSubStep1 ? new Color(0.25f, 0.95f, 0.85f) : new Color(0.7f, 0.75f, 0.85f);
            if (GUILayout.Button(isEs ? "Paso 1: Detalles de la Incidencia" : "Step 1: Issue Details", GUILayout.Height(26)))
            {
                citizenReportFormSubStep = CitizenReportFormSubStep.Details;
            }
            GUI.color = !isSubStep1 ? new Color(0.25f, 0.95f, 0.85f) : new Color(0.7f, 0.75f, 0.85f);
            if (GUILayout.Button(isEs ? "Paso 2: Ubicación y Evidencia" : "Step 2: Location & Evidence", GUILayout.Height(26)))
            {
                if (string.IsNullOrEmpty(reportDescriptionInput.Trim()))
                {
                    citizenReportErrorMessage = isEs ? "Por favor ingrese una descripción antes de continuar a ubicación y evidencia." : "Please enter an issue description before proceeding to location & evidence.";
                }
                else
                {
                    citizenReportFormSubStep = CitizenReportFormSubStep.LocationAndEvidence;
                }
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();
            GUILayout.Space(4);

            // Bounded vertical scrollview:
            // Ensures responsive rendering across 1280x720 and 1920x1080 without overflowing dialog boundaries
            citizenReportFormScrollPos = GUILayout.BeginScrollView(
                citizenReportFormScrollPos,
                false,                         // alwaysShowHorizontal: NEVER show horizontal scrollbar
                false,                        // alwaysShowVertical: automatic vertical scrollbar on the right
                GUIStyle.none,                // horizontalScrollbar: completely suppressed
                GUI.skin.verticalScrollbar,   // verticalScrollbar: standard right scrollbar
                GUIStyle.none,                // background: transparent
                GUILayout.ExpandWidth(true),
                GUILayout.ExpandHeight(true)
            );

            if (citizenReportFormSubStep == CitizenReportFormSubStep.Details)
            {
                // Emergency Notice Banner (Dynamic calculated height)
                string emText = isEs
                    ? "[!] AVISO: Ante emergencias médicas, incendios o delitos en progreso, llame de inmediato al 911. Este canal simula únicamente reportes de servicios municipales no urgentes."
                    : "[!] NOTICE: For medical emergencies, active fires, or crimes in progress, call 911 immediately. This channel simulates non-urgent municipal services only.";

                GUIStyle emBannerStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    wordWrap = true,
                    normal = { textColor = new Color(1f, 0.45f, 0.45f) }
                };
                float bannerAvailableWidth = Mathf.Min(Screen.width - 24f, 880f) - 64f;
                float emBannerHeight = emBannerStyle.CalcHeight(new GUIContent(emText), bannerAvailableWidth);
                if (emBannerHeight < 36f) emBannerHeight = 36f;
                GUILayout.Box(emText, emBannerStyle, GUILayout.ExpandWidth(true), GUILayout.Height(emBannerHeight));
                GUILayout.Space(4);

                // Step 1: Category Selection (9 Municipal Areas in 3x3 Grid)
                GUILayout.Label(isEs ? "1. Seleccione la categoría municipal de la incidencia:" : "1. Select the municipal category:", GetSubheadingStyle());

                int totalCats = CategoryIds.Length;
                for (int row = 0; row < 3; row++)
                {
                    GUILayout.BeginHorizontal();
                    for (int col = 0; col < 3; col++)
                    {
                        int catIdx = row * 3 + col;
                        if (catIdx < totalCats)
                        {
                            bool isSelected = (selectedCategoryIndex == catIdx);
                            GUI.color = isSelected ? new Color(0.25f, 0.95f, 0.85f) : new Color(0.85f, 0.85f, 0.9f);
                            string catLabel = isEs ? CategoryNamesEs[catIdx] : CategoryNamesEn[catIdx];
                            if (GUILayout.Button(catLabel, GUILayout.Height(24)))
                            {
                                selectedCategoryIndex = catIdx;
                            }
                        }
                    }
                    GUILayout.EndHorizontal();
                }
                GUI.color = Color.white;
                GUILayout.Space(4);

                // Step 2: Description Input
                GUILayout.Label(isEs ? "2. Describa la afectación observada o solicitud de servicio:" : "2. Describe the observed issue or service request:", GetSubheadingStyle());
                reportDescriptionInput = GUILayout.TextArea(reportDescriptionInput, GUILayout.Height(50));

                // Quick example chips
                GUILayout.BeginHorizontal();
                GUILayout.Label(isEs ? "Ejemplos rápidos:" : "Quick examples:", GetMutedStyle(), GUILayout.Width(95));
                if (GUILayout.Button(isEs ? "Bache en calzada" : "Pothole in road", GUILayout.Height(20)))
                {
                    reportDescriptionInput = isEs ? "Bache profundo en el carril vehicular que daña neumáticos y suspensión." : "Deep pothole in the vehicular lane damaging tires and suspension.";
                    selectedCategoryIndex = 0; // road-surface-damage
                }
                if (GUILayout.Button(isEs ? "Basura acumulada" : "Accumulated waste", GUILayout.Height(20)))
                {
                    reportDescriptionInput = isEs ? "Bolsas de basura acumuladas y tiradero clandestino obstruyendo la vía pública." : "Accumulated trash bags and clandestine dumping obstructing the public way.";
                    selectedCategoryIndex = 2; // cleaning-and-waste
                }
                if (GUILayout.Button(isEs ? "Fuga / Drenaje" : "Water / Drain", GUILayout.Height(20)))
                {
                    reportDescriptionInput = isEs ? "Encharcamiento importante de aguas limpias por fuga en la red hidráulica." : "Significant standing clean water due to hydraulic distribution leak.";
                    selectedCategoryIndex = 3; // water-and-drainage
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(2);

                GUILayout.BeginHorizontal();
                GUILayout.Space(99);
                if (GUILayout.Button(isEs ? "Lámpara apagada" : "Broken light", GUILayout.Height(20)))
                {
                    reportDescriptionInput = isEs ? "Luminaria pública apagada dejando el sector peatonal a oscuras." : "Streetlight out leaving the pedestrian sector in complete darkness.";
                    selectedCategoryIndex = 4; // public-lighting
                }
                if (GUILayout.Button(isEs ? "Banqueta rota" : "Broken sidewalk", GUILayout.Height(20)))
                {
                    reportDescriptionInput = isEs ? "Banqueta fracturada con escombro que impide el paso a personas con discapacidad." : "Fractured sidewalk with debris preventing access for people with disabilities.";
                    selectedCategoryIndex = 1; // sidewalk-obstruction
                }
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();

                GUILayout.Space(10);

                // Step 1 Primary Action: Advance to Step 2
                GUI.color = new Color(0.25f, 0.95f, 0.85f);
                if (GUILayout.Button(isEs ? "[->] Continuar a Ubicación y Evidencia" : "[->] Continue to Location & Evidence", GUILayout.Height(34)))
                {
                    if (string.IsNullOrEmpty(reportDescriptionInput.Trim()))
                    {
                        citizenReportErrorMessage = isEs ? "Por favor ingrese una descripción de la incidencia." : "Please enter an issue description.";
                    }
                    else
                    {
                        citizenReportErrorMessage = null;
                        citizenReportFormSubStep = CitizenReportFormSubStep.LocationAndEvidence;
                    }
                }
                GUI.color = Color.white;
            }
            else // CitizenReportFormSubStep.LocationAndEvidence
            {
                // Step 3: Incident Location
                GUILayout.Label(isEs ? "3. Ubicación de la incidencia en Ciudad Juárez:" : "3. Incident location in Ciudad Juárez:", GetSubheadingStyle());
                reportLocationInput = GUILayout.TextField(reportLocationInput);

                GUILayout.BeginHorizontal();
                GUILayout.Label(isEs ? "Sugerencias:" : "Suggestions:", GetMutedStyle(), GUILayout.Width(75));
                if (GUILayout.Button("Av. Benito Juárez (en corredor demo)", GUILayout.Height(18)))
                {
                    reportLocationInput = "Avenida Benito Juárez (sector virtual)";
                }
                if (GUILayout.Button("Colonia Melchor Ocampo", GUILayout.Height(18)))
                {
                    reportLocationInput = "Colonia Melchor Ocampo, Calle Juan Escutia";
                }
                if (GUILayout.Button("Blvd. Gómez Morín", GUILayout.Height(18)))
                {
                    reportLocationInput = "Blvd. Manuel Gómez Morín #1234";
                }
                GUILayout.EndHorizontal();

                GUILayout.Label(isEs
                    ? "[*] Incidencias en el corredor de Av. Juárez cuentan con coordenadas verificadas. En otros sectores se registran a nivel descriptivo sin inventar coordenadas."
                    : "[*] Incidents on Av. Juárez have verified coordinates. In other sectors, locations are recorded descriptively without invented coordinates.",
                    GetMutedStyle());

                GUILayout.Space(6);

                // Step 4: Photographic Evidence (Optional)
                GUILayout.Label(isEs ? "4. Evidencia fotográfica (Opcional — PNG o JPEG, máx 5 MB):" : "4. Photographic evidence (Optional — PNG or JPEG, max 5 MB):", GetSubheadingStyle());

                GUILayout.BeginHorizontal();
                if (selectedImagePreview == null)
                {
                    GUILayout.BeginVertical();
                    if (GUILayout.Button(isEs ? "[Foto] Adjuntar Fotografía (Opcional)..." : "[Photo] Attach Photograph (Optional)...", GUILayout.Width(260), GUILayout.Height(28)))
                    {
                        string filePath = WindowsFileDialog.OpenImageFileDialog(isEs ? "Seleccionar Fotografía de Incidencia" : "Select Issue Photograph");
                        if (!string.IsNullOrEmpty(filePath))
                        {
                            LoadSelectedImage(filePath, isEs);
                        }
                    }
                    GUILayout.Label(isEs ? "[i] Puede continuar sin fotografía si no cuenta con una (trámite 100% válido)." : "[i] You may proceed without photo if unavailable (100% valid report).", GetMutedStyle());
                    GUILayout.EndVertical();
                }
                else
                {
                    // Fixed thumbnail box with aspect ratio preservation
                    Rect thumbRect = GUILayoutUtility.GetRect(110, 75, GUILayout.Width(110), GUILayout.Height(75));
                    GUI.Box(thumbRect, GUIContent.none, GetDarkPlateStyle());
                    GUI.DrawTexture(thumbRect, selectedImagePreview, ScaleMode.ScaleToFit);

                    GUILayout.BeginVertical();
                    GUILayout.Label($"[Foto] {selectedImageFileName}", GetSubheadingStyle());
                    int kb = (selectedImageBytes != null) ? (selectedImageBytes.Length / 1024) : 0;
                    GUILayout.Label(isEs ? $"Tamaño: {kb} KB · Formato: {selectedImageMime}" : $"Size: {kb} KB · Format: {selectedImageMime}", GetMutedStyle());

                    // External AI Consent Toggle
                    externalAiConsent = GUILayout.Toggle(externalAiConsent, isEs
                        ? " Autorizo análisis visual externo con IA (Meta SAM 3.1)"
                        : " Authorize external AI visual analysis (Meta SAM 3.1)");

                    if (externalAiConsent)
                    {
                        GUILayout.Label(isEs
                            ? "[SAM 3.1] La imagen se procesará para segmentación visual asistida."
                            : "[SAM 3.1] Image will be processed for assisted visual segmentation.",
                            GetMutedStyle());
                    }
                    else
                    {
                        GUILayout.Label(isEs
                            ? "[Privacidad] La imagen se guardará localmente pero NO se enviará a Meta."
                            : "[Privacy] Image will be stored locally but NOT sent to Meta.",
                            GetMutedStyle());
                    }

                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button(isEs ? "Cambiar Fotografía..." : "Replace Photo...", GUILayout.Width(140), GUILayout.Height(20)))
                    {
                        string filePath = WindowsFileDialog.OpenImageFileDialog(isEs ? "Seleccionar Nueva Fotografía" : "Select Replacement Photograph");
                        if (!string.IsNullOrEmpty(filePath))
                        {
                            LoadSelectedImage(filePath, isEs);
                        }
                    }
                    if (GUILayout.Button(isEs ? "[X] Quitar Fotografía" : "[X] Remove Photo", GUILayout.Width(140), GUILayout.Height(20)))
                    {
                        selectedImagePath = null;
                        selectedImageFileName = null;
                        selectedImageBytes = null;
                        selectedImageBase64 = null;
                        selectedImageMime = null;
                        if (selectedImagePreview != null)
                        {
                            Destroy(selectedImagePreview);
                            selectedImagePreview = null;
                        }
                        DestroyOverlayTexture();
                        CloseEnlargedImageViewer();
                    }
                    GUILayout.EndHorizontal();
                    GUILayout.EndVertical();
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(10);

                // Step 2 Bottom Navigation: Back to Details or Generate Draft
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(isEs ? "<- Volver a Detalles" : "<- Back to Details", GUILayout.Width(160), GUILayout.Height(34)))
                {
                    citizenReportFormSubStep = CitizenReportFormSubStep.Details;
                }

                GUILayout.FlexibleSpace();

                GUI.color = new Color(0.25f, 0.95f, 0.85f);
                if (GUILayout.Button(isEs ? "[->] Generar Borrador del Reporte (Muse Spark 1.3)" : "[->] Generate Report Draft (Muse Spark 1.3)", GUILayout.Width(350), GUILayout.Height(34)))
                {
                    if (string.IsNullOrEmpty(reportDescriptionInput.Trim()))
                    {
                        citizenReportErrorMessage = isEs ? "Por favor ingrese una descripción de la incidencia." : "Please enter an issue description.";
                        citizenReportFormSubStep = CitizenReportFormSubStep.Details;
                    }
                    else
                    {
                        TriggerDraftAnalysis(isEs);
                    }
                }
                GUI.color = Color.white;
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            GUILayout.EndScrollView();
        }

        private void LoadSelectedImage(string filePath, bool isEs)
        {
            try
            {
                var fileInfo = new System.IO.FileInfo(filePath);
                if (!fileInfo.Exists)
                {
                    citizenReportErrorMessage = isEs ? "El archivo seleccionado no existe." : "Selected file does not exist.";
                    return;
                }

                if (fileInfo.Length > 5 * 1024 * 1024)
                {
                    citizenReportErrorMessage = isEs ? "El archivo excede el tamaño máximo permitido de 5 MB." : "File exceeds maximum allowed size of 5 MB.";
                    return;
                }

                string ext = fileInfo.Extension.ToLower();
                if (ext != ".png" && ext != ".jpg" && ext != ".jpeg")
                {
                    citizenReportErrorMessage = isEs ? "Formato de imagen no soportado. Únicamente se admiten archivos PNG y JPEG." : "Unsupported image format. Only PNG and JPEG files are accepted.";
                    return;
                }

                selectedImagePath = filePath;
                selectedImageFileName = fileInfo.Name;
                selectedImageBytes = System.IO.File.ReadAllBytes(filePath);
                selectedImageBase64 = Convert.ToBase64String(selectedImageBytes);
                selectedImageMime = (ext == ".png") ? "image/png" : "image/jpeg";

                if (selectedImagePreview != null) Destroy(selectedImagePreview);
                selectedImagePreview = new Texture2D(2, 2);
                selectedImagePreview.LoadImage(selectedImageBytes);
                citizenReportErrorMessage = null;
            }
            catch (Exception ex)
            {
                citizenReportErrorMessage = ex.Message;
            }
        }

        private void TriggerDraftAnalysis(bool isEs)
        {
            citizenReportErrorMessage = null;
            citizenReportStep = CitizenReportWorkflowStep.Analyzing;

            var draftReq = new CitizenReportDraftRequestDto
            {
                citizenDescription = reportDescriptionInput.Trim(),
                locationDescription = reportLocationInput.Trim(),
                category = CategoryIds[selectedCategoryIndex],
                representativeId = "patricia-morales",
                externalAiProcessingConsent = (selectedImageBase64 != null) && externalAiConsent,
                language = currentLanguage,
                image = (selectedImageBase64 != null) ? new CitizenReportImageUploadDto
                {
                    fileName = selectedImageFileName ?? "evidence.jpg",
                    mimeType = selectedImageMime ?? "image/jpeg",
                    base64 = selectedImageBase64
                } : null
            };

            EnsureApiClient();
            apiClient.DraftCitizenReport(draftReq,
                res =>
                {
                    if (res != null && res.success && res.draft != null)
                    {
                        currentReportDraft = res.draft;
                        EnsureOverlayTextureLoaded();
                        citizenReportStep = CitizenReportWorkflowStep.DraftReview;
                    }
                    else
                    {
                        citizenReportErrorMessage = res?.error?.message ?? (isEs ? "Error al generar borrador con modelos Meta." : "Error drafting report with Meta models.");
                        citizenReportStep = CitizenReportWorkflowStep.FormInput;
                    }
                },
                err =>
                {
                    citizenReportErrorMessage = err;
                    citizenReportStep = CitizenReportWorkflowStep.FormInput;
                }
            );
        }

        private void DrawCitizenReportAnalyzing(bool isEs)
        {
            GUILayout.Space(30);
            GUIStyle boxStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.3f, 0.95f, 0.9f) }
            };

            string title = isEs ? "[...] Formulando Borrador de Reporte Ciudadano" : "[...] Formulating Citizen Report Draft";
            GUILayout.Box(title, boxStyle, GUILayout.Height(36));

            GUILayout.Space(10);
            GUILayout.Label(isEs ? "• Modelo de Lenguaje: Meta Muse Spark 1.3 (Estructuración y categorización)..." : "• Language Model: Meta Muse Spark 1.3 (Structuring & categorization)...", GetSubheadingStyle());
            if (selectedImageBase64 != null && externalAiConsent)
            {
                GUILayout.Label(isEs ? "• Modelo Visual: Meta SAM 3.1 (Segmentación visual dinámica de la afectación)..." : "• Visual Model: Meta SAM 3.1 (Dynamic visual segmentation of issue)...", GetSubheadingStyle());
            }
            else if (selectedImageBase64 != null)
            {
                GUILayout.Label(isEs ? "• Evidencia: Resguardo fotográfico local (sin inferencia externa por configuración de privacidad)..." : "• Evidence: Local photo archive (no external inference per privacy consent)...", GetSubheadingStyle());
            }
            GUILayout.Label(isEs ? "• Autoridad de Dominio: MyVirtualCommunity World Core..." : "• Domain Authority: MyVirtualCommunity World Core...", GetSubheadingStyle());

            GUILayout.Space(15);
            GUILayout.Label(isEs ? "Por favor espere unos momentos mientras se formula el borrador..." : "Please wait a moment while the draft is formulated...", GetMutedStyle());
        }

        private void DrawCitizenReportDraftReview(bool isEs)
        {
            if (currentReportDraft == null)
            {
                citizenReportStep = CitizenReportWorkflowStep.FormInput;
                return;
            }

            GUILayout.Label(isEs ? "[Borrador] Revisión del Borrador del Reporte Ciudadano" : "[Draft] Citizen Report Draft Review", GetModalSubtitleStyle());
            GUILayout.Space(4);

            // Non-emergency alert if detected
            if (currentReportDraft.nonEmergencyAssessment != null && currentReportDraft.nonEmergencyAssessment.isEmergency)
            {
                GUIStyle alertStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    normal = { textColor = new Color(1f, 0.3f, 0.3f) }
                };
                string emMsg = isEs ? currentReportDraft.nonEmergencyAssessment.emergencyNoticeEs : currentReportDraft.nonEmergencyAssessment.emergencyNoticeEn;
                GUILayout.Box($"[ALERTA] {emMsg}", alertStyle, GUILayout.Height(40));
                GUILayout.Space(4);
            }

            GUILayout.BeginHorizontal();

            // Left Column: Visual Evidence or Text-only status
            GUILayout.BeginVertical(GUILayout.Width(280));
            GUILayout.Label(isEs ? "Evidencia y Análisis Visual:" : "Evidence & Visual Analysis:", GetSubheadingStyle());

            if (selectedImagePreview != null)
            {
                Rect thumbRect = GUILayoutUtility.GetRect(260, 140, GUILayout.Width(260), GUILayout.Height(140));

                // Clickable thumbnail button (Objective A)
                if (GUI.Button(thumbRect, GUIContent.none, GUIStyle.none))
                {
                    OpenEnlargedImageViewer();
                }

                // Base photograph
                GUI.DrawTexture(thumbRect, selectedImagePreview, ScaleMode.ScaleToFit);

                // SAM 3.1 mask overlay or bounding boxes on thumbnail
                if (segmentationOverlayTexture != null && currentReportDraft.visualAnalysis != null && currentReportDraft.visualAnalysis.hasAuthenticMasks)
                {
                    GUI.DrawTexture(thumbRect, segmentationOverlayTexture, ScaleMode.ScaleToFit, true);
                }
                else if (currentReportDraft.visualAnalysis != null && currentReportDraft.visualAnalysis.boxes != null && currentReportDraft.visualAnalysis.boxes.Length > 0)
                {
                    var va = currentReportDraft.visualAnalysis;
                    for (int i = 0; i < va.boxes.Length; i++)
                    {
                        var b = va.boxes[i];
                        float bx = thumbRect.x + b.xmin * thumbRect.width;
                        float by = thumbRect.y + b.ymin * thumbRect.height;
                        float bw = (b.xmax - b.xmin) * thumbRect.width;
                        float bh = (b.ymax - b.ymin) * thumbRect.height;

                        Color bColor = Color.red;
                        if (va.objects != null && i < va.objects.Length && !string.IsNullOrEmpty(va.objects[i].colorHex))
                        {
                            ColorUtility.TryParseHtmlString(va.objects[i].colorHex, out bColor);
                        }

                        GUIStyle boxOutline = new GUIStyle(GUI.skin.box);
                        boxOutline.normal.textColor = bColor;
                        GUI.color = bColor;
                        string boxLabel = b.label ?? (isEs ? "región" : "region");
                        if (b.confidence > 0.01f)
                        {
                            boxLabel += $" ({(b.confidence * 100f):F0}%)";
                        }
                        GUI.Box(new Rect(bx, by, bw, bh), boxLabel, boxOutline);
                        GUI.color = Color.white;
                    }
                }

                // Click hint pill overlay across bottom of thumbnail
                GUIStyle thumbHintStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.9f, 0.95f, 1f) }
                };
                GUI.Box(new Rect(thumbRect.x + 4, thumbRect.y + thumbRect.height - 22, thumbRect.width - 8, 20),
                    isEs ? "[Zoom] Clic en la imagen para ampliar inspección" : "[Zoom] Click image to enlarge & inspect", thumbHintStyle);

                GUILayout.Space(4);

                // Detailed inspection button below thumbnail
                GUI.color = new Color(0.3f, 0.95f, 0.85f);
                if (GUILayout.Button(isEs ? "[Inspección] Inspección Visual de Segmentación" : "[Inspect] Visual Segmentation Inspection", GUILayout.Width(260), GUILayout.Height(24)))
                {
                    OpenEnlargedImageViewer();
                }
                GUI.color = Color.white;
            }
            else
            {
                GUIStyle noPhotoBox = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 11,
                    normal = { textColor = new Color(0.7f, 0.8f, 0.9f) }
                };
                GUILayout.Box(isEs ? "[Info] Reporte sin fotografía adjunta\n(Válido para registro y canalización simulada)" : "[Info] Report without attached photo\n(Valid for simulated registration & routing)", noPhotoBox, GUILayout.Height(100));
            }

            string provider = currentReportDraft.visualAnalysis != null ? currentReportDraft.visualAnalysis.provider : "none";
            string badgeText;
            Color badgeColor;

            if (provider == "sam-3.1-live-api")
            {
                badgeText = isEs ? "SAM 3.1 — INFERENCIA EN VIVO COMPLETADA" : "SAM 3.1 — LIVE INFERENCE COMPLETED";
                badgeColor = new Color(0.25f, 0.95f, 0.45f);
            }
            else if (provider == "sam-3.1-local-mock")
            {
                badgeText = isEs ? "SAM 3.1 — VISTA PREVIA SIMULADA (MOCK LOCAL)" : "SAM 3.1 — SIMULATED MOCK PREVIEW";
                badgeColor = new Color(1.0f, 0.85f, 0.2f);
            }
            else if (provider == "not-authorized")
            {
                badgeText = isEs ? "PRIVACIDAD — ANÁLISIS IA NO AUTORIZADO" : "PRIVACY — AI ANALYSIS NOT AUTHORIZED";
                badgeColor = new Color(0.4f, 0.85f, 1f);
            }
            else
            {
                badgeText = isEs ? "ANÁLISIS VISUAL OMITIDO / NO APLICA" : "VISUAL ANALYSIS OMITTED / N/A";
                badgeColor = new Color(0.75f, 0.75f, 0.75f);
            }

            GUIStyle statusStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = badgeColor }
            };
            GUILayout.Box(badgeText, statusStyle, GUILayout.Height(22));

            string samNotes = currentReportDraft.visualAnalysis?.maskSummary ?? "";
            if (!string.IsNullOrEmpty(samNotes))
            {
                GUILayout.Label(samNotes, GetMutedStyle());
            }

            GUILayout.EndVertical();

            GUILayout.Space(10);

            // Right Column: Muse Spark 1.3 & World Core Formatted Report
            GUILayout.BeginVertical();
            GUILayout.Label(isEs ? "Estructuración y Canalización (Muse Spark 1.3):" : "Structured Routing (Muse Spark 1.3):", GetSubheadingStyle());

            var spark = currentReportDraft.structuredInterpretation;
            if (spark != null)
            {
                GUILayout.Label($"<b>{ (isEs ? "Resumen:" : "Summary:") }</b> {spark.summary}", GetSubheadingStyle());

                // Category selector chip to allow override before final confirmation
                GUILayout.BeginHorizontal();
                GUILayout.Label($"<b>{ (isEs ? "Categoría Confirmada:" : "Confirmed Category:") }</b>", GetMutedStyle(), GUILayout.Width(140));
                string catName = isEs ? CategoryNamesEs[selectedCategoryIndex] : CategoryNamesEn[selectedCategoryIndex];
                GUILayout.Label($"<color=#55eeff>{catName}</color>", GetSubheadingStyle());
                GUILayout.EndHorizontal();

                GUILayout.Label($"<b>{ (isEs ? "Área de Responsabilidad Simulada (Recomendación):" : "Simulated Area of Responsibility (Recommendation):") }</b>\n<color=#ffdd66>{currentReportDraft.simulatedDestination}</color>", GetSubheadingStyle());

                // Location & Geographic Coverage Badge
                string coverageStatus = currentReportDraft.location != null ? currentReportDraft.location.coverageStatus : "UNRESOLVED";
                string coverageBadge = (coverageStatus == "IN_DEMO_CORRIDOR")
                    ? (isEs ? "[DENTRO DEL CORREDOR DEMO — COORDENADAS VERIFICADAS]" : "[IN DEMO CORRIDOR — VERIFIED COORDS]")
                    : (isEs ? "[FUERA DE COBERTURA DEMO — REGISTRO DESCRIPTIVO]" : "[OUTSIDE DEMO COVERAGE — DESCRIPTIVE ENTRY]");
                Color covColor = (coverageStatus == "IN_DEMO_CORRIDOR") ? new Color(0.3f, 0.95f, 0.5f) : new Color(1f, 0.8f, 0.3f);

                GUILayout.Label($"<b>{ (isEs ? "Ubicación:" : "Location:") }</b> {currentReportDraft.location?.description}", GetMutedStyle());
                GUIStyle covStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, normal = { textColor = covColor } };
                GUILayout.Label(coverageBadge, covStyle);

                // Intake Representative
                string repName = currentReportDraft.reportingRepresentative?.name ?? "Lic. Patricia Morales";
                string repRole = currentReportDraft.reportingRepresentative?.role ?? "Enlace de Atención Ciudadana";
                GUILayout.Label($"<b>{ (isEs ? "Canal de Recepción:" : "Intake Channel:") }</b> {repName} ({repRole})", GetMutedStyle());

                if (spark.missingInformation != null && spark.missingInformation.Length > 0)
                {
                    GUILayout.Label($"<b>{ (isEs ? "Observación técnica:" : "Technical note:") }</b> {string.Join(", ", spark.missingInformation)}", GetMutedStyle());
                }
            }
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

            GUILayout.Space(6);

            // Mandatory Simulation Notice Box
            GUIStyle noticeBoxStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 10,
                fontStyle = FontStyle.Italic,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(1f, 0.85f, 0.3f) }
            };
            GUILayout.Box(currentReportDraft.simulationNotice, noticeBoxStyle, GUILayout.Height(30));

            GUILayout.Space(6);

            // Action Buttons: Edit or Confirm
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(isEs ? "<- Modificar Datos" : "<- Edit Details", GUILayout.Width(160), GUILayout.Height(32)))
            {
                CloseEnlargedImageViewer();
                citizenReportStep = CitizenReportWorkflowStep.FormInput;
            }

            GUILayout.FlexibleSpace();

            GUI.color = new Color(0.2f, 0.9f, 0.4f);
            if (GUILayout.Button(isEs ? "[OK] Confirmar y Registrar en World Core" : "[OK] Confirm and Register in World Core", GUILayout.Width(330), GUILayout.Height(32)))
            {
                CloseEnlargedImageViewer();
                TriggerReportSubmission(isEs);
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();
        }

        private void TriggerReportSubmission(bool isEs)
        {
            if (currentReportDraft == null) return;

            citizenReportErrorMessage = null;
            isRequestPending = true;

            var subReq = new CitizenReportSubmitRequestDto
            {
                draftId = currentReportDraft.draftId,
                confirmedByPlayer = true, // Authoritative player confirmation required by World Core!
                confirmedCategory = CategoryIds[selectedCategoryIndex]
            };

            EnsureApiClient();
            apiClient.SubmitCitizenReport(subReq,
                res =>
                {
                    isRequestPending = false;
                    if (res != null && res.success && res.receipt != null)
                    {
                        currentReportReceipt = res.receipt;
                        citizenReportStep = CitizenReportWorkflowStep.ReceiptSuccess;
                    }
                    else
                    {
                        citizenReportErrorMessage = res?.error?.message ?? (isEs ? "Error al registrar reporte en World Core." : "Error submitting report to World Core.");
                    }
                },
                err =>
                {
                    isRequestPending = false;
                    citizenReportErrorMessage = err;
                }
            );
        }

        private void DrawCitizenReportReceiptSuccess(bool isEs)
        {
            if (currentReportReceipt == null)
            {
                citizenReportStep = CitizenReportWorkflowStep.FormInput;
                return;
            }

            GUIStyle receiptHeaderStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.3f, 0.95f, 0.5f) }
            };
            GUILayout.Box(isEs ? "[COMPROBANTE] Reporte Ciudadano (Demostración Simulada)" : "[RECEIPT] Citizen Report Receipt (Simulated Demonstration)", receiptHeaderStyle, GUILayout.Height(30));

            GUILayout.Space(8);

            // Receipt Box
            GUIStyle cardBox = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(14, 14, 10, 10),
                alignment = TextAnchor.UpperLeft
            };

            GUILayout.BeginVertical(cardBox);
            GUILayout.Label($"<b>{ (isEs ? "Folio de Registro:" : "Report Folio ID:") }</b> <size=15><color=#44ffbb>{currentReportReceipt.reportId}</color></size>", GetSubheadingStyle());
            GUILayout.Space(3);
            GUILayout.Label($"<b>{ (isEs ? "Categoría Confirmada:" : "Confirmed Category:") }</b> {currentReportReceipt.category}", GetSubheadingStyle());

            string locText = currentReportReceipt.location;
            if (!string.IsNullOrEmpty(currentReportReceipt.locationCoverage))
            {
                locText += $" <color=#ffbb44>[{currentReportReceipt.locationCoverage}]</color>";
            }
            GUILayout.Label($"<b>{ (isEs ? "Ubicación del Incidente:" : "Incident Location:") }</b> {locText}", GetSubheadingStyle());

            if (!string.IsNullOrEmpty(currentReportReceipt.representative))
            {
                GUILayout.Label($"<b>{ (isEs ? "Canal de Atención:" : "Intake Channel:") }</b> {currentReportReceipt.representative}", GetSubheadingStyle());
            }

            GUILayout.Label($"<b>{ (isEs ? "Área de Responsabilidad Simulada (Recomendación):" : "Simulated Area of Responsibility (Recommendation):") }</b> <color=#ffea66>{currentReportReceipt.simulatedDestination}</color>", GetSubheadingStyle());
            GUILayout.Label($"<b>{ (isEs ? "Evidencia Fotográfica:" : "Photographic Evidence:") }</b> {currentReportReceipt.evidenceStatus}", GetMutedStyle());
            GUILayout.Label($"<b>{ (isEs ? "Análisis SAM 3.1:" : "SAM 3.1 Visual Analysis:") }</b> {currentReportReceipt.visualAnalysisStatus}", GetMutedStyle());
            GUILayout.Label($"<b>{ (isEs ? "Estado en World Core:" : "World Core State:") }</b> <color=#55eeff>{currentReportReceipt.lifecycleState}</color> — { (isEs ? "Demostración local (World Core)" : "Local demonstration (World Core)") }", GetSubheadingStyle());
            GUILayout.Label($"<b>{ (isEs ? "Fecha y Hora:" : "Timestamp:") }</b> {currentReportReceipt.createdAt}", GetMutedStyle());
            GUILayout.EndVertical();

            GUILayout.Space(8);

            // Simulation Notice
            GUIStyle noticeBoxStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 10,
                fontStyle = FontStyle.Italic,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(1f, 0.85f, 0.3f) }
            };
            GUILayout.Box(isEs
                ? "Servicio municipal simulado — este reporte queda registrado únicamente dentro de la demostración local MyVirtualCommunity. No se envía a ninguna autoridad gubernamental real."
                : "Simulated municipal service — this report is recorded only inside the local MyVirtualCommunity demonstration. It is not submitted to a real government authority.",
                noticeBoxStyle, GUILayout.Height(32));

            GUILayout.Space(10);

            // Bottom Buttons
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(isEs ? "[+] Registrar Otra Incidencia" : "[+] Register Another Issue", GUILayout.Width(220), GUILayout.Height(32)))
            {
                reportDescriptionInput = "";
                selectedImagePath = null;
                selectedImageFileName = null;
                selectedImageBytes = null;
                selectedImageBase64 = null;
                selectedImageMime = null;
                if (selectedImagePreview != null)
                {
                    Destroy(selectedImagePreview);
                    selectedImagePreview = null;
                }
                currentReportDraft = null;
                currentReportReceipt = null;
                citizenReportStep = CitizenReportWorkflowStep.FormInput;
            }

            GUILayout.FlexibleSpace();

            if (GUILayout.Button(isEs ? "[X] Cerrar [Esc]" : "[X] Close [Esc]", GUILayout.Width(130), GUILayout.Height(32)))
            {
                CloseInteractionModal();
            }
            GUILayout.EndHorizontal();
        }

        #endregion

        #region Objective A: Visual Evidence Inspection & SAM 3.1 Overlay Viewer

        private GUIStyle modalBackdropStyle = null;
        private Texture2D modalBackdropTex = null;
        private GUIStyle darkPlateStyle = null;
        private Texture2D darkPlateTex = null;

        private GUIStyle GetModalBackdropStyle()
        {
            if (modalBackdropStyle == null)
            {
                modalBackdropStyle = new GUIStyle();
                modalBackdropTex = new Texture2D(1, 1);
                modalBackdropTex.SetPixel(0, 0, new Color(10f / 255f, 14f / 255f, 22f / 255f, 0.72f)); // rgba(10, 14, 22, 0.72)
                modalBackdropTex.Apply();
                modalBackdropStyle.normal.background = modalBackdropTex;
            }
            return modalBackdropStyle;
        }

        private void DrawModalScrim()
        {
            GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none, GetModalBackdropStyle());
        }

        private GUIStyle GetDarkPlateStyle()
        {
            if (darkPlateStyle == null)
            {
                darkPlateStyle = new GUIStyle(GUI.skin.box);
                if (darkPlateTex == null)
                {
                    darkPlateTex = new Texture2D(1, 1);
                    darkPlateTex.SetPixel(0, 0, new Color(0.04f, 0.06f, 0.09f, 0.95f));
                    darkPlateTex.Apply();
                }
                darkPlateStyle.normal.background = darkPlateTex;
            }
            return darkPlateStyle;
        }

        private void OpenEnlargedImageViewer()
        {
            if (selectedImagePreview == null) return;
            EnsureOverlayTextureLoaded();
            isEnlargedPhotoViewerOpen = true;
        }

        private void EnsureOverlayTextureLoaded()
        {
            string overlayBase64 = currentReportDraft?.visualAnalysis?.overlayPngBase64;
            if (!string.IsNullOrEmpty(overlayBase64))
            {
                if (segmentationOverlayTexture == null || loadedOverlayBase64 != overlayBase64)
                {
                    DestroyOverlayTexture();
                    try
                    {
                        byte[] overlayBytes = Convert.FromBase64String(overlayBase64);
                        segmentationOverlayTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        segmentationOverlayTexture.LoadImage(overlayBytes);
                        loadedOverlayBase64 = overlayBase64;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[SAM 3.1] Error decoding mask overlay texture: " + ex.Message);
                        segmentationOverlayTexture = null;
                        loadedOverlayBase64 = null;
                    }
                }
            }
            else
            {
                DestroyOverlayTexture();
            }
        }

        private void DrawEnlargedPhotoViewerModal(bool isEs)
        {
            if (!isEnlargedPhotoViewerOpen || selectedImagePreview == null) return;

            // Window Dimensions (responsive, max 960x680)
            float vw = Mathf.Min(Screen.width - 40f, 960f);
            float vh = Mathf.Min(Screen.height - 40f, 680f);
            float vx = (Screen.width - vw) * 0.5f;
            float vy = (Screen.height - vh) * 0.5f;

            Rect windowRect = new Rect(vx, vy, vw, vh);
            GUI.Box(windowRect, GUIContent.none, GetOpaqueCardStyle());

            GUILayout.BeginArea(new Rect(vx + 16, vy + 12, vw - 32, vh - 24));

            // Header: Title & Close Button
            GUILayout.BeginHorizontal();
            GUILayout.Label(isEs ? "[SAM 3.1] Inspección Visual de Evidencia · Segmentación SAM 3.1" : "[SAM 3.1] Visual Evidence Inspection · SAM 3.1 Segmentation", GetModalTitleStyle());
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(isEs ? "[X] Cerrar [Esc]" : "[X] Close [Esc]", GUILayout.Width(110), GUILayout.Height(24)))
            {
                CloseEnlargedImageViewer();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);

            // Row 1: Clean Segmented Display Mode Selector (Task A3)
            GUILayout.BeginHorizontal();
            GUILayout.Label(isEs ? "Modo de Vista:" : "Display Mode:", GetSubheadingStyle(), GUILayout.Width(115));

            bool modeOrig = (photoViewerDisplayMode == 0);
            bool modeMask = (photoViewerDisplayMode == 1);
            bool modeComb = (photoViewerDisplayMode == 2);

            GUI.color = modeOrig ? new Color(0.25f, 0.95f, 0.85f) : Color.white;
            if (GUILayout.Button(isEs ? "1. Foto Original" : "1. Original Photo", GUILayout.Height(24)))
            {
                photoViewerDisplayMode = 0;
            }

            GUI.color = modeMask ? new Color(0.25f, 0.95f, 0.85f) : Color.white;
            if (GUILayout.Button(isEs ? "2. Máscara SAM 3.1 (Solo IA)" : "2. SAM 3.1 Mask (AI Only)", GUILayout.Height(24)))
            {
                photoViewerDisplayMode = 1;
            }

            GUI.color = modeComb ? new Color(0.25f, 0.95f, 0.85f) : Color.white;
            if (GUILayout.Button(isEs ? "3. Vista Combinada (Foto + Máscara)" : "3. Combined (Photo + Mask)", GUILayout.Height(24)))
            {
                photoViewerDisplayMode = 2;
            }
            GUI.color = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(2);

            // Row 2: Dedicated Secondary Control Row for Bounding Boxes (Task A3)
            GUILayout.BeginHorizontal();
            showBoundingBoxesOverlay = GUILayout.Toggle(showBoundingBoxesOverlay, isEs ? " Mostrar Cajas Delimitadoras (Bounding Boxes)" : " Show Bounding Boxes");
            GUILayout.Space(12);
            GUILayout.Label(isEs ? "(Visualiza límites rectangulares y niveles de confianza por región)" : "(Displays bounding rectangular limits & confidence levels per region)", GetMutedStyle());
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Space(4);

            // Status Banner Truth Table (Prompt Section 4.4)
            DrawSegmentationStatusBanner(isEs);

            GUILayout.Space(4);

            // Main Display Area (Aspect Ratio Preserved)
            float availableImageHeight = vh - 200f;
            if (availableImageHeight < 180f) availableImageHeight = 180f;

            Rect displayArea = GUILayoutUtility.GetRect(vw - 32, availableImageHeight);

            float imgAspect = (float)selectedImagePreview.width / (float)selectedImagePreview.height;
            float areaAspect = displayArea.width / displayArea.height;
            float drawW, drawH;
            if (imgAspect > areaAspect)
            {
                drawW = displayArea.width;
                drawH = displayArea.width / imgAspect;
            }
            else
            {
                drawH = displayArea.height;
                drawW = displayArea.height * imgAspect;
            }

            float drawX = displayArea.x + (displayArea.width - drawW) * 0.5f;
            float drawY = displayArea.y + (displayArea.height - drawH) * 0.5f;
            Rect targetRect = new Rect(drawX, drawY, drawW, drawH);

            // Dark neutral letterbox backing
            GUI.Box(targetRect, GUIContent.none, GetDarkPlateStyle());

            bool hasMask = (currentReportDraft?.visualAnalysis != null && currentReportDraft.visualAnalysis.hasAuthenticMasks && segmentationOverlayTexture != null);

            if (photoViewerDisplayMode == 0) // Original photo only
            {
                GUI.DrawTexture(targetRect, selectedImagePreview, ScaleMode.StretchToFill);
            }
            else if (photoViewerDisplayMode == 1) // Segmentation mask only
            {
                if (hasMask)
                {
                    GUI.DrawTexture(targetRect, segmentationOverlayTexture, ScaleMode.StretchToFill, true);
                }
                else
                {
                    GUIStyle noMaskMsgStyle = new GUIStyle(GUI.skin.label)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        fontSize = 12,
                        fontStyle = FontStyle.Bold,
                        normal = { textColor = new Color(0.8f, 0.85f, 0.9f) }
                    };
                    GUI.Label(targetRect, isEs ? "Máscara de segmentación por píxeles no disponible para este estado." : "Pixel segmentation mask not available for this state.", noMaskMsgStyle);
                }
            }
            else // Combined (Photo + Mask)
            {
                GUI.DrawTexture(targetRect, selectedImagePreview, ScaleMode.StretchToFill);
                if (hasMask)
                {
                    GUI.DrawTexture(targetRect, segmentationOverlayTexture, ScaleMode.StretchToFill, true);
                }
            }

            // Optional Bounding Boxes with Labels & Confidences
            if (showBoundingBoxesOverlay && currentReportDraft?.visualAnalysis?.boxes != null && currentReportDraft.visualAnalysis.boxes.Length > 0)
            {
                var va = currentReportDraft.visualAnalysis;
                for (int i = 0; i < va.boxes.Length; i++)
                {
                    var b = va.boxes[i];
                    float bx = targetRect.x + b.xmin * targetRect.width;
                    float by = targetRect.y + b.ymin * targetRect.height;
                    float bw = (b.xmax - b.xmin) * targetRect.width;
                    float bh = (b.ymax - b.ymin) * targetRect.height;

                    Color boxColor = Color.cyan;
                    if (va.objects != null && i < va.objects.Length && !string.IsNullOrEmpty(va.objects[i].colorHex))
                    {
                        ColorUtility.TryParseHtmlString(va.objects[i].colorHex, out boxColor);
                    }

                    GUIStyle outlineStyle = new GUIStyle(GUI.skin.box);
                    outlineStyle.normal.textColor = boxColor;
                    GUI.color = boxColor;
                    string label = b.label ?? $"obj_{i}";
                    if (b.confidence > 0.01f)
                    {
                        label += $" ({(b.confidence * 100f):F0}%)";
                    }
                    GUI.Box(new Rect(bx, by, bw, bh), label, outlineStyle);
                    GUI.color = Color.white;
                }
            }

            GUILayout.Space(6);

            // Bottom Legend & Object Inspector
            DrawDetectedObjectsLegend(isEs);

            GUILayout.EndArea();
        }

        private void DrawSegmentationStatusBanner(bool isEs)
        {
            var va = currentReportDraft?.visualAnalysis;
            string bannerText;
            Color bannerColor;

            if (va != null && va.hasAuthenticMasks && segmentationOverlayTexture != null)
            {
                int count = va.objects != null ? va.objects.Length : (va.boxes != null ? va.boxes.Length : 1);
                bannerText = isEs
                    ? $"[OK] Segmentación verificable: {count} región(es) detectada(s) con máscaras de píxeles generadas por SAM 3.1."
                    : $"[OK] Verifiable segmentation: {count} region(s) detected with authentic pixel masks generated by SAM 3.1.";
                bannerColor = new Color(0.25f, 0.95f, 0.45f);
            }
            else if (va != null && va.boxes != null && va.boxes.Length > 0 && !va.hasAuthenticMasks)
            {
                bannerText = isEs
                    ? $"[!] Delimitación por cuadros únicamente: {va.boxes.Length} región(es) detectada(s) sin máscaras de píxeles individuales."
                    : $"[!] Bounding boxes only: {va.boxes.Length} region(s) detected without individual pixel masks.";
                bannerColor = new Color(1.0f, 0.85f, 0.25f);
            }
            else if (va != null && (va.provider == "not-authorized" || (currentReportDraft != null && !currentReportDraft.externalAiProcessingConsent)))
            {
                bannerText = isEs
                    ? "[Privacidad] Análisis visual externo no autorizado por el usuario (evidencia fotográfica preservada localmente sin inferencia externa)."
                    : "[Privacy] External visual analysis not authorized by user (photo preserved locally without external AI inference).";
                bannerColor = new Color(0.4f, 0.85f, 1f);
            }
            else if (va != null && (va.provider.Contains("unavailable") || va.status == "unavailable"))
            {
                bannerText = isEs
                    ? "[!] Servicio no disponible: No se pudo conectar con el modelo SAM 3.1 en este momento."
                    : "[!] Service unavailable: Could not connect to SAM 3.1 model at this time.";
                bannerColor = new Color(1f, 0.55f, 0.35f);
            }
            else if (va != null && va.status == "inconclusive" && (va.boxes == null || va.boxes.Length == 0))
            {
                bannerText = isEs
                    ? "[i] Sin detecciones coincidentes: SAM 3.1 no detectó regiones que correspondan al concepto en esta fotografía."
                    : "[i] Zero matching detections: SAM 3.1 found no candidate regions matching the target concept in this photograph.";
                bannerColor = new Color(0.7f, 0.85f, 0.95f);
            }
            else
            {
                bannerText = isEs
                    ? "[i] Geometría de segmentación no disponible o datos no válidos."
                    : "[i] Segmentation geometry not available or invalid data.";
                bannerColor = new Color(0.75f, 0.75f, 0.75f);
            }

            GUIStyle bStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = bannerColor }
            };
            GUILayout.Box(bannerText, bStyle, GUILayout.Height(26));
        }

        private void DrawDetectedObjectsLegend(bool isEs)
        {
            var va = currentReportDraft?.visualAnalysis;
            if (va == null) return;

            if (va.objects != null && va.objects.Length > 0)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(isEs ? "Regiones Detectadas:" : "Detected Regions:", GetSubheadingStyle(), GUILayout.Width(130));

                for (int i = 0; i < va.objects.Length; i++)
                {
                    var obj = va.objects[i];
                    Color chipCol = Color.cyan;
                    if (!string.IsNullOrEmpty(obj.colorHex))
                    {
                        ColorUtility.TryParseHtmlString(obj.colorHex, out chipCol);
                    }
                    GUI.color = chipCol;
                    string confStr = obj.confidence > 0.01f ? $" ({(obj.confidence * 100f):F0}%)" : "";
                    string chipText = $"[#] {obj.label} [{obj.objectId}{confStr}]";
                    GUILayout.Box(chipText, GUILayout.Height(22));
                    GUI.color = Color.white;
                    GUILayout.Space(6);
                }

                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            else if (va.boxes != null && va.boxes.Length > 0)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(isEs ? "Cajas Delimitadoras:" : "Bounding Boxes:", GetSubheadingStyle(), GUILayout.Width(130));
                for (int i = 0; i < va.boxes.Length; i++)
                {
                    var b = va.boxes[i];
                    GUI.color = new Color(1.0f, 0.85f, 0.25f);
                    string confStr = b.confidence > 0.01f ? $" ({(b.confidence * 100f):F0}%)" : "";
                    string chipText = $"[] {b.label ?? "región"} [{i + 1}{confStr}]";
                    GUILayout.Box(chipText, GUILayout.Height(22));
                    GUI.color = Color.white;
                    GUILayout.Space(6);
                }
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
        }

        private void DrawDiscoveryJournalModal()
        {
            bool isEs = currentLanguage == "es";
            DiscoveryJournalSnapshot snapshot = DiscoveryJournalPresenter.BuildSnapshot(
                PlayerProgressionService.Shared,
                isEs,
                ResolveLiveDoorCodeForJournal);

            discoveryJournalOverlay.Draw(
                snapshot,
                isEs,
                journalOrigin == PrimaryUIState.PauseMenu,
                GetOpaqueCardStyle(),
                GetModalTitleStyle(),
                GetModalSubtitleStyle(),
                GetMutedStyle(),
                CloseDiscoveryJournal);
        }

        private string ResolveLiveDoorCodeForJournal(string doorId)
        {
            if (string.IsNullOrWhiteSpace(doorId)) return null;
            SecretKeypadDoorController[] doors = FindObjectsByType<SecretKeypadDoorController>(FindObjectsSortMode.None);
            for (int i = 0; i < doors.Length; i++)
            {
                if (doors[i] != null && string.Equals(doors[i].doorId, doorId, StringComparison.Ordinal))
                {
                    return doors[i].activeAccessCode;
                }
            }
            return null;
        }

        private void DrawDiscoveryToastHUD()
        {
            bool hasSecondary = !string.IsNullOrEmpty(discoveryToastSecondaryMessage);
            float width = Mathf.Min(440f, Screen.width - 32f);
            float height = hasSecondary ? 72f : 42f;
            float x = Screen.width - width - 16f;
            float y = 48f;

            GUI.Box(new Rect(x, y, width, height), GUIContent.none, GetOpaquePromptStyle());
            GUIStyle toastStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true,
                normal = { textColor = new Color(0.42f, 0.94f, 0.88f) }
            };
            if (!hasSecondary)
            {
                GUI.Label(new Rect(x + 12f, y + 4f, width - 24f, height - 8f), discoveryToastMessage, toastStyle);
            }
            else
            {
                GUI.Label(new Rect(x + 12f, y + 4f, width - 24f, 30f), discoveryToastMessage, toastStyle);
                GUIStyle secondStyle = new GUIStyle(toastStyle)
                {
                    normal = { textColor = new Color(0.98f, 0.86f, 0.36f) }
                };
                GUI.Label(new Rect(x + 12f, y + 34f, width - 24f, 32f), discoveryToastSecondaryMessage, secondStyle);
            }
        }

        private void OnDestroy()
        {
            if (subscribedProgressionService != null)
            {
                subscribedProgressionService.OnNewDiscoveryRecorded -= HandleNewDiscoveryRecorded;
                subscribedProgressionService = null;
            }
            discoveryJournalOverlay.Dispose();
            FlushLocalProgressionOnExit();
            DestroyOverlayTexture();
            if (modalBackdropTex != null)
            {
                Destroy(modalBackdropTex);
                modalBackdropTex = null;
            }
            if (darkPlateTex != null)
            {
                Destroy(darkPlateTex);
                darkPlateTex = null;
            }
            if (selectedImagePreview != null)
            {
                Destroy(selectedImagePreview);
                selectedImagePreview = null;
            }
            if (userBubbleTex != null)
            {
                Destroy(userBubbleTex);
                userBubbleTex = null;
            }
            if (npcBubbleTex != null)
            {
                Destroy(npcBubbleTex);
                npcBubbleTex = null;
            }
            if (chatFrameTex != null)
            {
                Destroy(chatFrameTex);
                chatFrameTex = null;
            }
            if (tableCardTex != null)
            {
                Destroy(tableCardTex);
                tableCardTex = null;
            }
            if (navCardTex != null)
            {
                Destroy(navCardTex);
                navCardTex = null;
            }
            foreach (var kvp in comicBubbleTexCache)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            comicBubbleTexCache.Clear();
            comicBubbleStyleCache.Clear();
            foreach (var kvp in comicTailTexCache)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            comicTailTexCache.Clear();
            foreach (var kvp in comicDotTexCache)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            comicDotTexCache.Clear();
            CleanupFideicomisoCameraEasterEggResources();
            CleanupAerialCameraResources();
        }

        #region Secret Fideicomiso Surveillance Camera Easter Egg (Paso del Norte - Vista Sur -> YouTube Live)

        private bool WasTogglePipCursorKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && (Keyboard.current.cKey.wasPressedThisFrame || Keyboard.current.tabKey.wasPressedThisFrame))
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.Tab)) return true;
            }
            catch { }
#endif
            return false;
        }

        private bool IsMouseInsideFideicomisoPipWindow()
        {
            Vector2 mousePos = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                mousePos = Mouse.current.position.ReadValue();
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (mousePos == Vector2.zero)
            {
                try { mousePos = Input.mousePosition; } catch { }
            }
#endif
            Vector2 guiPos = new Vector2(mousePos.x, Screen.height - mousePos.y);
            return fideicomisoPipWindowRect.Contains(guiPos);
        }

        private bool TryTriggerFideicomisoCameraEasterEggClick()
        {
            if (playerCamera == null) return false;
            Camera cam = playerCamera.GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
            if (cam == null) return false;

            Ray ray;
            if (isCursorLocked)
            {
                ray = new Ray(cam.transform.position, cam.transform.forward);
            }
            else
            {
                // If cursor is unlocked and clicking inside the open PiP window, let OnGUI handle the button click
                if (isFideicomisoCameraPipOpen && IsMouseInsideFideicomisoPipWindow())
                {
                    return false;
                }
                Vector2 mousePos = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
                if (Mouse.current != null) mousePos = Mouse.current.position.ReadValue();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
                if (mousePos == Vector2.zero)
                {
                    try { mousePos = Input.mousePosition; } catch { }
                }
#endif
                ray = cam.ScreenPointToRay(mousePos);
            }

            // Use RaycastAll (75m range, including trigger colliders) so nothing blocks clicking the facade cameras
            RaycastHit[] hits = Physics.RaycastAll(ray, 75.0f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            if (hits != null && hits.Length > 0)
            {
                for (int i = 0; i < hits.Length; i++)
                {
                    Transform t = hits[i].transform;
                    while (t != null)
                    {
                        for (int feedIdx = 0; feedIdx < FideicomisoCameraFeeds.Length; feedIdx++)
                        {
                            if (t.name == FideicomisoCameraFeeds[feedIdx].ObjectName)
                            {
                                OpenFideicomisoCameraEasterEgg(feedIdx);
                                return true;
                            }
                        }
                        t = t.parent;
                    }
                }
            }

            // Generous angular fallback: select whichever camera the player is aiming closest to within 2.4 degrees and 65m
            int bestFeedIdx = -1;
            float bestAngle = 2.4f;
            for (int feedIdx = 0; feedIdx < FideicomisoCameraFeeds.Length; feedIdx++)
            {
                Vector3 toCam = FideicomisoCameraFeeds[feedIdx].TriggerWorldPos - ray.origin;
                float dist = toCam.magnitude;
                if (dist <= 65.0f && dist > 0.01f)
                {
                    float angle = Vector3.Angle(ray.direction, toCam / dist);
                    if (angle <= bestAngle)
                    {
                        bestAngle = angle;
                        bestFeedIdx = feedIdx;
                    }
                }
            }
            if (bestFeedIdx >= 0)
            {
                OpenFideicomisoCameraEasterEgg(bestFeedIdx);
                return true;
            }

            return false;
        }

        public void OpenFideicomisoCameraEasterEgg()
        {
            OpenFideicomisoCameraEasterEgg(0);
        }

        public void OpenFideicomisoCameraEasterEgg(int feedIndex)
        {
            if (feedIndex < 0 || feedIndex >= FideicomisoCameraFeeds.Length) feedIndex = 0;
            activeFideicomisoFeedIndex = feedIndex;
            isFideicomisoCameraPipOpen = true;
            EnsureFideicomisoCctvCameraAndProxy();
            if (fideicomisoYoutubeThumbTexByFeed[feedIndex] == null && !isFetchingFideicomisoYoutubeThumbByFeed[feedIndex])
            {
                StartCoroutine(FetchFideicomisoYoutubeThumbnailCoroutine(feedIndex));
            }
            // Unlock cursor immediately so the player can click [Expandir en YouTube] or toggle modes
            LockCursor(false);
        }

        public void CloseFideicomisoCameraEasterEgg()
        {
            isFideicomisoCameraPipOpen = false;
            if (fideicomisoCctvCamera != null)
            {
                fideicomisoCctvCamera.enabled = false;
            }
            if (playerSelfCctvProxy != null)
            {
                playerSelfCctvProxy.SetActive(false);
            }
            LockCursor(true);
        }

        private void EnsureFideicomisoCctvCameraAndProxy()
        {
            if (fideicomisoCctvRenderTexture == null)
            {
                fideicomisoCctvRenderTexture = new RenderTexture(512, 288, 16, RenderTextureFormat.ARGB32);
                fideicomisoCctvRenderTexture.name = "Fideicomiso_CCTV_VistaSur_RT";
                fideicomisoCctvRenderTexture.Create();
            }

            FideicomisoCameraFeedConfig activeFeed = FideicomisoCameraFeeds[activeFideicomisoFeedIndex];
            if (fideicomisoCctvCamera == null)
            {
                GameObject cctvGo = new GameObject("Fideicomiso_CCTV_LiveCamera_Runtime");
                fideicomisoCctvCamera = cctvGo.AddComponent<Camera>();
                fideicomisoCctvCamera.nearClipPlane = 0.25f;
                fideicomisoCctvCamera.farClipPlane = 320f;
                fideicomisoCctvCamera.targetTexture = fideicomisoCctvRenderTexture;

                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    fideicomisoCctvCamera.clearFlags = mainCam.clearFlags;
                    fideicomisoCctvCamera.backgroundColor = mainCam.backgroundColor;
                }
            }
            fideicomisoCctvCamera.transform.position = activeFeed.RuntimeCameraPos;
            fideicomisoCctvCamera.transform.rotation = activeFeed.RuntimeCameraRot;
            fideicomisoCctvCamera.fieldOfView = activeFeed.RuntimeCameraFov;
            fideicomisoCctvCamera.enabled = true;

            // Create a visible player avatar proxy so the player can see themselves walking on the CCTV monitor or from aerial view!
            EnsurePlayerSelfAvatarProxy();
            UpdateFideicomisoPlayerSelfAvatarProxy();
        }

        private void EnsurePlayerSelfAvatarProxy()
        {
            if (playerSelfCctvProxy != null) return;

            playerSelfCctvProxy = new GameObject("Player_CCTV_SelfAvatar_Proxy");
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // Torso / Jacket (Cyan/Blue traveler jacket)
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Avatar_Torso";
            body.transform.SetParent(playerSelfCctvProxy.transform);
            body.transform.localPosition = new Vector3(0f, 0.92f, 0f);
            body.transform.localScale = new Vector3(0.52f, 0.58f, 0.42f);
            Destroy(body.GetComponent<Collider>());
            if (litShader != null)
            {
                Material torsoMat = new Material(litShader) { color = new Color(0.12f, 0.52f, 0.88f) };
                body.GetComponent<Renderer>().sharedMaterial = torsoMat;
            }

            // Head
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Avatar_Head";
            head.transform.SetParent(playerSelfCctvProxy.transform);
            head.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            head.transform.localScale = new Vector3(0.36f, 0.36f, 0.36f);
            Destroy(head.GetComponent<Collider>());
            if (litShader != null)
            {
                Material headMat = new Material(litShader) { color = new Color(0.92f, 0.76f, 0.62f) };
                head.GetComponent<Renderer>().sharedMaterial = headMat;
            }

            // Cap / Hair
            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "Avatar_Cap";
            cap.transform.SetParent(playerSelfCctvProxy.transform);
            cap.transform.localPosition = new Vector3(0f, 1.80f, 0.03f);
            cap.transform.localScale = new Vector3(0.38f, 0.05f, 0.42f);
            Destroy(cap.GetComponent<Collider>());
            if (litShader != null)
            {
                Material capMat = new Material(litShader) { color = new Color(0.15f, 0.18f, 0.24f) };
                cap.GetComponent<Renderer>().sharedMaterial = capMat;
            }
        }

        private void UpdateFideicomisoPlayerSelfAvatarProxy()
        {
            if (playerSelfCctvProxy == null) return;
            bool shouldShowAvatar = isFideicomisoCameraPipOpen || currentAerialMode != AerialViewMode.GroundFirstPerson;
            if (!shouldShowAvatar)
            {
                if (playerSelfCctvProxy.activeSelf) playerSelfCctvProxy.SetActive(false);
                return;
            }

            if (currentAerialMode != AerialViewMode.GroundFirstPerson)
            {
                // In aerial drone or satellite mode, place the avatar directly at the player's ground position
                playerSelfCctvProxy.transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
            }
            else
            {
                // Place the avatar slightly behind the first-person camera along horizontal forward so it never clips the player's own view
                Vector3 flatForward = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
                playerSelfCctvProxy.transform.position = transform.position - (flatForward * 0.42f);
            }
            playerSelfCctvProxy.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            if (!playerSelfCctvProxy.activeSelf) playerSelfCctvProxy.SetActive(true);
        }

        private IEnumerator FetchFideicomisoYoutubeThumbnailCoroutine(int feedIndex)
        {
            if (feedIndex < 0 || feedIndex >= FideicomisoCameraFeeds.Length) yield break;
            isFetchingFideicomisoYoutubeThumbByFeed[feedIndex] = true;
            using (UnityWebRequest uwr = UnityWebRequestTexture.GetTexture(FideicomisoCameraFeeds[feedIndex].YoutubeThumbUrl))
            {
                uwr.timeout = 8;
                yield return uwr.SendWebRequest();
                if (uwr.result == UnityWebRequest.Result.Success)
                {
                    fideicomisoYoutubeThumbTexByFeed[feedIndex] = DownloadHandlerTexture.GetContent(uwr);
                }
            }
            isFetchingFideicomisoYoutubeThumbByFeed[feedIndex] = false;
        }

        private void DrawFideicomisoCameraEasterEggPiP()
        {
            int feedIdx = activeFideicomisoFeedIndex;
            FideicomisoCameraFeedConfig activeFeed = FideicomisoCameraFeeds[feedIdx];
            Texture2D activeYoutubeThumb = fideicomisoYoutubeThumbTexByFeed[feedIdx];
            bool isEs = (currentLanguage == "es");
            float winW = 548f;
            float winH = 382f;
            float winX = Screen.width - winW - 18f;
            float winY = Screen.height - winH - 48f;
            fideicomisoPipWindowRect = new Rect(winX, winY, winW, winH);

            Color prevColor = GUI.color;

            // Outer YouTube Dark Mode Card Frame
            GUI.color = new Color(0.06f, 0.07f, 0.09f, 0.97f);
            GUI.DrawTexture(fideicomisoPipWindowRect, Texture2D.whiteTexture);

            // Top Accent Border (YouTube Red)
            GUI.color = new Color(0.92f, 0.12f, 0.16f, 1f);
            GUI.DrawTexture(new Rect(winX, winY, winW, 3f), Texture2D.whiteTexture);
            GUI.color = prevColor;

            // 1. Header Bar (YouTube Live Title + Mode Toggle + Close)
            Rect headerRect = new Rect(winX + 10f, winY + 7f, winW - 20f, 26f);
            GUILayout.BeginArea(headerRect);
            GUILayout.BeginHorizontal();

            // Blinking LIVE badge
            bool blinkOn = (Mathf.FloorToInt(Time.unscaledTime * 2.0f) % 2) == 0;
            GUIStyle liveBadgeStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            GUI.color = blinkOn ? new Color(0.92f, 0.12f, 0.15f, 1f) : new Color(0.68f, 0.10f, 0.12f, 1f);
            GUILayout.Box(isEs ? "● EN VIVO" : "● LIVE", liveBadgeStyle, GUILayout.Width(68f), GUILayout.Height(22f));
            GUI.color = prevColor;

            GUILayout.Space(6f);

            GUIStyle headerTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.95f, 0.97f, 1f) }
            };
            GUILayout.Label("Fideicomiso de Puentes Fronterizos — Paso del Norte", headerTitleStyle);

            GUILayout.FlexibleSpace();

            // Close Button [X]
            GUIStyle closeBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.85f, 0.85f) }
            };
            if (GUILayout.Button("✕", closeBtnStyle, GUILayout.Width(28f), GUILayout.Height(22f)))
            {
                CloseFideicomisoCameraEasterEgg();
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
                return;
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            // 2. Video Viewport Area (16:9 ratio: 528 x 297)
            Rect videoRect = new Rect(winX + 10f, winY + 36f, 528f, 297f);
            GUI.color = Color.black;
            GUI.DrawTexture(videoRect, Texture2D.whiteTexture);
            GUI.color = prevColor;

            if (!fideicomisoPipShowRealYoutubeThumb && fideicomisoCctvRenderTexture != null)
            {
                // Draw Live 3D CCTV RenderTexture
                GUI.DrawTexture(videoRect, fideicomisoCctvRenderTexture, ScaleMode.StretchToFill, false);
            }
            else if (activeYoutubeThumb != null)
            {
                // Draw Real YouTube Live Stream Thumbnail fetched from i.ytimg.com
                GUI.DrawTexture(videoRect, activeYoutubeThumb, ScaleMode.ScaleAndCrop, false);
            }
            else
            {
                // Fallback to CCTV RenderTexture while fetching
                if (fideicomisoCctvRenderTexture != null)
                {
                    GUI.DrawTexture(videoRect, fideicomisoCctvRenderTexture, ScaleMode.StretchToFill, false);
                }
            }

            // 3. Authentic Fideicomiso de Puentes Fronterizos OSD Overlays on top of the video feed!
            if (!fideicomisoPipShowRealYoutubeThumb)
            {
                // Top-Left Black OSD Timestamp & Camera Name (matching real photo)
                string nowTimestamp = DateTime.Now.ToString("dd/MM/yyyy hh:mm:ss tt");
                Rect osdTopLeft1 = new Rect(videoRect.x + 4f, videoRect.y + 4f, 188f, 18f);
                Rect osdTopLeft2 = new Rect(videoRect.x + 4f, videoRect.y + 22f, 214f, 18f);
                GUI.color = new Color(0f, 0f, 0f, 0.86f);
                GUI.DrawTexture(osdTopLeft1, Texture2D.whiteTexture);
                GUI.DrawTexture(osdTopLeft2, Texture2D.whiteTexture);
                GUI.color = prevColor;

                GUIStyle osdMonoStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    normal = { textColor = new Color(0.96f, 0.96f, 0.96f) }
                };
                GUI.Label(new Rect(osdTopLeft1.x + 4f, osdTopLeft1.y, osdTopLeft1.width - 6f, osdTopLeft1.height), nowTimestamp, osdMonoStyle);
                GUI.Label(new Rect(osdTopLeft2.x + 4f, osdTopLeft2.y, osdTopLeft2.width - 6f, osdTopLeft2.height), activeFeed.OsdCameraName, osdMonoStyle);

                // Top-Right Black Banner: "DESCARGA LA APP PUENTES FRONTERIZOS"
                Rect osdTopRight = new Rect(videoRect.xMax - 246f, videoRect.y + 4f, 242f, 18f);
                GUI.color = new Color(0f, 0f, 0f, 0.86f);
                GUI.DrawTexture(osdTopRight, Texture2D.whiteTexture);
                GUI.color = prevColor;

                GUIStyle osdRightStyle = new GUIStyle(osdMonoStyle)
                {
                    fontSize = 10,
                    alignment = TextAnchor.MiddleCenter
                };
                GUI.Label(osdTopRight, "DESCARGA LA APP PUENTES FRONTERIZOS", osdRightStyle);

                // Left Blue Weather Card (AccuWeather 13 °C Replica from photograph)
                Rect weatherRect = new Rect(videoRect.x + 4f, videoRect.y + 44f, 108f, 92f);
                GUI.color = new Color(0.14f, 0.24f, 0.56f, 0.90f);
                GUI.DrawTexture(weatherRect, Texture2D.whiteTexture);
                GUI.color = prevColor;

                GUIStyle weatherSmall = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 9,
                    normal = { textColor = new Color(0.88f, 0.93f, 1f) }
                };
                GUIStyle weatherBig = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.white }
                };
                GUI.Label(new Rect(weatherRect.x + 6f, weatherRect.y + 3f, 98f, 14f), "Clima    Cd. Juárez", weatherSmall);
                GUI.Label(new Rect(weatherRect.x + 6f, weatherRect.y + 18f, 98f, 22f), "☁ 13 °C", weatherBig);
                GUI.Label(new Rect(weatherRect.x + 6f, weatherRect.y + 40f, 98f, 14f), "Sensación: 13.2 °C", weatherSmall);
                GUI.Label(new Rect(weatherRect.x + 6f, weatherRect.y + 54f, 98f, 14f), "Parcialmente nublado", weatherSmall);
                GUI.Label(new Rect(weatherRect.x + 6f, weatherRect.y + 72f, 98f, 14f), "☀ AccuWeather", weatherSmall);

                // Subtle Bottom-Left Self-Mirror Hint inside video
                Rect mirrorHintRect = new Rect(videoRect.x + 6f, videoRect.yMax - 24f, 340f, 18f);
                GUI.color = new Color(0f, 0f, 0f, 0.68f);
                GUI.DrawTexture(mirrorHintRect, Texture2D.whiteTexture);
                GUI.color = prevColor;
                GUIStyle mirrorHintStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Italic,
                    normal = { textColor = new Color(0.55f, 0.95f, 1f) }
                };
                GUI.Label(
                    new Rect(mirrorHintRect.x + 5f, mirrorHintRect.y, mirrorHintRect.width - 8f, mirrorHintRect.height),
                    isEs ? activeFeed.MirrorHintEs : activeFeed.MirrorHintEn,
                    mirrorHintStyle);
            }
            else
            {
                // Real YouTube Thumbnail Overlay badge
                Rect realBadgeRect = new Rect(videoRect.x + 8f, videoRect.yMax - 28f, 360f, 22f);
                GUI.color = new Color(0f, 0f, 0f, 0.80f);
                GUI.DrawTexture(realBadgeRect, Texture2D.whiteTexture);
                GUI.color = prevColor;
                GUIStyle realBadgeStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(1f, 0.92f, 0.45f) }
                };
                GUI.Label(
                    new Rect(realBadgeRect.x + 6f, realBadgeRect.y + 2f, realBadgeRect.width - 10f, 18f),
                    isEs ? $"🌐 Captura Real YouTube Live ({activeFeed.YoutubeShortLabel})" : $"🌐 Real YouTube Live Snapshot ({activeFeed.YoutubeShortLabel})",
                    realBadgeStyle);
            }

            // YouTube Red Scrubbing Line at bottom of video frame
            GUI.color = new Color(0.95f, 0.12f, 0.16f, 1f);
            GUI.DrawTexture(new Rect(videoRect.x, videoRect.yMax - 3f, videoRect.width, 3f), Texture2D.whiteTexture);
            GUI.color = prevColor;

            // 4. Bottom Action Controls Bar (Mode Switch + Direct YouTube Redirect Button)
            Rect footerRect = new Rect(winX + 10f, winY + 340f, winW - 20f, 34f);
            GUILayout.BeginArea(footerRect);
            GUILayout.BeginHorizontal();

            // Toggle between Live 3D CCTV Mirror and Real YouTube Stream Thumbnail
            string toggleModeLabel = fideicomisoPipShowRealYoutubeThumb
                ? (isEs ? "🎥 Ver Espejo Virtual 3D" : "🎥 Switch to 3D CCTV")
                : (isEs ? "🌐 Ver Miniatura Real YT" : "🌐 Real YouTube Preview");

            if (GUILayout.Button(toggleModeLabel, GUILayout.Width(175f), GUILayout.Height(28f)))
            {
                fideicomisoPipShowRealYoutubeThumb = !fideicomisoPipShowRealYoutubeThumb;
                if (fideicomisoPipShowRealYoutubeThumb && fideicomisoYoutubeThumbTexByFeed[feedIdx] == null && !isFetchingFideicomisoYoutubeThumbByFeed[feedIdx])
                {
                    StartCoroutine(FetchFideicomisoYoutubeThumbnailCoroutine(feedIdx));
                }
            }

            GUILayout.Space(6f);

            // Hint for cursor toggle [C]
            GUIStyle cursorHintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.72f, 0.78f, 0.86f) }
            };
            GUILayout.Label(isEs ? "[C/Tab]: Ratón" : "[C/Tab]: Cursor", cursorHintStyle, GUILayout.Width(92f), GUILayout.Height(28f));

            GUILayout.FlexibleSpace();

            // Primary CTA: Expand / Watch Live Stream on YouTube
            GUIStyle ytExpandBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.96f, 0.45f) }
            };
            string expandLabel = isEs ? "⛶ Expandir en YouTube ↗" : "⛶ Expand on YouTube ↗";
            if (GUILayout.Button(expandLabel, ytExpandBtnStyle, GUILayout.Width(242f), GUILayout.Height(28f)))
            {
                Application.OpenURL(activeFeed.YoutubeLiveUrl);
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void CleanupFideicomisoCameraEasterEggResources()
        {
            if (fideicomisoCctvCamera != null)
            {
                Destroy(fideicomisoCctvCamera.gameObject);
                fideicomisoCctvCamera = null;
            }
            if (fideicomisoCctvRenderTexture != null)
            {
                fideicomisoCctvRenderTexture.Release();
                Destroy(fideicomisoCctvRenderTexture);
                fideicomisoCctvRenderTexture = null;
            }
            for (int i = 0; i < fideicomisoYoutubeThumbTexByFeed.Length; i++)
            {
                if (fideicomisoYoutubeThumbTexByFeed[i] != null)
                {
                    Destroy(fideicomisoYoutubeThumbTexByFeed[i]);
                    fideicomisoYoutubeThumbTexByFeed[i] = null;
                }
            }
            if (playerSelfCctvProxy != null)
            {
                Destroy(playerSelfCctvProxy);
                playerSelfCctvProxy = null;
            }
        }

        #endregion
        #endregion

        #region Aerial Drone 3D & Google Maps Satellite View System

        private bool WasDroneKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetKeyDown(KeyCode.V)) return true;
            }
            catch { }
#endif
            return false;
        }

        private bool WasSatelliteKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetKeyDown(KeyCode.G)) return true;
            }
            catch { }
#endif
            return false;
        }

        private bool WasTabKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && (Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.cKey.wasPressedThisFrame)) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.C)) return true;
            }
            catch { }
#endif
            return false;
        }

        private bool WasKeyPressed(KeyCode legacyKey)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                switch (legacyKey)
                {
                    case KeyCode.R: if (Keyboard.current.rKey.wasPressedThisFrame) return true; break;
                    case KeyCode.F: if (Keyboard.current.fKey.wasPressedThisFrame) return true; break;
                    case KeyCode.T: if (Keyboard.current.tKey.wasPressedThisFrame) return true; break;
                    case KeyCode.N: if (Keyboard.current.nKey.wasPressedThisFrame) return true; break;
                    case KeyCode.Alpha1: if (Keyboard.current.digit1Key.wasPressedThisFrame) return true; break;
                    case KeyCode.Alpha2: if (Keyboard.current.digit2Key.wasPressedThisFrame) return true; break;
                    case KeyCode.Alpha3: if (Keyboard.current.digit3Key.wasPressedThisFrame) return true; break;
                    case KeyCode.Alpha4: if (Keyboard.current.digit4Key.wasPressedThisFrame) return true; break;
                    case KeyCode.Alpha5: if (Keyboard.current.digit5Key.wasPressedThisFrame) return true; break;
                    case KeyCode.F11: if (Keyboard.current.f11Key.wasPressedThisFrame) return true; break;
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetKeyDown(legacyKey)) return true;
            }
            catch { }
#endif
            return false;
        }

        private bool IsKeyHeld(KeyCode legacyKey)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                switch (legacyKey)
                {
                    case KeyCode.Space: if (Keyboard.current.spaceKey.isPressed) return true; break;
                    case KeyCode.E: if (Keyboard.current.eKey.isPressed) return true; break;
                    case KeyCode.Q: if (Keyboard.current.qKey.isPressed) return true; break;
                    case KeyCode.C: if (Keyboard.current.cKey.isPressed) return true; break;
                    case KeyCode.LeftControl: if (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed) return true; break;
                    case KeyCode.LeftShift: if (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed) return true; break;
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetKey(legacyKey)) return true;
            }
            catch { }
#endif
            return false;
        }

        private bool IsMouseButtonDown(int button)
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                if (button == 0 && Mouse.current.leftButton.wasPressedThisFrame) return true;
                if (button == 1 && Mouse.current.rightButton.wasPressedThisFrame) return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try { if (Input.GetMouseButtonDown(button)) return true; } catch { }
#endif
            return false;
        }

        private bool IsMouseButtonUp(int button)
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                if (button == 0 && Mouse.current.leftButton.wasReleasedThisFrame) return true;
                if (button == 1 && Mouse.current.rightButton.wasReleasedThisFrame) return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try { if (Input.GetMouseButtonUp(button)) return true; } catch { }
#endif
            return false;
        }

        private bool IsMouseButtonHeld(int button)
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                if (button == 0 && Mouse.current.leftButton.isPressed) return true;
                if (button == 1 && Mouse.current.rightButton.isPressed) return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try { if (Input.GetMouseButton(button)) return true; } catch { }
#endif
            return false;
        }

        private Vector2 GetCurrentMousePosition()
        {
            Vector2 mousePos = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null) mousePos = Mouse.current.position.ReadValue();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (mousePos == Vector2.zero)
            {
                try { mousePos = Input.mousePosition; } catch { }
            }
#endif
            return mousePos;
        }

        private float GetScrollWheelDelta()
        {
            float scroll = 0f;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                scroll = Mouse.current.scroll.ReadValue().y * 0.01f;
                return scroll;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                scroll = Input.mouseScrollDelta.y * 0.15f;
            }
            catch { }
#endif
            return scroll;
        }

        private bool IsMouseInsideGoogleMapsLauncherCard()
        {
            Vector2 mousePos = GetCurrentMousePosition();
            Vector2 guiMouse = new Vector2(mousePos.x, Screen.height - mousePos.y);
            return googleMapsLauncherRect.width > 1f && googleMapsLauncherRect.Contains(guiMouse);
        }

        private bool IsMouseInsideMinimapCard()
        {
            Vector2 mousePos = GetCurrentMousePosition();
            Vector2 guiMouse = new Vector2(mousePos.x, Screen.height - mousePos.y);
            Rect mapRect = new Rect(Screen.width - 156f, 44f, 144f, 206f);
            return mapRect.Contains(guiMouse);
        }

        public void SetAerialViewMode(AerialViewMode newMode)
        {
            if (newMode != AerialViewMode.GroundFirstPerson && IsAerialViewSuppressed())
            {
                return;
            }
            if (currentAerialMode == newMode) return;

            EnsureAerialCameraAndResources();
            EnsurePlayerSelfAvatarProxy();

            AerialViewMode prevMode = currentAerialMode;
            currentAerialMode = newMode;

            if (newMode == AerialViewMode.GroundFirstPerson)
            {
                if (aerialCamera != null)
                {
                    aerialCamera.targetTexture = null;
                    aerialCamera.enabled = false;
                }
                if (droneVisualModel != null && droneVisualModel.activeSelf)
                {
                    droneVisualModel.SetActive(false);
                }

                // Restore cursor lock if CCTV PiP cursor isn't unlocked
                LockCursor(!isFideicomisoCameraPipOpen);
                UpdateFideicomisoPlayerSelfAvatarProxy();
                return;
            }

            if (newMode == AerialViewMode.DroneFreeFlight)
            {
                // Initialize Drone position smoothly from either Satellite view or above player
                if (prevMode == AerialViewMode.SatelliteTopDown)
                {
                    dronePosition = new Vector3(satelliteFocusXZ.x, Mathf.Clamp(satelliteHeight * 0.55f, 18f, 65f), satelliteFocusXZ.y);
                    droneYaw = satelliteYaw;
                    dronePitch = 42f;
                }
                else
                {
                    Vector3 flatFwd = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
                    dronePosition = transform.position + new Vector3(0f, 24f, 0f) - (flatFwd * 8f);
                    droneYaw = transform.eulerAngles.y;
                    dronePitch = 36f;
                }
                droneVelocity = Vector3.zero;
                droneVerticalVelocity = 0f;
                droneTargetFov = 60f;
                droneCurrentFov = 60f;
                droneAutoTargetPosition = null;

                if (aerialCamera != null)
                {
                    aerialCamera.targetTexture = null;
                    aerialCamera.depth = 25f;
                    aerialCamera.fieldOfView = droneCurrentFov;
                    aerialCamera.transform.position = dronePosition;
                    aerialCamera.transform.rotation = Quaternion.Euler(dronePitch, droneYaw, 0f);
                    aerialCamera.enabled = true;
                }

                EnsureDrone3DVisualModel();
                if (droneVisualModel != null)
                {
                    droneVisualModel.SetActive(droneThirdPersonChaseView);
                }

                LockCursor(true);
                UpdateFideicomisoPlayerSelfAvatarProxy();
            }
            else if (newMode == AerialViewMode.SatelliteTopDown)
            {
                // Initialize Satellite view from either Drone position or directly above player
                if (prevMode == AerialViewMode.DroneFreeFlight)
                {
                    satelliteFocusXZ = new Vector2(dronePosition.x, dronePosition.z);
                    satelliteTargetFocusXZ = satelliteFocusXZ;
                    satelliteHeight = Mathf.Clamp(dronePosition.y * 1.45f, 38f, 165f);
                    satelliteTargetHeight = satelliteHeight;
                    satelliteYaw = droneYaw;
                    satelliteTargetYaw = droneYaw;
                }
                else
                {
                    satelliteFocusXZ = new Vector2(transform.position.x, Mathf.Clamp(transform.position.z + 12f, -35f, 200f));
                    satelliteTargetFocusXZ = satelliteFocusXZ;
                    satelliteHeight = 68f;
                    satelliteTargetHeight = 68f;
                    satelliteYaw = 0f; // North-Up default like Google Maps!
                    satelliteTargetYaw = 0f;
                }
                isSatelliteDragging = false;

                if (droneVisualModel != null && droneVisualModel.activeSelf)
                {
                    droneVisualModel.SetActive(false);
                }

                if (aerialCamera != null)
                {
                    aerialCamera.targetTexture = null;
                    aerialCamera.depth = 25f;
                    aerialCamera.fieldOfView = 50f;
                    UpdateSatelliteCameraTransformImmediate();
                    aerialCamera.enabled = true;
                }

                // Unlock mouse cursor for Google Maps click-and-drag panning, zooming, and clicking markers!
                LockCursor(false);
                UpdateFideicomisoPlayerSelfAvatarProxy();
            }
        }

        private void EnsureAerialCameraAndResources()
        {
            if (aerialCamera == null)
            {
                GameObject camGo = new GameObject("Aerial_Drone_Satellite_Camera");
                aerialCamera = camGo.AddComponent<Camera>();
                aerialCamera.nearClipPlane = 0.3f;
                aerialCamera.farClipPlane = 550f;
                aerialCamera.fieldOfView = 60f;
                aerialCamera.depth = 25f; // Renders above main first-person camera when enabled

                Camera mainCam = (playerCamera != null) ? playerCamera.GetComponent<Camera>() : null;
                if (mainCam == null) mainCam = Camera.main;
                if (mainCam != null)
                {
                    aerialCamera.clearFlags = mainCam.clearFlags;
                    aerialCamera.backgroundColor = mainCam.backgroundColor;
                }
                else
                {
                    aerialCamera.clearFlags = CameraClearFlags.SolidColor;
                    aerialCamera.backgroundColor = new Color(0.45f, 0.68f, 0.92f, 1f);
                }
                aerialCamera.enabled = false;
            }

            if (miniSatellitePreviewRT == null)
            {
                miniSatellitePreviewRT = new RenderTexture(192, 192, 16, RenderTextureFormat.ARGB32);
                miniSatellitePreviewRT.name = "GoogleMaps_MiniPreview_RT";
                miniSatellitePreviewRT.Create();
            }
        }

        private void EnsureDrone3DVisualModel()
        {
            if (droneVisualModel != null) return;

            droneVisualModel = new GameObject("Player_Quadcopter_Drone_3D");
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material bodyMat = litShader != null ? new Material(litShader) { color = new Color(0.16f, 0.19f, 0.24f) } : null;
            Material accentCyanMat = litShader != null ? new Material(litShader) { color = new Color(0.08f, 0.85f, 0.98f) } : null;
            Material armMat = litShader != null ? new Material(litShader) { color = new Color(0.26f, 0.30f, 0.36f) } : null;
            Material rotorMat = litShader != null ? new Material(litShader) { color = new Color(0.08f, 0.09f, 0.11f) } : null;
            Material gimbalLensMat = litShader != null ? new Material(litShader) { color = new Color(0.95f, 0.25f, 0.22f) } : null;

            // Central fuselage
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cube);
            core.name = "Drone_Fuselage";
            core.transform.SetParent(droneVisualModel.transform);
            core.transform.localPosition = Vector3.zero;
            core.transform.localScale = new Vector3(0.46f, 0.16f, 0.68f);
            Destroy(core.GetComponent<Collider>());
            if (bodyMat != null) core.GetComponent<Renderer>().sharedMaterial = bodyMat;

            // Top glowing telemetry canopy stripe
            GameObject canopy = GameObject.CreatePrimitive(PrimitiveType.Cube);
            canopy.name = "Drone_Canopy_LED";
            canopy.transform.SetParent(droneVisualModel.transform);
            canopy.transform.localPosition = new Vector3(0f, 0.09f, 0.02f);
            canopy.transform.localScale = new Vector3(0.28f, 0.04f, 0.48f);
            Destroy(canopy.GetComponent<Collider>());
            if (accentCyanMat != null) canopy.GetComponent<Renderer>().sharedMaterial = accentCyanMat;

            // Underslung 4K Gimbal Camera sphere
            GameObject gimbal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            gimbal.name = "Drone_4K_Gimbal";
            gimbal.transform.SetParent(droneVisualModel.transform);
            gimbal.transform.localPosition = new Vector3(0f, -0.14f, 0.24f);
            gimbal.transform.localScale = new Vector3(0.20f, 0.20f, 0.20f);
            Destroy(gimbal.GetComponent<Collider>());
            if (gimbalLensMat != null) gimbal.GetComponent<Renderer>().sharedMaterial = gimbalLensMat;

            // 4 Diagonal Quadcopter Arms + Spinning Rotors
            droneRotorTransforms = new Transform[4];
            Vector3[] motorOffsets = new Vector3[]
            {
                new Vector3(-0.48f, 0.04f,  0.48f), // Front-Left
                new Vector3( 0.48f, 0.04f,  0.48f), // Front-Right
                new Vector3(-0.48f, 0.04f, -0.48f), // Rear-Left
                new Vector3( 0.48f, 0.04f, -0.48f)  // Rear-Right
            };

            for (int i = 0; i < 4; i++)
            {
                Vector3 mPos = motorOffsets[i];
                GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                arm.name = $"Drone_Arm_{i}";
                arm.transform.SetParent(droneVisualModel.transform);
                arm.transform.localPosition = mPos * 0.5f;
                float angleY = Mathf.Atan2(mPos.x, mPos.z) * Mathf.Rad2Deg;
                arm.transform.localRotation = Quaternion.Euler(0f, angleY, 0f);
                arm.transform.localScale = new Vector3(0.07f, 0.05f, 0.68f);
                Destroy(arm.GetComponent<Collider>());
                if (armMat != null) arm.GetComponent<Renderer>().sharedMaterial = armMat;

                // Motor pod
                GameObject pod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pod.name = $"Drone_Motor_{i}";
                pod.transform.SetParent(droneVisualModel.transform);
                pod.transform.localPosition = mPos;
                pod.transform.localScale = new Vector3(0.14f, 0.06f, 0.14f);
                Destroy(pod.GetComponent<Collider>());
                if (accentCyanMat != null) pod.GetComponent<Renderer>().sharedMaterial = accentCyanMat;

                // Spinning Propeller Blade
                GameObject rotorHub = new GameObject($"Drone_RotorHub_{i}");
                rotorHub.transform.SetParent(droneVisualModel.transform);
                rotorHub.transform.localPosition = mPos + new Vector3(0f, 0.07f, 0f);

                GameObject blade1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blade1.transform.SetParent(rotorHub.transform);
                blade1.transform.localPosition = Vector3.zero;
                blade1.transform.localScale = new Vector3(0.46f, 0.012f, 0.045f);
                Destroy(blade1.GetComponent<Collider>());
                if (rotorMat != null) blade1.GetComponent<Renderer>().sharedMaterial = rotorMat;

                GameObject blade2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blade2.transform.SetParent(rotorHub.transform);
                blade2.transform.localPosition = Vector3.zero;
                blade2.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                blade2.transform.localScale = new Vector3(0.46f, 0.012f, 0.045f);
                Destroy(blade2.GetComponent<Collider>());
                if (rotorMat != null) blade2.GetComponent<Renderer>().sharedMaterial = rotorMat;

                droneRotorTransforms[i] = rotorHub.transform;
            }

            droneVisualModel.SetActive(false);
        }

        private void UpdateMiniSatellitePreviewRender()
        {
            EnsureAerialCameraAndResources();
            EnsurePlayerSelfAvatarProxy();
            UpdateFideicomisoPlayerSelfAvatarProxy();

            // Thermal/GPU optimization: avoid re-rendering the entire 8,600+ renderer scene 3.6x/sec for a 192x192 thumbnail.
            // Refresh at most every 1.25s when moving (> 2.5m) or every 4.0s while stationary, with shadows disabled during thumbnail capture.
            float now = Time.unscaledTime;
            if (now - lastMiniPreviewRenderTime < 1.25f) return;
            bool movedEnough = Vector3.SqrMagnitude(transform.position - lastMiniPreviewPlayerPos) >= 6.25f; // 2.5m
            if (!movedEnough && (now - lastMiniPreviewForcedTime) < 4.0f) return;

            lastMiniPreviewRenderTime = now;
            lastMiniPreviewForcedTime = now;
            lastMiniPreviewPlayerPos = transform.position;

            if (aerialCamera == null || miniSatellitePreviewRT == null) return;

            bool prevEnabled = aerialCamera.enabled;
            RenderTexture prevRT = aerialCamera.targetTexture;
            Vector3 prevPos = aerialCamera.transform.position;
            Quaternion prevRot = aerialCamera.transform.rotation;
            float prevFov = aerialCamera.fieldOfView;
            float prevFar = aerialCamera.farClipPlane;
            ShadowQuality prevShadows = QualitySettings.shadows;

            // Position overhead at 58m above the player looking straight down (North-Up) for the live Google Maps square preview!
            aerialCamera.enabled = false;
            aerialCamera.targetTexture = miniSatellitePreviewRT;
            aerialCamera.fieldOfView = 52f;
            aerialCamera.farClipPlane = 95f;
            aerialCamera.transform.position = new Vector3(transform.position.x, 58f, transform.position.z);
            aerialCamera.transform.rotation = Quaternion.Euler(89.9f, 0f, 0f);
            QualitySettings.shadows = ShadowQuality.Disable;
            aerialCamera.Render();
            QualitySettings.shadows = prevShadows;

            aerialCamera.targetTexture = prevRT;
            aerialCamera.transform.position = prevPos;
            aerialCamera.transform.rotation = prevRot;
            aerialCamera.fieldOfView = prevFov;
            aerialCamera.farClipPlane = prevFar;
            aerialCamera.enabled = prevEnabled;
        }

        private void HandleDroneFreeFlightUpdate()
        {
            EnsureAerialCameraAndResources();
            EnsureDrone3DVisualModel();
            UpdateFideicomisoPlayerSelfAvatarProxy();

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.05f);

            // Toggle cursor lock with Tab or right-click if player wants to click HUD buttons
            if (WasTabKeyPressed())
            {
                LockCursor(!isCursorLocked);
            }

            // 1. Quick Gimbal 90-degree Top-Down Nadir toggle [R]
            if (WasKeyPressed(KeyCode.R))
            {
                if (dronePitch < 82f)
                {
                    dronePitch = 89.5f; // True Sky-to-Ground Nadir view!
                }
                else
                {
                    dronePitch = 34f; // Cinematic oblique forward view
                }
            }

            // 2. Toggle 1st-Person FPV vs 3rd-Person Quadcopter Chase View [F]
            if (WasKeyPressed(KeyCode.F))
            {
                droneThirdPersonChaseView = !droneThirdPersonChaseView;
                if (droneVisualModel != null)
                {
                    droneVisualModel.SetActive(droneThirdPersonChaseView);
                }
            }

            // 3. Quick Teleport Player to ground below Drone [T]
            if (WasKeyPressed(KeyCode.T))
            {
                TeleportPlayerToGroundPosition(dronePosition.x, dronePosition.z);
                return;
            }

            // 4. Quick Sector Hotkeys [1..5] for fast corridor inspection
            CheckAerialSectorHotkeys(isDrone: true);

            // 5. Mouse Look (when cursor is locked or right mouse button held)
            if (isCursorLocked || IsMouseButtonHeld(1))
            {
                Vector2 lookDelta = GetLookInput() * mouseSensitivity;
                droneYaw += lookDelta.x;
                dronePitch = Mathf.Clamp(dronePitch - lookDelta.y, -40f, 89.8f);
            }

            // 6. Scroll Wheel Optical Zoom (FOV 22° telephoto to 78° wide angle)
            float scroll = GetScrollWheelDelta();
            if (Mathf.Abs(scroll) > 0.001f)
            {
                droneTargetFov = Mathf.Clamp(droneTargetFov - scroll * 14f, 22f, 78f);
            }
            droneCurrentFov = Mathf.Lerp(droneCurrentFov, droneTargetFov, dt * 10f);

            // 7. 6-DOF Drone Flight Movement (Horizontal WASD + Vertical Space/E Up, Q/C/Ctrl Down)
            Vector2 moveInput = GetMovementInput();
            float verticalInput = 0f;
            if (IsKeyHeld(KeyCode.Space) || IsKeyHeld(KeyCode.E)) verticalInput += 1f;
            if (IsKeyHeld(KeyCode.Q) || IsKeyHeld(KeyCode.C) || IsKeyHeld(KeyCode.LeftControl)) verticalInput -= 1f;

            // Cancel auto-fly if user manually pilots
            if (moveInput.sqrMagnitude > 0.01f || Mathf.Abs(verticalInput) > 0.01f)
            {
                droneAutoTargetPosition = null;
            }

            bool isSportTurbo = IsKeyHeld(KeyCode.LeftShift) || IsSprintPressed();
            float maxHorizSpeed = isSportTurbo ? 34f : 15f;
            float maxVertSpeed = isSportTurbo ? 20f : 10f;

            if (droneAutoTargetPosition.HasValue)
            {
                Vector3 toTarget = droneAutoTargetPosition.Value - dronePosition;
                if (toTarget.magnitude < 1.2f)
                {
                    droneAutoTargetPosition = null;
                    droneVelocity = Vector3.zero;
                    droneVerticalVelocity = 0f;
                }
                else
                {
                    dronePosition = Vector3.Lerp(dronePosition, droneAutoTargetPosition.Value, dt * 4.2f);
                    droneVelocity = toTarget * 2.5f;
                }
            }
            else
            {
                Quaternion flatYawRot = Quaternion.Euler(0f, droneYaw, 0f);
                Vector3 desiredHorizVel = (flatYawRot * new Vector3(moveInput.x, 0f, moveInput.y)) * maxHorizSpeed;
                droneVelocity = Vector3.Lerp(droneVelocity, desiredHorizVel, dt * 7.5f);
                droneVerticalVelocity = Mathf.Lerp(droneVerticalVelocity, verticalInput * maxVertSpeed, dt * 7.5f);

                dronePosition += new Vector3(droneVelocity.x, droneVerticalVelocity, droneVelocity.z) * dt;
            }

            // Clamp within expanded Paso del Norte & Stage 2 Rio Bravo / Loop 375 airspace
            dronePosition.x = Mathf.Clamp(dronePosition.x, -160f, 160f);
            dronePosition.y = Mathf.Clamp(dronePosition.y, 1.5f, 240f);
            dronePosition.z = Mathf.Clamp(dronePosition.z, -75f, 260f);

            // Update 3D Quadcopter visual model & rotor spin
            if (droneVisualModel != null)
            {
                if (droneVisualModel.activeSelf != droneThirdPersonChaseView)
                {
                    droneVisualModel.SetActive(droneThirdPersonChaseView);
                }

                if (droneThirdPersonChaseView)
                {
                    // Tilt quadcopter body slightly with velocity for realistic aerodynamics!
                    Vector3 localVel = Quaternion.Inverse(Quaternion.Euler(0f, droneYaw, 0f)) * droneVelocity;
                    float tiltPitch = Mathf.Clamp(localVel.z * 0.65f, -18f, 18f);
                    float tiltRoll = Mathf.Clamp(-localVel.x * 0.65f, -18f, 18f);
                    droneVisualModel.transform.position = dronePosition;
                    droneVisualModel.transform.rotation = Quaternion.Euler(tiltPitch, droneYaw, tiltRoll);

                    if (droneRotorTransforms != null)
                    {
                        float spinSpeed = isSportTurbo ? 2600f : 1650f;
                        for (int i = 0; i < droneRotorTransforms.Length; i++)
                        {
                            if (droneRotorTransforms[i] != null)
                            {
                                droneRotorTransforms[i].Rotate(0f, spinSpeed * dt * ((i % 2 == 0) ? 1f : -1f), 0f, Space.Self);
                            }
                        }
                    }
                }
            }

            // Position aerial camera (either 1st-person gimbal or 3rd-person chase behind quadcopter)
            if (aerialCamera != null)
            {
                aerialCamera.enabled = true;
                aerialCamera.fieldOfView = droneCurrentFov;
                Quaternion camRot = Quaternion.Euler(dronePitch, droneYaw, 0f);
                if (droneThirdPersonChaseView)
                {
                    Vector3 chaseOffset = camRot * new Vector3(0f, 0.65f, -3.2f);
                    aerialCamera.transform.position = dronePosition + chaseOffset;
                    aerialCamera.transform.rotation = camRot;
                }
                else
                {
                    aerialCamera.transform.position = dronePosition;
                    aerialCamera.transform.rotation = camRot;
                }
            }
        }

        private void HandleSatelliteTopDownUpdate()
        {
            EnsureAerialCameraAndResources();
            UpdateFideicomisoPlayerSelfAvatarProxy();

            // Always keep cursor unlocked in Google Maps Satellite mode so user can click, drag, and interact
            if (isCursorLocked)
            {
                LockCursor(false);
            }

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.05f);

            // 1. Toggle 90° True Satellite Ortho-like Nadir vs 58° Google Earth 3D Oblique tilt [R]
            if (WasKeyPressed(KeyCode.R))
            {
                satellite3DObliqueTilt = !satellite3DObliqueTilt;
            }

            // 2. Reset Compass North-Up [N]
            if (WasKeyPressed(KeyCode.N))
            {
                satelliteTargetYaw = 0f;
            }

            // 3. Teleport Player to ground at current Satellite Center [T]
            if (WasKeyPressed(KeyCode.T))
            {
                TeleportPlayerToGroundPosition(satelliteFocusXZ.x, satelliteFocusXZ.y);
                return;
            }

            // 4. Quick Sector Hotkeys [1..5]
            CheckAerialSectorHotkeys(isDrone: false);

            // 5. Scroll Wheel Altitude Zoom (12m Street-level close-up to 240m full-corridor overview)
            float scroll = GetScrollWheelDelta();
            if (Mathf.Abs(scroll) > 0.001f)
            {
                float zoomStep = Mathf.Max(4.5f, satelliteTargetHeight * 0.18f);
                satelliteTargetHeight = Mathf.Clamp(satelliteTargetHeight - scroll * zoomStep * 2.2f, 12f, 240f);
            }

            // 6. Left-Click & Drag Map Panning (like Google Maps!)
            Vector2 mousePos = GetCurrentMousePosition();
            bool overUI = IsMouseOverSatelliteHUDRects(mousePos);

            if (IsMouseButtonDown(0) && !overUI)
            {
                isSatelliteDragging = true;
                satelliteDragLastMousePos = mousePos;
            }
            else if (IsMouseButtonUp(0))
            {
                isSatelliteDragging = false;
            }

            if (isSatelliteDragging && IsMouseButtonHeld(0))
            {
                Vector2 mouseDelta = mousePos - satelliteDragLastMousePos;
                satelliteDragLastMousePos = mousePos;

                // Scale pan speed proportionally to camera altitude so ground sticks under the cursor!
                float panUnitsPerPixel = (satelliteHeight / Mathf.Max(360f, (float)Screen.height)) * 1.18f;
                Quaternion yawRot = Quaternion.Euler(0f, satelliteYaw, 0f);
                Vector3 worldPan = yawRot * new Vector3(-mouseDelta.x * panUnitsPerPixel, 0f, -mouseDelta.y * panUnitsPerPixel);
                satelliteTargetFocusXZ += new Vector2(worldPan.x, worldPan.z);
            }

            // 7. Right-Click Drag or Q/E Keys to rotate compass bearing
            if (IsMouseButtonHeld(1))
            {
                Vector2 lookDelta = GetLookInput();
                satelliteTargetYaw += lookDelta.x * 0.35f;
            }
            if (IsKeyHeld(KeyCode.Q)) satelliteTargetYaw -= 65f * dt;
            if (IsKeyHeld(KeyCode.E)) satelliteTargetYaw += 65f * dt;

            // 8. Smooth WASD / Arrow Keys Panning
            Vector2 moveInput = GetMovementInput();
            if (moveInput.sqrMagnitude > 0.01f)
            {
                bool fastPan = IsKeyHeld(KeyCode.LeftShift) || IsSprintPressed();
                float panSpeed = Mathf.Clamp(satelliteHeight * 0.85f, 18f, 95f) * (fastPan ? 1.85f : 1.0f);
                Quaternion yawRot = Quaternion.Euler(0f, satelliteYaw, 0f);
                Vector3 step = (yawRot * new Vector3(moveInput.x, 0f, moveInput.y)) * (panSpeed * dt);
                satelliteTargetFocusXZ += new Vector2(step.x, step.z);
            }

            // Clamp focus within expanded corridor + Stage 2 North bounds
            satelliteTargetFocusXZ.x = Mathf.Clamp(satelliteTargetFocusXZ.x, -150f, 150f);
            satelliteTargetFocusXZ.y = Mathf.Clamp(satelliteTargetFocusXZ.y, -70f, 255f);

            // Smooth interpolation
            satelliteFocusXZ = Vector2.Lerp(satelliteFocusXZ, satelliteTargetFocusXZ, dt * 11f);
            satelliteHeight = Mathf.Lerp(satelliteHeight, satelliteTargetHeight, dt * 9f);
            satelliteYaw = Mathf.LerpAngle(satelliteYaw, satelliteTargetYaw, dt * 10f);

            UpdateSatelliteCameraTransformImmediate();
        }

        private void UpdateSatelliteCameraTransformImmediate()
        {
            if (aerialCamera == null) return;

            float targetPitch = satellite3DObliqueTilt ? 58f : 89.9f;
            Quaternion camRot = Quaternion.Euler(targetPitch, satelliteYaw, 0f);

            if (satellite3DObliqueTilt)
            {
                // Offset camera backward along pitch ray so satelliteFocusXZ remains centered in the viewport!
                float horizBackDist = satelliteHeight / Mathf.Tan(targetPitch * Mathf.Deg2Rad);
                Quaternion flatYaw = Quaternion.Euler(0f, satelliteYaw, 0f);
                Vector3 backOffset = flatYaw * new Vector3(0f, 0f, -horizBackDist);
                aerialCamera.transform.position = new Vector3(satelliteFocusXZ.x, satelliteHeight, satelliteFocusXZ.y) + backOffset;
            }
            else
            {
                aerialCamera.transform.position = new Vector3(satelliteFocusXZ.x, satelliteHeight, satelliteFocusXZ.y);
            }

            aerialCamera.transform.rotation = camRot;
            aerialCamera.fieldOfView = 50f;
        }

        private void CheckAerialSectorHotkeys(bool isDrone)
        {
            // 5 Key Sectors along the Paso del Norte Corridor (from South Av. Juárez to North Loop 375 / Rio Bravo)
            Vector2? targetXZ = null;
            float targetAlt = isDrone ? 26f : 65f;
            float targetPitch = 36f;

            if (WasKeyPressed(KeyCode.Alpha1))
            {
                // Sector 1: Av. Juárez Sur (Inicio Corredor)
                targetXZ = new Vector2(0f, -15f);
                targetAlt = isDrone ? 20f : 52f;
                targetPitch = 30f;
            }
            else if (WasKeyPressed(KeyCode.Alpha2))
            {
                // Sector 2: Intersección C. Gardenias y Kiosco Ciudadano
                targetXZ = new Vector2(0f, 15f);
                targetAlt = isDrone ? 22f : 55f;
                targetPitch = 35f;
            }
            else if (WasKeyPressed(KeyCode.Alpha3))
            {
                // Sector 3: Plaza de Peaje y Plumas (Acceso al Puente)
                targetXZ = new Vector2(3f, 45f);
                targetAlt = isDrone ? 22f : 54f;
                targetPitch = 34f;
            }
            else if (WasKeyPressed(KeyCode.Alpha4))
            {
                // Sector 4: Joroba del Puente Internacional Paso del Norte (Z=55..75)
                targetXZ = new Vector2(4f, 68f);
                targetAlt = isDrone ? 30f : 68f;
                targetPitch = 38f;
            }
            else if (WasKeyPressed(KeyCode.Alpha5))
            {
                // Sector 5: Río Bravo, Vías del Ferrocarril y Loop 375 (Stage 2 Norte Z=80..185)
                targetXZ = new Vector2(4f, 132f);
                targetAlt = isDrone ? 42f : 105f;
                targetPitch = 44f;
            }

            if (targetXZ.HasValue)
            {
                if (isDrone)
                {
                    droneAutoTargetPosition = new Vector3(targetXZ.Value.x, targetAlt, targetXZ.Value.y);
                    dronePitch = targetPitch;
                }
                else
                {
                    satelliteTargetFocusXZ = targetXZ.Value;
                    satelliteTargetHeight = targetAlt;
                }
            }
        }

        private void TeleportPlayerToGroundPosition(float targetX, float targetZ)
        {
            float clampedX = Mathf.Clamp(targetX, -65f, 65f);
            float clampedZ = Mathf.Clamp(targetZ, -32f, 220f);

            // Raycast downward from high sky to land safely on bridge deck, ramps, or street surface
            float groundY = 0f;
            if (Physics.Raycast(new Vector3(clampedX, 120f, clampedZ), Vector3.down, out RaycastHit hit, 160f))
            {
                groundY = hit.point.y;
            }

            if (characterController != null) characterController.enabled = false;
            transform.position = new Vector3(clampedX, groundY + 1.08f, clampedZ);
            if (characterController != null) characterController.enabled = true;

            SetAerialViewMode(AerialViewMode.GroundFirstPerson);
        }

        private bool IsMouseOverSatelliteHUDRects(Vector2 screenMousePos)
        {
            Vector2 guiMouse = new Vector2(screenMousePos.x, Screen.height - screenMousePos.y);
            // Top bar & sector bar
            if (guiMouse.y < 92f) return true;
            // Bottom-left Google Maps Layer Switcher card
            if (guiMouse.x < 280f && guiMouse.y > Screen.height - 150f) return true;
            // Bottom-right Zoom & Compass control dock
            if (guiMouse.x > Screen.width - 260f && guiMouse.y > Screen.height - 230f) return true;
            return false;
        }

        private void DrawGoogleMapsLayerSwitcherCard()
        {
            bool isEs = (currentLanguage == "es");

            // Google Maps-inspired Floating Square Thumbnail Card at Bottom-Left!
            float cardW = 114f;
            float cardH = 128f;
            float cardX = 16f;
            float cardY = Screen.height - cardH - 42f;
            googleMapsLauncherRect = new Rect(cardX, cardY, cardW, cardH);

            Color prevColor = GUI.color;

            // White/Glass Border Frame like Google Maps Satellite Tile
            GUI.color = new Color(0.95f, 0.98f, 1f, 0.94f);
            GUI.DrawTexture(googleMapsLauncherRect, Texture2D.whiteTexture);

            Rect innerDark = new Rect(cardX + 3f, cardY + 3f, cardW - 6f, cardH - 6f);
            GUI.color = new Color(0.06f, 0.09f, 0.14f, 0.96f);
            GUI.DrawTexture(innerDark, Texture2D.whiteTexture);
            GUI.color = prevColor;

            // Live Overhead RenderTexture Preview inside the square
            Rect thumbRect = new Rect(cardX + 5f, cardY + 5f, cardW - 10f, 76f);
            if (miniSatellitePreviewRT != null)
            {
                GUI.DrawTexture(thumbRect, miniSatellitePreviewRT, ScaleMode.ScaleAndCrop, false);
            }

            // Player dot in center of live satellite thumbnail
            GUI.color = new Color(0.15f, 0.55f, 1f, 0.95f);
            GUI.DrawTexture(new Rect(thumbRect.center.x - 4f, thumbRect.center.y - 4f, 8f, 8f), Texture2D.whiteTexture);
            GUI.color = prevColor;

            // Top badge inside thumbnail: "CAPAS AÉREAS"
            Rect badgeRect = new Rect(thumbRect.x + 3f, thumbRect.y + 3f, thumbRect.width - 6f, 16f);
            GUI.color = new Color(0.02f, 0.05f, 0.10f, 0.82f);
            GUI.DrawTexture(badgeRect, Texture2D.whiteTexture);
            GUI.color = prevColor;

            GUIStyle badgeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 9,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.55f, 0.92f, 1f) }
            };
            GUI.Label(badgeRect, isEs ? "🛰️ VISTA AÉREA" : "🛰️ AERIAL VIEW", badgeStyle);

            // Clicking the thumbnail itself opens Google Maps Satellite View!
            if (GUI.Button(thumbRect, GUIContent.none, GUIStyle.none))
            {
                SetAerialViewMode(AerialViewMode.SatelliteTopDown);
            }

            // Two compact buttons below thumbnail: [🛰️ Satélite (G)] and [🚁 Dron 3D (V)]
            GUIStyle modeBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.95f, 0.98f, 1f) }
            };

            Rect satBtnRect = new Rect(cardX + 5f, cardY + 83f, cardW - 10f, 20f);
            GUI.color = new Color(0.18f, 0.58f, 0.96f, 0.95f);
            if (GUI.Button(satBtnRect, isEs ? "🛰️ Satélite [G]" : "🛰️ Satellite [G]", modeBtnStyle))
            {
                SetAerialViewMode(AerialViewMode.SatelliteTopDown);
            }

            Rect droneBtnRect = new Rect(cardX + 5f, cardY + 105f, cardW - 10f, 19f);
            GUI.color = new Color(0.16f, 0.78f, 0.58f, 0.95f);
            if (GUI.Button(droneBtnRect, isEs ? "🚁 Dron Libre [V]" : "🚁 3D Drone [V]", modeBtnStyle))
            {
                SetAerialViewMode(AerialViewMode.DroneFreeFlight);
            }
            GUI.color = prevColor;
        }

        private void DrawDroneFlightHUD()
        {
            bool isEs = (currentLanguage == "es");
            Color prevColor = GUI.color;

            // 1. Top Telemetry Header Bar (DJI Mavic / Tactical Drone OSD)
            Rect topHudRect = new Rect(Screen.width * 0.5f - 390f, 38f, 780f, 44f);
            GUI.color = new Color(0.03f, 0.06f, 0.11f, 0.88f);
            GUI.DrawTexture(topHudRect, Texture2D.whiteTexture);
            GUI.color = new Color(0.15f, 0.88f, 0.98f, 0.95f);
            GUI.DrawTexture(new Rect(topHudRect.x, topHudRect.y, topHudRect.width, 2f), Texture2D.whiteTexture);
            GUI.color = prevColor;

            float horizSpeed = new Vector2(droneVelocity.x, droneVelocity.z).magnitude;
            float distFromPlayer = Vector3.Distance(dronePosition, transform.position);
            bool isSport = IsKeyHeld(KeyCode.LeftShift) || IsSprintPressed();
            bool isNadir90 = dronePitch >= 82f;

            GUIStyle telemetryStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.88f, 0.97f, 1f) }
            };

            string modeTag = isSport ? (isEs ? "⚡ MODO SPORT" : "⚡ SPORT MODE") : (isEs ? "🚁 MODO CINE" : "🚁 CINE MODE");
            string gimbalTag = isNadir90
                ? (isEs ? "📐 GIMBAL: -89.5° (CENITAL CIELO→SUELO)" : "📐 GIMBAL: -89.5° (TOP-DOWN NADIR)")
                : $"📐 GIMBAL: -{dronePitch:F0}°";
            string zoomFactor = $"{(60f / Mathf.Max(20f, droneCurrentFov)):F1}x";

            string telemetryLine1 =
                $"{modeTag}   |   ALT: {dronePosition.y:F1} m   |   VEL: {horizSpeed:F1} m/s   |   DIST: {distFromPlayer:F0} m   |   {gimbalTag}   |   ZOOM: {zoomFactor}   |   🔋 99% 📶 GPS 18 SAT";
            GUI.Label(new Rect(topHudRect.x + 8f, topHudRect.y + 3f, topHudRect.width - 16f, 20f), telemetryLine1, telemetryStyle);

            // Quick Sector Jump Buttons [1..5] inside top bar
            GUILayout.BeginArea(new Rect(topHudRect.x + 10f, topHudRect.y + 22f, topHudRect.width - 20f, 20f));
            GUILayout.BeginHorizontal();
            GUIStyle secBtn = new GUIStyle(GUI.skin.button) { fontSize = 9, fontStyle = FontStyle.Bold };
            if (GUILayout.Button(isEs ? "[1] Av. Juárez Sur" : "[1] South Entry", secBtn, GUILayout.Height(18f)))
            {
                droneAutoTargetPosition = new Vector3(0f, 20f, -15f);
            }
            if (GUILayout.Button(isEs ? "[2] C. Gardenias" : "[2] Gardenias St", secBtn, GUILayout.Height(18f)))
            {
                droneAutoTargetPosition = new Vector3(0f, 22f, 15f);
            }
            if (GUILayout.Button(isEs ? "[3] Caseta y Plumas" : "[3] Toll Plaza", secBtn, GUILayout.Height(18f)))
            {
                droneAutoTargetPosition = new Vector3(3f, 22f, 45f);
            }
            if (GUILayout.Button(isEs ? "[4] Puente Paso del Norte" : "[4] Bridge Deck", secBtn, GUILayout.Height(18f)))
            {
                droneAutoTargetPosition = new Vector3(4f, 30f, 68f);
            }
            if (GUILayout.Button(isEs ? "[5] Río Bravo / Tren / Loop 375" : "[5] Rio Grande / Loop 375", secBtn, GUILayout.Height(18f)))
            {
                droneAutoTargetPosition = new Vector3(4f, 42f, 132f);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            // 2. Center Gimbal Crosshair & Horizon Brackets
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            GUI.color = new Color(0.20f, 0.95f, 1f, 0.65f);
            // Crosshair lines
            GUI.DrawTexture(new Rect(cx - 24f, cy - 1f, 16f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + 8f, cy - 1f, 16f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 1f, cy - 24f, 2f, 16f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 1f, cy + 8f, 2f, 16f), Texture2D.whiteTexture);

            // Framing corner brackets
            float bw = 150f;
            float bh = 95f;
            GUI.DrawTexture(new Rect(cx - bw, cy - bh, 22f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - bw, cy - bh, 2f, 22f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + bw - 22f, cy - bh, 22f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + bw - 2f, cy - bh, 2f, 22f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - bw, cy + bh - 2f, 22f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - bw, cy + bh - 22f, 2f, 22f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + bw - 22f, cy + bh - 2f, 22f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + bw - 2f, cy + bh - 22f, 2f, 22f), Texture2D.whiteTexture);
            GUI.color = prevColor;

            // 3. Draw 3D World-Space Markers for Player & Key Corridor Landmarks
            if (droneShowWorldMarkers)
            {
                DrawAerialWorldProjectedMarkers(isSatelliteMode: false);
            }

            // 4. Bottom Drone Flight Control Deck
            Rect bottomDeck = new Rect(Screen.width * 0.5f - 430f, Screen.height - 64f, 860f, 34f);
            GUI.color = new Color(0.03f, 0.06f, 0.11f, 0.90f);
            GUI.DrawTexture(bottomDeck, Texture2D.whiteTexture);
            GUI.color = prevColor;

            GUIStyle deckTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.92f, 0.97f, 1f) }
            };

            string chaseTag = droneThirdPersonChaseView
                ? (isEs ? "[F] Vista: 3ra Persona (Cuadricóptero)" : "[F] View: 3rd-Person Quadcopter")
                : (isEs ? "[F] Vista: 1ra Persona (Gimbal FPV)" : "[F] View: 1st-Person FPV");

            string controlsHint = isEs
                ? $"WASD: Volar  |  Espacio/E: Subir  |  Q/C: Bajar  |  Shift: Turbo  |  [R]: Mirar 90° al Suelo  |  {chaseTag}  |  [T]: Aterrizar Jugador Aquí  |  [G]: Satélite  |  [V/Esc]: Salir"
                : $"WASD: Fly  |  Space/E: Ascend  |  Q/C: Descend  |  Shift: Turbo  |  [R]: 90° Top-Down  |  {chaseTag}  |  [T]: Teleport Player Here  |  [G]: Satellite  |  [V/Esc]: Exit";

            GUI.Label(bottomDeck, controlsHint, deckTextStyle);
        }

        private void DrawSatelliteMapHUD()
        {
            bool isEs = (currentLanguage == "es");
            Color prevColor = GUI.color;

            // 1. Draw Hybrid Map Pins & Street/Infrastructure Labels over the 3D World!
            if (satelliteShowHybridLabels)
            {
                DrawAerialWorldProjectedMarkers(isSatelliteMode: true);
            }

            // 2. Top Google Maps Search / Coordinates Omni-Bar + Sector Pills
            Rect omniBar = new Rect(16f, 40f, 760f, 44f);
            GUI.color = new Color(0.06f, 0.09f, 0.14f, 0.95f);
            GUI.DrawTexture(omniBar, Texture2D.whiteTexture);
            GUI.color = new Color(0.25f, 0.65f, 1f, 0.95f);
            GUI.DrawTexture(new Rect(omniBar.x, omniBar.y, 4f, omniBar.height), Texture2D.whiteTexture);
            GUI.color = prevColor;

            GUIStyle searchTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = Color.white }
            };

            string tiltDesc = satellite3DObliqueTilt
                ? (isEs ? "Relieve 3D Oblicuo (58°)" : "3D Oblique Tilt (58°)")
                : (isEs ? "Cenital 90° (Cielo → Suelo)" : "Top-Down Nadir (90°)");

            string omniTitle = isEs
                ? $"🛰️ Google Maps Satelital — Paso del Norte  |  Centro: X={satelliteFocusXZ.x:F0}m, Z={satelliteFocusXZ.y:F0}m  |  Altitud: {satelliteHeight:F0}m  |  {tiltDesc}"
                : $"🛰️ Satellite Map View — Paso del Norte  |  Center: X={satelliteFocusXZ.x:F0}m, Z={satelliteFocusXZ.y:F0}m  |  Alt: {satelliteHeight:F0}m  |  {tiltDesc}";

            GUI.Label(new Rect(omniBar.x + 12f, omniBar.y + 2f, omniBar.width - 20f, 20f), omniTitle, searchTitleStyle);

            // Sector Jump Pills inside Omni-Bar row 2
            GUILayout.BeginArea(new Rect(omniBar.x + 10f, omniBar.y + 22f, omniBar.width - 20f, 20f));
            GUILayout.BeginHorizontal();
            GUIStyle pillStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.92f, 0.97f, 1f) }
            };

            if (GUILayout.Button(isEs ? "📍 [1] Av. Juárez Sur" : "📍 [1] South Entry", pillStyle, GUILayout.Height(18f)))
            {
                satelliteTargetFocusXZ = new Vector2(0f, -15f);
                satelliteTargetHeight = 50f;
            }
            if (GUILayout.Button(isEs ? "📍 [2] C. Gardenias" : "📍 [2] Gardenias St", pillStyle, GUILayout.Height(18f)))
            {
                satelliteTargetFocusXZ = new Vector2(0f, 15f);
                satelliteTargetHeight = 52f;
            }
            if (GUILayout.Button(isEs ? "📍 [3] Caseta Peaje" : "📍 [3] Toll Plaza", pillStyle, GUILayout.Height(18f)))
            {
                satelliteTargetFocusXZ = new Vector2(3f, 45f);
                satelliteTargetHeight = 48f;
            }
            if (GUILayout.Button(isEs ? "📍 [4] Puente (Z=50..75)" : "📍 [4] Bridge Deck", pillStyle, GUILayout.Height(18f)))
            {
                satelliteTargetFocusXZ = new Vector2(4f, 68f);
                satelliteTargetHeight = 64f;
            }
            if (GUILayout.Button(isEs ? "🌊 [5] Río Bravo / Tren / Loop 375" : "🌊 [5] Rio Grande / Loop 375", pillStyle, GUILayout.Height(18f)))
            {
                satelliteTargetFocusXZ = new Vector2(4f, 135f);
                satelliteTargetHeight = 105f;
            }
            if (GUILayout.Button(isEs ? "🧍 Ir a Jugador" : "🧍 Center Player", pillStyle, GUILayout.Height(18f)))
            {
                satelliteTargetFocusXZ = new Vector2(transform.position.x, transform.position.z);
                satelliteTargetHeight = 48f;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            // 3. Subtle Center Target Reticle (shows exact ground coordinates for [T] Teleport)
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            GUI.color = new Color(1f, 1f, 1f, 0.55f);
            GUI.DrawTexture(new Rect(cx - 12f, cy - 1f, 24f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 1f, cy - 12f, 2f, 24f), Texture2D.whiteTexture);
            GUI.color = prevColor;

            // 4. Bottom-Left Google Maps Layer Switcher Card (Return to Street View / Switch to 3D Drone)
            Rect layerCard = new Rect(16f, Screen.height - 134f, 244f, 92f);
            GUI.color = new Color(0.06f, 0.09f, 0.14f, 0.95f);
            GUI.DrawTexture(layerCard, Texture2D.whiteTexture);
            GUI.color = new Color(0.25f, 0.65f, 1f, 0.95f);
            GUI.DrawTexture(new Rect(layerCard.x, layerCard.y, layerCard.width, 2f), Texture2D.whiteTexture);
            GUI.color = prevColor;

            GUILayout.BeginArea(new Rect(layerCard.x + 10f, layerCard.y + 8f, layerCard.width - 20f, layerCard.height - 14f));
            GUIStyle cardHeader = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.65f, 0.90f, 1f) }
            };
            GUILayout.Label(isEs ? "🗺️ CAPAS Y MODO DE CÁMARA" : "🗺️ MAP LAYERS & CAMERA MODE", cardHeader);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(isEs ? "🚶 Vista Calle [G/Esc]" : "🚶 Street View [G/Esc]", GUILayout.Height(26f)))
            {
                SetAerialViewMode(AerialViewMode.GroundFirstPerson);
            }
            if (GUILayout.Button(isEs ? "🚁 Piloto Dron [V]" : "🚁 3D Drone [V]", GUILayout.Height(26f)))
            {
                SetAerialViewMode(AerialViewMode.DroneFreeFlight);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            string labelsBtn = satelliteShowHybridLabels
                ? (isEs ? "🏷️ Etiquetas: ACTIVAS" : "🏷️ Labels: ON")
                : (isEs ? "🏷️ Etiquetas: OCULTAS" : "🏷️ Labels: OFF");
            if (GUILayout.Button(labelsBtn, GUILayout.Height(24f)))
            {
                satelliteShowHybridLabels = !satelliteShowHybridLabels;
            }
            string tiltBtn = satellite3DObliqueTilt
                ? (isEs ? "📐 [R] Ver 90° Cenital" : "📐 [R] 90° Top-Down")
                : (isEs ? "🧊 [R] Vista 3D (58°)" : "🧊 [R] 3D Tilt (58°)");
            if (GUILayout.Button(tiltBtn, GUILayout.Height(24f)))
            {
                satellite3DObliqueTilt = !satellite3DObliqueTilt;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            // 5. Bottom-Right Google Maps Zoom [+]/[-], Compass [N], and Teleport Player [T] Controls
            Rect rightDock = new Rect(Screen.width - 234f, Screen.height - 178f, 218f, 136f);
            GUI.color = new Color(0.06f, 0.09f, 0.14f, 0.95f);
            GUI.DrawTexture(rightDock, Texture2D.whiteTexture);
            GUI.color = new Color(0.25f, 0.65f, 1f, 0.95f);
            GUI.DrawTexture(new Rect(rightDock.x, rightDock.y, rightDock.width, 2f), Texture2D.whiteTexture);
            GUI.color = prevColor;

            GUILayout.BeginArea(new Rect(rightDock.x + 10f, rightDock.y + 8f, rightDock.width - 20f, rightDock.height - 14f));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(isEs ? "➕ Acercar Zoom" : "➕ Zoom In", GUILayout.Height(26f)))
            {
                satelliteTargetHeight = Mathf.Clamp(satelliteTargetHeight * 0.75f, 12f, 240f);
            }
            if (GUILayout.Button(isEs ? "➖ Alejar Zoom" : "➖ Zoom Out", GUILayout.Height(26f)))
            {
                satelliteTargetHeight = Mathf.Clamp(satelliteTargetHeight * 1.32f, 12f, 240f);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            if (GUILayout.Button(isEs ? $"🧭 Brújula: {satelliteYaw:F0}° (Pulsa [N] Norte)" : $"🧭 Compass: {satelliteYaw:F0}° ([N] North)", GUILayout.Height(24f)))
            {
                satelliteTargetYaw = 0f;
            }

            GUILayout.Space(4f);
            GUIStyle teleportBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.55f, 1f, 0.68f) }
            };
            if (GUILayout.Button(isEs ? "⚡ [T] Teletransportar Jugador Aquí" : "⚡ [T] Teleport Player to Center", teleportBtnStyle, GUILayout.Height(28f)))
            {
                TeleportPlayerToGroundPosition(satelliteFocusXZ.x, satelliteFocusXZ.y);
            }

            GUIStyle dragHintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.75f, 0.84f, 0.95f) }
            };
            GUILayout.Label(isEs ? "🖱️ Arrastra con clic izq. • Rueda: Zoom" : "🖱️ Left-click & drag • Scroll: Zoom", dragHintStyle);
            GUILayout.EndArea();
        }

        private void DrawAerialWorldProjectedMarkers(bool isSatelliteMode)
        {
            if (aerialCamera == null) return;
            bool isEs = (currentLanguage == "es");
            Color prevColor = GUI.color;

            // 1. Always highlight Player's Ground Position ("TÚ ESTÁS AQUÍ")
            DrawSingleWorldPin(
                transform.position + new Vector3(0f, 2.2f, 0f),
                isEs ? "🧍 TÚ (JUGADOR)" : "🧍 YOU (PLAYER)",
                new Color(0.12f, 0.58f, 1f, 0.96f),
                Color.white,
                width: 122f);

            // 2. Major Corridor & Stage 2 Infrastructure Landmarks
            DrawSingleWorldPin(
                new Vector3(0f, 3.5f, -20f),
                isEs ? "🛣️ Av. Juárez (Acceso Sur)" : "🛣️ Av. Juarez (South Entry)",
                new Color(0.14f, 0.22f, 0.34f, 0.88f),
                new Color(0.85f, 0.94f, 1f),
                width: 158f);

            DrawSingleWorldPin(
                new Vector3(0f, 3.5f, 15f),
                isEs ? "🚦 Cruce C. Gardenias" : "🚦 C. Gardenias Crossing",
                new Color(0.14f, 0.22f, 0.34f, 0.88f),
                new Color(0.85f, 0.94f, 1f),
                width: 142f);

            DrawSingleWorldPin(
                new Vector3(-7.0f, 3.6f, 26.8f),
                isEs ? "🏛️ Kiosco Participación" : "🏛️ Citizen Kiosk",
                new Color(0.10f, 0.48f, 0.38f, 0.92f),
                new Color(0.75f, 1f, 0.90f),
                width: 148f);

            DrawSingleWorldPin(
                new Vector3(3.0f, 5.2f, 45.5f),
                isEs ? "🚧 Caseta Peaje y Plumas" : "🚧 Toll Booths & Gates",
                new Color(0.62f, 0.36f, 0.08f, 0.92f),
                new Color(1f, 0.92f, 0.65f),
                width: 156f);

            DrawSingleWorldPin(
                new Vector3(4.0f, 10.5f, 65.0f),
                isEs ? "🌉 Puente Paso del Norte" : "🌉 Paso del Norte Bridge",
                new Color(0.16f, 0.38f, 0.68f, 0.92f),
                new Color(0.80f, 0.95f, 1f),
                width: 162f);

            // Stage 2 Landmarks North of Z=69 — REMOVED 2026-11-10 (Lorenzo):
            // these pins were misplaced (Rio Grande at Z=110, Railway at Z=148,
            // Loop 375 at Z=182) and cluttered the drone view. Re-add with the
            // correct positions when needed: Under-Bridge Streets Z~78-167,
            // Rio Grande Channel Z~215, Railway Corridor Z=289,
            // Loop 375 Border Hwy Z=310. (Code kept below, commented out.)
            /*
            DrawSingleWorldPin(
                new Vector3(4.0f, 4.0f, 78.0f),
                isEs ? "🛣️ Calles Bajo Puente (Z=78)" : "🛣️ Under-Bridge Streets",
                new Color(0.20f, 0.28f, 0.38f, 0.88f),
                new Color(0.88f, 0.94f, 1f),
                width: 164f);

            DrawSingleWorldPin(
                new Vector3(4.0f, 3.0f, 110.0f),
                isEs ? "🌊 Canal Río Bravo (Frontera MX/US)" : "🌊 Rio Grande Channel (Border)",
                new Color(0.08f, 0.44f, 0.68f, 0.92f),
                new Color(0.72f, 0.96f, 1f),
                width: 198f);

            DrawSingleWorldPin(
                new Vector3(4.0f, 4.0f, 148.0f),
                isEs ? "🚂 Vías del Ferrocarril" : "🚂 Railway Corridor",
                new Color(0.38f, 0.28f, 0.16f, 0.90f),
                new Color(1f, 0.90f, 0.72f),
                width: 148f);

            DrawSingleWorldPin(
                new Vector3(4.0f, 5.0f, 182.0f),
                isEs ? "🛣️ César Chávez Border Hwy (Loop 375)" : "🛣️ Loop 375 Border Highway",
                new Color(0.16f, 0.46f, 0.30f, 0.92f),
                new Color(0.82f, 1f, 0.88f),
                width: 215f);
            */

            // 3. In Satellite mode (or close-range Drone), show live NPC pins!
            if (isSatelliteMode && satelliteHeight < 145f && cachedInteractionPoints != null)
            {
                for (int i = 0; i < cachedInteractionPoints.Length; i++)
                {
                    InteractionPoint pt = cachedInteractionPoints[i];
                    if (pt == null || string.IsNullOrEmpty(pt.characterName)) continue;
                    DrawSingleWorldPin(
                        pt.transform.position + new Vector3(0f, 2.3f, 0f),
                        $"👤 {pt.characterName}",
                        new Color(0.12f, 0.16f, 0.22f, 0.84f),
                        new Color(0.95f, 0.88f, 0.55f),
                        width: 128f);
                }
            }

            GUI.color = prevColor;
        }

        private void DrawSingleWorldPin(Vector3 worldPos, string label, Color bgColor, Color textColor, float width)
        {
            if (aerialCamera == null) return;
            Vector3 sp = aerialCamera.WorldToScreenPoint(worldPos);
            if (sp.z <= 0.5f) return;

            float guiX = sp.x;
            float guiY = Screen.height - sp.y;
            if (guiX < -80f || guiX > Screen.width + 80f || guiY < 45f || guiY > Screen.height - 45f) return;

            Rect pillRect = new Rect(guiX - width * 0.5f, guiY - 11f, width, 20f);
            Color prev = GUI.color;
            GUI.color = bgColor;
            GUI.DrawTexture(pillRect, Texture2D.whiteTexture);
            GUI.color = prev;

            GUIStyle pinStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = textColor }
            };
            GUI.Label(pillRect, label, pinStyle);
        }

        private void CleanupAerialCameraResources()
        {
            if (aerialCamera != null)
            {
                Destroy(aerialCamera.gameObject);
                aerialCamera = null;
            }
            if (miniSatellitePreviewRT != null)
            {
                miniSatellitePreviewRT.Release();
                Destroy(miniSatellitePreviewRT);
                miniSatellitePreviewRT = null;
            }
            if (droneVisualModel != null)
            {
                Destroy(droneVisualModel);
                droneVisualModel = null;
            }
        }

        #endregion

        #region Secret Keypad Door Interaction (6-Digit Electronic Code Lock)

        private Vector2 GetKeypadPointerScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null) return Mouse.current.position.ReadValue();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#else
            return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
#endif
        }

        private bool TryTriggerKeypadDoorClick()
        {
            if (playerCamera == null) return false;
            Camera cam = playerCamera.GetComponent<Camera>();
            if (cam == null) return false;

            Ray ray = isCursorLocked
                ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
                : cam.ScreenPointToRay(GetKeypadPointerScreenPosition());

            bool inBackroomsClick = IsInBackroomsMode();
            bool isInsideSecretRoom = inBackroomsClick || (transform.position.x < -12.02f && transform.position.z >= -13.52f && transform.position.z <= -11.15f);
            float maxSolidDist = 3.2f;
            if (Physics.Raycast(ray, out RaycastHit solidHit, 3.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                maxSolidDist = solidHit.distance + 0.05f;
            }

            RaycastHit[] hits = Physics.RaycastAll(ray, 3.2f, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                if (hits[i].distance > maxSolidDist) continue;

                if (inBackroomsClick)
                {
                    BackroomsExitDoorTrigger exitDoor = col.GetComponentInParent<BackroomsExitDoorTrigger>();
                    if (exitDoor != null && exitDoor.IsWithinRange(transform.position))
                    {
                        // Implementation 07.13: Remanencia interior entrance is entry-only; clicking never exits.
                        exitDoor.TriggerEntryOnlyFeedback(currentLanguage == "es");
                        return true;
                    }
                }

                SecretKeypadDoorController door = col.GetComponentInParent<SecretKeypadDoorController>();
                if (door != null && door.IsWithinInteractionRange(transform.position))
                {
                    if (!door.allowInteriorSafetyBypass && !isInsideSecretRoom) continue;
                    InteractWithKeypadDoor(door);
                    return true;
                }
            }
            return false;
        }

        private void TriggerPostCamilaBadgeResponseCue()
        {
            // 07.53D + 07.54 coalescing: ensure at most ONE audible ring plays if the badge
            // is also the third primary clue, while keeping 07.53D and 07.54 state strictly separate.
            GameObject phoneGo = GameObject.Find("Hotel_AuxDeskPhone");
            if (phoneGo != null)
            {
                var phone = phoneGo.GetComponent<RemanenciaAuxDeskPhone>();
                if (phone != null)
                {
                    var coord = HotelNarrativeCoordinator.EnsureOnPhone(phone, syncIfNeeded: false);
                    if (coord != null)
                    {
                        cachedHotelCoordinator = coord;
                        coord.SetLanguage(currentLanguage == "es");
                        coord.TriggerPostCamilaEarlyCueWithCoalescing();
                        return;
                    }
                    phone.TriggerRingCue();
                }
            }

            // Fallback if phone object is absent: still power on the monitor by explicit role.
            var reveals = FindObjectsByType<RemanenciaTemporalOpticalReveal>(FindObjectsSortMode.None);
            for (int i = 0; i < reveals.Length; i++)
            {
                if (reveals[i] != null && reveals[i].IsHotelSurveillanceMonitor)
                {
                    reveals[i].PowerOnBlankDisplay();
                    break;
                }
            }
        }

        private void DrawPrimaryClueModal(RemanenciaPrimaryClueInteractable clue)
        {
            if (clue == null || !clue.IsActiveGameplayInteractable) return;
            if (clue.ClueKind == PrimaryClueKind.RiemannBadge)
            {
                DrawRiemannBadgeModal(clue);
                return;
            }
            bool isEs = currentLanguage == "es";
            float width = 560f;
            float height = 286f;
            float x = (Screen.width - width) * 0.5f;
            float y = (Screen.height - height) * 0.5f;

            GUI.Box(new Rect(x, y, width, height), GUIContent.none, GetOpaquePromptStyle());
            GUILayout.BeginArea(new Rect(x + 20f, y + 16f, width - 40f, height - 32f));

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.86f, 0.92f, 0.98f) }
            };
            GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true,
                normal = { textColor = new Color(0.84f, 0.88f, 0.92f) }
            };

            GUILayout.Label(isEs ? "Restos Esqueléticos — Pierna Izquierda Parcial" : "Skeletal Remnant — Partial Left Leg", titleStyle);
            GUILayout.Space(6);
            if (clue.State == PrimaryClueScanState.Inspecting)
            {
                GUILayout.Label(
                    isEs
                        ? "Porción distal desprendida de una pierna izquierda humana: tibia y peroné fracturados en su extremo superior con marcas irregulares de roedura, tobillo y pie esquelético completo."
                        : "Detached distal portion of a human left leg: lower tibia and fibula with irregular proximal fractures and gnaw marks, articulated ankle, and a complete skeletal foot.",
                    bodyStyle);
                GUILayout.FlexibleSpace();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(isEs ? "Examinar pierna esquelética [E]" : "Examine Skeletal Leg [E]", GUILayout.Height(30)))
                {
                    clue.CompleteLegExamination();
                }
                if (GUILayout.Button(isEs ? "Cerrar [Esc]" : "Close [Esc]", GUILayout.Width(110), GUILayout.Height(30)))
                {
                    clue.CancelOrClose();
                    activePrimaryClueModal = null;
                    LockCursor(true);
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label(
                    isEs
                        ? "El pie esquelético izquierdo coincide en proporción con el calzado izquierdo abandonado en el corredor del ala norte. Los extremos superiores de la tibia y el peroné muestran fracturas recientes y desgaste por mordedura."
                        : "The left skeletal foot matches the proportions of the abandoned left shoe found in the north wing corridor. The proximal ends of the tibia and fibula show fresh irregular fractures and gnaw wear.",
                    bodyStyle);
                GUILayout.Space(8);
                GUIStyle recordedStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.54f, 0.88f, 0.64f) }
                };
                GUILayout.Label(
                    isEs
                        ? "Evidencia registrada en el diario."
                        : "Evidence recorded in the journal.",
                    recordedStyle);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(isEs ? "Cerrar [Esc]" : "Close [Esc]", GUILayout.Width(120), GUILayout.Height(30)))
                {
                    clue.CancelOrClose();
                    activePrimaryClueModal = null;
                    LockCursor(true);
                }
            }

            GUILayout.EndArea();
        }

        private void DrawRiemannBadgeModal(RemanenciaPrimaryClueInteractable clue)
        {
            bool isEs = currentLanguage == "es";
            float width = 560f;
            float height = 340f;
            float x = (Screen.width - width) * 0.5f;
            float y = (Screen.height - height) * 0.5f;

            // Outer modal frame
            GUI.Box(new Rect(x, y, width, height), GUIContent.none, GetOpaquePromptStyle());

            // Inner 1990s aged-ivory horizontal UACJ ID card
            float cardX = x + 28f;
            float cardY = y + 24f;
            float cardW = width - 56f;
            float cardH = 236f;
            Color prevColor = GUI.color;
            GUI.color = new Color(0.91f, 0.89f, 0.82f, 1.0f);
            GUI.DrawTexture(new Rect(cardX, cardY, cardW, cardH), Texture2D.whiteTexture);

            // Restrained dark blue-green institutional header bar
            GUI.color = new Color(0.11f, 0.25f, 0.29f, 1.0f);
            GUI.DrawTexture(new Rect(cardX, cardY, cardW, 54f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cardX, cardY + cardH - 12f, cardW, 12f), Texture2D.whiteTexture);
            GUI.color = prevColor;

            GUIStyle headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.94f, 0.93f, 0.88f) }
            };
            GUIStyle subHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.76f, 0.84f, 0.82f) }
            };
            GUIStyle labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.24f, 0.30f, 0.28f) }
            };
            GUIStyle valueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.10f, 0.14f, 0.16f) }
            };
            GUIStyle dateValueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.14f, 0.18f, 0.20f) }
            };

            GUI.Label(new Rect(cardX + 12f, cardY + 6f, cardW - 24f, 24f), clue.BadgeInstitution, headerStyle);
            GUI.Label(new Rect(cardX + 12f, cardY + 29f, cardW - 24f, 18f), clue.BadgeDocumentType, subHeaderStyle);

            // Empty portrait area (3:4 aspect ratio, assignable texture for later photo)
            float photoX = cardX + 20f;
            float photoY = cardY + 72f;
            float photoW = 108f;
            float photoH = 136f;
            GUI.color = new Color(0.78f, 0.76f, 0.70f, 1.0f);
            GUI.DrawTexture(new Rect(photoX, photoY, photoW, photoH), Texture2D.whiteTexture);
            GUI.color = prevColor;
            if (clue.BadgePortraitTexture != null)
            {
                GUI.DrawTexture(new Rect(photoX + 3f, photoY + 3f, photoW - 6f, photoH - 6f), clue.BadgePortraitTexture, ScaleMode.ScaleToFit);
            }

            // Card text fields
            float textX = photoX + photoW + 22f;
            float textW = cardW - (textX - cardX) - 18f;
            GUI.Label(new Rect(textX, cardY + 72f, textW, 16f), "CARGO / PUESTO", labelStyle);
            GUI.Label(new Rect(textX, cardY + 86f, textW, 24f), clue.BadgeRole, valueStyle);

            GUI.Label(new Rect(textX, cardY + 116f, textW, 16f), "NOMBRE", labelStyle);
            GUI.Label(new Rect(textX, cardY + 130f, textW, 26f), clue.BadgeFullName, valueStyle);

            GUI.Label(new Rect(textX, cardY + 168f, 120f, 16f), "EXPEDICIÓN", labelStyle);
            GUI.Label(new Rect(textX, cardY + 183f, 120f, 22f), clue.BadgeIssueDate, dateValueStyle);

            GUI.Label(new Rect(textX + 138f, cardY + 168f, 120f, 16f), "VENCIMIENTO", labelStyle);
            GUI.Label(new Rect(textX + 138f, cardY + 183f, 120f, 22f), clue.BadgeExpirationDate, dateValueStyle);

            // Footer status & close button
            GUIStyle recordedStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.54f, 0.88f, 0.64f) }
            };
            GUI.Label(
                new Rect(x + 28f, y + height - 58f, 340f, 24f),
                isEs ? "Evidencia registrada en el diario." : "Evidence recorded in the journal.",
                recordedStyle);

            if (GUI.Button(new Rect(x + width - 148f, y + height - 62f, 120f, 30f), isEs ? "Cerrar [E/Esc]" : "Close [E/Esc]"))
            {
                clue.CancelOrClose();
                activePrimaryClueModal = null;
                LockCursor(true);
            }
        }

        private void OpenLaptopChatSession(RemanenciaLaptopChatController laptop)
        {
            if (laptop == null || !laptop.CanInteract) return;
            if (!laptop.OpenChat(currentLanguage == "es")) return;

            laptopCamPrevLocalPos = playerCamera != null ? playerCamera.localPosition : Vector3.zero;
            laptopCamPrevLocalRot = playerCamera != null ? playerCamera.localRotation : Quaternion.identity;
            activeLaptopChat = laptop;

            if (playerCamera != null)
            {
                laptop.GetFocusedCameraPose(out Vector3 focusPos, out Quaternion focusRot);
                playerCamera.position = focusPos;
                playerCamera.rotation = focusRot;
            }
            LockCursor(false);
        }

        private void CloseLaptopChatSession()
        {
            if (activeLaptopChat != null && activeLaptopChat.IsChatOpen)
            {
                activeLaptopChat.CloseChat();
            }
            activeLaptopChat = null;
            if (playerCamera != null)
            {
                playerCamera.localPosition = laptopCamPrevLocalPos;
                playerCamera.localRotation = laptopCamPrevLocalRot;
            }
            LockCursor(true);
        }

        private void DrawSecretVaultArtifactDossierHUD(SecretContainmentArtifactDescriptor art)
        {
            if (art == null) return;
            bool isEs = currentLanguage == "es";

            float width = 620f;
            float height = 104f;
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height - 132f;

            GUI.Box(new Rect(x, y, width, height), GUIContent.none, GetOpaquePromptStyle());
            GUILayout.BeginArea(new Rect(x + 16f, y + 10f, width - 32f, height - 20f));

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = art.accentColor }
            };
            GUILayout.Label(art.GetTitle(isEs), titleStyle);

            GUIStyle loreStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                wordWrap = true,
                normal = { textColor = new Color(0.86f, 0.90f, 0.95f) }
            };
            GUILayout.Label(art.GetLore(isEs), loreStyle);

            GUILayout.EndArea();
        }

        private void HandleFlashlightToggleAndSewerProximity()
        {
            if (playerFlashlight == null)
            {
                playerFlashlight = GetComponent<PlayerFlashlightController>();
                if (playerFlashlight == null)
                {
                    playerFlashlight = gameObject.AddComponent<PlayerFlashlightController>();
                }
            }

            if (activeKeypadDoor == null && WasKeyPressed(KeyCode.F))
            {
                playerFlashlight.ToggleFlashlight();
            }

            currentNearbyManhole = null;
            currentNearbyOutflowGate = null;
            currentNearbyChihuasEmergencyDoor = null;
            currentNearbyTunnelDoor = null;
            currentNearbyTunnelGenerator = null;
            currentNearbyTunnelFuelCan = null;
            currentNearbyElPasoOneWayDoor = null;
            if (IsInBackroomsOrTransitioning()) return;

            if (cachedSewerManholes == null || cachedSewerManholes.Length == 0)
            {
                cachedSewerManholes = FindObjectsByType<SewerManholeInteractable>(FindObjectsSortMode.None);
            }
            if (cachedSewerManholes != null)
            {
                Vector3 pos = transform.position;
                for (int i = 0; i < cachedSewerManholes.Length; i++)
                {
                    var m = cachedSewerManholes[i];
                    if (m == null) continue;
                    if (m.IsPlayerNearSurfaceForPlayer(pos, playerCamera))
                    {
                        currentNearbyManhole = m;
                        currentManholeGoingDown = true;
                        break;
                    }
                    if (m.IsPlayerNearUndergroundLadder(pos))
                    {
                        currentNearbyManhole = m;
                        currentManholeGoingDown = false;
                        break;
                    }
                }
            }

            if (cachedOutflowGate == null)
            {
                cachedOutflowGate = FindFirstObjectByType<SewerOutflowGateController>();
            }
            if (cachedOutflowGate != null && cachedOutflowGate.IsPlayerInRange(transform.position))
            {
                currentNearbyOutflowGate = cachedOutflowGate;
            }

            if (cachedChihuasEmergencyDoor == null)
            {
                cachedChihuasEmergencyDoor = FindFirstObjectByType<ChihuasEmergencyExitDoorController>();
            }
            if (cachedChihuasEmergencyDoor != null && cachedChihuasEmergencyDoor.IsPlayerInInsideRange(transform.position))
            {
                currentNearbyChihuasEmergencyDoor = cachedChihuasEmergencyDoor;
            }

            if (cachedTunnelDoor == null)
            {
                cachedTunnelDoor = FindFirstObjectByType<SewerTunnelDoorController>();
            }
            if (cachedTunnelDoor != null && cachedTunnelDoor.IsPlayerInRange(transform.position))
            {
                currentNearbyTunnelDoor = cachedTunnelDoor;
            }

            // Phase 3: Sewer Tunnel rest chamber generator & gasoline cans (only active while inside SewerTunnelScene).
            if (SewerTunnelDoorController.IsPlayerInTunnel)
            {
                if (cachedTunnelGenerator == null)
                {
                    cachedTunnelGenerator = FindFirstObjectByType<SewerTunnelGeneratorController>();
                }
                bool cansNeedRefresh = cachedTunnelFuelCans == null || cachedTunnelFuelCans.Length == 0 || cachedTunnelFuelCans[0] == null;
                if (cansNeedRefresh)
                {
                    cachedTunnelFuelCans = FindObjectsByType<SewerTunnelFuelCanInteractable>(FindObjectsSortMode.None);
                }

                Vector3 pos = transform.position;
                SewerTunnelGeneratorController nearGen = (cachedTunnelGenerator != null && cachedTunnelGenerator.IsPlayerInRange(pos))
                    ? cachedTunnelGenerator
                    : null;

                SewerTunnelFuelCanInteractable closestCan = null;
                float closestCanDist = float.MaxValue;
                if (cachedTunnelFuelCans != null)
                {
                    for (int i = 0; i < cachedTunnelFuelCans.Length; i++)
                    {
                        var can = cachedTunnelFuelCans[i];
                        if (can == null || !can.IsPlayerInRange(pos)) continue;
                        float d = Vector3.Distance(pos, can.transform.position);
                        if (d < closestCanDist)
                        {
                            closestCanDist = d;
                            closestCan = can;
                        }
                    }
                }

                if (nearGen != null && closestCan != null)
                {
                    // If already carrying fuel to pour, prefer the generator; otherwise pick the closer object.
                    float genDist = Vector3.Distance(pos, nearGen.transform.position);
                    if (nearGen.CanRefuelFromCarriedCan() || genDist <= closestCanDist)
                        currentNearbyTunnelGenerator = nearGen;
                    else
                        currentNearbyTunnelFuelCan = closestCan;
                }
                else
                {
                    currentNearbyTunnelGenerator = nearGen;
                    currentNearbyTunnelFuelCan = closestCan;
                }

                // One-way camouflaged security exit door between clandestine tunnel (South) & El Paso storm drain (North).
                if (cachedElPasoOneWayDoor == null)
                {
                    cachedElPasoOneWayDoor = FindFirstObjectByType<SewerTunnelOneWayExitDoor>();
                }
                if (cachedElPasoOneWayDoor != null && cachedElPasoOneWayDoor.IsPlayerInRange(pos))
                {
                    currentNearbyElPasoOneWayDoor = cachedElPasoOneWayDoor;
                }

                // Phase 4: Discover the El Paso E 6th Ave exit manhole loaded additively inside SewerTunnelScene.
                if (cachedTunnelExitManhole == null)
                {
                    var allManholes = FindObjectsByType<SewerManholeInteractable>(FindObjectsSortMode.None);
                    for (int i = 0; i < allManholes.Length; i++)
                    {
                        var m = allManholes[i];
                        if (m != null && m.gameObject.scene.name == SewerTunnelDoorController.SewerTunnelSceneName)
                        {
                            cachedTunnelExitManhole = m;
                            break;
                        }
                    }
                }
                if (currentNearbyManhole == null && cachedTunnelExitManhole != null)
                {
                    if (cachedTunnelExitManhole.IsPlayerNearSurfaceForPlayer(pos, playerCamera))
                    {
                        currentNearbyManhole = cachedTunnelExitManhole;
                        currentManholeGoingDown = true;
                    }
                    else if (cachedTunnelExitManhole.IsPlayerNearUndergroundLadder(pos))
                    {
                        currentNearbyManhole = cachedTunnelExitManhole;
                        currentManholeGoingDown = false;
                    }
                }
            }
            else
            {
                cachedTunnelGenerator = null;
                cachedTunnelFuelCans = null;
                cachedElPasoOneWayDoor = null;
                cachedTunnelExitManhole = null;
            }
        }

        private void DrawSewerInteractPrompt(string promptText)
        {
            if (string.IsNullOrEmpty(promptText)) return;
            float w = 540f;
            float h = 46f;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height - 105f;

            GUI.Box(new Rect(x, y, w, h), GUIContent.none, GetOpaquePromptStyle());
            GUIStyle st = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.75f, 0.96f, 0.85f) }
            };
            GUI.Label(new Rect(x, y, w, h), promptText, st);
        }

        private void DrawFlashlightStatusBadgeHUD()
        {
            if (playerFlashlight == null) return;
            bool underground = UndergroundSewerAtmosphereController.ActiveInstance != null &&
                               UndergroundSewerAtmosphereController.ActiveInstance.IsPlayerUnderground;
            if (!underground && !playerFlashlight.IsFlashlightOn) return;

            bool isEs = currentLanguage == "es";
            bool on = playerFlashlight.IsFlashlightOn;
            string txt = isEs
                ? (on ? "[F] Linterna: ENCENDIDA" : "[F] Linterna: APAGADA")
                : (on ? "[F] Flashlight: ON" : "[F] Flashlight: OFF");

            float w = 220f;
            float h = 30f;
            float x = 18f;
            float y = Screen.height - 46f;
            GUI.Box(new Rect(x, y, w, h), GUIContent.none, GetOpaquePromptStyle());
            GUIStyle st = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = on ? new Color(1.0f, 0.94f, 0.65f) : new Color(0.68f, 0.74f, 0.78f) }
            };
            GUI.Label(new Rect(x, y, w, h), txt, st);
        }

        private void DrawBackroomsExitPrompt(BackroomsExitDoorTrigger exitDoor)
        {
            if (exitDoor == null || !exitDoor.ShouldDisplayPrompt()) return;
            bool isEs = currentLanguage == "es";
            string prompt = exitDoor.GetPrompt(isEs);
            if (string.IsNullOrEmpty(prompt)) return;

            float w = 520f;
            float h = 48f;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height - 105f;

            bool showingEntryOnlyFeedback = exitDoor.IsShowingEntryOnlyFeedback();
            GUI.Box(new Rect(x, y, w, h), GUIContent.none, GetOpaquePromptStyle());
            GUIStyle st = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = showingEntryOnlyFeedback ? new Color(0.86f, 0.84f, 0.78f) : new Color(1f, 0.90f, 0.42f) }
            };
            GUI.Label(new Rect(x, y, w, h), prompt, st);
        }

        private void InteractWithKeypadDoor(SecretKeypadDoorController door)
        {
            if (door == null) return;
            if (door.IsSessionEntryDisabled && !door.IsPlayerInsideRoom(transform.position)) return;
            bool isEs = currentLanguage == "es";

            if (door.IsOpen)
            {
                door.CloseAndRelock();
                ShowInteractionFeedback(
                    isEs
                        ? "Puerta cerrada y bloqueada."
                        : "Door closed and locked.",
                    new Color(1f, 0.76f, 0.30f),
                    2.6f);
                return;
            }

            // Safety exit: if player is already inside the secret room and the door is closed, open immediately
            if (door.IsPlayerInsideRoom(transform.position))
            {
                door.OpenFromInside();
                return;
            }

            if (!door.IsUnlocked)
            {
                OpenKeypadModal(door);
                return;
            }

            door.ToggleDoorOpen();
        }

        private void OpenKeypadModal(SecretKeypadDoorController door)
        {
            if (door == null || door.IsSessionEntryDisabled) return;
            activeKeypadDoor = door;
            keypadEnteredDigits = "";
            keypadStatusMessage = "";
            keypadStatusUntilTime = -1f;
            LockCursor(false);
        }

        private void CloseKeypadModal()
        {
            activeKeypadDoor = null;
            keypadEnteredDigits = "";
            keypadStatusMessage = "";
            keypadStatusUntilTime = -1f;
            LockCursor(true);
        }

        private void AppendKeypadDigit(char digit)
        {
            if (activeKeypadDoor == null) return;
            int maxLen = activeKeypadDoor.RequiredCodeLength;
            if (keypadEnteredDigits.Length < maxLen)
            {
                keypadEnteredDigits += digit;
            }
        }

        private void BackspaceKeypadDigit()
        {
            if (keypadEnteredDigits.Length > 0)
            {
                keypadEnteredDigits = keypadEnteredDigits.Substring(0, keypadEnteredDigits.Length - 1);
            }
        }

        private void SubmitKeypadCode()
        {
            if (activeKeypadDoor == null) return;
            bool isEs = currentLanguage == "es";
            int reqLen = activeKeypadDoor.RequiredCodeLength;

            if (keypadEnteredDigits.Length < reqLen)
            {
                keypadStatusMessage = isEs
                    ? $"Ingresa los {reqLen} dígitos del código."
                    : $"Enter all {reqLen} digits of the code.";
                keypadStatusColor = new Color(1f, 0.78f, 0.22f);
                keypadStatusUntilTime = Time.unscaledTime + 2.0f;
                return;
            }

            if (activeKeypadDoor.TrySubmitCode(keypadEnteredDigits))
            {
                ShowInteractionFeedback(
                    isEs
                        ? "Código correcto — Puerta desbloqueada."
                        : "Code accepted — Door unlocked.",
                    new Color(0.32f, 0.96f, 0.48f),
                    3.5f);
                CloseKeypadModal();
            }
            else
            {
                keypadStatusMessage = isEs
                    ? "Código incorrecto. Intenta de nuevo."
                    : "Incorrect code. Try again.";
                keypadStatusColor = new Color(1f, 0.32f, 0.30f);
                keypadStatusUntilTime = Time.unscaledTime + 2.2f;
                keypadEnteredDigits = "";
            }
        }

        private void HandleActiveKeypadKeyboardInput()
        {
            if (WasEscapePressed())
            {
                CloseKeypadModal();
                return;
            }

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                var kb = Keyboard.current;
                if (kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) AppendKeypadDigit('0');
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) AppendKeypadDigit('1');
                if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) AppendKeypadDigit('2');
                if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) AppendKeypadDigit('3');
                if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) AppendKeypadDigit('4');
                if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) AppendKeypadDigit('5');
                if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) AppendKeypadDigit('6');
                if (kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame) AppendKeypadDigit('7');
                if (kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) AppendKeypadDigit('8');
                if (kb.digit9Key.wasPressedThisFrame || kb.numpad9Key.wasPressedThisFrame) AppendKeypadDigit('9');
                if (kb.backspaceKey.wasPressedThisFrame) BackspaceKeypadDigit();
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) SubmitKeypadCode();
                return;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            for (int d = 0; d <= 9; d++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha0 + d) || Input.GetKeyDown(KeyCode.Keypad0 + d))
                {
                    AppendKeypadDigit((char)('0' + d));
                }
            }
            if (Input.GetKeyDown(KeyCode.Backspace)) BackspaceKeypadDigit();
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) SubmitKeypadCode();
#endif
        }

        private void DrawKeypadDoorPrompt(SecretKeypadDoorController door)
        {
            if (door == null) return;
            bool isEs = currentLanguage == "es";

            float width = 540f;
            float height = 52f;
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height - 105f;

            GUI.Box(new Rect(x, y, width, height), GUIContent.none, GetOpaquePromptStyle());
            GUILayout.BeginArea(new Rect(x + 14f, y + 8f, width - 28f, height - 16f));
            GUILayout.BeginHorizontal();

            GUIStyle promptStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = door.IsUnlocked ? new Color(0.40f, 0.96f, 0.55f) : new Color(1f, 0.88f, 0.26f) }
            };

            string title = door.GetLocalizedTitle(isEs);
            string promptText;
            if (door.IsOpen)
            {
                promptText = isEs ? $"[E] Cerrar y bloquear ({title})" : $"[E] Close & Lock ({title})";
            }
            else if (door.IsPlayerInsideRoom(transform.position))
            {
                promptText = isEs ? $"[E] Abrir desde adentro ({title})" : $"[E] Open from Inside ({title})";
            }
            else if (!door.IsUnlocked)
            {
                promptText = isEs ? $"[E] Ingresar código secreto ({title})" : $"[E] Enter Secret Code ({title})";
            }
            else
            {
                promptText = isEs ? $"[E] Abrir {title}" : $"[E] Open {title}";
            }

            GUILayout.Label(promptText, promptStyle);
            GUILayout.FlexibleSpace();

            GUIStyle badgeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = door.IsUnlocked ? new Color(0.45f, 0.95f, 0.55f) : new Color(1f, 0.48f, 0.44f) }
            };
            string statusTag = door.IsUnlocked
                ? (isEs ? "[Desbloqueada]" : "[Unlocked]")
                : (isEs ? $"[Chapa {door.RequiredCodeLength} dígitos]" : $"[{door.RequiredCodeLength}-Digit Lock]");
            GUILayout.Label(statusTag, badgeStyle);

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawSecretKeypadModal()
        {
            if (activeKeypadDoor == null) return;
            bool isEs = currentLanguage == "es";
            int reqLen = activeKeypadDoor.RequiredCodeLength;

            float modalW = 356f;
            float maxModalH = Mathf.Max(360f, Screen.height - 32f);
            float modalH = Mathf.Clamp(keypadModalMeasuredHeight, 480f, maxModalH);
            float modalX = (Screen.width - modalW) * 0.5f;
            float modalY = (Screen.height - modalH) * 0.5f;

            GUI.Box(new Rect(modalX, modalY, modalW, modalH), GUIContent.none, GetOpaquePromptStyle());
            GUILayout.BeginArea(new Rect(modalX + 18f, modalY + 14f, modalW - 36f, modalH - 28f));

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.95f, 0.97f, 1f) }
            };
            GUILayout.Label(
                isEs ? "CHAPA ELECTRÓNICA DE CÓDIGO" : "ELECTRONIC CODE KEYPAD",
                titleStyle);

            GUIStyle subTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.70f, 0.76f, 0.84f) }
            };
            GUILayout.Label(
                isEs
                    ? $"{activeKeypadDoor.GetLocalizedTitle(true)} • Código de {reqLen} dígitos"
                    : $"{activeKeypadDoor.GetLocalizedTitle(false)} • {reqLen}-digit access code",
                subTitleStyle);

            GUILayout.Space(8f);

            // Digital 6-slot LED code display
            string[] slots = new string[reqLen];
            for (int i = 0; i < reqLen; i++)
            {
                slots[i] = i < keypadEnteredDigits.Length ? keypadEnteredDigits[i].ToString() : "_";
            }
            string displayCode = string.Join("   ", slots);

            GUIStyle displayBoxStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.32f, 0.96f, 0.62f) }
            };
            GUILayout.Box(displayCode, displayBoxStyle, GUILayout.Height(46f), GUILayout.ExpandWidth(true));

            // Status / error line (displays permanently learned code when known so restarts never require re-investigation)
            bool hasLearnedDoorCode = Application.isPlaying &&
                                      PlayerProgressionService.Shared.HasLearnedCodeForDoor(activeKeypadDoor.doorId);
            bool hasTemporaryStatus = Time.unscaledTime < keypadStatusUntilTime && !string.IsNullOrEmpty(keypadStatusMessage);
            Color statusColor = hasTemporaryStatus
                ? keypadStatusColor
                : (hasLearnedDoorCode ? new Color(0.42f, 0.92f, 0.72f) : new Color(0.95f, 0.35f, 0.35f));
            GUIStyle statusStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = statusColor }
            };
            string statusLine;
            if (hasTemporaryStatus)
            {
                statusLine = keypadStatusMessage;
            }
            else if (hasLearnedDoorCode)
            {
                string rememberedCode = string.IsNullOrEmpty(activeKeypadDoor.activeAccessCode)
                    ? ProgressionIds.DefaultBuildingASouthAccessCode
                    : activeKeypadDoor.activeAccessCode.Trim();
                statusLine = isEs
                    ? $"● Código aprendido: {rememberedCode}"
                    : $"● Learned code: {rememberedCode}";
            }
            else
            {
                statusLine = isEs ? "● BLOQUEADA — Ingresa el código" : "● LOCKED — Enter access code";
            }
            GUILayout.Label(statusLine, statusStyle, GUILayout.Height(20f));

            GUILayout.Space(6f);

            GUIStyle keyBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold
            };

            string[,] rows = new string[,]
            {
                { "1", "2", "3" },
                { "4", "5", "6" },
                { "7", "8", "9" },
                { "C", "0", "←" }
            };

            for (int r = 0; r < 4; r++)
            {
                GUILayout.BeginHorizontal();
                for (int c = 0; c < 3; c++)
                {
                    string key = rows[r, c];
                    if (GUILayout.Button(key, keyBtnStyle, GUILayout.Height(44f)))
                    {
                        if (key == "C")
                        {
                            keypadEnteredDigits = "";
                        }
                        else if (key == "←")
                        {
                            BackspaceKeypadDigit();
                        }
                        else
                        {
                            AppendKeypadDigit(key[0]);
                        }
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(4f);
            }

            GUILayout.Space(6f);

            GUIStyle submitBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.35f, 1f, 0.55f) }
            };
            if (GUILayout.Button(isEs ? "DESBLOQUEAR [Enter]" : "UNLOCK [Enter]", submitBtnStyle, GUILayout.Height(36f)))
            {
                SubmitKeypadCode();
            }

            GUILayout.Space(6f);
            GUIStyle closeBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.95f, 0.86f, 0.86f) }
            };
            if (GUILayout.Button(isEs ? "Cancelar / Cerrar [Esc]" : "Cancel / Close [Esc]", closeBtnStyle, GUILayout.Height(30f)))
            {
                CloseKeypadModal();
            }

            GUILayout.Space(6f);
            GUIStyle hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.60f, 0.66f, 0.74f) }
            };
            GUILayout.Label(
                isEs ? "Tip: También puedes escribir 0-9 en tu teclado" : "Tip: You can also type 0-9 on your keyboard",
                hintStyle);

            if (Event.current.type == EventType.Repaint)
            {
                Rect lastRect = GUILayoutUtility.GetLastRect();
                if (lastRect.yMax > 100f)
                {
                    keypadModalMeasuredHeight = Mathf.Ceil(lastRect.yMax + 34f);
                }
            }

            GUILayout.EndArea();
        }

        #endregion
    }
}
