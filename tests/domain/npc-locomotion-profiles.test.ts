import { describe, it, afterEach } from 'node:test';
import assert from 'node:assert/strict';
import {
  GENERIC_HUMANOID_LOCOMOTION_PROFILE,
  CATEGORY_DEFAULT_LOCOMOTION_PROFILES,
  NPC_PHYSICAL_LOCOMOTION_PROFILES,
  DEFAULT_CATCH_UP_MULTIPLIER,
  computeMaxCatchUpSpeedMps,
  resolveNpcLocomotionProfile,
  getNpcModeSpeedMps,
  registerNpcLocomotionProfile,
  unregisterNpcLocomotionProfile,
  clearCustomNpcLocomotionProfiles,
  CORRIDOR_ROUTES,
  NPC_MOVEMENT_PROFILES,
  BRIDGE_PATROL_PROFILES,
  BUSINESS_LOCAL_AUTONOMY_PROFILES,
  EL_RIMAN_CRUTCH_SPEED_MPS,
} from '../../src/domain/index.js';
import { EL_SENOR_WALK_SPEED_MPS } from '../../src/domain/el-senor-de-los-suelos-character.js';

describe('Unified Extensible NPC Locomotion Profiles', () => {
  afterEach(() => {
    clearCustomNpcLocomotionProfiles();
  });

  it('defines calibrated physical profiles for all 9 active NPCs within target ranges', () => {
    const ranges: Record<string, [number, number]> = {
      'elena-border-concierge': [0.90, 1.10],
      'carlos-farmacia-attendant': [0.90, 1.15],
      'valeria-optica-attendant': [0.90, 1.15],
      'mateo-student': [1.20, 1.40],
      'sofia-cross-border-retail': [1.30, 1.55],
      'hector-artisan': [0.80, 1.00],
      'patricia-citizen-rep': [0.95, 1.15],
      'el-riman': [0.65, 0.80],
      'el-senor-de-los-suelos': [1.10, 1.30],
    };

    for (const [npcId, [minV, maxV]] of Object.entries(ranges)) {
      const profile = NPC_PHYSICAL_LOCOMOTION_PROFILES[npcId];
      assert.ok(profile, `Missing physical profile for ${npcId}`);
      assert.ok(
        profile.walkSpeedMps >= minV && profile.walkSpeedMps <= maxV,
        `${npcId} walkSpeedMps=${profile.walkSpeedMps} outside [${minV}, ${maxV}]`
      );
      assert.strictEqual(
        profile.maxCatchUpSpeedMps,
        computeMaxCatchUpSpeedMps(profile.walkSpeedMps),
        `${npcId} must adhere strictly to unified ${DEFAULT_CATCH_UP_MULTIPLIER}x catch-up policy`
      );
      assert.ok(profile.maxCatchUpSpeedMps >= profile.walkSpeedMps);
      assert.ok(profile.maxCatchUpSpeedMps <= 1.86, `${npcId} catch-up cap should remain natural (<=1.86)`);
      assert.ok(profile.slowCarefulSpeedMps <= profile.walkSpeedMps);
      assert.ok(profile.briskSpeedMps >= profile.walkSpeedMps);
      assert.ok(profile.queueAdvanceSpeedMps > 0 && profile.queueAdvanceSpeedMps < profile.walkSpeedMps);
    }

    assert.strictEqual(EL_RIMAN_CRUTCH_SPEED_MPS, NPC_PHYSICAL_LOCOMOTION_PROFILES['el-riman']!.walkSpeedMps);
    assert.strictEqual(EL_SENOR_WALK_SPEED_MPS, NPC_PHYSICAL_LOCOMOTION_PROFILES['el-senor-de-los-suelos']!.walkSpeedMps);
    assert.strictEqual(BRIDGE_PATROL_PROFILES['mateo-student']!.preferredSpeedMps, getNpcModeSpeedMps('mateo-student', 'walk'));
    assert.strictEqual(BRIDGE_PATROL_PROFILES['sofia-cross-border-retail']!.preferredSpeedMps, getNpcModeSpeedMps('sofia-cross-border-retail', 'walk'));
    assert.strictEqual(BRIDGE_PATROL_PROFILES['hector-artisan']!.preferredSpeedMps, getNpcModeSpeedMps('hector-artisan', 'walk'));
    assert.strictEqual(BUSINESS_LOCAL_AUTONOMY_PROFILES['carlos-farmacia-attendant']!.preferredSpeedMps, getNpcModeSpeedMps('carlos-farmacia-attendant', 'walk'));
    assert.strictEqual(BUSINESS_LOCAL_AUTONOMY_PROFILES['valeria-optica-attendant']!.preferredSpeedMps, getNpcModeSpeedMps('valeria-optica-attendant', 'walk'));
  });

  it('supports 3-tier resolution and extensibility for fictitious future NPCs without editing controllers', () => {
    const futureId = 'future-npc-extensibility-01';

    // Tier 3 fallback when completely unknown
    const fallback = resolveNpcLocomotionProfile(futureId);
    assert.strictEqual(fallback.profileId, GENERIC_HUMANOID_LOCOMOTION_PROFILE.profileId);
    assert.strictEqual(getNpcModeSpeedMps(futureId, 'walk'), GENERIC_HUMANOID_LOCOMOTION_PROFILE.walkSpeedMps);

    // Tier 2 category default when categoryHint is provided
    const byCategory = resolveNpcLocomotionProfile(futureId, 'community_artisan');
    assert.strictEqual(byCategory.profileId, CATEGORY_DEFAULT_LOCOMOTION_PROFILES.community_artisan.profileId);
    assert.strictEqual(getNpcModeSpeedMps(futureId, 'walk', 'community_artisan'), 0.92);

    // Tier 1 runtime custom registration overrides category & fallback
    registerNpcLocomotionProfile(futureId, {
      profileId: 'locomotion:future-npc-custom',
      category: 'community_commuter',
      walkSpeedMps: 1.18,
      slowCarefulSpeedMps: 0.88,
      briskSpeedMps: 1.38,
      queueAdvanceSpeedMps: 0.62,
      maxCatchUpSpeedMps: 1.52,
      accelerationMps2: 1.85,
      decelerationMps2: 2.2,
      defaultMode: 'walk',
    });

    const resolvedCustom = resolveNpcLocomotionProfile(futureId, 'community_artisan');
    assert.strictEqual(resolvedCustom.profileId, 'locomotion:future-npc-custom');
    assert.strictEqual(getNpcModeSpeedMps(futureId, 'walk'), 1.18);
    assert.strictEqual(getNpcModeSpeedMps(futureId, 'queue_advance'), 0.62);

    assert.strictEqual(unregisterNpcLocomotionProfile(futureId), true);
    assert.strictEqual(unregisterNpcLocomotionProfile(futureId), false);
    assert.strictEqual(resolveNpcLocomotionProfile(futureId).profileId, GENERIC_HUMANOID_LOCOMOTION_PROFILE.profileId);

    // Idempotency, replacement, and invalid-input guards
    assert.throws(() => registerNpcLocomotionProfile('   ', {
      ...GENERIC_HUMANOID_LOCOMOTION_PROFILE,
      profileId: 'invalid',
    }));
    registerNpcLocomotionProfile(futureId, {
      ...GENERIC_HUMANOID_LOCOMOTION_PROFILE,
      profileId: 'locomotion:future-v1',
      walkSpeedMps: 1.12,
      maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.12),
    });
    // Repeat exact same registration (idempotent)
    registerNpcLocomotionProfile(futureId, {
      ...GENERIC_HUMANOID_LOCOMOTION_PROFILE,
      profileId: 'locomotion:future-v1',
      walkSpeedMps: 1.12,
      maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.12),
    });
    assert.strictEqual(resolveNpcLocomotionProfile(futureId).profileId, 'locomotion:future-v1');
    // Replace with v2
    registerNpcLocomotionProfile(futureId, {
      ...GENERIC_HUMANOID_LOCOMOTION_PROFILE,
      profileId: 'locomotion:future-v2',
      walkSpeedMps: 1.24,
      maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.24),
    });
    assert.strictEqual(resolveNpcLocomotionProfile(futureId).profileId, 'locomotion:future-v2');
    assert.strictEqual(getNpcModeSpeedMps(futureId, 'walk'), 1.24);
    assert.strictEqual(
      GENERIC_HUMANOID_LOCOMOTION_PROFILE.maxCatchUpSpeedMps,
      computeMaxCatchUpSpeedMps(GENERIC_HUMANOID_LOCOMOTION_PROFILE.walkSpeedMps)
    );
  });

  it('computes route segment durations directly from profile speeds without artificial 5s inflation', () => {
    const valeriaSeg = CORRIDOR_ROUTES['route_valeria_to_calibration']!.segments[0]!;
    const expectedValeriaDur = Math.max(0.5, Math.round((valeriaSeg.distanceMeters / getNpcModeSpeedMps('valeria-optica-attendant', 'walk')) * 100) / 100);
    assert.ok(
      Math.abs(valeriaSeg.durationSeconds - expectedValeriaDur) <= 0.05,
      `Expected ~${expectedValeriaDur}s for short Valeria segment, got ${valeriaSeg.durationSeconds}s`
    );
    assert.ok(valeriaSeg.durationSeconds < 5, 'Short segment should no longer be artificially inflated to 5s');

    const mateoRoute = CORRIDOR_ROUTES['route_mateo_advance_queue']!;
    const mateoExpected = mateoRoute.totalDistanceMeters / getNpcModeSpeedMps('mateo-student', 'queue_advance');
    assert.ok(Math.abs(mateoRoute.totalDurationSeconds - mateoExpected) <= 0.2);

    // Ensure no outbound/return overlap across all NPC scheduled transitions
    for (const [npcId, profile] of Object.entries(NPC_MOVEMENT_PROFILES)) {
      for (const tr of profile.transitions) {
        const outStart = tr.departureHour * 3600 + tr.departureMinute * 60;
        const outEnd = outStart + tr.outboundDurationSeconds + tr.arrivalDwellSeconds;
        const retStart = tr.returnHour * 3600 + tr.returnMinute * 60;
        assert.ok(outEnd < retStart, `Schedule overlap for ${npcId} transition ${tr.id}: outEnd=${outEnd} >= retStart=${retStart}`);
      }
    }
  });
});
