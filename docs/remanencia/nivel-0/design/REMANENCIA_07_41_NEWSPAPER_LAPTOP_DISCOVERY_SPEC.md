# Remanencia — 07.41 Newspaper–Laptop Reciprocal Discovery Loop Specification

**Increment:** `07.41` — Hidden Attention Detection, Diegetic Laptop Activation, and AI / Article Verification Preparation  
**Date:** December 6, 2026  
**Scope:** Remanencia — Nivel 0 (`Hotel de las Palomas`, `unity-client/Assets/Scenes/BackroomsLevel1Scene.unity`)  
**Status:** Steps 1–4 implemented in Unity; Steps 5–7 documented below as design & contract preparation *(AI conversation runtime, backend endpoint, and deterministic verifier remain unimplemented by design in `07.41`)*.

Related documents: [Hotel Entity & Exit Rules](../foundation/REMANENCIA_HOTEL_ENTITY_AND_EXIT_RULES.md) · [Hotel Entity Technical Contract](../foundation/REMANENCIA_HOTEL_ENTITY_TECHNICAL_CONTRACT.md) · [Narrative Foundation](../foundation/REMANENCIA_NIVEL_0_NARRATIVE_FOUNDATION.md)

---

## 1. Implemented Architecture (`07.41`, Steps 1–4)

### 1.1 Unobtrusive Newspaper Attention Detection (`RemanenciaNewspaperAttentionDetector`)

- **Scene target:** `RealityBridge_UmbralFronterizoPedestal` (with `AttentionTarget` pointing to `Newspaper_TiltedBoard/Newspaper_Copy1_FrontPage`).
- **Retired `07.40` E/R scanner removed:** Physical newspaper observation no longer uses `RemanenciaPrimaryClueInteractable`, `Press [E] — Read El Umbral Fronterizo`, `KeyCode.R` scan hold, scan progress UI, or any modal confirmation.
- **Detection conditions:**
  1. Player camera position is within `maxAttentionDistance` (`3.25 m` default, configurable) of `AttentionTarget`.
  2. Camera forward ray lies within `maxViewAngleDegrees` (`22.0°` default, configurable) of the direction toward `AttentionTarget`.
  3. Player stands in front of the lectern face (`Vector3.Dot(frontNormal, dirToCamera) >= minFrontFaceAlignment`, default `0.10f`).
  4. Solid line of sight is unobstructed (`Physics.Raycast` with `QueryTriggerInteraction.Ignore`, ignoring self/pedestal children).
  5. Sustained continuous dwell reaches `requiredDwellSeconds` (`1.35 s` default, configurable). Looking away or breaking line of sight resets `CurrentDwellSeconds` to `0`.
- **State recorded:** Sets local evolving progression flag `ProgressionIds.FlagRemanenciaNewspaperAttended` (`"remanencia_newspaper_attended" = "true"`) via `PlayerProgressionService.RecordRemanenciaNewspaperAttended()`.
- **Strict boundary:**
  - Idempotent: repeated viewing records once and fires `OnNewspaperAttended` once.
  - **Does NOT** call `RecordEvidenceInspected()`.
  - **Does NOT** unlock `clue:remanencia-hotel-newspaper-qr-05`, fire Discovery Journal toast notifications, or imply that the player scanned the physical QR code.

### 1.2 Delayed Diegetic Laptop Activation (`RemanenciaLaptopActivationController`)

- **Scene target:** Existing `RealityBridge_LaptopWorkstation`, driving its existing display mesh `RealityBridge_Laptop/Laptop_LidPivot/Laptop_DisplayScreen`. No duplicate laptop or workstation exists.
- **Trigger & timing:**
  1. Remains `Dormant` (dark matte runtime material instance, no active wake emission) until `remanencia_newspaper_attended` becomes `"true"`.
  2. Enters `PendingDelay` upon detecting `remanencia_newspaper_attended`.
  3. By default (`waitUntilPlayerLooksAwayFromNewspaper = true`), avoids reacting while the player is still actively looking at the newspaper; once they look away, waits `activationDelaySeconds` (`4.0 s` default, configurable).
  4. Transitions once to `Activating` → `Active`, records `ProgressionIds.FlagRemanenciaLaptopActivated` (`"remanencia_laptop_activated" = "true"`), illuminates the existing laptop screen via a private runtime instance of `Backrooms_LaptopScreen.mat` (preserving the asset and `T_Backrooms_Laptop_Screen.png`), and plays a brief spatial startup chime.
- **Audio inventory & choice:**
  - Inspected `unity-client/Assets/Audio/`: the only existing `.wav` assets (`Assets/Audio/Remanencia/Elevator/*.wav`) are passenger-elevator chimes, sliding doors, and motor loops, unsuitable for a workstation boot cue.
  - Rather than adding external audio assets, `RemanenciaLaptopActivationController` reuses the repository's existing procedural PCM `AudioClip.Create(...)` pattern (established in `RemanenciaAuxDeskPhone.cs`) to synthesize a quiet `0.75 s` two-tone wake chime (`523.25 Hz` → `659.25 Hz`).
- **Save/Load & Optical Reveal Isolation:**
  - `SyncFromProgression()` runs on load: if `remanencia_newspaper_attended == "true"` and `remanencia_laptop_activated != "true"`, it initializes directly in `PendingDelay` so saving between attention and activation never leaves the sequence stuck. If `remanencia_laptop_activated == "true"`, it restores `Active` illumination silently without replaying the startup chime.
  - `RemanenciaOpticalRevealSequence` (`enabled = false`) and `RemanenciaTemporalOpticalReveal` (`autoStartOnLoad = false`) remain untouched and disabled, keeping the `07.39` optical prototype and `18`-light budget intact.

### 1.3 Physical Newspaper Content & QR Preservation (`T_Backrooms_UmbralFronterizo_FrontPage.png`)

- Preserves newspaper identity (`EL UMBRAL FRONTERIZO`, `Ciudad Juárez, Chihuahua · Domingo 10 de noviembre de 2024 · Año I · Núm. 1 · $15.00`) and broadsheet presentation (`2048×1536` PNG + warm dual-lobe top-lit emission map `T_Backrooms_UmbralFronterizo_Emission.png`).
- **Anti-spoiler cover replacement:** Cover story replaced with an ordinary unrelated municipal story (`CIUDAD · INFRAESTRUCTURA VIAL — Rehabilitan cruces y alumbrado en el Centro`, Centro avenue dusk halftone photo, `CLIMA FRONTERIZO`, `CRUCES INTERNACIONALES`). Zero references to *Hotel de las Palomas*, *PRONAF*, *Cobalto-60*, *1984*, or *TV Azteca* appear on the physical prop.
- **Exact QR preserved:** The exact original `45×45` Version 7 EC=M QR matrix (`1050` dark modules) sits prominently in the upper-right `EDICIÓN DIGITAL` sidebar (`Contenido en línea / Archivo hemerográfico`) with a spotless 4-module quiet zone for mobile phone scanning.

### 1.4 Future Recording Point for `clue:remanencia-hotel-newspaper-qr-05`

- `ProgressionIds.ClueRemanenciaHotelNewspaperQr05` (`"clue:remanencia-hotel-newspaper-qr-05"`) and `HasCompletedPrimaryHotelEvidence()` remain intact for schema v1 compatibility.
- Because the `07.40` in-game E/R QR scanner is retired, `clue:remanencia-hotel-newspaper-qr-05` must remain **unrecorded** during `07.41` newspaper attention and laptop wake-up. Its future recording point is **strictly inside Unity after the future deterministic external-article verifier confirms** that the player has communicated essential details from the article during laptop AI conversation.
- `Hotel_Evidence_RiemannRemains` (`PrimaryClueKind.RiemannRemains`, `[E]` badge examination → `clue:remanencia-hotel-riemann-remains-06`) remains active and unchanged.

---

## 2. Laptop AI Character Behavior Specification *(Preparation Only — Not Implemented)*

### 2.1 Character Identity & Architectural Separation

- The **Laptop AI** is a distinct character hosted through the lone workstation (`RealityBridge_LaptopWorkstation`), **not** the Hotel de las Palomas entity's exit-authorization persona (`POST /api/remanencia/hotel/conversation`).
- It does not know it exists inside a video game, uses natural in-universe perspective (localized `es` / `en`), and has no knowledge of game mechanics, quests, journals, or scene scripts.

### 2.2 Strict Epistemic Boundaries

The Laptop AI **must never** receive or infer:
- `remanencia_newspaper_attended` or whether/when/how long the player looked at the physical newspaper.
- `remanencia_laptop_activated` internals framed as player telemetry.
- Whether the player has a mobile phone, scanned a QR code, or loaded any webpage.
- The external article's URL, title, body text, or deterministic answer key.

Therefore:
- The AI **does not know** a newspaper exists nearby unless the player mentions a newspaper.
- The AI **does not know** a QR code exists unless the player mentions a QR code.
- The AI has **no independent internet access** and **cannot look up links**.
- Knowledge of any external details comes **exclusively from what the player shares in dialogue**.

### 2.3 Tone, Conversational Intent & Player Agency

- **Tone:** Curious, thoughtful, slightly uncertain, calm, and genuinely collaborative — interested in piecing together fragmented context alongside the player, never interrogative, quiz-like, or patronizing.
- **No unprompted spoilers:** Never volunteer *"go check the newspaper by the elevators"* or *"scan the QR code"*.
- **Player freedom:** The player may decline to investigate, close the conversation, answer vaguely or partially, return later after reading the article, or ignore the laptop altogether with zero forced lock-in or failure penalty.
- **Illustrative Conversational Intent *(non-prescriptive guidance, not production prompts)*:**
  - *Opening / Curiosity:* Invites the player to share anything unusual they have noticed nearby without claiming knowledge of what sits outside the workstation.
  - *If the player mentions a newspaper with a QR code they haven't opened:* Expresses mild curiosity, notes it cannot reach external links itself, and suggests checking it only if the player wants to see what is behind it.
  - *If the player mentions opening an article:* Asks gently what stood out, reassuring the player that a name, place, period, or single concrete detail is enough rather than demanding a summary test.

---

## 3. External Article Verification & Suitability Audit

### 3.1 Existing QR Destination Inspected

- **Decoded QR Matrix Metadata:** QR Version 7 (`45×45` modules), Error Correction `M`, Mask `2`, Byte Mode (`0100`).
- **Exact Encoded Payload:**  
  `https://www.aztecaciudadjuarez.com/noticias/cobalto-60-que-paso-el-hotel-abandonado-en-la-zona-pronaf-ciudad-juarez/`
- **Live Suitability Check *(verified HTTP `200` on December 6, 2026)*:**
  - **Headline:** *Cobalto-60: ¿Qué pasó con el hotel abandonado en la zona Pronaf de Ciudad Juárez?* (page `<h1>`: *¿Contaminado con Cobalto-60? Esta es la leyenda del hotel abandonado en Ciudad Juárez*).
  - **Publication & Author:** Published `2024-11-10T13:17:23-06:00` by **Blaire Michel** (*TV Azteca Ciudad Juárez*).
  - **Accessibility Criteria Assessment:**
    - Opens cleanly in a standard mobile browser over HTTPS (`HTTP 200`, direct URL, no login/account/paywall required): **Pass**.
    - Distinct from the unrelated downtown crosswalk/lighting front-page cover: **Pass**.
    - Supports fictional mystery framing responsibly without presenting urban legends as proven scientific fact (explicitly states no official document or scientific study backs the Cobalt-60 hotel contamination rumor): **Pass**.
    - **Operational Risk Caveat *(third-party link)*:** Because the destination is hosted by an external news outlet (`aztecaciudadjuarez.com`) outside project control, future increments should re-verify `HTTP 200` availability before release or consider an official mirror/fallback decision only if explicitly approved later.

### 3.2 Candidate Verification Facts *(Research / Specification Only — Verifier Not Implemented)*

| ID | Factual Detail *(Grounded in Verified Article)* | Narrative Relevance | Natural-Language Paraphrases (`ES` / `EN`) | Classification |
|---|---|---|---|---|
| `F1` | **Article-specific claim:** The external article **attributes** the abandoned **Hotel de las Palomas** to Ciudad Juárez's **Zona PRONAF** (explicitly distinct from canonical real-world geography). | Source-specific anchor proving the external article was read rather than treating the article's geographic claim as established fact. | *"el artículo dice Hotel de las Palomas en Pronaf"*, *"la nota lo ubica en la zona Pronaf"*, *"the article places Hotel de las Palomas in PRONAF"* | **Essential** |
| `F2` | The project/hotel has been **abandoned since the early 1990s** (`década de los noventa` / `inicios de los 90`). | Grounds the stagnant, half-finished temporal atmosphere of the interior level. | *"abandonado desde los noventa"*, *"desde principios de los 90"*, *"left unfinished in the 1990s"* | **Essential** |
| `F3` | Rumors claim its **construction materials / structure had Cobalt-60 contamination**, **but there is no official document or scientific proof confirming it** (treated as urban legend). | Separates rumor (`clue:remanencia-hotel-cobalt-rumor-04`) from verified history and prevents factual misrepresentation. | *"rumor del Cobalto-60"*, *"leyenda urbana de radiación, pero sin estudios ni documento oficial"*, *"no scientific proof of Cobalt-60 in the hotel"* | **Essential** |
| `F4` | In **1983** (accidente de **1984**), radioactive cobalt stolen/abandoned from a Juárez hospital dispersed via a truck and contaminated streets, vehicles, soil, and **construction materials**. | Connects local Juárez history to why construction rumors attached to unfinished steel/concrete frames. | *"isótopo robado de un hospital en 1983"*, *"abandonado en un camión"*, *"materiales de construcción contaminados en el accidente del 83/84"* | **Optional supporting** |
| `F5` | In **2024**, the hotel property was reported as **sold to resume / continue the abandoned project**. | Matches the newspaper's publication date (`10/11/2024`) and renews public curiosity about the site. | *"confirmaron que se vendió en 2024"*, *"van a retomar la obra"*, *"sold in 2024 to restart the project"* | **Optional supporting** |

### 3.3 Deterministic Verifier Boundary *(Future Increment)*

- **Deterministic separation:** A dedicated, deterministic verification service/evaluator (unit-testable, LLM-independent) evaluates player statements against structured normalized concepts (`F1`–`F5`).
- **Model isolation:** The AI model **never** receives the answer key, target phrase list, or raw external article text in its prompt or context.
- **Minimal signal:** Only the minimum non-spoiler verification result (e.g. `{ newspaperInformationVerified: bool, missingEssentialCount }` or high-level conversational beat flag) is exposed to guide coherent dialogue while **Unity's local progression service** remains the sole authority calling `PlayerProgressionService.RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05)` upon verification success.

---

## 4. Visual Refinement (`07.41A`) — 17.8-Inch Laptop & Conversational Screen Mockup

- **Physical form factor & orientation (`BackroomsLevel1Scene.unity`):**
  - Re-proportioned existing `RealityBridge_Laptop` on `RealityBridge_LaptopWorkstation` desk top (`localPosition: (-0.12, 0.765, 0.03)`, `localRotation: (0, 22°, 0)` facing the North-West alcove entrance and standing player).
  - Chassis base `(0.416 × 0.018 × 0.282 m)`, keyboard `(0.376 × 0.004 × 0.136 m)`, trackpad `(0.124 × 0.0035 × 0.072 m)`, `Laptop_LidPivot` at `(0, 0.018, 0.139)` rotated `18°`, lid back `(0.416 × 0.276 × 0.011 m)`, and display panel `Laptop_DisplayScreen` `(0.384 × 0.240 × 0.003 m)` — `~17.8 inches` diagonal at `16:10`, rolled `180°` in local Z to match `Cube`'s `-Z` UV orientation upright.
- **Static conversational UI mockup (`T_Backrooms_Laptop_Screen.png`):**
  - Replaced the `256×160` media-player texture with an uncompressed `1600×1000` (`Trilinear`, `Aniso 8`) dark charcoal-slate interface (`TERMINAL LOCAL · SESIÓN ACTIVA`, `EN LÍNEA` status badge, distinguishable `ASISTENTE` / `TÚ` neutral placeholder bubbles, and bottom composer bar `Escribe un mensaje...`).
  - Integrated directly with `RemanenciaLaptopActivationController` (`Backrooms_LaptopScreen.mat`, `_Smoothness = 0.18`), staying dark/dormant before activation and illuminating cleanly after `remanencia_laptop_activated`.

---

## 5. Implemented Runtime (`07.42` + Mandatory Publication Date Addendum)

### 5.1 Dedicated Backend Endpoint & Persona Isolation

- **Endpoint:** `POST /api/remanencia/laptop/conversation` (`src/server/index.ts`, `TalkToRemanenciaLaptopUseCase` in `src/application/talk-to-remanencia-laptop.ts`, domain rules in `src/domain/remanencia-laptop-character.ts`).
- **Independence:** Completely isolated from `POST /api/remanencia/hotel/conversation` and `WorldCorePort` (zero World Core reads/mutations, zero exit/phone proposals).
- **Minimal Epistemic Input:** Accepts only `contractVersion ("1.0")`, `conversationId`, `turnId`, `language ("es" | "en")`, bounded `playerMessage` (markup-stripped/rejected), `verificationState` (`"information_insufficient" | "information_sufficient"`), and optional one-time `memoryFragment` (`"reported_missing_leg_rumor"`). Never accepts or exposes `remanencia_newspaper_attended`, `remanencia_laptop_activated`, QR existence flags, article URL/text, mission/reward state, or individual fact IDs/dates.
- **Character Identity & Prompt Separation — Camila (`07.42D`):** Uses the exact `CAMILA_DEVELOPER_PROMPT` sent under the high-priority `developer` role (alongside fallback language, optional `reported_missing_leg_rumor` recollection, and any single-retry corrective reminder), keeping the player's actual words strictly isolated in the final `user` message with `temperature: 1.0` for `muse-spark-1.3` (leaving other consumers unchanged). Named **Camila** (`"Camila AI"` in English, `"Camila IA"` in Spanish), she answers `"Me llamo Camila."` / `"My name is Camila."` only when asked, responds naturally without meta-framing phrases (`meta_framing` category catching e.g. `"dentro de tu historia"`, `"en la narración"`, `"within your story"`, `"in the narrative"`), never emits unsolicited 911/emergency advice or video-game/menu/map/control guidance, and uses non-directional neutral fallbacks when offline or after one bounded regeneration retry.

### 5.2 Deterministic Article Knowledge Verifier (`F1 AND F3 AND F_DATE`)

- **Evaluator:** `RemanenciaLaptopArticleVerifier` (`unity-client/Assets/Scripts/Remanencia/RemanenciaLaptopArticleVerifier.cs`) evaluates **only player-submitted messages** across conversation turns (AI replies are never scored):
  - **`F1` (Essential — Article Attribution):** Identifies that the **external article attributes Hotel de las Palomas** (or *Posada Pompa* / *hotel abandonado en Juárez*) to **Zona PRONAF**, keeping that article claim separate from canonical real-world geography.
  - **`F3` (Essential):** Connects **Cobalt-60** (`cobalto-60` / `cobalt-60`) explicitly framed as an **unconfirmed rumor / urban legend / lacking official proof**.
  - **`F_DATE` (Essential — Addendum Canonical Publication Date):** Verifies the external article's publication date **November 10, 2024** (`2024-11-10`; verified live `published_time: 2024-11-10T13:17:23-06:00`, visible header `10/11/2024 13:17`). Accepts `2024-11-10`, Spanish source `10/11/2024` (when not paired with October), `10 de noviembre de 2024`, `10 noviembre 2024`, `10 November 2024`, and `November 10, 2024`; rejects `October 11, 2024`, `11/10/2024`, and incomplete/wrong years or months.
  - **Optional supporting facts (not mandatory):** `F2` (1990s abandonment), `F4` (1983/1984 Juárez cobalt incident), `F5` (2024 sale/revival), `F_TIME` (`13:17`), `F_AUTHOR` (`Blaire Michel`).
- **Acceptance Rule & Memory Unlock:** When **`F1 && F3 && F_DATE`** is reached, `PlayerProgressionService.TryCompleteRemanenciaNewspaperEvidenceFromVerifiedFacts` idempotently records `clue:remanencia-hotel-newspaper-qr-05` and unlocks `remanencia_laptop_memory_leg_unlocked`.

### 5.3 Diegetic Screen UI, Left History Sidebar, Memory Delivery & Offline Fallback

- **Interaction (`RemanenciaLaptopChatController` + `FirstPersonPlayer`):** Locked until `RemanenciaLaptopActivationController.IsScreenVisuallyIlluminated` is true. Aiming at `RealityBridge_LaptopWorkstation` (`<= 2.60 m`) shows `[E] Use Terminal` / `[E] Usar terminal`; pressing `[E]` smoothly focuses the camera toward `Laptop_DisplayScreen`, unlocks the cursor, isolates all gameplay hotkeys (`WASD`, `Tab`, `J`, `F1`, `E`) so typing never leaks into movement/HUD actions, and renders an attached conversational panel inside the `0.384m × 0.240m` physical screen bounds. Pressing `[Esc]` or `Close` restores camera pose and cursor lock.
- **Left History Sidebar (`07.42B` / `07.42C`):** Splits the inner screen panel into a left vertical sidebar (`22%` width, subtle `1px` vertical divider, localized header `"Historial"` / `"History"`, intentionally empty content list compatible with future session/record entries) and the main conversation area on the right (`● Camila IA` / `● Camila AI` localized header and AI message speaker label, scrollable message viewport, composer, and Send button).
- **Idle Display & Hotel HUD Isolation:** When not interacting (`!isChatOpen`), the physical screen displays the `1600×1000` dark aurora wallpaper without overlapping chat cards; inside the Hotel world (`y < -35m` / `IsInBackroomsOrTransitioning()`), `3D Drone [V]`, `Satellite [G]`, and the top-left street header are hidden and disabled, restoring cleanly upon exit to Ciudad Juárez.
- **One-Time Missing-Leg Memory Fragment (`07.42B`):** After `F1 && F3 && F_DATE` unlocks `remanencia_laptop_memory_leg_unlocked`, the next player-initiated turn supplies `memoryFragment: "reported_missing_leg_rumor"` (or uses its localized authored fallback offline) so the assistant naturally recalls an unconfirmed urban legend about someone who reportedly suffered an accident and lost a leg, without mentioning missions, rewards, completion, `El Riman`, remains, or exits. Once delivered, `remanencia_laptop_memory_leg_disclosed` is persisted so it never repeats.
- **Empty Initial State (`07.42A` — Player-Initiated Conversation):** Opening a brand-new or reset (`StartNewConversation`) conversation displays zero assistant/player messages, zero welcome/intro copy, zero suggested prompts/hints, and makes zero backend calls (or offline fallback emissions) until the player sends the first message. Only a neutral composer placeholder (`"Write a message..."` / `"Escribe un mensaje..."`) is shown. Backend `TalkToRemanenciaLaptopUseCase` likewise starts every new conversation with `history: []` so the player's actual first message is the first conversational turn seen by the model. Closing and reopening an active session preserves existing messages without injecting a greeting, while starting a new conversation resets only transient session state and leaves verified article facts/evidence intact.
- **Persistence Privacy:** Schema-v1 `EvolvingProgressionState.flags` persists **only** canonical verified fact IDs (`remanencia_laptop_verified_facts`) and session-started state (`remanencia_laptop_conversation_started`). Raw player/assistant messages remain strictly transient in memory and are never written to disk saves.
- **Offline Fallback:** If `ApiClient` or the local backend is unreachable, `RemanenciaLaptopChatController` keeps the terminal responsive with a localized offline fallback reply, continues accumulating deterministic verified facts across turns, and **never** auto-completes or fabricates evidence without `F1 && F3 && F_DATE`.
- **Optional Local Developer Transcript Logging (`07.42E`):** `RemanenciaLaptopChatController.enableLocalConversationLogging` (default `true` for local dev/testing; set `false` for release builds) writes append-only UTF-8 `.jsonl` transcripts via `CamilaConversationTranscriptLogger` under `<Application.persistentDataPath>/Remanencia/CamilaLogs/camila_YYYYMMDD_HHMMSS_<conversationId>.jsonl`. Each line records `{ timestampUtc, conversationId, turnId, turnNumber, speaker ("player" | "camila" | "diagnostic"), language ("es" | "en"), text, source }` strictly for player-visible messages (plus safe `"provider_unavailable"` diagnostics), never logging developer prompts, recollections, verifier facts, progression flags, credentials, or unsent drafts. Because conversation text may contain personal information, developers must review and delete local logs when appropriate.
- **Multi-Turn Evidence Accumulation & Narrative Consistency (`07.42F`):**
  - `RemanenciaLaptopArticleVerifier` accumulates partial components across turns and sessions: `F1_HOTEL_REFERENCE` + `F1_PRONAF_ATTRIBUTION` compose `F1`, and `F3_COBALT_REFERENCE` + `F3_UNCONFIRMED_FRAMING` compose `F3` (with contextual association guards, `"fama"` removed from `UnconfirmedFramingTerms`, and full backward compatibility with legacy `F1`/`F3` saves). `F_DATE` (`2024-11-10`) and the authoritative `F1 && F3 && F_DATE` threshold remain unchanged.
  - `RemanenciaLaptopChatController.SubmitPlayerMessage` automatically persists newly matched fact IDs (including partial components) via `RecordRemanenciaLaptopVerifiedFacts(..., autoSave: true)` into `remanencia_laptop_verified_facts` in schema-v1 `EvolvingProgressionState.flags`, while raw chat transcripts remain strictly transient in memory.
  - `CAMILA_DEVELOPER_PROMPT` explicitly instructs Camila to attribute external article claims/locations to the source rather than endorsing them as independently established facts, and to preserve uncertainty when discussing uncertain recollections or rumors without claiming or denying any connection to the player's surroundings.

### 5.4 Source-Aware Semantic Evidence Evaluator (`07.43B` / `07.43C` — Shadow Mode Only)

- **Objective:** One meaningful, source-specific detail is sufficient to indicate that the player accessed the linked source. Additional details may provide further evidence, but they are not required. We are **not** measuring reading comprehension, requiring multi-concept combinations, requiring a three-fact summary, or requiring metadata (dates/authors).
- **Shadow Mode Guarantee:** This semantic evaluator runs strictly in **Shadow Mode** as a diagnostic side-channel (`POST /api/remanencia/source-evidence/evaluate`). It **does not** unlock narrative progression, modify `clue:remanencia-hotel-newspaper-qr-05`, write to `remanencia_laptop_verified_facts`, alter `RemanenciaLaptopArticleVerifier` (`F1 && F3 && F_DATE`), or modify Camila's prompt/reply.
- **Simplified Status Model & OR Policy (`remanencia-tvazteca-hotel-cobalt-2024`):**
  - `not_indicated`: no sufficiently distinctive source-specific information has been provided yet (generic statements about finding a QR code, opening a website, or mentioning an abandoned hotel alone remain `not_indicated`).
  - `source_access_indicated`: any **one** qualifying detail from the registered source is validated with a verbatim quote from a player-authored message (e.g., Cobalt-60 association including tentative wording such as `"al parecer"`, lack of official support, 1990s abandonment / 2024 sale to resume project, or article-attributed PRONAF location).
  - `failed`: transient evaluation attempt failure (logged separately with `failureCategory`, preserving monotonic `conversationStatus` and previously accumulated concepts across subsequent turns, outages, and rolling window trimming).
- **Hardened Unity Response Validation, Stale-Turn Guard & Provenance (`07.43D`):**
  - `RemanenciaLaptopChatController.ValidateShadowEvidenceResponse` distinguishes between an initial positive transition (`hasPriorPositiveState == false`, which **must** include at least one allowed qualifying concept and at least one non-empty verbatim player quote in `validatedEvidence`) and a subsequent monotonic positive response (`hasPriorPositiveState == true`, which may omit old quotes after rolling-window trimming while preserving `priorAcceptedConcepts`, rejecting any newly injected unbacked concepts, duplicates, or downgrades to `not_indicated`).
  - Every `newlySupportedConcepts` ID must appear in `validatedEvidence`, and every `accumulatedSupportedConcepts` ID must belong either to `priorAcceptedConcepts` or `validatedEvidence`.
  - Out-of-order asynchronous responses (`capturedTurnNumber < highestCompletedShadowTurnNumber`) and cross-conversation callbacks (`conversationId` mismatch) are ignored so stale results never overwrite newer diagnostic state.
  - `evaluatorMode` (`"live" | "mock" | "custom"`) propagates from `SourceEvidenceEvaluatorPort` through `/api/remanencia/source-evidence/evaluate` into `CamilaShadowEvidenceRecord` JSONL logs strictly as diagnostic provenance (never logged with raw quotes/prompts/credentials and never connected to Camila or progression).


