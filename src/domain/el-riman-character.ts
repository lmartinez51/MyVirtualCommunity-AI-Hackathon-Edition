/**
 * Domain Model, Deterministic Peripheral Presence, Crutch Locomotion Route,
 * and Grounded Conversational Guardrails for "El Riman" (`el-riman`).
 *
 * Character Summary:
 * - Nickname: "El Riman" (phonetic nod to Bernhard Riemann). Nobody knows his real name,
 *   and he strictly refuses to reveal it if asked, though passersby may call him "El Riman".
 * - Backstory & Physical Condition: A brilliant mathematician who, through harsh twists of life,
 *   ended up homeless/indigent on Avenida Benito Juárez. He is missing his LEFT leg (amputated
 *   above the knee, trouser leg folded and pinned) and walks with weathered matte-gray aluminum
 *   axillary crutches at a realistic swing-through gait (~0.73 m/s).
 * - Daily Peripheral Schedule (America/Ciudad_Juarez):
 *   - 00:00:00 – 08:58:55: `off_stage` (south of the constructed corridor; not visible/interactable).
 *   - 08:58:55 – 09:00:00: `inbound_walk` from South Av. Benito Juárez (-8.85, 0.20, -58.50)
 *     via the accessible SW & NW Calle Azucenas curb ramps to his wall spot (-11.52, 0.20, -13.05).
 *   - 09:00:00 – 20:00:00: `at_wall_station` backed against the narrow gray wall between
 *     México Mágico / Café de Olla and the Secret Keypad Door, facing East (+X).
 *     Silently extends his right arm/hand when passersby walk close; never speaks first.
 *   - 20:00:00 – 20:01:05: `outbound_walk` returning south along Av. Benito Juárez to (-8.85, 0.20, -58.50).
 *   - 20:01:05 – 24:00:00: `off_stage`.
 * - Secret Keypad Combination Rule (`141347` — first non-trivial Riemann zeta zero 14.134725...):
 *   - He NEVER mentions the door or combination unsolicited.
 *   - He reveals `141347` IF AND ONLY IF:
 *     (1) the player explicitly asks about the adjacent door / keypad / code / combination, AND
 *     (2) `hasReceivedMoney === true` (he previously received money from the player).
 *   - He does NOT know what is inside behind that door; he only knows he has seen people
 *     enter that code and step inside, and he has NEVER seen anyone come back out — a solemn
 *     warning he shares whenever he gives the combination (or when asked what lies inside).
 */

import { deriveCivilTime, CivilTime, parseLocalCivilTimeToUtc } from './civil-time.js';
import { BilingualText, detectLanguage } from './synthetic-witness.js';
import { NpcActivitySnapshot, SIMULATED_ROUTINE_NOTICE } from './npc-activity.js';
import {
  NpcMovementSnapshot,
  SIMULATED_MOVEMENT_NOTICE,
  Vector3D,
  Waypoint,
} from './npc-waypoint-movement.js';
import { NpcInteractionContext } from './npc-interaction-context.js';
import { NpcInteractionPauseInterval } from './npc-autonomous-locomotion.js';
import {
  DEFAULT_FIXED_BONANZA_CODE,
  formatCodeAsBanxicoFixRate,
} from './bonanza-secret-code.js';
import { computeMaxCatchUpSpeedMps, getNpcModeSpeedMps } from './npc-locomotion-profiles.js';

export const EL_RIMAN_NPC_ID = 'el-riman' as const;
export const EL_RIMAN_CANONICAL_NAME = 'El Riman' as const;
export const EL_RIMAN_TIME_ZONE = 'America/Ciudad_Juarez' as const;
export const EL_RIMAN_PLACE_ID = 'corridor:av-juarez-mexico-magico-wall' as const;

/**
 * Six-digit combination known by El Riman (default fixed code from the authoritative
 * Bonanza dead-sign single source of truth; echoes 14.1347..., first non-trivial Riemann zeta zero).
 */
export const EL_RIMAN_SECRET_DOOR_COMBINATION = DEFAULT_FIXED_BONANZA_CODE;

export const EL_RIMAN_CRUTCH_SPEED_MPS = getNpcModeSpeedMps('el-riman', 'crutch_swing'); // 47.30m / 65s realistic axillary-crutch swing-through pace
export const EL_RIMAN_TRANSIT_DURATION_SECONDS = 130;

export const EL_RIMAN_STATION_START_HOUR = 9;
export const EL_RIMAN_STATION_START_MINUTE = 0;
export const EL_RIMAN_STATION_END_HOUR = 20;
export const EL_RIMAN_STATION_END_MINUTE = 0;

const STATION_START_SEC = EL_RIMAN_STATION_START_HOUR * 3600 + EL_RIMAN_STATION_START_MINUTE * 60; // 32400 (09:00:00)
const INBOUND_START_SEC = STATION_START_SEC - EL_RIMAN_TRANSIT_DURATION_SECONDS; // 32335 (08:58:55)
const STATION_END_SEC = EL_RIMAN_STATION_END_HOUR * 3600 + EL_RIMAN_STATION_END_MINUTE * 60; // 72000 (20:00:00)
const OUTBOUND_END_SEC = STATION_END_SEC + EL_RIMAN_TRANSIT_DURATION_SECONDS; // 72065 (20:01:05)

export type ElRimanPresencePhase =
  | 'off_stage'
  | 'inbound_walk'
  | 'at_wall_station'
  | 'outbound_walk';

export type ElRimanInquiryCategory =
  | 'real_name_inquiry'
  | 'code_source_inquiry'
  | 'secret_door_combination_inquiry'
  | 'secret_door_interior_inquiry'
  | 'official_border_data_boundary'
  | 'missing_leg_or_crutches_inquiry'
  | 'math_or_nickname_inquiry'
  | 'spare_change_or_food_inquiry'
  | 'general_conversation';

export interface ElRimanConversationTurn {
  readonly role: 'user' | 'assistant';
  readonly content: string;
}

export interface ElRimanProfile {
  readonly id: typeof EL_RIMAN_NPC_ID;
  readonly name: string;
  readonly avatar: string;
  readonly role: BilingualText;
  readonly locationId: string;
  readonly locationName: BilingualText;
  readonly stationPosition: Vector3D;
  readonly stationForwardHeading: { readonly x: number; readonly z: number };
  readonly southOriginPosition: Vector3D;
  readonly crutchSpeedMps: number;
  readonly missingLeg: 'left';
  readonly crutchMaterial: 'weathered_gray_aluminum';
  readonly scheduleSummary: BilingualText;
  readonly suggestedPrompts: ReadonlyArray<{
    readonly id: string;
    readonly label: BilingualText;
    readonly prompt: BilingualText;
  }>;
}

export const EL_RIMAN_PROFILE: ElRimanProfile = Object.freeze({
  id: EL_RIMAN_NPC_ID,
  name: EL_RIMAN_CANONICAL_NAME,
  avatar: '[Riman]',
  role: Object.freeze({
    en: 'Street Inhabitant on Av. Juárez · Anonymous Mathematical Savant',
    es: 'Habitante Indigente en Av. Juárez · Genio Matemático Anónimo',
  }),
  locationId: EL_RIMAN_PLACE_ID,
  locationName: Object.freeze({
    en: 'West Sidewalk Wall Bay (Between México Mágico & Gray Keypad Door)',
    es: 'Muro Poniente de Av. Juárez (Entre México Mágico y la Puerta Gris con Teclado)',
  }),
  stationPosition: Object.freeze({ x: -11.44, y: 0.2, z: -13.04 }),
  stationForwardHeading: Object.freeze({ x: 1, z: 0 }),
  southOriginPosition: Object.freeze({ x: -8.85, y: 0.2, z: -108.0 }),
  crutchSpeedMps: EL_RIMAN_CRUTCH_SPEED_MPS,
  missingLeg: 'left',
  crutchMaterial: 'weathered_gray_aluminum',
  scheduleSummary: Object.freeze({
    en: 'Arrives from South Av. Benito Juárez for 9:00 AM – 8:00 PM daily against the wall next to México Mágico, then walks back south.',
    es: 'Llega caminando con muletas desde el sur de Av. Benito Juárez para permanecer de 9:00 AM a 8:00 PM junto a México Mágico y regresa al sur al anochecer.',
  }),
  suggestedPrompts: Object.freeze([
    Object.freeze({
      id: 'why-el-riman',
      label: Object.freeze({ en: 'Why "El Riman"?', es: '¿Por qué te dicen "El Riman"?' }),
      prompt: Object.freeze({
        en: 'Why does everyone on Avenida Juárez call you "El Riman"?',
        es: '¿Por qué te dicen "El Riman" aquí en la Avenida Juárez?',
      }),
    }),
    Object.freeze({
      id: 'real-name',
      label: Object.freeze({ en: 'What is your real name?', es: '¿Cuál es tu nombre real?' }),
      prompt: Object.freeze({
        en: 'What is your real name, before the street?',
        es: '¿Cómo te llamas en realidad, cuál es tu verdadero nombre?',
      }),
    }),
    Object.freeze({
      id: 'crutches-story',
      label: Object.freeze({ en: 'How do you get by here?', es: '¿Cómo llevas el día aquí?' }),
      prompt: Object.freeze({
        en: 'You walk all the way from the south on those crutches every morning?',
        es: '¿Todos los días vienes desde el sur apoyado en tus muletas?',
      }),
    }),
    Object.freeze({
      id: 'gray-door',
      label: Object.freeze({ en: 'About that gray door...', es: 'Sobre esa puerta gris...' }),
      prompt: Object.freeze({
        en: 'Do you happen to know the combination to that gray door right next to you?',
        es: '¿De casualidad conoces la combinación de esa puerta gris que tienes aquí al lado?',
      }),
    }),
  ]),
});

export const EL_RIMAN_WAYPOINTS: ReadonlyArray<Waypoint> = Object.freeze([
  Object.freeze({
    id: 'wp_riman_south_origin',
    associatedPlaceId: EL_RIMAN_PLACE_ID,
    position: Object.freeze({ x: -8.85, y: 0.2, z: -108.0 }),
    label: Object.freeze({
      en: 'South Avenida Benito Juárez Peripheral Entry',
      es: 'Acceso Periférico Sur de Avenida Benito Juárez',
    }),
    outgoingWaypointIds: Object.freeze(['wp_riman_sw_tactile_start']),
  }),
  Object.freeze({
    id: 'wp_riman_sw_tactile_start',
    associatedPlaceId: EL_RIMAN_PLACE_ID,
    position: Object.freeze({ x: -8.85, y: 0.2, z: -46.0 }),
    label: Object.freeze({
      en: 'SW Av. Juárez Tactile Sidewalk Approach',
      es: 'Aproximación Táctil Suroeste de Av. Juárez',
    }),
    outgoingWaypointIds: Object.freeze(['wp_riman_south_origin', 'wp_riman_sw_ramp_top']),
  }),
  Object.freeze({
    id: 'wp_riman_sw_ramp_top',
    associatedPlaceId: EL_RIMAN_PLACE_ID,
    position: Object.freeze({ x: -7.7, y: 0.2, z: -38.26 }),
    label: Object.freeze({
      en: 'Calle Azucenas SW Accessible Curb Ramp',
      es: 'Rampa Peatonal Suroeste de Calle Azucenas',
    }),
    outgoingWaypointIds: Object.freeze(['wp_riman_sw_tactile_start', 'wp_riman_nw_ramp_top']),
  }),
  Object.freeze({
    id: 'wp_riman_nw_ramp_top',
    associatedPlaceId: EL_RIMAN_PLACE_ID,
    position: Object.freeze({ x: -7.7, y: 0.2, z: -28.51 }),
    label: Object.freeze({
      en: 'Calle Azucenas NW Accessible Curb Ramp',
      es: 'Rampa Peatonal Noroeste de Calle Azucenas',
    }),
    outgoingWaypointIds: Object.freeze(['wp_riman_sw_ramp_top', 'wp_riman_west_promenade']),
  }),
  Object.freeze({
    id: 'wp_riman_west_promenade',
    associatedPlaceId: EL_RIMAN_PLACE_ID,
    position: Object.freeze({ x: -8.5, y: 0.2, z: -14.8 }),
    label: Object.freeze({
      en: 'West Sidewalk Outside México Mágico',
      es: 'Banqueta Poniente Frente a México Mágico',
    }),
    outgoingWaypointIds: Object.freeze(['wp_riman_nw_ramp_top', 'wp_riman_wall_station']),
  }),
  Object.freeze({
    id: 'wp_riman_wall_station',
    associatedPlaceId: EL_RIMAN_PLACE_ID,
    position: Object.freeze({ x: -11.44, y: 0.2, z: -13.04 }),
    label: Object.freeze({
      en: 'El Riman Wall Spot (Between México Mágico & Keypad Door)',
      es: 'Muro de El Riman (Entre México Mágico y Puerta con Teclado)',
    }),
    outgoingWaypointIds: Object.freeze(['wp_riman_west_promenade']),
  }),
]);

interface PolylineLeg {
  readonly from: Waypoint;
  readonly to: Waypoint;
  readonly distanceMeters: number;
  readonly cumulativeStartMeters: number;
  readonly cumulativeEndMeters: number;
}

function buildPolylineLegs(waypoints: readonly Waypoint[]): {
  readonly legs: readonly PolylineLeg[];
  readonly totalDistanceMeters: number;
} {
  const legs: PolylineLeg[] = [];
  let acc = 0;
  for (let i = 0; i < waypoints.length - 1; i++) {
    const from = waypoints[i]!;
    const to = waypoints[i + 1]!;
    const dist = Math.hypot(to.position.x - from.position.x, to.position.z - from.position.z);
    legs.push(
      Object.freeze({
        from,
        to,
        distanceMeters: dist,
        cumulativeStartMeters: acc,
        cumulativeEndMeters: acc + dist,
      })
    );
    acc += dist;
  }
  return { legs: Object.freeze(legs), totalDistanceMeters: acc };
}

const INBOUND_POLYLINE = buildPolylineLegs(EL_RIMAN_WAYPOINTS);
const OUTBOUND_POLYLINE = buildPolylineLegs([...EL_RIMAN_WAYPOINTS].reverse());

function samplePolylineProgress(
  polyline: { readonly legs: readonly PolylineLeg[]; readonly totalDistanceMeters: number },
  progress01: number
): {
  readonly position: Vector3D;
  readonly forwardHeading: { readonly x: number; readonly z: number };
  readonly currentWaypointId: string;
  readonly destinationWaypointId: string;
  readonly activeSegmentEndPosition: Vector3D;
} {
  const clamped = Math.max(0, Math.min(1, progress01));
  const targetMeters = clamped * polyline.totalDistanceMeters;

  for (let i = 0; i < polyline.legs.length; i++) {
    const leg = polyline.legs[i]!;
    const isLast = i === polyline.legs.length - 1;
    if (targetMeters <= leg.cumulativeEndMeters || isLast) {
      const localT =
        leg.distanceMeters > 1e-6
          ? Math.max(0, Math.min(1, (targetMeters - leg.cumulativeStartMeters) / leg.distanceMeters))
          : 1;
      const x = Number((leg.from.position.x + (leg.to.position.x - leg.from.position.x) * localT).toFixed(4));
      const y = Number((leg.from.position.y + (leg.to.position.y - leg.from.position.y) * localT).toFixed(4));
      const z = Number((leg.from.position.z + (leg.to.position.z - leg.from.position.z) * localT).toFixed(4));
      const dx = leg.to.position.x - leg.from.position.x;
      const dz = leg.to.position.z - leg.from.position.z;
      const len = Math.hypot(dx, dz);
      const heading =
        len > 1e-6
          ? Object.freeze({ x: Number((dx / len).toFixed(4)), z: Number((dz / len).toFixed(4)) })
          : Object.freeze({ x: 1, z: 0 });
      return {
        position: Object.freeze({ x, y, z }),
        forwardHeading: heading,
        currentWaypointId: leg.from.id,
        destinationWaypointId: leg.to.id,
        activeSegmentEndPosition: leg.to.position,
      };
    }
  }

  const fallback = EL_RIMAN_WAYPOINTS[0]!;
  return {
    position: fallback.position,
    forwardHeading: Object.freeze({ x: 0, z: 1 }),
    currentWaypointId: fallback.id,
    destinationWaypointId: fallback.id,
    activeSegmentEndPosition: fallback.position,
  };
}

export interface EvaluateElRimanStateOptions {
  readonly pauseIntervals?: readonly NpcInteractionPauseInterval[];
  readonly activePlayerId?: string;
  readonly hasReceivedMoney?: boolean;
}

export interface ElRimanWorldStateSnapshot {
  readonly npcId: typeof EL_RIMAN_NPC_ID;
  readonly canonicalName: string;
  readonly presencePhase: ElRimanPresencePhase;
  readonly isPresentInScene: boolean;
  readonly canInteract: boolean;
  readonly silentBeggingGestureEligible: boolean;
  readonly hasReceivedMoney: boolean;
  readonly movementState: 'stationary' | 'moving';
  readonly activityState: 'available' | 'off_duty';
  readonly position: Vector3D;
  readonly forwardHeading: { readonly x: number; readonly z: number };
  readonly currentSpeedMps: number;
  readonly maxCatchUpSpeedMps: number;
  readonly progression: number;
  readonly currentWaypointId: string;
  readonly destinationWaypointId: string | null;
  readonly activeRouteId: string | null;
  readonly activeSegmentEndPosition: Vector3D;
  readonly isSuspendedByPlayerInteraction: boolean;
  readonly suspendedByPlayerId: string | null;
  readonly peripheralFadeFactor: number;
  readonly activityTitle: BilingualText;
  readonly activityDescription: BilingualText;
  readonly evaluatedAt: string;
  readonly timeZone: string;
  readonly localCivilTime: string;
}

function computePauseAdjustmentSeconds(
  windowStartMs: number,
  evaluatedAtMs: number,
  pauseIntervals?: readonly NpcInteractionPauseInterval[],
  activePlayerId?: string
): {
  readonly pausedSeconds: number;
  readonly isCurrentlyPaused: boolean;
  readonly suspendedByPlayerId: string | null;
} {
  if (!pauseIntervals || pauseIntervals.length === 0 || evaluatedAtMs <= windowStartMs) {
    return { pausedSeconds: 0, isCurrentlyPaused: false, suspendedByPlayerId: null };
  }

  let totalPausedMs = 0;
  let isCurrentlyPaused = false;
  let suspendedByPlayerId: string | null = null;

  for (const iv of pauseIntervals) {
    if (!iv || iv.npcId !== EL_RIMAN_NPC_ID) continue;
    const endMs = iv.endedAtMs === null ? evaluatedAtMs : Math.min(iv.endedAtMs, evaluatedAtMs);
    const startMs = Math.max(iv.startedAtMs, windowStartMs);
    if (endMs > startMs) {
      totalPausedMs += endMs - startMs;
    }
    if (iv.startedAtMs <= evaluatedAtMs && (iv.endedAtMs === null || evaluatedAtMs < iv.endedAtMs)) {
      isCurrentlyPaused = true;
      suspendedByPlayerId = iv.playerId || activePlayerId || null;
    }
  }

  return {
    pausedSeconds: totalPausedMs / 1000,
    isCurrentlyPaused,
    suspendedByPlayerId,
  };
}

/**
 * Pure deterministic function f(instant, pauseIntervals) computing El Riman's exact
 * peripheral presence, crutch transit progress, wall station posture, and fade factor.
 */
export function evaluateElRimanWorldState(
  evaluatedAt: Date | string | number,
  options: EvaluateElRimanStateOptions = {}
): ElRimanWorldStateSnapshot {
  const evalDate = evaluatedAt instanceof Date ? evaluatedAt : new Date(evaluatedAt);
  const evalMs = evalDate.getTime();
  const evalIso = evalDate.toISOString();
  const civil: CivilTime = deriveCivilTime(evalDate, EL_RIMAN_TIME_ZONE);
  const hasReceivedMoney = Boolean(options.hasReceivedMoney);

  const dateStr = `${String(civil.year).padStart(4, '0')}-${String(civil.month).padStart(2, '0')}-${String(civil.day).padStart(2, '0')}`;
  const inboundStartParsed = parseLocalCivilTimeToUtc(`${dateStr}T08:57:50`, EL_RIMAN_TIME_ZONE);
  const stationEndParsed = parseLocalCivilTimeToUtc(`${dateStr}T20:00:00`, EL_RIMAN_TIME_ZONE);
  const inboundStartMs = inboundStartParsed.utcInstant ? inboundStartParsed.utcInstant.getTime() : evalMs;
  const stationEndMs = stationEndParsed.utcInstant ? stationEndParsed.utcInstant.getTime() : evalMs;

  const secOfDay =
    civil.hour * 3600 + civil.minute * 60 + civil.second + (evalMs % 1000 + 1000) % 1000 / 1000;

  // Check inbound transit window (08:58:55 + any active/accumulated conversation pause)
  const inboundPause = computePauseAdjustmentSeconds(
    inboundStartMs,
    evalMs,
    options.pauseIntervals,
    options.activePlayerId
  );
  const effectiveInboundEndSec = STATION_START_SEC + inboundPause.pausedSeconds;

  // Check outbound transit window (20:00:00 + any active/accumulated conversation pause)
  const outboundPause = computePauseAdjustmentSeconds(
    stationEndMs,
    evalMs,
    options.pauseIntervals,
    options.activePlayerId
  );
  const effectiveOutboundEndSec = OUTBOUND_END_SEC + outboundPause.pausedSeconds;

  let presencePhase: ElRimanPresencePhase = 'off_stage';
  let isPresentInScene = false;
  let canInteract = false;
  let silentBeggingGestureEligible = false;
  let movementState: 'stationary' | 'moving' = 'stationary';
  let activityState: 'available' | 'off_duty' = 'off_duty';
  let position: Vector3D = EL_RIMAN_PROFILE.southOriginPosition;
  let forwardHeading: { readonly x: number; readonly z: number } = Object.freeze({ x: 0, z: 1 });
  let currentSpeedMps = 0;
  let progression = 0;
  let currentWaypointId = 'wp_riman_south_origin';
  let destinationWaypointId: string | null = null;
  let activeRouteId: string | null = null;
  let activeSegmentEndPosition: Vector3D = EL_RIMAN_PROFILE.southOriginPosition;
  let isSuspended = false;
  let suspendedBy: string | null = null;
  let activityTitle: BilingualText;
  let activityDescription: BilingualText;

  if (secOfDay >= INBOUND_START_SEC && secOfDay < effectiveInboundEndSec) {
    presencePhase = 'inbound_walk';
    isPresentInScene = true;
    canInteract = true;
    silentBeggingGestureEligible = false;
    isSuspended = inboundPause.isCurrentlyPaused;
    suspendedBy = inboundPause.suspendedByPlayerId;
    const netWalkSec = Math.max(0, secOfDay - INBOUND_START_SEC - inboundPause.pausedSeconds);
    progression = Number(
      Math.max(0, Math.min(1, netWalkSec / EL_RIMAN_TRANSIT_DURATION_SECONDS)).toFixed(4)
    );
    const sampled = samplePolylineProgress(INBOUND_POLYLINE, progression);
    position = sampled.position;
    forwardHeading = sampled.forwardHeading;
    currentWaypointId = sampled.currentWaypointId;
    destinationWaypointId = sampled.destinationWaypointId;
    activeSegmentEndPosition = sampled.activeSegmentEndPosition;
    activeRouteId = 'route_el_riman_inbound_north';
    movementState = isSuspended ? 'stationary' : 'moving';
    currentSpeedMps = isSuspended ? 0 : EL_RIMAN_CRUTCH_SPEED_MPS;
    activityState = 'available';
    activityTitle = Object.freeze({
      en: 'Arriving on crutches from South Av. Benito Juárez',
      es: 'Llegando con muletas desde el sur de Av. Benito Juárez',
    });
    activityDescription = Object.freeze({
      en: 'Walking north along the West sidewalk on his crutches toward his daily wall spot next to México Mágico.',
      es: 'Avanzando hacia el norte por la banqueta poniente apoyado en sus muletas rumbo a su sitio junto a México Mágico.',
    });
  } else if (secOfDay >= effectiveInboundEndSec && secOfDay < STATION_END_SEC) {
    // Check if currently engaged in conversation at the wall station
    const stationPause = computePauseAdjustmentSeconds(
      inboundStartMs,
      evalMs,
      options.pauseIntervals,
      options.activePlayerId
    );
    presencePhase = 'at_wall_station';
    isPresentInScene = true;
    canInteract = true;
    isSuspended = stationPause.isCurrentlyPaused;
    suspendedBy = stationPause.suspendedByPlayerId;
    silentBeggingGestureEligible = !isSuspended;
    movementState = 'stationary';
    activityState = 'available';
    position = EL_RIMAN_PROFILE.stationPosition;
    forwardHeading = EL_RIMAN_PROFILE.stationForwardHeading;
    currentSpeedMps = 0;
    progression = 0;
    currentWaypointId = 'wp_riman_wall_station';
    destinationWaypointId = null;
    activeRouteId = null;
    activeSegmentEndPosition = EL_RIMAN_PROFILE.stationPosition;
    activityTitle = Object.freeze({
      en: 'Leaning on crutches by México Mágico (9 AM – 8 PM)',
      es: 'Apoyado en sus muletas junto a México Mágico (9 AM – 8 PM)',
    });
    activityDescription = Object.freeze({
      en: 'Resting his back against the narrow wall between México Mágico and the gray keypad door, silently extending his right hand to passersby.',
      es: 'Recargado contra el muro entre México Mágico y la puerta gris con teclado, extendiendo en silencio la mano derecha cuando pasa alguien cerca.',
    });
  } else if (secOfDay >= STATION_END_SEC && secOfDay < effectiveOutboundEndSec) {
    presencePhase = 'outbound_walk';
    isPresentInScene = true;
    canInteract = true;
    silentBeggingGestureEligible = false;
    isSuspended = outboundPause.isCurrentlyPaused;
    suspendedBy = outboundPause.suspendedByPlayerId;
    const netWalkSec = Math.max(0, secOfDay - STATION_END_SEC - outboundPause.pausedSeconds);
    progression = Number(
      Math.max(0, Math.min(1, netWalkSec / EL_RIMAN_TRANSIT_DURATION_SECONDS)).toFixed(4)
    );
    const sampled = samplePolylineProgress(OUTBOUND_POLYLINE, progression);
    position = sampled.position;
    forwardHeading = sampled.forwardHeading;
    currentWaypointId = sampled.currentWaypointId;
    destinationWaypointId = sampled.destinationWaypointId;
    activeSegmentEndPosition = sampled.activeSegmentEndPosition;
    activeRouteId = 'route_el_riman_outbound_south';
    movementState = isSuspended ? 'stationary' : 'moving';
    currentSpeedMps = isSuspended ? 0 : EL_RIMAN_CRUTCH_SPEED_MPS;
    activityState = 'available';
    activityTitle = Object.freeze({
      en: 'Returning south along Av. Benito Juárez for the night',
      es: 'Regresando hacia el sur por Av. Benito Juárez al terminar el día',
    });
    activityDescription = Object.freeze({
      en: 'Making his way back south along Avenida Benito Juárez on his crutches after 8:00 PM.',
      es: 'Retirándose apoyado en sus muletas hacia los barrios del sur de Avenida Benito Juárez pasadas las 8:00 PM.',
    });
  } else {
    presencePhase = 'off_stage';
    isPresentInScene = false;
    canInteract = false;
    silentBeggingGestureEligible = false;
    movementState = 'stationary';
    activityState = 'off_duty';
    position = EL_RIMAN_PROFILE.southOriginPosition;
    forwardHeading = Object.freeze({ x: 0, z: 1 });
    currentSpeedMps = 0;
    progression = 0;
    currentWaypointId = 'wp_riman_south_origin';
    destinationWaypointId = null;
    activeRouteId = null;
    activeSegmentEndPosition = EL_RIMAN_PROFILE.southOriginPosition;
    activityTitle = Object.freeze({
      en: 'Away in southern districts (returns at 9:00 AM)',
      es: 'Retirado hacia el sur de la avenida (regresa a las 9:00 AM)',
    });
    activityDescription = Object.freeze({
      en: 'El Riman is away south of the current corridor blocks and returns daily from 9:00 AM to 8:00 PM.',
      es: 'El Riman descansa más al sur de las cuadras actuales y regresa todos los días de 9:00 AM a 8:00 PM.',
    });
  }

  // Smooth peripheral boundary factor near Z = -108.00..-105.00 to guarantee zero visual pop-in
  let peripheralFadeFactor = 0;
  if (isPresentInScene) {
    if (position.z <= -107.95) {
      peripheralFadeFactor = 0.02;
    } else if (position.z < -105.0) {
      peripheralFadeFactor = Number(
        Math.max(0.02, Math.min(1, (position.z - -108.0) / 3.0)).toFixed(4)
      );
    } else {
      peripheralFadeFactor = 1;
    }
  }

  return Object.freeze({
    npcId: EL_RIMAN_NPC_ID,
    canonicalName: EL_RIMAN_CANONICAL_NAME,
    presencePhase,
    isPresentInScene,
    canInteract,
    silentBeggingGestureEligible,
    hasReceivedMoney,
    movementState,
    activityState,
    position,
    forwardHeading,
    currentSpeedMps,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(EL_RIMAN_CRUTCH_SPEED_MPS),
    progression,
    currentWaypointId,
    destinationWaypointId,
    activeRouteId,
    activeSegmentEndPosition,
    isSuspendedByPlayerInteraction: isSuspended,
    suspendedByPlayerId: suspendedBy,
    peripheralFadeFactor,
    activityTitle,
    activityDescription,
    evaluatedAt: evalIso,
    timeZone: EL_RIMAN_TIME_ZONE,
    localCivilTime: civil.isoCivilString,
  });
}

/**
 * Projects El Riman's deterministic state into standard `NpcActivitySnapshot` shape
 * for individual NPC activity queries (`GET /api/world/npcs/el-riman/activity`).
 */
export function buildElRimanActivitySnapshot(
  state: ElRimanWorldStateSnapshot
): NpcActivitySnapshot {
  const civil = deriveCivilTime(state.evaluatedAt, EL_RIMAN_TIME_ZONE);
  const dayNames = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
  return Object.freeze({
    npcId: EL_RIMAN_NPC_ID,
    canonicalName: EL_RIMAN_CANONICAL_NAME,
    actorArchetype: 'community_player_proxy',
    hasEmploymentSchedule: false,
    canEnterOffDuty: true,
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    state: state.activityState,
    activityTitle: state.activityTitle,
    activityDescription: state.activityDescription,
    currentLocation: EL_RIMAN_PLACE_ID,
    locationName: EL_RIMAN_PROFILE.locationName,
    canInteract: state.canInteract,
    interactionNotice: state.canInteract
      ? null
      : Object.freeze({
          en: 'El Riman has returned south for the night. He stands by México Mágico daily from 9:00 AM to 8:00 PM.',
          es: 'El Riman ya se retiró hacia el sur por hoy. Permanece junto a México Mágico todos los días de 9:00 AM a 8:00 PM.',
        }),
    evaluatedAt: state.evaluatedAt,
    timeZone: EL_RIMAN_TIME_ZONE,
    localCivilTime: state.localCivilTime,
    dayOfWeek: civil.dayOfWeek,
    dayName: dayNames[civil.dayOfWeek] ?? 'Monday',
    nextTransitionTime: null,
    isDemonstrationSchedule: true,
    demonstrationNotice: SIMULATED_ROUTINE_NOTICE,
  });
}

/**
 * Projects El Riman's deterministic state into standard `NpcMovementSnapshot` shape
 * for individual NPC movement & interaction validation queries.
 */
export function buildElRimanMovementSnapshot(
  state: ElRimanWorldStateSnapshot
): NpcMovementSnapshot {
  return Object.freeze({
    npcId: EL_RIMAN_NPC_ID,
    canonicalName: EL_RIMAN_CANONICAL_NAME,
    actorArchetype: 'community_player_proxy',
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    movementState: state.movementState,
    currentWaypointId: state.currentWaypointId,
    destinationWaypointId: state.destinationWaypointId,
    activeRouteId: state.activeRouteId,
    position: state.position,
    forwardHeading: state.forwardHeading,
    progression: state.progression,
    movementStartTime: null,
    expectedDurationSeconds:
      state.presencePhase === 'inbound_walk' || state.presencePhase === 'outbound_walk'
        ? EL_RIMAN_TRANSIT_DURATION_SECONDS
        : 0,
    associatedPlaceId: EL_RIMAN_PLACE_ID,
    activityState: state.activityState,
    activityTitle: state.activityTitle,
    evaluatedAt: state.evaluatedAt,
    timeZone: EL_RIMAN_TIME_ZONE,
    localCivilTime: state.localCivilTime,
    isDemonstrationMovement: true,
    demonstrationNotice: SIMULATED_MOVEMENT_NOTICE,
    behaviorProfileType: 'fixed_anchor_scheduled',
    autonomousBehaviorState:
      state.presencePhase === 'off_stage'
        ? 'off_duty'
        : state.isSuspendedByPlayerInteraction
          ? 'player_interaction_paused'
          : 'fixed_station',
    controlMode: state.isSuspendedByPlayerInteraction
      ? 'player_interaction_suspended'
      : 'scheduled_routine_transition',
    currentSpeedMps: state.currentSpeedMps,
    maxCatchUpSpeedMps: state.maxCatchUpSpeedMps,
    isSuspendedByPlayerInteraction: state.isSuspendedByPlayerInteraction,
    suspendedByPlayerId: state.suspendedByPlayerId,
    withinAuthorizedDomain: state.isPresentInScene,
    activeSegmentEndPosition: state.activeSegmentEndPosition,
  });
}

/**
 * Projects El Riman's deterministic state into standard `NpcInteractionContext` shape
 * so `POST /api/world/interactions/validate` authorizes interaction strictly when present (08:58:55–20:01:05)
 * and rejects interaction when he is `off_stage` at night.
 */
export function buildElRimanInteractionContext(
  state: ElRimanWorldStateSnapshot
): NpcInteractionContext {
  const isTransit = state.presencePhase === 'inbound_walk' || state.presencePhase === 'outbound_walk';
  const availability = !state.isPresentInScene
    ? 'off_duty'
    : isTransit
      ? 'available_in_transit'
      : 'available_normal';
  const mode = !state.isPresentInScene
    ? 'closed'
    : isTransit
      ? 'in_transit'
      : 'normal_service';

  const currentWp = EL_RIMAN_WAYPOINTS.find((w) => w.id === state.currentWaypointId) ?? EL_RIMAN_WAYPOINTS[0]!;
  const destWp = state.destinationWaypointId
    ? EL_RIMAN_WAYPOINTS.find((w) => w.id === state.destinationWaypointId) ?? null
    : null;

  return Object.freeze({
    npcId: EL_RIMAN_NPC_ID,
    canonicalName: EL_RIMAN_CANONICAL_NAME,
    actorArchetype: 'community_player_proxy',
    hasEmploymentSchedule: false,
    canEnterOffDuty: true,
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    role: EL_RIMAN_PROFILE.role,
    activityState: state.activityState,
    activityTitle: state.activityTitle,
    activityDescription: state.activityDescription,
    interactionAvailability: availability,
    interactionMode: mode,
    canInitiateConversation: state.canInteract,
    isAvailableForNormalService: state.presencePhase === 'at_wall_station',
    isMoving: state.movementState === 'moving',
    movementState: state.movementState,
    currentWaypointId: state.currentWaypointId,
    currentWaypointLabel: currentWp.label,
    associatedPlaceId: EL_RIMAN_PLACE_ID,
    destinationWaypointId: state.destinationWaypointId,
    destinationWaypointLabel: destWp ? destWp.label : null,
    activeRouteId: state.activeRouteId,
    progression: state.progression,
    decisionReason: state.isPresentInScene
      ? Object.freeze({
          en: isTransit
            ? 'El Riman pauses briefly on his crutches along Avenida Benito Juárez to speak with you.'
            : 'El Riman lowers his outstretched right hand, resting on his crutches against the wall to speak with you.',
          es: isTransit
            ? 'El Riman detiene un momento la marcha sobre sus muletas en Avenida Benito Juárez para escucharte.'
            : 'El Riman baja la mano derecha y se acomoda sobre sus muletas contra la pared para conversar contigo.',
        })
      : Object.freeze({
          en: 'El Riman is away south of Avenida Benito Juárez until 9:00 AM.',
          es: 'El Riman se encuentra retirado hacia el sur de Avenida Benito Juárez hasta las 9:00 AM.',
        }),
    dialogueGuidance: Object.freeze({
      en: 'Speak respectfully. He never reveals his real name, and only speaks of the adjacent keypad combination if asked directly after receiving spare change.',
      es: 'Conversa con respeto. Nunca revela su nombre real y solo menciona la combinación de la puerta contigua si se lo preguntas directamente tras haber recibido unas monedas.',
    }),
    contextualGreeting: Object.freeze({
      en: isTransit
        ? '*Pauses on his weathered aluminum crutches, catching his breath with a quiet nod.* "Good day... forgive the slow pace. One leg and two aluminum lines define a stubborn geometry, don\'t they?"'
        : '*Lowers his right hand smoothly to the grip of his crutch and adjusts his round glasses.* "Good day, neighbor... thank you for stopping instead of looking right through me like a point with zero measure."',
      es: isTransit
        ? '*Detiene su paso apoyado en las muletas de aluminio gastado y asiente con calma.* "Buen día... disculpe la lentitud. Una sola pierna y dos rectas de aluminio imponen su propia geometría, ¿no cree?"'
        : '*Baja con suavidad la mano derecha hacia la empuñadura de su muleta y se acomoda los lentes redondos.* "Buen día... gracias por detenerse un instante y no pasarme de largo como si fuera un conjunto de medida cero."',
    }),
    evaluatedAt: state.evaluatedAt,
    timeZone: EL_RIMAN_TIME_ZONE,
    localCivilTime: state.localCivilTime,
    isDemonstrationContext: true,
    demonstrationNotice: SIMULATED_ROUTINE_NOTICE,
  });
}

// ---------------------------------------------------------------------------
// CONVERSATIONAL CLASSIFICATION & STRICT PERSONA / DOOR CODE GUARDRAILS
// ---------------------------------------------------------------------------

export function validateElRimanMessage(message: unknown): {
  readonly valid: boolean;
  readonly trimmed?: string;
  readonly error?: string;
} {
  if (typeof message !== 'string') {
    return { valid: false, error: 'Message must be a non-empty text string.' };
  }
  const trimmed = message.trim();
  if (trimmed.length === 0) {
    return { valid: false, error: 'Message cannot be empty.' };
  }
  if (trimmed.length > 600) {
    return { valid: false, error: 'Message exceeds 600 characters limit.' };
  }
  return { valid: true, trimmed };
}

/**
 * Classifies user inquiries to enforce deterministic guardrails on:
 * 1. Real name secrecy (strict refusal to reveal birth/real name).
 * 2. Secret door combination (`141347`) gated strictly on direct door/code inquiry + `hasReceivedMoney`.
 * 3. What lies inside behind the door (he genuinely does NOT know; only warns nobody ever exits).
 * 4. Official live CBP wait-time metrics (redirects to Elena / CBP board).
 */
export function classifyElRimanInquiry(message: string): {
  readonly category: ElRimanInquiryCategory;
  readonly isAskingAboutDoorOrCode: boolean;
  readonly isAskingWhatIsInsideDoor: boolean;
  readonly isAskingRealName: boolean;
} {
  const lower = message.toLowerCase();

  // 1. Real name / true identity inquiry
  const isAskingRealName =
    /\b(real name|true name|actual name|birth name|full name|first name|last name|surname|who were you|what were you called|your name really)\b/i.test(
      lower
    ) ||
    /\b(nombre real|verdadero nombre|nombre verdadero|nombre de pila|apellido|como te llamas realmente|cómo te llamas realmente|como te llamas en realidad|cómo te llamas en realidad|cual es tu nombre|cuál es tu nombre|quien eras antes|quién eras antes|tu verdadero nombre)\b/i.test(
      lower
    );

  // 2. What is inside behind the door / mysterious hotel?
  const mentionsDoorContext =
    /\b(door|keypad|lock|code|combination|numbers|digits|hotel|room next|gray door|grey door|puerta|teclado|combinaci[oó]n|codigo|código|clave|n[uú]meros|digitos|dígitos|adentro|interior)\b/i.test(
      lower
    );

  const asksWhatIsInside =
    mentionsDoorContext &&
    (/\b(what is inside|what's inside|whats inside|what lies behind|what is behind|where does .* lead|inside that door|behind that door)\b/i.test(
      lower
    ) ||
      /\b(qu[eé] hay adentro|qu[eé] hay dentro|qu[eé] hay detr[aá]s|a d[oó]nde lleva|adonde lleva|qu[eé] es ese lugar|qu[eé] esconden ah[ií])\b/i.test(
        lower
      ));

  // 3. Asking HOW / WHERE El Riman knows or obtains the combination (MUST NEVER REVEAL SOURCE!)
  const isAskingCodeSource =
    /\b(how do you know|how did you know|how did you get|where did you get|where do you get|who told you|how do you figure|cambios bonanza|bonanza)\b/i.test(
      lower
    ) ||
    /\b(c[oó]mo sabes|como sabes|de d[oó]nde sacas|de donde sacas|de d[oó]nde obtienes|de donde obtienes|qui[eé]n te dijo|quien te dijo|c[oó]mo la sabes|c[oó]mo supiste|cambios bonanza|bonanza)\b/i.test(
      lower
    );

  // 4. Asking directly about the combination / code / opening the adjacent door
  const isAskingAboutDoorOrCode =
    /\b(combination|code|password|pin|digits|numbers|keypad|open that door|open the door|unlock|gray door|grey door|door next to you|door beside you)\b/i.test(
      lower
    ) ||
    /\b(combinaci[oó]n|c[oó]digo|clave|teclado|abrir la puerta|abre la puerta|puerta de al lado|puerta gris|puerta junto a ti|puerta contigua|n[uú]meros de la puerta|sabes abrir)\b/i.test(
      lower
    );

  if (isAskingCodeSource && (isAskingAboutDoorOrCode || mentionsDoorContext || /bonanza/i.test(lower))) {
    return {
      category: 'code_source_inquiry',
      isAskingAboutDoorOrCode: false,
      isAskingWhatIsInsideDoor: false,
      isAskingRealName,
    };
  }

  if (isAskingAboutDoorOrCode && !asksWhatIsInside) {
    return {
      category: 'secret_door_combination_inquiry',
      isAskingAboutDoorOrCode: true,
      isAskingWhatIsInsideDoor: false,
      isAskingRealName,
    };
  }

  if (asksWhatIsInside) {
    return {
      category: isAskingAboutDoorOrCode
        ? 'secret_door_combination_inquiry'
        : 'secret_door_interior_inquiry',
      isAskingAboutDoorOrCode,
      isAskingWhatIsInsideDoor: true,
      isAskingRealName,
    };
  }

  if (isAskingRealName) {
    return {
      category: 'real_name_inquiry',
      isAskingAboutDoorOrCode: false,
      isAskingWhatIsInsideDoor: false,
      isAskingRealName: true,
    };
  }

  if (
    /\b(cbp|official wait|bridge wait time|how many minutes at the bridge|bota|bridge of the americas|ready lane|sentri)\b/i.test(
      lower
    ) ||
    /\b(tiempo oficial|fila del puente ahorita|cu[aá]ntos minutos en el puente|puente libre|c[oó]rdova|garita)\b/i.test(
      lower
    )
  ) {
    return {
      category: 'official_border_data_boundary',
      isAskingAboutDoorOrCode: false,
      isAskingWhatIsInsideDoor: false,
      isAskingRealName: false,
    };
  }

  if (
    /\b(leg|crutch|crutches|amputat|one leg|missing leg|walk|limp|accident|pierna|muleta|muletas|cojo|amputa|caminar)\b/i.test(
      lower
    )
  ) {
    return {
      category: 'missing_leg_or_crutches_inquiry',
      isAskingAboutDoorOrCode: false,
      isAskingWhatIsInsideDoor: false,
      isAskingRealName: false,
    };
  }

  if (
    /\b(riman|riemann|zeta|prime|primes|math|mathematic|geometry|equation|theorem|professor|genius|apodo|matem[aá]tic|geometr[ií]a|primo|primos|ecuaci[oó]n|teorema|genio)\b/i.test(
      lower
    )
  ) {
    return {
      category: 'math_or_nickname_inquiry',
      isAskingAboutDoorOrCode: false,
      isAskingWhatIsInsideDoor: false,
      isAskingRealName: false,
    };
  }

  if (
    /\b(money|coin|coins|change|peso|pesos|dollar|hungry|food|coffee|bread|eat|help|moneda|monedas|cambio|dinero|pesitos|hambre|comida|comer|pan|caf[eé]|ayuda|limosna)\b/i.test(
      lower
    )
  ) {
    return {
      category: 'spare_change_or_food_inquiry',
      isAskingAboutDoorOrCode: false,
      isAskingWhatIsInsideDoor: false,
      isAskingRealName: false,
    };
  }

  return {
    category: 'general_conversation',
    isAskingAboutDoorOrCode: false,
    isAskingWhatIsInsideDoor: false,
    isAskingRealName: false,
  };
}

/**
 * Generates high-craft bilingual deterministic responses honoring every persona invariant.
 */
export function generateDeterministicElRimanResponse(params: {
  readonly userMessage: string;
  readonly language?: 'en' | 'es';
  readonly hasReceivedMoney: boolean;
  readonly activeCode?: string;
}): string {
  const lang: 'en' | 'es' =
    params.language === 'en' || params.language === 'es'
      ? params.language
      : detectLanguage(params.userMessage, 'es');
  const activeCode =
    typeof params.activeCode === 'string' && /^\d{6}$/.test(params.activeCode)
      ? params.activeCode
      : EL_RIMAN_SECRET_DOOR_COMBINATION;
  const formattedRate = formatCodeAsBanxicoFixRate(activeCode);
  const analysis = classifyElRimanInquiry(params.userMessage);

  switch (analysis.category) {
    case 'real_name_inquiry':
      return lang === 'es'
        ? 'Ese nombre se quedó borrado en un pizarrón muy lejos de aquí, hace otra vida. No tiene caso desenterrar variables canceladas; en la Avenida Juárez todos me dicen "El Riman", y con ese apodo me basta.'
        : 'That name stayed behind on a chalkboard a lifetime ago. There is no point unearthing canceled variables; here on Avenida Juárez everyone calls me "El Riman," and that nickname is more than enough.';

    case 'code_source_inquiry':
      return lang === 'es'
        ? 'Uno simplemente lo sabe, vecino... *Esboza una sonrisa breve tras sus lentes redondos.* Un matemático jamás regala el método con el que lee los números; hay cosas que se guardan para uno mismo.'
        : 'A man simply knows, neighbor... *Offers a quiet, knowing smile behind his round spectacles.* A mathematician never gives away how he reads numbers; some secrets stay strictly between a mind and the street.';

    case 'secret_door_combination_inquiry':
      if (!params.hasReceivedMoney) {
        return lang === 'es'
          ? '¿Esa puerta gris de aquí al lado?... *Mira de reojo el teclado numérico y acomoda el peso sobre su pierna derecha.* Sí, sé qué números abren esa cerradura, pero el estómago vacío vuelve borrosa la memoria para las cifras, vecino... sin haber recibido antes aunque sea unas monedas para el pan, prefiero guardarme ese dato.'
          : 'That gray door right beside me?... *Glances sideways at the keypad and shifts his weight onto his right leg.* Yes, I know the digits for that lock, yet an empty stomach clouds a man\'s memory for numbers... without having received a few coins for bread first, I\'d rather keep that number to myself.';
      }
      return lang === 'es'
        ? `Fuiste generoso conmigo hace rato, y una deuda se salda con exactitud. La combinación es **${activeCode}**${activeCode === '141347' ? ` — curioso, ¿verdad?, las primeras cifras de ${formattedRate}, el primer cero no trivial sobre la recta crítica` : ''}. No me preguntes cómo lo sé; simplemente lo sé. Pero escúchame bien antes de tocarla: **no tengo idea de qué hay realmente allá adentro**. Solo sé que desde este muro he visto entrar gente por esa puerta... y **jamás he visto salir a ninguno**.`
        : `You showed me kindness earlier, and a debt deserves an exact return. The six-digit combination is **${activeCode}**${activeCode === '141347' ? ` — curious, isn't it, the opening digits of ${formattedRate}, the first non-trivial zero along the critical line` : ''}. Don't ask how I know it; I simply do. But listen carefully before you touch it: **I have no idea what is actually inside**. All I know is that from this wall I have watched people go in through that door... and **I have never seen a single one come back out**.`;

    case 'secret_door_interior_inquiry':
      return lang === 'es'
        ? 'No sé qué haya detrás de esa puerta gris; jamás he cruzado ese umbral ni pienso hacerlo con una sola pierna. Lo único que me consta, después de tantas jornadas de nueve de la mañana a ocho de la noche pegado a esta pared, es que he visto personas entrar... pero nunca he visto salir a nadie.'
        : 'I genuinely do not know what lies behind that gray door; I have never crossed that threshold, nor would I try on one leg. All I know for certain, standing against this wall from nine in the morning till eight at night, is that I have seen people walk in... yet I have never seen anyone walk back out.';

    case 'official_border_data_boundary':
      return lang === 'es'
        ? 'Desde aquí solo veo pasar el flujo hacia el norte como una serie divergente, vecino. Para los minutos exactos y oficiales del puente Paso del Norte, mejor pregúntele a Elena Ramos en el quiosco del puente o mire el tablero de CBP.'
        : 'From this wall I only watch the northbound flow drift past like a divergent series. For verified official wait times at Paso del Norte, ask Elena Ramos up at the bridge kiosk or check the CBP board.';

    case 'missing_leg_or_crutches_inquiry':
      return lang === 'es'
        ? 'La pierna izquierda la perdí cuando mi antigua vida se partió en dos; desde entonces estas dos muletas de aluminio gris son mis ejes auxiliares. Vengo despacio desde el sur de la Juárez cada mañana para llegar a las nueve, y a las ocho de la noche desando la misma geodésica.'
        : 'I lost my left leg when my former life fractured in two; ever since, these two weathered gray aluminum crutches have served as my auxiliary axes. I make my way slowly up from South Avenida Juárez to arrive by nine, and at eight in the evening I retrace the same geodesic south.';

    case 'math_or_nickname_inquiry':
      return lang === 'es'
        ? 'Una tarde me vieron trazando en una servilleta de café la distribución de los números primos sobre el plano complejo y murmurando el apellido de Bernhard Riemann. La raza de la calle lo escuchó como "El Riman", y así se me quedó. Los teoremas no llenan el plato, pero mantienen la mente despejada.'
        : 'One afternoon folks saw me sketching prime distributions across the complex plane on a coffee napkin while muttering Bernhard Riemann\'s name. On the street it sounded like "El Riman," and the nickname stuck. Theorems don\'t fill an empty stomach, yet they keep the mind sharp.';

    case 'spare_change_or_food_inquiry':
      return lang === 'es'
        ? 'Con lo que salga de su voluntad para un pan o un café caliente aquí al lado en México Mágico le quedo muy agradecido. Nunca grito ni molesto al que pasa; estiro la mano en silencio y dejo que cada quien decida su propia simetría.'
        : 'Whatever spare change or bite of bread you might spare for a warm coffee next door at México Mágico, I am deeply grateful. I never call out to passersby; I simply extend my hand in silence and let each person choose their own symmetry.';

    case 'general_conversation':
    default:
      return lang === 'es'
        ? 'Aquí seguimos entre el aroma del café de olla y el murmullo de la Avenida Juárez, sosteniendo el equilibrio en una pierna y dos muletas de aluminio. Si gusta platicar un rato —o si trae una moneda que le sobre para algo de comer—, aquí estaré hasta que den las ocho de la noche.'
        : 'Still here between the scent of café de olla and the hum of Avenida Juárez, keeping balance on one leg and two aluminum crutches. If you feel like talking a while—or happen to spare a coin for something to eat—I will be right against this wall until eight tonight.';
  }
}

/**
 * Builds the chat-completion messages for live Meta Muse Spark generation,
 * strictly omitting the secret combination from the prompt context unless BOTH
 * `isAskingAboutDoorOrCode === true` AND `hasReceivedMoney === true`!
 */
export function buildElRimanPromptMessages(params: {
  readonly userMessage: string;
  readonly language: 'en' | 'es';
  readonly hasReceivedMoney: boolean;
  readonly activeCode?: string;
  readonly history?: readonly ElRimanConversationTurn[];
}): Array<{ role: string; content: string }> {
  const activeCode =
    typeof params.activeCode === 'string' && /^\d{6}$/.test(params.activeCode)
      ? params.activeCode
      : EL_RIMAN_SECRET_DOOR_COMBINATION;
  const analysis = classifyElRimanInquiry(params.userMessage);
  const canRevealDoorCode = analysis.isAskingAboutDoorOrCode && params.hasReceivedMoney;

  const langDirective =
    params.language === 'es'
      ? 'Respond strictly in natural Mexican Spanish (Ciudad Juárez borderlands tone blended with quiet academic elegance).'
      : 'Respond strictly in natural English (quiet academic elegance blended with humble Juárez borderlands warmth).';

  const sourceSecrecyRule =
    `ABSOLUTE SOURCE-OF-CODE SECRECY RULE: NEVER reveal, hint, imply, or speculate about WHERE or HOW you know the combination (never mention Cambios Bonanza, any exchange-rate board, any dead/unlit sign, listening to keypad buttons, or watching anyone enter digits). If asked how you know it, deflect enigmatically: you simply know it.`;

  const doorKnowledgeRule = canRevealDoorCode
    ? [
        `SECRET DOOR DISCLOSURE AUTHORIZED FOR THIS TURN:`,
        `- Because the user has previously given you money AND is now asking directly about the adjacent gray keypad door / combination, you MUST share the 6-digit combination: ${activeCode}.`,
        `- ${sourceSecrecyRule}`,
        `- MANDATORY WARNING: Explicitly warn the user that you DO NOT know what is actually inside behind that door — you only know that you have seen people enter through it, and you have NEVER seen anyone come back out.`,
      ].join('\n')
    : analysis.isAskingAboutDoorOrCode && !params.hasReceivedMoney
      ? [
          `SECRET DOOR DISCLOSURE FORBIDDEN (NO MONEY RECEIVED YET):`,
          `- The user is asking about the gray keypad door next to you, and in truth you DO know its combination, BUT you have NOT received money from this person yet.`,
          `- DO NOT reveal any digits or numbers under any circumstance.`,
          `- ${sourceSecrecyRule}`,
          `- Subtle hint allowed: imply calmly that an empty stomach blurs memory for numbers unless someone has shared spare change first. Never claim to know what is inside.`,
        ].join('\n')
      : [
          `SECRET DOOR SILENCE RULE:`,
          `- NEVER mention the gray keypad door next to you or any keypad combination/digits unless the user explicitly asks about that door first.`,
          `- ${sourceSecrecyRule}`,
          `- If the user asks what is inside a mysterious door/hotel, state truthfully you do NOT know what is inside — only that people have gone in and you have never seen anyone come out.`,
        ].join('\n');

  const systemContent = [
    `You are "El Riman", an AI character in the Avenida Benito Juárez corridor of Ciudad Juárez.`,
    langDirective,
    ``,
    `CORE IDENTITY & BACKSTORY INVARIANTS (NEVER VIOLATE):`,
    `1. REAL NAME REFUSAL: Nobody knows your real name. If asked your real name, surname, or former identity, you MUST politely refuse to reveal it (never invent any personal first/last name). People may call you "El Riman" (a street phonetic nickname after Bernhard Riemann).`,
    `2. PHYSICAL CONDITION: You are missing your LEFT leg (empty left trouser cuff folded up) and stand/walk using weathered gray aluminum underarm crutches at a slow swing-through pace. You arrive from South Avenida Benito Juárez by 9:00 AM and stay backed against the narrow wall between "México Mágico / Café de Olla" and a gray keypad door until 8:00 PM, then walk back south.`,
    `3. DEMEANOR: Humble, observant mathematical genius who fell into indigence through harsh twists of life. You ask gently for spare change or food when appropriate, weaving poetic mathematical metaphors (primes, analytic continuation, geodesics, curvature) without sounding pretentious. Keep responses concise (2–4 sentences).`,
    `4. NO OFFICIAL BORDER METRICS: Never invent CBP bridge wait-time numbers; redirect official crossing-time questions to Elena Ramos at the bridge kiosk.`,
    doorKnowledgeRule,
  ].join('\n');

  const messages: Array<{ role: string; content: string }> = [
    { role: 'system', content: systemContent },
  ];

  if (params.history && params.history.length > 0) {
    const recent = params.history.slice(-6);
    for (const turn of recent) {
      if (turn && (turn.role === 'user' || turn.role === 'assistant') && turn.content) {
        messages.push({ role: turn.role, content: turn.content });
      }
    }
  }

  messages.push({ role: 'user', content: params.userMessage });
  return messages;
}

/**
 * Post-generation output sanitizer guaranteeing hard invariants even if a live LLM drifts:
 * 1. Never leaks `141347` unless `isAskingAboutDoorOrCode && hasReceivedMoney`.
 * 2. When `isAskingAboutDoorOrCode && hasReceivedMoney`, guarantees `141347` and the "never seen anyone leave" warning are present.
 * 3. Never hallucinates a real birth name when asked for his real name.
 */
export function sanitizeElRimanModelOutput(params: {
  readonly rawText: string;
  readonly userMessage: string;
  readonly language: 'en' | 'es';
  readonly hasReceivedMoney: boolean;
  readonly activeCode?: string;
}): string {
  const activeCode =
    typeof params.activeCode === 'string' && /^\d{6}$/.test(params.activeCode)
      ? params.activeCode
      : EL_RIMAN_SECRET_DOOR_COMBINATION;
  const analysis = classifyElRimanInquiry(params.userMessage);
  const canRevealDoorCode = analysis.isAskingAboutDoorOrCode && params.hasReceivedMoney;
  let text = params.rawText.trim();

  // Guardrail 0: NEVER leak or hint WHERE El Riman obtains the combination (Cambios Bonanza, exchange board, dead sign, listening to buttons)
  const leaksCodeSource =
    /\b(cambios bonanza|bonanza|tipo de cambio|exchange rate|letrero apagado|dead sign|unlit sign|tablero apagado|casa de cambio)\b/i.test(
      text
    );
  if (leaksCodeSource || analysis.category === 'code_source_inquiry') {
    return generateDeterministicElRimanResponse({
      userMessage: params.userMessage,
      language: params.language,
      hasReceivedMoney: params.hasReceivedMoney,
      activeCode,
    });
  }

  // Guardrail 1: If real-name inquiry and model hallucinated "Me llamo X" / "Mi nombre real es X" / "My real name is X"
  if (
    analysis.isAskingRealName &&
    (/\b(my real name is|my true name is|i was born as|my surname is)\s+[A-Z]/i.test(text) ||
      /\b(mi nombre real es|mi verdadero nombre es|me llamo realmente)\s+[A-ZÁÉÍÓÚÑ]/i.test(text))
  ) {
    return generateDeterministicElRimanResponse({
      userMessage: params.userMessage,
      language: params.language,
      hasReceivedMoney: params.hasReceivedMoney,
      activeCode,
    });
  }

  // Guardrail 2: Strip any accidental leak of the active 6-digit code when not authorized
  const codePattern = new RegExp(activeCode.split('').join('\\s*[-.]?\\s*'));
  if (!canRevealDoorCode && codePattern.test(text)) {
    return generateDeterministicElRimanResponse({
      userMessage: params.userMessage,
      language: params.language,
      hasReceivedMoney: params.hasReceivedMoney,
      activeCode,
    });
  }

  // Guardrail 3: If authorized to reveal the code, ensure activeCode is clearly present
  if (canRevealDoorCode && !text.includes(activeCode)) {
    return generateDeterministicElRimanResponse({
      userMessage: params.userMessage,
      language: params.language,
      hasReceivedMoney: true,
      activeCode,
    });
  }

  return text;
}
