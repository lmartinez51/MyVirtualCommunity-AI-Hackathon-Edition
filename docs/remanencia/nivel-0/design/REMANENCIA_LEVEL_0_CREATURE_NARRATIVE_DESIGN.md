# REMANENCIA — Nivel 0: Creature Narrative Design

**Project:** My Virtual Community — *A Living World Beyond Reality.*  
**Universe:** **Remanencia**  
**Territory:** **Nivel 0 — Hotel de las Palomas**  
**Version:** 0.1 — consolidated creature narrative direction  
**Date:** December 20, 2026  
**Status:** Superseded for production behavior by ambient fauna (`07.53C.8` / `17b08cf`) and static den evidence placement (`07.53D`)
**Related documents:** [Narrative Foundation](../foundation/REMANENCIA_NIVEL_0_NARRATIVE_FOUNDATION.md) · [Implementation Roadmap](../foundation/REMANENCIA_NIVEL_0_IMPLEMENTATION_ROADMAP.md)

> **Production reconciliation (`07.53D`):** Both creatures operate exclusively as **ambient fauna** (`RemanenciaAmbientFaunaBehavior`: roam, detect, evade, recover, resume roaming). Carrying, generic scavenging, refuge transport, territorial defense, and stash defense are retired/historical only. `Hotel_Evidence_RiemannRemains` (`-06`) and Camila-gated `Stash_RiemannBadge` (`-07`) reside statically inside `BackroomsLevel1_Root/Remanencia_MaleTerritorialStash`; `ElRiman_AbandonedLeftShoe` is environmental coherence only and `Stash_JMASBadge` is a non-interactive visual easter egg. The first valid post-Camila badge read triggers one auxiliary `Hotel_AuxDeskPhone` ring and a blank-powered-on `HotelSurveillanceMonitor` (`07.53D`); the full Hotel telephone response (`07.54`) remains deferred under the three-primary-evidence threshold (`HasCompletedPrimaryHotelEvidence()`).
>
> The historical design sections below are preserved for creative context only.

## 1. Narrative Purpose

The creatures are part of the hotel's ecology and of the player's investigation. They should not function merely as conventional enemies, combat encounters, or mission dispensers.

Their behavior gives the player a way to discover the remains of a missing person and later connect those remains to an identity. The player learns by observing movement, guarding, concealment, object placement, and changes in the environment. The creatures do not need to understand the human story they are helping reveal.

The female and male have distinct roles:

- **Female:** evasive carrier/scavenger that transports and hides the original leg remains associated with Riemann.
- **Male:** instinctive collector and local territorial defender whose stash contains Riemann's worn badge, the original abandoned left shoe, and the separate `JMAS` visual easter egg.

The two roles are narratively connected through the objects and the player's investigation. No direct communication or coordination between the creatures is part of the approved design at this stage.

## 2. Primary Evidence and Object Ownership

| Item | Owner / location | Narrative role | Progression rule |
|---|---|---|---|
| `Hotel_Evidence_RiemannRemains` | Transported and concealed by the female | The original human leg remains; primary evidence #2. | Must remain the same original object. Preserve `clue:remanencia-hotel-riemann-remains-06`; AI movement/carry/drop must not record player discovery. |
| `Stash_RiemannBadge` | Male's stash | Worn identification badge reading **Jorge Bernardo Riemann**; primary evidence #3. | Intended to be player-inspectable and recorded as evidence. Current scene object lacks an interactable and `EvidenceId`; this is an implementation gap. |
| `ElRiman_AbandonedLeftShoe` | Male's stash | The original abandoned left shoe, moved from Room 111-B for environmental/story continuity. | Exactly one original object. No interaction, EvidenceId, journal discovery, mission progress, or gating. |
| `Stash_JMASBadge` | Male's stash | Separate dark-humor visual easter egg. It displays the blue initials `JMAS` only. | No name, photo, number, additional explanatory text, interaction, EvidenceId, or progression. Do not infer or explain the initials. |
| `Remanencia_Fauna_ScavengedFragment_01` | Generic female scavenging route | Ordinary environmental scavenging prop, independent from the Riemann story. | Never a clue, never counted as primary evidence, and never a substitute or duplicate for the leg remains. |

### 2.1. Evidence identity

The badge is the item that connects the remains to a name. Its partial wear is visual ambiguity, not an invitation to invent an alternate identity. Keep the leg and badge separate. Avoid using the internal nickname `El Riman` as an in-world identity reveal; the badge is the meaningful identity clue.

### 2.2. Male knowledge boundary

The male does not know who Jorge Bernardo Riemann was and does not understand what the badge means to the player. It protects the objects because they belong to its stash. Its defense is instinctive and territorial, not a deliberate attempt to conceal a murder or protect a secret identity.

## 3. Female — Evasive Carrier and Scavenger

### 3.1. Core behavior

The female has an ordinary scavenging behavior and a separate story-critical carrying behavior. The ordinary cycle can acquire `Remanencia_Fauna_ScavengedFragment_01` in Linen Hideout and return it to Supply Storage. That activity is ecological background and exists independently of the Riemann remains.

The narrative behavior must acquire, carry, conceal, recover, and relocate the original `Hotel_Evidence_RiemannRemains`. It must never generate a second leg, replace the object with a proxy, or merge the story item with the generic fragment.

The player is expected to observe, follow, anticipate, or physically obstruct viable routes. Direct attack or touch interactions are not required by this design.

### 3.2. Intended refuge progression

The approved high-level refuge concept contains four locations/stages:

1. **Supply Storage** — initial den / primary stash point for the female's activity.
2. **Linen Hideout** — secondary concealed refuge used when the first location is threatened.
3. **Room 201** — higher refuge reached through the physical F-R1 route when the Linen refuge is approached or compromised.
4. **Room 203** — later/final refuge when pressure continues beyond Room 201.

The precise moment at which the female moves between these refuges, whether every stage requires a separate threat condition, and the initial world position of the leg must remain consistent with the actual scene and be validated in PlayMode.

**Placement discrepancy to resolve:** an earlier narrative proposal placed the leg initially, partially concealed, in Linen Hideout. The current production scene reviewed for this document places the original object in North Wing Maintenance Corridor, and the current narrative controller deposits it at Supply Storage before its tested threat-triggered relocation to Linen. Do not move the object automatically; resolve the starting position as an explicit creator decision.

### 3.3. Physical abandonment

If the player physically blocks a valid cargo-compatible route while the female is threatened and the obstruction persists for the confirmation period, the female may abandon the remains to escape. The drop must be a real physical release: the carry animation completes, the object detaches from the creature, and the original evidence interactable becomes available to the player again.

The intended final beat is abandonment when the female is cornered at the last viable refuge (Room 203). The player must not be able to trigger abandonment merely because a route is statically invalid; the route must otherwise be valid and the player's actual collider/CharacterController must occupy a passage.

After the player inspects and discovers the remains, the female's narrative carry system must lock: no new acquisition, recovery, or relocation of that evidence. AI behavior must never record player discovery on its own.

### 3.4. Current implementation and verified scope

Reviewed against branch `product/unity-fellowship-2027` at commit `4997df4021d5f26206f63836fef10bf61376c307`:

- `RemanenciaFemaleNarrativeCarryController` is initialized with the production female and the original remains object.
- The production narrative controller currently configures two deposit targets: Supply Storage and Linen Hideout.
- PlayMode test `ProductionFemale_AutonomousConcealment_AndThreatTriggeredRelocation_SupplyStorageToLinen` proves autonomous acquisition of the original remains, deposit in Supply Storage, threat to that stash, recovery, relocation to Linen, and final position near the Linen Hideout.
- PlayMode test `ProductionFemale_Cornering_AtF1Chokepoint_AbandonsOnce_AndLocksDiscovery` proves real player obstruction at F1, sustained cornering, physical drop completion, preservation of the original evidence ID, and separate player discovery/lock behavior.
- The production evasive system has four refuge stages and the route graph contains upper-floor nodes/routes, but this does **not** establish that the same story remains are carried through Room 201 and Room 203. No end-to-end PlayMode proof for that complete cargo route was found in the reviewed scope.
- The F1 abandonment test proves a valid ground-floor cornering case; it does not prove abandonment in Room 203.

Relevant implementation files:

- `unity-client/Assets/Scripts/Remanencia/Fauna/RemanenciaProductionFemaleBootstrap.cs`
- `unity-client/Assets/Scripts/Remanencia/Fauna/RemanenciaFemaleNarrativeCarryController.cs`
- `unity-client/Assets/Scripts/Remanencia/Fauna/RemanenciaFemaleRemnantCarryBehavior.cs`
- `unity-client/Assets/Tests/PlayMode/RemanenciaFemaleNarrativeRelocationPlayModeTests.cs`
- `unity-client/Assets/Tests/PlayMode/RemanenciaFemaleSpatialCorneringPlayModeTests.cs`
- `unity-client/Assets/Tests/PlayMode/RemanenciaProductionFemalePlayModeTests.cs`

## 4. Male — Instinctive Collector and Local Stash Defender

### 4.1. Stash composition

The male's stash is located in the southwest pocket of the Unfinished Construction Bay, anchored independently of the 13 protected habitat anchors:

- Root: `BackroomsLevel1_Root/Remanencia_MaleTerritorialStash`
- Anchor: `Remanencia_Fauna_MaleStashAnchor`
- Reviewed anchor position: `(-26.15, -50.00, 14.35)`

The stash contains:

- `Stash_RiemannBadge` — worn badge with `Jorge Bernardo Riemann`;
- the original `ElRiman_AbandonedLeftShoe`, moved from Room 111-B without duplication;
- `Stash_JMASBadge` — blue `JMAS` initials only;
- five subordinate construction-bay debris pieces.

The arrangement should read as a messy animal hoard. Do not arrange the badge, shoe, or `JMAS` item as a ceremonial display or altar.

### 4.2. Local defense behavior

The male protects the stash, not the whole hotel. Its behavior is a small local territorial response: idle/guard, alert, confront, and disengage. It must not become a global patrol, long-range hunter, damage-dealing enemy, or permanent pursuit system.

The reviewed implementation retains these boundaries:

- `territorialModeEnabled = false`;
- stash intrusion radius `2.4 m`;
- stash leash radius `3.5 m` from the stash anchor;
- same-floor tolerance `1.25 m`;
- confront standoff `1.85 m`;
- `Walk` gait only;
- no attacks, damage, or pursuit outside the local perimeter.

The stash is already composed in the scene and defended by the male. Do not claim that the male currently has an autonomous dynamic object-collection routine; the implemented behavior protects the prepared stash.

### 4.3. Badge discovery requirement

The badge must become the third primary evidence. The player should discover it through observation and inspection after understanding or navigating the male's local defense. This does not require killing, touching, or attacking the creature.

**Current implementation gap:** the builder and EditMode tests explicitly enforce that `Stash_RiemannBadge` has no `RemanenciaPrimaryClueInteractable` and no `EvidenceId`. That is correct for a purely decorative prop, but incomplete for the currently approved narrative role. A future implementation increment must introduce the badge evidence deliberately, define its stable progression ID and inspection content, and preserve the no-interaction rules for the shoe and `JMAS` badge.

> **07.53C / 07.53C.1 update:** `clue:remanencia-hotel-riemann-badge-07` is registered in `NarrativeProgressionData.cs`, `DiscoveryJournalCatalog.cs` (ES/EN), `RemanenciaPrimaryClueInteractable.cs` (`PrimaryClueKind.RiemannBadge`), `RemanenciaMaleTerritorialStashBuilder.cs`, and **persisted in `BackroomsLevel1Scene.unity`** (`BUILDER_EXIT=0`). Verified in `RemanenciaMaleTerritorialStashEditModeTests` (`1/1` Passed) and `RemanenciaMaleStashDefensePlayModeTests` (`5/5` Passed, including `AcceptanceE` asserting the live inspectable badge and non-interactive shoe/`JMAS`). Deterministic single-owner arbitration (`HasActiveOwnership`) is wired between `RemanenciaFemaleNarrativeCarryController` and `RemanenciaFemaleScavengingBehavior`. Remaining items before 07.54: validating upper-floor cargo transit (`F-R1 -> Room 201 -> Room 203`) and Room 203 abandonment in PlayMode, and the creator's decision on initial remains placement (Maintenance Corridor vs. Linen Hideout).

Relevant implementation files:

- `unity-client/Assets/Editor/RemanenciaMaleTerritorialStashBuilder.cs`
- `unity-client/Assets/Editor/RemanenciaMaleTerritorialStashEditModeTests.cs`
- `unity-client/Assets/Scripts/Remanencia/Fauna/RemanenciaMaleTerritorialBehavior.cs`
- `unity-client/Assets/Tests/PlayMode/RemanenciaMaleStashDefensePlayModeTests.cs`

## 5. Player Discovery and Narrative Sequence

The current intended primary evidence chain is:

1. **Newspaper QR:** the player notices the *El Umbral Fronterizo* newspaper, uses the QR/source as a real-world bridge, reads the article, and can discuss what stood out with the dormant/activated laptop assistant Camila. The conversation must not become a comprehension quiz or a mission checklist.
2. **Riemann remains:** the player discovers the female transporting or concealing the original leg. The AI's actions do not record player discovery; the player's own inspection does.
3. **Riemann badge:** the player observes the male's stash defense and discovers the worn badge. This links the remains to Jorge Bernardo Riemann.

The exact order of player exploration may remain flexible unless a later design explicitly requires a dependency. “1–2–3” expresses the conceptual relationship and the later three-evidence threshold, not a required HUD sequence.

After the three primary evidences have been discovered, the future phone sequence may begin. The phone and Hotel response are documented in the Hotel entity/exit rules and are not part of the current creature implementation task.

## 6. Presentation Rules

- Do not call the discoveries “Mission 1”, “Mission 2”, or “Mission 3” in the game world.
- Do not add mission counters, objective markers, floating arrows, or HUD checklists.
- Do not add forced “Press E to scan” or similar tutorial prompts to explain the evidence. Preserve existing interaction affordances where required by the current implementation, but do not expand them into explicit mission UI.
- Let curiosity initiate observation. Use diegetic sound, movement, environmental reaction, and retroactive journal feedback to confirm a meaningful discovery.
- Do not explain the full Riemann story through dialogue. The player should connect remains and badge.
- Do not make the male understand the badge's human meaning.
- Do not give the female the badge or the male the leg.
- Do not turn the generic scavenged fragment, the shoe, or the `JMAS` badge into clues.

## 7. Integrated Acceptance Criteria for the Next Creature Increment

The next implementation increment should not proceed to the phone. It should first demonstrate, through integrated tests and scene/runtime validation:

1. Only one original `Hotel_Evidence_RiemannRemains` exists and the female carries that object instance.
2. The generic fragment can be scavenged without being confused with the leg or recorded as evidence.
3. The two female carrying/scavenging behaviors have explicit deterministic ownership/arbitration and cannot issue conflicting locomotion/carry commands.
4. The leg reaches the approved refuges through viable physical paths, including F-R1, Room 201, and Room 203, with carry pose/animation and recovery verified.
5. F1 cornering remains a regression case; final-refuge cornering/drop in Room 203 is separately tested.
6. Once the player inspects the remains, the narrative carry/relocation lock persists and AI behavior does not record discoveries.
7. The male stash contains exactly one Riemann badge, exactly one original shoe, exactly one `JMAS` badge, and the intended debris composition.
8. The male protects only its local stash perimeter; broad territorial mode remains disabled and female behavior remains unaffected.
9. The badge is an inspectable third evidence, while the shoe and `JMAS` badge remain non-interactive and progression-neutral.
10. The player can discover the two creature roles without mandatory combat, mission HUD, or explanatory dialogue.

Only after this acceptance pass should 07.54 be opened for the phone/Hotel response sequence.

## 8. Explicitly Out of Scope

- Direct communication, signaling, or cooperative behavior between the female and male.
- Combat, attacks, damage, weapons, or a global hunting system.
- Changing the 13 habitat anchors or broad territorial settings as a shortcut to stash defense.
- Replacing the original leg with a duplicate or narrative proxy.
- Converting the shoe or `JMAS` easter egg into evidence.
- Implementing the Hotel phone call or final exit authorization as part of the creature integration increment.


---

## 07.53C.5 — Female Behavior Architecture Consolidation (Verified Snapshot)

### Implemented in code
- **Single decision authority:** Added `RemanenciaFemaleBehaviorCoordinator` (`unity-client/Assets/Scripts/Remanencia/Fauna/RemanenciaFemaleBehaviorCoordinator.cs`) owning high-level mode selection, locomotion ownership (`NarrativeCarry`, `Evasive`, `GenericScavenging`), and authoritative refuge stage synchronization.
- **Coordinated / standalone execution:** Added `SetCoordinatedMode(bool)` to `RemanenciaFemaleEvasiveBehavior`, `RemanenciaFemaleNarrativeCarryController`, and `RemanenciaFemaleScavengingBehavior`. In production (`RemanenciaProductionFemaleBootstrap`), the coordinator runs the single deterministic `Update()` tick; standalone BehaviorLab execution remains intact when no coordinator is attached.
- **3D floor semantics:** Added `RemanenciaFaunaRoutePlanner.FloorElevationTolerance` (`0.75 m`) and `IsSameFloor(...)`. Updated narrative deposit arrival, stash-threat evaluation (using `ResolvedObserverRoot` floor elevation), and multi-floor cornering to enforce floor separation (`Linen Y = -50.00` vs. `Room 201 Y = -46.40`).
- **Reusable multi-segment routing:** Added `RemanenciaFaunaRoutePlanner.TryBuildMultiFloorRoute(...)` composing ground approach (with `followingClimbWaypoint`), F-R1 `CarryClimb`, and upper-floor ground route with live PhysX collision validation.
- **Deterministic floor grounding:** Added `RemanenciaFemaleRemnantCarryBehavior.TryGroundReleasedRemnant(...)` invoked by `DetachRemnantSafely()` when the released object has no active `Rigidbody` (e.g., `Hotel_Evidence_RiemannRemains`).
- **Terminal refuge (`Room 203`):** Removed the early `return` in `ConcealedAtRefuge` when no unvisited refuges remain so terminal custody can respond to threat and enter protected abandonment once cornered.

### Verification summary (current session)
- **EditMode (13/13 PASS):** `RemanenciaFemaleNarrativeCarryEditModeTests`, `RemanenciaProductionFemaleEditModeTests`, `RemanenciaMaleStashDefenseEditModeTests`, `RemanenciaMaleTerritorialStashEditModeTests`.
- **PlayMode (PASS):**
  - `RemanenciaMaleStashDefensePlayModeTests` (`AcceptanceA`–`AcceptanceF`): **6/6 PASS**
  - `RemanenciaFemaleSpatialCorneringPlayModeTests`: **1/1 PASS**
  - `RemanenciaFemaleNarrativeRelocationPlayModeTests`: **1/1 PASS**
- **PlayMode (Open):**
  - `RemanenciaFemaleUpperRefugePlayModeTests`: **0/1** (`Must relocate from Supply Storage to Linen Hideout` — player remains stationed inside `Supply Storage` blocking the `F-P1` approach during relocation).
- **Still open / creator decisions:**
  - Exact initial narrative acquisition pacing (`autoAcquireDelaySeconds = 1.1 s` preserved unchanged).
  - Exact `Room 203` re-pickup vs. immediate drop choreography.


---

## 07.53C.6 — Ambient Roaming and Evasion Fauna (Production Direction)

### Summary
Both production Remanencia beings now run one unified, reusable behavior component:
- **`RemanenciaAmbientFaunaBehavior`** (`unity-client/Assets/Scripts/Remanencia/Fauna/RemanenciaAmbientFaunaBehavior.cs`)
- State machine: `Roaming <-> IdlePause -> DetectingPlayer -> Evading -> Recovering -> Roaming`
- Dynamically selects reachable destinations from the injected `RemanenciaFaunaRouteGraph` (with optional `RemanenciaVerticalTransition` for multi-floor routes) using `RemanenciaFaunaRoutePlanner.TryBuildMultiFloorRoute(...)` and live PhysX collision validation.
- Enforces 3D floor separation (`RemanenciaFaunaRoutePlanner.IsSameFloor` using `ResolvedObserverRoot` foot elevation) and separate detection/recovery hysteresis thresholds.

### Retired from production runtime (kept in repo for BehaviorLab compatibility)
- Female: `RemanenciaFemaleNarrativeCarryController`, `RemanenciaFemaleScavengingBehavior`, `RemanenciaFemaleEvasiveBehavior`, `RemanenciaFemaleBehaviorCoordinator`.
- Male: `RemanenciaMaleTerritorialBehavior` (localized stash defense and territorial confrontation).

### Preserved narrative & scene content
- `Hotel_Evidence_RiemannRemains` remains untouched at `(-10.10, -50.00, 22.10)`.
- `Stash_RiemannBadge`, `ElRiman_AbandonedLeftShoe`, `Stash_JMASBadge`, newspaper/QR clues, journal IDs, save compatibility, habitat anchors, lighting, and Hotel geometry remain intact.

### Current-session verification
- **PlayMode (`0753C6_playmode2.xml`):** `RemanenciaAmbientFaunaPlayModeTests.Production_BothCreatures_RunAmbientFauna_AndDisableRetiredBehaviors` — **1/1 PASS** (`EXIT=0`).


---

## 07.53C.7 — Ambient Fauna End-to-End Movement Validation (Verified)

### PlayMode Acceptance Suite (`RemanenciaAmbientFaunaPlayModeTests`, `0753C7_playmode_final.xml`, `EXIT=0`)
- **`TestA_BothCreatures_ProductionRoaming_Evasion_AndRecovery`:** **PASS**
  - Both Male and Female physically roamed to **>= 2 distinct destinations** using production movement speeds.
  - 3D floor separation verified against the opposite floor from the Female's live elevation.
  - Same-floor player detection triggered `Evading`, physically increasing separation.
  - Player departure triggered `Recovering` and resumed physical roaming to a new destination.
  - All retired production behaviors verified disabled; `Hotel_Evidence_RiemannRemains`, `Stash_RiemannBadge`, `ElRiman_AbandonedLeftShoe`, and `Stash_JMASBadge` verified intact.
- **`TestB_Female_DynamicObstruction_UsesBackoff_AndRecovers`:** **PASS**
  - Blocking `F-P1` with `FirstPersonPlayer` produced bounded retry/backoff (`WaitingForDynamicBlocker`, no runaway spam, no false arrival) and clean recovery.
- **`TestC_Female_FR1UpwardTraversal_WithoutCargo_LandsOnUpperFloor`:** **PASS**
  - Female physically ascended `F-R1` from `Linen` (`Y = -50.00`) to `Room 201` (`Y = -46.40`) without cargo constraints (`outcome=ReachedDestination`).


---

## 07.53C.8 — Ambient Fauna Final Acceptance Evidence (Verified)

### PlayMode Final Suite (`0753C8_playmode_final.xml`, **3/3 PASS**, `106.08s`)
- **Female Roaming (5 physical arrivals):** `F1_West` (`3.0s`), `F1_East` (`6.8s`), `ChaseTop` (`20.7s`, climbed `F-R1`), `Room201` (`25.9s`), `ChaseTop` (`31.0s`).
- **Male Roaming (2 physical arrivals):** `Unfin_EastDoorW` (`17.8s`), second arrival reached (`disp = 7.71m`, landed at `(-20.88, -50.00, 17.52)`).
- **Female Evasion & Recovery:** `1.10 m -> 7.61 m` (**`+6.51 m`**), `Room203`, `ReachedDestination` (`6.0s`); recovered (`recCount=1`) and resumed to `F3_Center` (`7.5s`).
- **Male Evasion & Recovery:** `1.10 m -> 5.52 m` (**`+4.42 m`**), `Unfin_NorthClear`, `ReachedDestination` (`3.5s`); recovered (`recCount=1`) and resumed to `MaleTerritory` (`6.2s`).
- **Dynamic Obstruction & Recovery (`TestB`):**
  - Female: blocked by `FirstPersonPlayer` (`retries=1`, `WaitingForDynamicBlocker` at `(-16.52, -50.00, 26.75)`), moved to `(-12.56, -50.00, 26.10)` (`disp=4.02m`) after clearing.
  - Male: blocked by `FirstPersonPlayer` (`retries=1`, `WaitingForDynamicBlocker` at `(-24.73, -50.00, 18.01)`), moved to `(-18.60, -50.00, 16.90)` (`recCount=1`) after clearing.
- **Multi-Floor Capability Matrix:**
  - Female `F-R1` upward (no cargo): **Verified** (`14.9s`, `ReachedDestination` at `Room201 (-14.50, -46.40, 26.20)`).
  - Female `F-R1` downward: **Not supported** by `TryBuildMultiFloorRoute`.
  - Male: **Ground floor (`Y = -50.00`) only**; no vertical transition configured in `CreateProductionMaleGraph`.


---

## 07.53C.8 — Accepted Ambient Fauna Production Baseline

**Closure Status:** **CLOSED WITH DOCUMENTED LIMITATION**

### A. Accepted Behavior
Both Remanencia beings operate as ambient wildlife inhabiting the Hotel:
`Roaming ↔ IdlePause → DetectingPlayer → Evading → Recovering → Roaming`
- Autonomous roaming through reachable nodes of their injected `RemanenciaFaunaRouteGraph`.
- Same-floor player detection (`RemanenciaFaunaRoutePlanner.IsSameFloor` using `ResolvedObserverRoot` foot elevation) and physical evasion increasing separation.
- Recovery after the player clears `recoveryDistance` for `recoveryDurationSeconds`, followed by resumed physical roaming.
- Dynamic obstruction handling with bounded retries/backoff and recovery once cleared.
- No player interaction, combat, territorial defense, fragment scavenging, or narrative evidence manipulation.

### B. Production Architecture & Configuration
- **Single locomotion authority per creature:** `RemanenciaAmbientFaunaBehavior`.
- **Male (`RemanenciaProductionMaleBootstrap`):** `detectionDistance = 8.0m`, `recoveryDistance = 11.5m`, `walkSpeed = 0.42m/s`, `runSpeed = 1.25m/s`. Legacy `RemanenciaMaleTerritorialBehavior` disabled (`enabled = false`).
- **Female (`RemanenciaProductionFemaleBootstrap`):** `detectionDistance = 7.5m`, `recoveryDistance = 10.5m`, `walkSpeed = 0.48m/s`, `runSpeed = 1.42m/s`, `F-R1` upward transition configured. Legacy `RemanenciaFemaleEvasiveBehavior`, `RemanenciaFemaleScavengingBehavior`, `RemanenciaFemaleNarrativeCarryController`, and `RemanenciaFemaleBehaviorCoordinator` disabled (`enabled = false`).

### C. Verified Measurements (`0753C8_playmode_final.xml`)
- **Male Roaming:**
  - Start: `(-25.20, -50.00, 15.20)`
  - Arrival #1: `Unfin_EastDoorW` at `(-22.40, -50.00, 18.00)` (`17.8s`)
  - Arrival #2: Completed (`DestinationsReachedCount = 2`); exact node ID and timestamp were not recorded in `0753C8_playmode_final.xml` because the loop exited on the frame count reached `2`.
  - Net displacement at end of roaming phase: `7.71m`; net displacement at start of Male evasion `(-20.88, -50.00, 17.52)`: `4.90m`.
- **Female Roaming:**
  - Start: `(-17.50, -50.00, 26.80)`
  - Arrivals: `#1 F1_West` (`3.0s`), `#2 F1_East` (`6.8s`), `#3 ChaseTop` (`20.7s`, climbed `F-R1`), `#4 Room201` (`25.9s`), `#5 ChaseTop` (`31.0s`).
  - Net displacement at end of roaming phase: `4.55m`.
- **Evasion & Recovery:**
  - Male: `1.10m → 5.52m` (`+4.42m`), `Unfin_NorthClear`, `ReachedDestination` (`3.5s`); recovered (`recCount=1`) and resumed to `MaleTerritory` (`6.2s`).
  - Female: `1.10m → 7.61m` (`+6.51m`), `Room203`, `ReachedDestination` (`6.0s`); recovered (`recCount=1`) and resumed to `F3_Center` (`7.5s`).
- **Dynamic Obstruction:**
  - Male: blocked by `FirstPersonPlayer` (`retries=1`, `WaitingForDynamicBlocker` at `(-24.73, -50.00, 18.01)`), recovered to `(-18.60, -50.00, 16.90)` (`5.3s`).
  - Female: blocked by `FirstPersonPlayer` (`retries=1`, `WaitingForDynamicBlocker` at `(-16.52, -50.00, 26.75)`), displaced `4.02m` to `(-12.56, -50.00, 26.10)`.

### D. Verified Limitations
- Male is configured for ground-floor (`Y = -50.00`) roaming only; no vertical transition is configured in `CreateProductionMaleGraph`.
- Female has physically verified upward `F-R1` traversal without cargo (`14.9s`, `ReachedDestination` at `Room201`).
- Female downward `F-R1` traversal is not supported by `RemanenciaFaunaRoutePlanner.TryBuildMultiFloorRoute`.
- Future Hotel expansion requires navigable surfaces, route-graph nodes, graph edges, and vertical connections to be authored explicitly.

### E. Test Provenance
- **Unity:** `6000.3.25f1`
- **XML:** `0753C8_playmode_final.xml` (`3/3 PASS`, Exit code `0`, Total duration `106.08s`)
- **Tests:** `TestA_BothCreatures_ProductionRoaming_Evasion_AndRecovery`, `TestB_BothCreatures_DynamicObstruction_UsesBackoff_AndRecoversAfterClearing`, `TestC_Female_FR1UpwardTraversal_WithoutCargo_LandsOnUpperFloor`.

### F. Windows Production Build Provenance
- **Standard launcher:** `unity-client/Builds/Windows/MyVirtualCommunity.exe` (backup created before replacement)
- **Build method:** `WindowsStandaloneBuilder.BuildWindowsExecutable`
- **Result:** `BUILD SUCCEEDED!` (Exit code `0`, duration `50.9s`, total build size `258MB`, no alternate build directory).
- **Limitation:** An interactive launch/smoke test of the rebuilt executable was not executed.


---

## 07.53D — Male Den Composition Update

- Both creatures remain ambient fauna only (`RemanenciaAmbientFaunaBehavior`).
- The male den (`Remanencia_MaleTerritorialStash`) is now an environmental accumulation containing `Hotel_Evidence_RiemannRemains` alongside `Stash_RiemannBadge`, `ElRiman_AbandonedLeftShoe`, `Stash_JMASBadge`, and all `Stash_CollectedDebris`.
- Evidence is discovered and read exclusively by the player; creatures do not manipulate or gate evidence.
