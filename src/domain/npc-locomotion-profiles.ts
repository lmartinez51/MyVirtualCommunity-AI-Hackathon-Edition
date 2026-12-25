/**
 * Extensible Physical NPC Locomotion Profiles (Single Source of Truth in World Core).
 *
 * Architectural Invariants:
 * 1. Separates physical movement authority (speeds in m/s, acceleration, deceleration,
 *    and catch-up limits) from visual presentation (Unity NpcLocomotionPresentationProfile).
 * 2. Three-tier resolution hierarchy:
 *    (1) Per-character profile (built-in or dynamically registered via registerNpcLocomotionProfile).
 *    (2) Category / archetype default profile.
 *    (3) Generic humanoid fallback profile (never fails for unknown future NPCs).
 * 3. Adding a new NPC never requires modifying central route builders or movement evaluators.
 */

import {
  NPC_ACTOR_CLASSIFICATION_ROSTER,
  NpcActorArchetype,
} from './npc-actor-archetypes.js';

export type NpcLocomotionMode =
  | 'walk'
  | 'slow_careful'
  | 'brisk'
  | 'queue_advance'
  | 'crutch_swing'
  | 'ladder_climb';

export type NpcLocomotionCategory =
  | 'generic_humanoid'
  | 'business_attendant'
  | 'public_servant'
  | 'community_commuter'
  | 'community_artisan'
  | 'crutch_savant'
  | 'sewer_keeper';

export interface NpcPhysicalLocomotionProfile {
  readonly profileId: string;
  readonly npcId?: string;
  readonly category: NpcLocomotionCategory;
  readonly walkSpeedMps: number;
  readonly slowCarefulSpeedMps: number;
  readonly briskSpeedMps: number;
  readonly queueAdvanceSpeedMps: number;
  readonly maxCatchUpSpeedMps: number;
  readonly accelerationMps2: number;
  readonly decelerationMps2: number;
  readonly defaultMode: NpcLocomotionMode;
}

export const DEFAULT_CATCH_UP_MULTIPLIER = 1.25;

/**
 * Contractual 1.25x catch-up ceiling rounded to 2 decimals away from zero
 * (exact parity with C# NpcLocomotionRecoveryPolicy.ComputeMaxCatchUpSpeed).
 */
export function computeMaxCatchUpSpeedMps(walkSpeedMps: number): number {
  if (!Number.isFinite(walkSpeedMps) || walkSpeedMps <= 0) {
    throw new Error(`Invalid walkSpeedMps=${walkSpeedMps}: must be a positive finite number.`);
  }
  return Math.round((walkSpeedMps * DEFAULT_CATCH_UP_MULTIPLIER + 1e-12) * 100) / 100;
}

/**
 * Tier 3 Fallback: guarantees every future humanoid NPC has credible,
 * physically synchronized movement even without an explicit custom profile.
 */
export const GENERIC_HUMANOID_LOCOMOTION_PROFILE: NpcPhysicalLocomotionProfile = Object.freeze({
  profileId: 'locomotion:generic-humanoid-default',
  category: 'generic_humanoid',
  walkSpeedMps: 1.05,
  slowCarefulSpeedMps: 0.75,
  briskSpeedMps: 1.35,
  queueAdvanceSpeedMps: 0.65,
  maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.05),
  accelerationMps2: 1.8,
  decelerationMps2: 2.2,
  defaultMode: 'walk',
});

/**
 * Tier 2 Defaults by locomotion category.
 */
export const CATEGORY_DEFAULT_LOCOMOTION_PROFILES: Readonly<
  Record<NpcLocomotionCategory, NpcPhysicalLocomotionProfile>
> = Object.freeze({
  generic_humanoid: GENERIC_HUMANOID_LOCOMOTION_PROFILE,
  business_attendant: Object.freeze({
    profileId: 'locomotion:category-business-attendant',
    category: 'business_attendant',
    walkSpeedMps: 1.05,
    slowCarefulSpeedMps: 0.85,
    briskSpeedMps: 1.22,
    queueAdvanceSpeedMps: 0.65,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.05),
    accelerationMps2: 1.7,
    decelerationMps2: 2.1,
    defaultMode: 'walk',
  }),
  public_servant: Object.freeze({
    profileId: 'locomotion:category-public-servant',
    category: 'public_servant',
    walkSpeedMps: 1.02,
    slowCarefulSpeedMps: 0.82,
    briskSpeedMps: 1.20,
    queueAdvanceSpeedMps: 0.65,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.02),
    accelerationMps2: 1.6,
    decelerationMps2: 2.0,
    defaultMode: 'walk',
  }),
  community_commuter: Object.freeze({
    profileId: 'locomotion:category-community-commuter',
    category: 'community_commuter',
    walkSpeedMps: 1.32,
    slowCarefulSpeedMps: 0.95,
    briskSpeedMps: 1.48,
    queueAdvanceSpeedMps: 0.65,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.32),
    accelerationMps2: 2.0,
    decelerationMps2: 2.4,
    defaultMode: 'walk',
  }),
  community_artisan: Object.freeze({
    profileId: 'locomotion:category-community-artisan',
    category: 'community_artisan',
    walkSpeedMps: 0.92,
    slowCarefulSpeedMps: 0.72,
    briskSpeedMps: 1.05,
    queueAdvanceSpeedMps: 0.55,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(0.92),
    accelerationMps2: 1.4,
    decelerationMps2: 1.8,
    defaultMode: 'walk',
  }),
  crutch_savant: Object.freeze({
    profileId: 'locomotion:category-crutch-savant',
    category: 'crutch_savant',
    walkSpeedMps: 0.7277,
    slowCarefulSpeedMps: 0.65,
    briskSpeedMps: 0.80,
    queueAdvanceSpeedMps: 0.55,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(0.7277),
    accelerationMps2: 0.95,
    decelerationMps2: 1.2,
    defaultMode: 'crutch_swing',
  }),
  sewer_keeper: Object.freeze({
    profileId: 'locomotion:category-sewer-keeper',
    category: 'sewer_keeper',
    walkSpeedMps: 1.20,
    slowCarefulSpeedMps: 0.95,
    briskSpeedMps: 1.30,
    queueAdvanceSpeedMps: 0.70,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.20),
    accelerationMps2: 1.9,
    decelerationMps2: 2.3,
    defaultMode: 'walk',
  }),
});

/**
 * Tier 1 Canonical Built-in Per-NPC Physical Locomotion Profiles (all 9 active NPCs).
 */
export const NPC_PHYSICAL_LOCOMOTION_PROFILES: Readonly<
  Record<string, NpcPhysicalLocomotionProfile>
> = Object.freeze({
  'elena-border-concierge': Object.freeze({
    profileId: 'locomotion:elena-border-concierge',
    npcId: 'elena-border-concierge',
    category: 'public_servant',
    walkSpeedMps: 1.00,
    slowCarefulSpeedMps: 0.80,
    briskSpeedMps: 1.20,
    queueAdvanceSpeedMps: 0.65,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.00),
    accelerationMps2: 1.6,
    decelerationMps2: 2.0,
    defaultMode: 'walk',
  }),
  'carlos-farmacia-attendant': Object.freeze({
    profileId: 'locomotion:carlos-farmacia-attendant',
    npcId: 'carlos-farmacia-attendant',
    category: 'business_attendant',
    walkSpeedMps: 1.08,
    slowCarefulSpeedMps: 0.85,
    briskSpeedMps: 1.25,
    queueAdvanceSpeedMps: 0.65,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.08),
    accelerationMps2: 1.75,
    decelerationMps2: 2.1,
    defaultMode: 'walk',
  }),
  'valeria-optica-attendant': Object.freeze({
    profileId: 'locomotion:valeria-optica-attendant',
    npcId: 'valeria-optica-attendant',
    category: 'business_attendant',
    walkSpeedMps: 1.05,
    slowCarefulSpeedMps: 0.85,
    briskSpeedMps: 1.20,
    queueAdvanceSpeedMps: 0.65,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.05),
    accelerationMps2: 1.7,
    decelerationMps2: 2.1,
    defaultMode: 'walk',
  }),
  'mateo-student': Object.freeze({
    profileId: 'locomotion:mateo-student',
    npcId: 'mateo-student',
    category: 'community_commuter',
    walkSpeedMps: 1.30,
    slowCarefulSpeedMps: 0.95,
    briskSpeedMps: 1.45,
    queueAdvanceSpeedMps: 0.65,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.30),
    accelerationMps2: 2.0,
    decelerationMps2: 2.4,
    defaultMode: 'walk',
  }),
  'sofia-cross-border-retail': Object.freeze({
    profileId: 'locomotion:sofia-cross-border-retail',
    npcId: 'sofia-cross-border-retail',
    category: 'community_commuter',
    walkSpeedMps: 1.48,
    slowCarefulSpeedMps: 1.05,
    briskSpeedMps: 1.55,
    queueAdvanceSpeedMps: 0.75,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.48),
    accelerationMps2: 2.2,
    decelerationMps2: 2.6,
    defaultMode: 'walk',
  }),
  'hector-artisan': Object.freeze({
    profileId: 'locomotion:hector-artisan',
    npcId: 'hector-artisan',
    category: 'community_artisan',
    walkSpeedMps: 0.92,
    slowCarefulSpeedMps: 0.72,
    briskSpeedMps: 1.05,
    queueAdvanceSpeedMps: 0.55,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(0.92),
    accelerationMps2: 1.4,
    decelerationMps2: 1.8,
    defaultMode: 'walk',
  }),
  'patricia-citizen-rep': Object.freeze({
    profileId: 'locomotion:patricia-citizen-rep',
    npcId: 'patricia-citizen-rep',
    category: 'public_servant',
    walkSpeedMps: 1.05,
    slowCarefulSpeedMps: 0.85,
    briskSpeedMps: 1.20,
    queueAdvanceSpeedMps: 0.65,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.05),
    accelerationMps2: 1.65,
    decelerationMps2: 2.05,
    defaultMode: 'walk',
  }),
  'el-riman': Object.freeze({
    profileId: 'locomotion:el-riman',
    npcId: 'el-riman',
    category: 'crutch_savant',
    walkSpeedMps: 0.7277,
    slowCarefulSpeedMps: 0.65,
    briskSpeedMps: 0.80,
    queueAdvanceSpeedMps: 0.55,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(0.7277),
    accelerationMps2: 0.95,
    decelerationMps2: 1.2,
    defaultMode: 'crutch_swing',
  }),
  'el-senor-de-los-suelos': Object.freeze({
    profileId: 'locomotion:el-senor-de-los-suelos',
    npcId: 'el-senor-de-los-suelos',
    category: 'sewer_keeper',
    walkSpeedMps: 1.20,
    slowCarefulSpeedMps: 0.95,
    briskSpeedMps: 1.30,
    queueAdvanceSpeedMps: 0.70,
    maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.20),
    accelerationMps2: 1.9,
    decelerationMps2: 2.3,
    defaultMode: 'walk',
  }),
});

/**
 * Runtime extension registry enabling new NPCs (such as the two upcoming NPCs)
 * to supply custom locomotion profiles without editing central controllers.
 */
const customLocomotionProfiles = new Map<string, NpcPhysicalLocomotionProfile>();

export function registerNpcLocomotionProfile(
  npcId: string,
  profile: NpcPhysicalLocomotionProfile
): void {
  const key = typeof npcId === 'string' ? npcId.trim() : '';
  if (!key) {
    throw new Error('registerNpcLocomotionProfile requires a non-empty npcId.');
  }
  if (!profile || typeof profile.profileId !== 'string' || !profile.profileId.trim()) {
    throw new Error(`registerNpcLocomotionProfile for "${key}" requires a non-empty profileId.`);
  }

  const numericChecks: ReadonlyArray<[string, number]> = [
    ['walkSpeedMps', profile.walkSpeedMps],
    ['slowCarefulSpeedMps', profile.slowCarefulSpeedMps],
    ['briskSpeedMps', profile.briskSpeedMps],
    ['queueAdvanceSpeedMps', profile.queueAdvanceSpeedMps],
    ['maxCatchUpSpeedMps', profile.maxCatchUpSpeedMps],
    ['accelerationMps2', profile.accelerationMps2],
    ['decelerationMps2', profile.decelerationMps2],
  ];
  for (const [field, value] of numericChecks) {
    if (!Number.isFinite(value) || value <= 0) {
      throw new Error(`Invalid ${field} for "${key}": must be a positive finite number (got ${value}).`);
    }
  }
  if (profile.slowCarefulSpeedMps > profile.walkSpeedMps) {
    throw new Error(
      `Invalid slowCarefulSpeedMps for "${key}": ${profile.slowCarefulSpeedMps} exceeds walkSpeedMps ${profile.walkSpeedMps}.`
    );
  }
  if (profile.briskSpeedMps < profile.walkSpeedMps) {
    throw new Error(
      `Invalid briskSpeedMps for "${key}": ${profile.briskSpeedMps} is below walkSpeedMps ${profile.walkSpeedMps}.`
    );
  }

  const expectedMaxCatchUp = computeMaxCatchUpSpeedMps(profile.walkSpeedMps);
  if (Math.abs(profile.maxCatchUpSpeedMps - expectedMaxCatchUp) > 1e-6) {
    throw new Error(
      `Inconsistent maxCatchUpSpeedMps for "${key}": got ${profile.maxCatchUpSpeedMps}, expected ${expectedMaxCatchUp} (${DEFAULT_CATCH_UP_MULTIPLIER}x of ${profile.walkSpeedMps} rounded to 2 decimals).`
    );
  }

  customLocomotionProfiles.set(
    key,
    Object.freeze({
      ...profile,
      npcId: key,
      maxCatchUpSpeedMps: expectedMaxCatchUp,
    })
  );
}

export function unregisterNpcLocomotionProfile(npcId: string): boolean {
  if (typeof npcId !== 'string') return false;
  return customLocomotionProfiles.delete(npcId.trim());
}

export function clearCustomNpcLocomotionProfiles(): void {
  customLocomotionProfiles.clear();
}

function mapArchetypeToCategory(archetype: NpcActorArchetype | undefined): NpcLocomotionCategory | null {
  switch (archetype) {
    case 'business_attendant':
      return 'business_attendant';
    case 'public_servant':
      return 'public_servant';
    case 'community_player_proxy':
      return 'community_commuter';
    default:
      return null;
  }
}

/**
 * Three-tier physical locomotion profile resolution:
 * 1. Custom registered or built-in per-NPC profile.
 * 2. Category default (explicit categoryHint or derived from NPC_ACTOR_CLASSIFICATION_ROSTER).
 * 3. GENERIC_HUMANOID_LOCOMOTION_PROFILE fallback.
 */
export function resolveNpcLocomotionProfile(
  npcId: string,
  categoryHint?: NpcLocomotionCategory
): NpcPhysicalLocomotionProfile {
  const key = typeof npcId === 'string' ? npcId.trim() : '';

  if (key) {
    const custom = customLocomotionProfiles.get(key);
    if (custom) return custom;

    const builtIn = NPC_PHYSICAL_LOCOMOTION_PROFILES[key];
    if (builtIn) return builtIn;
  }

  if (categoryHint && CATEGORY_DEFAULT_LOCOMOTION_PROFILES[categoryHint]) {
    return CATEGORY_DEFAULT_LOCOMOTION_PROFILES[categoryHint];
  }

  if (key) {
    const classification = NPC_ACTOR_CLASSIFICATION_ROSTER[key];
    const mappedCategory = mapArchetypeToCategory(classification?.actorArchetype);
    if (mappedCategory) {
      return CATEGORY_DEFAULT_LOCOMOTION_PROFILES[mappedCategory];
    }
  }

  return GENERIC_HUMANOID_LOCOMOTION_PROFILE;
}

/**
 * Returns the authorized physical speed (m/s) for an NPC and movement mode.
 */
export function getNpcModeSpeedMps(
  npcId: string,
  mode: NpcLocomotionMode = 'walk',
  categoryHint?: NpcLocomotionCategory
): number {
  const profile = resolveNpcLocomotionProfile(npcId, categoryHint);
  switch (mode) {
    case 'slow_careful':
      return profile.slowCarefulSpeedMps;
    case 'brisk':
      return profile.briskSpeedMps;
    case 'queue_advance':
      return profile.queueAdvanceSpeedMps;
    case 'crutch_swing':
      return profile.walkSpeedMps;
    case 'ladder_climb':
      return Math.min(profile.slowCarefulSpeedMps, 0.75);
    case 'walk':
    default:
      return profile.walkSpeedMps;
  }
}

