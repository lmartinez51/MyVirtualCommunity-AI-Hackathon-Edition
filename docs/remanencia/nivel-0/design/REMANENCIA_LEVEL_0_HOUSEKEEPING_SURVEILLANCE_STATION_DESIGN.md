# Remanencia — Nivel 0: Housekeeping Surveillance Station Spatial Design

**Status:** **IMPLEMENTED RELOCATION & RESTORATION — REVISION 4.0** (`Housekeeping Storage` → **Hotel Surveillance Room / Sala de Vigilancia del Hotel**; `Service / Utility Room` & `Utility ↔ Linen` passage fully restored)  
**Target Technical Hierarchy:** `NorthWing_HousekeepingCore` (preserved for stability)  
**Optical Baseline (Preserved):** `modulationDepthM = 0.090`, `messagePayload = 108-B`, `flipHorizontalUv = 0`

## Revision History

- **Revision 1:** Initial spatial proposal.
- **Revision 2:** Corrected wall-thickness offset (`wallT = 0.22 m`, interior east wall face `X = -12.11`), verified `NorthWing_Housekeeping_DividerSouth` is the south wall at `Z = 18.0` (no solid divider at `X = -14.0`), documented the `RealityBridge_CctvPhotoFrame` hierarchy, corrected console depth/placement (`X = -12.31`), evaluated two player standing candidates, and updated both ASCII diagrams.
- **Revision 2.1:** Added partial player-controller and monitor-parent data, but left the controller capsule incomplete and described some derived monitor transforms as fully verified without documenting every parent rotation and collider bound.
- **Revision 2.2:** Corrected those evidence classifications; incorporated the recorded canonical `CharacterController` dimensions; distinguished geometric capsule bounds from the `skinWidth` planning margin; corrected the conceptual-boundary terminology; recalculated exact screen-edge angles; and explicitly retained the monitor's inherited-rotation and `BoxCollider` checks as unresolved rather than claiming full world-space verification.
- **Revision 2.3 (Supersedes East-Wall / Table Layout):** Relocated the surveillance station to the north/back wall east of the Linen Pass (`NorthWing_Housekeeping_UtilityLinenPass_Right`, verified interior south face `Z = 23.2900`, JambR east edge `X = -13.3925`, east wall interior face `X = -12.1100`); mounted the CCTV monitor centered at `(-12.755, -48.50, 23.2675)` facing south `(0, 0, -1)`; redesigned the table console into an enclosed old-industrial surveillance cabinet at `(-12.755, -49.575, 23.09)` (`0.90 × 0.85 × 0.40 m`); and repositioned the single `Hotel_AuxDeskPhone` on top at `(-12.975, -49.15, 23.07)`.
- **Revision 3.0 (Approved Architectural Conversion — Hotel Surveillance Room):** Retired the previous `Housekeeping Utility Room` and `Linen Pass` passage designations (retaining `NorthWing_HousekeepingCore` solely as the stable Unity technical hierarchy identifier). Permanently infilled the framed north-wall aperture (`X = -14.10`, `Z = 23.40`) with `SurveillanceRoom_NorthWallInfill`, centered `RealityBridge_CctvPhotoFrame` on that frame (`(-14.10, -48.50, 23.2475)`, south-facing `(0, 0, -1)`), replaced the enclosed cabinet with a long open-frame industrial worktable (`(-14.10, -49.61, 22.95)`, `1.50 × 0.78 × 0.62 m`, top `Y = -49.22`, open knee space), added a compact visual-only analog control module, and repositioned the single `Hotel_AuxDeskPhone` on the tabletop at `(-14.58, -49.22, 22.91)`.
- **Revision 4.0 (Correct Room Relocation — Housekeeping Storage → Hotel Surveillance Room & Service / Utility Room Restoration):** Corrected the destination room from `Service / Utility Room` (`Z = 18..23.4`) to `Housekeeping Storage` (`X = [-16, -12]`, `Z = [12, 18]`, `4 × 6 m`). Restored `Service / Utility Room` to its original identity and removed `SurveillanceRoom_NorthWallInfill` so the `1.40 m` framed `Utility ↔ Linen` doorway at `Z = 23.40` is open and traversable again. Centered the surveillance station on `Housekeeping Storage`'s longest uninterrupted west wall (`X = -15.8700`, `Z = 15.00`): CCTV monitor at `(-15.8475, -48.50, 15.00)` facing east `(1, 0, 0)`, enlarged open-frame industrial worktable at `(-15.48, -49.62, 15.00)` (`2.30 × 0.76 × 0.72 m`, top `Y = -49.24`, open knee space `2.12 × 0.65 × 0.71 m`) with keyboard, mouse, analog control module, and the single reused `Hotel_AuxDeskPhone`, plus bilingual corridor entrance sign `Hotel_Sign_SurveillanceRoom` (`SALA DE VIGILANCIA / SECURITY MONITORING ROOM`) at `(-11.878, -47.50, 14.90)`.

---

## 1. Executive Summary

This document defines a **proposed spatial design (Revision 2.2)** for a diegetic surveillance station inside the eastern strip of the **Housekeeping Utility Room** (`NorthWing_HousekeepingCore`). The station is intended to support a future telephone-intervention and optical-monitor observation sequence while preserving the western utility, biological, and Cobalt-60 environmental storytelling.

The preferred layout remains:

- Optical monitor mounted on the southern segment of the east wall.
- Compact console and telephone directly beneath the monitor.
- Player standing at **Candidate B**, facing the monitor.
- Existing west-side utility and biological elements preserved.
- Both existing framed openings retained for a future hotel-controlled containment sequence.

Revision 2.2 does **not** authorize implementation. The player-controller dimensions are now documented from the recorded canonical player configuration. The monitor's proposed wall-flush placement is mathematically consistent with the listed local geometry **provided the inherited parent rotations are identity rotations**; those parent rotations and the actual serialized `BoxCollider` center/size still require direct confirmation before implementation.

## 2. Verified Architectural Geometry & Coordinate Reference

Previously verified against `BackroomsLevel1Builder.cs` and `BackroomsLevel1Scene.unity`:

| Feature | Verified scene / builder value | Notes |
|---|---|---|
| **Room envelope** | `X = -16.0` to `-12.0` (`4.0 m`), `Z = +18.0` to `+23.4` (`5.4 m`) | Floor `Y = -50.0`; ceiling `Y = -47.15`; wall height `2.85 m` |
| **Wall thickness (`wallT`)** | `0.22 m` (`±0.11 m` from centerline) | East wall interior/west face = `X = -12.11 m` |
| **East wall (`UtilityWallE_South`)** | Centerline `X = -12.0`, `Z = 18.0` to `19.8` (`1.80 m` wide), center `(-12.0, -48.575, 18.90)` | Proposed monitor segment |
| **`NorthWing_Housekeeping_DividerSouth`** | `Z = 18.0`, `X = -16.0` to `-12.0` | South partition wall; interior/north face reported at `Z = 18.11` |
| **`X = -14.0` boundary** | Conceptual boundary only | No solid wall or collider was found at this X coordinate; it separates two design/storytelling zones only |
| **Maintenance corridor opening** | `X = -12.0`, `Z = 19.8` to `21.2` | `1.40 m` nominal / approximately `1.36 m` clear; open framed passage, no door leaf/controller identified |
| **Linen pass opening** | `Z = 23.4`, `X = -14.8` to `-13.4` | `1.40 m` nominal / approximately `1.36 m` clear; open framed passage, no door leaf/controller identified |

## 3. Player Controller & Camera Geometry

### 3.1 Recorded canonical player configuration

The project’s recorded canonical `FirstPersonPlayer` / `CharacterController` configuration is:

| Property | Recorded value | Interpretation |
|---|---:|---|
| `CharacterController.height` | `1.80 m` | Geometric capsule height |
| `CharacterController.radius` | `0.28 m` | Geometric capsule radius |
| `CharacterController.center` | `(0, 0.90, 0) m` | Center relative to player root |
| `CharacterController.skinWidth` | `0.04 m` | Collision-tolerance parameter; **not** an increase to the serialized geometric radius |
| `CharacterController.stepOffset` | `0.30 m` | Step handling parameter |
| `CharacterController.slopeLimit` | `45°` | Maximum traversable slope setting |
| `CharacterController.minMoveDistance` | `0.001 m` | Minimum movement threshold recorded in the actual-player test setup |
| Player camera local position | `(0, 1.60, 0) m` | Camera/eye position relative to player root |

The controller configuration is recorded in the canonical player scene/configuration and was also exercised using the actual `FirstPersonPlayer` component in the project's 07.30 PlayMode verification. The available record identifies the serialized canonical controller in `BorderCorridorScene.unity` (`CharacterController` `fileID = 1986755685`). The Backrooms player is treated as this persistent player instance; no separate Housekeeping-specific controller override is documented here.

**Evidence limitation:** this revision uses the project’s existing recorded inspection/test evidence; it is not a fresh checkout or runtime inspection of the local repository. If the persistent player prefab, serialized controller, or runtime initialization has changed since that evidence was captured, the values must be reconfirmed before implementation.

### 3.2 Geometric capsule bounds at Candidate B

Preferred player root proposal:

`(-13.45, -50.0, 18.90)` with world yaw `+90°`, facing `+X`.

Using the recorded capsule configuration, and assuming a unit world scale for the player root, the geometric capsule bounds are:

| Axis | Minimum | Maximum |
|---|---:|---:|
| X | `-13.73` | `-13.17` |
| Y | `-50.00` | `-48.20` |
| Z | `18.62` | `19.18` |

The `0.28 m` radius determines the geometric horizontal capsule extent. `skinWidth = 0.04 m` must **not** be reported as part of the literal capsule radius or height.

For conservative layout planning only, this document also uses a horizontal clearance envelope of `radius + skinWidth = 0.32 m`. This produces planning extents of:

- X: `-13.77` to `-13.13`
- Z: `18.58` to `19.22`

These are **conservative planning margins**, not the CharacterController's geometric dimensions or a claim that Unity serializes a larger capsule.

The unit-scale assumption must be checked against the live player's `Transform.lossyScale` during implementation preflight. The bounds above are not valid unchanged if the player root has a non-unit scale or an unexpected parent transform.

### 3.3 Camera transform at Candidate B

The recorded camera local position is `(0, 1.60, 0)`. With Candidate B root position `(-13.45, -50.0, 18.90)`, unit player scale, and no additional camera pivot translation, the derived camera position is:

`Camera = (-13.45, -48.40, 18.90)`

Candidate B yaw is `+90°`, so the camera's forward direction is approximately `+X` when its local pitch is zero. The screen center is 0.10 m below the camera's world Y coordinate. The screen therefore appears approximately `4.45°` below the camera's horizontal optical axis; it remains inside the vertical field of view without requiring a camera pitch adjustment.

## 4. Existing Environmental Elements to Preserve

The western utility/biological zone (`X < -14.0`) retains its existing environmental identity. Do not relocate or remove:

- SW pipe risers and valves.
- Fungal / mycelial growth.
- Biological traces and microfauna (`Faunal_Utility_Traces`, previously counted as 7 traces).
- Cobalt-60 rumor note / warning evidence.
- Moisture and mineral anomalies.
- Sealed west expansion anchor (`NorthWing_FutureAnchor_WestFrameTop`, previously located around `X = -15.84`, `Z = 20.7`).

`X = -14.0` is a conceptual zone boundary only. It is not a physical partition and must not be used as a collision-wall reference.

## 5. Monitor Hierarchy & Proposed Mounting

### 5.1 Recorded local geometry

The previously inspected `RealityBridge_CctvPhotoFrame` hierarchy contains:

| Object | Local position | Local scale | Recorded geometry |
|---|---|---|---|
| `CctvFrame_Bezel` | `(0, 0, 0)` | `(0.68, 0.46, 0.045)` | Outer bezel; has a `BoxCollider`; local back face at `Z = -0.0225 m` if its local box is centered at zero |
| `CctvFrame_InnerTrim` | `(0, 0, 0.024)` | `(0.62, 0.40, 0.008)` | Inner trim |
| `CctvFrame_Feed` | `(0, 0, 0.030)` | `(0.58, 0.36, 0.006)` | Optical feed; local front face at `Z = +0.033 m` |

The previous audit reported identity local positions and unit local scales on the parent chain `BackroomsLevel1_Root` → `Backrooms_RealityBridgeObjects` → `RealityBridge_CctvPhotoFrame`. This supports a 1:1 scale assumption for the listed child dimensions, subject to a final check of the complete live hierarchy.

### 5.2 Proposed mounting pose and conditional world-space derivation

Proposed monitor root pose:

- Position: `(-12.1325, -48.50, 18.90)`
- Yaw: `-90°`
- Intended screen normal: `-X`, toward the room
- East wall interior face: `X = -12.11`

Under the proposed root yaw and **assuming all inherited parent rotations are identity rotations**, the local `+Z` screen normal maps to world `-X`. The local bezel back face at `Z = -0.0225 m` maps to `X = -12.11 m`, flush with the wall's interior face. The feed front plane at local `Z = +0.033 m` maps to `X = -12.1655 m`.

The derivation is:

- Bezel back: `-12.1325 + 0.0225 = -12.1100 m`
- Optical screen plane: `-12.1325 - 0.0330 = -12.1655 m`

**Important verification boundary:** the supplied Revision 2.1 text lists parent positions and scales but does not enumerate every inherited parent rotation. It also does not provide the bezel `BoxCollider.center` and `BoxCollider.size`. Therefore the wall-flush result above is a **conditional transform calculation**, not a final confirmation of the actual world-space collider bounds. Before implementation, confirm every parent rotation, the monitor root's actual `lossyScale`, and the serialized collider center/size. Do not silently assume a default collider shape.

With unit scale, the listed local dimensions imply an outer frame of approximately `0.68 × 0.46 × 0.045 m` and an optical feed of approximately `0.58 × 0.36 m`. These dimensions are the design baseline; the exact transformed renderer and collider bounds remain subject to the hierarchy check above.

## 6. Proposed Console & Telephone Placement

Retain this proposed compact console configuration:

| Parameter | Proposed value |
|---|---:|
| Center X | `-12.31` |
| Center Z | `18.90` |
| Width along Z | `0.90 m` (`Z = 18.45..19.35`) |
| Depth along X | `0.40 m` (`X = -12.51..-12.11`) |
| Height | `0.85 m` |
| Top elevation | `Y = -49.15` |
| Rear face | `X = -12.11`, nominally flush with the wall interior face |

The console's eastward/front projection into the room is approximately `0.40 m`. Its south/north edges leave `0.45 m` between its northern end (`Z = 19.35`) and the maintenance opening's nominal southern edge (`Z = 19.80`). Its southern edge at `Z = 18.45` is approximately `0.34 m` north of the reported interior face of the south partition (`Z = 18.11`).

The monitor's lowest outer-frame edge is `Y = -48.73` under the proposed center and unit scale. The vertical separation from the console top (`Y = -49.15`) to that lower edge is `0.42 m`.

The console may be wall-mounted or floor-standing; that choice remains unresolved. The proposal does not select or instantiate a console asset.

**Telephone:** place the future narrative telephone on the console top, within comfortable standing reach. Neither `Hotel_AuxDeskPhone` nor `RealityBridge_PayphoneTerminal` is approved as the final narrative telephone asset.

## 7. Player Standing Candidates & Viewing Geometry

### 7.1 Candidate comparison

Candidate A is retained only as the Revision 1 comparison. Candidate B remains recommended.

| Candidate | Player root `(X, Y, Z)` | Geometric capsule gap to console front | Conservative planning gap to console front | Conservative margin to conceptual `X = -14.0` boundary | Camera-to-screen-plane distance | Horizontal / vertical screen angular extent |
|---|---|---:|---:|---:|---:|---:|
| **A (Revision 1)** | `(-13.55, -50.0, 18.90)` | `0.76 m` | `0.72 m` | `0.13 m` | `1.3845 m` | `23.66° × 14.74°` |
| **B (Recommended)** | `(-13.45, -50.0, 18.90)` | `0.66 m` | `0.62 m` | `0.23 m` | `1.2845 m` | `25.44° × 15.86°` |

The console-front gaps are measured along X from the player's eastmost geometric capsule extent (or conservative planning envelope) to the console's front face at `X = -12.51`.

The margin to `X = -14.0` is **not a wall clearance**. It is only the remaining distance between the player's westmost geometric/conservative planning envelope and the conceptual zone boundary.

### 7.2 Candidate B — preferred observation position

- Player root: `(-13.45, -50.0, 18.90)`
- Player yaw: `+90°`, facing `+X`
- Camera position (derived): `(-13.45, -48.40, 18.90)`
- Proposed screen plane center (conditional on parent rotations described in Section 5): `(-12.1655, -48.50, 18.90)`
- Perpendicular camera-to-screen distance: `1.2845 m`
- Screen-center vertical offset relative to the camera: `-0.10 m`
- Screen-center angle below the horizontal camera axis: `-4.45°`
- Horizontal center offset: `0°`

### 7.3 Exact angular calculations for Candidate B

Planning basis: vertical camera FOV `60°`; `16:9` aspect ratio for the calculation below. A 60° vertical FOV at 16:9 yields a horizontal FOV of approximately `91.49°`. The horizontal FOV must be recalculated if the actual camera aspect ratio differs at runtime.

With screen width `0.58 m`, screen height `0.36 m`, horizontal distance `d = 1.2845 m`, and vertical screen-center offset `-0.10 m`:

| Screen reference | Angle relative to horizontal camera axis |
|---|---:|
| Top edge, vertical centerline | `+3.56°` |
| Screen center | `-4.45°` |
| Bottom edge, vertical centerline | `-12.30°` |
| Total vertical angular extent | `15.86°` |
| Left/right edges, horizontal centerline | `±12.72°` |
| Total horizontal angular extent | `25.44°` |

The horizontal extent occupies approximately `27.8%` of the assumed `91.49°` horizontal FOV. The vertical extent occupies approximately `26.4%` of the `60°` vertical FOV.

The screen is therefore fully inside the assumed camera frustum without requiring a camera rotation. Its top edge is approximately `26.44°` below the upper vertical FOV boundary, and its bottom edge is approximately `17.70°` above the lower boundary. These are framing calculations, not a claim about subjective comfort or foveal perception.

### 7.4 Candidate B physical clearances (unit player scale assumption)

| Nearby geometry | Geometric clearance | Conservative planning clearance | Notes |
|---|---:|---:|---|
| Console front at `X = -12.51` | `0.66 m` | `0.62 m` | Along X from player capsule/envelope to console front |
| South partition interior face at `Z = 18.11` | `0.51 m` | `0.47 m` | From the player's southmost capsule/envelope edge |
| Maintenance opening nominal start at `Z = 19.80` | `0.62 m` | `0.58 m` | From the player's northmost capsule/envelope edge; opening itself remains unobstructed |
| Conceptual zone boundary `X = -14.0` | `0.27 m` | `0.23 m` | Not a physical collider or wall |
| Ceiling above capsule top | `1.05 m` | Not applicable | Capsule top `Y = -48.20`; ceiling `Y = -47.15` |

These are coordinate-derived clearances under the stated geometry and unit-scale assumptions. They are not a substitute for a Physics overlap/collision test in the final Unity scene.

## 8. Access-Point Analysis & Containment Alternatives

Both existing access points are open framed passages. The previous scene audit identified no door leaves or closure controllers associated with either opening.

Future containment alternatives remain unselected:

1. Physical service shutters or sliding barriers.
2. Architectural security gates.
3. Adaptive hotel infrastructure that extends or closes across the existing frames.

Do not imply that the hotel can already close these openings. Any barrier, animation, collider, obstruction response, and interaction behavior will require a separate approved implementation task.

## 9. Lighting & Optical Baseline

The previous scene inventory identified **18 Light components in the full scene, 16 enabled**. This is an inventory result, not a formal lighting budget.

The nearest previously identified corridor light was reported at approximately `(-10.30, -47.50, 21.00)`, with intensity `0.88` and range `7.8 m`. It is east of the proposed monitor wall. The previous design audit reasoned that the east wall should block direct illumination from this source onto the `-X`-facing monitor. That conclusion should be confirmed visually after the monitor is placed; no additional Light component is proposed at this stage.

Preserve the experimentally validated optical baseline:

- `modulationDepthM = 0.090`
- `messagePayload = 108-B`
- `flipHorizontalUv = 0`

Do not alter the shader, mask-generation logic, or optical calibration as part of the spatial implementation.

## 10. Top-Down Floor Plan (X/Z Axes)

Schematic only; not to scale. X increases toward the east (right); Z increases toward the north (up). `X = -14.0` is a conceptual zone boundary, not a wall.

```text
                                      NORTH (+Z)
                                           ↑
Z=23.4  +-------------------[ Linen Pass: X=-14.8..-13.4 ]----------------+
        |   WESTERN UTILITY / BIOLOGICAL ZONE | EASTERN STRIP              |
        |   Pipes, micelium, fauna, evidence  |                            |
Z=21.2  |                                     | [Maintenance opening] ---> |
        |                                     |   X=-12.0, Z=19.8..21.2     |
Z=19.8  |   - - - conceptual X=-14.0 - - - - |                            |
Z=19.35 |                                     |  +------------------+      |
Z=18.90 |                                     | P                  | M    |
        |                                     | (-13.45,18.90)     |      |
Z=18.45 |                                     |  +------------------+      |
Z=18.11 |                                     |                            |
Z=18.0  +-------------------------------------+----------------------------+
        X=-16.0                              X=-14.0                    X=-12.0
                                               Player       Console     Monitor
                                                            X=-12.51..   wall inner
                                                            -12.11       face=-12.11
```

The console occupies `X = -12.51..-12.11` and `Z = 18.45..19.35`. The monitor is mounted on the east wall at approximately `Z = 18.90`. The player is at Candidate B facing `+X`.

## 11. Side Elevation (X/Y Plane; Looking Along the Z Axis)

Schematic only; not to scale. The monitor mounting and screen-plane X coordinates remain conditional on the inherited-rotation check in Section 5.

```text
Y=-47.15  --------------------------------------------------------------- Ceiling

Y=-48.20          + top of geometric player capsule
Y=-48.27                                                   + monitor top
Y=-48.32                                                   + screen top
Y=-48.40          O camera / eye
Y=-48.50          |                                      [screen center]
Y=-48.68                                                   + screen bottom
Y=-48.73                                                   + bezel bottom
Y=-49.15                                                   + console top / phone

Y=-50.00  ================= floor ================================
             X=-13.45                                  X≈-12.13
             Player root                               Monitor root
                                                      Console: X=-12.51..-12.11
```

## 12. Verified Facts vs. Proposals vs. Unresolved Decisions

| Category | Item | Value / status |
|---|---|---|
| **Verified / previously audited** | Room envelope and wall layout | `X=-16..-12`, `Z=18..23.4`, floor `Y=-50`, ceiling `Y=-47.15` |
| **Verified / recorded canonical player configuration** | CharacterController | `height=1.80`, `radius=0.28`, `center=(0,0.90,0)`, `skinWidth=0.04`, `stepOffset=0.30`, `slopeLimit=45°`, `minMoveDistance=0.001` |
| **Verified / recorded player configuration** | Camera local position | `(0,1.60,0)` relative to player root |
| **Derived, unit-scale assumption** | Candidate B geometric capsule bounds | X `[-13.73,-13.17]`, Y `[-50.00,-48.20]`, Z `[18.62,19.18]` |
| **Derived, conditional** | Candidate B camera world position | `(-13.45,-48.40,18.90)` |
| **Previously recorded local monitor geometry** | Bezel, trim, feed | Local dimensions and offsets as listed in Section 5 |
| **Proposed** | Monitor | Root `(-12.1325,-48.50,18.90)`, yaw `-90°`, subject to inherited-rotation/collider verification |
| **Proposed** | Console | `0.90 × 0.40 × 0.85 m`, center `(-12.31, -49.575, 18.90)` if its vertical center is set from a floor-standing 0.85 m height; final attachment style undecided |
| **Recommended candidate** | Player | Root `(-13.45,-50.0,18.90)`, yaw `+90°` |
| **Derived, 16:9 planning basis** | Screen framing | `25.44° × 15.86°` in a `91.49° × 60°` camera FOV |
| **Unresolved** | Player transform scale and runtime overrides | Must confirm `Transform.lossyScale`, active camera FOV, and runtime aspect ratio at implementation preflight |
| **Unresolved** | Monitor inherited rotations and collider bounds | Confirm all parent rotations plus bezel `BoxCollider.center/size` and world bounds |
| **Unresolved** | Final console implementation | Wall-mounted vs. floor-standing; asset and support details |
| **Unresolved** | Telephone | Final narrative asset and interaction details |
| **Unresolved** | Containment | Barrier type for each opening |
| **Unresolved** | Lighting | Visual confirmation after physical monitor placement; no additional lights planned |

**Console center correction note:** The proposed console spans `Y = -50.00` to `Y = -49.15` if floor-standing with height `0.85 m`, so its geometric center would be `Y = -49.575`. The previous revision specified its top elevation but did not explicitly state its center Y. A wall-mounted console may use a different support arrangement while preserving the same top elevation and footprint.

## 13. Risks, Constraints & Implementation Dependencies

- The preferred Player B location has a coordinate-derived `0.66 m` geometric gap to the console front (`0.62 m` using the conservative horizontal planning envelope). Verify the final asset footprint and player collision in Unity before approval.
- The conceptual `X=-14.0` zone boundary is not a wall; all references to clearance from it must remain explicitly conceptual.
- The monitor's flush mounting is conditional on identity inherited parent rotations and a centered bezel collider. Both details must be checked from the live hierarchy before implementation.
- The `60°` vertical FOV is the calculation baseline. The `91.49°` horizontal FOV applies only at 16:9. Actual runtime aspect ratio must be used for a final framing check.
- The two access openings have no identified existing closure mechanisms. Containment requires new approved geometry, colliders, and behavior.
- The future optical sequence is expected to temporarily lock player movement and camera rotation. This is a future implementation requirement and is not part of this document's implementation scope.
- The optical settings remain fixed at `m=0.090` and payload `108-B` during all subsequent spatial experiments unless the user explicitly changes that decision.

## 14. Narrative & Player-Flow Context

The intended future sequence is:

1. The player enters Housekeeping Utility Room and remains free to explore.
2. The telephone begins ringing only when the hotel has independently decided to intervene; entering the room alone must not trigger the call.
3. The player retains the choice to answer or not answer.
4. If answered, the hotel intervenes through the telephone.
5. The hotel secures both access points using a separately implemented containment mechanism.
6. The player is oriented toward the optical monitor.
7. Player movement and camera rotation are temporarily locked during the optical observation window.
8. The optical observation sequence begins using the established baseline.

This document does not define the final telephone dialogue, trigger conditions, containment mechanism, or optical sequence controller.

## 15. Recommended Implementation Sequence (Awaiting Approval)

1. User reviews and approves the spatial arrangement, including the remaining conditional monitor-mount details.
2. Perform a short implementation preflight to confirm player root scale, live camera FOV/aspect ratio, monitor inherited rotations, and bezel collider bounds.
3. Place the monitor and console using the approved geometry; add the selected telephone asset only after the user approves it.
4. Build and visually inspect the static station, screen orientation, player approach, and physical clearances before adding containment behavior.
5. Implement the two access-point containment mechanisms as a separate, scoped task.
6. Implement the telephone interaction and the later player/camera lock plus temporary 60 FPS presentation profile with restoration of original values.
7. Conduct the optical validation in the final room with the established `m = 0.090` baseline.

---

---

## 16. Revision 2.3 Implemented North-Wall Surveillance Station (Supersedes Sections 5–7 East-Wall Table Layout)

The Revision 2.2 east-wall/four-leg table layout has been superseded and replaced in `BackroomsLevel1Scene.unity` by the following north-wall industrial surveillance cabinet arrangement:

- **North Wall Section (`NorthWing_Housekeeping_UtilityLinenPass_Right`):** Wall centerline `Z = 23.40`, thickness `0.22 m` → verified interior south face **`Z = 23.2900`**. Clear span between Linen Pass `JambR` east edge (`X = -13.3925`) and east wall interior face (`X = -12.1100`) is **`1.2825 m`**.
- **CCTV Monitor (`RealityBridge_CctvPhotoFrame`):**
  - World Position: **`(-12.755, -48.50, 23.2675)`**, World Yaw: **`180°`**, Scale: `(1, 1, 1)`.
  - Bezel back face sits flush at **`Z = 23.2900`**; optical feed screen plane sits at **`Z = 23.2345`** with world front normal **`(0, 0, -1)`** facing south toward the approaching player.
- **Enclosed Industrial Surveillance Cabinet (`Housekeeping_SurveillanceConsole`):**
  - World Position: **`(-12.755, -49.575, 23.09)`**, Dimensions: **`0.90 m (X) × 0.85 m (Y) × 0.40 m (Z)`**, Floor-supported (`Y = -50.00` to `-49.15`), `Z = [22.89, 23.29]`, `X = [-13.205, -12.305]`.
  - Clearances: `0.1875 m` east of `LinenPass_JambR` (`-13.3925`), `0.195 m` west of East Wall (`-12.1100`), flush to North Wall (`23.2900`), leaving full south approach clearance across the eastern strip and zero obstruction of the Linen Pass (`X = -14.80..-13.40`) or Maintenance doorway (`Z = 19.80..21.20`).
  - Construction: Recessed plinth, enclosed solid steel body, metal top deck, side trim rails, south-facing control panel bezel with 2 rotary selectors, 3 toggle switches, 2 indicator lamps, and vertical wall conduit linking cabinet top to monitor bezel bottom (visual-only, zero scripts added).
- **Relocated Desk Telephone (`Hotel_AuxDeskPhone`):**
  - Final Hierarchy: `BackroomsLevel1_Root/Backrooms_Architecture/Hotel_NorthWing_M1/NorthWing_HousekeepingCore/Housekeeping_SurveillanceConsole/Hotel_AuxDeskPhone`
  - World Position: **`(-12.975, -49.15, 23.07)`** (`localRotation = (0, 12°, 0)`), single scene instance, `RemanenciaAuxDeskPhone.enabled = false`.
- **Natural South-Facing Approach Position:** Standing south of the cabinet around **`(-12.755, -50.00, 21.95)`** facing north (`yaw = 0°`) places the player eye at `Y = -48.40` (`1.2845 m` perpendicular distance from the screen plane at `Z = 23.2345`, `0.94 m` in front of the cabinet front at `Z = 22.89`).

---

## 17. Revision 3.0 Implemented Hotel Surveillance Room (Supersedes Revision 2.3 Right-Wall Cabinet)

1. **Narrative Designation:** **Hotel Surveillance Room** — originally intended as an internal monitoring room left partially unfinished before the hotel's abandonment (`NorthWing_HousekeepingCore` retained as stable technical hierarchy). The former `Linen Pass` passage interpretation is permanently retired.
2. **North-Wall Architectural Frame & Permanent Infill (`SurveillanceRoom_NorthWallInfill`):**
   - Original surround preserved (`JambL` at `X=-14.78`, `JambR` at `X=-13.42`, `HeaderTrim` at `Y=-47.80`, `Transom` at `Y=-47.475`; exact center **`X = -14.10`**; inner clear opening `1.305 × 2.20 m`, outer jamb span `1.415 m`).
   - `Infill_ConcreteCore` (`pos = (-14.10, -48.90, 23.40)`, `scale = (1.40, 2.20, 0.22)`, `Backrooms_YellowWallpaper.mat`, solid `BoxCollider`) seals the entire aperture non-traversably, fronted by `Infill_MonitorBackingPanel` (`(-14.10, -48.46, 23.280)`, `1.22 × 1.06 × 0.020 m`, `Remanencia_Level0_IndustrialMetal.mat`), top/bottom rails, and `Infill_CenterConduit`.
3. **Central CCTV Monitor (`RealityBridge_CctvPhotoFrame`):**
   - World Position: **`(-14.10, -48.50, 23.2475)`**, World Yaw: **`180°`**, Screen Front Normal: **`(0, 0, -1)`** (south), Bezel Back: `Z = 23.2700` (flush on backing panel), Screen Plane: `Z = 23.2145`. Optical settings unchanged (`0.090`, `"108-B"`, `flipHorizontalUv = 0`, `0.50`, `linearAverage = true`, `nullTrim = 0`, `N = 2`).
4. **Open-Frame Industrial Worktable (`Housekeeping_SurveillanceConsole`):**
   - World Position: **`(-14.10, -49.61, 22.95)`**, Length `1.50 m` (`X = [-14.85, -13.35]`), Depth `0.62 m` (`Z = [22.64, 23.26]`, `0.03 m` wall gap), Height `0.78 m` (`Y = [-50.00, -49.22]`), Tabletop: **`Y = -49.22`**.
   - Open-frame end legs (`x = ±0.71`) leave **`1.36 m (W) × 0.5575 m (D) × 0.73 m (H)`** of unobstructed central knee clearance (zero lower cabinet or front panel).
   - Tabletop accessories: visual-only `Worktable_AnalogControlUnit` (right side) and `Worktable_SignalJunction`.
5. **Reused Desk Telephone (`Hotel_AuxDeskPhone`):**
   - Path: `BackroomsLevel1_Root/Backrooms_Architecture/Hotel_NorthWing_M1/NorthWing_HousekeepingCore/Housekeeping_SurveillanceConsole/Hotel_AuxDeskPhone`
   - World Position: **`(-14.58, -49.22, 22.91)`**, single scene instance, `RemanenciaAuxDeskPhone.enabled = false`.
6. **Preserved Room & Approach Geometry:**
   - SW pipe risers/valves, fungi/mycelium, `Faunal_Utility_Traces`, `Hotel_Evidence_Cobalt60RumorNote`, `NorthWing_FutureAnchor_WestFrameTop`, Maintenance Corridor doorway (`Z = 19.80..21.20`), and all `18` scene lights remain untouched.
   - Centered south-facing standing observation position: **`(-14.10, -50.00, 21.85)`** facing north (`yaw = 0°`), eye at `Y = -48.40` (`1.3645 m` from screen plane `Z = 23.2145`, `0.79 m` gap to tabletop front `Z = 22.64`).

---

## 18. Revision 4.0 Implemented Layout — Housekeeping Storage (`Hotel Surveillance Room`) & Restored Service / Utility Room

### Room Distinction
1. **Housekeeping Storage → Hotel Surveillance Room / Sala de Vigilancia del Hotel:** `X = [-16.0, -12.0]`, `Z = [12.0, 18.0]` (`4.0 × 6.0 m`), single entrance from Maintenance Access Corridor at `X = -12.0`, `Z = 14.20..15.60` (`NorthWing_Housekeeping_StorageWallE`).
2. **Service / Utility Room (Restored):** `X = [-16.0, -12.0]`, `Z = [18.0, 23.4]` (`4.0 × 5.4 m`). Incorrect north-wall infill removed; original `1.40 m` open framed `Utility ↔ Linen` passage (`NorthWing_Housekeeping_UtilityLinenPass_JambL/JambR/HeaderTrim/Transom` at `Z = 23.40`) restored; all SW pipe risers, fungi/mycelium, 7 `Faunal_Utility_Traces`, `Hotel_Evidence_Cobalt60RumorNote`, and `NorthWing_FutureAnchor_WestFrameTop` preserved intact.
3. **Linen / Storage Room:** `X = [-16.0, -12.0]`, `Z = [23.4, 28.8]` (`4.0 × 5.4 m`).

### Surveillance Workstation in Housekeeping Storage (West Wall)
- **Selected Long Wall:** Uninterrupted 6 m west wall (`X = -16.0`, `outerT = 0.26 m`, interior east-facing plane **`X = -15.8700`**) directly opposite the east entrance.
- **CCTV Monitor (`RealityBridge_CctvPhotoFrame`):** World `(-15.8475, -48.50, 15.00)`, yaw `+90°`, screen normal **`(1, 0, 0)`** (east), bezel back flush at `X = -15.8700`, screen plane at `X = -15.8145`. Side wall/table space reserved for two future auxiliary monitors without modifying the table. Optical settings unchanged (`0.090`, `"108-B"`, `flipHorizontalUv = 0`, `0.50`, `linearAverage = true`, `nullTrim = 0`, `N = 2`).
- **Enlarged Open-Frame Industrial Worktable (`Housekeeping_SurveillanceConsole`):** World `(-15.48, -49.62, 15.00)`, length `2.30 m` (`Z = [13.85, 16.15]`), depth `0.72 m` (`X = [-15.84, -15.12]`, `0.03 m` wall gap), height `0.76 m` (top **`Y = -49.24`**). Open knee space: **`2.12 m (W) × 0.65 m (D) × 0.71 m (H)`**.
- **Tabletop Equipment:** `Worktable_Keyboard` + `Worktable_Mouse` centered in front of the monitor (`Z = 15.00..15.31`), `Worktable_AnalogControlUnit` + `Worktable_SignalJunction` on north-rear right (`Z = 15.76`), and single reused `Hotel_AuxDeskPhone` on south tabletop (`(-15.46, -49.24, 14.30)`, `RemanenciaAuxDeskPhone.enabled = false`).
- **Bilingual Entrance Sign (`Hotel_Sign_SurveillanceRoom`):** Mounted above Housekeeping Storage doorway at `(-11.878, -47.50, 14.90)`, yaw `+90°`, `1.44 × 0.24 × 0.020 m`, texture `T_Remanencia_Sign_Surveillance.png` (`"SALA DE VIGILANCIA / SECURITY MONITORING ROOM"`, matching `ÁREA DE MANTENIMIENTO / MAINTENANCE AREA` style).
