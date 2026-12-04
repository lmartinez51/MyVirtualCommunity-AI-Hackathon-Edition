# Remanencia `07.39C` — ORE-03 Display Presentation Parity & Optical Frame-Pacing Diagnostics

**Status:** Diagnostic Instrumentation (`07.39C`, presentation-only — optical algorithm unchanged)  
**Target Surface:** `BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed`  
**Active Branch:** `product/unity-fellowship-2027`

---

## 1. Original ORE-03 Presentation Configuration (Read-Only Inspection)

Source references in `C:\Users\leolm\Desktop\Proyectos_AI\Remanencia-Optical-Reality-Experiment`:
- **`ProjectSettings/ProjectSettings.asset`:**
  - `fullscreenMode: 1` (`FullScreenMode.FullScreenWindow`), `defaultScreenWidth: 1920`, `defaultScreenHeight: 1080`, `resizableWindow: 0`, `runInBackground: 0`, `m_ActiveColorSpace: 0` (Gamma).
- **`Assets/Scripts/Ore01DisplaySyncController.cs`:**
  - `Awake()` (lines 35–39) calls `ApplySyncSettings(Ore01RefreshRateTarget.Native, true)`: sets `QualitySettings.vSyncCount = 1`, `Application.targetFrameRate = -1`.
  - `RequestExclusiveFullScreen()` (lines 88–94) calls `Screen.SetResolution(cur.width, cur.height, FullScreenMode.ExclusiveFullScreen, cur.refreshRateRatio)` at native desktop resolution.
  - `Update()` (lines 41–76) measures `Time.unscaledDeltaTime` and flags `dt > expectedSec * 1.5` as `FrameJustDropped` (after a 1.0 s grace timer).
- **`Assets/Scripts/Ore01LabController.cs`:**
  - `Update()` (lines 432–469) advances `temporalFrameCounter++` once per Unity `Update()` (`N = 2` → `phaseStep = temporalFrameCounter % 2`).

---

## 2. Current MyVirtualCommunity Presentation Configuration

Source references in `C:\Users\leolm\Desktop\Proyectos_AI\MyVirtualCommunity-AI-Hackathon-Edition`:
- **`unity-client/ProjectSettings/ProjectSettings.asset`:**
  - `fullscreenMode: 3` (`FullScreenMode.Windowed`), `defaultScreenWidth: 1280`, `defaultScreenHeight: 720`, `resizableWindow: 1`, `runInBackground: 1`, `m_ActiveColorSpace: 1` (Linear), `activeInputHandler: 1` (New Input System).
- **`unity-client/Assets/Scripts/FirstPersonPlayer.cs`:**
  - `Start()` (lines 696–703): on first launch (`!PlayerPrefs.HasKey("mvc_window_initialized")`), calls `Screen.SetResolution(1280, 720, FullScreenMode.Windowed)`.
  - `ApplyThermalSafeFramerateCap(int fps)` (lines 548–554):
    - Eco Mode (`30 FPS`): `QualitySettings.vSyncCount = 2`, `Application.targetFrameRate = 30`.
    - Standard (`60 FPS`): `QualitySettings.vSyncCount = 1`, `Application.targetFrameRate = 60`.
  - No existing UI control switches between Windowed and Exclusive Fullscreen.

---

## 3. Meaningful Differences Between ORE-03 and MVC Presentation

| Setting / Behavior | Original ORE-03 | MyVirtualCommunity | Impact on Optical Reveal |
|---|---|---|---|
| **Startup Presentation Mode** | `FullScreenWindow` (`1920×1080`) + explicit `ExclusiveFullScreen` button | `Windowed` (`1280×720`) via DWM compositor | DWM composition in Windowed mode can introduce flip-queue jitter / dropped frames compared to Exclusive Fullscreen. |
| **Scene Workload** | Minimal 1-room lab | Full 3D `BackroomsLevel1Scene` (18 lights, full geometry, player systems) | Higher CPU/GPU frame-time variance → occasional `> 1.5×` frame intervals → brief intermittent flashes at 60 FPS. |
| **`targetFrameRate` with VSync** | `-1` (unrestricted, VSync-driven) | `60` (at `vSyncCount = 1`) or `30` (at `vSyncCount = 2`) | At 30 FPS (`vSyncCount = 2`), `N = 2` yields a `15 Hz` cycle (peak human flicker sensitivity). |
| **Color Space** | Gamma (`0`) | Linear (`1`) | Already equalized mathematically in `07.39B` via `SetVector()`. |

---

## 4. Files Modified by `07.39C`

- `unity-client/Assets/Scripts/Remanencia/RemanenciaOpticalDiagnostics.cs` (new) — Non-invasive diagnostics collector, CSV/summary writer, and New Input System display-mode shortcuts.
- `unity-client/Assets/Scripts/Remanencia/RemanenciaTemporalOpticalReveal.cs` — Minimal hooks in `BeginReveal()`, `StepFrame()`, `Update()`, and `EndReveal()` (zero optical math or shader changes).
- `unity-client/Assets/Editor/RemanenciaOpticalRevealTests.cs` — Narrowly scoped EditMode test for diagnostics sampling, CSV/summary output, and display-mode audit.
- `docs/remanencia/nivel-0/design/REMANENCIA_07_39C_DISPLAY_PRESENTATION_DIAGNOSTICS.md` (this report).

---

## 5. Diagnostic Data Collected & Output Location

Written under `Application.persistentDataPath`:
- **Windows Path:** `%USERPROFILE%\AppData\LocalLow\<CompanyName>\<ProductName>\RemanenciaDiagnostics\`
- **Files:**
  - `remanencia_optical_diag_<sessionId>.csv` (startup, periodic every 5 s, mode request/verification, and shutdown snapshots)
  - `remanencia_optical_diag_<sessionId>_summary.txt` (human-readable session summary)
- **Metrics:**
  - Full runtime display snapshot (`Screen.fullScreenMode`, `width/height`, `currentResolution`, `refreshRateRatio`, `Display.main.systemWidth/Height`, `vSyncCount`, `targetFrameRate`, `activeColorSpace`, `QualityLevel`, `antiAliasing`, `OnDemandRendering.renderFrameInterval`, GPU info, URP asset, main camera settings, optical parameters).
  - Unity `Update()` interval telemetry (`samples`, `mean`, `min`, `max`, `p50`, `p95`, `p99`, `measuredFps`, `>1.5x`, `>2.0x`, 30/60 FPS profile counts).
  - **Estimated phase residence based on Unity `Update()` intervals** (explicitly NOT hardware monitor scan-out): `phaseAUpdateCount`, `phaseBUpdateCount`, `estimatedPhaseAResidenceMs`, `estimatedPhaseBResidenceMs`, `dutyRatio`, `longestPhaseResidenceMs`, `unusuallyLongPhaseCount`.
  - Supplementary `FrameTimingManager` CPU/GPU frame time and variance (gracefully skipped if unsupported).

---

## 6. Diagnostic Display-Mode Shortcuts & Controlled 60 FPS Comparison

Active **only** while the CCTV reveal is running (New Input System, zero `PlayerPrefs` or FPS profile mutation):
- **`Ctrl + Alt + F10`** → Request **Windowed** mode at consistent native test resolution (`Display.main.systemWidth × Display.main.systemHeight`).
- **`Ctrl + Alt + F11`** → Request **Exclusive Fullscreen** mode at the exact same resolution.

**Controlled Comparison Procedure:**
1. Launch `MyVirtualCommunity.exe`, set **60 FPS (Standard)** in Settings, enter `BackroomsLevel1Scene`, and face `RealityBridge_CctvPhotoFrame` stationary.
2. **Test A (Windowed @ 60 FPS, VSync 1):** Press `Ctrl + Alt + F10`, observe stationary for 30 s, note any intermittent flashes.
3. **Test B (Exclusive Fullscreen @ 60 FPS, VSync 1):** Press `Ctrl + Alt + F11`, observe stationary for 30 s, note whether intermittent flashes decrease or disappear.
4. Inspect the generated CSV and `_summary.txt` in `RemanenciaDiagnostics\` (comparing `>1.5x`, `>2.0x`, `p95`, `p99`, and `DisplayModeAudit`).

---

## 7. Presentation-Stage Alternatives Assessment (Not Implemented in `07.39C`)

1. **Render-pipeline callback phase update (`RenderPipelineManager.beginCameraRendering`):** Aligns polarity flip closer to actual render submission than `Update()`, low complexity, preserves 3D CCTV appearance, does not solve 30 FPS (15 Hz) or retinal slip during motion.
2. **Residence-time compensation:** Can correct duty-cycle drift after a dropped frame, medium complexity, preserves 3D appearance, does not prevent the single-frame flash itself.
3. **Balanced temporal sequence:** Similar to #2; mitigates DC drift over multi-frame windows, not single-frame stutter.
4. **URP Render Pass composition:** High complexity; guarantees exact post-tonemap pixel output if post-processing is ever enabled, preserves 3D via stencil/mask, unnecessary while post-processing is neutral.
5. **Screen-space fixed test surface:** Removes 3D perspective/UV aliasing, breaks diegetic 3D CCTV appearance (diagnostic-only).
6. **Inter-frame temporal reprojection:** Very high complexity; partially mitigates motion-induced retinal slip at the cost of motion-vector artifacts and reduced smartphone readability.

---

## 8. What Telemetry Can & Cannot Establish

- **Can establish:** Whether Unity `Update()` intervals spike (`>1.5x` / `>2.0x`), whether `ExclusiveFullScreen` actually engages (vs. Windows/DXGI fallback), and whether `ExclusiveFullScreen` reduces frame-time variance (`p95`/`p99`) compared to `Windowed`.
- **Cannot establish without external hardware:** Exact physical monitor scan-out timing, DWM flip-queue latency, panel GtG pixel response, or smartphone CMOS rolling-shutter phase.
- **Recommended Next Experiment:** Run Test A vs. Test B at 60 FPS and inspect `>1.5x` / `p99` in the CSV. If `ExclusiveFullScreen` eliminates intermittent flashes while stationary, presentation mode / DWM pacing is confirmed; if flashes persist with zero `>1.5x` spikes, investigate GPU submission timing (`FrameTimingManager`) next.
