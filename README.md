# My Virtual Community
## *A Living World Beyond Reality.*

> *"An interconnected first-person exploration adventure where authentic border life conceals an extraordinary network of hidden worlds."*

**My Virtual Community — A Living World Beyond Reality.** is a **single-player, first-person exploration and environmental mystery adventure** in active development for **Windows PC** using **Unity 6 (`6000.3.25f1`)**.

> **Development & Repository Notice:** This game is currently an **in-development playable prototype** transitioning toward its commercial vertical slice (*Unity Fellowship 2027* track on branch `product/unity-fellowship-2027`). It is **not** a finished commercial product, an AI assistant, an MMO, a persistent multiplayer metaverse, or a consumer-ready installer yet. The repository retains its original GitHub name (`MyVirtualCommunity-AI-Hackathon-Edition`) to preserve full Git history; all historical 2026 hackathon documentation is preserved verbatim in [`docs/archive/ai-hackathon-2026/`](docs/archive/ai-hackathon-2026/INDEX.md). The separate baseline repository `lmartinez51/MyVirtualCommunity` remains strictly read-only.

---

## 1. Game Overview & Creative Direction

Set along an authentic urban reconstruction of the **Ciudad Juárez–El Paso international border corridor** (**Avenida Benito Juárez** and the **Puente Internacional Paso del Norte**), *My Virtual Community* grounds the player in a living, schedule-driven binational city — and then peels back its ordinary surface to reveal concealed subterranean infrastructure and non-Euclidean liminal spaces.

- **Genre & Perspective:** Single-player first-person exploration and mystery adventure (`1.60 m` standing eye level, handheld flashlight `[F]`, direct environmental interaction `[E]`).
- **Tonal Contrast:** Everyday urban border realism (storefront schedules, bilingual street life, sunlit viaduct architecture) contrasting against dark subterranean storm drains and eerie liminal vaults.
- **Core Philosophy:** Observation-first spatial discovery backed by deterministic world rules, designed to operate offline-first with optional real-world bridges.

See [docs/GAME_VISION.md](docs/GAME_VISION.md) for the working creative pillars and open creator decisions.

---

## 2. Main Gameplay Concept

The commercial adventure loop (`PLANNED`, see [docs/CORE_GAME_LOOP.md](docs/CORE_GAME_LOOP.md) and [docs/VERTICAL_SLICE.md](docs/VERTICAL_SLICE.md)) centers on:

1. **Exploring the Living Surface:** Navigating Avenida Benito Juárez, local storefronts, and the Paso del Norte pedestrian corridor while observing daily schedules, architectural anomalies, and distinct residents.
2. **Uncovering Hidden Spaces:** Descending into the storm-drain network beneath the streets and breaching concealed doors through discovered clues and access codes.
3. **Crossing Thresholds & Encountering the Hotel:** Entering the unfinished **Remanencia — Nivel 0: Hotel de las Palomas** layer through the concealed door, investigating architectural anomalies and historical clues, and confronting an entity with unknown motivations (future permission-to-exit gameplay remains planned and unimplemented).

---

## 3. Verified World Inventory (`CONFIRMED`)

The current prototype physically constructs four interconnected narrative spaces across **two primary playable Unity scenes** (see [docs/WORLD_ATLAS.md](docs/WORLD_ATLAS.md) for full spatial details and the verified transition matrix):

| World Layer | Unity Scene | Verified Current State |
| :--- | :--- | :--- |
| **Main Reality Layer** *(Av. Benito Juárez, West Manzana, Paso del Norte Bridge & El Paso Inspection Plaza)* | `BorderCorridorScene.unity` | Physically constructed, playable, interactive: East & West commercial blocks, traversable *Óptica Fashion* interior, schedule-synced roll-up shutters, 4 dynamic toll barriers, Av. Juárez Digital Arch, and 7 autonomous Bobblehead NPCs with distinct roles. |
| **Underground Storm-Drain Network** *(La Cisterna / El Nudo, Sector C-0, Abasolo Siphon & Río Bravo Outflow)* | `BorderCorridorScene.unity` *(integrated beneath street level, not a separate scene)* | Physically constructed, playable, interactive: vaulted brick/concrete drains (`Y = -3.20 m` to `-8.45 m`), 4 sewer-entry manholes, dark fog atmosphere requiring `[F]` flashlight, interactive Río Bravo outflow gate, and **3 inspectable maintenance markings** (Sector C-0, La Cisterna, Sifón de Abasolo) forming the first environmental clue chain (`58` → `19` → `26`). **No underground NPCs exist yet.** |
| **Secret Room** *(Building A South Bay)* | `BorderCorridorScene.unity` | Physically constructed empty/dusty trapezoid vestibule behind a false wall with a 6-digit steel keypad door (authoritative code `"581926"` learned from the 3 underground clues) and an opaque `Threshold Veil` that additively loads **Remanencia — Nivel 0** (`BackroomsLevel1Scene.unity`). |
| **Remanencia — Nivel 0: Hotel de las Palomas** *(Liminal Territory; legacy scene filename `BackroomsLevel1Scene.unity`)* | `BackroomsLevel1Scene.unity` *(loaded/unloaded additively)* | Two-stratum hotel within a `47.26 m × 46.07 m` overall bounding envelope (`X ∈ [-27.26, +20.00]`, `Z ∈ [-12.00, +34.07]`): **Ground Floor (`FloorY = -50.000 m`)** totals **`~1,740 m²` net interior/partitioned area** (`~1,841 m²` gross structural footprint) — comprising `40.00 m × 24.00 m` (`960.0 m²` interior) Core Lobby/Rooms `101–106`, `32.00 m × 22.00 m` (`704.0 m²` gross / **`612.8 m²` net** excluding the `10.60 m × 8.60 m` [`91.16 m²`] central Courtyard Lightwell void) North Wing M1, and `10.87 m × 15.40 m` (`167.4 m²` net interior / `177.2 m²` outer) West Service Annex (walkable floor area is slightly lower due to interior partition walls); **First Upper Floor (`FloorY = -46.400 m`)** adds **`~389 m²`** of separate upper-stratum structural loop across Northwest Service Staircase, North Upper Gallery, Courtyard Lightwell Overlook, East Overhang, Upper Elevator Approach, and West Upper Guest Wing (`160.4 m²` slab footprint; see [REMANENCIA_HOTEL_ROOM_AND_SIGNAGE_INVENTORY.md](docs/remanencia/nivel-0/design/REMANENCIA_HOTEL_ROOM_AND_SIGNAGE_INVENTORY.md)): flickering fluorescents, twin-bay elevators across ground and first floors, 4 hotel narrative evidence clues + 2 primary clues (LED-lit *El Umbral Fronterizo* QR newspaper pedestal & `Hotel_Evidence_RiemannRemains` with damaged badge), reception intercom, payphone candidate, `ElRiman_AbandonedLeftShoe`, Room 111-B interior, 17.8-inch interactive laptop workstation hosting **Camila AI / Camila IA** (with dark aurora idle wallpaper), ecological/microfauna elements, and neutralized FM radio/CCTV environmental props. Legacy vault/portal mechanics (PDN-00 corkboard, `654321` Level-Ω safe, *El Ojo del Umbral*, *El Umbral de Lasser* portal, sealed notebook, signal monitor, Alexa, border telemetry terminal, and thermal printer) were retired in `07.35` / `07.35A`. The former NE exit door is blocked (`entry-only`). |

> **Retired Legacy Portal & Vault Mechanics (`CONFIRMED`):** The former **Dimensional Passage** (*Pasaje dimensional*, `portal:umbral-de-lasser`), Level-Ω safe (`654321`), *El Ojo del Umbral*, and PDN-00 evidence board were retired from the scene and active gameplay in **Implementation `07.35`** / **`07.35A`**. Historical progression IDs are preserved only for backward compatibility with existing schema v1 saves.

---

## 4. Technical Architecture Overview (`CONFIRMED`)

- **Unity 6 Client — Presentation & Spatial Layer (`unity-client/`):** Unity `6000.3.25f1` with Universal Render Pipeline (`URP 17.3.0`, Forward+ renderer), Input System `1.20.0`, first-person navigation and UI, additive multi-scene management (`SecretBackroomsTransitionController.cs`), procedural Bobblehead character pipeline (`BobbleheadGeometry.cs` / `BobbleheadPrefabBaker.cs`), and HTTP REST client (`ApiClient.cs`). Unity handles rendering, spatial interaction, and client-side transitions while respecting authoritative backend schedules and states.
- **Authoritative World Core Backend (`src/`):** Hexagonal TypeScript / Node.js server (`src/server/index.ts`, native `node:http`) separating pure domain rules (`src/domain/`: schedules, civil time, 7-NPC autonomous locomotion, social awareness, time-of-day, barriers, citizen reports) from ports (`src/ports/`) and swappable adapters (`src/adapters/`).
- **Offline Default:** Runs locally with `InMemoryWorldCoreAdapter` and `MockMetaModelAdapter` when no external API credentials are set.

---

## 5. Current Capabilities vs. Current Limitations (`CONFIRMED`)

### Implemented Today
- Smooth first-person exploration (`WASD`, `Shift`, `Space`, mouse look, `[F]` flashlight, `[E]` interact, `[M]` minimap, compass, `[F1]` controls, `[Esc]` pause menu).
- 7 distinct canonical Bobblehead NPCs (Border Concierge, Citizen Reporting Representative, 2 Storefront Attendants, and 3 disclaimed Synthetic Community Witnesses) with deterministic movement and dialogue.
- Working multi-world transitions: Street ↔ Underground Storm Drains, and Street → **Remanencia — Nivel 0** (Secret Room veil & legacy Azucenas manhole transition; the interior NE door is entry-only).
- **First Underground-to-Secret-Room environmental clue chain:** Three physical weathered-steel maintenance markings inside the underground storm drains (*Sector C-0* `58`, *La Cisterna* `19`, *Sifón de Abasolo* `26`) log into the Discovery Journal, unlock the learned Building A South sequence (`581926`) upon discovering all three, and open the Building A South Secret Room door offline.
- **Offline single-player progression foundation (`unity-client/Assets/Scripts/Progression/`):** Versioned local JSON persistence (schema v1) under `Application.persistentDataPath` with atomic writes, `.bak` recovery, and write-protection for corrupted/unsupported saves — preserving Permanent, Evolving, and Temporal narrative state (Building A South keypad codes/unlocks, underground milestones, and hotel narrative clues, while maintaining backward compatibility with historical pre-07.35 save records) across additive scene unloads (`BackroomsLevel1Scene.unity`) and application restarts without requiring Node.js.
- **Local Discovery Journal & deduplicated discovery feedback (`[J]` / HUD / Pause Menu):** Read-only bilingual (ES/EN) journal derived directly from `PlayerProgressionService.Shared` with four categories (*Evidence / Evidencias*, *Knowledge / Conocimientos*, *Artifacts / Objetos*, and *Places & Milestones / Lugares e Hitos*), logical checkpoint readout, live authoritative keypad-code resolution when learned, write-protection disclosure, and one-time non-overlapping discovery toasts. Works 100% offline with the additive scene unloaded.
- **Remanencia Upper Stratum & Twin Elevator Core (`BackroomsLevel1Scene.unity`, increments `07.15`–`07.32`):** Connected upper-level hotel progression (Northwest Service Staircase → North Upper Gallery → Courtyard Lightwell Overlook / Discontinuous East Fragment → East-Side Approach Corridor → Transition Vestibule → Upper Elevator Waiting Area) paired with a differentiated Twin Elevator Core: **Bay 1 (South)** houses the isolated passenger shaft, stationary/operational elevator cabin and two-speed telescopic doors; **Bay 2 (North)** is a permanently open, abandoned, unfinished vertical shaft (`Y = -50.00` to `-43.55 m`, no cabin, no closable doors).
- **Remanencia Western Hotel Expansion (`BackroomsLevel1Scene.unity`):** Ground-floor **West Service Annex** (`Hotel_WestServiceAnnex`, extending westward from `NorthWing_HousekeepingCore` through the preserved West Expansion Anchor into a 2.20 m spine corridor with Maintenance Workshop, Supply Storage, Electrical/Mechanical Support, and Unfinished Construction Bay; `~167.4 m²` interior) paired with the **West Upper Guest Wing** (`Hotel_WestUpperGuestWing`, 2.00 m corridor, bare unfinished guest-room shells `201–204` + Support Room, and 2.00 m Transverse Connector; `~160.4 m²`), closing a bidirectional upper-floor circulation loop back to `UpperElevatorApproach_EastCorridor` and `Hotel_NorthUpperGallery` while maintaining `>= 0.480 m` Lightwell SkylightCap clearance, unified bilingual wayfinding signage, `201–204` room plaques, and the exact `18`-light budget (see [REMANENCIA_HOTEL_ROOM_AND_SIGNAGE_INVENTORY.md](docs/remanencia/nivel-0/design/REMANENCIA_HOTEL_ROOM_AND_SIGNAGE_INVENTORY.md)).
- **Remanencia Primary Evidence, Camila AI Workstation & Hotel HUD Isolation (`07.40`–`07.42C`):** Primary evidence discovery (`clue:remanencia-hotel-newspaper-qr-05`, `clue:remanencia-hotel-riemann-remains-06`), silent *El Umbral Fronterizo* newspaper attention detection, delayed diegetic activation of the 17.8-inch laptop (`0.384m × 0.240m`, dark aurora idle wallpaper), and interactive bilingual conversation with **Camila AI / Camila IA** (`POST /api/remanencia/laptop/conversation`) featuring an empty player-initiated start, left `Historial` / `History` sidebar, deterministic `F1 && F3 && F_DATE (2024-11-10)` external-article verifier (storing only verified fact IDs while keeping transcripts transient), one-time progression-gated `reported_missing_leg_rumor` narrative memory fragment, bounded out-of-character enforcement, and automatic suppression of surface street HUD / `3D Drone [V]` / `Satellite [G]` modes while inside the Hotel world.
- **Reconstructed East Manzana (`BorderCorridorScene.unity`):** Idempotent perimeter and building builders (`EastManzanaPerimeterBuilder.cs`, `EastManzanaBuildingsBuilder.cs`) unifying the Av. Benito Juárez × Calle Azucenas corner with a zero-hole asphalt apron, flush `Y = 0.200 m` manifold sidewalk, accessible curb ramp with yellow ADA/NOM tactile pavers, restored Calle Gardenias NE curb, open Pico Este island (`P8`), and material-combined static meshes (`16` renderers, `6` parcel colliders) for parcels `P1-Este` and `P4`–`P7` while preserving all 5 West storefronts and NPCs.
- **La Esquina de Chihuas · Resto-Bar & Overnight Scheduling (`BorderCorridorScene.unity` + `src/`):** Full real-scale architectural reconstruction across Salón 1, Salón 2, connecting *BAÑOS* corridor, open kitchen, bars, booths, galleries, and exterior West Manzana expansion (`LaEsquinaDeChihuasShellBuilder.cs`, `WestManzanaBuildingsBuilder.cs`). Backed by opt-in `crossesMidnight` support in `business-schedule.ts` / `operational-status.ts` registering `restaurant:la-esquina-de-chihuas` (`13:00–02:00` daily, `America/Ciudad_Juarez`), scheduled right/North entrance glass door with fixed-closed left/South leaf, backlit espresso cutout wall sign, Google Maps QR plaque, automatic interior/exterior dimming on close, and **Esteban Hernández** (`esteban-chihuas-doorman`), the scheduled entrance doorman seated on a chrome backless barstool (`13:00–01:55` on duty, `2.4 m` radius, strict business-only dialogue boundaries, carrying his stool inside Salón 1 for `01:55–13:00` off-duty).
- **SW Azucenas Block, Manhole UX & East Parking Gates (`BorderCorridorScene.unity` + `src/`):** Added the SW Azucenas north building with 3 trees and zero-flicker ADA E–W Av. Juárez pedestrian crossings (`SouthWestAzucenasBuildingBuilder.cs`, `AvJuarezCornersAndRampsStandardizer.cs`); refined surface manhole `[E]` prompts to require camera visibility (`1.0 m` base / `1.45 m` look-down) with pure unlit pitch-black pit voids (`Sewer_ManholePitVoid.mat`) and lowered *El Señor de Los Suelos* descent depth (`-2.28 m`) to prevent head clipping; aligned both beige perimeter fences of the East Bridge Offices parking lot and added inward-swinging ornamental double gates with matte *No Estacionarse* signs bound to World Core schedule `government:bridge-east-offices-parking` (Mon–Fri `08:00–17:00`, closed weekends).

### Current Limitations (Not Yet Implemented)
- **No complete commercial adventure loop yet:** No title screen, quest/mission framework, general inventory UI, or slice completion state (local progression save/load, Pause Menu Save / New Game controls, and the read-only local Discovery Journal `[J]` are now implemented, while full vertical-slice onboarding and ending flows remain planned).
- **No hotel physical exit permission yet:** *Hotel de las Palomas* now implements the 3-primary-evidence gate, full auxiliary desk telephone AI conversation (`POST /api/remanencia/hotel/conversation`), and one-shot surveillance monitor retention (`07.54`), while physical exit permission (`EXIT_READY`), `GRANT_ORIGIN` / `GRANT_OTHER_REMANENCIA`, and *Threshold of Trust* exit transitions remain planned and unimplemented (`07.35` / `07.35A` retired the former Level-Ω vault and Lasser portal mechanics).
- **No authored audio assets yet:** All current SFX/ambience are procedurally synthesized in C# (`AudioClip.Create`).
- **Developer-only runtime coupling:** Running the full world currently requires launching the local Node.js backend alongside the Unity executable (see Developer Quickstart below).
- **Pre-commercial IP clearance in progress:** `IP-01` (all 12 horror-franchise Backrooms artifacts) and `IP-02` (former underground storm-drain paper boat prop, replaced with an original decorative folded collector maintenance notice) are both `REPLACED — creator visual review complete; not formal legal clearance`. Remaining `HIGH` items (`IP-03` through `IP-07`: liminal-layer naming, real-world storefront/consumer trademarks, sample arch video `media/arch-ads/camila_loop.mp4`, and external stream links) remain tracked in [docs/IP_AND_ASSET_PROVENANCE.md](docs/IP_AND_ASSET_PROVENANCE.md).

See [docs/FEATURE_STATUS_MATRIX.md](docs/FEATURE_STATUS_MATRIX.md) for the complete system-by-system breakdown.

---

## 6. Developer Requirements & Development Quickstart

> **Developer Setup vs. Future Player Experience:** The instructions below are for **developers and technical reviewers** running directly from source on Windows. A future commercial Windows release (`PLANNED`) will ship as a self-contained PC installation requiring zero Node.js, npm, or PowerShell setup.

### Prerequisites (Developer Environment)
- **OS:** Windows 10 / 11 (64-bit)
- **Node.js:** v20.18.0+ (required to run the local TypeScript World Core server and tests)
- **PowerShell:** Windows PowerShell 5.1 or PowerShell 7+
- **Unity Editor:** Unity 6 (`6000.3.25f1`) — required to open `unity-client/` or rebuild `MyVirtualCommunity.exe`

### Run From Source (Offline Local Mode)
```powershell
# 1. Install Node.js dependencies
npm install

# 2. Optional: copy environment template (not required for offline mode)
Copy-Item .env.example .env

# 3. Verify or build the Windows Standalone client (requires Unity 6000.3.25f1)
.\scripts\build-standalone.ps1

# 4. Launch the local World Core backend + Unity Standalone client safely
.\scripts\launch-demo.ps1
# (or: npm run demo)
```
When the Unity window closes, `scripts/launch-demo.ps1` cleanly shuts down only the backend process tree it started.

### Optional External Integrations
External services are **strictly optional** and are **not** assumed permanently connected or commercially cleared for shipping without review (see [docs/THIRD_PARTY_NOTICES.md](docs/THIRD_PARTY_NOTICES.md)):
- **Meta Muse Spark 1.3 & SAM 3.1:** Configured only when `MODEL_API_KEY` is provided in a local `.env` file (git-ignored). Without it, the backend runs deterministically offline via `MockMetaModelAdapter`.
- **External Live Data Feeds:** Official CBP Border Wait Times (`bwt.cbp.gov`), Open-Meteo weather, public USD/MXN exchange rates, and Fideicomiso bridge camera links degrade gracefully to `unavailable` or offline fallback when unreachable.
- **External World Core Proxy:** Set `WORLD_CORE_BASE_URL` in `.env` to proxy `WorldCorePort` to a separate HTTP World Core instance.

---

## 7. Build & Testing References

Execute verification commands directly from the repository root to observe live results:

```powershell
# TypeScript static typecheck (tsc --noEmit)
npm run build

# Automated Node.js / TypeScript domain, adapter, application, and HTTP test suites
npm test

# Additional verification & build scripts
npm run verify:recovery
npm run verify:npcs
npm run test:launcher
.\scripts\build-standalone.ps1 -CheckOnly
.\scripts\package-release.ps1
```

- **Latest Verified Runs:**
  - Backend (`PREPARATION 0.3`, November 24, 2026): `npm run build` exited with `0` errors and `npm test` passed **615 / 615 tests across 141 suites**. Unity (`07.29`, November 28, 2026): **128 / 128 EditMode tests**, **3 / 3 PlayMode `CharacterController` elevator/open-shaft integration tests**, **11 / 11 `SecretWedgeRoomVerificationSuite` checks**.
  - Remanencia `07.40`–`07.42C` (December 6, 2026): `npm run build` exited with `0` errors, **36 / 36 Remanencia backend tests** passed (`0` failed), **10 / 10 live `muse-spark-1.3` ES/EN turns** passed in-character on first call, **60 / 60 targeted Unity EditMode tests** passed (`0` failed), and `unity-client/Builds/Windows/MyVirtualCommunity.exe` (`6000.3.25f1`) built and smoke-launched cleanly. These are point-in-time verification records; always re-run after code changes.

See [docs/fellowship/unity-2027/BUILD_DELIVERY.md](docs/fellowship/unity-2027/BUILD_DELIVERY.md) for the Windows build and Fellowship evaluation delivery checklist.

---

## 8. Active Documentation Map

### Product, World & Vertical Slice
- [docs/GAME_VISION.md](docs/GAME_VISION.md) — Creative vision, genre, core pillars, and open creator decisions
- [docs/CORE_GAME_LOOP.md](docs/CORE_GAME_LOOP.md) — Implemented mechanics vs. proposed commercial adventure loop
- [docs/WORLD_ATLAS.md](docs/WORLD_ATLAS.md) — Verified world layers, scenes, and cross-world transition matrix
- [docs/FEATURE_STATUS_MATRIX.md](docs/FEATURE_STATUS_MATRIX.md) — Truthful system-by-system status & limitations
- [docs/VERTICAL_SLICE.md](docs/VERTICAL_SLICE.md) — Provisional *Slice 01 — Thresholds of Juárez* specification

### Unity Fellowship 2027 Package
- [docs/fellowship/unity-2027/APPLICATION_BRIEF.md](docs/fellowship/unity-2027/APPLICATION_BRIEF.md) — Master application reference
- [docs/fellowship/unity-2027/PITCH.md](docs/fellowship/unity-2027/PITCH.md) — Commercial game pitch
- [docs/fellowship/unity-2027/ROADMAP.md](docs/fellowship/unity-2027/ROADMAP.md) — Production roadmap with an internal target commercial release of February 2028 (ahead of Unity Fellowship Terms Section 2.1(c), requiring release before March 1, 2028)
- [docs/fellowship/unity-2027/FUNDING_PLAN.md](docs/fellowship/unity-2027/FUNDING_PLAN.md) — Funding categories (`TBD` figures pending creator input) & Fellowship support objectives
- [docs/fellowship/unity-2027/TRAILER_SCRIPT.md](docs/fellowship/unity-2027/TRAILER_SCRIPT.md) — IP-clean game trailer shot plan
- [docs/fellowship/unity-2027/BUILD_DELIVERY.md](docs/fellowship/unity-2027/BUILD_DELIVERY.md) — Reproducible Windows evaluation build checklist

### Provenance, Licensing & Historical Archive
- [LICENSE](LICENSE) — MIT License covering original author-created code and original assets
- [docs/IP_AND_ASSET_PROVENANCE.md](docs/IP_AND_ASSET_PROVENANCE.md) — Commercial asset provenance & clearance register
- [docs/THIRD_PARTY_NOTICES.md](docs/THIRD_PARTY_NOTICES.md) — Unity, npm, vendored library, map, and API licensing inventory
- [docs/archive/ai-hackathon-2026/INDEX.md](docs/archive/ai-hackathon-2026/INDEX.md) — Preserved 2026 AI Hackathon documentation, increment reports, and evaluator evidence

### Historical Milestones (`07.52B.2`–`07.53B.2`, Superseded in Production by `07.53C.8`–`07.53D`)
- **07.52B.2–07.52C.4 (Historical):** Early prototypes for female narrative remains carrying, spatial cornering, and physical abandonment transactions (retired in `07.53C.8` in favor of reliable ambient fauna).
- **07.53B.1–07.53B.2 (Composition Preserved / Defense Retired):** Established the independent `BackroomsLevel1_Root/Remanencia_MaleTerritorialStash` composition (`Stash_RiemannBadge`, relocated original `ElRiman_AbandonedLeftShoe`, non-interactive `Stash_JMASBadge`, and 5 debris pieces); localized stash-defense AI was subsequently retired in `07.53C.8`.

### Milestone 07.53C.8 & 07.53D — Ambient Fauna Baseline, Static Den Evidence & Early Hotel Cue
- **Ambient fauna (`07.53C.8`):** Both Remanencia Nivel 0 creatures operate exclusively via `RemanenciaAmbientFaunaBehavior` (`Roaming -> DetectingPlayer -> Evading -> Recovering -> Roaming`), without carrying evidence, scavenging, or territorial defense.
- **Static den evidence & Camila-gated badge (`07.53D`):** Relocated `Hotel_Evidence_RiemannRemains` (`clue:remanencia-hotel-riemann-remains-06`) statically into `Remanencia_MaleTerritorialStash` at `(-26.42, -50.00, 14.68)` alongside `Stash_RiemannBadge` (`clue:remanencia-hotel-riemann-badge-07`, strictly gated on Camila's missing-leg disclosure `remanencia_laptop_memory_leg_disclosed` and displaying the 1994–1998 UACJ investigator ID card for **Jorge Bernardo Riemann**).
- **Early one-time response cue:** The first durably persisted post-Camila badge read (`remanencia_riemann_badge_read_after_camila`) triggers one procedural ring on `Hotel_AuxDeskPhone` and powers `HotelSurveillanceMonitor` (`RemanenciaTemporalOpticalReveal`) to a blank phosphor-lit display (restored on reload without replaying the ring). `PlayerProgressionService.HasCompletedPrimaryHotelEvidence()` enforces all three canonical primary evidence IDs (`-05`, `-06`, `-07`).

### Latest Milestone (07.54) — Full Hotel Phone Call, AI Conversation & Surveillance Monitor Retention
- **Three-evidence gate & runtime authority:** `HotelNarrativeCoordinator` (on the existing `Hotel_AuxDeskPhone`) unlocks `CALL_PENDING` strictly when `PlayerProgressionService.HasCompletedPrimaryHotelEvidence()` is satisfied across all 6 discovery orders, coalescing audio into a single ring when the badge is the 3rd clue.
- **Transactional schema-v1 persistence:** Minimal durable call/retention flags (`remanencia_hotel_call_state`, correlation IDs, `remanencia_hotel_call_outcome`, `remanencia_hotel_monitor_retention_committed`) commit atomically via `TryCommitFlagsTransactionally(...)` with post-`Normalize()` rollback safety and zero raw chat transcript persistence.
- **Backend & Unity conversation boundary:** Added `-05`, `-06`, and `-07` to `REMANENCIA_HOTEL_ALLOWED_EVIDENCE_IDS` in `src/domain/remanencia-hotel-entity.ts`, scoped the `07.54` Hotel system prompt to `UNDECIDED` / `RETAIN` only, wired `ApiClient.TalkToRemanenciaHotel(...)` (`POST /api/remanencia/hotel/conversation`), and paused `RemanenciaHotelSurvivalTimer` while the call UI or finite monitor hold is active.
- **One-shot monitor retention & zero exit authority:** `UNDECIDED` keeps the telephone line open; `RETAIN` triggers the one-shot ORE-03 optical reveal hold on `HotelSurveillanceMonitor` and commits `HELD_AT_MONITOR` across reloads. `GRANT_ORIGIN` and `GRANT_OTHER_REMANENCIA` are rejected without advancing state, and no physical exit or `Threshold of Trust` unlock is granted in `07.54`.

### Latest Polish — Surveillance Monitor Ghost Signal (106-B) Tuning & Frame-Pacing Hardening
- **Ghost-pulse ORE-03 reveal:** HotelSurveillanceMonitor (CctvFrame_Feed) now runs a 4.0 s pair-locked cycle (0.4 s fade-in, 1.4 s stable at m = 0.190, 0.4 s fade-out, 1.8 s neutral gray). The signal is only emitted inside the Housekeeping Surveillance Room within 2.0 m of the monitor, at 60 FPS, focused and outside the pause menu.
- **60 FPS guard:** Entering the room from a 30 FPS profile applies a temporary 60 FPS boost (restored on exit, PlayerPrefs untouched, no-op when already at 60 FPS); the pause-menu 30 FPS button is disabled while inside the room.
- **No glitch without motion:** Frame-pacing suppression now requires 2 consecutive slow frames, no longer fires the interference glitch, and recovers with a pair-locked fade-in. Only player/camera motion triggers the white-noise glitch.
- **Hitch fix:** ExchangeRateLedSignController no longer redraws/uploads its LED texture while the camera is underground (removed a 4.000 s GPU upload hitch); OnGUI strings/styles in FirstPersonPlayer and RemanenciaHotelSurvivalTimer are cached to cut GC allocations.
- **Tooling:** Added MyVirtualCommunity/Build Windows Development (Optical A/B Test) (output Builds/Windows_OpticalAB/) and RemanenciaOpticalAbSelectorTests.

### Latest Addition — El Güero Mustang NPC, West Block Option A & México Mágico Interior
- **El Güero Mustang (`el-guero-mustang`):** Added World Core domain model, conversation scaffold, unit tests (`src/domain/el-guero-mustang-character.ts`, `src/application/talk-to-el-guero-mustang.ts`, `tests/domain/el-guero-mustang-character.test.ts`), HTTP/port wiring, and Unity peripheral controller (`ElGueroMustangPeripheralController.cs`) featuring a street-only 10:00 AM route, sculpted messy blonde hair (`CreateMessyShaggyCrownMesh`), classic 3-spoke mahogany steering wheel with gripped hands and analytical arm IK, and interaction temporarily disabled (`[E]` off) until audio/dialogue rollout.
- **West SW Block Rebalancing (Option A):** Rebalanced the 6-shop 1-story frontage (`Z = -26.80 .. -13.45 m`) in `WestAzucenasCornerBuilder.cs` without shifting Calle Azucenas, El Riman, or the Secret Keypad Door (`La Esquina de Chihuas` widened to `1.85 m` / `1.50 m` double door with isolated `NWAnnex_Chihuas_SolidBacking` for Phase 2; `México Mágico` widened to `2.80 m` square portal with 3 left display bays + `0.96 m` right entrance; `ElRimanPeripheralController.cs` dead-sign coordinates synced to `Z = -20.62 m`).
- **México Mágico Walkable Interior (`MexicoMagicoInteriorBuilder.cs`):** Built a complete 4-zone, `13.60 m`-deep walkable interior (`X = -25.60 .. -12.00 m`) with procedural textures (`triplay` ceiling, turquoise & rosa mexicano brick, ceramic tile floor, black wainscot, pastel chalkboard mural, diamond menu & `VISA` decals, unstretched `1560×300` front neon banner), inward-swinging entrance door (`+88°`), zero-Z-fight threshold separation, authentic vitrine/mirror-stainless POS counter/espresso back-bar with an unobstructed `1.82 × 1.11 m` barista pocket (`MexicoMagico_BaristaStation`), wood bar with 6 stools and skull/plant shelves, 3+2 tiled steps, rear partition wall with wood shelves, and a translucent frosted-glass back kitchen/storage door.

### Latest Addition — México Mágico Operations, Cecy Barista NPC, Closed Dimming & Stealth Keypad
- **Authoritative Schedule & Closed-State Dimming (`cafe:mexico-magico`):** Added `cafe:mexico-magico` (`Sun–Thu 08:00–22:00`, `Fri–Sat 08:00–24:00`, `America/Ciudad_Juarez`) with midnight close support in `src/domain/business-schedule.ts`, plus `StorefrontDoorScheduleController.cs` driving the inward-swinging glass door (with player-exit non-trap safety) and smoothly dimming interior lighting when closed (`12%` point lights, `6%` emissive fixtures/POS screen, cool shadow surface tint on `511` opaque interior surfaces via `MaterialPropertyBlock`, keeping the red alarm sensor LED lit).
- **Banner QR & Upgraded Interior Props (`QrCodeEncoder.cs`, `MexicoMagicoInteriorBuilder.cs`):** Embedded a verified scannable ISO/IEC 18004 Level M Google Maps QR code (`https://maps.app.goo.gl/BfEXMtANRxJnqU63A`) in the México Mágico front banner and upgraded the interior with fixed Tolix barstools, sculpted/hand-painted ceramic calaveritas (7 glazes), black napkin dispensers, glass sugar pourers with mini salt/pepper shakers, and spiral `MENÚ` notebooks.
- **AI NPC Barista Cecy (`cecy-mexico-magico-attendant`):** Registered Cecy in `BUSINESS_ATTENDANT_ROSTER` and World Core `/interact` + `/interaction-context` endpoints (`src/domain/business-attendant.ts`, `src/adapters/in-memory-world-core-adapter.ts`). Added `MexicoMagicoBaristaController.cs` featuring a full knee-length apron with smooth Catmull-Rom ribbon shoulder straps, wooden barista step (`+18 cm`), jitter-free head/body tracking, one-time-per-visit welcome comic bubble (`"Buen día, bienvenido, ¡pase!"`), 3 simulated menu payment buttons, fixed dialogue dock sizing, and strict interior-only `2.35 m` interaction radius.
- **Stealth Variant B Exterior Keypad (`SecretKeypadDoorController.cs`, `FirstPersonPlayer.cs`):** Removed the screen-space `[E]` prompt on the exterior mysterious door lock adjacent to México Mágico; interaction now requires `<= 1.45 m` planar distance aiming directly at the keypad (`<= 0.26 m`), surfacing only a subtle pulsing crimson ring around the reticle dot with zero text.

### Latest Addition — Ambient Audio (Chihuas & México Mágico), 175 Azucenas Exit & Polish
- **La Esquina de Chihuas Ambient Audio (`ChihuasAmbientAudioController.cs`):** Added spatialized Rock Latino instrumental loops and bar room tone (`unity-client/Assets/Audio/Chihuas/*.wav`) driven by two 3D ceiling speakers with low-pass filtering for corridor/exterior bleed and automatic schedule fade-out (`02:00–13:00`). Levels calibrated at `0.17` interior / `0.115` corridor / `0.055` exterior bleed / `0.042` room tone.
- **Functional 175 Azucenas Emergency Exit (`ChihuasEmergencyExitDoorController.cs`):** Replaced the static service door with an interior-only `[E]` outward-swinging matte door (`CH_AzucenasDoorMatte.mat`, `CH_PanicBarMatte.mat`), aligned illuminated `EXIT` placard, procedural panic-bar/latch SFX, and `3.5 s` auto-close with anti-pinch threshold detection.
- **Esteban Hernández Polish & Asset Cleanup (`business-attendant.ts`, `EstebanChihuasDoormanController.cs`):** Added dedicated `inventory`/`pricing`/`appointment` responses, automatic dialogue close at `01:55`, and removed obsolete `LaEsquinaDeChihuasInteriorBuilder.cs`, door logo assets, and orphan Chihuas materials/textures.
- **México Mágico Calm Café Ambient Audio (`MexicoMagicoAmbientAudioController.cs`):** Added original copyright-free acoustic/bossa café instrumental loops and subtle espresso-bar room tone (`unity-client/Assets/Audio/MexicoMagico/*.wav`), tuned for quiet conversation (`0.11` interior / `0.032` exterior bleed / `0.024` room tone) with low-pass exterior bleed and schedule-synced fade-out.
- **Azucenas Doorway Flicker Fix (`WestManzanaBuildingsBuilder.cs`):** Lowered `WM_Azucenas_MedicoWall_DoorThreshold` and `WM_Azucenas_BlueWall_DoorThreshold` tops from `Y = 0.20f` to `Y = 0.194f` to eliminate coplanar Z-fighting against the Azucenas sidewalk.

### Latest Addition — Calle Azucenas Realignment, Southern Manzanas, Juárez Twin Arches & East Facade Remodel
- **Straight 1-Lane Calle Azucenas (5.20 m, Z = -31.51 .. -36.71 m):** Realigned Azucenas East/West into one continuous single-lane street without centerline (`WestTriangleAndAbasoloBuilder.cs`, `WestAzucenasCornerBuilder.cs`, `WestManzanaPerimeterBuilder.cs`, `AvJuarezCornersAndRampsStandardizer.cs`); Manzana Este extended 2.40 m south (`Z = -29.20 m`) to match Manzana Oeste.
- **Southern Manzanas & Calle Tlaxcala (`SouthAzucenasManzanasBuilder.cs`):** Empty curbed SW / SE-1 / SE-2 blocks with lot pads, bollards and Calle Tlaxcala (Z = -97.30 .. -104.90 m); Av. Juárez, Mariscal, Doblado, Francisco Villa & Busway extended to Z = -112 m.
- **Peripheral NPC Routes:** El Riman, El Yuri, El Güero Mustang & El Señor de Los Suelos now spawn/despawn south of Calle Tlaxcala (Z = -108 m) with updated Azucenas ramp waypoints (backend + Unity); El Riman transit time doubled to 130 s.
- **Av. Juárez Twin Arches (`AvJuarezArchBuilder.cs`):** South ornamental arch (Z = -24.10 m) with matte brick-red concrete bases, tapered obelisk towers with aged-bronze lattice and CIUDAD JUÁREZ / BIENVENIDOS / WELCOME plaques; North billboard portal (Z = -22.90 m) on black steel cylinders with the digital LED display.
- **Manzana Este Facade Fixes (`EastSidewalkBlockBuilder.cs`, `EastManzanaBuildingsBuilder.cs`):** Wedge/curved awning end caps rebuilt as exact meshes (no protruding boxes); *Apple Dental Care* south facade (curved awning, raised shutters, 4-pane window, rooftop red cage) and 9.40 m white P4 South building flush at Z = -29.20 m with sloped eave, vents and cantilevered evaporative coolers.

### Latest Fixes — West Manzana South Facade & Esteban Doorman Stability
- **Óptica MGR. South Facade (`WestAzucenasCornerBuilder.cs`, `WestManzanaBuildingsBuilder.cs`):** Added a matching Óptica MGR. sign (same colors/size as the Av. Juárez sign, z-fight free), two beige sloped awnings, concrete block piers and display window on Calle Azucenas; reduced the MÉDICO east window to the real small barred vent. La Esquina de Chihuas left untouched.
- **Esteban Hernández Fixes (`NpcWaypointMovementController.cs`, `EstebanChihuasDoormanController.cs`):** Self-managed NPCs (Esteban, Cecy) are excluded from waypoint-movement discovery so they are no longer dragged back or double-animated; stool carry pose tightened (hands grip the stool) and radar ctivityState now syncs to off_duty / vailable.


### Latest Addition — Manzana SE-1 North Buildings, Manuel Doblado & Francisco Villarreal Monument
- **Reconfigured SE-1 Sidewalk & Parking Bay (`SouthAzucenasManzanasBuilder.cs`):** Widened corner pedestrian bulb-out at Av. Benito Juárez × Calle Azucenas stepping south into a flush recessed asphalt parking bay with 8 diagonal stall stripes (`cajones de estacionamiento`), narrow perimeter sidewalk turning onto Manuel Doblado, and `Manzana_SE1_UrbanLot` trimmed south of the new buildings (`Z < -63.40 m`).
- **Manzana SE-1 North Buildings (`SouthEastAzucenasBuildingsBuilder.cs`):** Added *Juarez Race & Sports* (white stucco, chamfered NW corner, sweeping concave curved parapets, procedural jaguar sign, ribbed roll-up shutters, rooftop HVAC) and *123 Azucenas* (taller yellow-ochre stucco with recessed north wall panel, Manuel Doblado pilasters, utility conduit, open rooftop steel truss grid & triangular mast).
- **Straightened Calle Manuel Doblado (`WestTriangleAndAbasoloBuilder.cs`):** Aligned `dobladSpine` to a true North–South axis (`X = 49.70 m`, `6.80 m` wide, unmarked side street) parallel to the yellow-ochre building for a uniform `1.60 m` east sidewalk; synced Calle Tlaxcala crosswalk & south aprons.
- **Monumento a Francisco Villarreal Torres (`FranciscoVillarrealMonumentBuilder.cs`):** Added a life-size (`1:1`) monument flush with the West wall of *Juarez Race & Sports* (`X = 12.00 m`, facing due West), featuring a taupe-olive concrete backdrop wall & bench, high-res `1024 × 2048` black granite biographical stele with donor panel, and a continuous lofted/spline-swept satin cast-bronze statue angled slightly South-West (`yaw = -102°`, head `-118°` chin-up) with raised right arm, extended pointing index finger, and open rectangular eyeglass frames.
- **Symmetric Azucenas ADA Ramps & Crosswalk (`AvJuarezCornersAndRampsStandardizer.cs`, `EastManzanaPerimeterBuilder.cs`, `WestTriangleAndAbasoloBuilder.cs`):** Narrowed and aligned both NE and SE ADA blue ramps (`X = 9.65 .. 10.95 m`, wings `9.45 .. 11.15 m`, SE depth `0.85 m`) with the shortened white zebra crosswalk (`center X = 10.30 m`, bar length `1.40 m`), removed the 2 northernmost SE bollards, and sealed the SE ramp-to-bulb-out sidewalk seam.
- **Matte Grazing-Rim & Wall Shading Fixes (`SouthAzucenasManzanasBuilder.cs`, `FranciscoVillarrealMonumentBuilder.cs`, `SouthEastAzucenasBuildingsBuilder.cs`):** Disabled specular highlights and environment reflections (`_Metallic = 0`, `_Smoothness = 0.04..0.08`, `_SPECULARHIGHLIGHTS_OFF`, `_ENVIRONMENTREFLECTIONS_OFF`) across `West_Azucenas_Bollard*.mat` and all `SE1_*` / monument materials to eliminate white grazing outlines; subdivided `CreateFlatPrism` walls into a `6 × 3` grid with analytical outward normals, tangents, and `ShadowCastingMode.TwoSided` to eliminate diagonal dusk shading artifacts on *Juarez Race & Sports* and the monument.

### Scene Maintenance — Phase 1: Externalized Procedural Meshes
- **Central Mesh Library (`ProceduralMeshLibrary.cs`, `ProceduralMeshAssetStore.cs`):** Added a runtime Force-Text `ScriptableObject` container and menu command (`MyVirtualCommunity/Scene Maintenance/Externalize Embedded Scene Meshes`) that moved all **461** embedded scene meshes (reusing `162` shared references across `623` components) into **16** `.asset` containers under `Assets/GeneratedMeshes/` (`8.49 MB` total), reducing `BorderCorridorScene.unity` from **50.80 MB → 42.44 MB** (`-8.36 MB`, zero embedded `!u!43` meshes, identical `16,795` GameObjects).
- **Guard Tests (`SceneEmbeddedMeshAuditTests.cs`):** Added EditMode tests asserting zero embedded `!u!43` meshes in `BorderCorridorScene.unity` (and `NWCorner_AnnexBuilding.prefab` once created in Phase 2) plus unique keys and non-null sub-assets in every `Assets/GeneratedMeshes/*.asset` container.
