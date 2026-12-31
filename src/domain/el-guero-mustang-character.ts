/**
 * Domain Model, Deterministic 10:00 AM Street-Only Route, Imaginary-Car
 * Steering State, and Latent Non-Verbal Mustang Persona for
 * "El Güero Mustang" (`el-guero-mustang`).
 *
 * Character Summary:
 * - Iconic Ciudad Juárez street figure: disheveled sandy-blonde hair, dusty weathered
 *   complexion, dark open button-down overshirt over a dusty beige-grey tee, worn dark
 *   pants, "driving" an imaginary car with a classic Ford Mustang 3-spoke wood-rim
 *   steering wheel held firmly at 9-and-3.
 * - Daily Schedule (America/Ciudad_Juarez):
 *   - 00:00:00 – 10:00:00: `off_stage`
 *   - 10:00:00 – ~10:01:10: `juarez_northbound_street`
 *     Enters from the South on Av. Benito Juárez ASPHALT (X = -1.60, 1.00 m East of
 *     the West curb at X = -2.60; NEVER steps on the sidewalk).
 *   - ~10:01:10 – ~10:01:57: `gardenias_left_turn_and_westbound`
 *     Turns LEFT around the concentric Dental Jarquín corner arc (center (-6.70, 20.20),
 *     R = 5.10 m, 1.00 m outside the R = 4.10 m yellow curb) and heads West along
 *     Calle Gardenias asphalt (Z = 25.30, 1.00 m North of the South curb at Z = 24.30).
 *   - ~10:01:57 – ~10:03:10: `mariscal_left_turn_and_southbound`
 *     Turns LEFT around the concentric Manzana Oeste NW corner arc (center (-51.00, 20.80),
 *     R = 4.50 m, 1.00 m outside the R = 3.50 m curb) and heads South on the East side
 *     of Calle Ignacio Mariscal asphalt (X = -55.50, 1.00 m West of the East curb at
 *     X = -54.50) until disappearing South at Z = -53.80 (`off_stage`).
 * - Interaction Policy:
 *   - `EL_GUERO_MUSTANG_INTERACTION_ENABLED = false` by default: he does NOT talk
 *     (only imitates engine/gear/horn sounds). All domain, use-case, HTTP, and Unity
 *     hooks remain wired so interaction can be enabled with a single flag change later.
 */

import { deriveCivilTime, CivilTime } from './civil-time.js';
import { BilingualText, detectLanguage } from './synthetic-witness.js';
import { NpcActivitySnapshot, SIMULATED_ROUTINE_NOTICE } from './npc-activity.js';
import {
  NpcMovementSnapshot,
  SIMULATED_MOVEMENT_NOTICE,
  Vector3D,
  Waypoint,
} from './npc-waypoint-movement.js';
import { NpcInteractionContext } from './npc-interaction-context.js';
import {
  computeMaxCatchUpSpeedMps,
  getNpcModeSpeedMps,
  registerNpcLocomotionProfile,
} from './npc-locomotion-profiles.js';

export const EL_GUERO_MUSTANG_NPC_ID = 'el-guero-mustang' as const;
export const EL_GUERO_MUSTANG_CANONICAL_NAME = 'El Güero Mustang' as const;
export const EL_GUERO_MUSTANG_TIME_ZONE = 'America/Ciudad_Juarez' as const;
export const EL_GUERO_MUSTANG_PLACE_ID = 'corridor:juarez-gardenias-mariscal-mustang-route' as const;

/** Master switch keeping [E] conversation disabled while keeping the full AI stack ready. */
export const EL_GUERO_MUSTANG_INTERACTION_ENABLED = false;

export const EL_GUERO_MUSTANG_ENTRY_HOUR = 10;
export const EL_GUERO_MUSTANG_ENTRY_MINUTE = 0;
export const EL_GUERO_MUSTANG_ENTRY_SECOND = 0;
export const EL_GUERO_MUSTANG_ENTRY_SEC_OF_DAY =
  EL_GUERO_MUSTANG_ENTRY_HOUR * 3600 +
  EL_GUERO_MUSTANG_ENTRY_MINUTE * 60 +
  EL_GUERO_MUSTANG_ENTRY_SECOND; // 36000

// Register locomotion profile via the extensible registry
registerNpcLocomotionProfile(EL_GUERO_MUSTANG_NPC_ID, {
  profileId: 'locomotion:el-guero-mustang',
  npcId: EL_GUERO_MUSTANG_NPC_ID,
  category: 'community_artisan',
  walkSpeedMps: 1.12,
  slowCarefulSpeedMps: 0.85,
  briskSpeedMps: 1.3,
  queueAdvanceSpeedMps: 0.65,
  maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.12),
  accelerationMps2: 1.8,
  decelerationMps2: 2.2,
  defaultMode: 'walk',
});

export const EL_GUERO_MUSTANG_WALK_SPEED_MPS = getNpcModeSpeedMps(EL_GUERO_MUSTANG_NPC_ID, 'walk'); // 1.12 m/s
export const EL_GUERO_MUSTANG_MAX_CATCH_UP_SPEED_MPS = computeMaxCatchUpSpeedMps(
  EL_GUERO_MUSTANG_WALK_SPEED_MPS
); // 1.40 m/s

export type ElGueroMustangPresencePhase =
  | 'off_stage'
  | 'juarez_northbound_street'
  | 'gardenias_left_turn_and_westbound'
  | 'mariscal_left_turn_and_southbound';

export type ElGueroMustangEngineState = 'off' | 'cruising' | 'cornering' | 'revving';

export type ElGueroMustangInquiryCategory =
  | 'car_or_mustang'
  | 'steering_wheel'
  | 'route_or_driving'
  | 'honk_or_greeting'
  | 'general_sound';

export interface ElGueroMustangConversationTurn {
  readonly role: 'user' | 'assistant';
  readonly content: string;
}

export interface ElGueroMustangProfile {
  readonly id: typeof EL_GUERO_MUSTANG_NPC_ID;
  readonly name: string;
  readonly avatar: string;
  readonly role: BilingualText;
  readonly locationId: string;
  readonly locationName: BilingualText;
  readonly walkSpeedMps: number;
  readonly interactionEnabled: boolean;
  readonly scheduleSummary: BilingualText;
  readonly suggestedPrompts: ReadonlyArray<{
    readonly id: string;
    readonly label: BilingualText;
    readonly prompt: BilingualText;
  }>;
}

export const EL_GUERO_MUSTANG_PROFILE: ElGueroMustangProfile = Object.freeze({
  id: EL_GUERO_MUSTANG_NPC_ID,
  name: EL_GUERO_MUSTANG_CANONICAL_NAME,
  avatar: '[Mustang]',
  role: Object.freeze({
    en: 'Imaginary Mustang Driver · Av. Juárez Icon',
    es: 'Conductor del Mustang Imaginario · Ícono de Av. Juárez',
  }),
  locationId: EL_GUERO_MUSTANG_PLACE_ID,
  locationName: Object.freeze({
    en: 'Av. Benito Juárez → Gardenias → Mariscal (Street Curb Lane)',
    es: 'Av. Benito Juárez → Gardenias → Mariscal (Carril de calle)',
  }),
  walkSpeedMps: EL_GUERO_MUSTANG_WALK_SPEED_MPS,
  interactionEnabled: EL_GUERO_MUSTANG_INTERACTION_ENABLED,
  scheduleSummary: Object.freeze({
    en: 'Enters from South Av. Juárez on the asphalt at 10:00 AM (1 m from the West curb), turns left onto Calle Gardenias, then left onto Calle Ignacio Mariscal (1 m from the East curb) heading south out of the corridor.',
    es: 'Entra por el sur de Av. Juárez sobre el asfalto a las 10:00 AM (a 1 m de la banqueta Oeste), dobla a la izquierda por Calle Gardenias y luego a la izquierda por Calle Ignacio Mariscal (a 1 m de la banqueta Este) hasta salir por el sur.',
  }),
  suggestedPrompts: Object.freeze([
    Object.freeze({
      id: 'nice-mustang',
      label: Object.freeze({ en: 'Nice Mustang!', es: '¡Qué buen Mustang!' }),
      prompt: Object.freeze({
        en: 'Hey Güero, how is that classic Mustang running today?',
        es: '¡Qué onda Güero! ¿Cómo anda jalando ese Mustang clásico hoy?',
      }),
    }),
    Object.freeze({
      id: 'rev-it',
      label: Object.freeze({ en: 'Rev the engine', es: 'Acelérale' }),
      prompt: Object.freeze({
        en: 'Give it a little gas, let us hear that V8!',
        es: '¡Échale un acelerón para oír rugir ese V8!',
      }),
    }),
    Object.freeze({
      id: 'honk',
      label: Object.freeze({ en: 'Honk the horn', es: 'Toca el claxon' }),
      prompt: Object.freeze({
        en: 'Honk the horn on the steering wheel!',
        es: '¡Tócale al claxon del volante!',
      }),
    }),
  ]),
});

// ---------------------------------------------------------------------------
// VERIFIED 100%-ASPHALT STREET POLYLINE (Y = 0.00 m, ~1.00 m FROM CURBS)
// ---------------------------------------------------------------------------
// Curb_West outer face = -2.60 -> lane X = -1.60
// Dental Jarquin curved yellow curb center = (-6.70, 20.20), R = 4.10 -> concentric arc R = 5.10
// GardeniasSouthCurbZ = 24.30 -> lane Z = 25.30
// Manzana Oeste NW fillet center = (-51.00, 20.80), R = 3.50 -> concentric arc R = 4.50
// MariscalEastCurbX = -54.50 -> lane X = -55.50

export const EL_GUERO_MUSTANG_JUAREZ_WAYPOINTS: ReadonlyArray<Waypoint> = Object.freeze([
  Object.freeze({
    id: 'wp_mustang_juarez_south_entry',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -1.6, y: 0.0, z: -108.0 }),
    label: Object.freeze({ en: 'South Av. Juárez Street Lane Entry', es: 'Entrada Sur Carril Av. Juárez' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_juarez_azucenas']),
  }),
  Object.freeze({
    id: 'wp_mustang_juarez_azucenas',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -1.6, y: 0.0, z: -34.11 }),
    label: Object.freeze({ en: 'Av. Juárez & Azucenas Street Crossing', es: 'Cruce Calle Azucenas sobre Asfalto' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_juarez_north_mid']),
  }),
  Object.freeze({
    id: 'wp_mustang_juarez_north_mid',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -1.6, y: 0.0, z: 0.0 }),
    label: Object.freeze({ en: 'Av. Juárez Street West Curb Lane', es: 'Carril Oeste Av. Juárez' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_gardenias_arc_0']),
  }),
  Object.freeze({
    id: 'wp_mustang_gardenias_arc_0',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -1.6, y: 0.0, z: 20.2 }),
    label: Object.freeze({ en: 'Gardenias Left Turn Entry', es: 'Inicio Vuelta Izquierda Gardenias' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_gardenias_arc_1']),
  }),
]);

export const EL_GUERO_MUSTANG_GARDENIAS_WAYPOINTS: ReadonlyArray<Waypoint> = Object.freeze([
  Object.freeze({
    id: 'wp_mustang_gardenias_turn_start',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -1.6, y: 0.0, z: 20.2 }),
    label: Object.freeze({ en: 'Gardenias Left Turn Start', es: 'Inicio Vuelta Gardenias' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_gardenias_arc_1']),
  }),
  Object.freeze({
    id: 'wp_mustang_gardenias_arc_1',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -1.85, y: 0.0, z: 21.776 }),
    label: Object.freeze({ en: 'Gardenias Arc 18°', es: 'Curva Gardenias 18°' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_gardenias_arc_2']),
  }),
  Object.freeze({
    id: 'wp_mustang_gardenias_arc_2',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -2.574, y: 0.0, z: 23.198 }),
    label: Object.freeze({ en: 'Gardenias Arc 36°', es: 'Curva Gardenias 36°' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_gardenias_arc_3']),
  }),
  Object.freeze({
    id: 'wp_mustang_gardenias_arc_3',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -3.702, y: 0.0, z: 24.326 }),
    label: Object.freeze({ en: 'Gardenias Arc 54°', es: 'Curva Gardenias 54°' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_gardenias_arc_4']),
  }),
  Object.freeze({
    id: 'wp_mustang_gardenias_arc_4',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -5.124, y: 0.0, z: 25.05 }),
    label: Object.freeze({ en: 'Gardenias Arc 72°', es: 'Curva Gardenias 72°' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_gardenias_arc_5']),
  }),
  Object.freeze({
    id: 'wp_mustang_gardenias_arc_5',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -6.7, y: 0.0, z: 25.3 }),
    label: Object.freeze({ en: 'Gardenias Westbound Lane Start', es: 'Salida Curva Calle Gardenias' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_gardenias_mid']),
  }),
  Object.freeze({
    id: 'wp_mustang_gardenias_mid',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -28.0, y: 0.0, z: 25.3 }),
    label: Object.freeze({ en: 'Calle Gardenias Mid West', es: 'Calle Gardenias Tramo Oeste' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_mariscal_arc_0']),
  }),
  Object.freeze({
    id: 'wp_mustang_mariscal_arc_0',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -51.0, y: 0.0, z: 25.3 }),
    label: Object.freeze({ en: 'Mariscal Left Turn Entry', es: 'Inicio Vuelta Izquierda Mariscal' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_mariscal_arc_1']),
  }),
]);

export const EL_GUERO_MUSTANG_MARISCAL_WAYPOINTS: ReadonlyArray<Waypoint> = Object.freeze([
  Object.freeze({
    id: 'wp_mustang_mariscal_turn_start',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -51.0, y: 0.0, z: 25.3 }),
    label: Object.freeze({ en: 'Mariscal Left Turn Start', es: 'Inicio Vuelta Mariscal' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_mariscal_arc_1']),
  }),
  Object.freeze({
    id: 'wp_mustang_mariscal_arc_1',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -52.391, y: 0.0, z: 25.08 }),
    label: Object.freeze({ en: 'Mariscal Arc 108°', es: 'Curva Mariscal 108°' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_mariscal_arc_2']),
  }),
  Object.freeze({
    id: 'wp_mustang_mariscal_arc_2',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -53.645, y: 0.0, z: 24.441 }),
    label: Object.freeze({ en: 'Mariscal Arc 126°', es: 'Curva Mariscal 126°' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_mariscal_arc_3']),
  }),
  Object.freeze({
    id: 'wp_mustang_mariscal_arc_3',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -54.641, y: 0.0, z: 23.445 }),
    label: Object.freeze({ en: 'Mariscal Arc 144°', es: 'Curva Mariscal 144°' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_mariscal_arc_4']),
  }),
  Object.freeze({
    id: 'wp_mustang_mariscal_arc_4',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -55.28, y: 0.0, z: 22.191 }),
    label: Object.freeze({ en: 'Mariscal Arc 162°', es: 'Curva Mariscal 162°' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_mariscal_arc_5']),
  }),
  Object.freeze({
    id: 'wp_mustang_mariscal_arc_5',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -55.5, y: 0.0, z: 20.8 }),
    label: Object.freeze({ en: 'Calle Mariscal East Curb Lane', es: 'Carril Este Calle Ignacio Mariscal' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_mariscal_mid']),
  }),
  Object.freeze({
    id: 'wp_mustang_mariscal_mid',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -55.5, y: 0.0, z: -5.0 }),
    label: Object.freeze({ en: 'Calle Mariscal Mid South', es: 'Calle Mariscal Tramo Sur' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_mariscal_azucenas']),
  }),
  Object.freeze({
    id: 'wp_mustang_mariscal_azucenas',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -55.5, y: 0.0, z: -34.11 }),
    label: Object.freeze({ en: 'Mariscal & Azucenas Street Crossing', es: 'Cruce Mariscal y Azucenas' }),
    outgoingWaypointIds: Object.freeze(['wp_mustang_mariscal_south_exit']),
  }),
  Object.freeze({
    id: 'wp_mustang_mariscal_south_exit',
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    position: Object.freeze({ x: -55.5, y: 0.0, z: -108.0 }),
    label: Object.freeze({ en: 'South Mariscal Exit', es: 'Salida Sur Calle Mariscal' }),
    outgoingWaypointIds: Object.freeze([]),
  }),
]);

interface PolylineLeg {
  readonly from: Waypoint;
  readonly to: Waypoint;
  readonly distanceMeters: number;
  readonly cumulativeStartMeters: number;
  readonly cumulativeEndMeters: number;
  readonly isCornering: boolean;
}

interface Polyline {
  readonly legs: readonly PolylineLeg[];
  readonly totalDistanceMeters: number;
  readonly durationSeconds: number;
}

function buildPolyline(waypoints: readonly Waypoint[], speedMps: number): Polyline {
  const legs: PolylineLeg[] = [];
  let acc = 0;
  for (let i = 0; i < waypoints.length - 1; i++) {
    const from = waypoints[i]!;
    const to = waypoints[i + 1]!;
    const dist = Math.hypot(to.position.x - from.position.x, to.position.z - from.position.z);
    const isCornering = to.id.includes('_arc_') || from.id.includes('_arc_');
    legs.push(
      Object.freeze({
        from,
        to,
        distanceMeters: dist,
        cumulativeStartMeters: acc,
        cumulativeEndMeters: acc + dist,
        isCornering,
      })
    );
    acc += dist;
  }
  return Object.freeze({
    legs: Object.freeze(legs),
    totalDistanceMeters: acc,
    durationSeconds: acc / Math.max(0.2, speedMps),
  });
}

const JUAREZ_POLY = buildPolyline(EL_GUERO_MUSTANG_JUAREZ_WAYPOINTS, EL_GUERO_MUSTANG_WALK_SPEED_MPS);
const GARDENIAS_POLY = buildPolyline(
  EL_GUERO_MUSTANG_GARDENIAS_WAYPOINTS,
  EL_GUERO_MUSTANG_WALK_SPEED_MPS
);
const MARISCAL_POLY = buildPolyline(
  EL_GUERO_MUSTANG_MARISCAL_WAYPOINTS,
  EL_GUERO_MUSTANG_WALK_SPEED_MPS
);

export const EL_GUERO_MUSTANG_SCHEDULE_DURATIONS = Object.freeze({
  juarezNorthSec: JUAREZ_POLY.durationSeconds,
  gardeniasWestSec: GARDENIAS_POLY.durationSeconds,
  mariscalSouthSec: MARISCAL_POLY.durationSeconds,
  totalActiveSec:
    JUAREZ_POLY.durationSeconds + GARDENIAS_POLY.durationSeconds + MARISCAL_POLY.durationSeconds,
});

function samplePolyline(
  poly: Polyline,
  elapsedSec: number
): {
  readonly position: Vector3D;
  readonly forwardHeading: { readonly x: number; readonly z: number };
  readonly currentWaypointId: string;
  readonly destinationWaypointId: string;
  readonly activeSegmentEndPosition: Vector3D;
  readonly progress01: number;
  readonly isCornering: boolean;
} {
  const clamped = Math.max(0, Math.min(1, elapsedSec / Math.max(0.001, poly.durationSeconds)));
  const targetMeters = clamped * poly.totalDistanceMeters;
  for (let i = 0; i < poly.legs.length; i++) {
    const leg = poly.legs[i]!;
    if (targetMeters <= leg.cumulativeEndMeters || i === poly.legs.length - 1) {
      const localT =
        leg.distanceMeters > 1e-6
          ? Math.max(0, Math.min(1, (targetMeters - leg.cumulativeStartMeters) / leg.distanceMeters))
          : 0;
      const x = leg.from.position.x + (leg.to.position.x - leg.from.position.x) * localT;
      const y = leg.from.position.y + (leg.to.position.y - leg.from.position.y) * localT;
      const z = leg.from.position.z + (leg.to.position.z - leg.from.position.z) * localT;
      const dx = leg.to.position.x - leg.from.position.x;
      const dz = leg.to.position.z - leg.from.position.z;
      const len = Math.hypot(dx, dz) || 1;
      return {
        position: {
          x: Math.round(x * 1000) / 1000,
          y: Math.round(y * 1000) / 1000,
          z: Math.round(z * 1000) / 1000,
        },
        forwardHeading: {
          x: Math.round((dx / len) * 1000) / 1000,
          z: Math.round((dz / len) * 1000) / 1000,
        },
        currentWaypointId: localT < 0.5 ? leg.from.id : leg.to.id,
        destinationWaypointId: leg.to.id,
        activeSegmentEndPosition: leg.to.position,
        progress01: clamped,
        isCornering: leg.isCornering,
      };
    }
  }
  const last = poly.legs[poly.legs.length - 1]!;
  return {
    position: last.to.position,
    forwardHeading: { x: 0, z: -1 },
    currentWaypointId: last.to.id,
    destinationWaypointId: last.to.id,
    activeSegmentEndPosition: last.to.position,
    progress01: 1,
    isCornering: false,
  };
}

export interface ElGueroMustangWorldStateSnapshot {
  readonly npcId: typeof EL_GUERO_MUSTANG_NPC_ID;
  readonly canonicalName: string;
  readonly presencePhase: ElGueroMustangPresencePhase;
  readonly isPresentInCorridor: boolean;
  readonly canInteract: boolean;
  readonly interactionTemporarilyDisabled: boolean;
  readonly engineSoundState: ElGueroMustangEngineState;
  readonly steeringAngleDegrees: number;
  readonly peripheralFadeFactor: number;
  readonly position: Vector3D;
  readonly forwardHeading: { readonly x: number; readonly z: number };
  readonly activeSegmentEndPosition: Vector3D;
  readonly movementState: 'stationary' | 'moving';
  readonly currentSpeedMps: number;
  readonly maxCatchUpSpeedMps: number;
  readonly currentWaypointId: string;
  readonly destinationWaypointId: string;
  readonly activeRouteId: string;
  readonly isSuspendedByPlayerInteraction: boolean;
  readonly suspendedByPlayerId: string | null;
  readonly activityTitle: BilingualText;
  readonly activityDescription: BilingualText;
  readonly evaluatedAt: string;
  readonly localCivilTime: string;
  readonly timeZone: typeof EL_GUERO_MUSTANG_TIME_ZONE;
}

export interface EvaluateElGueroMustangStateOptions {
  readonly activePlayerId?: string | null;
}

export function evaluateElGueroMustangWorldState(
  evaluatedAt: Date | string | number,
  _options: EvaluateElGueroMustangStateOptions = {}
): ElGueroMustangWorldStateSnapshot {
  const rawMs =
    typeof evaluatedAt === 'string' ? Date.parse(evaluatedAt) : new Date(evaluatedAt).getTime();
  const safeMs = Number.isFinite(rawMs) ? rawMs : Date.now();
  const evaluatedAtIso = new Date(safeMs).toISOString();
  const civil: CivilTime = deriveCivilTime(safeMs, EL_GUERO_MUSTANG_TIME_ZONE);
  const secOfDay = civil.hour * 3600 + civil.minute * 60 + civil.second + civil.millisecond / 1000;
  const elapsedSec = secOfDay - EL_GUERO_MUSTANG_ENTRY_SEC_OF_DAY;

  const t1 = JUAREZ_POLY.durationSeconds;
  const t2 = t1 + GARDENIAS_POLY.durationSeconds;
  const t3 = t2 + MARISCAL_POLY.durationSeconds;

  const base = {
    npcId: EL_GUERO_MUSTANG_NPC_ID,
    canonicalName: EL_GUERO_MUSTANG_CANONICAL_NAME,
    interactionTemporarilyDisabled: !EL_GUERO_MUSTANG_INTERACTION_ENABLED,
    maxCatchUpSpeedMps: EL_GUERO_MUSTANG_MAX_CATCH_UP_SPEED_MPS,
    isSuspendedByPlayerInteraction: false,
    suspendedByPlayerId: null,
    evaluatedAt: evaluatedAtIso,
    localCivilTime: civil.isoCivilString,
    timeZone: EL_GUERO_MUSTANG_TIME_ZONE,
  };

  if (elapsedSec < 0 || elapsedSec >= t3) {
    return Object.freeze({
      ...base,
      presencePhase: 'off_stage',
      isPresentInCorridor: false,
      canInteract: false,
      engineSoundState: 'off',
      steeringAngleDegrees: 0,
      peripheralFadeFactor: 0,
      position: EL_GUERO_MUSTANG_JUAREZ_WAYPOINTS[0]!.position,
      forwardHeading: { x: 0, z: 1 },
      activeSegmentEndPosition: EL_GUERO_MUSTANG_JUAREZ_WAYPOINTS[0]!.position,
      movementState: 'stationary',
      currentSpeedMps: 0,
      currentWaypointId: 'wp_mustang_juarez_south_entry',
      destinationWaypointId: '',
      activeRouteId: '',
      activityTitle: Object.freeze({ en: 'Out of corridor', es: 'Fuera del corredor' }),
      activityDescription: Object.freeze({
        en: 'Parked off Avenida Benito Juárez before his 10:00 AM cruise.',
        es: 'Fuera de la Avenida Benito Juárez antes de su recorrido de las 10:00 AM.',
      }),
    });
  }

  if (elapsedSec < t1) {
    const s = samplePolyline(JUAREZ_POLY, elapsedSec);
    const fade = Math.min(1, Math.max(0.02, (s.progress01 * JUAREZ_POLY.totalDistanceMeters) / 3.5));
    return Object.freeze({
      ...base,
      presencePhase: 'juarez_northbound_street',
      isPresentInCorridor: true,
      canInteract: EL_GUERO_MUSTANG_INTERACTION_ENABLED,
      engineSoundState: 'cruising',
      steeringAngleDegrees: 0,
      peripheralFadeFactor: Math.round(fade * 1000) / 1000,
      position: s.position,
      forwardHeading: s.forwardHeading,
      activeSegmentEndPosition: s.activeSegmentEndPosition,
      movementState: 'moving',
      currentSpeedMps: EL_GUERO_MUSTANG_WALK_SPEED_MPS,
      currentWaypointId: s.currentWaypointId,
      destinationWaypointId: s.destinationWaypointId,
      activeRouteId: 'route_mustang_juarez_north',
      activityTitle: Object.freeze({
        en: 'Cruising north on Av. Juárez',
        es: 'Manejando al norte por Av. Juárez',
      }),
      activityDescription: Object.freeze({
        en: 'Steers his imaginary Mustang north along the West curb lane of Av. Juárez.',
        es: 'Conduce su Mustang imaginario al norte a 1 m de la banqueta Oeste de Av. Juárez.',
      }),
    });
  }

  if (elapsedSec < t2) {
    const s = samplePolyline(GARDENIAS_POLY, elapsedSec - t1);
    return Object.freeze({
      ...base,
      presencePhase: 'gardenias_left_turn_and_westbound',
      isPresentInCorridor: true,
      canInteract: EL_GUERO_MUSTANG_INTERACTION_ENABLED,
      engineSoundState: s.isCornering ? 'cornering' : 'cruising',
      steeringAngleDegrees: s.isCornering ? -30 : 0,
      peripheralFadeFactor: 1,
      position: s.position,
      forwardHeading: s.forwardHeading,
      activeSegmentEndPosition: s.activeSegmentEndPosition,
      movementState: 'moving',
      currentSpeedMps: EL_GUERO_MUSTANG_WALK_SPEED_MPS,
      currentWaypointId: s.currentWaypointId,
      destinationWaypointId: s.destinationWaypointId,
      activeRouteId: 'route_mustang_gardenias_west',
      activityTitle: Object.freeze({
        en: s.isCornering ? 'Turning left onto Gardenias' : 'Cruising west on Calle Gardenias',
        es: s.isCornering
          ? 'Doblando a la izquierda por Gardenias'
          : 'Manejando al oeste por Calle Gardenias',
      }),
      activityDescription: Object.freeze({
        en: 'Rounding the Gardenias corner and cruising west along the South curb lane.',
        es: 'Dando la vuelta por Gardenias rumbo a Mariscal sin subir a la banqueta.',
      }),
    });
  }

  const s = samplePolyline(MARISCAL_POLY, elapsedSec - t2);
  const distRemaining = (1 - s.progress01) * MARISCAL_POLY.totalDistanceMeters;
  const fade = Math.min(1, Math.max(0.02, distRemaining / 3.5));
  return Object.freeze({
    ...base,
    presencePhase: 'mariscal_left_turn_and_southbound',
    isPresentInCorridor: true,
    canInteract: EL_GUERO_MUSTANG_INTERACTION_ENABLED,
    engineSoundState: s.isCornering ? 'cornering' : 'cruising',
    steeringAngleDegrees: s.isCornering ? -30 : 0,
    peripheralFadeFactor: Math.round(fade * 1000) / 1000,
    position: s.position,
    forwardHeading: s.forwardHeading,
    activeSegmentEndPosition: s.activeSegmentEndPosition,
    movementState: 'moving',
    currentSpeedMps: EL_GUERO_MUSTANG_WALK_SPEED_MPS,
    currentWaypointId: s.currentWaypointId,
    destinationWaypointId: s.destinationWaypointId,
    activeRouteId: 'route_mustang_mariscal_south',
    activityTitle: Object.freeze({
      en: s.isCornering ? 'Turning left onto Mariscal' : 'Cruising south on Calle Mariscal',
      es: s.isCornering
        ? 'Doblando a la izquierda por Mariscal'
        : 'Manejando al sur por Calle Mariscal',
    }),
    activityDescription: Object.freeze({
      en: 'Rounding Calle Ignacio Mariscal and cruising south on the East curb lane out of the corridor.',
      es: 'Bajando por el carril Este de Calle Ignacio Mariscal rumbo al sur.',
    }),
  });
}

const ALL_EL_GUERO_MUSTANG_WAYPOINTS: ReadonlyArray<Waypoint> = Object.freeze([
  ...EL_GUERO_MUSTANG_JUAREZ_WAYPOINTS,
  ...EL_GUERO_MUSTANG_GARDENIAS_WAYPOINTS,
  ...EL_GUERO_MUSTANG_MARISCAL_WAYPOINTS,
]);

export function buildElGueroMustangActivitySnapshot(
  state: ElGueroMustangWorldStateSnapshot
): NpcActivitySnapshot {
  const civil = deriveCivilTime(state.evaluatedAt, EL_GUERO_MUSTANG_TIME_ZONE);
  const dayNames = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
  return Object.freeze({
    npcId: EL_GUERO_MUSTANG_NPC_ID,
    canonicalName: EL_GUERO_MUSTANG_CANONICAL_NAME,
    actorArchetype: 'community_player_proxy',
    hasEmploymentSchedule: false,
    canEnterOffDuty: true,
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    state: state.isPresentInCorridor ? 'available' : 'off_duty',
    activityTitle: state.activityTitle,
    activityDescription: state.activityDescription,
    currentLocation: EL_GUERO_MUSTANG_PLACE_ID,
    locationName: EL_GUERO_MUSTANG_PROFILE.locationName,
    canInteract: state.canInteract,
    interactionNotice: !EL_GUERO_MUSTANG_INTERACTION_ENABLED
      ? Object.freeze({
          en: 'El Güero Mustang does not speak — he only imitates the sound of his imaginary V8 Mustang.',
          es: 'El Güero Mustang no habla; solo imita con su voz el rugido de su Mustang imaginario.',
        })
      : state.canInteract
        ? null
        : Object.freeze({
            en: 'El Güero Mustang cruises Avenida Benito Juárez daily at 10:00 AM.',
            es: 'El Güero Mustang recorre Avenida Benito Juárez todos los días a las 10:00 AM.',
          }),
    evaluatedAt: state.evaluatedAt,
    timeZone: EL_GUERO_MUSTANG_TIME_ZONE,
    localCivilTime: state.localCivilTime,
    dayOfWeek: civil.dayOfWeek,
    dayName: dayNames[civil.dayOfWeek] ?? 'Monday',
    nextTransitionTime: null,
    isDemonstrationSchedule: true,
    demonstrationNotice: SIMULATED_ROUTINE_NOTICE,
  });
}

export function buildElGueroMustangMovementSnapshot(
  state: ElGueroMustangWorldStateSnapshot
): NpcMovementSnapshot {
  return Object.freeze({
    npcId: EL_GUERO_MUSTANG_NPC_ID,
    canonicalName: EL_GUERO_MUSTANG_CANONICAL_NAME,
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
    progression: state.presencePhase === 'off_stage' ? 0 : 0.5,
    movementStartTime: null,
    expectedDurationSeconds:
      state.movementState === 'moving' ? EL_GUERO_MUSTANG_SCHEDULE_DURATIONS.totalActiveSec : 0,
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    activityState: state.isPresentInCorridor ? 'available' : 'off_duty',
    activityTitle: state.activityTitle,
    evaluatedAt: state.evaluatedAt,
    timeZone: EL_GUERO_MUSTANG_TIME_ZONE,
    localCivilTime: state.localCivilTime,
    isDemonstrationMovement: true,
    demonstrationNotice: SIMULATED_MOVEMENT_NOTICE,
    behaviorProfileType: 'fixed_anchor_scheduled',
    autonomousBehaviorState:
      state.presencePhase === 'off_stage' ? 'off_duty' : 'fixed_station',
    controlMode: 'scheduled_routine_transition',
    currentSpeedMps: state.currentSpeedMps,
    maxCatchUpSpeedMps: state.maxCatchUpSpeedMps,
    isSuspendedByPlayerInteraction: false,
    suspendedByPlayerId: null,
    withinAuthorizedDomain: state.isPresentInCorridor,
    activeSegmentEndPosition: state.activeSegmentEndPosition,
  });
}

export function buildElGueroMustangInteractionContext(
  state: ElGueroMustangWorldStateSnapshot
): NpcInteractionContext {
  const isDisabled = !EL_GUERO_MUSTANG_INTERACTION_ENABLED;
  const availability = !state.isPresentInCorridor
    ? 'off_duty'
    : isDisabled
      ? 'unavailable'
      : 'available_in_transit';
  const mode = !state.isPresentInCorridor || isDisabled ? 'closed' : 'in_transit';

  const currentWp =
    ALL_EL_GUERO_MUSTANG_WAYPOINTS.find((w) => w.id === state.currentWaypointId) ??
    ALL_EL_GUERO_MUSTANG_WAYPOINTS[0]!;
  const destWp = state.destinationWaypointId
    ? ALL_EL_GUERO_MUSTANG_WAYPOINTS.find((w) => w.id === state.destinationWaypointId) ?? null
    : null;

  return Object.freeze({
    npcId: EL_GUERO_MUSTANG_NPC_ID,
    canonicalName: EL_GUERO_MUSTANG_CANONICAL_NAME,
    actorArchetype: 'community_player_proxy',
    hasEmploymentSchedule: false,
    canEnterOffDuty: true,
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    role: EL_GUERO_MUSTANG_PROFILE.role,
    activityState: state.isPresentInCorridor ? 'available' : 'off_duty',
    activityTitle: state.activityTitle,
    activityDescription: state.activityDescription,
    interactionAvailability: availability,
    interactionMode: mode,
    canInitiateConversation: state.canInteract,
    isAvailableForNormalService: false,
    isMoving: state.movementState === 'moving',
    movementState: state.movementState,
    currentWaypointId: state.currentWaypointId,
    currentWaypointLabel: currentWp.label,
    associatedPlaceId: EL_GUERO_MUSTANG_PLACE_ID,
    destinationWaypointId: state.destinationWaypointId,
    destinationWaypointLabel: destWp ? destWp.label : null,
    activeRouteId: state.activeRouteId,
    progression: state.presencePhase === 'off_stage' ? 0 : 0.5,
    decisionReason: isDisabled
      ? Object.freeze({
          en: 'El Güero Mustang is currently non-interactive: he stays in character imitating his Mustang V8 engine.',
          es: 'El Güero Mustang no conversa por ahora: solo va simulando el sonido de su Mustang V8.',
        })
      : Object.freeze({
          en: 'El Güero Mustang slows down slightly with his steering wheel to answer with Mustang engine sounds.',
          es: 'El Güero Mustang baja un poco el ritmo con su volante y responde haciendo ruidos de motor Mustang.',
        }),
    dialogueGuidance: Object.freeze({
      en: 'Non-verbal persona: respond strictly with expressive Mustang V8 engine revs, gear shifts, brake squeaks, and horn honks.',
      es: 'Personaje no verbal: responde únicamente con onomatopeyas expresivas de motor V8 Mustang, cambios de velocidad, frenos y claxon.',
    }),
    contextualGreeting: Object.freeze({
      en: '"*VRRROOOM-brrr-VRRRRM!* *beep-beep!*"',
      es: '"*¡BRRROOOM-brrr-VRRRRM!* *¡piii-piii!*"',
    }),
    evaluatedAt: state.evaluatedAt,
    timeZone: EL_GUERO_MUSTANG_TIME_ZONE,
    localCivilTime: state.localCivilTime,
    isDemonstrationContext: true,
    demonstrationNotice: SIMULATED_ROUTINE_NOTICE,
  });
}

// ---------------------------------------------------------------------------
// LATENT NON-VERBAL PERSONA (READY FOR FUTURE ACTIVATION)
// ---------------------------------------------------------------------------

export const EL_GUERO_MUSTANG_SYSTEM_PROMPT = `Eres "El Güero Mustang", un personaje urbano icónico de Ciudad Juárez.

Identidad:
- Llevas el cabello rubio arenoso despeinado, ropa casual algo sucia y un volante clásico de Ford Mustang con aro de madera y tres brazos cromados perforados.
- Recorres las calles a un metro de la banqueta creyendo que manejas tu Mustang clásico.

Regla de respuesta (ABSOLUTA):
- NO hablas con palabras normales.
- Respondes EXCLUSIVAMENTE imitando sonidos de un Ford Mustang clásico en movimiento: rugidos de motor V8 ("¡BRRROOOM!", "vrrrrm-pum-pum"), cambios de velocidad ("rrmmm-CLACK-VRRROOOM"), claxon ("¡PIII-PIII!"), frenos o quemar llanta ("¡iiiiii-chhhh!"), y breves acotaciones entre asteriscos de cómo giras el volante o miras el retrovisor imaginario.
- Mantén las respuestas cortas (1 a 2 líneas), simpáticas y fieles al personaje.`;

export function validateElGueroMustangMessage(message: unknown): {
  readonly valid: boolean;
  readonly trimmed?: string;
  readonly error?: string;
} {
  if (typeof message !== 'string') {
    return { valid: false, error: 'Message must be a non-empty string.' };
  }
  const trimmed = message.trim();
  if (!trimmed) {
    return { valid: false, error: 'Message cannot be empty.' };
  }
  if (trimmed.length > 500) {
    return { valid: false, error: 'Message must be 500 characters or fewer.' };
  }
  return { valid: true, trimmed };
}

export function classifyElGueroMustangInquiry(message: string): ElGueroMustangInquiryCategory {
  const lower = message.toLowerCase();
  if (/(claxon|horn|honk|pita|beep|saluda|hola|hi|hey)/.test(lower)) {
    return 'honk_or_greeting';
  }
  if (/(volante|wheel|madera|ford|manej|steer)/.test(lower)) {
    return 'steering_wheel';
  }
  if (/(aceler|gas|rev|carrer|v8|motor|ruge|engine)/.test(lower)) {
    return 'car_or_mustang';
  }
  if (/(vuelta|gardenias|mariscal|ju[aá]rez|calle|route|turn|street)/.test(lower)) {
    return 'route_or_driving';
  }
  return 'general_sound';
}

export function generateDeterministicElGueroMustangResponse(params: {
  readonly userMessage: string;
  readonly language?: 'en' | 'es';
}): string {
  const lang = params.language ?? detectLanguage(params.userMessage, 'es');
  const category = classifyElGueroMustangInquiry(params.userMessage);

  if (lang === 'en') {
    switch (category) {
      case 'honk_or_greeting':
        return '*BEEP-BEEP!* *brrr-vrrrrm-idle...* (taps the chrome Mustang horn ring and nods without letting go of 9-and-3)';
      case 'steering_wheel':
        return '*vrrrm-click-click* (grips the wood-rim 3-spoke wheel tighter and adjusts his imaginary rearview mirror)';
      case 'car_or_mustang':
        return '*VRRROOOM-VRRROOOOM-PUM-PUM!* *rrrmmm-CLACK-VRRRRROOOM!* (shifts into second with a roaring imaginary V8)';
      case 'route_or_driving':
        return '*brrrrm-screeeech-vrrrm* (signals left with a quick flick of his pinky and hugs the curb lane)';
      default:
        return '*brrr-vrrrm-vrrrm...* *chug-chug-VRRRRM!*';
    }
  }

  switch (category) {
    case 'honk_or_greeting':
      return '*¡PIII-PIII!* *brrr-vrrrrm-en-ralentí...* (toca el aro cromado del volante y asiente sin soltar las 9 y 3)';
    case 'steering_wheel':
      return '*vrrrm-clic-clic* (aprieta con orgullo el aro de madera caoba y acomoda su espejo retrovisor imaginario)';
    case 'car_or_mustang':
      return '*¡BRRROOOM-BRRROOOOM-PUM-PUM!* *rrrmmm-CLACK-VRRRRROOOM!* (mete segunda y suelta el rugido del V8)';
    case 'route_or_driving':
      return '*brrrrm-iiiiiii-vrrrm* (pone la direccional imaginaria a la izquierda pegadito al carril de la calle)';
    default:
      return '*brrr-vrrrm-vrrrm...* *¡RROOOM!*';
  }
}
