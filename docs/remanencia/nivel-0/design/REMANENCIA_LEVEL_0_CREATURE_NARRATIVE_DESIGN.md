# REMANENCIA — Nivel 0: Creature & Den Baseline (Ambient Fauna)

**Project:** My Virtual Community — *A Living World Beyond Reality.*  
**Universe:** **Remanencia**  
**Territory:** **Nivel 0 — Hotel de las Palomas**  
**Version:** 0.3 — post-`07.53D` final reconciliation  
**Date:** December 22, 2026  
**Status:** Reconciled with production baseline (`c3cb49427a75e9455ee8d2e2a0adc6fa03c52891`)  
**Related documents:** [Nivel 0 Base Index](../README_REMANENCIA_NIVEL_0_BASE.md) · [Narrative Foundation](../foundation/REMANENCIA_NIVEL_0_NARRATIVE_FOUNDATION.md) · [Implementation Roadmap](../foundation/REMANENCIA_NIVEL_0_IMPLEMENTATION_ROADMAP.md) · [Entity & Exit Rules](../foundation/REMANENCIA_HOTEL_ENTITY_AND_EXIT_RULES.md)

## 1. Current Production Behavior — Ambient Fauna Only

Both Remanencia Nivel 0 creatures (female and male) operate exclusively as **ambient fauna** via `RemanenciaAmbientFaunaBehavior`:

`Roaming → DetectingPlayer → Evading → Recovering → Roaming`

They:
- Roam independently through connected navigable areas.
- Detect the player at their configured detection range.
- Physically evade along valid routes, recover, and resume roaming.

They do **not**:
- Carry or transport `Hotel_Evidence_RiemannRemains` between refuges.
- Scavenge `Remanencia_Fauna_ScavengedFragment_01` as an active production behavior.
- Exercise territorial defense or stash-defense gameplay.
- Control, block, or record evidence discovery.
- Coordinate with each other to advance narrative progression.

The hierarchy name `BackroomsLevel1_Root/Remanencia_MaleTerritorialStash` is retained strictly as an existing technical identity and does **not** imply territorial AI behavior.

## 2. Static Evidence and Environmental Composition in the Male Den

| Object | Location / Hierarchy | Role | Progression Rule |
|---|---|---|---|
| `Hotel_Evidence_RiemannRemains` | `BackroomsLevel1_Root/Remanencia_MaleTerritorialStash` at `(-26.42, -50.00, 14.68)` | **Primary Evidence #2** — original human skeletal leg remnant. | Static, player-inspectable (`clue:remanencia-hotel-riemann-remains-06`). Never moved by creatures. |
| `Stash_RiemannBadge` | `BackroomsLevel1_Root/Remanencia_MaleTerritorialStash` | **Primary Evidence #3** — worn UACJ institutional ID card (`1994–1998`) for **Jorge Bernardo Riemann** (`INVESTIGADOR`). | Static, player-inspectable (`clue:remanencia-hotel-riemann-badge-07`). **Strictly gated** on `remanencia_laptop_memory_leg_disclosed` (Camila disclosure). |
| `ElRiman_AbandonedLeftShoe` | `BackroomsLevel1_Root/Remanencia_MaleTerritorialStash` | Original abandoned left shoe relocated from Room 111-B. | Environmental coherence only. No interaction, no `EvidenceId`, no progression or gating. |
| `Stash_JMASBadge` | `BackroomsLevel1_Root/Remanencia_MaleTerritorialStash` | Visual dark-humor easter egg displaying only blue initials `JMAS`. | No name, identity reveal, interaction, `EvidenceId`, or progression. |
| `Stash_CollectedDebris` | `BackroomsLevel1_Root/Remanencia_MaleTerritorialStash` | Irregular environmental accumulation (5 debris pieces). | Decoration only; no colliders or progression. |

## 3. Three-Evidence Sequence & Progression Contract

1. **Evidence 1 (`clue:remanencia-hotel-newspaper-qr-05`):** Newspaper *El Umbral Fronterizo* + QR/article → laptop → conversation with **Camila** (missing-leg disclosure sets `remanencia_laptop_memory_leg_disclosed`). Preserved unchanged.
2. **Evidence 2 (`clue:remanencia-hotel-riemann-remains-06`):** Static skeletal leg remains in the male den. Inspecting the remains alone does **not** trigger the early phone/monitor cue.
3. **Evidence 3 (`clue:remanencia-hotel-riemann-badge-07`):** Static Riemann badge in the male den, locked until Camila's disclosure. Aiming at the badge and pressing `[E]` opens the UACJ identification modal.

- **`PlayerProgressionService.HasCompletedPrimaryHotelEvidence()`** requires **all three** canonical primary evidence IDs (`-05`, `-06`, `-07`).
- **`PlayerProgressionService.HasCompletedInitialTwoHotelClues()`** is the separate intermediate two-evidence checkpoint (`-05` and `-06`).

## 4. Early Cue (`07.53D`) vs. Full Hotel Response (`07.54`)

- **`07.53D` early cue (implemented & closed at `c3cb494`):** After Camila's disclosure, the **first valid reading** of `Stash_RiemannBadge` transactionally persists `remanencia_riemann_badge_read_after_camila`. Only after durable persistence succeeds does `Hotel_AuxDeskPhone` play its one-time procedural ring and `HotelSurveillanceMonitor` (`RemanenciaTemporalOpticalReveal`) switch to a **blank phosphor-lit display** (no text, no `111-B` optical payload). Failed persistence rolls back the mutation without triggering either cue. Reloading restores the blank display without replaying the ring.
- **`07.54` full Hotel response (deferred next milestone):** The full interactive Hotel telephone conversation and subsequent retention/redirection/exit-authority behavior require **all three** canonical primary evidence IDs (`HasCompletedPrimaryHotelEvidence()`).

---

## Historical Design Archive — Superseded for Production

> **Warning:** The former design proposals summarized below are **NOT** current production behavior, **NOT** active requirements, and **NOT** blockers for `07.54`. They must **not** be reactivated without an explicit decision from the creator.

Earlier drafts (December 20, 2026) and prototype increments (`07.52`–`07.53C.5`) explored:
- **Female narrative carrying & generic scavenging:** Acquiring and relocating `Hotel_Evidence_RiemannRemains` across four refuges (`Supply Storage`, `Linen Hideout`, `Room 201`, `Room 203`), physical F1/Room 203 cornering and forced abandonment, and arbitration with `Remanencia_Fauna_ScavengedFragment_01`.
- **Male local territorial stash defense:** Protecting the southwest bay stash perimeter (`territorialModeEnabled = false`, 2.4 m intrusion, 3.5 m leash) around `Remanencia_Fauna_MaleStashAnchor`.
- **Early badge placeholder gap:** Prior to `07.53C` / `07.53D`, `Stash_RiemannBadge` had no interactable or `EvidenceId`.

In `07.53C.8` (`17b08cf`), both creatures were intentionally simplified to reliable ambient fauna (`RemanenciaAmbientFaunaBehavior`), retiring carrying, scavenging, refuge transport, cornering, and stash-defense gameplay from production. In `07.53D` (`c3cb494`), `Hotel_Evidence_RiemannRemains` was placed statically in the male den alongside the Camila-gated `Stash_RiemannBadge`, and the one-time early phone/blank-monitor cue was completed.
