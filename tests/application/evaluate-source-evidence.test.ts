import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import {
  EvaluateSourceEvidenceUseCase,
  SourceEvidenceProviderUnavailableError,
} from '../../src/application/evaluate-source-evidence.js';
import {
  InvalidSourceEvidenceModelOutputError,
  SOURCE_EVIDENCE_CONTRACT_VERSION,
  UnknownSourceEvidenceSourceError,
} from '../../src/domain/source-evidence.js';
import { REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024 } from '../../src/domain/remanencia-source-registry.js';
import { MockSourceEvidenceEvaluatorAdapter } from '../../src/adapters/mock-source-evidence-evaluator-adapter.js';

describe('EvaluateSourceEvidenceUseCase Application Tests (07.43B / 07.43C Shadow Mode)', () => {
  it('A + F. Runtime Turn 5/6/8 sequence, monotonic positive preservation across failures and window trimming, and conversation isolation', async () => {
    const evaluator = new MockSourceEvidenceEvaluatorAdapter();
    const useCase = new EvaluateSourceEvidenceUseCase({ evaluator });

    const turn5Msg =
      'Si, hay un periodico viejo con un codigo QR que me lleva a un sitio web de una noticia sobre un hotel abandonado, creo que es este mismo hotel';
    const turn6Msg =
      'Si, habla de un hotel abandonado que al parecer esta contaminado por Cobalto 60';
    const turn8Msg =
      'Solo dice que es como una leyenda, el hotel fue abandonado y luego se vendio, es lo que dice el articulo';

    // Turn 5 -> not_indicated
    const r5 = await useCase.execute({
      contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
      conversationId: 'runtime-seq-1',
      turnId: 'turn-5',
      sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
      playerMessages: [turn5Msg],
    });
    assert.equal(r5.status, 'not_indicated');
    assert.deepEqual(r5.accumulatedSupportedConcepts, []);

    // Turn 6 -> source_access_indicated immediately upon one qualifying detail
    const r6 = await useCase.execute({
      contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
      conversationId: 'runtime-seq-1',
      turnId: 'turn-6',
      sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
      playerMessages: [turn5Msg, turn6Msg],
    });
    assert.equal(r6.status, 'source_access_indicated');
    assert.equal(r6.evaluatorMode, 'mock');
    assert.equal(evaluator.evaluatorMode, 'mock');
    assert.equal(r6.accumulatedSupportedConcepts.includes('hotel_cobalt60_rumor'), true);

    // Turn 8 -> remains source_access_indicated with optional additional detail
    const r8 = await useCase.execute({
      contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
      conversationId: 'runtime-seq-1',
      turnId: 'turn-8',
      sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
      playerMessages: [turn5Msg, turn6Msg, turn8Msg],
    });
    assert.equal(r8.status, 'source_access_indicated');
    assert.equal(r8.accumulatedSupportedConcepts.includes('hotel_cobalt60_rumor'), true);
    assert.equal(Object.prototype.hasOwnProperty.call(r8, 'unlockClue'), false);

    // Transient provider outage (e.g. Turns 13-14) does NOT erase accepted evidence
    evaluator.setShouldFail(true);
    await assert.rejects(
      () =>
        useCase.execute({
          contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
          conversationId: 'runtime-seq-1',
          turnId: 'turn-13',
          sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
          playerMessages: [turn5Msg, turn6Msg, turn8Msg, '¿Tú qué opinas?'],
        }),
      SourceEvidenceProviderUnavailableError
    );
    assert.equal(
      useCase
        .getAccumulatedConcepts('runtime-seq-1', REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024)
        .includes('hotel_cobalt60_rumor'),
      true
    );

    // Rolling window trimming: even after older Turn 6 drops out of the 12-message window and player sends unrelated text,
    // source_access_indicated remains monotonic within the conversation
    evaluator.setShouldFail(false);
    const rTrimmed = await useCase.execute({
      contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
      conversationId: 'runtime-seq-1',
      turnId: 'turn-15',
      sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
      playerMessages: ['Gracias, solo quería confirmar eso.'],
    });
    assert.equal(rTrimmed.status, 'source_access_indicated');
    assert.equal(
      rTrimmed.accumulatedSupportedConcepts.includes('hotel_cobalt60_rumor'),
      true
    );

    // New conversation must NOT inherit prior conversation's positive result
    const rNewConv = await useCase.execute({
      contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
      conversationId: 'runtime-seq-2-fresh',
      turnId: 'turn-1',
      sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
      playerMessages: ['Gracias, solo quería confirmar eso.'],
    });
    assert.equal(rNewConv.status, 'not_indicated');
    assert.deepEqual(rNewConv.accumulatedSupportedConcepts, []);
  });

  it('rejects unknown sources and fails closed on hallucinated model output', async () => {
    const evaluator = new MockSourceEvidenceEvaluatorAdapter();
    const useCase = new EvaluateSourceEvidenceUseCase({ evaluator });

    await assert.rejects(
      () =>
        useCase.execute({
          contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
          conversationId: 'shadow-err-1',
          turnId: 't1',
          sourceId: 'nonexistent-source-id',
          playerMessages: ['Hello'],
        }),
      UnknownSourceEvidenceSourceError
    );

    const hallucinatingEvaluator = new MockSourceEvidenceEvaluatorAdapter({
      customResponse: () =>
        JSON.stringify({
          supportedConcepts: [
            {
              conceptId: 'hotel_cobalt60_rumor',
              evidence: [{ messageIndex: 0, quote: 'fabricated text not in message' }],
            },
          ],
        }),
    });
    const strictUseCase = new EvaluateSourceEvidenceUseCase({ evaluator: hallucinatingEvaluator });
    await assert.rejects(
      () =>
        strictUseCase.execute({
          contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
          conversationId: 'shadow-err-3',
          turnId: 't1',
          sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
          playerMessages: ['El hotel tiene una leyenda rara.'],
        }),
      InvalidSourceEvidenceModelOutputError
    );
  });
});
