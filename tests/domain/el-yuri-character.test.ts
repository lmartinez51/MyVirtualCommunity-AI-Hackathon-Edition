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
    assert.strictEqual(gardShout.position.x, 8.8);
    assert.strictEqual(gardShout.position.z, 22.6);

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
    assert.strictEqual(azuShout.position.x, -7.9);
    assert.strictEqual(azuShout.position.z, -39.2);

    const southExit = evaluateElYuriWorldState(
      noonUtcMs + (d.northboundEastSec + d.gardeniasShoutSec + d.crossGardeniasSec + d.southboundWestSec + d.azucenasShoutSec + 5) * 1000
    );
    assert.strictEqual(southExit.presencePhase, 'south_exit_walk');
    assert.strictEqual(southExit.movementState, 'moving');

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
});
