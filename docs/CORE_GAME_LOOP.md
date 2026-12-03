# Core Game Loop & Player Experience

**Project:** My Virtual Community — *A Living World Beyond Reality.*
**Status:** Explicitly separates **Section A (`CONFIRMED` implemented mechanics)** from **Section B (`PLANNED` proposed commercial adventure loop)**.

Related active documents: [Game Vision](GAME_VISION.md) · [World Atlas](WORLD_ATLAS.md) · [Vertical Slice](VERTICAL_SLICE.md) · [Feature Status Matrix](FEATURE_STATUS_MATRIX.md)

---

## 1. Current Player-Facing Verdict (`CONFIRMED`)

**Does a complete commercial adventure gameplay loop exist today? No.**

What currently exists in the repository is a **playable, multi-layered 3D spatial exploration sandbox** with authentic border architecture, 7 canonical schedule-driven NPCs (plus peripheral NPC *El Riman*), working cross-world transitions (Main Reality ↔ Underground Storm-Drain Network ↔ **Remanencia — Nivel 0: Hotel de las Palomas**, currently hosted in `BackroomsLevel1Scene.unity`), and the **Underground-to-Building A South keypad puzzle (`581926`)**. *(The legacy Nivel 0 Level-Ω safe/portal puzzle was retired in `07.35` / `07.35A`.)*

Implemented progression vs. remaining missing adventure-loop infrastructure (`CONFIRMED`):
- Local progression persistence (schema v1 JSON via `PlayerProgressionService.cs`) and a read-only bilingual Discovery Journal (`[J]`, `DiscoveryJournalOverlay.cs`) **are implemented** offline across scene unloads and restarts; historical pre-`07.35` IDs remain readable in existing v1 saves but retired vault/portal runtime states are no longer active gameplay.
- **Not yet implemented:** No title screen, active quest/objective tracker, general item inventory UI, Hotel AI / permission-to-exit conversation, or slice completion / ending screen.

---

## 2. Section A — Existing Implemented Mechanics (`CONFIRMED`)

The following interactions and exploration systems are verified in the current codebase (`unity-client/Assets/Scripts/` and `src/`):

### 2.1 First-Person Navigation & Spatial Controls
- Keyboard + mouse locomotion (`W/A/S/D` walk, `Shift` sprint, `Space` jump, mouse look) at a `1.60 m` standing eye level (`FirstPersonPlayer.cs`).
- Handheld URP Forward+ flashlight (`[F]`, `PlayerFlashlightController.cs`), essential for navigating the pitch-dark underground storm-drain network and night-time street scenes.
- Proximity and raycast interaction (`[E]` or mouse click) with NPCs, manholes, doors, outflow gate, and inspectable clues/intercom.
- Orientation HUD: 2D corridor minimap (`[M]`), directional compass ribbon, Controls Guide (`[F1]`), Pause Menu (`[Esc]`), and Settings Drawer. Surface NPC markers automatically hide when the player is underground.
- Developer/inspection aerial cameras: Free-Flight 3D Drone (`[V]`) and top-down/oblique Satellite View (`[G]`), including instant ground teleport (`[T]`). *(Note: these are currently accessible during normal play and will need to be restricted to debug/photo mode in commercial builds.)*

### 2.2 Surface Exploration & Grounded NPC Social Interaction
- Walkable Avenida Benito Juárez commercial corridor, Calle Azucenas, Calle Gardenias, Calle Ignacio Mariscal, Plaza Peatonal, Paso del Norte International Bridge, U.S. Inspection Plaza, and traversable *Óptica Fashion* interior.
- 7 distinct Bobblehead NPCs with specialized, non-identical roles (`CONFIRMED`):
  - **Elena Ramos** (`elena-border-concierge`) — Border Pedestrian Concierge interpreting official CBP wait-time data when available.
  - **Lic. Patricia Morales** (`patricia-citizen-rep`) — Municipal citizen issue intake desk (9 categories, optional photo attachment with consent gate and local `.runtime/citizen-reports.json` persistence).
  - **Carlos Méndez** (`carlos-farmacia-attendant`) — Storefront attendant grounded in Farmacias Benavides operating schedule.
  - **Valeria Domínguez** (`valeria-optica-attendant`) — Storefront attendant with indoor/outdoor *Óptica Fashion* locomotion, calibration routine, and shutter-synced lifecycle.
  - **Mateo Navarro**, **Sofía Alarcón**, and **Don Héctor Méndez** — Three explicitly disclaimed synthetic community witnesses patrolling the bridge queue.
- Interactive street infrastructure: 4 schedule-synced storefront roll-up shutters, 3 live-rate USD/MXN exchange-rate LED signs, Av. Juárez Digital Gateway Arch billboard, 4 backend-controlled toll barrier gates, and 2 clickable Fideicomiso bridge cameras (PiP YouTube preview/link).

### 2.3 Underground Exploration & Transitions
- 5 cast-iron municipal manholes (`SewerManholeInteractable.cs`, `[E]`): 4 enter/exit the underground storm-drain network; Manhole #1 at Av. Juárez × Azucenas silently triggers a ceiling no-clip drop into `BackroomsLevel1Scene.unity`.
- Walkable underground collector tunnels, *La Cisterna / El Nudo* octagonal cistern, *Sector C-0* sealed bulkhead, deep `Y = -8.45 m` inverted siphon under Av. Abasolo, and an interactive rusted iron outflow gate (`SewerOutflowGateController.cs`, `[E]`) opening onto the Río Bravo south bank.
- Atmospheric shift controller (`UndergroundSewerAtmosphereController.cs`) with dark fog, suppressed skybox reflections, flickering vault lights, and procedurally synthesized ambient hum/water drips.

### 2.4 Secret Room Access, Underground Clue Chain & Retired Nivel 0 Vault/Portal Legacy (`07.35` / `07.35A`)
- **Underground-to-Secret-Room Clue Chain (`CONFIRMED`):** Three physical weathered-steel maintenance markings inside the storm-drain network (*Sector C-0* `58`, *La Cisterna* `19`, *Sifón de Abasolo* `26`) can be inspected underground (`ArtifactInspectionScope.UndergroundSewer`) and recorded into the local Discovery Journal (`[J]`). Discovering all three permanently records the learned Building A South sequence (`581926`) offline.
- **Building A South Mysterious Door (`SecretKeypadDoorController.cs`):** Interactive 6-digit electronic keypad using the stable clue-chain code `"581926"` (auto-relocks on close; remembered in the keypad modal and Discovery Journal once learned; optional `SetAuthoritativeDailyCode` hook preserved without daily/random rotation).
- **Threshold Veil Transition (`SecretBackroomsTransitionController.cs`):** Stepping past `X < -11.94 m` slams and relocks the street door, checks single-occupant status via `/api/secret-vault/enter` (falling back to solo access offline), and additively loads `BackroomsLevel1Scene.unity` (**Remanencia — Nivel 0**).
- **Inspectable Hotel Narrative Clues & Props (`SecretContainmentArtifactDescriptor.cs`):** Inside *Remanencia — Nivel 0* (*Hotel de las Palomas*), the 4 architectural/narrative hotel clues (Unfinished Project Plan, Room Register, Maintenance Log, and Cobalt-60 Rumor Note), reception service intercom, payphone candidate, and *El Umbral Fronterizo* newspaper pedestal remain present; the former lone workstation/laptop, FM radio, and CCTV frame remain in place as neutralized environmental props.
- **Retired Legacy Vault/Portal Mechanics (`07.35` / `07.35A`):** The former PDN-00 evidence corkboard (`654321`), Level-Ω vault safe, *El Ojo del Umbral* astrolabe, *El Umbral de Lasser* dimensional portal, sealed notebook, signal monitor, Alexa stand, border telemetry clock terminal, and thermal teletype printer were retired as active gameplay mechanics and removed from `BackroomsLevel1Scene.unity`. The narrative direction now centers on **Hotel de las Palomas** as an entity with unknown motivations (future permission-to-exit gameplay remains unimplemented).
- **Entry-Only Surface Return Door (`BackroomsExitDoorTrigger.cs`):** The former NE exit door (`Backrooms_ExitDoor_ToStreet`) is physically blocked (`entry-only` in *07.13*); no free exit behavior back to Av. Benito Juárez is active while inside the Hotel.

---

## 3. Section B — Proposed Future Commercial Adventure Loop (`PLANNED`)

The following loop describes the **proposed** player experience for the Unity Fellowship vertical slice and v1.0 release. None of the progression, journal, save, or narrative systems below are implemented yet.

```text
[ 1. OBSERVE & EXPLORE ]  Surface border corridor (living routines, subtle anomalies)
           │
           ▼
[ 2. GATHER CLUES ]       Environmental markings, NPC rumors, underground inscriptions
           │
           ▼
[ 3. SOLVE & UNLOCK ]     Deduce access codes, open sealed infrastructure & thresholds
           │
           ▼
[ 4. CROSS THRESHOLDS ]   Descend underground, enter concealed rooms, transition to hidden realms
           │
           ▼
[ 5. DISCOVER & SYNTHESIZE ] Recover artifacts, log evidence in persistent journal, unlock new layers
           │
           ▼
[ 6. RETURN TRANSFORMED ] Re-emerge onto the border street with new knowledge, keys, and routes
```

### Proposed Adventure Systems (`PLANNED`)
- **Opening Hook & Soft Guidance:** Minimal diegetic onboarding (e.g., an anomalous sightline, sound cue, or brief journal entry) giving the player immediate curiosity without hand-holding waypoints. `AUTHOR DECISION REQUIRED` on exact narrative hook.
- **Persistent Discovery Journal & Clue Log:** Tracks inspected landmarks, recorded codes, sketched diagrams, and anomalous artifacts across sessions and scene unloads.
- **Persistent Inventory & Key-Item System:** Replaces transient scene booleans so acquired keys, codes, and relics survive scene transitions and save/load cycles.
- **Cross-World Clue Chaining:** Connects surface anomalies → underground *La Cisterna* / *Sector C-0* discoveries → Building A South keypad code (`581926`) → entry into **Remanencia — Nivel 0: Hotel de las Palomas**, where players currently explore the unfinished hotel architecture and existing narrative evidence (legacy vault/portal puzzles were retired in `07.35` / `07.35A`; future hotel permission-to-exit gameplay remains unimplemented — see [Vertical Slice](VERTICAL_SLICE.md)).
- **Save/Load & Session Lifecycle:** Title screen (`Continue`, `New Journey`, `Settings`, `Quit`), local JSON save file storing player position/checkpoint, unlocked doors, journal entries, and puzzle states.
- **Diegetic Audio & Pacing Polish:** Ambient border streetscapes, footsteps by surface material, distinct subterranean acoustics, and responsive puzzle/discovery audio cues.
- **Debug Mode Gating:** Move aerial Drone (`[V]`) and Satellite (`[G]`) inspection tools behind an explicit developer flag or unlockable post-completion photo mode so exploration boundaries remain intact.
