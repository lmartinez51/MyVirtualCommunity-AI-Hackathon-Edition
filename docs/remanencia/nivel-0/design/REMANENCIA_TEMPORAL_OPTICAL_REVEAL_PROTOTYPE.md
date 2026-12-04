# Remanencia — Nivel 0: Temporal Optical Reveal Prototype (`07.39` / `07.39A`)

**Status:** Active Technical Experiment (`07.39A`, presentation-only — not an exit mechanic)  
**Active Target Surface (`07.39A`):** `unity-client/Assets/Scenes/BackroomsLevel1Scene.unity` (`BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed`)  
**Previous Target (`07.39`, currently disabled):** `RealityBridge_LaptopWorkstation` (`Laptop_DisplayScreen` + `Hotel_AuxDeskPhone`)  
**Validated Source:** `Remanencia-Optical-Reality-Experiment` (ORE-03 temporal-only Polarity profile)

---

## 1. Purpose

Integrates the user-validated ORE-03 temporal optical technique into **Remanencia — Nivel 0** as an environmental discovery prototype on the existing laptop screen (`Laptop_DisplayScreen`) accompanied by an auxiliary vintage desk telephone (`Hotel_AuxDeskPhone`) that rings briefly when the player approaches.

---

## 2. Stable Architectural Principles vs. Provisional Creative Details

### Stable Architectural Principles
- **Presentation-only event:** The optical reveal is strictly a visual/audio presentation layer.
- **Zero World Core mutation:** Never writes to or reads from World Core shared state or `/api/secret-vault/*`.
- **Zero exit authorization:** Never grants exit permission, unlocks doors, or triggers `SecretBackroomsTransitionController` or `RemanenciaThresholdOfTrustTrigger`.
- **Zero save/progression mutation:** Never modifies `PlayerProgressionService`, `ProgressionSaveData`, or local saves.
- **Model authority boundary:** If a future AI model proposes narrative payloads, it still cannot directly execute Unity transitions or game commands.

### Provisional Creative Details (Explicitly Replaceable)
- **Message payload:** `"111-B"` is only the initial serialized test string; it may later become `"102"`, `"GET OUT"`, another short phrase, or a symbol without changing gameplay logic.
- **Display surface:** Currently `Laptop_DisplayScreen`; may later move to another screen or surface.
- **Auxiliary desk phone (`Hotel_AuxDeskPhone`):** Purely an auxiliary discovery cue — **NOT** the planned Hotel exit telephone (which remains outside `07.39`) and completely independent of `RealityBridge_PayphoneTerminal` and `Artifact_ServiceIntercom`.
- **Timing & audio:** `2.6 m` proximity radius, `2.0 s` ring-to-reveal delay, `30.0 s` reveal duration, procedural vintage ring cue, and any future spoken line remain provisional.
- **Future narrative destination/consequence:** Which room, door, clue, or exit the message refers to remains open.

---

## 3. Validated Technical Profile & Fail-Closed Sync
- **Technique:** Frame-locked `N = 2` (`30 Hz` complete cycle on `60 Hz` / `60 FPS` `vSyncCount = 1`), `LinearAverage = true`, `NullTrim = 0`, `BackgroundLuma = 0.50` sRGB (`0.2140` Linear), validated Depth `m` range `0.150–0.200` (initial `0.174`), emitted strictly on the visible front face (`-Z`) of `Laptop_DisplayScreen`.
- **Fail-Closed Gating:** Requires `60 Hz` display (`58–62 Hz`), `vSyncCount == 1`, and `targetFrameRate` not capped below `58`. Respects low-VRAM `30 FPS` (`vSyncCount == 2`) without mutating global FPS/VSync/resolution. Any pacing loss (`dt > 1.5x` expected frame time), pause, or focus loss immediately restores a uniform neutral screen; `EndReveal()` / `OnDisable()` / `OnDestroy()` restores the laptop's original material.
- **Unsupported in `07.39`:** `120 Hz`, `144 Hz`, and arbitrary refresh rates are not claimed as supported in this first integration.

---

## 4. Safety & Accessibility Boundary
- Low Depth `m` values and apparent naked-eye invisibility do **not** establish photosensitivity safety.
- The prototype is **opt-in for development/testing** (`developmentOptInEnabled`) and includes an immediate developer cancellation key (`F9`) that does not hijack `[E]`, `[Space]`, or movement.
- This prototype is **not** certified as generally safe; a non-temporal accessible alternative and player-facing accessibility control must be designed before commercial release.

---

## 5. Increment `07.39A` — Direct CCTV Temporal Optical Reveal (Active Experiment)

`07.39A` corrects `07.39` into a direct, unrestricted technical experiment on the existing CCTV PhotoFrame screen:

- **Active Target:** `BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed` (`scale = (0.58, 0.36, 0.006)`, aspect `1.61111`, visible front face `+Z` with horizontal UV flip so `"111-B"` reads left-to-right).
- **Automatic & Indefinite Operation:** Activates automatically on scene load (`Start()`) and runs indefinitely until the scene unloads or the component is disabled/destroyed, restoring the original `CctvFrame_Feed` material on cleanup.
- **Unrestricted 30/60 FPS Experiment:** All FPS, VSync, refresh-rate, and frame-pacing restrictions (`EvaluateDisplayCompatibility` and `dt > 1.5x` auto-pause) are removed so the experiment runs freely at both `30 FPS` (`vSyncCount = 2`) and `60 FPS` (`vSyncCount = 1`) without mutating global FPS, VSync, resolution, fullscreen, or `PlayerPrefs`.
- **ORE-03 Parameters:** Temporal-only `Polarity` (`N = 2`), `message = "111-B"`, `m = 0.174` (validated range `0.150–0.200`), `LinearAverage = true`, `NullTrim = 0`, `BackgroundLuma = 0.50` sRGB (`0.2140` Linear).
- **Previous `07.39` Objects Preserved & Disabled:** `RealityBridge_LaptopWorkstation`, `Laptop_DisplayScreen`, and `Hotel_AuxDeskPhone` remain in the scene untouched geometrically, with `RemanenciaOpticalRevealSequence`, the laptop `RemanenciaTemporalOpticalReveal`, and `RemanenciaAuxDeskPhone` disabled so only `CctvFrame_Feed` is active.
