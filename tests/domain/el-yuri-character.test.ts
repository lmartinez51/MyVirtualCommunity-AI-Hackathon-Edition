import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import {
  EL_YURI_COTTON_CANDY_PRICE_MXN,
  EL_YURI_MAX_POLE_STOCK,
  EL_YURI_NPC_ID,
  EL_YURI_SCHEDULE_DURATIONS,
  EL_YURI_SHOUT_TEXT,
  evaluateElYuriWorldState,
  generateDeterministicElYuriResponse,
} from '../../src/domain/el-yuri-character.js';
import {
  getNpcModeSpeedMps,
  resolveNpcLocomotionProfile,
} from '../../src/domain/npc-locomotion-profiles.js';
import { TalkToElYuriUseCase } from '../../src/application/talk-to-el-yuri.js';
import { InMemoryWorldCoreAdapter } from '../../src/adapters/in-memory-world-core-adapter.js';
import { validateNpcInteraction } from '../../src/application/validate-npc-interaction.js';

// Wednesday 2026-11-04 in America/Ciudad_Juarez (MST = UTC-7): 12:00:00 MST = 19:00:00 UTC
const noonUtcMs = Date.parse('2026-11-04T19:00:00.000Z');

describe('El Yuri (el-yuri) Domain & Use Case', () => {
  it('registers extensible physical locomotion profile at 1.04 m/s with 1.30 m/s catch-up cap', () => {
    const profile = resolveNpcLocomotionProfile(EL_YURI_NPC_ID);
    assert.strictEqual(profile.profileId, 'locomotion:el-yuri');
    assert.strictEqual(getNpcModeSpeedMps(EL_YURI_NPC_ID, 'walk'), 1.04);
    assert.strictEqual(profile.maxCatchUpSpeedMps, 1.3);
  });

  it('follows the full 12:00 PM East->Gardenias(15s shout)->West->Azucenas(15s shout)->South Exit route', () => {
    const d = EL_YURI_SCHEDULE_DURATIONS;

    const before = evaluateElYuriWorldState(noonUtcMs - 1000);
    assert.strictEqual(before.presencePhase, 'off_stage');
    assert.strictEqual(before.isPresentInCorridor, false);

    const start = evaluateElYuriWorldState(noonUtcMs + 2000);
    assert.strictEqual(start.presencePhase, 'northbound_east_walk');
    assert.strictEqual(start.isPresentInCorridor, true);
    assert.strictEqual(start.movementState, 'moving');
    assert.ok(start.position.x > 8.5, 'Starts on East Sidewalk');
    assert.strictEqual(start.isShouting, false);

    const gardShout = evaluateElYuriWorldState(noonUtcMs + (d.northboundEastSec + 2) * 1000);
    assert.strictEqual(gardShout.presencePhase, 'gardenias_corner_shout');
    assert.strictEqual(gardShout.isShouting, true);
    assert.strictEqual(gardShout.activeShoutText, EL_YURI_SHOUT_TEXT);
    assert.strictEqual(gardShout.movementState, 'stationary');
    assert.strictEqual(gardShout.position.x, 9.5);
    assert.strictEqual(gardShout.position.z, 22.8);

    const crossing = evaluateElYuriWorldState(noonUtcMs + (d.northboundEastSec + d.gardeniasShoutSec + 4) * 1000);
    assert.strictEqual(crossing.presencePhase, 'cross_gardenias_to_west');
    assert.strictEqual(crossing.movementState, 'moving');

    const westWalk = evaluateElYuriWorldState(
      noonUtcMs + (d.northboundEastSec + d.gardeniasShoutSec + d.crossGardeniasSec + 10) * 1000
    );
    assert.strictEqual(westWalk.presencePhase, 'southbound_west_walk');
    assert.ok(westWalk.position.x < -5.0, 'Returns south on West Sidewalk');

    const azuShout = evaluateElYuriWorldState(
      noonUtcMs + (d.northboundEastSec + d.gardeniasShoutSec + d.crossGardeniasSec + d.southboundWestSec + 3) * 1000
    );
    assert.strictEqual(azuShout.presencePhase, 'azucenas_corner_shout');
    assert.strictEqual(azuShout.isShouting, true);
    assert.strictEqual(azuShout.activeShoutText, EL_YURI_SHOUT_TEXT);
    assert.strictEqual(azuShout.position.x, -5.25);
    assert.strictEqual(azuShout.position.z, -39.9);

    const southExitStartSec =
      d.northboundEastSec + d.gardeniasShoutSec + d.crossGardeniasSec + d.southboundWestSec + d.azucenasShoutSec;
    const southExit = evaluateElYuriWorldState(noonUtcMs + (southExitStartSec + 5) * 1000);
    assert.strictEqual(southExit.presencePhase, 'south_exit_walk');
    assert.strictEqual(southExit.movementState, 'moving');

    // Every second of south_exit_walk must stay strictly on Sidewalk_West_SouthOfAzucenas (X in [-5.60, -2.80])
    for (let s = 0; s <= Math.floor(d.southExitSec); s++) {
      const sample = evaluateElYuriWorldState(noonUtcMs + (southExitStartSec + s) * 1000);
      if (sample.presencePhase !== 'south_exit_walk') continue;
      assert.ok(
        sample.position.x >= -5.5 && sample.position.x <= -3.0,
        `south_exit_walk at +${s}s wandered off West concrete sidewalk: x=${sample.position.x}, z=${sample.position.z}`
      );
    }

    const after = evaluateElYuriWorldState(noonUtcMs + (d.totalActiveSec + 5) * 1000);
    assert.strictEqual(after.presencePhase, 'off_stage');
    assert.strictEqual(after.isPresentInCorridor, false);
  });

  it('pauses progression cleanly during active player dialogue', () => {
    const pauseStart = noonUtcMs + 10_000;
    const snapA = evaluateElYuriWorldState(pauseStart, {
      pauseIntervals: [{ npcId: EL_YURI_NPC_ID, startedAtMs: pauseStart, endedAtMs: null, playerId: 'player-1', reason: 'authorized_player_interaction' }],
    });
    const snapB = evaluateElYuriWorldState(pauseStart + 12_000, {
      pauseIntervals: [{ npcId: EL_YURI_NPC_ID, startedAtMs: pauseStart, endedAtMs: null, playerId: 'player-1', reason: 'authorized_player_interaction' }],
    });
    assert.strictEqual(snapA.isSuspendedByPlayerInteraction, true);
    assert.strictEqual(snapB.isSuspendedByPlayerInteraction, true);
    assert.deepStrictEqual(snapA.position, snapB.position);
  });

  it('supports 30-peso cotton candy purchase and colloquial/albur chat responses', async () => {
    const uc = new TalkToElYuriUseCase();
    assert.strictEqual(uc.getRemainingStock('p1'), EL_YURI_MAX_POLE_STOCK);

    const buy1 = uc.recordPurchase('p1');
    assert.strictEqual(buy1.purchased, true);
    assert.strictEqual(buy1.cottonCandyPricePesos, EL_YURI_COTTON_CANDY_PRICE_MXN);
    assert.strictEqual(buy1.cottonCandiesBoughtByPlayer, 1);
    assert.strictEqual(buy1.cottonCandiesRemaining, EL_YURI_MAX_POLE_STOCK - 1);

    const chat = await uc.execute({
      playerId: 'p1',
      message: '¿A cómo traes los algodones?',
      language: 'es',
    });
    assert.strictEqual(chat.npcId, EL_YURI_NPC_ID);
    assert.match(chat.text.toLowerCase(), /treinta|30/);
    assert.strictEqual(chat.cottonCandiesRemaining, EL_YURI_MAX_POLE_STOCK - 1);

    const albur = generateDeterministicElYuriResponse({
      userMessage: 'Qué pesado se ve ese palo',
      language: 'es',
    });
    assert.match(albur.toLowerCase(), /palo|alburees|algodones/);
  });

  it('registers El Yuri in InMemoryWorldCoreAdapter so interaction validation succeeds when present and rejects off-stage', async () => {
    const adapter = new InMemoryWorldCoreAdapter();
    adapter.setSimulatedClock({
      simulatedTime: '2026-11-04T19:00:05.000Z',
      timeScale: 1,
      paused: true,
    });

    const activity = await adapter.getNpcActivity(EL_YURI_NPC_ID);
    assert.ok(activity, 'Activity snapshot must exist for el-yuri');
    assert.strictEqual(activity.canInteract, true);

    const movement = await adapter.getNpcMovement(EL_YURI_NPC_ID);
    assert.ok(movement, 'Movement snapshot must exist for el-yuri');
    assert.strictEqual(movement.npcId, EL_YURI_NPC_ID);

    const context = await adapter.getNpcInteractionContext(EL_YURI_NPC_ID);
    assert.ok(context, 'Interaction context must exist for el-yuri');
    assert.strictEqual(context.canInitiateConversation, true);

    // Validate talk interaction (mirrors el-riman-character.test.ts)
    const allowedRes = await validateNpcInteraction(adapter, {
      playerId: 'player-1',
      npcId: EL_YURI_NPC_ID,
      intent: 'talk',
      evaluatedAt: '2026-11-04T19:00:05.000Z',
      maxDistanceMeters: 500,
    });
    assert.strictEqual(allowedRes.allowed, true, `Expected talk to el-yuri to be allowed, got: ${JSON.stringify(allowedRes)}`);

    // Verify off-stage rejection
    await adapter.releaseNpcMovementFromInteraction('player-1', EL_YURI_NPC_ID);
    const offStageRes = await validateNpcInteraction(adapter, {
      playerId: 'player-1',
      npcId: EL_YURI_NPC_ID,
      intent: 'talk',
      evaluatedAt: '2026-11-04T15:00:00.000Z',
      maxDistanceMeters: 500,
    });
    assert.strictEqual(offStageRes.allowed, false, 'Talking to el-yuri while off_stage must be rejected');
    assert.strictEqual(offStageRes.reasonCode, 'npc_off_duty');
  });
});
