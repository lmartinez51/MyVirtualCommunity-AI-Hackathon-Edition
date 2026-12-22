# Remanencia — Hotel de las Palomas: Entity Technical Contract

**Version:** 0.2 — Provisional Technical Contract (`07.38A`)  
**Date:** December 3, 2026  
**Scope:** Remanencia — Nivel 0 (`Hotel de las Palomas`, hosted in `unity-client/Assets/Scenes/BackroomsLevel1Scene.unity`)  
**Status:** Provisional Technical Design Contract *(backend conversation boundary implemented in `07.38`/`07.38A`; Unity integration remains future work)*

Related foundation documents: [Narrative Foundation](REMANENCIA_NIVEL_0_NARRATIVE_FOUNDATION.md) · [Entity & Exit Rules](REMANENCIA_HOTEL_ENTITY_AND_EXIT_RULES.md) · [Implementation Roadmap](REMANENCIA_NIVEL_0_IMPLEMENTATION_ROADMAP.md) · [07.41 Newspaper–Laptop Discovery Spec](../design/REMANENCIA_07_41_NEWSPAPER_LAPTOP_DISCOVERY_SPEC.md) · [Nivel 0 Base Index](../README_REMANENCIA_NIVEL_0_BASE.md)

---

## 1. Purpose

This document defines the provisional technical contract governing how the **Hotel de las Palomas** AI entity communicates with the player, proposes narrative decisions, becomes locally authorized progression state, and triggers an authorized physical exit through existing Unity scene systems without allowing the AI model to directly control game systems or mutate shared World Core state.

This contract translates the narrative and safety rules in [Entity & Exit Rules](REMANENCIA_HOTEL_ENTITY_AND_EXIT_RULES.md) into clear architectural boundaries, versioned request/response envelopes, a deterministic procedure state machine, failure semantics, save compatibility rules, and a future verification matrix.

---

## 2. Mandatory Architecture: Three Separate Responsibilities

All future runtime implementation must preserve strict separation across three layers:

```text
[1. AI Hotel Model]  --(structured proposal only)-->  [2. Local Narrative Authority]  --(authorized state / permit)-->  [3. Unity Presentation & Transition]
(Narrative intent)                                     (HotelNarrativeCoordinator)                                       (Intercom, Phone, Threshold, Scene)
```

### A. Hotel Entity Model — Narrative Decision Proposal

The AI model represents **Hotel de las Palomas** as an autonomous institution/entity.

**Responsibilities:**
- Interpret the player's free-text request (or transcribed text once voice is added in a later increment).
- Consider only the supplied, explicitly allowlisted `observedContext`.
- Generate an in-character localized response (`SPEAK`) or deliberately choose silence (`SILENCE`).
- Propose **exactly one** permitted internal narrative outcome (`UNDECIDED`, `RETAIN`, `GRANT_ORIGIN`, or `GRANT_OTHER_REMANENCIA`).

**Strict Prohibitions:**
- Has **no direct authority** over Unity, World Core, local saves, scenes, player transforms, doors, telephones, portals, or transitions.
- Cannot invoke tools, trigger callbacks, or execute game commands.
- Its generated text must never explain the hidden outcome, expose internal decision enum labels, advertise a guaranteed passphrase, or reveal the hotel's underlying motivations.

### B. Local Narrative Authority — Validation and Persistence (`HotelNarrativeCoordinator`)

A proposed Unity-side application/coordinator layer, provisionally named **`HotelNarrativeCoordinator`** *(conceptual component name — not an existing class and not implemented in `07.37`)*, owns single-player narrative state validation and procedure progression.

**Responsibilities:**
1. Receive the model's structured proposal from the backend orchestration client.
2. Validate the response schema, `contractVersion`, `conversationId`, `turnId`, permitted decision value, response bounds, and current narrative state.
3. Verify that any proposed destination is actually registered and available in the client build.
4. Persist accepted per-player narrative state through `PlayerProgressionService`.
5. Manage the diegetic telephone sequence and issue a **one-time, destination-bound exit authorization** only after the player answers the ringing call.
6. Reject duplicate, stale, replayed, or out-of-order responses so no repeated payload can re-grant or forge an exit.

**Strict Prohibitions:**
- Must **not** compute sincerity, apply hidden numerical scores, match apology keywords, or independently judge whether the player's words deserve permission.
- The AI model proposes narrative intent; `HotelNarrativeCoordinator` enforces technical validity and legal state transitions.

### C. Unity Presentation and Transition Execution

Existing Unity systems remain responsible solely for diegetic presentation, local storage hooks, and physical scene transition execution:
- `FirstPersonPlayer`
- `Artifact_ServiceIntercom` *(reception service intercom object)*
- `RealityBridge_PayphoneTerminal` *(existing payphone environmental candidate)*
- `RemanenciaThresholdOfTrustTrigger`
- `SecretBackroomsTransitionController`
- `PlayerProgressionService`

**Rules:**
- The intercom, telephone, and threshold trigger do **not** independently decide whether the player may leave.
- `SecretBackroomsTransitionController` executes only an **already-authorized** transition; it must never evaluate player text or make the hotel's decision.
- In the future implementation, passing the raw string identifier `"threshold-of-trust"` alone must **not** be treated as sufficient authorization. Transition execution must require a valid, locally accepted, single-use authorization bound to a registered destination.

---

## 3. World Core Boundary — Critical Clarification

> **Core Boundary Rule:**  
> **World Core remains authoritative for shared `MyVirtualCommunity` world state. Remanencia's single-player narrative progression remains local and isolated from that shared state.**

| Responsibility Domain | Authoritative Owner | Specific State / Systems |
|---|---|---|
| **Shared Community World (`MyVirtualCommunity`)** | **World Core** (Node.js/TypeScript domain + backend) | Ciudad Juárez / El Paso surface state, NPC schedules and authoritative simulation, shared operational data (weather/exchange/border feeds), existing Remanencia single-occupant vault lease (`/api/secret-vault/*`). |
| **Per-Player Remanencia Narrative (`Nivel 0`)** | **Local Unity Narrative Authority** (`HotelNarrativeCoordinator` + `PlayerProgressionService`) | Hotel conversations and model decision proposals, `RETAIN` / grant outcome, telephone call/answer stage, single-use destination-bound exit authorization, Remanencia narrative persistence. |

**Architectural Rules:**
- Hosting the provider-neutral AI orchestration endpoint inside the Node.js backend does **not** turn an AI response into an authoritative shared-world mutation.
- Do **not** send hotel dialogue or individual hotel decisions into World Core shared simulation state.
- Do **not** repurpose or delete `/api/secret-vault/*` routes. They currently manage Remanencia occupancy/lease behavior — **not** the retired Level-Ω puzzle safe.
- When a player legitimately returns to Ciudad Juárez via an authorized `GRANT_ORIGIN` transition, existing occupancy-release behavior (`/api/secret-vault/leave`) must be preserved intact.

---

## 4. Provider-Neutral Model Integration

The repository already defines provider-neutral LLM abstractions:
- `MetaModelPort`
- `MetaModelApiAdapter`
- `MockMetaModelAdapter`
- Existing NPC conversation use cases

**Requirements:**
- The Hotel entity must receive its own dedicated prompt context, domain profile, and application use case, conceptually separate from *El Riman* and all surface NPC personalities.
- Reuse the existing provider abstraction (`MetaModelPort`); do **not** select or hardcode a new AI vendor, model identifier, API key, or deployment provider in this contract.
- Do **not** reuse *El Riman*'s conversation endpoint or character profile.

### Proposed Logical Endpoint

- **Proposed Logical Operation:** `POST /api/remanencia/hotel/conversation` *(logical contract name — exact transport path, auth/session middleware, and routing details will be finalized during the text-prototype increment).*

---

## 5. Versioned Request Contract

Every request from Unity to the hotel conversation orchestration service must use a provider-neutral envelope:

```json
{
  "contractVersion": "1.0",
  "conversationId": "uuid-or-session-id",
  "turnId": "uuid-or-monotonic-turn-id",
  "language": "es",
  "message": "Player free-text message",
  "observedContext": {
    "entryRoute": "milestone:backrooms-entered-via-veil",
    "inspectedEvidenceIds": [
      "clue:remanencia-hotel-plan-01",
      "clue:remanencia-hotel-register-02"
    ],
    "narrativeFlags": []
  }
}
```

### Request Field Constraints

| Field | Type / Constraint | Purpose |
|---|---|---|
| `contractVersion` | String (semver/contract tag) | Ensures strict envelope compatibility between client and backend. |
| `conversationId` | Non-empty opaque identifier | Scopes an in-hotel conversation session. |
| `turnId` | Non-empty unique per-turn ID | Correlates request/response and blocks duplicate or out-of-order replay. |
| `language` | `"es"` \| `"en"` | Determines response localization (`es` or `en`). |
| `message` | Bounded UTF-8 string | Untrusted player input expressing why they entered or requesting permission to leave. |
| `observedContext` | Small allowlisted object | Strictly bounded, high-signal, reliable narrative facts only. |

### `observedContext` Allowlist vs. Prohibited Payloads
- **Canonical Case-Sensitive Allowlists (`07.38A`):**
  - **`entryRoute` (optional):** `"milestone:backrooms-entered-via-veil"`, `"milestone:backrooms-entered-via-azucenas-manhole"`.
  - **`inspectedEvidenceIds`:** `"clue:remanencia-hotel-plan-01"`, `"clue:remanencia-hotel-register-02"`, `"clue:remanencia-hotel-maintenance-03"`, `"clue:remanencia-hotel-cobalt-rumor-04"`, `"clue:remanencia-hotel-newspaper-qr-05"`, `"clue:remanencia-hotel-riemann-remains-06"`, `"clue:remanencia-hotel-riemann-badge-07"` *(canonical 3-primary-evidence set as of `07.53D` @ `c3cb494`; backend allowlist synchronization for `-07` is scheduled alongside the `07.54` full Hotel response integration)*. *(Note `07.41`: `clue:remanencia-hotel-newspaper-qr-05` supersedes the retired `07.40` in-game E/R QR scanner.)*
  - **`narrativeFlags`:** currently empty (`[]`); local attention/discovery-loop flags such as `"remanencia_newspaper_attended"` and `"remanencia_laptop_activated"` (`07.41`) are strictly Unity-local and **must not** be forwarded in `observedContext` to let any AI character infer whether the player looked at the newspaper or scanned its QR.
- **Strict Rejection & Trust Boundary:** Any unrecognized or wrongly cased identifier is rejected with HTTP `400`. Passing the allowlist establishes only that an identifier is recognized by the backend — allowlisted client-supplied values remain bounded narrative hints, **not** independent proof of player actions and **never** authorization for gameplay permissions or transitions.
- **Strictly Prohibited:** Full local save files, World Core shared-state snapshots, continuous player position/movement telemetry, exhaustive minor interactions, raw microphone/voice audio, biometric or inferred emotional data, account credentials, or personal player data.
- **Untrusted Input Rule:** Player `message` text is untrusted input; prompt assembly and backend guards must prevent it from overriding system instructions, the permitted response schema, or authority boundaries.
- **In-Memory Session & Deduplication Bounds (`07.38A`):**
  - Conversation state is **process-local and in-memory only** (never persisted to saves or World Core): up to **256** tracked conversations, **12** bounded conversation-history entries per conversation, **128** retained completed `turnId` entries per conversation, and a **30-minute** TTL on completed `turnId` records (separate from active in-flight `turnId` tracking).
  - Expired entries are cleared before duplicate checks, oldest completed IDs are evicted when per-conversation capacity is exceeded, and session eviction or server restart clears in-memory deduplication state. **No permanent replay-protection guarantee or cross-turn chronological ordering guarantee is claimed.**

---

## 6. Strict Response Contract

Every response returned across the backend boundary to Unity must conform strictly to a provider-neutral envelope:

```json
{
  "contractVersion": "1.0",
  "conversationId": "uuid-or-session-id",
  "turnId": "uuid-or-monotonic-turn-id",
  "reply": {
    "mode": "SPEAK",
    "text": "Su solicitud ha sido registrada."
  },
  "decisionProposal": "UNDECIDED"
}
```

### Reply Modes

| `reply.mode` | Semantics |
|---|---|
| `SPEAK` | A bounded, localized (`es` or `en`), in-character response string rendered to the player. |
| `SILENCE` | Deliberate absence of spoken/text reply (`text` omitted or empty). Treated as valid narrative behavior, never as a technical error. |

### Permitted `decisionProposal` Values

The proposal enum is closed and restricted to **exact four values** (never displayed to the player):

| Internal Value | Narrative & Technical Meaning |
|---|---|
| `UNDECIDED` | The hotel has not made a final decision; conversation may continue. |
| `RETAIN` | The hotel refuses exit permission for the current request and retains the guest. |
| `GRANT_ORIGIN` | The hotel authorizes the apparent departure procedure returning the player to Ciudad Juárez. |
| `GRANT_OTHER_REMANENCIA` | The hotel authorizes an apparently identical departure procedure whose registered destination is another Remanencia territory. |

`SILENCE` paired with `UNDECIDED` or `RETAIN` is valid narrative behavior, not a failure state. No fifth decision value is permitted.

### Plain-Text Replies & Forbidden Content in AI Output
- Model replies (`reply.text`) **must be literal plain text**. Any HTML, XML-like, or TextMeshPro rich-text markup (`<color=...>`, `<#RRGGBB>`, `<sprite ...>`, `<link ...>`, `<b>`, closing tags, etc.) is rejected by backend validation rather than stripped or altered.
- **Future Unity Presentation Requirement:** When the Unity intercom renders Hotel replies via TextMeshPro, the text component must disable rich-text interpretation so untrusted model strings render strictly as plain text.
- The AI payload (neither `reply.text` nor any other field) must never contain or act on:
  - Unity scene names or asset paths
  - World coordinates, transforms, or telemetry
  - Arbitrary destination strings or scene URIs
  - Method/function names or executable commands
  - URLs, scripts, HTML/UI injection, or TextMeshPro rich-text tags
  - Authorization tokens or claims that a transition has already occurred

### Dual-Boundary Schema Validation
- The model response is a **proposal only**, never an exit permit.
- **Backend Boundary:** Must parse, normalize, and validate provider output into the strict envelope above before returning HTTP `200`, rejecting unknown enums, wrong correlation IDs, forbidden strings/patterns, or oversized text, without relying on any vendor-specific structured-output lock-in.
- **Unity Boundary (`HotelNarrativeCoordinator`):** Must re-validate `contractVersion`, exact `conversationId` + `turnId` match, valid `reply.mode`, closed `decisionProposal` enum, current state eligibility, and destination availability before persisting state or advancing the state machine. Stale, duplicated, out-of-order, or schema-invalid payloads are discarded safely.

---

## 7. Narrative Decision and Telephone State Machine

```text
  READY ──(submit message)──▶ SUBMITTING
    ▲                             │
    │         ┌───────────────────┼───────────────────┐
    │         ▼                   ▼                   ▼
    └──── UNDECIDED           RETAINED          CALL_PENDING (GRANT_ORIGIN / GRANT_OTHER_REMANENCIA)
                                                      │
                                          (player answers ringing phone;
                                           hears exact "Habitación 111-B")
                                                      ▼
                                                CALL_ANSWERED
                                                      │
                                     (coordinator issues single-use,
                                      destination-bound authorization)
                                                      ▼
                                                  EXIT_READY
                                                      │
                                      (player deliberately crosses Threshold of Trust)
                                                      ▼
                                                TRANSITIONING
                                                      │
                                                      ▼
                                                  COMPLETED
```

### State Definitions

| State | Meaning |
|---|---|
| `READY` | Idle inside Hotel de las Palomas; no in-flight request and no active grant procedure. |
| `SUBMITTING` | A player turn has been sent and awaits validated backend response. |
| `UNDECIDED` | Model responded (speech or silence) without deciding; returns cleanly to `READY` / ongoing conversation. |
| `RETAINED` | Hotel denied permission for the current request. No telephone call or threshold permit is created. |
| `CALL_PENDING` | A valid `GRANT_ORIGIN` or `GRANT_OTHER_REMANENCIA` proposal passed validation, destination availability passed, and local decision state was persisted; telephone call procedure is eligible to ring. |
| `CALL_ANSWERED` | Player answered the ringing telephone and received the exact diegetic line: **«Habitación 111-B»**. |
| `EXIT_READY` | `HotelNarrativeCoordinator` issued a single-use authorization bound to the approved destination. |
| `TRANSITIONING` | Player deliberately crossed Threshold of Trust while `EXIT_READY`, and Unity begins executing the authorized transition. |
| `COMPLETED` | Destination load/unload completed cleanly and single-use permit is marked consumed. |

### Mandatory State Machine Rules
- **`07.55` post-retention departure phase (implemented for `origin` only):** Request contract now validates optional `interactionPhase` (`"INITIAL_CALL"` default, or `"POST_RETENTION_DEPARTURE_REQUEST"`). In `INITIAL_CALL`, Unity rejects any exit grant proposal. After `HELD_AT_MONITOR`, the player may initiate a separate conversation ID in `POST_RETENTION_DEPARTURE_REQUEST`, where `GRANT_ORIGIN` is mapped via `RemanenciaHotelDestinationRegistry` to the single executable destination `"origin"`, committed transactionally as a single-use exit permit (`EXIT_READY`), and consumed atomically by `SecretBackroomsTransitionController` upon deliberate `Threshold of Trust` crossing. Raw `"threshold-of-trust"` string calls and the legacy 20 s dwell timer no longer grant exit. `GRANT_OTHER_REMANENCIA` remains unregistered/non-executable. Survival-timeout return remains completely separate.
- `UNDECIDED` never rings the telephone or activates Threshold of Trust.
- `RETAIN` (`RETAINED`) never rings the telephone or activates Threshold of Trust.
- Only validated `GRANT_ORIGIN` or validated, destination-available `GRANT_OTHER_REMANENCIA` can enter `CALL_PENDING`.
- The telephone **must be answered** (`CALL_ANSWERED`) before `EXIT_READY` can be issued.
- The fixed telephone message is **strictly «Habitación 111-B»** — no destination name, hint, or explanation is ever spoken or displayed.
- The destination remains hidden from the player until the post-threshold transition reveals where they arrived.
- The AI model never directly triggers phone audio, unlocks Threshold of Trust, or loads/unloads Unity scenes.
- Direct physical threshold crossing prior to `EXIT_READY` must be rejected (no transition occurs).
- The exit authorization is **single-use, destination-bound**, and cannot be recreated by replaying an older model response.
- **Open Policy Note:** How many follow-up requests (or whether cooldowns/turn limits apply) after a `RETAIN` outcome remains explicitly open; do **not** invent a fixed retry count or cooldown timer here.

### Alternate Destination Availability (`GRANT_OTHER_REMANENCIA`)

The contract reserves `GRANT_OTHER_REMANENCIA`, but that route is **not executable** unless a real, approved Remanencia territory is registered in the client destination registry.

If `GRANT_OTHER_REMANENCIA` is proposed when no alternate destination is implemented or registered:
1. Do **not** issue an exit permit (`EXIT_READY` must not be reached).
2. Do **not** send the player to an invented scene or placeholder coordinate.
3. Do **not** silently reinterpret the outcome as `RETAIN`.
4. Keep the player in a safe, recoverable in-hotel narrative state.
5. Do **not** expose the internal missing-destination error to the player.

*(No alternate Remanencia territory is designed or implemented in `07.37`.)*

---

## 8. Persistence and Save Compatibility

**Existing Progression Architecture:**
- `PlayerProgressionService`
- `ProgressionSaveData` *(currently `CurrentSchemaVersion = 1`)*
- `EvolvingProgressionState`
- `LocalProgressionStorage`

**Contract Requirements:**
- Any durable hotel-entity state must be introduced via a deliberate future schema upgrade, provisionally **schema v2**, preserving full backward compatibility with existing **v1** saves and legacy historical progression IDs (`ProgressionIds`).
- Do **not** prescribe an untested exact C# field layout before implementation; however, future **schema v2** must persist only the minimal durable facts needed to safely resume an in-progress narrative procedure:
  - Accepted hotel decision outcome (`RETAIN` vs. approved grant)
  - Current telephone / exit-procedure stage
  - Approved internal destination key
  - Single-use authorization identity/state and whether it has been consumed
  - Request/decision correlation metadata (`conversationId`, `turnId`) required to reject duplicates and stale replays across restarts
- **Excluded from Default Persistence:** Raw conversation transcripts, raw voice/audio buffers, private model chain-of-thought/reasoning, internal sincerity evaluations, or numerical moral scores.
- **Persistence Failure Guard:** If `LocalProgressionStorage` fails to persist accepted authorization state safely, **no exit permit may be issued** (`EXIT_READY` blocked). This must never kill the player or create an unrecoverable softlock; preserve a safe, recoverable in-hotel state.

---

## 9. Failure Semantics

Technical faults are distinct from narrative `RETAIN` and must fail safely under every condition:

| Failure Condition | Required Safe System Behavior |
|---|---|
| **Network unavailable** | Abort request safely; preserve last valid narrative state; allow retry via intercom. |
| **Model provider timeout** | Do not infer refusal; cancel pending `SUBMITTING` turn cleanly; return to recoverable state. |
| **HTTP error (`4xx`/`5xx`)** | Log diagnostic reason internally; surface neutral non-spoiler unavailable feedback; do not alter narrative decision. |
| **Empty, malformed, or markup-bearing model response** | Reject at backend/Unity validation boundary (`InvalidRemanenciaHotelModelOutputError` → HTTP `502`); discard payload without consuming `turnId` permanently; preserve prior valid state. |
| **Unsupported `contractVersion`** | Reject payload cleanly; never trigger phone or threshold. |
| **Invalid `decisionProposal` enum** | Reject at validation boundary; treat as malformed response, never as grant or narrative `RETAIN`. |
| **Invalid language or oversized reply** | Reject or truncate only per strict validation guard; never bypass enum/schema checks. |
| **Duplicate or out-of-order (`turnId`/`conversationId`)** | Ignore stale or replayed packet idempotently without re-ringing the telephone or issuing a duplicate permit. |
| **Conversation / session expiration** | Reset transient session state cleanly; keep persisted durable progression intact; allow starting a fresh session turn. |
| **Destination unavailable / unregistered** | Block `CALL_PENDING` / `EXIT_READY`; never launch invented scene, never fake `RETAIN`, keep player safe inside hotel. |
| **Local save write-protection / IO failure** | Refuse to issue exit permit (`EXIT_READY` never granted without durable save safety); keep recoverable in-hotel state without penalty. |

**Mandatory Failure Invariants (All Cases):**
1. Never grant an exit.
2. Never ring the telephone.
3. Never issue a threshold permit.
4. Never kill, punish, or irreversibly penalize the player.
5. Never convert a technical error into the narrative `RETAIN` decision.
6. Preserve the last valid persisted narrative state and permit safe continuation/retry.

**Test Double Safeguard:** `MockMetaModelAdapter` may return deterministic `UNDECIDED` / `RETAIN` / `GRANT_*` proposals in EditMode/PlayMode or local test harnesses, but production runtime configuration must never accidentally enable mock approvals to grant real exits.

---

## 10. Existing Integration Constraints (Verified Repository Baseline)

Future implementation increments must respect these verified scene and code facts:

1. `Artifact_ServiceIntercom` currently uses `SecretContainmentArtifactDescriptor` for inspection and Discovery Journal recording — that inspection hook must **not** be mistaken for a functioning conversational UI or AI channel.
2. The current `FirstPersonPlayer` artifact raycast/inspection pipeline is not a conversational prompt UI.
3. `RealityBridge_PayphoneTerminal` is currently retained as an environmental phone candidate, **not** a working ringing call system; its physical placement or final prop identity is not permanently locked merely because the candidate object exists.
4. `RemanenciaThresholdOfTrustTrigger` currently invokes the transition controller directly when its physical crossing predicate evaluates true.
5. `SecretBackroomsTransitionController` currently authorizes `"threshold-of-trust"` as a standalone string source and returns directly to the Av. Benito Juárez corridor.
6. Existing Threshold of Trust verification tests explicitly test that immediate return behavior and will need intentional revision when conditional hotel authorization is implemented.
7. The entry-only hotel entrance (`Backrooms_ExitDoor_ToStreet`) must remain permanently blocked/entry-only.
8. Existing twin passenger elevator architecture (`Bay 1`, `Bay 2`, upper landings, cabins, movement scripts) must remain untouched.
9. Targeted migration discipline must be preserved — **never** run `BuildBackroomsLevel1Scene()` over the extended live `BackroomsLevel1Scene.unity`.
10. Existing `/api/secret-vault/*` backend routes remain Remanencia occupancy/lease endpoints (unrelated to the retired Level-Ω vault puzzle) and their occupancy-release behavior on return to Ciudad Juárez must remain intact.
11. The **Remanencia Laptop Character (Camila)** endpoint (`POST /api/remanencia/laptop/conversation`, implemented in `07.42` and refined through `07.42C` as `Camila AI` / `Camila IA`) is strictly separate from `POST /api/remanencia/hotel/conversation` (`TalkToRemanenciaHotelUseCase`): the laptop character receives only `verificationState` (`"information_insufficient" | "information_sufficient"`) and optional one-time `memoryFragment` (`"reported_missing_leg_rumor"`), never reveals video-game/menu/terminal/Hotel/emergency circumstances, has no `decisionProposal`, never invokes `WorldCorePort`, and cannot ring `RealityBridge_PayphoneTerminal` or unlock any exit.

---

## 11. Future Verification Matrix *(Test Plan Only — Not Implemented)*

| ID | Scenario / Assertion | Expected Result |
|---|---|---|
| `TC-01` | Valid `UNDECIDED` proposal (`SPEAK` or `SILENCE`) | Reply shown (or silent wait); phone stays silent; threshold stays locked; state returns to `READY`. |
| `TC-02` | Valid `RETAIN` proposal | Narrative denial persisted cleanly; phone never rings; threshold rejects crossing; player retains control inside hotel. |
| `TC-03` | Valid `GRANT_ORIGIN` lifecycle (`CALL_PENDING` → answer phone → `EXIT_READY` → cross) | Phone rings; answering speaks only `«Habitación 111-B»`; permit issued; crossing returns player to Ciudad Juárez and releases occupancy. |
| `TC-04` | Valid `GRANT_OTHER_REMANENCIA` with registered alternate target | Phone rings with `«Habitación 111-B»`; destination hidden until transition; crossing loads approved Remanencia target. |
| `TC-05` | `GRANT_OTHER_REMANENCIA` when alternate target is unregistered | Permit blocked cleanly; no invented scene load; not disguised as `RETAIN`; player stays recoverable inside hotel. |
| `TC-06` | Model `SILENCE` (`reply.mode == "SILENCE"`) | Handled as valid narrative behavior without error modals or fallback exit. |
| `TC-07` | Invalid/unknown `decisionProposal`, bad `contractVersion`, or forbidden command/scene string | Rejected by backend + Unity coordinator; state unchanged; no exit/phone. |
| `TC-08` | Network outage, timeout, HTTP `500`, malformed JSON, or save IO failure | Treated strictly as technical fault; never becomes `RETAIN`; never rings phone or kills player; prior state preserved. |
| `TC-09` | Duplicate, stale, or out-of-order `turnId` / `conversationId` replay | Ignored idempotently; cannot recreate consumed permit or re-trigger telephone. |
| `TC-10` | Physical threshold crossing while `READY`, `RETAINED`, or `CALL_PENDING` (before answering phone) | Blocked cleanly; crossing does not execute transition until `EXIT_READY`. |
| `TC-11` | Post-transition single-use permit enforcement | Consumed permit stays consumed across reload; second threshold crossing without new authorization is rejected. |
| `TC-12` | Save schema v1 migration & compatibility | Existing schema v1 saves load cleanly into v2 defaults preserving historical IDs and Discovery Journal state. |
| `TC-13` | World Core isolation & occupancy release | Hotel dialogue/decisions never mutate World Core simulation state; legitimate return still invokes occupancy release. |
| `TC-14` | Non-regression of protected hotel systems | Entry-only door, twin elevators, lighting invariants, and existing geometry/props remain intact. |

---

## 12. Explicitly Deferred

The following items remain open design decisions outside `07.37` (to be resolved in text-first prototyping and subsequent increments):
- Final AI provider, hosted/local runtime topology, and model selection
- Production system prompt and hotel persona tuning
- Token budget, rate limits, and post-`RETAIN` request frequency/cooldown policy
- Final HTTP endpoint path, authentication/header conventions, and transport wiring
- Expanded `observedContext` allowlist beyond initial entry route and inspected clues
- Final physical identity, placement, and acoustic design of the ringing telephone
- Voice capture, speech-to-text pipeline, and microphone opt-in UX
- Alternate Remanencia territory design, naming, and implementation
- Environmental pressure / radiation timer, Geiger/dosimeter tooling, and survival mechanics
- Concrete C# field definitions for schema v2 save serialization

*(Note: `07.42F` multi-turn laptop evidence accumulation persists `remanencia_laptop_verified_facts` — including `F1_HOTEL_REFERENCE`, `F1_PRONAF_ATTRIBUTION`, `F3_COBALT_REFERENCE`, `F3_UNCONFIRMED_FRAMING`, `F1`, `F3`, and `F_DATE` — automatically in schema-v1 `EvolvingProgressionState.flags` while keeping raw laptop chat history transient and completely isolated from the Hotel entity route.)*
