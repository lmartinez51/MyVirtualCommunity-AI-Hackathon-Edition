using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Non-invasive runtime diagnostics and display-mode comparison helper for 07.39C.
    /// Measures Unity Update() intervals, estimated phase residence (NOT hardware scan-out),
    /// supplementary FrameTimingManager CPU/GPU metrics, and provides diagnostic-only
    /// Ctrl+Alt+F10 (Windowed) / Ctrl+Alt+F11 (ExclusiveFullScreen) shortcuts via the New Input System.
    /// Never modifies optical parameters, FPS profiles, VSync, or PlayerPrefs.
    /// </summary>
    public sealed class RemanenciaOpticalDiagnostics
    {
        private const int RingCapacity = 1024;
        private const float SnapshotIntervalSeconds = 5.0f;

        private readonly string sessionId;
        private readonly string diagnosticsDir;
        private readonly string csvPath;
        private readonly string summaryPath;
        private readonly float[] intervalRingMs = new float[RingCapacity];
        private readonly float[] sortScratchMs = new float[RingCapacity];
        private readonly FrameTiming[] frameTimingBuffer = new FrameTiming[1];
        private readonly StringBuilder sb = new StringBuilder(1024);
        private readonly List<string> bufferedCsvRows = new List<string>(256);

        private int ringCount;
        private int ringWriteIndex;
        private long totalSamples;
        private double sumIntervalMs;
        private float minIntervalMs = float.MaxValue;
        private float maxIntervalMs;
        private long exceeds1_5xCount;
        private long exceeds2_0xCount;
        private long count30FpsProfile;
        private long count60FpsProfile;

        // Estimated phase residence based on Unity Update() intervals (not hardware display scan-out)
        private long phaseAUpdateCount;
        private long phaseBUpdateCount;
        private double estimatedPhaseAResidenceMs;
        private double estimatedPhaseBResidenceMs;
        private float longestPhaseResidenceMs;
        private long unusuallyLongPhaseCount;

        // Supplementary FrameTimingManager telemetry
        private long frameTimingSamples;
        private double sumCpuFrameTimeMs;
        private double sumGpuFrameTimeMs;
        private double sumCpuFrameTimeSqMs;
        private bool frameTimingSupported;

        private float snapshotAccumSeconds;
        private bool isStarted;
        private bool csvHeaderWritten;

        // Display mode request verification
        private bool hasPendingDisplayModeCheck;
        private FullScreenMode lastRequestedMode;
        private int pendingCheckFramesRemaining;
        private string lastDisplayModeAudit = "None";
        private readonly int consistentTestWidth;
        private readonly int consistentTestHeight;

        public string SessionId => sessionId;
        public string CsvPath => csvPath;
        public string SummaryPath => summaryPath;
        public long TotalSamples => totalSamples;
        public double MeanIntervalMs => totalSamples > 0 ? sumIntervalMs / totalSamples : 0.0;
        public float MinIntervalMs => totalSamples > 0 ? minIntervalMs : 0f;
        public float MaxIntervalMs => maxIntervalMs;
        public long Exceeds1_5xCount => exceeds1_5xCount;
        public long Exceeds2_0xCount => exceeds2_0xCount;
        public long PhaseAUpdateCount => phaseAUpdateCount;
        public long PhaseBUpdateCount => phaseBUpdateCount;
        public double EstimatedPhaseAResidenceMs => estimatedPhaseAResidenceMs;
        public double EstimatedPhaseBResidenceMs => estimatedPhaseBResidenceMs;
        public float LongestPhaseResidenceMs => longestPhaseResidenceMs;
        public long UnusuallyLongPhaseCount => unusuallyLongPhaseCount;
        public double EstimatedPhaseDutyRatio =>
            (estimatedPhaseAResidenceMs + estimatedPhaseBResidenceMs) > 0.001
                ? estimatedPhaseAResidenceMs / (estimatedPhaseAResidenceMs + estimatedPhaseBResidenceMs)
                : 0.5;
        public bool FrameTimingSupported => frameTimingSupported;
        public long FrameTimingSamples => frameTimingSamples;
        public double MeanCpuFrameTimeMs => frameTimingSamples > 0 ? sumCpuFrameTimeMs / frameTimingSamples : 0.0;
        public double MeanGpuFrameTimeMs => frameTimingSamples > 0 ? sumGpuFrameTimeMs / frameTimingSamples : 0.0;
        public FullScreenMode LastRequestedMode => lastRequestedMode;
        public string LastDisplayModeAudit => lastDisplayModeAudit;
        public int ConsistentTestWidth => consistentTestWidth;
        public int ConsistentTestHeight => consistentTestHeight;

        public RemanenciaOpticalDiagnostics(string customBaseDirectory = null)
        {
            sessionId = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + "_" +
                        Guid.NewGuid().ToString("N").Substring(0, 6);
            string baseDir = string.IsNullOrEmpty(customBaseDirectory)
                ? Application.persistentDataPath
                : customBaseDirectory;
            diagnosticsDir = Path.Combine(baseDir, "RemanenciaDiagnostics");
            csvPath = Path.Combine(diagnosticsDir, $"remanencia_optical_diag_{sessionId}.csv");
            summaryPath = Path.Combine(diagnosticsDir, $"remanencia_optical_diag_{sessionId}_summary.txt");

            int sysW = Display.main != null && Display.main.systemWidth > 0 ? Display.main.systemWidth : Screen.currentResolution.width;
            int sysH = Display.main != null && Display.main.systemHeight > 0 ? Display.main.systemHeight : Screen.currentResolution.height;
            consistentTestWidth = sysW > 0 ? sysW : 1920;
            consistentTestHeight = sysH > 0 ? sysH : 1080;
        }

        public void StartSession(RemanenciaTemporalOpticalReveal reveal)
        {
            if (isStarted) return;
            isStarted = true;
            try
            {
                Directory.CreateDirectory(diagnosticsDir);
                WriteCsvHeaderIfNeeded();
                AppendSnapshotRow("STARTUP", reveal);
                FlushBufferedCsvRowsToDisk();
                WriteSummaryFile(reveal);
                Debug.Log($"[Remanencia 07.39C] Optical diagnostics active. CSV: {csvPath} | Summary: {summaryPath}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Remanencia 07.39C] Failed to initialize diagnostics output: {ex.Message}");
            }
        }

        public void RecordFrameSample(float unscaledDeltaTime, float polarity, RemanenciaTemporalOpticalReveal reveal)
        {
            if (!isStarted) return;

            float dtMs = Mathf.Max(0f, unscaledDeltaTime * 1000f);
            bool is30Profile = QualitySettings.vSyncCount >= 2 || (Application.targetFrameRate > 0 && Application.targetFrameRate <= 30);
            float expectedMs = is30Profile ? 33.333f : 16.667f;

            if (is30Profile) count30FpsProfile++;
            else count60FpsProfile++;

            totalSamples++;
            sumIntervalMs += dtMs;
            if (dtMs < minIntervalMs) minIntervalMs = dtMs;
            if (dtMs > maxIntervalMs) maxIntervalMs = dtMs;

            if (dtMs > expectedMs * 1.5f) exceeds1_5xCount++;
            if (dtMs > expectedMs * 2.0f) exceeds2_0xCount++;

            intervalRingMs[ringWriteIndex] = dtMs;
            ringWriteIndex = (ringWriteIndex + 1) % RingCapacity;
            if (ringCount < RingCapacity) ringCount++;

            // Estimated phase residence based on Unity Update() intervals (not hardware scan-out)
            if (polarity >= 0f)
            {
                phaseAUpdateCount++;
                estimatedPhaseAResidenceMs += dtMs;
            }
            else
            {
                phaseBUpdateCount++;
                estimatedPhaseBResidenceMs += dtMs;
            }
            if (dtMs > longestPhaseResidenceMs) longestPhaseResidenceMs = dtMs;
            if (dtMs > expectedMs * 1.5f) unusuallyLongPhaseCount++;

            // Supplementary FrameTimingManager telemetry
            try
            {
                FrameTimingManager.CaptureFrameTimings();
                uint count = FrameTimingManager.GetLatestTimings(1, frameTimingBuffer);
                if (count > 0)
                {
                    frameTimingSupported = true;
                    double cpuMs = frameTimingBuffer[0].cpuFrameTime;
                    double gpuMs = frameTimingBuffer[0].gpuFrameTime;
                    frameTimingSamples++;
                    sumCpuFrameTimeMs += cpuMs;
                    sumGpuFrameTimeMs += gpuMs;
                    sumCpuFrameTimeSqMs += cpuMs * cpuMs;
                }
            }
            catch
            {
                // Gracefully ignore if platform does not support FrameTimingManager
            }

            if (hasPendingDisplayModeCheck)
            {
                pendingCheckFramesRemaining--;
                if (pendingCheckFramesRemaining <= 0)
                {
                    hasPendingDisplayModeCheck = false;
                    VerifyActualDisplayMode(reveal);
                }
            }

            snapshotAccumSeconds += Mathf.Max(0f, unscaledDeltaTime);
            if (snapshotAccumSeconds >= SnapshotIntervalSeconds)
            {
                snapshotAccumSeconds = 0f;
                FlushPeriodic(reveal);
            }
        }

        /// <summary>
        /// Polls diagnostic-only display-mode shortcuts via the New Input System:
        /// Ctrl+Alt+F10 -> Windowed, Ctrl+Alt+F11 -> ExclusiveFullScreen.
        /// Active only while the reveal is running.
        /// </summary>
        public void PollDisplayModeShortcuts(RemanenciaTemporalOpticalReveal reveal)
        {
            if (!isStarted || reveal == null || !reveal.IsRevealActive) return;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            bool ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
            bool alt = kb.leftAltKey.isPressed || kb.rightAltKey.isPressed;
            if (!ctrl || !alt) return;

            if (kb.f10Key.wasPressedThisFrame)
            {
                RequestDisplayMode(FullScreenMode.Windowed, reveal);
            }
            else if (kb.f11Key.wasPressedThisFrame)
            {
                RequestDisplayMode(FullScreenMode.ExclusiveFullScreen, reveal);
            }
        }

        public void RequestDisplayMode(FullScreenMode requestedMode, RemanenciaTemporalOpticalReveal reveal)
        {
            lastRequestedMode = requestedMode;
            Resolution cur = Screen.currentResolution;
            Screen.SetResolution(consistentTestWidth, consistentTestHeight, requestedMode, cur.refreshRateRatio);

            hasPendingDisplayModeCheck = true;
            pendingCheckFramesRemaining = 2;
            lastDisplayModeAudit = $"Requested={requestedMode} ({consistentTestWidth}x{consistentTestHeight} @ {cur.refreshRateRatio.value:F1}Hz), awaiting verification...";

            Debug.Log($"[Remanencia 07.39C] Display mode requested: {requestedMode} ({consistentTestWidth}x{consistentTestHeight}). Verifying actual mode...");
            AppendSnapshotRow("MODE_REQUEST_" + requestedMode, reveal);
        }

        public void VerifyActualDisplayMode(RemanenciaTemporalOpticalReveal reveal)
        {
            FullScreenMode actual = Screen.fullScreenMode;
            bool matched = actual == lastRequestedMode;
            lastDisplayModeAudit = matched
                ? $"OK: Requested={lastRequestedMode}, Actual={actual} ({Screen.width}x{Screen.height})"
                : $"FALLBACK/MISMATCH: Requested={lastRequestedMode}, Actual={actual} ({Screen.width}x{Screen.height})";

            if (matched)
            {
                Debug.Log($"[Remanencia 07.39C] Display mode verified: {lastDisplayModeAudit}");
            }
            else
            {
                Debug.LogWarning($"[Remanencia 07.39C] Display mode mismatch/fallback: {lastDisplayModeAudit}");
            }

            AppendSnapshotRow("MODE_VERIFY_" + actual, reveal);
            FlushBufferedCsvRowsToDisk();
            WriteSummaryFile(reveal);
        }

        public void ComputePercentiles(out float p50Ms, out float p95Ms, out float p99Ms)
        {
            if (ringCount <= 0)
            {
                p50Ms = p95Ms = p99Ms = 0f;
                return;
            }
            Array.Copy(intervalRingMs, sortScratchMs, ringCount);
            Array.Sort(sortScratchMs, 0, ringCount);
            p50Ms = sortScratchMs[Mathf.Clamp((int)(0.50f * (ringCount - 1)), 0, ringCount - 1)];
            p95Ms = sortScratchMs[Mathf.Clamp((int)(0.95f * (ringCount - 1)), 0, ringCount - 1)];
            p99Ms = sortScratchMs[Mathf.Clamp((int)(0.99f * (ringCount - 1)), 0, ringCount - 1)];
        }

        public void StopAndFlush(RemanenciaTemporalOpticalReveal reveal)
        {
            if (!isStarted) return;
            try
            {
                AppendSnapshotRow("SHUTDOWN", reveal);
                FlushBufferedCsvRowsToDisk();
                WriteSummaryFile(reveal);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Remanencia 07.39C] Failed to flush diagnostics on stop: {ex.Message}");
            }
            finally
            {
                bufferedCsvRows.Clear();
                isStarted = false;
            }
        }

        private void FlushPeriodic(RemanenciaTemporalOpticalReveal reveal)
        {
            try
            {
                BufferSnapshotRow("PERIODIC", reveal);
            }
            catch
            {
                // Never disrupt runtime optical reveal
            }
        }

        private void WriteCsvHeaderIfNeeded()
        {
            if (csvHeaderWritten) return;
            csvHeaderWritten = true;
            File.WriteAllText(csvPath,
                "UtcTimestamp,SessionId,Event,FullScreenMode,FullScreen,ScreenW,ScreenH,CurResW,CurResH,RefreshHz," +
                "SysW,SysH,VSyncCount,TargetFps,ColorSpace,QualityLevel,AntiAliasing,CaptureFramerate,RenderFrameInterval," +
                "IsFocused,IsPlaying,Samples,MeanMs,MinMs,MaxMs,P50Ms,P95Ms,P99Ms,MeasuredFps,Gt1_5x,Gt2_0x," +
                "PhaseACount,PhaseBCount,EstPhaseAMs,EstPhaseBMs,EstDutyRatio,LongestPhaseMs,UnusualPhaseCount," +
                "FTMSupported,FTMSamples,MeanCpuMs,MeanGpuMs,DepthM,BgLumaSrgb,LinearAvg,NullTrim,N,Polarity,FrameCounter,ModeAudit\n",
                Encoding.UTF8);
        }

        private void BufferSnapshotRow(string eventTag, RemanenciaTemporalOpticalReveal reveal)
        {
            bufferedCsvRows.Add(BuildSnapshotRow(eventTag, reveal));
        }

        private void FlushBufferedCsvRowsToDisk()
        {
            if (bufferedCsvRows.Count == 0) return;
            WriteCsvHeaderIfNeeded();
            sb.Clear();
            for (int i = 0; i < bufferedCsvRows.Count; i++)
            {
                sb.Append(bufferedCsvRows[i]);
            }
            bufferedCsvRows.Clear();
            File.AppendAllText(csvPath, sb.ToString(), Encoding.UTF8);
        }

        private void AppendSnapshotRow(string eventTag, RemanenciaTemporalOpticalReveal reveal)
        {
            BufferSnapshotRow(eventTag, reveal);
            FlushBufferedCsvRowsToDisk();
        }

        private string BuildSnapshotRow(string eventTag, RemanenciaTemporalOpticalReveal reveal)
        {
            ComputePercentiles(out float p50, out float p95, out float p99);
            double meanMs = MeanIntervalMs;
            double measFps = meanMs > 0.001 ? 1000.0 / meanMs : 0.0;
            Resolution cur = Screen.currentResolution;
            int sysW = Display.main != null ? Display.main.systemWidth : 0;
            int sysH = Display.main != null ? Display.main.systemHeight : 0;

            sb.Clear();
            sb.Append(DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)).Append(',')
              .Append(sessionId).Append(',')
              .Append(eventTag).Append(',')
              .Append(Screen.fullScreenMode).Append(',')
              .Append(Screen.fullScreen).Append(',')
              .Append(Screen.width).Append(',')
              .Append(Screen.height).Append(',')
              .Append(cur.width).Append(',')
              .Append(cur.height).Append(',')
              .Append(cur.refreshRateRatio.value.ToString("F3", CultureInfo.InvariantCulture)).Append(',')
              .Append(sysW).Append(',')
              .Append(sysH).Append(',')
              .Append(QualitySettings.vSyncCount).Append(',')
              .Append(Application.targetFrameRate).Append(',')
              .Append(QualitySettings.activeColorSpace).Append(',')
              .Append(QualitySettings.GetQualityLevel()).Append(',')
              .Append(QualitySettings.antiAliasing).Append(',')
              .Append(Time.captureFramerate).Append(',')
              .Append(OnDemandRendering.renderFrameInterval).Append(',')
              .Append(Application.isFocused).Append(',')
              .Append(Application.isPlaying).Append(',')
              .Append(totalSamples).Append(',')
              .Append(meanMs.ToString("F3", CultureInfo.InvariantCulture)).Append(',')
              .Append(MinIntervalMs.ToString("F3", CultureInfo.InvariantCulture)).Append(',')
              .Append(maxIntervalMs.ToString("F3", CultureInfo.InvariantCulture)).Append(',')
              .Append(p50.ToString("F3", CultureInfo.InvariantCulture)).Append(',')
              .Append(p95.ToString("F3", CultureInfo.InvariantCulture)).Append(',')
              .Append(p99.ToString("F3", CultureInfo.InvariantCulture)).Append(',')
              .Append(measFps.ToString("F2", CultureInfo.InvariantCulture)).Append(',')
              .Append(exceeds1_5xCount).Append(',')
              .Append(exceeds2_0xCount).Append(',')
              .Append(phaseAUpdateCount).Append(',')
              .Append(phaseBUpdateCount).Append(',')
              .Append(estimatedPhaseAResidenceMs.ToString("F2", CultureInfo.InvariantCulture)).Append(',')
              .Append(estimatedPhaseBResidenceMs.ToString("F2", CultureInfo.InvariantCulture)).Append(',')
              .Append(EstimatedPhaseDutyRatio.ToString("F4", CultureInfo.InvariantCulture)).Append(',')
              .Append(longestPhaseResidenceMs.ToString("F3", CultureInfo.InvariantCulture)).Append(',')
              .Append(unusuallyLongPhaseCount).Append(',')
              .Append(frameTimingSupported).Append(',')
              .Append(frameTimingSamples).Append(',')
              .Append(MeanCpuFrameTimeMs.ToString("F3", CultureInfo.InvariantCulture)).Append(',')
              .Append(MeanGpuFrameTimeMs.ToString("F3", CultureInfo.InvariantCulture)).Append(',')
              .Append(reveal != null ? reveal.CalibratedDepthM.ToString("F3", CultureInfo.InvariantCulture) : "0").Append(',')
              .Append(reveal != null ? reveal.BackgroundLumaSrgb.ToString("F2", CultureInfo.InvariantCulture) : "0").Append(',')
              .Append(reveal != null ? reveal.LinearAverage.ToString() : "False").Append(',')
              .Append(reveal != null ? reveal.NullTrim.ToString("F3", CultureInfo.InvariantCulture) : "0").Append(',')
              .Append(reveal != null ? reveal.FramesPerCycleN.ToString(CultureInfo.InvariantCulture) : "0").Append(',')
              .Append(reveal != null ? reveal.CurrentPolarity.ToString("F1", CultureInfo.InvariantCulture) : "0").Append(',')
              .Append(reveal != null ? reveal.FrameCounter.ToString(CultureInfo.InvariantCulture) : "0").Append(',')
              .Append('"').Append(lastDisplayModeAudit.Replace("\"", "'")).Append('"')
              .Append('\n');

            return sb.ToString();
        }

        private void WriteSummaryFile(RemanenciaTemporalOpticalReveal reveal)
        {
            ComputePercentiles(out float p50, out float p95, out float p99);
            double meanMs = MeanIntervalMs;
            double measFps = meanMs > 0.001 ? 1000.0 / meanMs : 0.0;
            double cpuVar = 0.0;
            if (frameTimingSamples > 1)
            {
                double m = MeanCpuFrameTimeMs;
                cpuVar = Math.Max(0.0, (sumCpuFrameTimeSqMs / frameTimingSamples) - (m * m));
            }
            string rpName = GraphicsSettings.currentRenderPipeline != null
                ? GraphicsSettings.currentRenderPipeline.name
                : "(Built-in)";
            Camera cam = Camera.main;
            string camInfo = cam != null
                ? $"name={cam.name}, allowHDR={cam.allowHDR}, allowMSAA={cam.allowMSAA}, fov={cam.fieldOfView:F1}"
                : "(none)";

            sb.Clear();
            sb.AppendLine("=== Remanencia 07.39C Optical Frame-Pacing Diagnostics Summary ===");
            sb.AppendLine($"SessionId: {sessionId}");
            sb.AppendLine($"UtcUpdated: {DateTime.UtcNow:O}");
            sb.AppendLine($"Unity: {Application.unityVersion} | GPU: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsMemorySize} MB)");
            sb.AppendLine($"RenderPipeline: {rpName} | ColorSpace: {QualitySettings.activeColorSpace} | QualityLevel: {QualitySettings.GetQualityLevel()} | AA: {QualitySettings.antiAliasing}");
            sb.AppendLine($"MainCamera: {camInfo}");
            sb.AppendLine($"Display: mode={Screen.fullScreenMode}, fullScreen={Screen.fullScreen}, size={Screen.width}x{Screen.height}, curRes={Screen.currentResolution.width}x{Screen.currentResolution.height}@{Screen.currentResolution.refreshRateRatio.value:F3}Hz, sys={Display.main?.systemWidth}x{Display.main?.systemHeight}");
            sb.AppendLine($"Sync: vSyncCount={QualitySettings.vSyncCount}, targetFrameRate={Application.targetFrameRate}, captureFramerate={Time.captureFramerate}, renderFrameInterval={OnDemandRendering.renderFrameInterval}");
            sb.AppendLine($"DisplayModeAudit: {lastDisplayModeAudit}");
            sb.AppendLine($"OpticalParams: m={reveal?.CalibratedDepthM:F3}, bgSrgb={reveal?.BackgroundLumaSrgb:F2}, linearAvg={reveal?.LinearAverage}, nullTrim={reveal?.NullTrim:F3}, N={reveal?.FramesPerCycleN}, frameCounter={reveal?.FrameCounter}, pacingDrops={reveal?.PacingSuppressionCount}, closingPairs={reveal?.ClosingPairCount}");
            sb.AppendLine($"UpdateIntervals (Unity Update() timing): samples={totalSamples} (30fps={count30FpsProfile}, 60fps={count60FpsProfile}), mean={meanMs:F3}ms ({measFps:F2} FPS), min={MinIntervalMs:F3}ms, max={maxIntervalMs:F3}ms, p50={p50:F3}ms, p95={p95:F3}ms, p99={p99:F3}ms, >1.5x={exceeds1_5xCount}, >2.0x={exceeds2_0xCount}");
            sb.AppendLine($"EstimatedPhaseResidence (from Update() intervals, NOT hardware scan-out): phaseA={phaseAUpdateCount} ({estimatedPhaseAResidenceMs:F1}ms), phaseB={phaseBUpdateCount} ({estimatedPhaseBResidenceMs:F1}ms), dutyA={EstimatedPhaseDutyRatio:F4}, longest={longestPhaseResidenceMs:F3}ms, unusual(>1.5x)={unusuallyLongPhaseCount}");
            sb.AppendLine($"FrameTimingManager (supplementary CPU/GPU, NOT hardware scan-out): supported={frameTimingSupported}, samples={frameTimingSamples}, meanCpu={MeanCpuFrameTimeMs:F3}ms (var={cpuVar:F3}ms^2), meanGpu={MeanGpuFrameTimeMs:F3}ms");
            sb.AppendLine("Shortcuts (active during reveal): Ctrl+Alt+F10 = Windowed, Ctrl+Alt+F11 = ExclusiveFullScreen");

            File.WriteAllText(summaryPath, sb.ToString(), Encoding.UTF8);
        }
    }
}
