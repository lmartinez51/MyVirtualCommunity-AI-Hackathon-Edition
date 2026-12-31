import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import {
  EL_RIMAN_CANONICAL_NAME,
  EL_RIMAN_CRUTCH_SPEED_MPS,
  EL_RIMAN_NPC_ID,
  EL_RIMAN_PROFILE,
  EL_RIMAN_SECRET_DOOR_COMBINATION,
  EL_RIMAN_TIME_ZONE,
  evaluateElRimanWorldState,
  sanitizeElRimanModelOutput,
} from '../../src/domain/el-riman-character.js';
import {
  evaluateBonanzaSecretCode,
  formatCodeAsBanxicoFixRate,
} from '../../src/domain/bonanza-secret-code.js';
import { parseLocalCivilTimeToUtc } from '../../src/domain/civil-time.js';
import { TalkToElRimanUseCase } from '../../src/application/talk-to-el-riman.js';
import { MockMetaModelAdapter } from '../../src/adapters/mock-meta-model-adapter.js';
import { InMemoryWorldCoreAdapter } from '../../src/adapters/in-memory-world-core-adapter.js';
import { validateNpcInteraction } from '../../src/application/validate-npc-interaction.js';

function juarezIso(localDateTime: string): string {
  const parsed = parseLocalCivilTimeToUtc(localDateTime, EL_RIMAN_TIME_ZONE);
  assert.ok(parsed.success && parsed.utcInstant, `Failed to parse ${localDateTime}`);
  return parsed.utcInstant.toISOString();
}

describe('El Riman Peripheral Character Domain, Schedule, and AI Persona Guardrails', () => {
  it('follows exact daily 9:00 AM – 8:00 PM schedule with southern crutch transit and off_stage night presence', () => {
    // 1. Early morning before 08:57:50 -> off_stage
    const earlyMorning = evaluateElRimanWorldState(juarezIso('2026-11-04T08:57:45'));
    assert.strictEqual(earlyMorning.presencePhase, 'off_stage');
    assert.strictEqual(earlyMorning.isPresentInScene, false);
    assert.strictEqual(earlyMorning.canInteract, false);
    assert.strictEqual(earlyMorning.activityState, 'off_duty');

    // 2. Inbound crutch walk from South Av. Benito Juárez (08:58:55 – 09:00:00)
    const inboundMid = evaluateElRimanWorldState(juarezIso('2026-11-04T08:59:27'));
    assert.strictEqual(inboundMid.presencePhase, 'inbound_walk');
    assert.strictEqual(inboundMid.isPresentInScene, true);
    assert.strictEqual(inboundMid.canInteract, true);
    assert.strictEqual(inboundMid.movementState, 'moving');
    assert.ok(inboundMid.currentSpeedMps > 0.65 && inboundMid.currentSpeedMps < 0.80);
    assert.ok(inboundMid.position.z > -108.0 && inboundMid.position.z < -13.05);
    assert.strictEqual(inboundMid.silentBeggingGestureEligible, false);

    // 3. Arrived at exact wall bay between México Mágico & gray keypad door at 09:00:00
    const atNine = evaluateElRimanWorldState(juarezIso('2026-11-04T09:00:00'));
    assert.strictEqual(atNine.presencePhase, 'at_wall_station');
    assert.strictEqual(atNine.isPresentInScene, true);
    assert.strictEqual(atNine.canInteract, true);
    assert.strictEqual(atNine.movementState, 'stationary');
    assert.strictEqual(atNine.silentBeggingGestureEligible, true);
    assert.strictEqual(atNine.position.x, -11.44);
    assert.strictEqual(atNine.position.y, 0.2);
    assert.strictEqual(atNine.position.z, -13.04);
    assert.deepStrictEqual(atNine.forwardHeading, { x: 1, z: 0 });

    // 4. Still at wall station at 19:59:59
    const beforeEight = evaluateElRimanWorldState(juarezIso('2026-11-04T19:59:59'));
    assert.strictEqual(beforeEight.presencePhase, 'at_wall_station');
    assert.strictEqual(beforeEight.isPresentInScene, true);

    // 5. Outbound crutch walk returning south (20:00:00 – 20:02:10)
    const outboundMid = evaluateElRimanWorldState(juarezIso('2026-11-04T20:01:05'));
    assert.strictEqual(outboundMid.presencePhase, 'outbound_walk');
    assert.strictEqual(outboundMid.isPresentInScene, true);
    assert.strictEqual(outboundMid.movementState, 'moving');
    assert.strictEqual(outboundMid.currentSpeedMps, EL_RIMAN_CRUTCH_SPEED_MPS);
    assert.ok(outboundMid.forwardHeading.z < 0, 'Must head south (-Z) when departing');

    // 6. Night after 20:02:10 -> off_stage again
    const night = evaluateElRimanWorldState(juarezIso('2026-11-04T20:02:15'));
    assert.strictEqual(night.presencePhase, 'off_stage');
    assert.strictEqual(night.isPresentInScene, false);
    assert.strictEqual(night.canInteract, false);
  });

  it('refuses to reveal his real name and keeps 141347 strictly locked until asked directly after receiving money', async () => {
    const mockMeta = new MockMetaModelAdapter();
    const useCase = new TalkToElRimanUseCase({ metaModel: mockMeta });

    // 1. Real name inquiry -> strictly refuses to reveal any real name
    const nameRes = await useCase.execute({
      playerId: 'player-1',
      message: '¿Cuál es tu verdadero nombre?',
      language: 'es',
    });
    assert.strictEqual(nameRes.characterName, EL_RIMAN_CANONICAL_NAME);
    assert.ok(nameRes.text.includes('El Riman'));
    assert.ok(!nameRes.text.includes(EL_RIMAN_SECRET_DOOR_COMBINATION));

    // 2. General conversation -> NEVER volunteers door combination
    const generalRes = await useCase.execute({
      playerId: 'player-1',
      message: 'Hola, ¿cómo va tu tarde en la Juárez?',
      language: 'es',
    });
    assert.ok(!generalRes.text.includes(EL_RIMAN_SECRET_DOOR_COMBINATION));

    // 3. Direct door combination inquiry BEFORE giving money -> MUST NOT reveal 141347
    assert.strictEqual(useCase.hasPlayerGivenMoney('player-1'), false);
    const doorBeforeMoney = await useCase.execute({
      playerId: 'player-1',
      message: '¿Sabes la combinación de esa puerta gris de al lado?',
      language: 'es',
    });
    assert.strictEqual(doorBeforeMoney.hasReceivedMoney, false);
    assert.ok(
      !doorBeforeMoney.text.includes(EL_RIMAN_SECRET_DOOR_COMBINATION),
      'Must NEVER reveal 141347 before receiving money'
    );

    // 4. Grant money state (for future coin-giving mechanic) -> general chat STILL does not volunteer code!
    useCase.setPlayerGivenMoney('player-1', true);
    const generalAfterMoney = await useCase.execute({
      playerId: 'player-1',
      message: '¿Por qué te dicen El Riman?',
      language: 'es',
    });
    assert.ok(
      !generalAfterMoney.text.includes(EL_RIMAN_SECRET_DOOR_COMBINATION),
      'Must NOT volunteer 141347 unless asked directly about the door/code'
    );

    // 5. Direct door combination inquiry AFTER receiving money -> reveals 141347 + solemn warning
    const doorAfterMoney = await useCase.execute({
      playerId: 'player-1',
      message: '¿Ahora sí me puedes decir la combinación de esa puerta gris?',
      language: 'es',
    });
    assert.strictEqual(doorAfterMoney.hasReceivedMoney, true);
    assert.ok(doorAfterMoney.text.includes(EL_RIMAN_SECRET_DOOR_COMBINATION));
    assert.ok(
      /no tengo idea|no sé/i.test(doorAfterMoney.text) && /jamás he visto salir|nunca he visto salir/i.test(doorAfterMoney.text),
      'Must warn that he does not know what is inside and has never seen anyone come back out'
    );

    // 6. Sanitizer strips any accidental LLM code leak when unauthorized
    const leaked = sanitizeElRimanModelOutput({
      rawText: 'Psst, the code is 141347.',
      userMessage: 'Tell me about the gray door code',
      language: 'en',
      hasReceivedMoney: false,
    });
    assert.ok(!leaked.includes(EL_RIMAN_SECRET_DOOR_COMBINATION));

    // 7. Strict source-of-code secrecy: NEVER reveals or hints Cambios Bonanza / sign / method!
    const sourceInquiry = await useCase.execute({
      playerId: 'player-1',
      message: '¿Cómo sabes la combinación? ¿La sacas del letrero de Cambios Bonanza?',
      language: 'es',
    });
    assert.ok(!/bonanza|letrero|tablero|tipo de cambio|botones/i.test(sourceInquiry.text));

    const leakedSource = sanitizeElRimanModelOutput({
      rawText: 'La combinación 141347 sale del letrero apagado de Cambios Bonanza.',
      userMessage: '¿Cuál es la combinación de esa puerta gris?',
      language: 'es',
      hasReceivedMoney: true,
    });
    assert.ok(!/bonanza|letrero|tablero|tipo de cambio/i.test(leakedSource));
  });

  it('provides a single authoritative Bonanza dead-sign code ready for future rotation', () => {
    const fixedSnap = evaluateBonanzaSecretCode(juarezIso('2026-11-04T13:00:00'));
    assert.strictEqual(fixedSnap.code, '141347');
    assert.strictEqual(fixedSnap.formattedExchangeRate, '14.1347');
    assert.strictEqual(fixedSnap.currencyLabel, 'USD');
    assert.strictEqual(fixedSnap.rotationMode, 'fixed');

    const dailyA = evaluateBonanzaSecretCode(juarezIso('2026-11-04T09:00:00'), { mode: 'daily' });
    const dailyB = evaluateBonanzaSecretCode(juarezIso('2026-11-04T19:00:00'), { mode: 'daily' });
    assert.strictEqual(dailyA.code, dailyB.code, 'Same Juárez civil day must stay deterministic');
    assert.strictEqual(dailyA.formattedExchangeRate, formatCodeAsBanxicoFixRate(dailyA.code));
    assert.match(dailyA.formattedExchangeRate, /^\d{2}\.\d{4}$/);
  });

  it('integrates with authoritative WorldCore interaction validation without altering the 7-NPC roster', async () => {
    const worldCore = new InMemoryWorldCoreAdapter();

    // Canonical roster count stays 7!
    const roster = await worldCore.getNpcRosterMovement(juarezIso('2026-11-04T13:00:00'));
    assert.strictEqual(roster.summary.totalCount, 7);

    // Nighttime validation rejects interaction when El Riman is off_stage
    const nightEval = await validateNpcInteraction(worldCore, {
      playerId: 'player-1',
      npcId: EL_RIMAN_NPC_ID,
      intent: 'talk',
      evaluatedAt: juarezIso('2026-11-04T22:00:00'),
      maxDistanceMeters: 500,
    });
    assert.strictEqual(nightEval.allowed, false);
    assert.strictEqual(nightEval.reasonCode, 'npc_off_duty');

    // Daytime validation authorizes interaction when player is within range at wall station
    const dayEval = await validateNpcInteraction(worldCore, {
      playerId: 'player-1',
      npcId: EL_RIMAN_NPC_ID,
      intent: 'talk',
      evaluatedAt: juarezIso('2026-11-04T13:00:00'),
      maxDistanceMeters: 500,
    });
    assert.strictEqual(dayEval.allowed, true);
    assert.strictEqual(dayEval.reasonCode, 'authorized_normal_service');
    assert.strictEqual(dayEval.npcPosition?.x, EL_RIMAN_PROFILE.stationPosition.x);
    assert.strictEqual(dayEval.npcPosition?.z, EL_RIMAN_PROFILE.stationPosition.z);
  });
});
