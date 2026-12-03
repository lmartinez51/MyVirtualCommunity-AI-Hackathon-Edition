import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import { MockMetaModelAdapter } from '../../src/adapters/mock-meta-model-adapter.js';
import {
  DuplicateRemanenciaHotelTurnError,
  RemanenciaHotelProviderUnavailableError,
  TalkToRemanenciaHotelUseCase,
} from '../../src/application/talk-to-remanencia-hotel.js';
import {
  InvalidRemanenciaHotelModelOutputError,
  REMANENCIA_HOTEL_DECISION_PROPOSALS,
} from '../../src/domain/remanencia-hotel-entity.js';

describe('TalkToRemanenciaHotelUseCase', () => {
  const baseRequest = {
    contractVersion: '1.0',
    conversationId: 'conv-abc-1',
    turnId: 'turn-1',
    language: 'es',
    message: 'No sabía que no podía entrar aquí. Necesito regresar.',
    observedContext: {
      entryRoute: 'building-a-south-keypad',
      inspectedEvidenceIds: ['clue:remanencia-hotel-plan-01'],
      narrativeFlags: [],
    },
  };

  it('produces correlated response envelope and keeps session history bounded and isolated per conversationId', async () => {
    const mockModel = new MockMetaModelAdapter();
    const useCase = new TalkToRemanenciaHotelUseCase({
      metaModel: mockModel,
      maxHistoryTurns: 4,
    });

    const res1 = await useCase.execute(baseRequest);
    assert.deepEqual(Object.keys(res1).sort(), [
      'contractVersion',
      'conversationId',
      'decisionProposal',
      'reply',
      'turnId',
    ]);
    assert.equal(res1.contractVersion, '1.0');
    assert.equal(res1.conversationId, 'conv-abc-1');
    assert.equal(res1.turnId, 'turn-1');
    assert.equal(res1.decisionProposal, 'UNDECIDED');
    assert.equal(res1.reply.mode, 'SPEAK');

    await useCase.execute({ ...baseRequest, turnId: 'turn-2', message: '¿Me escucha?' });
    await useCase.execute({ ...baseRequest, turnId: 'turn-3', message: 'Por favor.' });

    // maxHistoryTurns = 4 -> preserves last 2 exchanges (4 turns)
    const historyA = useCase.getSessionHistorySnapshot('conv-abc-1');
    assert.equal(historyA.length, 4);
    assert.equal(historyA[0]?.text, '¿Me escucha?');

    // Different conversationId remains completely isolated
    await useCase.execute({
      ...baseRequest,
      conversationId: 'conv-xyz-2',
      turnId: 'turn-1',
      language: 'en',
      message: 'Is anyone there?',
    });
    assert.equal(mockModel.lastRemanenciaHotelContextReceived?.history?.length, 0);
    assert.equal(useCase.getSessionHistorySnapshot('conv-xyz-2').length, 2);
  });

  it('rejects duplicate turnId within the same conversation without invoking model twice', async () => {
    const mockModel = new MockMetaModelAdapter();
    const useCase = new TalkToRemanenciaHotelUseCase({ metaModel: mockModel });

    await useCase.execute(baseRequest);
    assert.equal(mockModel.callCount, 1);

    await assert.rejects(
      () => useCase.execute(baseRequest),
      DuplicateRemanenciaHotelTurnError
    );
    assert.equal(mockModel.callCount, 1);
  });

  it('supports returning every permitted proposal when explicitly provided by test override', async () => {
    const mockModel = new MockMetaModelAdapter();
    const useCase = new TalkToRemanenciaHotelUseCase({ metaModel: mockModel });

    let idx = 0;
    for (const proposal of REMANENCIA_HOTEL_DECISION_PROPOSALS) {
      idx++;
      mockModel.setCustomRemanenciaHotelResponse(() =>
        JSON.stringify({
          reply: idx % 2 === 0 ? { mode: 'SILENCE' } : { mode: 'SPEAK', text: 'Recibido.' },
          decisionProposal: proposal,
        })
      );

      const res = await useCase.execute({ ...baseRequest, turnId: `turn-${idx}` });
      assert.equal(res.decisionProposal, proposal);
      assert.equal(res.turnId, `turn-${idx}`);
    }
  });

  it('treats invalid model output as a technical error without converting it into RETAIN or grant', async () => {
    const mockModel = new MockMetaModelAdapter({
      customRemanenciaHotelResponse: () => 'Certainly! You may leave now.',
    });
    const useCase = new TalkToRemanenciaHotelUseCase({ metaModel: mockModel });

    await assert.rejects(() => useCase.execute(baseRequest), InvalidRemanenciaHotelModelOutputError);
    assert.equal(useCase.getSessionHistorySnapshot('conv-abc-1').length, 0);
  });

  it('treats provider failure as RemanenciaHotelProviderUnavailableError and never becomes RETAIN or grant', async () => {
    const mockModel = new MockMetaModelAdapter({
      shouldFail: true,
      failureError: new Error('Simulated timeout'),
    });
    const useCase = new TalkToRemanenciaHotelUseCase({ metaModel: mockModel });

    await assert.rejects(
      () => useCase.execute(baseRequest),
      RemanenciaHotelProviderUnavailableError
    );
    assert.equal(useCase.getSessionHistorySnapshot('conv-abc-1').length, 0);
  });
});
