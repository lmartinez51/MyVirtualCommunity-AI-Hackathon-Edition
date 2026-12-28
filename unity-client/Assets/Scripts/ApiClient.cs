using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace MyVirtualCommunity.Client.Api
{
    /// <summary>
    /// Lightweight, non-blocking HTTP client for communicating with the
    /// authoritative MyVirtualCommunity Node.js server.
    /// Handles server diagnostics, spatial corridor data, official border wait times,
    /// synthetic witnesses, border concierge, and business attendants.
    /// </summary>
    public class ApiClient : MonoBehaviour
    {
        [Header("Server Configuration")]
        [Tooltip("Base URL of the authoritative MyVirtualCommunity Node.js assistant server.")]
        [SerializeField]
        private string baseUrl = "http://127.0.0.1:3000";

        [Tooltip("Request timeout in seconds.")]
        [SerializeField]
        private int timeoutSeconds = 12;

        public static bool SuspendBackgroundRequests { get; set; }

        public string BaseUrl
        {
            get => baseUrl;
            set => baseUrl = value?.TrimEnd('/') ?? "http://127.0.0.1:3000";
        }

        private void Awake()
        {
            if (string.IsNullOrEmpty(baseUrl))
            {
                baseUrl = "http://127.0.0.1:3000";
            }
            else
            {
                baseUrl = baseUrl.TrimEnd('/');
            }
        }

        #region Core & Diagnostics Endpoints

        /// <summary>
        /// Queries GET /health for authoritative server and model diagnostics.
        /// </summary>
        public void GetHealth(Action<HealthResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendGetRequest<HealthResponseDto>("/health", onSuccess, onError));
        }

        /// <summary>
        /// Queries GET /api/spatial/corridor for authoritative corridor coordinates and entities.
        /// </summary>
        public void GetSpatialCorridor(Action<SpatialCorridorResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendGetRequest<SpatialCorridorResponseDto>("/api/spatial/corridor", onSuccess, onError));
        }

        #endregion

        #region Border Intelligence Endpoints (Increment 1 & 5.3)

        /// <summary>
        /// Queries GET /api/border/wait-times for official CBP pedestrian wait times (PDN vs BOTA).
        /// When bypassCache is true, requests a live refresh from official upstream observations.
        /// </summary>
        public void GetBorderWaitTimes(bool bypassCache, Action<BorderWaitTimesResponseDto> onSuccess, Action<string> onError)
        {
            string endpoint = bypassCache ? "/api/border/wait-times?refresh=true" : "/api/border/wait-times";
            StartCoroutine(SendGetRequest<BorderWaitTimesResponseDto>(endpoint, dto =>
            {
                // Verify observations presence
                onSuccess?.Invoke(dto);
            }, onError, postProcessAction: (dto, rawJson) =>
            {
                PostProcessBorderWaitTimes(dto, rawJson);
            }));
        }

        private void PostProcessBorderWaitTimes(BorderWaitTimesResponseDto dto, string rawJson)
        {
            if (dto?.comparison?.observations == null || string.IsNullOrEmpty(rawJson)) return;

            // Check if pasoDelNorte delayMinutes was null in raw JSON
            int pdnIdx = rawJson.IndexOf("\"pasoDelNorte\"", StringComparison.OrdinalIgnoreCase);
            if (pdnIdx >= 0)
            {
                int endIdx = rawJson.IndexOf("\"bridgeOfTheAmericas\"", pdnIdx, StringComparison.OrdinalIgnoreCase);
                string pdnSlice = endIdx > pdnIdx ? rawJson.Substring(pdnIdx, endIdx - pdnIdx) : rawJson.Substring(pdnIdx);
                if (pdnSlice.Contains("\"delayMinutes\":null") || pdnSlice.Contains("\"delayMinutes\": null"))
                {
                    if (dto.comparison.observations.pasoDelNorte != null)
                    {
                        dto.comparison.observations.pasoDelNorte.hasDelayMinutes = false;
                    }
                }
            }

            // Check if bridgeOfTheAmericas delayMinutes was null in raw JSON
            int botaIdx = rawJson.IndexOf("\"bridgeOfTheAmericas\"", StringComparison.OrdinalIgnoreCase);
            if (botaIdx >= 0)
            {
                string botaSlice = rawJson.Substring(botaIdx);
                if (botaSlice.Contains("\"delayMinutes\":null") || botaSlice.Contains("\"delayMinutes\": null"))
                {
                    if (dto.comparison.observations.bridgeOfTheAmericas != null)
                    {
                        dto.comparison.observations.bridgeOfTheAmericas.hasDelayMinutes = false;
                    }
                }
            }
        }

        #endregion

        #region Conversational Endpoints (Increment 2, 3, 4, & 5.3)

        /// <summary>
        /// Calls POST /api/border/concierge/chat for grounded Elena Ramos traveler guidance.
        /// </summary>
        public void AskConcierge(AskConciergeRequestDto request, Action<AskConciergeResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendPostRequest<AskConciergeRequestDto, AskConciergeResponseDto>(
                "/api/border/concierge/chat",
                request,
                onSuccess,
                onError
            ));
        }

        /// <summary>
        /// Calls POST /api/border/witnesses/chat for conversations with synthetic witnesses (Mateo, Sofia, Héctor).
        /// </summary>
        public void ChatWithWitness(WitnessChatRequestDto request, Action<WitnessChatResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendPostRequest<WitnessChatRequestDto, WitnessChatResponseDto>(
                "/api/border/witnesses/chat",
                request,
                onSuccess,
                onError
            ));
        }

        /// <summary>
        /// Calls POST /api/businesses/attendants/chat for storefront attendants (Carlos Méndez, Valeria Domínguez).
        /// </summary>
        public void ChatWithAttendant(BusinessAttendantChatRequestDto request, Action<BusinessAttendantChatResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendPostRequest<BusinessAttendantChatRequestDto, BusinessAttendantChatResponseDto>(
                "/api/businesses/attendants/chat",
                request,
                onSuccess,
                onError
            ));
        }

        /// <summary>
        /// Calls GET /api/world/peripheral-npcs/el-riman/state for El Riman's deterministic peripheral presence &amp; crutch route.
        /// </summary>
        public void GetElRimanState(string playerId, Action<ElRimanStateResponseDto> onSuccess, Action<string> onError)
        {
            string endpoint = string.IsNullOrEmpty(playerId)
                ? "/api/world/peripheral-npcs/el-riman/state"
                : $"/api/world/peripheral-npcs/el-riman/state?playerId={Uri.EscapeDataString(playerId)}";
            StartCoroutine(SendGetRequest<ElRimanStateResponseDto>(endpoint, onSuccess, onError));
        }

        /// <summary>
        /// Calls POST /api/world/peripheral-npcs/el-riman/chat for grounded AI conversations with El Riman.
        /// </summary>
        public void ChatWithElRiman(ElRimanChatRequestDto request, Action<ElRimanChatResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendPostRequest<ElRimanChatRequestDto, ElRimanChatResponseDto>(
                "/api/world/peripheral-npcs/el-riman/chat",
                request,
                onSuccess,
                onError
            ));
        }

        /// <summary>
        /// Calls GET /api/world/peripheral-npcs/el-yuri/state for El Yuri's deterministic noon cotton-candy route.
        /// </summary>
        public void GetElYuriState(string playerId, Action<ElYuriStateResponseDto> onSuccess, Action<string> onError)
        {
            string endpoint = string.IsNullOrEmpty(playerId)
                ? "/api/world/peripheral-npcs/el-yuri/state"
                : $"/api/world/peripheral-npcs/el-yuri/state?playerId={Uri.EscapeDataString(playerId)}";
            StartCoroutine(SendGetRequest<ElYuriStateResponseDto>(endpoint, onSuccess, onError));
        }

        /// <summary>
        /// Calls POST /api/world/peripheral-npcs/el-yuri/buy for a simulated 30-peso cotton candy purchase.
        /// </summary>
        public void BuyElYuriCottonCandy(ElYuriBuyRequestDto request, Action<ElYuriBuyResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendPostRequest<ElYuriBuyRequestDto, ElYuriBuyResponseDto>(
                "/api/world/peripheral-npcs/el-yuri/buy",
                request,
                onSuccess,
                onError
            ));
        }

        /// <summary>
        /// Calls POST /api/world/peripheral-npcs/el-yuri/chat for colloquial conversations with El Yuri.
        /// </summary>
        public void ChatWithElYuri(ElYuriChatRequestDto request, Action<ElYuriChatResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendPostRequest<ElYuriChatRequestDto, ElYuriChatResponseDto>(
                "/api/world/peripheral-npcs/el-yuri/chat",
                request,
                onSuccess,
                onError
            ));
        }

        /// <summary>
        /// Calls GET /api/world/peripheral-npcs/el-guero-mustang/state for El Güero Mustang's 10:00 AM street-only route.
        /// </summary>
        public void GetElGueroMustangState(string playerId, Action<ElGueroMustangStateResponseDto> onSuccess, Action<string> onError)
        {
            string endpoint = string.IsNullOrEmpty(playerId)
                ? "/api/world/peripheral-npcs/el-guero-mustang/state"
                : $"/api/world/peripheral-npcs/el-guero-mustang/state?playerId={Uri.EscapeDataString(playerId)}";
            StartCoroutine(SendGetRequest<ElGueroMustangStateResponseDto>(endpoint, onSuccess, onError));
        }

        /// <summary>
        /// Calls POST /api/world/peripheral-npcs/el-guero-mustang/chat (ready for future activation when [E] is enabled).
        /// </summary>
        public void ChatWithElGueroMustang(ElGueroMustangChatRequestDto request, Action<ElGueroMustangChatResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendPostRequest<ElGueroMustangChatRequestDto, ElGueroMustangChatResponseDto>(
                "/api/world/peripheral-npcs/el-guero-mustang/chat",
                request,
                onSuccess,
                onError
            ));
        }

        /// <summary>
        /// Calls GET /api/world/peripheral-npcs/el-senor-de-los-suelos/state for
        /// El Señor de Los Suelos' deterministic peripheral presence &amp; route
        /// (23:50 arrival, 300 s wait at El Nudo, 60 s door window).
        /// </summary>
        public void GetElSenorState(string playerId, Action<ElSenorStateResponseDto> onSuccess, Action<string> onError)
        {
            string endpoint = string.IsNullOrEmpty(playerId)
                ? "/api/world/peripheral-npcs/el-senor-de-los-suelos/state"
                : $"/api/world/peripheral-npcs/el-senor-de-los-suelos/state?playerId={Uri.EscapeDataString(playerId)}";
            StartCoroutine(SendGetRequest<ElSenorStateResponseDto>(endpoint, onSuccess, onError));
        }

        /// <summary>
        /// Calls POST /api/world/peripheral-npcs/el-senor-de-los-suelos/chat for
        /// grounded AI conversations with El Señor de Los Suelos.
        /// </summary>
        public void ChatWithElSenor(ElSenorChatRequestDto request, Action<ElSenorChatResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendPostRequest<ElSenorChatRequestDto, ElSenorChatResponseDto>(
                "/api/world/peripheral-npcs/el-senor-de-los-suelos/chat",
                request,
                onSuccess,
                onError
            ));
        }

        /// <summary>
        /// Calls POST /api/world/peripheral-npcs/el-senor-de-los-suelos/pay for the
        /// simulated payment of ONE crossing with El Señor de Los Suelos.
        /// The payment buys a single crossing, never the tunnel key; the local
        /// progression flag is recorded by the caller (FirstPersonPlayer) so the
        /// affordance also works while the server is unreachable.
        /// </summary>
        public void SetElSenorMoney(ElSenorPayRequestDto request, Action<ElSenorPayResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendPostRequest<ElSenorPayRequestDto, ElSenorPayResponseDto>(
                "/api/world/peripheral-npcs/el-senor-de-los-suelos/pay",
                request,
                onSuccess,
                onError
            ));
        }

        /// <summary>
        /// Calls POST /api/world/bonanza-sign to retrieve the authoritative hidden-in-plain-sight
        /// historical exchange rate shown on the unpowered Cambios Bonanza board.
        /// </summary>
        public void GetBonanzaSign(Action<BonanzaSecretSignResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendGetRequest<BonanzaSecretSignResponseDto>("/api/world/bonanza-sign", onSuccess, onError));
        }

        /// <summary>
        /// Calls POST /api/remanencia/laptop/conversation for the independent workstation AI character (07.42).
        /// Bypasses background-request suspension so player-initiated interactive chat inside Level 0 works cleanly.
        /// </summary>
        public void ChatWithRemanenciaLaptop(
            RemanenciaLaptopConversationRequestDto request,
            Action<RemanenciaLaptopConversationResponseDto> onSuccess,
            Action<string> onError)
        {
            StartCoroutine(SendPostRequest<RemanenciaLaptopConversationRequestDto, RemanenciaLaptopConversationResponseDto>(
                "/api/remanencia/laptop/conversation",
                request,
                onSuccess,
                onError,
                bypassBackgroundSuspension: true
            ));
        }

        /// <summary>
        /// Calls POST /api/remanencia/hotel/conversation for the 07.54 Hotel de las Palomas entity call.
        /// Bypasses background-request suspension so player-initiated interactive calls inside Level 0 work cleanly.
        /// </summary>
        public void TalkToRemanenciaHotel(
            RemanenciaHotelConversationRequestDto request,
            Action<RemanenciaHotelConversationResponseDto> onSuccess,
            Action<string> onError)
        {
            StartCoroutine(SendPostRequest<RemanenciaHotelConversationRequestDto, RemanenciaHotelConversationResponseDto>(
                "/api/remanencia/hotel/conversation",
                request,
                onSuccess,
                onError,
                bypassBackgroundSuspension: true
            ));
        }

        /// <summary>
        /// Calls POST /api/remanencia/source-evidence/evaluate for diagnostic Shadow Mode source evaluation (07.43B).
        /// Independent from Camila dialogue generation and never writes progression or UI state.
        /// </summary>
        public void EvaluateRemanenciaSourceEvidence(
            RemanenciaSourceEvidenceRequestDto request,
            Action<RemanenciaSourceEvidenceResponseDto> onSuccess,
            Action<string> onError)
        {
            StartCoroutine(SendPostRequest<RemanenciaSourceEvidenceRequestDto, RemanenciaSourceEvidenceResponseDto>(
                "/api/remanencia/source-evidence/evaluate",
                request,
                onSuccess,
                onError,
                bypassBackgroundSuspension: true
            ));
        }

        #endregion

        #region Citizen Reporting Endpoints (Increment 5.11)

        /// <summary>
        /// Calls GET /api/citizen-reports/representative to retrieve Patricia Morales profile & prompts.
        /// </summary>
        public void GetCitizenRepresentative(Action<CitizenRepresentativeResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendGetRequest<CitizenRepresentativeResponseDto>(
                "/api/citizen-reports/representative",
                onSuccess,
                onError
            ));
        }

        /// <summary>
        /// Calls POST /api/citizen-reports/draft to analyze evidence via SAM 3.1 & Muse Spark 1.3.
        /// </summary>
        public void DraftCitizenReport(CitizenReportDraftRequestDto request, Action<CitizenReportDraftResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendPostRequest<CitizenReportDraftRequestDto, CitizenReportDraftResponseDto>(
                "/api/citizen-reports/draft",
                request,
                onSuccess,
                onError
            ));
        }

        /// <summary>
        /// Calls POST /api/citizen-reports/submit to register the authoritative report into World Core.
        /// </summary>
        public void SubmitCitizenReport(CitizenReportSubmitRequestDto request, Action<CitizenReportSubmitResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendPostRequest<CitizenReportSubmitRequestDto, CitizenReportSubmitResponseDto>(
                "/api/citizen-reports/submit",
                request,
                onSuccess,
                onError
            ));
        }

        /// <summary>
        /// Retrieves the authoritative activity state of an individual NPC.
        /// </summary>
        public void GetNpcActivity(string npcId, Action<NpcActivityResponseDto> onSuccess, Action<string> onError)
        {
            string endpoint = $"/api/world/npcs/{Uri.EscapeDataString(npcId)}/activity";
            StartCoroutine(SendGetRequest<NpcActivityResponseDto>(endpoint, onSuccess, onError));
        }

        /// <summary>
        /// Retrieves the authoritative activity roster summary and snapshot for all corridor NPCs.
        /// </summary>
        public void GetNpcRosterActivity(Action<NpcRosterActivityResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendGetRequest<NpcRosterActivityResponseDto>("/api/world/npcs/activity", onSuccess, onError));
        }

        /// <summary>
        /// Retrieves the authoritative time-of-day environmental lighting snapshot.
        /// </summary>
        public void GetWorldEnvironment(Action<WorldEnvironmentResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendGetRequest<WorldEnvironmentResponseDto>("/api/world/environment", onSuccess, onError));
        }

        /// <summary>
        /// Retrieves the authoritative meteorological observation for Ciudad Juárez Centro from the backend.
        /// </summary>
        public void GetWorldWeather(bool bypassCache, Action<WorldWeatherResponseDto> onSuccess, Action<string> onError)
        {
            string endpoint = bypassCache ? "/api/world/weather?refresh=true" : "/api/world/weather";
            StartCoroutine(SendGetRequest<WorldWeatherResponseDto>(endpoint, onSuccess, onError, postProcessAction: (dto, rawJson) =>
            {
                PostProcessWorldWeather(dto, rawJson);
            }));
        }

        private void PostProcessWorldWeather(WorldWeatherResponseDto dto, string rawJson)
        {
            if (dto?.weather == null || string.IsNullOrEmpty(rawJson)) return;
            dto.weather.hasTemperature = !rawJson.Contains("\"temperatureCelsius\":null") && !rawJson.Contains("\"temperatureCelsius\": null");
            dto.weather.hasApparentTemperature = !rawJson.Contains("\"apparentTemperatureCelsius\":null") && !rawJson.Contains("\"apparentTemperatureCelsius\": null");
            dto.weather.hasHumidity = !rawJson.Contains("\"relativeHumidityPercent\":null") && !rawJson.Contains("\"relativeHumidityPercent\": null");
            dto.weather.hasWindSpeed = !rawJson.Contains("\"windSpeedKmh\":null") && !rawJson.Contains("\"windSpeedKmh\": null");
        }

        /// <summary>
        /// Retrieves the authoritative USD -> MXN border cash exchange rate observation from the backend.
        /// </summary>
        public void GetWorldExchangeRate(bool bypassCache, Action<WorldExchangeRateResponseDto> onSuccess, Action<string> onError)
        {
            string endpoint = bypassCache ? "/api/world/exchange-rate?refresh=true" : "/api/world/exchange-rate";
            StartCoroutine(SendGetRequest<WorldExchangeRateResponseDto>(endpoint, onSuccess, onError, postProcessAction: (dto, rawJson) =>
            {
                if (dto?.exchangeRate == null || string.IsNullOrEmpty(rawJson)) return;
                dto.exchangeRate.hasBuyRate = !rawJson.Contains("\"buyRate\":null") && !rawJson.Contains("\"buyRate\": null");
                dto.exchangeRate.hasSellRate = !rawJson.Contains("\"sellRate\":null") && !rawJson.Contains("\"sellRate\": null");
            }));
        }

        /// <summary>
        /// Retrieves the authoritative Gateway Arch billboard video playlist from the backend.
        /// </summary>
        public void GetArchPlaylist(Action<ArchPlaylistResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendGetRequest<ArchPlaylistResponseDto>("/api/world/arch-playlist", onSuccess, onError));
        }

        /// <summary>
        /// Retrieves authoritative business operational open/closed status from GET /api/businesses/:id/status.
        /// Used by storefront roll-up shutters to stay synchronized with authoritative backend business hours.
        /// </summary>
        public void GetBusinessStatus(string businessId, Action<BusinessStatusResponseDto> onSuccess, Action<string> onError)
        {
            if (string.IsNullOrEmpty(businessId))
            {
                onError?.Invoke("businessId cannot be empty");
                return;
            }
            string endpoint = $"/api/businesses/{Uri.EscapeDataString(businessId)}/status";
            StartCoroutine(SendGetRequest<BusinessStatusResponseDto>(endpoint, onSuccess, onError));
        }

        /// <summary>
        /// Resolves a server-relative path (such as /api/media/arch/camila_loop.mp4) to a full URL.
        /// </summary>
        public string ResolveUrl(string relativeOrAbsoluteUrl)
        {
            if (string.IsNullOrEmpty(relativeOrAbsoluteUrl)) return "";
            if (relativeOrAbsoluteUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                relativeOrAbsoluteUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return relativeOrAbsoluteUrl;
            }
            string root = string.IsNullOrEmpty(baseUrl) ? "http://127.0.0.1:3000" : baseUrl.TrimEnd('/');
            string path = relativeOrAbsoluteUrl.StartsWith("/") ? relativeOrAbsoluteUrl : "/" + relativeOrAbsoluteUrl;
            return root + path;
        }

        /// <summary>
        /// Retrieves authoritative spatial waypoint movement state for a specific NPC.
        /// </summary>
        public void GetNpcMovement(string npcId, Action<NpcMovementResponseDto> onSuccess, Action<string> onError)
        {
            if (string.IsNullOrEmpty(npcId))
            {
                onError?.Invoke("npcId cannot be empty");
                return;
            }
            StartCoroutine(SendGetRequest<NpcMovementResponseDto>($"/api/world/npcs/{Uri.EscapeDataString(npcId)}/movement", onSuccess, onError));
        }

        /// <summary>
        /// Retrieves authoritative spatial waypoint movement roster for all corridor NPCs.
        /// </summary>
        public void GetNpcRosterMovement(Action<NpcRosterMovementResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendGetRequest<NpcRosterMovementResponseDto>("/api/world/npcs/movement", onSuccess, onError));
        }

        /// <summary>
        /// Retrieves authoritative interaction context and spatial demeanor for a specific NPC (Increment 5.17.0).
        /// </summary>
        public void GetNpcInteractionContext(string npcId, Action<NpcInteractionContextResponseDto> onSuccess, Action<string> onError)
        {
            if (string.IsNullOrEmpty(npcId))
            {
                onError?.Invoke("npcId cannot be empty");
                return;
            }
            StartCoroutine(SendGetRequest<NpcInteractionContextResponseDto>($"/api/world/npcs/{Uri.EscapeDataString(npcId)}/interaction-context", onSuccess, onError));
        }

        /// <summary>
        /// Retrieves authoritative interaction context roster across all corridor NPCs (Increment 5.17.0 / 5.20.0 / 5.21.0).
        /// </summary>
        public void GetNpcRosterInteractionContext(
            Action<NpcRosterInteractionContextResponseDto> onSuccess,
            Action<string> onError,
            string playerId = "player-1",
            string activePlayerInteractionNpcId = null)
        {
            string query = string.IsNullOrEmpty(playerId)
                ? ""
                : $"?playerId={UnityEngine.Networking.UnityWebRequest.EscapeURL(playerId)}";
            if (!string.IsNullOrEmpty(activePlayerInteractionNpcId))
            {
                string sep = string.IsNullOrEmpty(query) ? "?" : "&";
                query += $"{sep}activePlayerInteractionNpcId={UnityEngine.Networking.UnityWebRequest.EscapeURL(activePlayerInteractionNpcId)}";
            }
            StartCoroutine(SendGetRequest<NpcRosterInteractionContextResponseDto>($"/api/world/npcs/interaction-context{query}", onSuccess, onError));
        }

        /// <summary>
        /// Retrieves aggregate authoritative social awareness roster across all corridor NPCs (Increment 5.20.0).
        /// </summary>
        public void GetNpcRosterSocialAwareness(Action<NpcRosterSocialAwarenessResponseDto> onSuccess, Action<string> onError, string playerId = "player-1")
        {
            string query = string.IsNullOrEmpty(playerId) ? "" : $"?playerId={Uri.EscapeDataString(playerId)}";
            StartCoroutine(SendGetRequest<NpcRosterSocialAwarenessResponseDto>($"/api/world/npcs/social-awareness{query}", onSuccess, onError));
        }

        /// <summary>
        /// Retrieves authoritative social awareness context for an individual canonical NPC (Increment 5.20.0).
        /// </summary>
        public void GetNpcSocialAwareness(string npcId, Action<NpcSocialAwarenessResponseDto> onSuccess, Action<string> onError, string playerId = "player-1")
        {
            if (string.IsNullOrEmpty(npcId))
            {
                onError?.Invoke("npcId cannot be empty");
                return;
            }
            string query = string.IsNullOrEmpty(playerId) ? "" : $"?playerId={Uri.EscapeDataString(playerId)}";
            StartCoroutine(SendGetRequest<NpcSocialAwarenessResponseDto>($"/api/world/npcs/{Uri.EscapeDataString(npcId)}/social-awareness{query}", onSuccess, onError));
        }

        /// <summary>
        /// Retrieves aggregate autonomous NPC-to-NPC social interaction lifecycle state across all corridor NPCs (Increment 5.21.0).
        /// </summary>
        public void GetNpcRosterSocialInteractions(
            Action<NpcRosterSocialInteractionsResponseDto> onSuccess,
            Action<string> onError,
            string playerId = "player-1",
            string activePlayerInteractionNpcId = null)
        {
            string query = string.IsNullOrEmpty(playerId) ? "" : $"?playerId={Uri.EscapeDataString(playerId)}";
            if (!string.IsNullOrEmpty(activePlayerInteractionNpcId))
            {
                string sep = string.IsNullOrEmpty(query) ? "?" : "&";
                query += $"{sep}activePlayerInteractionNpcId={Uri.EscapeDataString(activePlayerInteractionNpcId)}";
            }
            StartCoroutine(SendGetRequest<NpcRosterSocialInteractionsResponseDto>($"/api/world/npcs/social-interactions{query}", onSuccess, onError));
        }

        /// <summary>
        /// Retrieves authoritative social interaction participation for a single canonical NPC (Increment 5.21.0).
        /// </summary>
        public void GetNpcSocialInteraction(
            string npcId,
            Action<NpcSocialInteractionResponseDto> onSuccess,
            Action<string> onError,
            string playerId = "player-1",
            string activePlayerInteractionNpcId = null)
        {
            if (string.IsNullOrEmpty(npcId))
            {
                onError?.Invoke("npcId cannot be empty");
                return;
            }
            string query = string.IsNullOrEmpty(playerId) ? "" : $"?playerId={Uri.EscapeDataString(playerId)}";
            if (!string.IsNullOrEmpty(activePlayerInteractionNpcId))
            {
                string sep = string.IsNullOrEmpty(query) ? "?" : "&";
                query += $"{sep}activePlayerInteractionNpcId={Uri.EscapeDataString(activePlayerInteractionNpcId)}";
            }
            StartCoroutine(SendGetRequest<NpcSocialInteractionResponseDto>($"/api/world/npcs/{Uri.EscapeDataString(npcId)}/social-interaction{query}", onSuccess, onError));
        }

        /// <summary>
        /// Submits normalized planar movement intent to the authoritative World Core (Increment 5.18.0.1).
        /// Never sends absolute client positions, speeds, or client delta times.
        /// </summary>
        public void SendPlayerMovementIntent(
            string playerId,
            Vector2 planarDirectionXZ,
            bool isSprinting,
            int sequenceNumber,
            Action<PlayerMovementIntentResponseDto> onSuccess,
            Action<string> onError)
        {
            if (string.IsNullOrEmpty(playerId))
            {
                onError?.Invoke("playerId cannot be empty");
                return;
            }

            Vector2 clampedDir = planarDirectionXZ.sqrMagnitude > 1.0f ? planarDirectionXZ.normalized : planarDirectionXZ;
            var payload = new PlayerMovementIntentRequestDto
            {
                direction = new PlanarDirectionDto
                {
                    x = clampedDir.x,
                    z = clampedDir.y
                },
                movementMode = isSprinting ? "sprint" : "walk",
                sequenceNumber = sequenceNumber
            };
            StartCoroutine(SendPostRequest<PlayerMovementIntentRequestDto, PlayerMovementIntentResponseDto>(
                $"/api/world/players/{Uri.EscapeDataString(playerId)}/movement",
                payload,
                onSuccess,
                onError));
        }

        /// <summary>
        /// Requests server-authoritative validation before opening an NPC interaction (Increment 5.18.0).
        /// Sends only minimum intent/identity fields; never supplies client coordinates, availability, or distance.
        /// </summary>
        public void ValidateNpcInteraction(
            string playerId,
            string npcId,
            string intent,
            string requestId,
            Action<NpcInteractionValidationResponseDto> onSuccess,
            Action<string> onError)
        {
            if (string.IsNullOrEmpty(playerId) || string.IsNullOrEmpty(npcId))
            {
                onError?.Invoke("playerId and npcId are required");
                return;
            }
            var payload = new NpcInteractionValidationRequestDto
            {
                playerId = playerId,
                npcId = npcId,
                intent = string.IsNullOrEmpty(intent) ? "talk" : intent,
                requestId = requestId ?? ""
            };
            StartCoroutine(SendPostRequest<NpcInteractionValidationRequestDto, NpcInteractionValidationResponseDto>(
                $"/api/world/npcs/{Uri.EscapeDataString(npcId)}/interact",
                payload,
                onSuccess,
                onError));
        }

        /// <summary>
        /// Releases an active player-initiated NPC interaction movement suspension (Increment 5.22.0 Subsystem A3).
        /// </summary>
        public void EndNpcInteraction(
            string playerId,
            string npcId,
            Action<EndNpcInteractionResponseDto> onSuccess = null,
            Action<string> onError = null)
        {
            if (string.IsNullOrEmpty(playerId) || string.IsNullOrEmpty(npcId))
            {
                onError?.Invoke("playerId and npcId are required");
                return;
            }
            var payload = new EndNpcInteractionRequestDto
            {
                playerId = playerId,
                npcId = npcId
            };
            StartCoroutine(SendPostRequest<EndNpcInteractionRequestDto, EndNpcInteractionResponseDto>(
                "/api/world/interactions/end",
                payload,
                onSuccess,
                onError));
        }

        /// <summary>
        /// Retrieves the authoritative physical barrier status (open/closed) for the 4 bridge toll lanes.
        /// </summary>
        public void GetBorderLaneBarriers(Action<BorderLaneBarriersResponseDto> onSuccess, Action<string> onError)
        {
            StartCoroutine(SendGetRequest<BorderLaneBarriersResponseDto>("/api/border/lane-barriers", onSuccess, onError));
        }

        /// <summary>
        /// Updates the physical barrier status (open/closed) for a specific bridge toll lane.
        /// </summary>
        public void SetBorderLaneBarrierStatus(string laneId, string status, string reason, Action<BorderLaneBarrierMutationResponseDto> onSuccess, Action<string> onError)
        {
            if (string.IsNullOrEmpty(laneId))
            {
                onError?.Invoke("laneId cannot be empty");
                return;
            }
            var payload = new BorderLaneBarrierMutationRequestDto
            {
                status = status,
                reason = reason
            };
            StartCoroutine(SendPostRequest<BorderLaneBarrierMutationRequestDto, BorderLaneBarrierMutationResponseDto>(
                $"/api/border/lane-barriers/{Uri.EscapeDataString(laneId)}",
                payload,
                onSuccess,
                onError));
        }

        public void GetSecretVaultStatus(string playerId, Action<SecretVaultStatusResponseDto> onSuccess, Action<string> onError)
        {
            string pid = string.IsNullOrEmpty(playerId) ? "player-1" : playerId;
            StartCoroutine(SendGetRequest<SecretVaultStatusResponseDto>(
                $"/api/secret-vault/status?playerId={Uri.EscapeDataString(pid)}",
                onSuccess,
                onError));
        }

        public void EnterSecretVault(string playerId, Action<SecretVaultStatusResponseDto> onSuccess, Action<string> onError)
        {
            var payload = new SecretVaultOccupancyRequestDto
            {
                playerId = string.IsNullOrEmpty(playerId) ? "player-1" : playerId
            };
            StartCoroutine(SendPostRequest<SecretVaultOccupancyRequestDto, SecretVaultStatusResponseDto>(
                "/api/secret-vault/enter",
                payload,
                onSuccess,
                onError));
        }

        public void LeaveSecretVault(
            string playerId,
            Action<SecretVaultStatusResponseDto> onSuccess = null,
            Action<string> onError = null,
            string returnAnchor = "hotel_street_exit")
        {
            var payload = new SecretVaultOccupancyRequestDto
            {
                playerId = string.IsNullOrEmpty(playerId) ? "player-1" : playerId,
                returnAnchor = string.IsNullOrEmpty(returnAnchor) ? "hotel_street_exit" : returnAnchor
            };
            StartCoroutine(SendPostRequest<SecretVaultOccupancyRequestDto, SecretVaultStatusResponseDto>(
                "/api/secret-vault/leave",
                payload,
                onSuccess,
                onError));
        }

        #endregion

        #region HTTP Request Pipeline

        private IEnumerator SendGetRequest<T>(
            string endpoint,
            Action<T> onSuccess,
            Action<string> onError,
            Action<T, string> postProcessAction = null)
        {
            if (SuspendBackgroundRequests)
            {
                yield break;
            }

            string url = $"{BaseUrl}{endpoint}";

            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                request.timeout = timeoutSeconds;
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Accept", "application/json");

                yield return request.SendWebRequest();

                HandleResponse(request, endpoint, url, onSuccess, onError, postProcessAction);
            }
        }

        private IEnumerator SendPostRequest<TReq, TRes>(
            string endpoint,
            TReq requestPayload,
            Action<TRes> onSuccess,
            Action<string> onError,
            Action<TRes, string> postProcessAction = null,
            bool bypassBackgroundSuspension = false)
        {
            if (SuspendBackgroundRequests && !bypassBackgroundSuspension)
            {
                yield break;
            }

            string url = $"{BaseUrl}{endpoint}";
            string jsonBody = JsonUtility.ToJson(requestPayload);
            if (requestPayload is CitizenReportDraftRequestDto draftReq && draftReq.image == null)
            {
                // JsonUtility instantiates default instances for null nested Serializable classes.
                // Normalize empty dummy image block to explicit null on the wire.
                jsonBody = jsonBody.Replace("\"image\":{\"fileName\":\"\",\"mimeType\":\"\",\"base64\":\"\"}", "\"image\":null");
                jsonBody = jsonBody.Replace("\"image\":{\"base64\":\"\",\"fileName\":\"\",\"mimeType\":\"\"}", "\"image\":null");
            }
            byte[] bodyBytes = Encoding.UTF8.GetBytes(jsonBody);

            using (UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(bodyBytes);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = timeoutSeconds;
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Accept", "application/json");

                yield return request.SendWebRequest();

                HandleResponse(request, endpoint, url, onSuccess, onError, postProcessAction);
            }
        }

        private void HandleResponse<T>(
            UnityWebRequest request,
            string endpoint,
            string url,
            Action<T> onSuccess,
            Action<string> onError,
            Action<T, string> postProcessAction)
        {
            if (request.result == UnityWebRequest.Result.ConnectionError)
            {
                string msg = $"Connection failed to {url}: {request.error}. Ensure the Node.js server is running on {BaseUrl}.";
                Debug.LogWarning($"[ApiClient] {msg}");
                onError?.Invoke(msg);
                return;
            }

            if (request.result == UnityWebRequest.Result.ProtocolError)
            {
                string rawResponse = request.downloadHandler?.text ?? string.Empty;
                string errorDetail = ParseApiErrorMessage(rawResponse) ?? request.error;
                string msg = $"HTTP {(int)request.responseCode} ({request.responseCode}) from {endpoint}: {errorDetail}";
                Debug.LogWarning($"[ApiClient] {msg}");
                onError?.Invoke(msg);
                return;
            }

            if (request.result == UnityWebRequest.Result.DataProcessingError)
            {
                string msg = $"Data processing error for {url}: {request.error}";
                Debug.LogError($"[ApiClient] {msg}");
                onError?.Invoke(msg);
                return;
            }

            string json = request.downloadHandler?.text;
            if (string.IsNullOrEmpty(json))
            {
                string msg = $"Received empty response payload from {endpoint}.";
                Debug.LogWarning($"[ApiClient] {msg}");
                onError?.Invoke(msg);
                return;
            }

            T resultDto;
            try
            {
                resultDto = JsonUtility.FromJson<T>(json);
            }
            catch (Exception ex)
            {
                string msg = $"Failed to parse JSON response from {endpoint}: {ex.Message}";
                Debug.LogError($"[ApiClient] {msg}\nRaw payload:\n{json}");
                onError?.Invoke(msg);
                return;
            }

            if (resultDto == null)
            {
                string msg = $"Deserialized payload was null for {endpoint}.";
                Debug.LogError($"[ApiClient] {msg}");
                onError?.Invoke(msg);
                return;
            }

            postProcessAction?.Invoke(resultDto, json);
            onSuccess?.Invoke(resultDto);
        }

        private static string ParseApiErrorMessage(string rawJson)
        {
            if (string.IsNullOrEmpty(rawJson)) return null;
            try
            {
                var errObj = JsonUtility.FromJson<ApiErrorResponseDto>(rawJson);
                if (errObj != null && errObj.error != null && !string.IsNullOrEmpty(errObj.error.message))
                {
                    return $"[{errObj.error.code}] {errObj.error.message}";
                }
            }
            catch
            {
                // Fallback to standard HTTP status
            }
            return null;
        }

        #endregion
    }
}
