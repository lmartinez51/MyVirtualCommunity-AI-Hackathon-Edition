/**
 * Domain Model, Deterministic Nightly Presence, Sewer Routes,
 * and Grounded Conversational Guardrails for "El Señor de Los Suelos"
 * (`el-senor-de-los-suelos`).
 *
 * Character Summary:
 * - Nickname: "El Señor de Los Suelos". Nobody knows his real name, and he
 *   strictly refuses to reveal it if asked. He is the keeper of a hand-dug
 *   illegal tunnel that crosses beneath the border, from the 1958 sewer
 *   collector under Ciudad Juárez to a manhole at 142 E 6th Ave, El Paso.
 * - Appearance (3D model reference for the Unity agent; no mesh lives here):
 *   man, short hair, clean-shaven, no hat, 1.78 m tall, dark navy polo shirt
 *   (RGB 0.08, 0.14, 0.38), continuous gold bling chain with a legible "BLC" pendant.
 * - Nightly Schedule (America/Ciudad_Juarez), arrival 23:50:00 local:
 *   - 23:50:00 – ~23:51:22: `surface_entry` (FIRST NIGHT ONLY) — walks north
 *     on foot along the East Sidewalk of Av. Benito Juárez from (9.65, 0.20, -58.50)
 *     to the SE Gardenias corner (9.65, 0.20, 23.10) — staying clear of the
 *     East-Azucenas corner bollards (X = 7.57..8.78), streetlights, and Carlos —
 *     turns east along Calle Gardenias South Sidewalk to (21.50, 0.20, 22.90) —
 *     clear of the Arch 4 pedestrian closure fence — then steps north to
 *     manhole #4 rim (21.50, 0.05, 27.55). 98.1 m at 1.2 m/s = 81.8 s.
 *   - 23:50:00 – 23:50:03: `surface_arrival` (NIGHTS 2+) — 3 s fade-in
 *     standing on the entry manhole selected by deterministic date hash.
 *   - `descend_manhole`: 12 s choreographed entry (slide street cover open,
 *     descend below rim, pull lid shut overhead, climb rung-by-rung down the
 *     real iron ladder inside the hollow circular brick chimney onto Y=-3.20).
 *   - `walk_to_nudo`: walks dry sewer walkways around the La Cisterna outer
 *     balcony and down the SW staircase to the circular central island platform
 *     (2.15, -6.08, 28.00), facing SW toward the stairs. Duration = 3D length / 1.2 m/s.
 *   - `wait_at_nudo`: waits 300 s on the circular central platform of La Cisterna.
 *     This is the ONLY window in which a player can pay and talk to him at length.
 *     Last call at 270 s.
 *   - `walk_to_door` (ONLY if the player paid): climbs back up the SW stairs,
 *     rounds the balcony, and walks east along the north walkway to the front of
 *     the metal door (21.0, -3.20, 28.95), facing north toward the door.
 *   - `door_open_window` (ONLY if the player paid): 60 s waiting beside the
 *     door on the north walkway at (20.0, -3.20, 28.95), facing north — 1 m west
 *     of the door centre so he never blocks the player's crossing.
 *   - `door_close_and_return`: walks dry underground walkways back to the entry
 *     manhole (directly from the door side when he opened it, or up the SW stairs
 *     from the circular platform when nobody paid).
 *   - `ascend_manhole`: 12 s choreographed exit (climb up inside shaft, push lid
 *     open from below, climb out onto the street, close lid behind him).
 *   - `surface_departure`: FIRST NIGHT — full reverse sidewalk walk back to
 *     (8.80, 0.20, -58.50) with a fade at the far south end; NIGHTS 2+ — 5 s
 *     fade standing on the manhole.
 *   - Otherwise: `off_stage`.
 * - Entry manhole (nights 2+): deterministic FNV-1a 32-bit hash of the local
 *   date (YYYY-MM-DD) mod 4 over [mariscal_azucenas, mariscal_gardenias,
 *   gardenias_east, azucenas_east]. Manhole #1 (manhole_juarez_azucenas) is
 *   ALWAYS excluded: it holds the shortcut to the hotel (Backrooms twist).
 * - Payment: SIMULATED and free (there is no currency). One payment buys ONE
 *   CROSSING, never the key. `HasTunnelKey` never changes and
 *   `RecordTunnelKeyAcquired` is never called from here — that is Unity-side.
 *   El Señor never pauses for conversation: his schedule is absolute
 *   (no NpcInteractionPauseInterval support, unlike El Riman).
 * - TEST MODE: EL_SENOR_TEST_MODE = false in production (arrival uses
 *   23:50:00 local). When enabled, it makes arrival "now + 30 s".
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
import { computeMaxCatchUpSpeedMps, getNpcModeSpeedMps } from './npc-locomotion-profiles.js';

export const EL_SENOR_NPC_ID = 'el-senor-de-los-suelos' as const;
export const EL_SENOR_CANONICAL_NAME = 'El Señor de Los Suelos' as const;
export const EL_SENOR_TIME_ZONE = 'America/Ciudad_Juarez' as const;
export const EL_SENOR_PLACE_ID = 'sewer:el-nudo-cisterna' as const;

/**
 * Production default: disabled (false), so arrival uses 23:50:00 local time.
 * While true, arrival is "now + 30 s" (anchor fixed by the adapter on the
 * first evaluation) instead of 23:50:00 local, and every night counts as the
 * first night. Wait and door window stay intact.
 */
export const EL_SENOR_TEST_MODE: boolean = false;

export const EL_SENOR_WALK_SPEED_MPS = getNpcModeSpeedMps('el-senor-de-los-suelos', 'walk');
export const EL_SENOR_MANHOLE_DESCEND_SECONDS = 12;
export const EL_SENOR_MANHOLE_ASCEND_SECONDS = 12;
export const EL_SENOR_WAIT_SECONDS = 60;
export const EL_SENOR_LAST_CALL_SECONDS = 45;
export const EL_SENOR_DOOR_WINDOW_SECONDS = 60;
export const EL_SENOR_SURFACE_ARRIVAL_FADE_SECONDS = 3;
export const EL_SENOR_SURFACE_DEPARTURE_FADE_SECONDS = 5;

export const EL_SENOR_ARRIVAL_HOUR = 23;
export const EL_SENOR_ARRIVAL_MINUTE = 50;
export const EL_SENOR_ARRIVAL_SECOND = 0;

/** South end of the East Sidewalk on Av. Benito Juárez: where the first-night walk starts/ends (X=10.30 aligns dead-center with Azucenas SE & NE ramps). */
export const EL_SENOR_SURFACE_SOUTH_ORIGIN: Vector3D = Object.freeze({
  x: 10.3,
  y: 0.2,
  z: -108.0,
});
/** Wait point on the circular central island platform at the bottom of the stairs in La Cisterna. */
export const EL_SENOR_WAIT_POSITION: Vector3D = Object.freeze({ x: 2.15, y: -6.08, z: 28.0 });
/** Front of the metal tunnel door on the dry North concrete walkway of Calle Gardenias East. */
export const EL_SENOR_DOOR_FRONT_POSITION: Vector3D = Object.freeze({ x: 21.0, y: -3.2, z: 28.95 });
/**
 * Where El Señor waits during the 60 s door window: 1 m west of the door
 * centre on the dry North walkway so he never blocks the player's crossing.
 */
export const EL_SENOR_DOOR_SIDE_POSITION: Vector3D = Object.freeze({ x: 20.0, y: -3.2, z: 28.95 });
/** Centre of the La Cisterna / El Nudo vault (JuarezAxisX, GardeniasAxisZ). */
export const EL_SENOR_NUDO_CENTRE: Vector3D = Object.freeze({ x: 2.15, y: -6.08, z: 28.0 });

export type ElSenorPresencePhase =
  | 'off_stage'
  | 'surface_entry'
  | 'surface_arrival'
  | 'descend_manhole'
  | 'walk_to_nudo'
  | 'wait_at_nudo'
  | 'walk_to_door'
  | 'door_open_window'
  | 'door_close_and_return'
  | 'ascend_manhole'
  | 'surface_departure';

export type ElSenorEntryManholeId =
  | 'mariscal_azucenas'
  | 'mariscal_gardenias'
  | 'gardenias_east'
  | 'azucenas_east';

/**
 * Eligible entry manholes in hash order (index = FNV-1a(date) mod 4).
 * Coordinates verified against UndergroundSewerBuilder.cs (BuildInteractiveManhole):
 * surface Y=0.15 is walking height (cover Y=0.004); underground Y=-3.20 is
 * WalkwayY; underground XZ is the ladder-base `undergroundPos`.
 *
 * Manhole #1 `manhole_juarez_azucenas` (surface 3.30, 0.15, -32.20) is
 * DELIBERATELY ABSENT from this table: it carries the Backrooms shortcut
 * (triggerBackroomsTwist) and must never be an entry point.
 */
export const EL_SENOR_ENTRY_MANHOLE_ORDER: ReadonlyArray<ElSenorEntryManholeId> = Object.freeze([
  'mariscal_azucenas',
  'mariscal_gardenias',
  'gardenias_east',
  'azucenas_east',
]);

export interface ElSenorManhole {
  readonly id: ElSenorEntryManholeId;
  readonly number: 2 | 3 | 4 | 5;
  readonly surfacePosition: Vector3D;
  /** Climber XZ inside the real hollow circular brick chimney (facing the wall-bolted iron ladder). */
  readonly shaftClimbPosition: Vector3D;
  /** Unit XZ heading facing the rusted-iron ladder rungs inside the shaft. */
  readonly ladderFaceHeading: { readonly x: number; readonly z: number };
  readonly undergroundPosition: Vector3D;
  readonly label: BilingualText;
}

export const EL_SENOR_MANHOLES: Readonly<Record<ElSenorEntryManholeId, ElSenorManhole>> =
  Object.freeze({
    mariscal_azucenas: Object.freeze({
      id: 'mariscal_azucenas',
      number: 2,
      surfacePosition: Object.freeze({ x: -58.5, y: 0.15, z: -32.91 }),
      shaftClimbPosition: Object.freeze({ x: -60.75, y: -3.2, z: -34.06 }),
      ladderFaceHeading: Object.freeze({ x: -1, z: 0 }),
      undergroundPosition: Object.freeze({ x: -60.4, y: -3.2, z: -34.06 }),
      label: Object.freeze({
        en: 'Manhole #2 (Ignacio Mariscal x Azucenas)',
        es: 'Alcantarilla #2 (Ignacio Mariscal x Azucenas)',
      }),
    }),
    mariscal_gardenias: Object.freeze({
      id: 'mariscal_gardenias',
      number: 3,
      surfacePosition: Object.freeze({ x: -58.5, y: 0.15, z: 28.0 }),
      shaftClimbPosition: Object.freeze({ x: -60.75, y: -3.2, z: 29.15 }),
      ladderFaceHeading: Object.freeze({ x: -1, z: 0 }),
      undergroundPosition: Object.freeze({ x: -60.4, y: -3.2, z: 29.15 }),
      label: Object.freeze({
        en: 'Manhole #3 (Ignacio Mariscal x Gardenias)',
        es: 'Alcantarilla #3 (Ignacio Mariscal x Gardenias)',
      }),
    }),
    gardenias_east: Object.freeze({
      id: 'gardenias_east',
      number: 4,
      surfacePosition: Object.freeze({ x: 21.5, y: 0.15, z: 28.0 }),
      shaftClimbPosition: Object.freeze({ x: 21.15, y: -3.2, z: 26.91 }),
      ladderFaceHeading: Object.freeze({ x: 0, z: -1 }),
      undergroundPosition: Object.freeze({ x: 21.15, y: -3.2, z: 27.02 }),
      label: Object.freeze({
        en: 'Manhole #4 (Calle Gardenias East)',
        es: 'Alcantarilla #4 (Calle Gardenias Este)',
      }),
    }),
    azucenas_east: Object.freeze({
      id: 'azucenas_east',
      number: 5,
      surfacePosition: Object.freeze({ x: 21.5, y: 0.15, z: -32.91 }),
      shaftClimbPosition: Object.freeze({ x: 21.15, y: -3.2, z: -31.82 }),
      ladderFaceHeading: Object.freeze({ x: 0, z: 1 }),
      undergroundPosition: Object.freeze({ x: 21.15, y: -3.2, z: -31.93 }),
      label: Object.freeze({
        en: 'Manhole #5 (Calle Azucenas East)',
        es: 'Alcantarilla #5 (Calle Azucenas Este)',
      }),
    }),
  });

/** Manhole #1 — ALWAYS excluded (holds the hotel shortcut). Kept as a named constant so no one re-adds it by accident. */
export const EL_SENOR_EXCLUDED_MANHOLE_ID = 'manhole_juarez_azucenas' as const;
export const EL_SENOR_EXCLUDED_MANHOLE_SURFACE_POSITION: Vector3D = Object.freeze({
  x: 3.3,
  y: 0.15,
  z: -32.2,
});

/**
 * FNV-1a 32-bit hash over the ASCII bytes of the local date (YYYY-MM-DD):
 * offset basis 2166136261, prime 16777619, result mod 4 over
 * EL_SENOR_ENTRY_MANHOLE_ORDER. The Unity agent implements the same hash in
 * C#; both sides must agree on the mapping below (verified by hand):
 *
 * - 2026-12-10 → hash 3256950789 → 1 → mariscal_gardenias (#3)
 * - 2026-12-11 → hash 3240173170 → 2 → gardenias_east (#4)
 * - 2026-12-12 → hash 3223395551 → 3 → azucenas_east (#5)
 * - 2026-12-13 → hash 3206617932 → 0 → mariscal_azucenas (#2)
 */
export function selectElSenorEntryManhole(localDate: string): ElSenorEntryManholeId {
  let hash = 2166136261 >>> 0;
  for (let i = 0; i < localDate.length; i++) {
    hash ^= localDate.charCodeAt(i);
    hash = Math.imul(hash, 16777619) >>> 0;
  }
  return EL_SENOR_ENTRY_MANHOLE_ORDER[hash % EL_SENOR_ENTRY_MANHOLE_ORDER.length]!;
}

/**
 * Night key (YYYY-MM-DD) an instant belongs to. Nights start at 23:50:00 and
 * can run a few minutes past midnight (a paid visit via manhole #2 ends
 * ~00:00:30), so 00:00:00–00:09:59 still belongs to the previous night's date.
 * Any other time of day belongs to that date's upcoming night.
 */
export function deriveElSenorNightKey(instant: Date | string | number): string {
  const civil = deriveCivilTime(instant, EL_SENOR_TIME_ZONE);
  const secOfDay = civil.hour * 3600 + civil.minute * 60 + civil.second;
  let year = civil.year;
  let month = civil.month;
  let day = civil.day;
  if (secOfDay < 600) {
    const prev = new Date(Date.UTC(year, month - 1, day) - 86400000);
    year = prev.getUTCFullYear();
    month = prev.getUTCMonth() + 1;
    day = prev.getUTCDate();
  }
  const pad2 = (n: number) => String(n).padStart(2, '0');
  return `${String(year).padStart(4, '0')}-${pad2(month)}-${pad2(day)}`;
}

export interface ElSenorConversationTurn {
  readonly role: 'user' | 'assistant';
  readonly content: string;
}

export interface ElSenorProfile {
  readonly id: typeof EL_SENOR_NPC_ID;
  readonly name: string;
  readonly avatar: string;
  readonly role: BilingualText;
  readonly locationId: string;
  readonly locationName: BilingualText;
  readonly stationPosition: Vector3D;
  readonly stationForwardHeading: { readonly x: number; readonly z: number };
  readonly southOriginPosition: Vector3D;
  readonly walkSpeedMps: number;
  readonly appearance: {
    readonly description: BilingualText;
    readonly heightMeters: number;
    readonly poloShirtRgb: { readonly r: number; readonly g: number; readonly b: number };
    readonly chainPendant: string;
  };
  readonly scheduleSummary: BilingualText;
  readonly suggestedPrompts: ReadonlyArray<{
    readonly id: string;
    readonly label: BilingualText;
    readonly prompt: BilingualText;
  }>;
}

export const EL_SENOR_PROFILE: ElSenorProfile = Object.freeze({
  id: EL_SENOR_NPC_ID,
  name: EL_SENOR_CANONICAL_NAME,
  avatar: '[Señor]',
  role: Object.freeze({
    en: 'Keeper of the tunnel beneath the border',
    es: 'Guardián del túnel bajo la frontera',
  }),
  locationId: EL_SENOR_PLACE_ID,
  locationName: Object.freeze({
    en: 'El Nudo — La Cisterna (1958 Collector)',
    es: 'El Nudo — La Cisterna (Colector 1958)',
  }),
  stationPosition: EL_SENOR_WAIT_POSITION,
  stationForwardHeading: Object.freeze({ x: -0.7071, z: -0.7071 }),
  southOriginPosition: EL_SENOR_SURFACE_SOUTH_ORIGIN,
  walkSpeedMps: EL_SENOR_WALK_SPEED_MPS,
  appearance: Object.freeze({
    description: Object.freeze({
      en: 'Man, short hair, clean-shaven, no hat, 1.78 m, dark navy polo shirt, continuous gold bling chain with a legible "BLC" pendant.',
      es: 'Hombre, pelo corto, sin barba, sin gorro, 1.78 m, polo azul marino oscuro, cadena bling continua de oro con dije "BLC" legible.',
    }),
    heightMeters: 1.78,
    poloShirtRgb: Object.freeze({ r: 0.08, g: 0.14, b: 0.38 }),
    chainPendant: 'BLC',
  }),
  scheduleSummary: Object.freeze({
    en: 'Arrives at 11:50 PM — on foot along Av. Juárez the first night, through a manhole on later nights — waits 5 minutes at El Nudo, and if you pay him he opens the tunnel door for one minute.',
    es: 'Llega a las 11:50 PM — la primera noche a pie por Av. Juárez, las demás por una alcantarilla — espera 5 minutos en El Nudo y, si le pagas, te abre la puerta del túnel un minuto.',
  }),
  suggestedPrompts: Object.freeze([
    Object.freeze({
      id: 'crossing-price',
      label: Object.freeze({ en: 'How much to cross?', es: '¿Cuánto cuesta cruzar?' }),
      prompt: Object.freeze({
        en: 'How much does it cost to cross the tunnel?',
        es: '¿Cuánto cuesta cruzar el túnel?',
      }),
    }),
    Object.freeze({
      id: 'blc-meaning',
      label: Object.freeze({ en: 'What does BLC mean?', es: '¿Qué significa BLC?' }),
      prompt: Object.freeze({
        en: 'What does BLC mean?',
        es: '¿Qué significa BLC?',
      }),
    }),
    Object.freeze({
      id: 'other-side',
      label: Object.freeze({ en: "What's on the other side?", es: '¿Qué hay al otro lado?' }),
      prompt: Object.freeze({
        en: "What's on the other side of the tunnel?",
        es: '¿Qué hay al otro lado del túnel?',
      }),
    }),
    Object.freeze({
      id: 'who-are-you',
      label: Object.freeze({ en: 'Who are you?', es: '¿Quién eres tú?' }),
      prompt: Object.freeze({
        en: 'Who are you?',
        es: '¿Quién eres tú?',
      }),
    }),
  ]),
});

// ---------------------------------------------------------------------------
// WAYPOINT TABLES (routes are straight runs along the sewer axes:
// Azucenas Z=-32.91, Gardenias Z=28.00, north trunk X=2.15)
// ---------------------------------------------------------------------------

function wp(
  id: string,
  position: Vector3D,
  labelEn: string,
  labelEs: string,
  outgoingWaypointIds: readonly string[]
): Waypoint {
  return Object.freeze({
    id,
    associatedPlaceId: EL_SENOR_PLACE_ID,
    position,
    label: Object.freeze({ en: labelEn, es: labelEs }),
    outgoingWaypointIds: Object.freeze([...outgoingWaypointIds]),
  });
}

/** Shared La Cisterna balcony, SW staircase, and door waypoints (reused across dry underground routes). */
const WP_VAULT_EAST_PORTAL_SOUTH = wp(
  'wp_senor_vault_east_portal_south',
  Object.freeze({ x: 10.35, y: -3.2, z: 26.85 }),
  'La Cisterna East Portal (South Walkway)',
  'Portal Este de La Cisterna (Andador Sur)',
  ['wp_senor_vault_balcony_es']
);
const WP_VAULT_EAST_PORTAL_NORTH = wp(
  'wp_senor_vault_east_portal_north',
  Object.freeze({ x: 10.35, y: -3.2, z: 28.95 }),
  'La Cisterna East Portal (North Walkway)',
  'Portal Este de La Cisterna (Andador Norte)',
  ['wp_senor_door_front', 'wp_senor_vault_balcony_es']
);
const WP_VAULT_BALCONY_ES = wp(
  'wp_senor_vault_balcony_es',
  Object.freeze({ x: 9.45, y: -3.2, z: 25.0 }),
  'La Cisterna Balcony (East-South)',
  'Balcón de La Cisterna (Este-Sur)',
  ['wp_senor_vault_balcony_se', 'wp_senor_vault_east_portal_north']
);
const WP_VAULT_BALCONY_SE = wp(
  'wp_senor_vault_balcony_se',
  Object.freeze({ x: 5.15, y: -3.2, z: 20.8 }),
  'La Cisterna Balcony (South-East)',
  'Balcón de La Cisterna (Sureste)',
  ['wp_senor_vault_balcony_s', 'wp_senor_vault_balcony_es']
);
const WP_VAULT_BALCONY_S = wp(
  'wp_senor_vault_balcony_s',
  Object.freeze({ x: 2.15, y: -3.2, z: 20.55 }),
  'La Cisterna Balcony (South)',
  'Balcón de La Cisterna (Sur)',
  ['wp_senor_vault_balcony_sw', 'wp_senor_vault_balcony_se']
);
const WP_VAULT_BALCONY_SW = wp(
  'wp_senor_vault_balcony_sw',
  Object.freeze({ x: -0.85, y: -3.2, z: 20.8 }),
  'La Cisterna Balcony (South-West)',
  'Balcón de La Cisterna (Suroeste)',
  ['wp_senor_stair_approach', 'wp_senor_vault_balcony_s']
);
const WP_VAULT_BALCONY_WS = wp(
  'wp_senor_vault_balcony_ws',
  Object.freeze({ x: -5.15, y: -3.2, z: 25.0 }),
  'La Cisterna Balcony (West-South)',
  'Balcón de La Cisterna (Oeste-Sur)',
  ['wp_senor_stair_approach']
);
const WP_STAIR_APPROACH = wp(
  'wp_senor_stair_approach',
  Object.freeze({ x: -3.01, y: -3.2, z: 22.84 }),
  'La Cisterna SW Staircase Approach',
  'Acceso a la Escalera Suroeste de La Cisterna',
  ['wp_senor_stair_top', 'wp_senor_vault_balcony_sw', 'wp_senor_vault_balcony_ws']
);
const WP_STAIR_TOP = wp(
  'wp_senor_stair_top',
  Object.freeze({ x: -2.09, y: -3.2, z: 23.76 }),
  'La Cisterna SW Staircase Top',
  'Parte Alta de la Escalera de La Cisterna',
  ['wp_senor_stair_bottom', 'wp_senor_stair_approach']
);
const WP_STAIR_BOTTOM = wp(
  'wp_senor_stair_bottom',
  Object.freeze({ x: 0.11, y: -6.08, z: 25.96 }),
  'La Cisterna SW Staircase Foot',
  'Pie de la Escalera de La Cisterna',
  ['wp_senor_nudo_wait', 'wp_senor_stair_top']
);
const WP_NUDO_WAIT = wp(
  'wp_senor_nudo_wait',
  EL_SENOR_WAIT_POSITION,
  'El Nudo Wait Point (La Cisterna circular platform)',
  'Punto de Espera de El Nudo (plataforma circular de La Cisterna)',
  ['wp_senor_stair_bottom']
);
const WP_DOOR_FRONT = wp(
  'wp_senor_door_front',
  EL_SENOR_DOOR_FRONT_POSITION,
  'Metal Tunnel Door Front',
  'Frente de la Puerta Metálica del Túnel',
  ['wp_senor_door_side', 'wp_senor_vault_east_portal_north']
);
const WP_DOOR_SIDE = wp(
  'wp_senor_door_side',
  EL_SENOR_DOOR_SIDE_POSITION,
  'Door Window Wait Spot (sewer north walkway, 1 m west of door centre)',
  'Punto de Espera de la Ventana de Puerta (andador norte, 1 m al oeste del centro)',
  ['wp_senor_vault_east_portal_north']
);

const WP_TRUNK_WEST_AZUCENAS = wp(
  'wp_senor_trunk_west_azucenas',
  Object.freeze({ x: 0.95, y: -3.2, z: -34.06 }),
  'North Trunk West Walkway at Azucenas',
  'Andador Oeste del Tronco Norte en Azucenas',
  ['wp_senor_trunk_west_vault']
);
const WP_TRUNK_WEST_VAULT = wp(
  'wp_senor_trunk_west_vault',
  Object.freeze({ x: 0.95, y: -3.2, z: 19.8 }),
  'North Trunk West Walkway at La Cisterna',
  'Andador Oeste del Tronco Norte en La Cisterna',
  ['wp_senor_vault_balcony_sw']
);
const WP_TRUNK_EAST_AZUCENAS = wp(
  'wp_senor_trunk_east_azucenas',
  Object.freeze({ x: 3.35, y: -3.2, z: -31.93 }),
  'North Trunk East Walkway at Azucenas',
  'Andador Este del Tronco Norte en Azucenas',
  ['wp_senor_trunk_east_vault']
);
const WP_TRUNK_EAST_VAULT = wp(
  'wp_senor_trunk_east_vault',
  Object.freeze({ x: 3.35, y: -3.2, z: 19.8 }),
  'North Trunk East Walkway at La Cisterna',
  'Andador Este del Tronco Norte en La Cisterna',
  ['wp_senor_vault_balcony_s']
);

const WP_M2_UNDERGROUND = wp(
  'wp_senor_m2_underground',
  Object.freeze({ x: -60.4, y: -3.2, z: -34.06 }),
  'Manhole #2 Ladder Base',
  'Base de Escalera de Alcantarilla #2',
  ['wp_senor_trunk_west_azucenas']
);
const WP_M3_UNDERGROUND = wp(
  'wp_senor_m3_underground',
  Object.freeze({ x: -60.4, y: -3.2, z: 29.15 }),
  'Manhole #3 Ladder Base',
  'Base de Escalera de Alcantarilla #3',
  ['wp_senor_m3_vault_west_portal']
);
const WP_M3_VAULT_WEST_PORTAL = wp(
  'wp_senor_m3_vault_west_portal',
  Object.freeze({ x: -6.05, y: -3.2, z: 29.15 }),
  'La Cisterna West Portal (North Walkway)',
  'Portal Oeste de La Cisterna (Andador Norte)',
  ['wp_senor_m3_vault_west_mid']
);
const WP_M3_VAULT_WEST_MID = wp(
  'wp_senor_m3_vault_west_mid',
  Object.freeze({ x: -5.4, y: -3.2, z: 27.6 }),
  'La Cisterna West Balcony',
  'Balcón Oeste de La Cisterna',
  ['wp_senor_vault_balcony_ws']
);
const WP_M4_UNDERGROUND = wp(
  'wp_senor_m4_underground',
  Object.freeze({ x: 21.15, y: -3.2, z: 27.02 }),
  'Manhole #4 Ladder Base',
  'Base de Escalera de Alcantarilla #4',
  ['wp_senor_vault_east_portal_south']
);
const WP_M5_UNDERGROUND = wp(
  'wp_senor_m5_underground',
  Object.freeze({ x: 21.15, y: -3.2, z: -31.93 }),
  'Manhole #5 Ladder Base',
  'Base de Escalera de Alcantarilla #5',
  ['wp_senor_trunk_east_azucenas']
);

/**
 * FIRST-NIGHT surface entry: walks strictly on sidewalks — north along the
 * East Sidewalk of Av. Benito Juárez from (9.65, 0.20, -58.50) to SE Gardenias
 * corner (9.65, 0.20, 23.10) — staying clear of Bollard_EastAzucenas_Corner_1..3
 * (X = 7.57..8.78), streetlights (X = 7.35), and Carlos (X = 10.50) — east along
 * Calle Gardenias South Sidewalk to (21.50, 0.20, 22.90) (completely clear of
 * Arch4_Diagonal_Closure_Barriers), then steps north straight to Manhole #4 rim
 * (21.50, 0.05, 27.55). 98.10 m total.
 */
export const EL_SENOR_SURFACE_ENTRY_WAYPOINTS: ReadonlyArray<Waypoint> = Object.freeze([
  wp(
    'wp_senor_surface_south',
    EL_SENOR_SURFACE_SOUTH_ORIGIN,
    'South Av. Benito Juárez East Sidewalk',
    'Banqueta Este Sur de Av. Benito Juárez',
    ['wp_senor_surface_azucenas_exit']
  ),
  wp(
    'wp_senor_surface_azucenas_exit',
    Object.freeze({ x: 10.3, y: 0.2, z: -28.8 }),
    'East Sidewalk Azucenas NE Ramp Exit',
    'Salida Rampa NE Azucenas Banqueta Este',
    ['wp_senor_surface_south', 'wp_senor_surface_gardenias_corner']
  ),
  wp(
    'wp_senor_surface_gardenias_corner',
    Object.freeze({ x: 9.65, y: 0.2, z: 23.1 }),
    'SE Corner Av. Juárez x Calle Gardenias',
    'Esquina Sureste Av. Juárez x Calle Gardenias',
    ['wp_senor_surface_azucenas_exit', 'wp_senor_surface_gardenias_south_walk']
  ),
  wp(
    'wp_senor_surface_gardenias_south_walk',
    Object.freeze({ x: 21.5, y: 0.2, z: 22.9 }),
    'Calle Gardenias East South Sidewalk',
    'Banqueta Sur de Calle Gardenias Este',
    ['wp_senor_surface_gardenias_corner', 'wp_senor_surface_manhole_4']
  ),
  wp(
    'wp_senor_surface_manhole_4',
    Object.freeze({ x: 21.5, y: 0.05, z: 27.55 }),
    'Manhole #4 Surface Rim (Calle Gardenias East)',
    'Borde de Alcantarilla #4 en Superficie (Calle Gardenias Este)',
    ['wp_senor_surface_gardenias_south_walk']
  ),
]);

/**
 * Unity-side stall fallback (NOT executed here): if the surface path is
 * blocked, the Unity client detects the stall and respawns El Señor at
 * FALLBACK_SURFACE_SPAWN (9.65, 0.20, 23.10) — SE Gardenias sidewalk corner,
 * clear of the Arch 4 fence and bollards — and walks the Gardenias South Sidewalk to manhole #4.
 */
export const FALLBACK_SURFACE_SPAWN: Vector3D = Object.freeze({ x: 9.65, y: 0.2, z: 23.1 });
export const FALLBACK_SURFACE_WAYPOINTS: ReadonlyArray<Waypoint> = Object.freeze([
  wp(
    'wp_senor_fallback_spawn',
    FALLBACK_SURFACE_SPAWN,
    'Fallback Spawn (SE Corner Av. Juárez x Gardenias)',
    'Reaparición de Reserva (Esquina SE Av. Juárez x Gardenias)',
    ['wp_senor_surface_gardenias_south_walk']
  ),
  EL_SENOR_SURFACE_ENTRY_WAYPOINTS[3]!,
  EL_SENOR_SURFACE_ENTRY_WAYPOINTS[4]!,
]);

/**
 * Underground routes from each eligible manhole along dry sewer walkways,
 * around the La Cisterna outer octagonal balcony (outside the piers), and down
 * the SW staircase to the circular central island platform (2.15, -6.08, 28.00).
 */
export const EL_SENOR_UNDERGROUND_ROUTES: Readonly<
  Record<ElSenorEntryManholeId, ReadonlyArray<Waypoint>>
> = Object.freeze({
  mariscal_azucenas: Object.freeze([
    WP_M2_UNDERGROUND,
    WP_TRUNK_WEST_AZUCENAS,
    WP_TRUNK_WEST_VAULT,
    WP_VAULT_BALCONY_SW,
    WP_STAIR_APPROACH,
    WP_STAIR_TOP,
    WP_STAIR_BOTTOM,
    WP_NUDO_WAIT,
  ]),
  mariscal_gardenias: Object.freeze([
    WP_M3_UNDERGROUND,
    WP_M3_VAULT_WEST_PORTAL,
    WP_M3_VAULT_WEST_MID,
    WP_VAULT_BALCONY_WS,
    WP_STAIR_APPROACH,
    WP_STAIR_TOP,
    WP_STAIR_BOTTOM,
    WP_NUDO_WAIT,
  ]),
  gardenias_east: Object.freeze([
    WP_M4_UNDERGROUND,
    WP_VAULT_EAST_PORTAL_SOUTH,
    WP_VAULT_BALCONY_ES,
    WP_VAULT_BALCONY_SE,
    WP_VAULT_BALCONY_S,
    WP_VAULT_BALCONY_SW,
    WP_STAIR_APPROACH,
    WP_STAIR_TOP,
    WP_STAIR_BOTTOM,
    WP_NUDO_WAIT,
  ]),
  azucenas_east: Object.freeze([
    WP_M5_UNDERGROUND,
    WP_TRUNK_EAST_AZUCENAS,
    WP_TRUNK_EAST_VAULT,
    WP_VAULT_BALCONY_S,
    WP_VAULT_BALCONY_SW,
    WP_STAIR_APPROACH,
    WP_STAIR_TOP,
    WP_STAIR_BOTTOM,
    WP_NUDO_WAIT,
  ]),
});

/** Wait point (circular platform) → up SW stairs → around upper balcony → door front. */
export const EL_SENOR_DOOR_ROUTE_WAYPOINTS: ReadonlyArray<Waypoint> = Object.freeze([
  WP_NUDO_WAIT,
  WP_STAIR_BOTTOM,
  WP_STAIR_TOP,
  WP_STAIR_APPROACH,
  WP_VAULT_BALCONY_SW,
  WP_VAULT_BALCONY_S,
  WP_VAULT_BALCONY_SE,
  WP_VAULT_BALCONY_ES,
  WP_VAULT_EAST_PORTAL_NORTH,
  WP_DOOR_FRONT,
]);

/**
 * Paid return routes from the tunnel door side (20.0, -3.20, 28.95) directly
 * back to tonight's entry manhole along dry upper walkways (never descends the
 * cistern stairs again).
 */
const EL_SENOR_DOOR_RETURN_ROUTES: Readonly<
  Record<ElSenorEntryManholeId, ReadonlyArray<Waypoint>>
> = Object.freeze({
  gardenias_east: Object.freeze([WP_DOOR_SIDE, WP_M4_UNDERGROUND]),
  mariscal_gardenias: Object.freeze([
    WP_DOOR_SIDE,
    WP_VAULT_EAST_PORTAL_NORTH,
    WP_VAULT_BALCONY_ES,
    WP_VAULT_BALCONY_SE,
    WP_VAULT_BALCONY_S,
    WP_VAULT_BALCONY_SW,
    WP_STAIR_APPROACH,
    WP_VAULT_BALCONY_WS,
    WP_M3_VAULT_WEST_MID,
    WP_M3_VAULT_WEST_PORTAL,
    WP_M3_UNDERGROUND,
  ]),
  mariscal_azucenas: Object.freeze([
    WP_DOOR_SIDE,
    WP_VAULT_EAST_PORTAL_NORTH,
    WP_VAULT_BALCONY_ES,
    WP_VAULT_BALCONY_SE,
    WP_VAULT_BALCONY_S,
    WP_VAULT_BALCONY_SW,
    WP_TRUNK_WEST_VAULT,
    WP_TRUNK_WEST_AZUCENAS,
    WP_M2_UNDERGROUND,
  ]),
  azucenas_east: Object.freeze([
    WP_DOOR_SIDE,
    WP_VAULT_EAST_PORTAL_NORTH,
    WP_VAULT_BALCONY_ES,
    WP_VAULT_BALCONY_SE,
    WP_VAULT_BALCONY_S,
    WP_TRUNK_EAST_VAULT,
    WP_TRUNK_EAST_AZUCENAS,
    WP_M5_UNDERGROUND,
  ]),
});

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
    // 3D Euclidean length ensures natural constant pacing along the SW staircase slope.
    const dist = Math.hypot(
      to.position.x - from.position.x,
      to.position.y - from.position.y,
      to.position.z - from.position.z
    );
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

  const fallback = EL_SENOR_SURFACE_ENTRY_WAYPOINTS[0]!;
  return {
    position: fallback.position,
    forwardHeading: Object.freeze({ x: 0, z: 1 }),
    currentWaypointId: fallback.id,
    destinationWaypointId: fallback.id,
    activeSegmentEndPosition: fallback.position,
  };
}

function lerpVector3D(from: Vector3D, to: Vector3D, t: number): Vector3D {
  const clamped = Math.max(0, Math.min(1, t));
  return Object.freeze({
    x: Number((from.x + (to.x - from.x) * clamped).toFixed(4)),
    y: Number((from.y + (to.y - from.y) * clamped).toFixed(4)),
    z: Number((from.z + (to.z - from.z) * clamped).toFixed(4)),
  });
}

/**
 * Choreographed manhole entry/exit trajectory (shared with Unity):
 *  Descend (p: 0 → 1):
 *   0.00..0.16: stand at street rim while sliding the cast-iron cover open
 *   0.16..0.38: step into open street manhole & climb down until head clears street rim (Y = 0.02 → -1.78)
 *   0.38..0.48: pull cast-iron cover shut overhead while below street slab
 *   0.48..0.92: climb rung-by-rung DOWN the real rusted-iron ladder inside the hollow
 *               circular brick chimney at `shaftClimbPosition` (Y = -0.62 → -3.20),
 *               facing `ladderFaceHeading`
 *   0.92..1.00: step off ladder foot onto dry walkway `undergroundPosition`
 *  Ascend (progress01: 0 → 1): exact mirror reverse (p = 1 - progress01).
 */
function sampleManholeTransit(
  manhole: ElSenorManhole,
  progress01: number,
  isAscending: boolean
): {
  readonly position: Vector3D;
  readonly forwardHeading: { readonly x: number; readonly z: number };
} {
  const p = isAscending
    ? Math.max(0, Math.min(1, 1 - progress01))
    : Math.max(0, Math.min(1, progress01));
  const surfacePos = manhole.surfacePosition;
  const shaftPos = manhole.shaftClimbPosition;
  const undergroundPos = manhole.undergroundPosition;

  const rimStand: Vector3D = { x: surfacePos.x, y: 0.02, z: surfacePos.z - 0.45 };
  const streetOpeningTop: Vector3D = { x: surfacePos.x, y: -0.25, z: surfacePos.z };
  const streetOpeningBelow: Vector3D = { x: surfacePos.x, y: -1.78, z: surfacePos.z };
  const chimneyTop: Vector3D = { x: shaftPos.x, y: -0.62, z: shaftPos.z };
  const ladderFoot: Vector3D = { x: shaftPos.x, y: undergroundPos.y, z: shaftPos.z };

  if (p < 0.16) {
    return {
      position: Object.freeze({
        x: Number(rimStand.x.toFixed(4)),
        y: Number(rimStand.y.toFixed(4)),
        z: Number(rimStand.z.toFixed(4)),
      }),
      forwardHeading: Object.freeze({ x: 0, z: 1 }),
    };
  }
  if (p < 0.22) {
    return {
      position: lerpVector3D(rimStand, streetOpeningTop, (p - 0.16) / 0.06),
      forwardHeading: manhole.ladderFaceHeading,
    };
  }
  if (p < 0.38) {
    return {
      position: lerpVector3D(streetOpeningTop, streetOpeningBelow, (p - 0.22) / 0.16),
      forwardHeading: manhole.ladderFaceHeading,
    };
  }
  if (p < 0.48) {
    return {
      position: Object.freeze({
        x: Number(streetOpeningBelow.x.toFixed(4)),
        y: Number(streetOpeningBelow.y.toFixed(4)),
        z: Number(streetOpeningBelow.z.toFixed(4)),
      }),
      forwardHeading: manhole.ladderFaceHeading,
    };
  }
  if (p < 0.92) {
    return {
      position: lerpVector3D(chimneyTop, ladderFoot, (p - 0.48) / 0.44),
      forwardHeading: manhole.ladderFaceHeading,
    };
  }
  return {
    position: lerpVector3D(ladderFoot, undergroundPos, (p - 0.92) / 0.08),
    forwardHeading: manhole.ladderFaceHeading,
  };
}

const SURFACE_ENTRY_POLYLINE = buildPolylineLegs(EL_SENOR_SURFACE_ENTRY_WAYPOINTS);
const SURFACE_DEPARTURE_POLYLINE = buildPolylineLegs([
  ...EL_SENOR_SURFACE_ENTRY_WAYPOINTS,
].reverse());

export interface EvaluateElSenorStateOptions {
  /**
   * True on the night of the first surface entry (and always true in test
   * mode). Determined by the adapter from its in-memory night map.
   */
  readonly isFirstNight?: boolean;
  /** True when this player has paid for one crossing tonight. */
  readonly hasPaidSenor?: boolean;
  /**
   * Test-mode arrival anchor (epoch ms). When EL_SENOR_TEST_MODE is true and
   * this is provided, the whole timeline runs relative to the anchor instead
   * of 23:50:00 local. The adapter fixes the anchor on first evaluation.
   */
  readonly testArrivalAnchorMs?: number;
}

export interface ElSenorWorldStateSnapshot {
  readonly npcId: typeof EL_SENOR_NPC_ID;
  readonly canonicalName: string;
  readonly presencePhase: ElSenorPresencePhase;
  readonly isPresentInScene: boolean;
  readonly canInteract: boolean;
  readonly silentBeggingGestureEligible: boolean;
  readonly hasPaidSenor: boolean;
  readonly movementState: 'stationary' | 'moving';
  readonly activityState: 'available' | 'off_duty';
  readonly position: Vector3D;
  readonly forwardHeading: { readonly x: number; readonly z: number };
  readonly currentSpeedMps: number;
  readonly maxCatchUpSpeedMps: number;
  /** Progress (0..1) inside the current phase. */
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
  /** Entry manhole for tonight's visit; null while off_stage. */
  readonly entryManholeId: ElSenorEntryManholeId | null;
  readonly isFirstNight: boolean;
  /** True only during wait_at_nudo while this player has not paid yet. */
  readonly canPay: boolean;
  /** Seconds elapsed inside wait_at_nudo; 0 outside the wait. */
  readonly waitElapsedSeconds: number;
  /** Seconds left inside wait_at_nudo; 0 outside the wait. */
  readonly waitRemainingSeconds: number;
  /** True once waitElapsedSeconds >= 270 (last 30 s of the wait). */
  readonly isLastCallWindow: boolean;
  /** Seconds left inside door_open_window; 0 outside the window. */
  readonly doorWindowRemainingSeconds: number;
  readonly testMode: boolean;
}

/**
 * Pure deterministic function f(instant, {isFirstNight, hasPaidSenor,
 * testArrivalAnchorMs}) computing El Señor de Los Suelos' exact nightly
 * presence, sewer-route progress, wait/door timing, and fade factor.
 *
 * Midnight note: a paid visit can end a few seconds past midnight (night 1
 * via #4 ends 00:00:00.05; a night-2+ paid visit via #2 ends ~00:00:30), so
 * the night key comes from deriveElSenorNightKey, which maps 00:00–00:09:59
 * back to the previous night instead of treating the visit as not started.
 */
export function evaluateElSenorWorldState(
  evaluatedAt: Date | string | number,
  options: EvaluateElSenorStateOptions = {}
): ElSenorWorldStateSnapshot {
  const evalDate = evaluatedAt instanceof Date ? evaluatedAt : new Date(evaluatedAt);
  const evalMs = evalDate.getTime();
  const evalIso = evalDate.toISOString();
  const civil: CivilTime = deriveCivilTime(evalDate, EL_SENOR_TIME_ZONE);
  const isFirstNight = options.isFirstNight === true;
  const hasPaidSenor = options.hasPaidSenor === true;
  const testMode = EL_SENOR_TEST_MODE;

  const nightKey = deriveElSenorNightKey(evalDate);
  const entryManholeId: ElSenorEntryManholeId = isFirstNight
    ? 'gardenias_east'
    : selectElSenorEntryManhole(nightKey);
  const manhole = EL_SENOR_MANHOLES[entryManholeId];
  const undergroundRoute = EL_SENOR_UNDERGROUND_ROUTES[entryManholeId];

  // Durations derived from route length / walk speed (never hand-fixed),
  // except descend/ascend (12 s), wait (300 s), door window (60 s) and the
  // surface-arrival fade (3 s), which are design constants.
  const surfaceLegs = SURFACE_ENTRY_POLYLINE;
  const surfaceDurationSec = surfaceLegs.totalDistanceMeters / EL_SENOR_WALK_SPEED_MPS;
  const undergroundLegs = buildPolylineLegs(undergroundRoute);
  const routeDurationSec = undergroundLegs.totalDistanceMeters / EL_SENOR_WALK_SPEED_MPS;
  const doorLegs = buildPolylineLegs(EL_SENOR_DOOR_ROUTE_WAYPOINTS);
  const doorWalkDurationSec = doorLegs.totalDistanceMeters / EL_SENOR_WALK_SPEED_MPS;
  const returnWaypoints: readonly Waypoint[] = hasPaidSenor
    ? EL_SENOR_DOOR_RETURN_ROUTES[entryManholeId]
    : Object.freeze([...undergroundRoute].reverse());
  const returnLegs = buildPolylineLegs(returnWaypoints);
  const returnDurationSec = returnLegs.totalDistanceMeters / EL_SENOR_WALK_SPEED_MPS;
  const departureDurationSec = isFirstNight
    ? surfaceDurationSec
    : EL_SENOR_SURFACE_DEPARTURE_FADE_SECONDS;

  // Phase boundaries (seconds since arrival).
  const tSurfaceEnd = isFirstNight
    ? surfaceDurationSec
    : EL_SENOR_SURFACE_ARRIVAL_FADE_SECONDS;
  const tDescendEnd = tSurfaceEnd + EL_SENOR_MANHOLE_DESCEND_SECONDS;
  const tWalkEnd = tDescendEnd + routeDurationSec;
  const tWaitEnd = tWalkEnd + EL_SENOR_WAIT_SECONDS;
  const tDoorWalkEnd = hasPaidSenor ? tWaitEnd + doorWalkDurationSec : tWaitEnd;
  const tDoorWindowEnd = hasPaidSenor
    ? tDoorWalkEnd + EL_SENOR_DOOR_WINDOW_SECONDS
    : tWaitEnd;
  const tReturnEnd = tDoorWindowEnd + returnDurationSec;
  const tAscendEnd = tReturnEnd + EL_SENOR_MANHOLE_ASCEND_SECONDS;
  const tDepartEnd = tAscendEnd + departureDurationSec;

  // Arrival instant: test anchor when in test mode, else tonight 23:50:00 local.
  let arrivalMs: number | null = null;
  if (testMode && typeof options.testArrivalAnchorMs === 'number') {
    arrivalMs = options.testArrivalAnchorMs;
  } else {
    const parsed = parseLocalCivilTimeToUtc(
      `${nightKey}T${String(EL_SENOR_ARRIVAL_HOUR).padStart(2, '0')}:${String(EL_SENOR_ARRIVAL_MINUTE).padStart(2, '0')}:${String(EL_SENOR_ARRIVAL_SECOND).padStart(2, '0')}`,
      EL_SENOR_TIME_ZONE
    );
    arrivalMs = parsed.utcInstant ? parsed.utcInstant.getTime() : null;
  }

  const elapsedSec = arrivalMs === null ? -1 : (evalMs - arrivalMs) / 1000;

  let presencePhase: ElSenorPresencePhase = 'off_stage';
  let isPresentInScene = false;
  let canInteract = false;
  let movementState: 'stationary' | 'moving' = 'stationary';
  let activityState: 'available' | 'off_duty' = 'off_duty';
  let position: Vector3D = EL_SENOR_SURFACE_SOUTH_ORIGIN;
  let forwardHeading: { readonly x: number; readonly z: number } = Object.freeze({ x: 0, z: 1 });
  let currentSpeedMps = 0;
  let progression = 0;
  let currentWaypointId = 'wp_senor_surface_south';
  let destinationWaypointId: string | null = null;
  let activeRouteId: string | null = null;
  let activeSegmentEndPosition: Vector3D = EL_SENOR_SURFACE_SOUTH_ORIGIN;
  let peripheralFadeFactor = 0;
  let waitElapsedSeconds = 0;
  let waitRemainingSeconds = 0;
  let doorWindowRemainingSeconds = 0;
  let activityTitle: BilingualText;
  let activityDescription: BilingualText;

  // Smooth peripheral boundary factor for the first-night surface walk,
  // mirroring El Riman's Z = -108.00..-105.00 fade so there is no visual pop-in
  // at the south edge of the corridor.
  const surfaceEdgeFade = (z: number): number => {
    if (z <= -107.95) return 0.02;
    if (z < -105.0) return Number(Math.max(0.02, Math.min(1, (z - -108.0) / 3.0)).toFixed(4));
    return 1;
  };

  if (elapsedSec >= 0 && elapsedSec < tSurfaceEnd) {
    if (isFirstNight) {
      presencePhase = 'surface_entry';
      isPresentInScene = true;
      movementState = 'moving';
      activityState = 'available';
      progression = Number(Math.max(0, Math.min(1, elapsedSec / surfaceDurationSec)).toFixed(4));
      const sampled = samplePolylineProgress(surfaceLegs, progression);
      position = sampled.position;
      forwardHeading = sampled.forwardHeading;
      currentWaypointId = sampled.currentWaypointId;
      destinationWaypointId = sampled.destinationWaypointId;
      activeSegmentEndPosition = sampled.activeSegmentEndPosition;
      activeRouteId = 'route_el_senor_surface_entry';
      currentSpeedMps = EL_SENOR_WALK_SPEED_MPS;
      peripheralFadeFactor = surfaceEdgeFade(position.z);
      activityTitle = Object.freeze({
        en: 'Walking north along Av. Benito Juárez toward Gardenias',
        es: 'Caminando hacia el norte por Av. Benito Juárez rumbo a Gardenias',
      });
      activityDescription = Object.freeze({
        en: 'El Señor de Los Suelos enters on foot from South Av. Benito Juárez, heading for manhole #4 on Calle Gardenias.',
        es: 'El Señor de Los Suelos entra a pie desde el sur de Av. Benito Juárez, rumbo a la alcantarilla #4 en Calle Gardenias.',
      });
    } else {
      presencePhase = 'surface_arrival';
      isPresentInScene = true;
      movementState = 'stationary';
      activityState = 'available';
      progression = Number(
        Math.max(0, Math.min(1, elapsedSec / EL_SENOR_SURFACE_ARRIVAL_FADE_SECONDS)).toFixed(4)
      );
      position = manhole.surfacePosition;
      forwardHeading = Object.freeze({ x: 0, z: 1 });
      currentSpeedMps = 0;
      currentWaypointId = `wp_senor_surface_${entryManholeId}`;
      destinationWaypointId = null;
      activeSegmentEndPosition = manhole.surfacePosition;
      activeRouteId = null;
      peripheralFadeFactor = progression;
      activityTitle = Object.freeze({
        en: `Appearing at ${manhole.label.en}`,
        es: `Apareciendo en la ${manhole.label.es}`,
      });
      activityDescription = Object.freeze({
        en: 'El Señor de Los Suelos fades in at tonight’s manhole and lifts the cover.',
        es: 'El Señor de Los Suelos aparece en la alcantarilla de esta noche y levanta la tapa.',
      });
    }
  } else if (elapsedSec >= tSurfaceEnd && elapsedSec < tDescendEnd) {
    presencePhase = 'descend_manhole';
    isPresentInScene = true;
    movementState = 'moving';
    activityState = 'available';
    progression = Number(
      Math.max(0, Math.min(1, (elapsedSec - tSurfaceEnd) / EL_SENOR_MANHOLE_DESCEND_SECONDS)).toFixed(4)
    );
    const transit = sampleManholeTransit(manhole, progression, false);
    position = transit.position;
    forwardHeading = transit.forwardHeading;
    currentSpeedMps = 0;
    currentWaypointId = `wp_senor_${entryManholeId}_underground`;
    destinationWaypointId = null;
    activeSegmentEndPosition = manhole.undergroundPosition;
    activeRouteId = `route_el_senor_underground_${entryManholeId}`;
    peripheralFadeFactor = 1;
    activityTitle = Object.freeze({
      en: 'Descending the manhole ladder into the 1958 collector',
      es: 'Bajando por la escalera de la alcantarilla al colector de 1958',
    });
    activityDescription = Object.freeze({
      en: 'Climbing down the wall-bolted ladder from the street into the sewer walkway.',
      es: 'Descendiendo por la escalera empotrada desde la calle hasta el andador del alcantarillado.',
    });
  } else if (elapsedSec >= tDescendEnd && elapsedSec < tWalkEnd) {
    presencePhase = 'walk_to_nudo';
    isPresentInScene = true;
    movementState = 'moving';
    activityState = 'available';
    progression = Number(
      Math.max(0, Math.min(1, (elapsedSec - tDescendEnd) / routeDurationSec)).toFixed(4)
    );
    const sampled = samplePolylineProgress(undergroundLegs, progression);
    position = sampled.position;
    forwardHeading = sampled.forwardHeading;
    currentWaypointId = sampled.currentWaypointId;
    destinationWaypointId = sampled.destinationWaypointId;
    activeSegmentEndPosition = sampled.activeSegmentEndPosition;
    activeRouteId = `route_el_senor_underground_${entryManholeId}`;
    currentSpeedMps = EL_SENOR_WALK_SPEED_MPS;
    peripheralFadeFactor = 1;
    activityTitle = Object.freeze({
      en: 'Walking the sewer axes toward El Nudo',
      es: 'Caminando por los ejes del alcantarillado rumbo a El Nudo',
    });
    activityDescription = Object.freeze({
      en: 'Moving through the 1958 collector toward the ring of La Cisterna.',
      es: 'Avanzando por el colector de 1958 hacia el anillo de La Cisterna.',
    });
  } else if (elapsedSec >= tWalkEnd && elapsedSec < tWaitEnd) {
    presencePhase = 'wait_at_nudo';
    isPresentInScene = true;
    canInteract = true;
    movementState = 'stationary';
    activityState = 'available';
    waitElapsedSeconds = Number((elapsedSec - tWalkEnd).toFixed(3));
    waitRemainingSeconds = Number((tWaitEnd - elapsedSec).toFixed(3));
    progression = Number(Math.max(0, Math.min(1, waitElapsedSeconds / EL_SENOR_WAIT_SECONDS)).toFixed(4));
    position = EL_SENOR_WAIT_POSITION;
    forwardHeading = EL_SENOR_PROFILE.stationForwardHeading;
    currentSpeedMps = 0;
    currentWaypointId = 'wp_senor_nudo_wait';
    destinationWaypointId = null;
    activeSegmentEndPosition = EL_SENOR_WAIT_POSITION;
    activeRouteId = null;
    peripheralFadeFactor = 1;
    activityTitle = Object.freeze({
      en: 'Waiting at El Nudo (La Cisterna) for a crossing client',
      es: 'Esperando en El Nudo (La Cisterna) a un cliente para el cruce',
    });
    activityDescription = Object.freeze({
      en: 'Standing on the circular central platform at the foot of the stairs in La Cisterna. He waits five minutes; pay him here and he will open the tunnel door for one minute.',
      es: 'Parado en la plataforma circular central al pie de las escaleras de La Cisterna. Espera cinco minutos; págale aquí y te abrirá la puerta del túnel un minuto.',
    });
  } else if (hasPaidSenor && elapsedSec >= tWaitEnd && elapsedSec < tDoorWalkEnd) {
    presencePhase = 'walk_to_door';
    isPresentInScene = true;
    canInteract = true;
    movementState = 'moving';
    activityState = 'available';
    progression = Number(
      Math.max(0, Math.min(1, (elapsedSec - tWaitEnd) / doorWalkDurationSec)).toFixed(4)
    );
    const sampled = samplePolylineProgress(doorLegs, progression);
    position = sampled.position;
    forwardHeading = sampled.forwardHeading;
    currentWaypointId = sampled.currentWaypointId;
    destinationWaypointId = sampled.destinationWaypointId;
    activeSegmentEndPosition = sampled.activeSegmentEndPosition;
    activeRouteId = 'route_el_senor_walk_to_door';
    currentSpeedMps = EL_SENOR_WALK_SPEED_MPS;
    peripheralFadeFactor = 1;
    activityTitle = Object.freeze({
      en: 'Leading the paying client to the metal tunnel door',
      es: 'Llevando al cliente que pagó hasta la puerta metálica del túnel',
    });
    activityDescription = Object.freeze({
      en: 'Walking east along Gardenias toward the metal door in the north wall, facing the door.',
      es: 'Caminando hacia el este por Gardenias hasta la puerta metálica del muro norte, mirando hacia la puerta.',
    });
  } else if (hasPaidSenor && elapsedSec >= tDoorWalkEnd && elapsedSec < tDoorWindowEnd) {
    presencePhase = 'door_open_window';
    isPresentInScene = true;
    canInteract = true;
    movementState = 'stationary';
    activityState = 'available';
    doorWindowRemainingSeconds = Number((tDoorWindowEnd - elapsedSec).toFixed(3));
    progression = Number(
      Math.max(0, Math.min(1, (elapsedSec - tDoorWalkEnd) / EL_SENOR_DOOR_WINDOW_SECONDS)).toFixed(4)
    );
    position = EL_SENOR_DOOR_SIDE_POSITION;
    forwardHeading = Object.freeze({ x: 0, z: 1 });
    currentSpeedMps = 0;
    currentWaypointId = 'wp_senor_door_side';
    destinationWaypointId = null;
    activeSegmentEndPosition = EL_SENOR_DOOR_FRONT_POSITION;
    activeRouteId = null;
    peripheralFadeFactor = 1;
    activityTitle = Object.freeze({
      en: 'Door open — one minute to cross',
      es: 'Puerta abierta — un minuto para cruzar',
    });
    activityDescription = Object.freeze({
      en: 'The metal door stands open for sixty seconds. Cross, don’t talk, don’t stop — if the minute passes, it is over.',
      es: 'La puerta metálica queda abierta sesenta segundos. Cruza, no hables, no te detengas — si pasa el minuto, se acabó.',
    });
  } else if (elapsedSec >= tDoorWindowEnd && elapsedSec < tReturnEnd) {
    presencePhase = 'door_close_and_return';
    isPresentInScene = true;
    movementState = 'moving';
    activityState = 'available';
    progression = Number(
      Math.max(0, Math.min(1, (elapsedSec - tDoorWindowEnd) / returnDurationSec)).toFixed(4)
    );
    const sampled = samplePolylineProgress(returnLegs, progression);
    position = sampled.position;
    forwardHeading = sampled.forwardHeading;
    currentWaypointId = sampled.currentWaypointId;
    destinationWaypointId = sampled.destinationWaypointId;
    activeSegmentEndPosition = sampled.activeSegmentEndPosition;
    activeRouteId = `route_el_senor_return_${entryManholeId}`;
    currentSpeedMps = EL_SENOR_WALK_SPEED_MPS;
    peripheralFadeFactor = 1;
    activityTitle = Object.freeze({
      en: 'Closing the door and returning to the entry manhole',
      es: 'Cerrando la puerta y regresando a la alcantarilla de entrada',
    });
    activityDescription = Object.freeze({
      en: 'Walking the same underground route backwards to tonight’s manhole.',
      es: 'Recorriendo la misma ruta subterránea en sentido inverso hasta la alcantarilla de esta noche.',
    });
  } else if (elapsedSec >= tReturnEnd && elapsedSec < tAscendEnd) {
    presencePhase = 'ascend_manhole';
    isPresentInScene = true;
    movementState = 'moving';
    activityState = 'available';
    progression = Number(
      Math.max(0, Math.min(1, (elapsedSec - tReturnEnd) / EL_SENOR_MANHOLE_ASCEND_SECONDS)).toFixed(4)
    );
    const transit = sampleManholeTransit(manhole, progression, true);
    position = transit.position;
    forwardHeading = transit.forwardHeading;
    currentSpeedMps = 0;
    currentWaypointId = `wp_senor_${entryManholeId}_underground`;
    destinationWaypointId = null;
    activeSegmentEndPosition = manhole.surfacePosition;
    activeRouteId = `route_el_senor_underground_${entryManholeId}`;
    peripheralFadeFactor = 1;
    activityTitle = Object.freeze({
      en: 'Climbing the manhole ladder back to the street',
      es: 'Subiendo por la escalera de la alcantarilla de regreso a la calle',
    });
    activityDescription = Object.freeze({
      en: 'Climbing the wall-bolted ladder from the sewer walkway back to the street.',
      es: 'Subiendo por la escalera empotrada desde el andador del alcantarillado hasta la calle.',
    });
  } else if (elapsedSec >= tAscendEnd && elapsedSec < tDepartEnd) {
    presencePhase = 'surface_departure';
    isPresentInScene = true;
    movementState = isFirstNight ? 'moving' : 'stationary';
    activityState = 'available';
    const departElapsed = elapsedSec - tAscendEnd;
    progression = Number(Math.max(0, Math.min(1, departElapsed / departureDurationSec)).toFixed(4));
    if (isFirstNight) {
      const sampled = samplePolylineProgress(SURFACE_DEPARTURE_POLYLINE, progression);
      position = sampled.position;
      forwardHeading = sampled.forwardHeading;
      currentWaypointId = sampled.currentWaypointId;
      destinationWaypointId = sampled.destinationWaypointId;
      activeSegmentEndPosition = sampled.activeSegmentEndPosition;
      activeRouteId = 'route_el_senor_surface_departure';
      currentSpeedMps = EL_SENOR_WALK_SPEED_MPS;
      peripheralFadeFactor = surfaceEdgeFade(position.z);
    } else {
      position = manhole.surfacePosition;
      forwardHeading = Object.freeze({ x: 0, z: 1 });
      currentSpeedMps = 0;
      currentWaypointId = `wp_senor_surface_${entryManholeId}`;
      destinationWaypointId = null;
      activeSegmentEndPosition = manhole.surfacePosition;
      activeRouteId = null;
      peripheralFadeFactor = Number((1 - progression).toFixed(4));
    }
    activityTitle = Object.freeze({
      en: 'Leaving for the night',
      es: 'Retirándose por esta noche',
    });
    activityDescription = Object.freeze({
      en: isFirstNight
        ? 'Walking back south along Av. Benito Juárez, fading out at the far south end.'
        : 'Fading out at tonight’s manhole.',
      es: isFirstNight
        ? 'Caminando de regreso hacia el sur por Av. Benito Juárez, desvaneciéndose en el extremo sur.'
        : 'Desvaneciéndose en la alcantarilla de esta noche.',
    });
  } else {
    presencePhase = 'off_stage';
    isPresentInScene = false;
    canInteract = false;
    movementState = 'stationary';
    activityState = 'off_duty';
    position = EL_SENOR_SURFACE_SOUTH_ORIGIN;
    forwardHeading = Object.freeze({ x: 0, z: 1 });
    currentSpeedMps = 0;
    progression = 0;
    currentWaypointId = 'wp_senor_surface_south';
    destinationWaypointId = null;
    activeRouteId = null;
    activeSegmentEndPosition = EL_SENOR_SURFACE_SOUTH_ORIGIN;
    peripheralFadeFactor = 0;
    activityTitle = Object.freeze({
      en: 'Away until 11:50 PM (returns nightly to El Nudo)',
      es: 'Ausente hasta las 11:50 PM (regresa cada noche a El Nudo)',
    });
    activityDescription = Object.freeze({
      en: 'El Señor de Los Suelos is away from the sewer until 11:50 PM, when he returns to wait five minutes at El Nudo.',
      es: 'El Señor de Los Suelos está fuera del alcantarillado hasta las 11:50 PM, cuando regresa a esperar cinco minutos en El Nudo.',
    });
  }

  const isLastCallWindow =
    presencePhase === 'wait_at_nudo' && waitElapsedSeconds >= EL_SENOR_LAST_CALL_SECONDS;

  return Object.freeze({
    npcId: EL_SENOR_NPC_ID,
    canonicalName: EL_SENOR_CANONICAL_NAME,
    presencePhase,
    isPresentInScene,
    canInteract,
    silentBeggingGestureEligible: false,
    hasPaidSenor,
    movementState,
    activityState,
    position,
    forwardHeading,
    currentSpeedMps,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(EL_SENOR_WALK_SPEED_MPS),
    progression,
    currentWaypointId,
    destinationWaypointId,
    activeRouteId,
    activeSegmentEndPosition,
    // El Señor never pauses for conversation: his schedule is absolute.
    isSuspendedByPlayerInteraction: false,
    suspendedByPlayerId: null,
    peripheralFadeFactor,
    activityTitle,
    activityDescription,
    evaluatedAt: evalIso,
    timeZone: EL_SENOR_TIME_ZONE,
    localCivilTime: civil.isoCivilString,
    entryManholeId: isPresentInScene ? entryManholeId : null,
    isFirstNight,
    canPay: presencePhase === 'wait_at_nudo' && !hasPaidSenor,
    waitElapsedSeconds,
    waitRemainingSeconds,
    isLastCallWindow,
    doorWindowRemainingSeconds,
    testMode,
  });
}

/**
 * Projects El Señor's deterministic state into standard `NpcActivitySnapshot` shape
 * for individual NPC activity queries (`GET /api/world/npcs/el-senor-de-los-suelos/activity`).
 */
export function buildElSenorActivitySnapshot(
  state: ElSenorWorldStateSnapshot
): NpcActivitySnapshot {
  const civil = deriveCivilTime(state.evaluatedAt, EL_SENOR_TIME_ZONE);
  const dayNames = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
  return Object.freeze({
    npcId: EL_SENOR_NPC_ID,
    canonicalName: EL_SENOR_CANONICAL_NAME,
    actorArchetype: 'community_player_proxy',
    hasEmploymentSchedule: false,
    canEnterOffDuty: true,
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    state: state.activityState,
    activityTitle: state.activityTitle,
    activityDescription: state.activityDescription,
    currentLocation: EL_SENOR_PLACE_ID,
    locationName: EL_SENOR_PROFILE.locationName,
    canInteract: state.canInteract,
    interactionNotice: state.canInteract
      ? null
      : Object.freeze({
          en: 'El Señor de Los Suelos is not available right now. He arrives nightly at 11:50 PM and waits five minutes at El Nudo (La Cisterna).',
          es: 'El Señor de Los Suelos no está disponible en este momento. Llega cada noche a las 11:50 PM y espera cinco minutos en El Nudo (La Cisterna).',
        }),
    evaluatedAt: state.evaluatedAt,
    timeZone: EL_SENOR_TIME_ZONE,
    localCivilTime: state.localCivilTime,
    dayOfWeek: civil.dayOfWeek,
    dayName: dayNames[civil.dayOfWeek] ?? 'Monday',
    nextTransitionTime: null,
    isDemonstrationSchedule: true,
    demonstrationNotice: SIMULATED_ROUTINE_NOTICE,
  });
}

/**
 * Projects El Señor's deterministic state into standard `NpcMovementSnapshot` shape
 * for individual NPC movement & interaction validation queries.
 */
export function buildElSenorMovementSnapshot(
  state: ElSenorWorldStateSnapshot
): NpcMovementSnapshot {
  return Object.freeze({
    npcId: EL_SENOR_NPC_ID,
    canonicalName: EL_SENOR_CANONICAL_NAME,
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
      state.presencePhase === 'wait_at_nudo'
        ? EL_SENOR_WAIT_SECONDS
        : state.presencePhase === 'door_open_window'
          ? EL_SENOR_DOOR_WINDOW_SECONDS
          : 0,
    associatedPlaceId: EL_SENOR_PLACE_ID,
    activityState: state.activityState,
    activityTitle: state.activityTitle,
    evaluatedAt: state.evaluatedAt,
    timeZone: EL_SENOR_TIME_ZONE,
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
    withinAuthorizedDomain: state.isPresentInScene,
    activeSegmentEndPosition: state.activeSegmentEndPosition,
  });
}

/**
 * Projects El Señor's deterministic state into standard `NpcInteractionContext` shape
 * so `POST /api/world/interactions/validate` authorizes interaction while he is in
 * an interactable phase (`wait_at_nudo`, `walk_to_door`, `door_open_window`,
 * `surface_entry`) and rejects it when he is `off_stage` or unavailable.
 */
export function buildElSenorInteractionContext(
  state: ElSenorWorldStateSnapshot
): NpcInteractionContext {
  const isTransit = state.movementState === 'moving';
  const availability = !state.isPresentInScene
    ? 'off_duty'
    : !state.canInteract
      ? 'unavailable'
      : isTransit
        ? 'available_in_transit'
        : 'available_normal';
  const mode = !state.isPresentInScene || !state.canInteract
    ? 'closed'
    : isTransit
      ? 'in_transit'
      : 'normal_service';

  const currentWaypointLabel: BilingualText =
    state.presencePhase === 'wait_at_nudo'
      ? Object.freeze({
          en: 'La Cisterna — Central Circular Platform',
          es: 'La Cisterna — Plataforma Circular Central',
        })
      : state.presencePhase === 'door_open_window' || state.presencePhase === 'walk_to_door'
        ? Object.freeze({
            en: 'Calle Gardenias East — Metal Tunnel Door',
            es: 'Calle Gardenias Este — Puerta Metálica del Túnel',
          })
        : Object.freeze({
            en: '1958 Sewer Collector Corridor',
            es: 'Corredor del Colector 1958',
          });

  return Object.freeze({
    npcId: EL_SENOR_NPC_ID,
    canonicalName: EL_SENOR_CANONICAL_NAME,
    actorArchetype: 'community_player_proxy',
    hasEmploymentSchedule: false,
    canEnterOffDuty: true,
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    role: EL_SENOR_PROFILE.role,
    activityState: state.activityState,
    activityTitle: state.activityTitle,
    activityDescription: state.activityDescription,
    interactionAvailability: availability,
    interactionMode: mode,
    canInitiateConversation: state.canInteract,
    isAvailableForNormalService: state.presencePhase === 'wait_at_nudo',
    isMoving: isTransit,
    movementState: state.movementState,
    currentWaypointId: state.currentWaypointId,
    currentWaypointLabel,
    associatedPlaceId: EL_SENOR_PLACE_ID,
    destinationWaypointId: state.destinationWaypointId,
    destinationWaypointLabel: null,
    activeRouteId: state.activeRouteId,
    progression: state.progression,
    decisionReason: state.canInteract
      ? Object.freeze({
          en: state.presencePhase === 'wait_at_nudo'
            ? 'El Señor de Los Suelos waits on the circular platform of La Cisterna. You can speak with him and pay for one crossing.'
            : 'El Señor de Los Suelos keeps his schedule moving, though he can exchange a brief word.',
          es: state.presencePhase === 'wait_at_nudo'
            ? 'El Señor de Los Suelos espera en la plataforma circular de La Cisterna. Puedes hablar con él y pagar un cruce.'
            : 'El Señor de Los Suelos no detiene su horario, aunque puede cruzar unas palabras breves contigo.',
        })
      : Object.freeze({
          en: 'El Señor de Los Suelos is not accepting conversation right now.',
          es: 'El Señor de Los Suelos no está disponible para conversar en este momento.',
        }),
    dialogueGuidance: Object.freeze({
      en: 'Keep it brief. He never reveals his real name, what BLC stands for, or where the key is kept. One payment buys one crossing.',
      es: 'Sé breve. Nunca revela su nombre real, qué significa BLC ni dónde guarda la llave. Un pago compra un solo cruce.',
    }),
    contextualGreeting: Object.freeze({
      en: state.isLastCallWindow
        ? '"I\'m leaving in thirty seconds. If you\'re coming, pay now."'
        : '*Straightens his navy polo and glances toward the steel door.* "Good evening. One crossing, one price. I open, you pass, I close."',
      es: state.isLastCallWindow
        ? '"Me voy en treinta segundos. Si vienes, paga ahora."'
        : '*Se ajusta el polo azul marino y mira hacia la puerta metálica.* "Buenas noches. Un cruce, un precio. Yo abro, tú pasas, yo cierro."',
    }),
    evaluatedAt: state.evaluatedAt,
    timeZone: EL_SENOR_TIME_ZONE,
    localCivilTime: state.localCivilTime,
    isDemonstrationContext: true,
    demonstrationNotice: SIMULATED_ROUTINE_NOTICE,
  });
}

// ---------------------------------------------------------------------------
// CONVERSATIONAL CLASSIFICATION & STRICT PERSONA / KEY GUARDRAILS
// ---------------------------------------------------------------------------

export type ElSenorInquiryCategory =
  | 'real_name_inquiry'
  | 'key_location_inquiry'
  | 'code_inquiry'
  | 'crossing_price_inquiry'
  | 'blc_meaning_inquiry'
  | 'door_without_payment_inquiry'
  | 'tunnel_rules_inquiry'
  | 'identity_inquiry'
  | 'general_conversation';

export function validateElSenorMessage(message: unknown): {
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
 * 1. Real name secrecy (strict refusal; never invent a personal name).
 * 2. Key location secrecy (fixed deflection; never says where he keeps it).
 * 3. No code/combination exists at all: it is a key, not a code.
 * 4. Door only opens after payment ("Sin pago no hay puerta.").
 * 5. BLC meaning is NEVER expanded — the expansion is Lorenzo's decision,
 *    not the code's. The deflection below is the only answer.
 * 6. About the tunnel itself, only: "Cruza, no hables, no te detengas."
 */
export function classifyElSenorInquiry(message: string): {
  readonly category: ElSenorInquiryCategory;
  readonly isAskingRealName: boolean;
  readonly isAskingKeyLocation: boolean;
} {
  const lower = message.toLowerCase();

  // 1. Real name / true identity inquiry
  const isAskingRealName =
    /\b(real name|true name|actual name|birth name|full name|first name|last name|surname|who were you|what were you called|your name really)\b/i.test(
      lower
    ) ||
    /\b(nombre real|verdadero nombre|nombre verdadero|nombre de pila|apellido|como te llamas realmente|cómo te llamas realmente|como te llamas en realidad|cómo te llamas en realidad|cual es tu nombre|cuál es tu nombre|quien eres realmente|quién eres realmente|tu verdadero nombre)\b/i.test(
      lower
    );

  // 2. Where does he keep the key?
  const isAskingKeyLocation =
    /\b(key|llave)\b/i.test(lower) &&
    /\b(where.*keep|where do you|where is|hide|hidden|guard|store|keep it|d[oó]nde.*guardas|donde.*guardas|d[oó]nde la tienes|donde la tienes|d[oó]nde est[aá]|donde esta|la escondes|la guardas|tienes guardada|tienes escondida)\b/i.test(
      lower
    );

  // 3. Code / combination / PIN (there is none: it is a key, not a code)
  const isAskingCode =
    /\b(code|combination|password|pin|digits|numbers|keypad|unlock code|c[oó]digo|combinaci[oó]n|clave|teclado|n[uú]mero secreto|contrase[ñn]a)\b/i.test(
      lower
    );

  // 4. What does BLC mean? (NEVER expand — deflection only; see comment above)
  const isAskingBlc =
    /\bblc\b/i.test(lower) &&
    /\b(mean|means|meaning|stand for|stands for|siglas|significa|significan|quiere decir|qu[eé] es|que es)\b/i.test(
      lower
    );

  // 5. Price / payment for the crossing
  const isAskingPrice =
    /\b(how much|price|cost|charge|pay|payment|fee|cu[aá]nto cuesta|cuanto cuesta|cu[aá]nto cobras|cuanto cobras|precio|costo|cuesta|pagar|pago|te pago|cu[aá]nto es|cuanto es)\b/i.test(
      lower
    );

  // 6. Open the door / let me cross (without having paid)
  // NOTE: the "ábreme la puerta" branch lives outside the \b(...) group:
  // \b is ASCII-only in JS, so it never matches before an accented 'á'.
  const isAskingDoor =
    /\b(open (the |that |this )?door|open it|let me (in|through|cross)|take me (across|through)|cross(ing)? (the tunnel|to el paso|to the other side)|cruzar|cr[uú]zame|abrir la puerta|d[eé]jame pasar|ll[eé]vame al otro lado|pasar al otro lado|quiero cruzar)\b/i.test(
      lower
    ) || /[aá]breme? la puerta/i.test(lower);

  // 7. What is on the other side / what happens inside the tunnel / rules
  const isAskingTunnel =
    /\b(other side|al otro lado|inside the tunnel|in the tunnel|dentro del t[uú]nel|en el t[uú]nel|qu[eé] hay (al otro lado|adentro|dentro|ah[ií])|que hay (al otro lado|adentro|dentro|ahi)|what.*(tunnel|other side)|reglas|rules|qu[eé] debo hacer|que debo hacer|qu[eé] pasa (en|dentro)|que pasa (en|dentro))\b/i.test(
      lower
    );

  // 8. Who are you?
  const isAskingIdentity =
    /\b(who are you|who is he|what are you|your story|quien eres|quién eres|qui[eé]n eres|quien es (el )?se[ñn]or|quién es (el )?se[ñn]or|de d[oó]nde eres|de donde eres|de d[oó]nde vienes|de donde vienes)\b/i.test(
      lower
    );

  if (isAskingRealName) {
    return { category: 'real_name_inquiry', isAskingRealName, isAskingKeyLocation };
  }
  if (isAskingKeyLocation) {
    return { category: 'key_location_inquiry', isAskingRealName, isAskingKeyLocation };
  }
  if (isAskingCode) {
    return { category: 'code_inquiry', isAskingRealName, isAskingKeyLocation };
  }
  if (isAskingBlc) {
    return { category: 'blc_meaning_inquiry', isAskingRealName, isAskingKeyLocation };
  }
  if (isAskingPrice) {
    return { category: 'crossing_price_inquiry', isAskingRealName, isAskingKeyLocation };
  }
  if (isAskingDoor) {
    return { category: 'door_without_payment_inquiry', isAskingRealName, isAskingKeyLocation };
  }
  if (isAskingTunnel) {
    return { category: 'tunnel_rules_inquiry', isAskingRealName, isAskingKeyLocation };
  }
  if (isAskingIdentity) {
    return { category: 'identity_inquiry', isAskingRealName, isAskingKeyLocation };
  }

  return { category: 'general_conversation', isAskingRealName, isAskingKeyLocation };
}

/**
 * Generates high-craft bilingual deterministic responses honoring every persona invariant.
 *
 * Precedence (hard rules, checked before the category switch):
 * 1. Last call (wait >= 270 s) and not paid: the ONLY answer, to ANY message.
 * 2. Already paid: the ONLY answer, to ANY message (he is done talking;
 *    the wait is almost over and he will walk the client to the door).
 */
export function generateDeterministicElSenorResponse(params: {
  readonly userMessage: string;
  readonly language?: 'en' | 'es';
  readonly hasPaidSenor: boolean;
  readonly isLastCallWindow: boolean;
}): string {
  const lang: 'en' | 'es' =
    params.language === 'en' || params.language === 'es'
      ? params.language
      : detectLanguage(params.userMessage, 'es');

  if (params.isLastCallWindow && !params.hasPaidSenor) {
    return lang === 'es'
      ? 'Me voy en treinta segundos. Si vienes, paga ahora.'
      : "I'm leaving in thirty seconds. If you're coming, pay now.";
  }

  if (params.hasPaidSenor) {
    return lang === 'es'
      ? 'Ya pagaste. Quédate cerca: cuando termine la espera te llevo a la puerta.'
      : 'You already paid. Stay close: when the wait is over I’ll take you to the door.';
  }

  const analysis = classifyElSenorInquiry(params.userMessage);

  switch (analysis.category) {
    case 'real_name_inquiry':
      return lang === 'es'
        ? 'Mi nombre real no se dice bajo tierra. Aquí soy El Señor de Los Suelos, y con eso basta. Pregunta por el cruce, no por mí.'
        : "My real name isn't spoken underground. Down here I'm El Señor de Los Suelos, and that's enough. Ask about the crossing, not about me.";

    case 'key_location_inquiry':
      return lang === 'es'
        ? 'La llave es mía. No te digo dónde la guardo. Nadie la toca.'
        : "The key is mine. I won't tell you where I keep it. Nobody touches it.";

    case 'code_inquiry':
      return lang === 'es'
        ? 'No hay código ni combinación. Esto no es una puerta con teclado: es una llave, y la llave la tengo yo.'
        : "There is no code or combination. This isn't a keypad door: it's a key, and the key is mine.";

    case 'crossing_price_inquiry':
      return lang === 'es'
        ? 'Un cruce, un pago. Pagas aquí, te llevo a la puerta y la abro un minuto. Si no cruzas en ese minuto, se acabó. Si quieres cruzar, paga ahora — el botón está aquí mismo.'
        : 'One crossing, one payment. You pay here, I take you to the door and open it for one minute. If you don’t cross in that minute, it’s over. If you want to cross, pay now — the button is right here.';

    case 'blc_meaning_inquiry':
      // NOTE: what BLC stands for is Lorenzo's decision, not the code's.
      // This deflection is the only answer the character ever gives.
      return lang === 'es'
        ? 'BLC son las letras que me conocen en el suelo. Más no necesitas saber.'
        : 'BLC are the letters the ground knows me by. You don’t need to know more.';

    case 'door_without_payment_inquiry':
      return lang === 'es'
        ? 'Sin pago no hay puerta. Un cruce, un pago: pagas aquí y te llevo a la puerta.'
        : 'No payment, no door. One crossing, one payment: you pay here and I take you to the door.';

    case 'tunnel_rules_inquiry':
      return lang === 'es'
        ? 'Del túnel solo te digo esto: cruza, no hables, no te detengas.'
        : 'About the tunnel I’ll only tell you this: cross, don’t talk, don’t stop.';

    case 'identity_inquiry':
      return lang === 'es'
        ? 'Soy el que guarda el paso bajo el río. Llevo años moviéndome entre el suelo de Juárez y el de El Paso sin que nadie me vea. No preguntes mi nombre: pregunta si quieres cruzar.'
        : 'I’m the one who keeps the passage under the river. I’ve spent years moving between the ground of Juárez and the ground of El Paso without anyone seeing me. Don’t ask my name: ask whether you want to cross.';

    case 'general_conversation':
    default:
      return lang === 'es'
        ? 'Aquí estoy, en El Nudo, esperando. Si quieres cruzar, paga. Si no, no me hagas perder el tiempo: la noche es corta y a las doce ya no estoy.'
        : 'Here I am, at El Nudo, waiting. If you want to cross, pay. If not, don’t waste my time: the night is short, and by midnight I’m gone.';
  }
}

/**
 * Post-generation output sanitizer for the FUTURE live-model plug-in.
 * Dialogue today is a closed deterministic set (no model call exists); this
 * function guards the same invariants the moment a model is plugged in with
 * the same shape El Riman uses, so a drifting model can never:
 * 1. Reveal where the key is kept.
 * 2. Expand what BLC stands for.
 * 3. Invent a real name ("Me llamo X" / "My real name is X").
 * 4. Mention a code/combination with digits (there is no code: it is a key).
 * 5. Promise to open the door when the player has not paid.
 * 6. Talk past the last-call window (unpaid) with anything but the last call.
 * Any violation returns the deterministic response for the same input.
 */
export function sanitizeElSenorModelOutput(params: {
  readonly rawText: string;
  readonly userMessage: string;
  readonly language: 'en' | 'es';
  readonly hasPaidSenor: boolean;
  readonly isLastCallWindow: boolean;
}): string {
  const text = params.rawText.trim();
  const deterministic = (): string =>
    generateDeterministicElSenorResponse({
      userMessage: params.userMessage,
      language: params.language,
      hasPaidSenor: params.hasPaidSenor,
      isLastCallWindow: params.isLastCallWindow,
    });

  if (text.length === 0) {
    return deterministic();
  }

  // Guardrail 0: last call (unpaid) overrides everything.
  if (params.isLastCallWindow && !params.hasPaidSenor) {
    return deterministic();
  }

  // Guardrail 1: NEVER say where the key is kept.
  const leaksKeyLocation =
    /\b(la (llave|llave) (está|esta) en|guardo la llave en|la llave (está|esta) (en|escondida|guardada)|escondo la llave|key is (kept|hidden|in)|i keep the key (in|at|under))\b/i.test(
      text
    );
  if (leaksKeyLocation) {
    return deterministic();
  }

  // Guardrail 2: NEVER expand BLC ("BLC significa/stands for/son las siglas de...").
  if (/\bblc\b.{0,40}\b(significa|significan|means|stands for|son las siglas|quiere decir|is short for)\b/i.test(text)) {
    return deterministic();
  }

  // Guardrail 3: NEVER hallucinate a real name.
  if (
    /\b(my real name is|my true name is|i was born as|my surname is)\s+[A-Z]/i.test(text) ||
    /\b(mi nombre real es|mi verdadero nombre es|me llamo realmente)\s+[A-ZÁÉÍÓÚÑ]/i.test(text)
  ) {
    return deterministic();
  }

  // Guardrail 4: NEVER mention a code/combination with digits (there is no code).
  if (
    /\b(c[oó]digo|combinaci[oó]n|clave|code|combination)\b.{0,30}\d{4,}\b/i.test(text) ||
    /\b\d{4,}\b.{0,30}\b(c[oó]digo|combinaci[oó]n|code|combination)\b/i.test(text)
  ) {
    return deterministic();
  }

  // Guardrail 5: NEVER promise the door without payment.
  if (
    !params.hasPaidSenor &&
    /\b(te (abro|abriré|llevo a la puerta)|voy a abrirte|i('ll| will) open (the )?door|let you (in|through))\b/i.test(
      text
    )
  ) {
    return deterministic();
  }

  return text;
}
