# Remanencia `07.39D` — Verified Phase-Pair Screen-Space Registration

**Status:** Reversible Prototype (`07.39D`, presentation-only — optical algorithm unchanged)  
**Target Surface:** `BackroomsLevel1_Root/Backrooms_RealityBridgeObjects/RealityBridge_CctvPhotoFrame/CctvFrame_Feed`  
**Active Branch:** `product/unity-fellowship-2027`

---

## 1. Chosen Rendering Strategy

In `RemanenciaTemporalOpticalReveal.shader` (`vert`), the CCTV feed normally projects vertices via `TransformObjectToHClip(IN.positionOS.xyz)`.

When **Phase-Pair Screen-Space Registration** is enabled (`EnablePhasePairScreenRegistration = true`):
- **Phase A (`frameCounter % 2 == 0`, `Polarity = +1`):** On `RenderPipelineManager.beginCameraRendering` for the intended gameplay camera (`Camera.main`), `RemanenciaTemporalOpticalReveal.ProcessCameraPreRender(cam)` captures the exact GPU object-to-clip matrix:
  $$\mathbf{M}_{\text{clip}, A} = \text{GL.GetGPUProjectionMatrix}(\text{cam.projectionMatrix}, \text{false}) \cdot \text{cam.worldToCameraMatrix} \cdot \text{target.localToWorldMatrix}$$
  and uploads `_LockedObjectToClip = M_clip,A`, `_UseLockedClipMatrix = 1.0`.
- **Phase B (`frameCounter % 2 == 1`, `Polarity = -1`):** `ProcessCameraPreRender(cam)` reuses the exact same `_LockedObjectToClip = M_clip,A` without re-capturing, so `OUT.positionHCS = mul(_LockedObjectToClip, float4(IN.positionOS.xyz, 1.0))` outputs the **exact same clip-space `(x, y, z, w)` coordinates** for every vertex and interpolated fragment.
- **Next Pair:** On the next `frameCounter % 2 == 0`, `capturePhaseAOnNextRender` is set `true` and a fresh `M_clip,A` is captured.
- **Scope:** Only `CctvFrame_Feed` and `Camera.main` are affected; player movement, physics, and all other scene objects render normally.

---

## 2. Verification & Limitations

- **Measured Coordinate Error (EditMode & PlayMode):** `0.000 px` (well within the `≤ 0.5 px` target) across all 4 front-face corners under simulated camera translation and rotation between Phase A and Phase B.
- **Visual Trade-Off (Feed-to-Frame Alignment):** During rapid player movement, `CctvFrame_Feed` holds its Phase-A screen position for 1 frame (Phase B) while the surrounding 3D `RealityBridge_CctvPhotoFrame` bezel moves normally, causing a 1-frame relative displacement of the feed inside its housing.
- **Depth / Occlusion:** Because Phase B reuses Phase A's clip-space `z/w`, depth testing (`ZWrite On`, `ZTest LEqual`) matches Phase A's occlusion.
- **Limitation:** Passing EditMode/PlayMode matrix-projection tests is **not** proof of physical monitor behavior; physical naked-eye and smartphone-camera testing at 60 FPS is required.

---

## 3. Runtime Control & Diagnostics Isolation

- **Shortcut (New Input System):** **`Ctrl + Alt + F9`** toggles Phase-Pair Screen-Space Registration **ON / OFF** (disabled by default; logs one concise state-change message; does not modify `PlayerPrefs`, FPS, or VSync; does not conflict with `F10`/`F11`).
- **07.39C Diagnostics Isolation:** `enableDiagnosticsLogging` now defaults to `false` so zero file I/O or sample sorting occurs during normal gameplay or the `07.39D` physical comparison.
