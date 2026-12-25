import { describe, it, afterEach } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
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
    // Contractual policy: 1.18 * 1.25 = 1.475 -> rounded to 2 decimals away from zero = 1.48
    assert.strictEqual(computeMaxCatchUpSpeedMps(1.18), 1.48);
    assert.throws(
      () => registerNpcLocomotionProfile(futureId, {
        profileId: 'locomotion:future-npc-bad-catchup',
        category: 'community_commuter',
        walkSpeedMps: 1.18,
        slowCarefulSpeedMps: 0.88,
        briskSpeedMps: 1.38,
        queueAdvanceSpeedMps: 0.62,
        maxCatchUpSpeedMps: 1.52,
        accelerationMps2: 1.85,
        decelerationMps2: 2.2,
        defaultMode: 'walk',
      }),
      /Inconsistent maxCatchUpSpeedMps/
    );

    registerNpcLocomotionProfile(futureId, {
      profileId: 'locomotion:future-npc-custom',
      category: 'community_commuter',
      walkSpeedMps: 1.18,
      slowCarefulSpeedMps: 0.88,
      briskSpeedMps: 1.38,
      queueAdvanceSpeedMps: 0.62,
      maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.18),
      accelerationMps2: 1.85,
      decelerationMps2: 2.2,
      defaultMode: 'walk',
    });

    const resolvedCustom = resolveNpcLocomotionProfile(futureId, 'community_artisan');
    assert.strictEqual(resolvedCustom.profileId, 'locomotion:future-npc-custom');
    assert.strictEqual(getNpcModeSpeedMps(futureId, 'walk'), 1.18);
    assert.strictEqual(getNpcModeSpeedMps(futureId, 'queue_advance'), 0.62);
    assert.strictEqual(resolvedCustom.maxCatchUpSpeedMps, 1.48);

    // Invalid numeric field guards (zero, negative, NaN, Infinity)
    for (const badVal of [0, -1.0, Number.NaN, Number.POSITIVE_INFINITY]) {
      assert.throws(() => computeMaxCatchUpSpeedMps(badVal));
      assert.throws(() => registerNpcLocomotionProfile(futureId, {
        ...GENERIC_HUMANOID_LOCOMOTION_PROFILE,
        profileId: 'locomotion:invalid-walk',
        walkSpeedMps: badVal,
      }));
      assert.throws(() => registerNpcLocomotionProfile(futureId, {
        ...GENERIC_HUMANOID_LOCOMOTION_PROFILE,
        profileId: 'locomotion:invalid-accel',
        accelerationMps2: badVal,
      }));
      assert.throws(() => registerNpcLocomotionProfile(futureId, {
        ...GENERIC_HUMANOID_LOCOMOTION_PROFILE,
        profileId: 'locomotion:invalid-decel',
        decelerationMps2: badVal,
      }));
    }

    // Exact decimal rounding parity cases (shared with C# EditMode test)
    const parityCases: ReadonlyArray<[number, number]> = [
      [0.7277, 0.91],
      [0.92, 1.15],
      [1.00, 1.25],
      [1.05, 1.31],
      [1.08, 1.35],
      [1.18, 1.48],
      [1.20, 1.50],
      [1.30, 1.63],
      [1.48, 1.85],
    ];
    for (const [walk, expected] of parityCases) {
      assert.strictEqual(
        computeMaxCatchUpSpeedMps(walk),
        expected,
        `Expected computeMaxCatchUpSpeedMps(${walk}) === ${expected}`
      );
    }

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

  it('exports real World Core resolver snapshot fixture for Unity PlayMode contract validation', () => {
    const npcA = 'future-npc-scenario-a';
    const npcB = 'future-npc-scenario-b';
    const npcC = 'future-npc-scenario-c';
    const npcD = 'future-npc-scenario-d';

    registerNpcLocomotionProfile(npcC, {
      profileId: 'locomotion:future-npc-scenario-c',
      category: 'community_commuter',
      walkSpeedMps: 1.18,
      slowCarefulSpeedMps: 0.88,
      briskSpeedMps: 1.38,
      queueAdvanceSpeedMps: 0.62,
      maxCatchUpSpeedMps: computeMaxCatchUpSpeedMps(1.18),
      accelerationMps2: 1.85,
      decelerationMps2: 2.2,
      defaultMode: 'walk',
    });

    const resolved = [
      { npcId: npcA, x: 0, actorArchetype: '', profile: resolveNpcLocomotionProfile(npcA) },
      { npcId: npcB, x: 2, actorArchetype: 'public_servant', profile: resolveNpcLocomotionProfile(npcB, 'public_servant') },
      { npcId: npcC, x: 4, actorArchetype: 'community_player_proxy', profile: resolveNpcLocomotionProfile(npcC, 'community_commuter') },
      { npcId: npcD, x: 6, actorArchetype: 'business_attendant', profile: resolveNpcLocomotionProfile(npcD, 'business_attendant') },
    ];

    const fixture = {
      generatedBy: 'tests/domain/npc-locomotion-profiles.test.ts',
      catchUpMultiplier: DEFAULT_CATCH_UP_MULTIPLIER,
      npcsList: resolved.map(({ npcId, x, actorArchetype, profile }) => ({
        npcId,
        canonicalName: `Synthetic ${npcId}`,
        actorArchetype,
        movementState: 'moving',
        currentWaypointId: 'wp_future_start',
        destinationWaypointId: 'wp_future_end',
        activeRouteId: 'route_future',
        position: { x, y: 0.2, z: 0 },
        forwardHeading: { x: 0, z: 1 },
        activeSegmentEndPosition: { x, y: 0.2, z: 12 },
        currentSpeedMps: profile.walkSpeedMps,
        maxCatchUpSpeedMps: profile.maxCatchUpSpeedMps,
        progression: 0,
        activityState: 'available',
        behaviorProfileType: 'bridge_patrol',
        autonomousBehaviorState: 'patrolling',
        controlMode: 'autonomous_bridge_patrol',
        patrolDirection: 'northbound',
        withinAuthorizedDomain: true,
        isSuspendedByPlayerInteraction: false,
        forceResync: true,
      })),
    };

    const fixturePath = path.resolve(
      process.cwd(),
      'unity-client/Assets/Tests/PlayMode/worldcore_synthetic_npc_snapshots.json'
    );
    const serialized = `${JSON.stringify(fixture, null, 2)}\n`;
    const existing = fs.existsSync(fixturePath) ? fs.readFileSync(fixturePath, 'utf8') : '';
    if (existing !== serialized) {
      fs.writeFileSync(fixturePath, serialized, 'utf8');
    }

    assert.strictEqual(fixture.npcsList[0]!.currentSpeedMps, 1.05);
    assert.strictEqual(fixture.npcsList[0]!.maxCatchUpSpeedMps, 1.31);
    assert.strictEqual(fixture.npcsList[1]!.currentSpeedMps, 1.02);
    assert.strictEqual(fixture.npcsList[1]!.maxCatchUpSpeedMps, 1.28);
    assert.strictEqual(fixture.npcsList[2]!.currentSpeedMps, 1.18);
    assert.strictEqual(fixture.npcsList[2]!.maxCatchUpSpeedMps, 1.48);
    assert.strictEqual(fixture.npcsList[3]!.currentSpeedMps, 1.05);
    assert.strictEqual(fixture.npcsList[3]!.maxCatchUpSpeedMps, 1.31);
  });
});
