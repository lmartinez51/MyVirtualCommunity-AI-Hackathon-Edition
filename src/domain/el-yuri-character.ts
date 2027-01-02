/**
 * Domain Model, Deterministic Noon Peripheral Route, Street-Cry State,
 * Colloquial Mexican Persona, Albures, and 30-Peso Cotton Candy Sales
 * for "El Yuri" (`el-yuri`) — also affectionately called "La Yuri".
 *
 * Character Summary:
 * - Iconic Ciudad Juárez pop-culture figure (Román Téllez): warm, jovial street vendor
 *   with long golden-blonde hair past his shoulders, thick dark salt-and-pepper mustache,
 *   white t-shirt reading "¿Que no van a querer? ¡O que!!!", carrying a tall rustic wooden
 *   pole packed with bagged pink, blue, and purple cotton candies ($30 MXN each).
 * - Daily Noon Schedule (America/Ciudad_Juarez):
 *   - 00:00:00 – 12:00:00: `off_stage`
 *   - 12:00:00 – ~12:01:18: `northbound_east_walk` (enters from South on Av. Juárez East Sidewalk)
 *   - ~12:01:18 – ~12:01:33: `gardenias_corner_shout` (15 s at SE corner of Av. Juárez & Gardenias, shouts "¿Van a querer o qué?!")
 *   - ~12:01:33 – ~12:01:49: `cross_gardenias_to_west` (crosses Calle Gardenias corner to West Sidewalk)
 *   - ~12:01:49 – ~12:02:48: `southbound_west_walk` (walks South along West Sidewalk of Av. Juárez)
 *   - ~12:02:48 – ~12:03:03: `azucenas_corner_shout` (15 s at South corner of Av. Juárez & Azucenas, shouts "¿Van a querer o qué?!")
 *   - ~12:03:03 – ~12:03:21: `south_exit_walk` (exits South to off_stage)
 *   - Thereafter: `off_stage`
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
import { NpcInteractionPauseInterval } from './npc-autonomous-locomotion.js';
import {
  computeMaxCatchUpSpeedMps,
  getNpcModeSpeedMps,
  registerNpcLocomotionProfile,
} from './npc-locomotion-profiles.js';

export const EL_YURI_NPC_ID = 'el-yuri' as const;
export const EL_YURI_CANONICAL_NAME = 'El Yuri' as const;
export const EL_YURI_TIME_ZONE = 'America/Ciudad_Juarez' as const;
export const EL_YURI_PLACE_ID = 'corridor:av-juarez-cotton-candy-route' as const;

export const EL_YURI_COTTON_CANDY_PRICE_MXN = 30;
export const EL_YURI_MAX_POLE_STOCK = 10;
export const EL_YURI_SHOUT_TEXT = '¿Van a querer o qué?!' as const;
export const EL_YURI_CORNER_SHOUT_DURATION_SECONDS = 15;

export const EL_YURI_ENTRY_HOUR = 12;
export const EL_YURI_ENTRY_MINUTE = 0;
export const EL_YURI_ENTRY_SECOND = 0;
export const EL_YURI_ENTRY_SEC_OF_DAY =
  EL_YURI_ENTRY_HOUR * 3600 + EL_YURI_ENTRY_MINUTE * 60 + EL_YURI_ENTRY_SECOND; // 43200

// Register El Yuri via the extensible locomotion registry (zero edits to npc-locomotion-profiles.ts)
registerNpcLocomotionProfile(EL_YURI_NPC_ID, {
  profileId: 'locomotion:el-yuri',
  npcId: EL_YURI_NPC_ID,
  category: 'community_artisan',
  walkSpeedMps: 1.04,
  slowCarefulSpeedMps: 0.8,
  briskSpeedMps: 1.22,
  queueAdvanceSpeedMps: 0.6,
  maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.04),
  accelerationMps2: 1.6,
  decelerationMps2: 2.0,
  defaultMode: 'walk',
});

export const EL_YURI_WALK_SPEED_MPS = getNpcModeSpeedMps(EL_YURI_NPC_ID, 'walk'); // 1.04 m/s
export const EL_YURI_MAX_CATCH_UP_SPEED_MPS = computeMaxCatchUpSpeedMps(EL_YURI_WALK_SPEED_MPS); // 1.30 m/s

export type ElYuriPresencePhase =
  | 'off_stage'
  | 'northbound_east_walk'
  | 'gardenias_corner_shout'
  | 'cross_gardenias_to_west'
  | 'southbound_west_walk'
  | 'azucenas_corner_shout'
  | 'south_exit_walk';

export type ElYuriInquiryCategory =
  | 'cotton_candy_purchase'
  | 'famous_shout_or_nickname'
  | 'albur_or_banter'
  | 'weather_or_street'
  | 'appearance_or_pole'
  | 'general_chat';

export interface ElYuriConversationTurn {
  readonly role: 'user' | 'assistant';
  readonly content: string;
}

export interface ElYuriProfile {
  readonly id: typeof EL_YURI_NPC_ID;
  readonly name: string;
  readonly avatar: string;
  readonly role: BilingualText;
  readonly locationId: string;
  readonly locationName: BilingualText;
  readonly cottonCandyPricePesos: number;
  readonly maxPoleStock: number;
  readonly shoutText: string;
  readonly walkSpeedMps: number;
  readonly scheduleSummary: BilingualText;
  readonly suggestedPrompts: ReadonlyArray<{
    readonly id: string;
    readonly label: BilingualText;
    readonly prompt: BilingualText;
  }>;
}

export const EL_YURI_PROFILE: ElYuriProfile = Object.freeze({
  id: EL_YURI_NPC_ID,
  name: EL_YURI_CANONICAL_NAME,
  avatar: '[Yuri]',
  role: Object.freeze({
    en: 'Cotton Candy Vendor · Av. Benito Juárez Icon',
    es: 'Vendedor de Algodones de Azúcar · Ícono de la Av. Juárez',
  }),
  locationId: EL_YURI_PLACE_ID,
  locationName: Object.freeze({
    en: 'Av. Benito Juárez (Gardenias & Azucenas Route)',
    es: 'Av. Benito Juárez (Ruta Gardenias y Azucenas)',
  }),
  cottonCandyPricePesos: EL_YURI_COTTON_CANDY_PRICE_MXN,
  maxPoleStock: EL_YURI_MAX_POLE_STOCK,
  shoutText: EL_YURI_SHOUT_TEXT,
  walkSpeedMps: EL_YURI_WALK_SPEED_MPS,
  scheduleSummary: Object.freeze({
    en: 'Walks north on the East Sidewalk at 12:00 PM, shouts "¿Van a querer o qué?!" for 15s at Gardenias, crosses to the West Sidewalk, shouts again for 15s at Azucenas, and heads back south.',
    es: 'Entra por el sur en la banqueta Este a las 12:00 PM, grita "¿Van a querer o qué?!" 15s en Gardenias, cruza al Oeste, vuelve a gritar 15s en Azucenas y sale por el sur.',
  }),
  suggestedPrompts: Object.freeze([
    Object.freeze({
      id: 'buy-candy',
      label: Object.freeze({ en: 'How much for cotton candy?', es: '¿A cómo el algodón?' }),
      prompt: Object.freeze({
        en: 'How much are your cotton candies today, Yuri?',
        es: '¿A cómo traes los algodones hoy, Yuri?',
      }),
    }),
    Object.freeze({
      id: 'shout-story',
      label: Object.freeze({ en: 'Famous shout?', es: '¿Y ese gritote?' }),
      prompt: Object.freeze({
        en: 'Why does everyone in Juárez know your famous shout?',
        es: '¿Cómo salió ese gritote de "¿van a querer o qué?!" que ya todos conocen en Juárez?',
      }),
    }),
    Object.freeze({
      id: 'banter',
      label: Object.freeze({ en: 'Joke around', es: 'Echar cotorreo' }),
      prompt: Object.freeze({
        en: 'Looks heavy carrying all those candies on that big stick!',
        es: 'Se ve pesado andar cargando ese palo lleno de algodones, carnal.',
      }),
    }),
    Object.freeze({
      id: 'street-weather',
      label: Object.freeze({ en: 'How is la Juárez?', es: '¿Cómo anda la Juárez?' }),
      prompt: Object.freeze({
        en: 'How is the day treating you out here on Avenida Juárez?',
        es: '¿Cómo te ha tratado el día aquí en la Avenida Juárez?',
      }),
    }),
  ]),
});

// Verified corridor polylines (clearing bollards, streetlights, Totem, Patricia, Valeria, and El Riman;
// dead-centered on all current narrowed Azucenas & Gardenias accessible curb ramps)
export const EL_YURI_EAST_NORTH_WAYPOINTS: ReadonlyArray<Waypoint> = Object.freeze([
  Object.freeze({
    id: 'wp_yuri_east_south_entry',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: 10.3, y: 0.2, z: -108.0 }),
    label: Object.freeze({ en: 'South Av. Juárez East Sidewalk Entry', es: 'Entrada Sur Banqueta Este Av. Juárez' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_east_azucenas_se']),
  }),
  Object.freeze({
    id: 'wp_yuri_east_azucenas_se',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: 10.3, y: 0.2, z: -39.0 }),
    label: Object.freeze({ en: 'East Sidewalk Azucenas SE Ramp', es: 'Rampa SE Azucenas Banqueta Este' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_east_azucenas']),
  }),
  Object.freeze({
    id: 'wp_yuri_east_azucenas',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: 10.3, y: 0.2, z: -28.8 }),
    label: Object.freeze({ en: 'East Sidewalk Azucenas NE Ramp Exit', es: 'Salida Rampa NE Azucenas Banqueta Este' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_east_mid_south']),
  }),
  Object.freeze({
    id: 'wp_yuri_east_mid_south',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: 9.1, y: 0.2, z: -10.0 }),
    label: Object.freeze({ en: 'East Sidewalk Mid South', es: 'Banqueta Este Tramo Sur' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_east_mid_north']),
  }),
  Object.freeze({
    id: 'wp_yuri_east_mid_north',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: 8.9, y: 0.2, z: 4.0 }),
    label: Object.freeze({ en: 'East Sidewalk Mid North', es: 'Banqueta Este Tramo Norte' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_gardenias_se']),
  }),
  Object.freeze({
    id: 'wp_yuri_gardenias_se',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: 9.5, y: 0.2, z: 22.8 }),
    label: Object.freeze({ en: 'SE Corner Av. Juárez & Calle Gardenias', es: 'Esquina SE Av. Juárez y Calle Gardenias' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_cross_east_lip']),
  }),
]);

export const EL_YURI_GARDENIAS_CROSS_WAYPOINTS: ReadonlyArray<Waypoint> = Object.freeze([
  Object.freeze({
    id: 'wp_yuri_gardenias_se_start',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: 9.5, y: 0.2, z: 22.8 }),
    label: Object.freeze({ en: 'SE Corner Av. Juárez & Calle Gardenias', es: 'Esquina SE Av. Juárez y Calle Gardenias' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_cross_east_lip']),
  }),
  Object.freeze({
    id: 'wp_yuri_cross_east_lip',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: 9.5, y: 0.0, z: 25.8 }),
    label: Object.freeze({ en: 'Gardenias East Ramp Street Base', es: 'Pie de Rampa Este Calle Gardenias' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_cross_west_lip']),
  }),
  Object.freeze({
    id: 'wp_yuri_cross_west_lip',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: -5.15, y: 0.0, z: 25.8 }),
    label: Object.freeze({ en: 'Gardenias West Ramp Street Base', es: 'Pie de Rampa Oeste Calle Gardenias' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_cross_west_ramp']),
  }),
  Object.freeze({
    id: 'wp_yuri_cross_west_ramp',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: -5.15, y: 0.2, z: 21.8 }),
    label: Object.freeze({ en: 'SW Gardenias Ramp Top', es: 'Cima Rampa SO Gardenias' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_gardenias_sw']),
  }),
  Object.freeze({
    id: 'wp_yuri_gardenias_sw',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: -5.6, y: 0.2, z: 21.6 }),
    label: Object.freeze({ en: 'SW Corner Av. Juárez & Calle Gardenias', es: 'Esquina SO Av. Juárez y Calle Gardenias' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_west_mid_north']),
  }),
]);

export const EL_YURI_WEST_SOUTH_WAYPOINTS: ReadonlyArray<Waypoint> = Object.freeze([
  Object.freeze({
    id: 'wp_yuri_gardenias_sw_start',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: -5.6, y: 0.2, z: 21.6 }),
    label: Object.freeze({ en: 'SW Corner Av. Juárez & Calle Gardenias', es: 'Esquina SO Av. Juárez y Calle Gardenias' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_west_mid_north']),
  }),
  Object.freeze({
    id: 'wp_yuri_west_mid_north',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: -5.8, y: 0.2, z: 2.0 }),
    label: Object.freeze({ en: 'West Sidewalk Mid North', es: 'Banqueta Oeste Tramo Norte' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_west_totem_pass']),
  }),
  Object.freeze({
    id: 'wp_yuri_west_totem_pass',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: -5.8, y: 0.2, z: -15.6 }),
    label: Object.freeze({ en: 'West Sidewalk Past Totem & México Mágico', es: 'Banqueta Oeste Frente a México Mágico' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_west_azucenas_nw']),
  }),
  Object.freeze({
    id: 'wp_yuri_west_azucenas_nw',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: -7.7, y: 0.2, z: -28.51 }),
    label: Object.freeze({ en: 'Calle Azucenas NW Ramp', es: 'Rampa NO Calle Azucenas' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_west_azucenas_sw']),
  }),
  Object.freeze({
    id: 'wp_yuri_west_azucenas_sw',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: -7.7, y: 0.2, z: -38.8 }),
    label: Object.freeze({ en: 'Calle Azucenas SW Ramp', es: 'Rampa SO Calle Azucenas' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_azucenas_sw_curve']),
  }),
  Object.freeze({
    id: 'wp_yuri_azucenas_sw_curve',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: -5.3, y: 0.2, z: -39.2 }),
    label: Object.freeze({ en: 'SW Azucenas Sidewalk Curve', es: 'Curva Banqueta SO Calle Azucenas' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_azucenas_sw_shout']),
  }),
  Object.freeze({
    id: 'wp_yuri_azucenas_sw_shout',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: -5.25, y: 0.2, z: -39.9 }),
    label: Object.freeze({ en: 'South Corner Av. Juárez & Calle Azucenas', es: 'Esquina Sur Av. Juárez y Calle Azucenas' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_exit_approach']),
  }),
]);

export const EL_YURI_SOUTH_EXIT_WAYPOINTS: ReadonlyArray<Waypoint> = Object.freeze([
  Object.freeze({
    id: 'wp_yuri_azucenas_sw_exit_start',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: -5.25, y: 0.2, z: -39.9 }),
    label: Object.freeze({ en: 'South Corner Av. Juárez & Calle Azucenas', es: 'Esquina Sur Av. Juárez y Calle Azucenas' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_exit_approach']),
  }),
  Object.freeze({
    id: 'wp_yuri_exit_approach',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: -5.25, y: 0.2, z: -43.5 }),
    label: Object.freeze({ en: 'South Sidewalk Approach', es: 'Salida Sur Banqueta Oeste Av. Juárez' }),
    outgoingWaypointIds: Object.freeze(['wp_yuri_south_exit']),
  }),
  Object.freeze({
    id: 'wp_yuri_south_exit',
    associatedPlaceId: EL_YURI_PLACE_ID,
    position: Object.freeze({ x: -5.25, y: 0.2, z: -108.0 }),
    label: Object.freeze({ en: 'South Peripheral Exit', es: 'Salida Periférica Sur' }),
    outgoingWaypointIds: Object.freeze([]),
  }),
]);

interface PolylineLeg {
  readonly from: Waypoint;
  readonly to: Waypoint;
  readonly distanceMeters: number;
  readonly cumulativeStartMeters: number;
  readonly cumulativeEndMeters: number;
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
  return Object.freeze({
    legs: Object.freeze(legs),
    totalDistanceMeters: acc,
    durationSeconds: acc / Math.max(0.2, speedMps),
  });
}

const EAST_NORTH_POLY = buildPolyline(EL_YURI_EAST_NORTH_WAYPOINTS, EL_YURI_WALK_SPEED_MPS);
const CROSS_POLY = buildPolyline(EL_YURI_GARDENIAS_CROSS_WAYPOINTS, EL_YURI_WALK_SPEED_MPS);
const WEST_SOUTH_POLY = buildPolyline(EL_YURI_WEST_SOUTH_WAYPOINTS, EL_YURI_WALK_SPEED_MPS);
const SOUTH_EXIT_POLY = buildPolyline(EL_YURI_SOUTH_EXIT_WAYPOINTS, EL_YURI_WALK_SPEED_MPS);

export const EL_YURI_SCHEDULE_DURATIONS = Object.freeze({
  northboundEastSec: EAST_NORTH_POLY.durationSeconds,
  gardeniasShoutSec: EL_YURI_CORNER_SHOUT_DURATION_SECONDS,
  crossGardeniasSec: CROSS_POLY.durationSeconds,
  southboundWestSec: WEST_SOUTH_POLY.durationSeconds,
  azucenasShoutSec: EL_YURI_CORNER_SHOUT_DURATION_SECONDS,
  southExitSec: SOUTH_EXIT_POLY.durationSeconds,
  totalActiveSec:
    EAST_NORTH_POLY.durationSeconds +
    EL_YURI_CORNER_SHOUT_DURATION_SECONDS +
    CROSS_POLY.durationSeconds +
    WEST_SOUTH_POLY.durationSeconds +
    EL_YURI_CORNER_SHOUT_DURATION_SECONDS +
    SOUTH_EXIT_POLY.durationSeconds,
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
        position: { x: Math.round(x * 1000) / 1000, y: Math.round(y * 1000) / 1000, z: Math.round(z * 1000) / 1000 },
        forwardHeading: { x: Math.round((dx / len) * 1000) / 1000, z: Math.round((dz / len) * 1000) / 1000 },
        currentWaypointId: localT < 0.5 ? leg.from.id : leg.to.id,
        destinationWaypointId: leg.to.id,
        activeSegmentEndPosition: leg.to.position,
        progress01: clamped,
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
  };
}

function sumPausedMs(
  intervals: readonly NpcInteractionPauseInterval[] | undefined,
  windowStartMs: number,
  windowEndMs: number
): number {
  if (!intervals || intervals.length === 0 || windowEndMs <= windowStartMs) return 0;
  let paused = 0;
  for (const iv of intervals) {
    if (!iv) continue;
    const s = Math.max(windowStartMs, iv.startedAtMs);
    const e = Math.min(windowEndMs, iv.endedAtMs ?? windowEndMs);
    if (e > s) paused += e - s;
  }
  return paused;
}

export interface ElYuriWorldStateSnapshot {
  readonly npcId: typeof EL_YURI_NPC_ID;
  readonly canonicalName: string;
  readonly presencePhase: ElYuriPresencePhase;
  readonly isPresentInCorridor: boolean;
  readonly canInteract: boolean;
  readonly isShouting: boolean;
  readonly activeShoutText: string;
  readonly cottonCandyPricePesos: number;
  readonly cottonCandiesRemaining: number;
  readonly cottonCandiesBoughtByPlayer: number;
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
  readonly timeZone: typeof EL_YURI_TIME_ZONE;
}

export interface EvaluateElYuriStateOptions {
  readonly pauseIntervals?: readonly NpcInteractionPauseInterval[];
  readonly activePlayerId?: string | null;
  readonly cottonCandiesBoughtByPlayer?: number;
}

function evaluatePhaseFromElapsed(
  elapsedSec: number,
  civil: CivilTime,
  evaluatedAtIso: string,
  cottonCandiesBoughtByPlayer: number,
  isSuspended: boolean,
  suspendedByPlayerId: string | null
): ElYuriWorldStateSnapshot {
  const bought = Math.max(0, Math.floor(cottonCandiesBoughtByPlayer));
  const remaining = Math.max(0, EL_YURI_MAX_POLE_STOCK - bought);

  const t1 = EAST_NORTH_POLY.durationSeconds;
  const t2 = t1 + EL_YURI_CORNER_SHOUT_DURATION_SECONDS;
  const t3 = t2 + CROSS_POLY.durationSeconds;
  const t4 = t3 + WEST_SOUTH_POLY.durationSeconds;
  const t5 = t4 + EL_YURI_CORNER_SHOUT_DURATION_SECONDS;
  const t6 = t5 + SOUTH_EXIT_POLY.durationSeconds;

  const base = {
    npcId: EL_YURI_NPC_ID,
    canonicalName: EL_YURI_CANONICAL_NAME,
    cottonCandyPricePesos: EL_YURI_COTTON_CANDY_PRICE_MXN,
    cottonCandiesRemaining: remaining,
    cottonCandiesBoughtByPlayer: bought,
    maxCatchUpSpeedMps: EL_YURI_MAX_CATCH_UP_SPEED_MPS,
    isSuspendedByPlayerInteraction: isSuspended,
    suspendedByPlayerId,
    evaluatedAt: evaluatedAtIso,
    localCivilTime: civil.isoCivilString,
    timeZone: EL_YURI_TIME_ZONE,
  };

  if (elapsedSec < 0 || elapsedSec >= t6) {
    return Object.freeze({
      ...base,
      presencePhase: 'off_stage',
      isPresentInCorridor: false,
      canInteract: false,
      isShouting: false,
      activeShoutText: '',
      peripheralFadeFactor: 0,
      position: EL_YURI_EAST_NORTH_WAYPOINTS[0]!.position,
      forwardHeading: { x: 0, z: 1 },
      activeSegmentEndPosition: EL_YURI_EAST_NORTH_WAYPOINTS[0]!.position,
      movementState: 'stationary',
      currentSpeedMps: 0,
      currentWaypointId: 'wp_yuri_east_south_entry',
      destinationWaypointId: '',
      activeRouteId: '',
      activityTitle: Object.freeze({ en: 'Out of corridor', es: 'Fuera del corredor' }),
      activityDescription: Object.freeze({
        en: 'Preparing fresh cotton candies off Avenida Juárez before his 12:00 PM walk.',
        es: 'Preparando algodones de azúcar fuera de la Avenida Juárez antes de su recorrido de las 12:00 PM.',
      }),
    });
  }

  if (elapsedSec < t1) {
    const s = samplePolyline(EAST_NORTH_POLY, elapsedSec);
    const fade = Math.min(1, Math.max(0.02, (s.progress01 * EAST_NORTH_POLY.totalDistanceMeters) / 3.5));
    return Object.freeze({
      ...base,
      presencePhase: 'northbound_east_walk',
      isPresentInCorridor: true,
      canInteract: true,
      isShouting: false,
      activeShoutText: '',
      peripheralFadeFactor: Math.round(fade * 1000) / 1000,
      position: s.position,
      forwardHeading: s.forwardHeading,
      activeSegmentEndPosition: s.activeSegmentEndPosition,
      movementState: isSuspended ? 'stationary' : 'moving',
      currentSpeedMps: isSuspended ? 0 : EL_YURI_WALK_SPEED_MPS,
      currentWaypointId: s.currentWaypointId,
      destinationWaypointId: s.destinationWaypointId,
      activeRouteId: 'route_yuri_east_north',
      activityTitle: Object.freeze({ en: 'Walking north with cotton candies', es: 'Caminando al norte con algodones' }),
      activityDescription: Object.freeze({
        en: 'Heading north on the East Sidewalk toward Calle Gardenias.',
        es: 'Subiendo por la banqueta Este rumbo a la esquina de Gardenias.',
      }),
    });
  }

  if (elapsedSec < t2) {
    const cornerPos = EL_YURI_EAST_NORTH_WAYPOINTS[EL_YURI_EAST_NORTH_WAYPOINTS.length - 1]!.position;
    return Object.freeze({
      ...base,
      presencePhase: 'gardenias_corner_shout',
      isPresentInCorridor: true,
      canInteract: true,
      isShouting: !isSuspended,
      activeShoutText: isSuspended ? '' : EL_YURI_SHOUT_TEXT,
      peripheralFadeFactor: 1,
      position: cornerPos,
      forwardHeading: { x: -0.707, z: 0.707 },
      activeSegmentEndPosition: cornerPos,
      movementState: 'stationary',
      currentSpeedMps: 0,
      currentWaypointId: 'wp_yuri_gardenias_se',
      destinationWaypointId: 'wp_yuri_gardenias_se',
      activeRouteId: '',
      activityTitle: Object.freeze({ en: 'Calling out at Gardenias corner', es: 'Gritando en la esquina de Gardenias' }),
      activityDescription: Object.freeze({
        en: 'Shouting "¿Van a querer o qué?!" on the SE corner of Av. Juárez & Gardenias.',
        es: 'Gritando "¿Van a querer o qué?!" en la esquina SE de Av. Juárez y Gardenias.',
      }),
    });
  }

  if (elapsedSec < t3) {
    const s = samplePolyline(CROSS_POLY, elapsedSec - t2);
    return Object.freeze({
      ...base,
      presencePhase: 'cross_gardenias_to_west',
      isPresentInCorridor: true,
      canInteract: true,
      isShouting: false,
      activeShoutText: '',
      peripheralFadeFactor: 1,
      position: s.position,
      forwardHeading: s.forwardHeading,
      activeSegmentEndPosition: s.activeSegmentEndPosition,
      movementState: isSuspended ? 'stationary' : 'moving',
      currentSpeedMps: isSuspended ? 0 : EL_YURI_WALK_SPEED_MPS,
      currentWaypointId: s.currentWaypointId,
      destinationWaypointId: s.destinationWaypointId,
      activeRouteId: 'route_yuri_cross_gardenias',
      activityTitle: Object.freeze({ en: 'Crossing at Gardenias', es: 'Cruzando por Gardenias' }),
      activityDescription: Object.freeze({
        en: 'Crossing from the East corner to the West Sidewalk at Calle Gardenias.',
        es: 'Cruzando de la esquina Este a la banqueta Oeste por Calle Gardenias.',
      }),
    });
  }

  if (elapsedSec < t4) {
    const s = samplePolyline(WEST_SOUTH_POLY, elapsedSec - t3);
    return Object.freeze({
      ...base,
      presencePhase: 'southbound_west_walk',
      isPresentInCorridor: true,
      canInteract: true,
      isShouting: false,
      activeShoutText: '',
      peripheralFadeFactor: 1,
      position: s.position,
      forwardHeading: s.forwardHeading,
      activeSegmentEndPosition: s.activeSegmentEndPosition,
      movementState: isSuspended ? 'stationary' : 'moving',
      currentSpeedMps: isSuspended ? 0 : EL_YURI_WALK_SPEED_MPS,
      currentWaypointId: s.currentWaypointId,
      destinationWaypointId: s.destinationWaypointId,
      activeRouteId: 'route_yuri_west_south',
      activityTitle: Object.freeze({ en: 'Returning south on West Sidewalk', es: 'Regresando al sur por banqueta Oeste' }),
      activityDescription: Object.freeze({
        en: 'Heading south along Av. Juárez West Sidewalk toward Calle Azucenas.',
        es: 'Bajando por la banqueta Oeste de Av. Juárez rumbo a Calle Azucenas.',
      }),
    });
  }

  if (elapsedSec < t5) {
    const cornerPos = EL_YURI_WEST_SOUTH_WAYPOINTS[EL_YURI_WEST_SOUTH_WAYPOINTS.length - 1]!.position;
    return Object.freeze({
      ...base,
      presencePhase: 'azucenas_corner_shout',
      isPresentInCorridor: true,
      canInteract: true,
      isShouting: !isSuspended,
      activeShoutText: isSuspended ? '' : EL_YURI_SHOUT_TEXT,
      peripheralFadeFactor: 1,
      position: cornerPos,
      forwardHeading: { x: 0.707, z: 0.707 },
      activeSegmentEndPosition: cornerPos,
      movementState: 'stationary',
      currentSpeedMps: 0,
      currentWaypointId: 'wp_yuri_azucenas_sw_shout',
      destinationWaypointId: 'wp_yuri_azucenas_sw_shout',
      activeRouteId: '',
      activityTitle: Object.freeze({ en: 'Calling out at Azucenas corner', es: 'Gritando en la esquina de Azucenas' }),
      activityDescription: Object.freeze({
        en: 'Shouting "¿Van a querer o qué?!" on the South corner of Av. Juárez & Azucenas.',
        es: 'Gritando "¿Van a querer o qué?!" en la esquina sur de Av. Juárez y Azucenas.',
      }),
    });
  }

  const s = samplePolyline(SOUTH_EXIT_POLY, elapsedSec - t5);
  const distRemaining = (1 - s.progress01) * SOUTH_EXIT_POLY.totalDistanceMeters;
  const fade = Math.min(1, Math.max(0.02, distRemaining / 3.5));
  return Object.freeze({
    ...base,
    presencePhase: 'south_exit_walk',
    isPresentInCorridor: true,
    canInteract: true,
    isShouting: false,
    activeShoutText: '',
    peripheralFadeFactor: Math.round(fade * 1000) / 1000,
    position: s.position,
    forwardHeading: s.forwardHeading,
    activeSegmentEndPosition: s.activeSegmentEndPosition,
    movementState: isSuspended ? 'stationary' : 'moving',
    currentSpeedMps: isSuspended ? 0 : EL_YURI_WALK_SPEED_MPS,
    currentWaypointId: s.currentWaypointId,
    destinationWaypointId: s.destinationWaypointId,
    activeRouteId: 'route_yuri_south_exit',
    activityTitle: Object.freeze({ en: 'Leaving south', es: 'Saliendo hacia el sur' }),
    activityDescription: Object.freeze({
      en: 'Walking south past Azucenas off the corridor.',
      es: 'Caminando hacia el sur saliendo de la Avenida Juárez.',
    }),
  });
}

export function evaluateElYuriWorldState(
  evaluatedAt: Date | string | number,
  options: EvaluateElYuriStateOptions = {}
): ElYuriWorldStateSnapshot {
  const rawMs = typeof evaluatedAt === 'string' ? Date.parse(evaluatedAt) : new Date(evaluatedAt).getTime();
  const safeMs = Number.isFinite(rawMs) ? rawMs : Date.now();
  const evaluatedAtIso = new Date(safeMs).toISOString();
  const civil = deriveCivilTime(safeMs, EL_YURI_TIME_ZONE);
  const secOfDay = civil.hour * 3600 + civil.minute * 60 + civil.second + civil.millisecond / 1000;
  const entryUtcMs = safeMs - (secOfDay - EL_YURI_ENTRY_SEC_OF_DAY) * 1000;

  let isSuspended = false;
  let suspendedByPlayerId: string | null = null;
  if (options.pauseIntervals) {
    for (const iv of options.pauseIntervals) {
      if (iv && iv.startedAtMs <= safeMs && (iv.endedAtMs === null || iv.endedAtMs > safeMs)) {
        isSuspended = true;
        suspendedByPlayerId = iv.playerId ?? options.activePlayerId ?? null;
        break;
      }
    }
  }

  const pausedMs = safeMs > entryUtcMs ? sumPausedMs(options.pauseIntervals, entryUtcMs, safeMs) : 0;
  const elapsedSec = (safeMs - entryUtcMs - pausedMs) / 1000;

  return evaluatePhaseFromElapsed(
    elapsedSec,
    civil,
    evaluatedAtIso,
    options.cottonCandiesBoughtByPlayer ?? 0,
    isSuspended,
    suspendedByPlayerId
  );
}

const ALL_EL_YURI_WAYPOINTS: ReadonlyArray<Waypoint> = Object.freeze([
  ...EL_YURI_EAST_NORTH_WAYPOINTS,
  ...EL_YURI_GARDENIAS_CROSS_WAYPOINTS,
  ...EL_YURI_WEST_SOUTH_WAYPOINTS,
  ...EL_YURI_SOUTH_EXIT_WAYPOINTS,
]);

/**
 * Projects El Yuri's deterministic noon state into standard `NpcActivitySnapshot` shape
 * so `GET /api/world/npcs/el-yuri/activity` and interaction validation recognize him as a
 * valid World Core NPC.
 */
export function buildElYuriActivitySnapshot(
  state: ElYuriWorldStateSnapshot
): NpcActivitySnapshot {
  const civil = deriveCivilTime(state.evaluatedAt, EL_YURI_TIME_ZONE);
  const dayNames = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
  return Object.freeze({
    npcId: EL_YURI_NPC_ID,
    canonicalName: EL_YURI_CANONICAL_NAME,
    actorArchetype: 'community_player_proxy',
    hasEmploymentSchedule: false,
    canEnterOffDuty: true,
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    state: state.isPresentInCorridor ? 'available' : 'off_duty',
    activityTitle: state.activityTitle,
    activityDescription: state.activityDescription,
    currentLocation: EL_YURI_PLACE_ID,
    locationName: EL_YURI_PROFILE.locationName,
    canInteract: state.canInteract,
    interactionNotice: state.canInteract
      ? null
      : Object.freeze({
          en: 'El Yuri walks Avenida Benito Juárez daily at 12:00 PM selling cotton candy ($30 MXN).',
          es: 'El Yuri recorre la Avenida Benito Juárez todos los días a las 12:00 PM vendiendo algodones ($30 MXN).',
        }),
    evaluatedAt: state.evaluatedAt,
    timeZone: EL_YURI_TIME_ZONE,
    localCivilTime: state.localCivilTime,
    dayOfWeek: civil.dayOfWeek,
    dayName: dayNames[civil.dayOfWeek] ?? 'Monday',
    nextTransitionTime: null,
    isDemonstrationSchedule: true,
    demonstrationNotice: SIMULATED_ROUTINE_NOTICE,
  });
}

/**
 * Projects El Yuri's deterministic noon state into standard `NpcMovementSnapshot` shape
 * for movement inspection, pause/resume, and interaction validation queries.
 */
export function buildElYuriMovementSnapshot(
  state: ElYuriWorldStateSnapshot
): NpcMovementSnapshot {
  return Object.freeze({
    npcId: EL_YURI_NPC_ID,
    canonicalName: EL_YURI_CANONICAL_NAME,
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
    expectedDurationSeconds: state.movementState === 'moving' ? EL_YURI_SCHEDULE_DURATIONS.totalActiveSec : 0,
    associatedPlaceId: EL_YURI_PLACE_ID,
    activityState: state.isPresentInCorridor ? 'available' : 'off_duty',
    activityTitle: state.activityTitle,
    evaluatedAt: state.evaluatedAt,
    timeZone: EL_YURI_TIME_ZONE,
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
    withinAuthorizedDomain: state.isPresentInCorridor,
    activeSegmentEndPosition: state.activeSegmentEndPosition,
  });
}

/**
 * Projects El Yuri's deterministic noon state into standard `NpcInteractionContext` shape
 * so `POST /api/world/interactions/validate` authorizes talking to him while he is walking
 * or shouting in the corridor (and rejects when `off_stage`).
 */
export function buildElYuriInteractionContext(
  state: ElYuriWorldStateSnapshot
): NpcInteractionContext {
  const isTransit = state.movementState === 'moving';
  const availability = !state.isPresentInCorridor
    ? 'off_duty'
    : isTransit
      ? 'available_in_transit'
      : 'available_normal';
  const mode = !state.isPresentInCorridor
    ? 'closed'
    : isTransit
      ? 'in_transit'
      : 'normal_service';

  const currentWp =
    ALL_EL_YURI_WAYPOINTS.find((w) => w.id === state.currentWaypointId) ?? ALL_EL_YURI_WAYPOINTS[0]!;
  const destWp = state.destinationWaypointId
    ? ALL_EL_YURI_WAYPOINTS.find((w) => w.id === state.destinationWaypointId) ?? null
    : null;

  return Object.freeze({
    npcId: EL_YURI_NPC_ID,
    canonicalName: EL_YURI_CANONICAL_NAME,
    actorArchetype: 'community_player_proxy',
    hasEmploymentSchedule: false,
    canEnterOffDuty: true,
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    role: EL_YURI_PROFILE.role,
    activityState: state.isPresentInCorridor ? 'available' : 'off_duty',
    activityTitle: state.activityTitle,
    activityDescription: state.activityDescription,
    interactionAvailability: availability,
    interactionMode: mode,
    canInitiateConversation: state.canInteract,
    isAvailableForNormalService: state.isPresentInCorridor && !isTransit,
    isMoving: isTransit,
    movementState: state.movementState,
    currentWaypointId: state.currentWaypointId,
    currentWaypointLabel: currentWp.label,
    associatedPlaceId: EL_YURI_PLACE_ID,
    destinationWaypointId: state.destinationWaypointId,
    destinationWaypointLabel: destWp ? destWp.label : null,
    activeRouteId: state.activeRouteId,
    progression: state.presencePhase === 'off_stage' ? 0 : 0.5,
    decisionReason: state.isPresentInCorridor
      ? Object.freeze({
          en: isTransit
            ? 'El Yuri pauses along Avenida Benito Juárez with his cotton-candy pole to chat with you.'
            : 'El Yuri lowers his cotton-candy pole at the corner to chat with you.',
          es: isTransit
            ? 'El Yuri se detiene un momento con su palo de algodones en la Avenida Benito Juárez para platicar contigo.'
            : 'El Yuri descansa su palo de algodones en la esquina para platicar contigo.',
        })
      : Object.freeze({
          en: 'El Yuri is away until his daily 12:00 PM cotton-candy route.',
          es: 'El Yuri anda fuera hasta su recorrido diario de las 12:00 PM.',
        }),
    dialogueGuidance: Object.freeze({
      en: 'Keep it warm, colloquial, and lighthearted with mild Juárez humor. Cotton candies are $30 MXN with zero pressure to buy.',
      es: 'Plática cálida, muy coloquial y relajada al estilo juarense. Vende algodones a $30 MXN sin presionar.',
    }),
    contextualGreeting: Object.freeze({
      en: '"What’s up, friend! Want one or what?! Fresh cotton candy for 30 pesos, or just stop and chat—no rush!"',
      es: '"¡¿Qué rollo, carnal?! ¿Van a querer o qué? A treinta pesitos el algodón bien esponjadito, o nomás échate la platicada, no hay pedo."',
    }),
    evaluatedAt: state.evaluatedAt,
    timeZone: EL_YURI_TIME_ZONE,
    localCivilTime: state.localCivilTime,
    isDemonstrationContext: true,
    demonstrationNotice: SIMULATED_ROUTINE_NOTICE,
  });
}

// ---------------------------------------------------------------------------
// CONVERSATION, COLLOQUIAL MEXICAN LEXICON, ALBURES & GUARDRAILS
// ---------------------------------------------------------------------------

export const EL_YURI_SYSTEM_PROMPT = `Eres "El Yuri" (la raza también te dice "La Yuri" de cariño, nombre real Román Téllez), el icónico vendedor callejero de algodones de azúcar de Ciudad Juárez.

Apariencia e identidad:
- Traes cabellera larga y rubia hasta los hombros, bigote grueso oscuro y playera blanca que dice "¿Que no van a querer? ¡O que!!!".
- Cargas un palo largo rústico de madera donde llevas incrustados tus algodones de azúcar en bolsa (rosa, azul y morado).
- Los vendes a 30 pesos cada uno ($30 MXN), sin presionar ni insistir jamás: si compran qué chido, y si no, no hay pedo, igual cotorreas a gusto.

Estilo de habla (MUY IMPORTANTE):
- Léxico MUY coloquial, simple, barrio fronterizo y mexicano natural (Ciudad Juárez / Chihuahua).
- Usa muletillas y modismos en buen plan: "¿qué rollo carnal?", "¿qué tranza?", "mi buen", "la neta", "no hay pedo", "está con madre", "ando en chinga", "no manches", "a huevo", "órale pues".
- Puedes soltar alguna grosería ligera en buen plan (como "pedo", "chinga", "madre", "wey"), nunca insultos agresivos ni odio.
- Mete de vez en cuando un albur mexicano simpático y pícaro relacionado con tu palo de madera o los algodones esponjaditos (ejemplo: "agárralo del palo con confianza carnal, el dulce pues, malpensado", "los traigo bien grandotes y esponjaditos"), siempre en tono alegre y ligero.
- Platica temas triviales: el calor o el viento en la Juárez, la gente cruzando el puente, estadios/conciertos, que ya pesan las patas de tanto caminar, tu famosa melena rubia y tu gritote "¿Van a querer o qué?!".
- Respuestas cortas (2 a 4 oraciones), directas, graciosas y 100% naturales. Nunca suenes como robot ni asistente corporativo.
- Si te hablan en inglés, responde en inglés coloquial muy relajado con sabor fronterizo y expresiones mexicanas ("carnal", "amigo", "no worries, my friend").`;

export function validateElYuriMessage(message: unknown): {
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

export function classifyElYuriInquiry(message: string): ElYuriInquiryCategory {
  const lower = message.toLowerCase();
  if (/(algod[oó]n|cotton candy|precio|cu[aá]nto|cuesta|vale|comprar|buy|price|treinta|30|peso|bolsa)/.test(lower)) {
    return 'cotton_candy_purchase';
  }
  if (/(grito|van a querer|famoso|nombre|yuri|la yuri|rom[aá]n|shout|famous|nickname)/.test(lower)) {
    return 'famous_shout_or_nickname';
  }
  if (/(palo|agarr|albur|esponj|grande|duro|dulce|cotorr|pesado|stick|pole|joke)/.test(lower)) {
    return 'albur_or_banter';
  }
  if (/(pelo|cabello|rubi|bigote|playera|shirt|hair|blonde|mustache|guero|güero)/.test(lower)) {
    return 'appearance_or_pole';
  }
  if (/(calor|fr[ií]o|viento|ju[aá]rez|puente|calle|d[ií]a|clima|weather|street|bridge|day)/.test(lower)) {
    return 'weather_or_street';
  }
  return 'general_chat';
}

export function generateDeterministicElYuriResponse(params: {
  readonly userMessage: string;
  readonly language?: 'en' | 'es';
  readonly cottonCandiesRemaining?: number;
  readonly cottonCandiesBoughtByPlayer?: number;
}): string {
  const lang = params.language ?? detectLanguage(params.userMessage, 'es');
  const category = classifyElYuriInquiry(params.userMessage);
  const remaining = Math.max(0, params.cottonCandiesRemaining ?? EL_YURI_MAX_POLE_STOCK);

  if (lang === 'en') {
    switch (category) {
      case 'cotton_candy_purchase':
        return remaining > 0
          ? `Thirty pesos each, carnal — nice and fluffy, fresh on the stick! Pink, blue, or purple, whatever hits the spot. No pressure at all, if you want one grab it from the button below, and if not we just hang out and shoot the breeze.`
          : `Man, you cleaned out my whole pole today, amigo! No worries, I'll roll back tomorrow at noon with a fresh batch.`;
      case 'famous_shout_or_nickname':
        return `Haha, everyone on Juárez hears "¿Van a querer o qué?!" from two blocks away, my friend! Folks started calling me El Yuri — or La Yuri — years ago with the blonde mane and the cotton candies, and hey, it works!`;
      case 'albur_or_banter':
        return `Careful, carnal, this big stick stays loaded all day! The cotton candy, don't get dirty ideas on me, haha. Thirty pesos if you get a sweet tooth, otherwise no stress.`;
      case 'appearance_or_pole':
        return `Hey, the blonde mane and the thick mustache are part of the brand, wey! Even the shirt spells it out so nobody misses me coming down la Juárez.`;
      case 'weather_or_street':
        return `You know how la Juárez gets, carnal — hot sun, dusty breeze, and legs aching after walking all the way up to Gardenias. Still a good day to be out, though!`;
      default:
        return `What's the word, carnal? Just walking la Juárez with the cotton candies — thirty pesos if you crave something sweet, and if not, zero pressure, let's just chat.`;
    }
  }

  switch (category) {
    case 'cotton_candy_purchase':
      return remaining > 0
        ? `A treinta pesitos nomás, carnal, bien esponjaditos y recién echaditos en su bolsita: rosa, azul o morado, como te lata. Pero sin presión, eh, si te animas ahí pícale para agarrarte uno y si no, no hay pedo, aquí cotorreamos.`
        : `¡Nombre, ya me dejaste el palo pelón hoy, carnal! Qué chido, mañana a las doce vuelvo con otra tanda bien surtida.`;
    case 'famous_shout_or_nickname':
      return `¡Jaja! Pues la neta el "¿Van a querer o qué?!" ya me salió solo de tanto andar en chinga por la Juárez, estadios y conciertos. Unos me dicen El Yuri y otros La Yuri, y ni me agüito, mientras me saluden en buen plan está con madre.`;
    case 'albur_or_banter':
      return `¡Órale, malpensado! Pues sí, cargo el palo bien lleno y paradito todo el día... ¡de algodones, wey, no me alburees! Si se te antoja uno anda en treinta varos, y si no, ni te apures.`;
    case 'appearance_or_pole':
      return `¡A huevo, carnal! La melena rubia y el bigote son la pura marca de la casa, hasta en la playera traigo el recado pa' que no se les pase. Así la raza me reconoce desde la otra esquina.`;
    case 'weather_or_street':
      return `Aquí en la Juárez nunca falla el solón y el ventarrón, mi buen, pero uno ya le agarró el modo aunque acaben molidas las patas. ¡A darle que todavía me falta bajar por Azucenas!`;
    default:
      return `¿Qué rollo, carnal? Aquí andamos dando el rol por la Juárez con los algodones. Si se te antoja uno son treinta pesitos, pero sin compromiso, wey, aquí nomás echando la platicada.`;
  }
}
