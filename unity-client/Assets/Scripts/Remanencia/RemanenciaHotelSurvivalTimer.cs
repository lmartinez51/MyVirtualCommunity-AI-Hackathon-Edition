using System;
using MyVirtualCommunity.Client.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Client.Remanencia
{
    public enum HotelTimerVisualState
    {
        Normal = 0,
        Warning = 1,
        Critical = 2
    }

    /// <summary>
    /// Session-scoped 15-minute (900s) survival countdown inside Hotel de las Palomas (Remanencia).
    /// Starts only after entry into the Hotel completes, pauses while the game/menu is paused,
    /// stops immediately when exiting or transitioning out, never persists across visits,
    /// and cleanly locks player controls with a retryable failure overlay at 00:00.
    /// </summary>
    public sealed class RemanenciaHotelSurvivalTimer : MonoBehaviour
    {
        public const float DefaultDurationSeconds = 900f;
        public const float WarningThresholdSeconds = 300f;
        public const float CriticalThresholdSeconds = 60f;

        private const string BackroomsSceneName = "BackroomsLevel1Scene";

        private FirstPersonPlayer ownerPlayer;
        private SecretBackroomsTransitionController transitionController;

        private float totalDurationSeconds = DefaultDurationSeconds;
        private float remainingSeconds = DefaultDurationSeconds;
        private bool isSessionActive = false;
        private bool isEliminated = false;
        private bool hasRequestedSurfaceReturn = false;

        // Cached OnGUI resources (created lazily and disposed in OnDestroy)
        private Texture2D solidWhiteTex;
        private GUIStyle headerStyle;
        private GUIStyle timerDigitsStyle;
        private GUIStyle overlayTitleStyle;
        private GUIStyle overlaySubtitleStyle;
        private GUIStyle overlayBodyStyle;
        private GUIStyle retryButtonStyle;
        private int cachedCountdownWholeSeconds = -1;
        private string cachedCountdownText = "15:00";

        public float TotalDurationSeconds => totalDurationSeconds;
        public float RemainingSeconds => remainingSeconds;
        public float NormalizedRemaining => totalDurationSeconds > 1e-4f
            ? Mathf.Clamp01(remainingSeconds / totalDurationSeconds)
            : 0f;
        public bool IsSessionActive => isSessionActive;
        public bool IsEliminated => isEliminated;
        public bool HasRequestedSurfaceReturn => hasRequestedSurfaceReturn;
        public bool ShouldLockPlayerControls => isEliminated;
        public bool IsPaused => isSessionActive && !isEliminated && EvaluatePauseState();

        public HotelTimerVisualState VisualState => ComputeVisualState(remainingSeconds);

        public static HotelTimerVisualState ComputeVisualState(float secondsRemaining)
        {
            if (secondsRemaining <= CriticalThresholdSeconds) return HotelTimerVisualState.Critical;
            if (secondsRemaining <= WarningThresholdSeconds) return HotelTimerVisualState.Warning;
            return HotelTimerVisualState.Normal;
        }

        public static string FormatCountdown(float secondsRemaining)
        {
            int clampedSeconds = Mathf.CeilToInt(Mathf.Max(0f, secondsRemaining));
            int minutes = clampedSeconds / 60;
            int seconds = clampedSeconds % 60;
            return $"{minutes:00}:{seconds:00}";
        }

        public void Initialize(FirstPersonPlayer player, SecretBackroomsTransitionController transition = null)
        {
            ownerPlayer = player;
            if (transition != null)
            {
                transitionController = transition;
            }
        }

        private void Awake()
        {
            if (ownerPlayer == null)
            {
                ownerPlayer = GetComponent<FirstPersonPlayer>();
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            bool activelyInsideHotel = EvaluateActiveHotelPresence();

            if (!activelyInsideHotel)
            {
                // Exiting, transitioning out, or outside in Ciudad Juarez -> stop & clear cleanly.
                // Never trigger elimination during or after an exit transition.
                if (isSessionActive || isEliminated)
                {
                    StopAndClearSession();
                }
                return;
            }

            if (!isSessionActive && !isEliminated)
            {
                StartFreshVisit(DefaultDurationSeconds);
            }

            if (!isSessionActive || isEliminated) return;
            if (EvaluatePauseState()) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            remainingSeconds = Mathf.Max(0f, remainingSeconds - dt);
            if (remainingSeconds <= 0f)
            {
                TriggerElimination();
            }
        }

        public void StartFreshVisit(float durationSeconds = DefaultDurationSeconds)
        {
            totalDurationSeconds = Mathf.Max(1f, durationSeconds);
            remainingSeconds = totalDurationSeconds;
            isSessionActive = true;
            isEliminated = false;
            hasRequestedSurfaceReturn = false;
        }

        public void StopAndClearSession()
        {
            isSessionActive = false;
            isEliminated = false;
            hasRequestedSurfaceReturn = false;
            remainingSeconds = totalDurationSeconds;
        }

        /// <summary>
        /// Deterministic countdown step for focused EditMode/PlayMode unit tests.
        /// </summary>
        public void AdvanceCountdownForTest(float deltaSeconds, bool activelyInsideHotel, bool isPaused)
        {
            if (!activelyInsideHotel)
            {
                if (isSessionActive || isEliminated)
                {
                    StopAndClearSession();
                }
                return;
            }

            if (!isSessionActive && !isEliminated)
            {
                StartFreshVisit(DefaultDurationSeconds);
            }

            if (!isSessionActive || isEliminated || isPaused || deltaSeconds <= 0f) return;

            remainingSeconds = Mathf.Max(0f, remainingSeconds - deltaSeconds);
            if (remainingSeconds <= 0f)
            {
                remainingSeconds = 0f;
                isSessionActive = false;
                isEliminated = true;
                hasRequestedSurfaceReturn = false;
                if (ownerPlayer != null)
                {
                    ownerPlayer.HandleHotelSurvivalEliminated();
                }
            }
        }

        private bool EvaluateActiveHotelPresence()
        {
            if (transitionController == null)
            {
                transitionController = FindFirstObjectByType<SecretBackroomsTransitionController>();
            }

            if (transitionController != null)
            {
                // Authoritative check: strictly true ONLY after arrival inside Hotel completes
                // and strictly false during Ciudad Juarez gameplay or any entry/exit transition.
                return transitionController.IsPlayerActivelyInRemanencia;
            }

            // Fallback solely for direct standalone playtesting of BackroomsLevel1Scene with a player present.
            Scene activeScene = SceneManager.GetActiveScene();
            return ownerPlayer != null &&
                   activeScene.IsValid() &&
                   string.Equals(activeScene.name, BackroomsSceneName, StringComparison.Ordinal);
        }

        private bool EvaluatePauseState()
        {
            if (Time.timeScale <= 0f) return true;
            if (ownerPlayer != null && (ownerPlayer.IsPauseMenuOpen || ownerPlayer.IsControlsGuideOpen || ownerPlayer.IsHotelCallActive))
            {
                return true;
            }
            return false;
        }

        private void TriggerElimination()
        {
            // Final defensive guard: never trigger elimination if player is no longer actively inside Hotel.
            if (!EvaluateActiveHotelPresence())
            {
                StopAndClearSession();
                return;
            }

            remainingSeconds = 0f;
            isSessionActive = false;
            isEliminated = true;
            hasRequestedSurfaceReturn = false;

            if (ownerPlayer != null)
            {
                ownerPlayer.HandleHotelSurvivalEliminated();
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        public bool RequestReturnToSurfaceStart()
        {
            if (!isEliminated || hasRequestedSurfaceReturn) return false;

            if (transitionController == null)
            {
                transitionController = FindFirstObjectByType<SecretBackroomsTransitionController>();
            }
            if (transitionController == null)
            {
                Debug.LogWarning("[Remanencia 07.50] Cannot return to surface start: SecretBackroomsTransitionController not found.");
                return false;
            }

            bool started = transitionController.RequestSurvivalTimeoutReturnToSurface(this);
            if (started)
            {
                hasRequestedSurfaceReturn = true;
            }
            return started;
        }

        private bool IsSpanishLanguage()
        {
            return ownerPlayer != null &&
                   string.Equals(ownerPlayer.CurrentLanguage, "es", StringComparison.OrdinalIgnoreCase);
        }

        private void EnsureGuiResources()
        {
            if (solidWhiteTex == null)
            {
                solidWhiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                solidWhiteTex.SetPixel(0, 0, Color.white);
                solidWhiteTex.Apply();
            }

            if (headerStyle == null)
            {
                headerStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.UpperLeft
                };
            }

            if (timerDigitsStyle == null)
            {
                timerDigitsStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 24,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
            }

            if (overlayTitleStyle == null)
            {
                overlayTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 28,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                    normal = { textColor = new Color(0.94f, 0.90f, 0.86f, 1f) }
                };
            }

            if (overlaySubtitleStyle == null)
            {
                overlaySubtitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                    normal = { textColor = new Color(0.92f, 0.36f, 0.34f, 1f) }
                };
            }

            if (overlayBodyStyle == null)
            {
                overlayBodyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                    normal = { textColor = new Color(0.76f, 0.78f, 0.82f, 0.96f) }
                };
            }

            if (retryButtonStyle == null)
            {
                retryButtonStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }
        }

        private void OnGUI()
        {
            if (!Application.isPlaying) return;
            if (!isSessionActive && !isEliminated) return;
            if (!EvaluateActiveHotelPresence()) return;

            EnsureGuiResources();

            if (isEliminated)
            {
                DrawEliminationOverlay();
                return;
            }

            DrawSurvivalTimerHud();
        }

        private void DrawSurvivalTimerHud()
        {
            bool isEs = IsSpanishLanguage();
            HotelTimerVisualState state = VisualState;

            Color accentColor;
            Color borderColor;
            Color headerColor;

            switch (state)
            {
                case HotelTimerVisualState.Critical:
                    float pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 5.0f);
                    accentColor = new Color(0.95f, 0.30f, 0.28f, pulse);
                    borderColor = new Color(0.92f, 0.28f, 0.26f, 0.80f * pulse);
                    headerColor = new Color(0.96f, 0.62f, 0.58f, 0.95f);
                    break;

                case HotelTimerVisualState.Warning:
                    accentColor = new Color(0.95f, 0.72f, 0.28f, 1f);
                    borderColor = new Color(0.88f, 0.64f, 0.22f, 0.72f);
                    headerColor = new Color(0.94f, 0.80f, 0.52f, 0.95f);
                    break;

                default:
                    accentColor = new Color(0.86f, 0.90f, 0.94f, 0.98f);
                    borderColor = new Color(0.42f, 0.52f, 0.60f, 0.55f);
                    headerColor = new Color(0.68f, 0.75f, 0.82f, 0.92f);
                    break;
            }

            // Compact top-left placement (Hotel HUD suppresses surface location bar on top-left).
            const float panelX = 16f;
            const float panelY = 12f;
            const float panelW = 220f;
            const float panelH = 66f;

            Rect panelRect = new Rect(panelX, panelY, panelW, panelH);

            Color prevColor = GUI.color;

            // Subtle dark translucent backing
            GUI.color = new Color(0.05f, 0.06f, 0.08f, 0.84f);
            GUI.DrawTexture(panelRect, solidWhiteTex);

            // Crisp 1px border + 3px left accent strip
            GUI.color = borderColor;
            GUI.DrawTexture(new Rect(panelX, panelY, panelW, 1f), solidWhiteTex);
            GUI.DrawTexture(new Rect(panelX, panelY + panelH - 1f, panelW, 1f), solidWhiteTex);
            GUI.DrawTexture(new Rect(panelX + panelW - 1f, panelY, 1f, panelH), solidWhiteTex);
            GUI.DrawTexture(new Rect(panelX, panelY, 3f, panelH), solidWhiteTex);

            GUI.color = prevColor;

            headerStyle.normal.textColor = headerColor;
            string labelText = isEs ? "TIEMPO RESTANTE" : "TIME REMAINING";
            GUI.Label(new Rect(panelX + 12f, panelY + 6f, panelW - 24f, 16f), labelText, headerStyle);

            timerDigitsStyle.normal.textColor = accentColor;
            int wholeSeconds = Mathf.CeilToInt(Mathf.Max(0f, remainingSeconds));
            if (wholeSeconds != cachedCountdownWholeSeconds)
            {
                cachedCountdownWholeSeconds = wholeSeconds;
                cachedCountdownText = FormatCountdown(remainingSeconds);
            }
            GUI.Label(new Rect(panelX + 12f, panelY + 20f, panelW - 24f, 28f), cachedCountdownText, timerDigitsStyle);

            // Horizontal progress bar
            const float barH = 6f;
            Rect barBgRect = new Rect(panelX + 12f, panelY + panelH - 13f, panelW - 24f, barH);
            GUI.color = new Color(0.18f, 0.20f, 0.24f, 0.95f);
            GUI.DrawTexture(barBgRect, solidWhiteTex);

            float fillWidth = barBgRect.width * NormalizedRemaining;
            if (fillWidth > 0.5f)
            {
                GUI.color = state == HotelTimerVisualState.Normal
                    ? new Color(0.46f, 0.62f, 0.74f, 0.95f)
                    : accentColor;
                GUI.DrawTexture(new Rect(barBgRect.x, barBgRect.y, fillWidth, barH), solidWhiteTex);
            }

            GUI.color = prevColor;
        }

        private void DrawEliminationOverlay()
        {
            bool isEs = IsSpanishLanguage();

            Color prevColor = GUI.color;
            GUI.color = new Color(0.02f, 0.02f, 0.025f, 0.88f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), solidWhiteTex);

            float cardW = Mathf.Min(540f, Screen.width - 40f);
            float cardH = 250f;
            float cardX = (Screen.width - cardW) * 0.5f;
            float cardY = (Screen.height - cardH) * 0.5f;

            GUI.color = new Color(0.06f, 0.065f, 0.08f, 0.96f);
            GUI.DrawTexture(new Rect(cardX, cardY, cardW, cardH), solidWhiteTex);

            GUI.color = new Color(0.76f, 0.24f, 0.22f, 0.85f);
            GUI.DrawTexture(new Rect(cardX, cardY, cardW, 2f), solidWhiteTex);
            GUI.DrawTexture(new Rect(cardX, cardY + cardH - 2f, cardW, 2f), solidWhiteTex);
            GUI.DrawTexture(new Rect(cardX, cardY, 2f, cardH), solidWhiteTex);
            GUI.DrawTexture(new Rect(cardX + cardW - 2f, cardY, 2f, cardH), solidWhiteTex);

            GUI.color = prevColor;

            string title = isEs ? "EL HOTEL TE HA RETENIDO" : "THE HOTEL HAS KEPT YOU";
            string subtitle = isEs ? "SE AGOTÓ EL TIEMPO" : "TIME EXPIRED";
            string body = isEs
                ? "El tiempo dentro del Hotel de las Palomas se ha agotado antes de alcanzar la salida."
                : "Your time inside Hotel de las Palomas ran out before you could reach the exit.";
            string returnLabel = isEs ? "VOLVER AL INICIO" : "RETURN TO START";

            GUI.Label(new Rect(cardX + 24f, cardY + 26f, cardW - 48f, 42f), title, overlayTitleStyle);
            GUI.Label(new Rect(cardX + 24f, cardY + 72f, cardW - 48f, 26f), subtitle, overlaySubtitleStyle);
            GUI.Label(new Rect(cardX + 36f, cardY + 108f, cardW - 72f, 48f), body, overlayBodyStyle);

            float btnW = 220f;
            float btnH = 38f;
            Rect btnRect = new Rect(cardX + (cardW - btnW) * 0.5f, cardY + cardH - 64f, btnW, btnH);
            bool prevEnabled = GUI.enabled;
            GUI.enabled = !hasRequestedSurfaceReturn;
            if (GUI.Button(btnRect, returnLabel, retryButtonStyle))
            {
                RequestReturnToSurfaceStart();
            }
            GUI.enabled = prevEnabled;
        }

        private void OnDestroy()
        {
            if (solidWhiteTex != null)
            {
                if (Application.isPlaying) Destroy(solidWhiteTex);
                else DestroyImmediate(solidWhiteTex);
                solidWhiteTex = null;
            }
        }
    }
}
