import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import {
  EL_GUERO_MUSTANG_ENTRY_SEC_OF_DAY,
  EL_GUERO_MUSTANG_INTERACTION_ENABLED,
  EL_GUERO_MUSTANG_NPC_ID,
  EL_GUERO_MUSTANG_SCHEDULE_DURATIONS,
  buildElGueroMustangActivitySnapshot,
  buildElGueroMustangInteractionContext,
  evaluateElGueroMustangWorldState,
  generateDeterministicElGueroMustangResponse,
} from '../../src/domain/el-guero-mustang-character.js';
import {
  ElGueroMustangInteractionDisabledError,
  TalkToElGueroMustangUseCase,
} from '../../src/application/talk-to-el-guero-mustang.js';

// 2026-12-27 in America/Ciudad_Juarez is UTC-7 (MST) -> 10:00:00 local = 17:00:00Z
function localTimeToIso(hour: number, minute: number, second: number): string {
  const baseMs = Date.parse('2026-12-27T17:00:00.000Z');
  const deltaSec = hour * 3600 + minute * 60 + second - EL_GUERO_MUSTANG_ENTRY_SEC_OF_DAY;
  return new Date(baseMs + deltaSec * 1000).toISOString();
}

describe('El Güero Mustang domain & street-only route', () => {
  it('stays off_stage before 10:00 AM and after completing the route', () => {
    const before = evaluateElGueroMustangWorldState(localTimeToIso(9, 59, 59));
    assert.strictEqual(before.presencePhase, 'off_stage');
    assert.strictEqual(before.isPresentInCorridor, false);
    assert.strictEqual(before.canInteract, false);

    const afterSec = Math.ceil(EL_GUERO_MUSTANG_SCHEDULE_DURATIONS.totalActiveSec) + 5;
    const afterMs = Date.parse('2026-12-27T17:00:00.000Z') + afterSec * 1000;
    const after = evaluateElGueroMustangWorldState(afterMs);
    assert.strictEqual(after.presencePhase, 'off_stage');
    assert.strictEqual(after.isPresentInCorridor, false);
  });

  it('enters at 10:00:00 AM on Av. Juárez asphalt 1 m east of the West curb', () => {
    const start = evaluateElGueroMustangWorldState(localTimeToIso(10, 0, 0));
    assert.strictEqual(start.npcId, EL_GUERO_MUSTANG_NPC_ID);
    assert.strictEqual(start.presencePhase, 'juarez_northbound_street');
    assert.strictEqual(start.isPresentInCorridor, true);
    assert.ok(Math.abs(start.position.x - -1.6) < 0.01);
    assert.strictEqual(start.position.y, 0);
    assert.ok(Math.abs(start.position.z - -108.0) < 0.01);
    assert.strictEqual(start.canInteract, false);
    assert.strictEqual(start.interactionTemporarilyDisabled, true);
  });

  it('stays strictly on street asphalt (y=0, never climbs sidewalks) and turns left twice', () => {
    const total = Math.floor(EL_GUERO_MUSTANG_SCHEDULE_DURATIONS.totalActiveSec);
    let sawJuarez = false;
    let sawGardenias = false;
    let sawMariscal = false;
    let sawCornering = false;

    for (let s = 0; s < total; s += 2) {
      const iso = new Date(Date.parse('2026-12-27T17:00:00.000Z') + s * 1000).toISOString();
      const st = evaluateElGueroMustangWorldState(iso);
      assert.strictEqual(st.isPresentInCorridor, true);
      assert.strictEqual(st.position.y, 0);
      assert.strictEqual(st.canInteract, false);

      if (st.presencePhase === 'juarez_northbound_street') {
        sawJuarez = true;
        assert.ok(st.position.x >= -1.65, `Expected x >= -1.65 on Juarez, got ${st.position.x}`);
      } else if (st.presencePhase === 'gardenias_left_turn_and_westbound') {
        sawGardenias = true;
        if (st.engineSoundState === 'cornering') {
          sawCornering = true;
          assert.ok(st.steeringAngleDegrees < 0, 'Expected left steering angle while cornering');
        } else {
          assert.ok(st.position.z >= 25.25, `Expected z >= 25.25 on Gardenias, got ${st.position.z}`);
        }
      } else if (st.presencePhase === 'mariscal_left_turn_and_southbound') {
        sawMariscal = true;
        if (st.engineSoundState !== 'cornering') {
          assert.ok(st.position.x <= -55.45, `Expected x <= -55.45 on Mariscal, got ${st.position.x}`);
        }
      }
    }

    assert.strictEqual(sawJuarez, true);
    assert.strictEqual(sawGardenias, true);
    assert.strictEqual(sawMariscal, true);
    assert.strictEqual(sawCornering, true);
  });

  it('keeps [E] interaction disabled while preserving latent non-verbal Mustang persona', async () => {
    assert.strictEqual(EL_GUERO_MUSTANG_INTERACTION_ENABLED, false);
    const active = evaluateElGueroMustangWorldState(localTimeToIso(10, 0, 30));
    const act = buildElGueroMustangActivitySnapshot(active);
    const ctx = buildElGueroMustangInteractionContext(active);
    assert.strictEqual(act.canInteract, false);
    assert.strictEqual(ctx.canInitiateConversation, false);
    assert.strictEqual(ctx.interactionAvailability, 'unavailable');

    const useCase = new TalkToElGueroMustangUseCase();
    await assert.rejects(
      () => useCase.execute({ message: '¡Qué buen Mustang!' }),
      (err: unknown) => err instanceof ElGueroMustangInteractionDisabledError
    );

    const latentReply = await useCase.execute({
      message: '¡Échale un acelerón al V8!',
      language: 'es',
      allowWhenDisabledForTest: true,
    });
    assert.match(latentReply.text, /BRRROOOM|V8|vrrrm/i);
    assert.match(
      generateDeterministicElGueroMustangResponse({ userMessage: 'honk', language: 'en' }),
      /BEEP/i
    );
  });
});
