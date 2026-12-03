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
  REMANENCIA_HOTEL_LIMITS,
} from '../../src/domain/remanencia-hotel-entity.js';
import { MetaModelPort } from '../../src/ports/meta-model-port.js';

describe('TalkToRemanenciaHotelUseCase', () => {
  const baseRequest = {
    contractVersion: '1.0',
    conversationId: 'conv-abc-1',
    turnId: 'turn-1',
    language: 'es',
    message: 'No sabía que no podía entrar aquí. Necesito regresar.',
    observedContext: {
      entryRoute: 'milestone:backrooms-entered-via-veil',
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

    const historyA = useCase.getSessionHistorySnapshot('conv-abc-1');
    assert.equal(historyA.length, 4);
    assert.equal(historyA[0]?.text, '¿Me escucha?');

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

  it('rejects duplicate completed turn within TTL and allows reuse after TTL expires', async () => {
    let fakeNowMs = 1_000_000;
    const mockModel = new MockMetaModelAdapter();
    const useCase = new TalkToRemanenciaHotelUseCase({
      metaModel: mockModel,
      nowFn: () => fakeNowMs,
    });

    await useCase.execute(baseRequest);
    assert.equal(mockModel.callCount, 1);

    // Still inside 30-minute TTL
    fakeNowMs += REMANENCIA_HOTEL_LIMITS.completedTurnIdTtlMs - 1;
    await assert.rejects(() => useCase.execute(baseRequest), DuplicateRemanenciaHotelTurnError);
    assert.equal(mockModel.callCount, 1);

    // Once TTL elapses cleanly, turnId is expired and eligible again
    fakeNowMs += 1;
    const retryAfterTtl = await useCase.execute(baseRequest);
    assert.equal(retryAfterTtl.turnId, 'turn-1');
    assert.equal(mockModel.callCount, 2);
  });

  it('rejects concurrent duplicate in-flight turn and never evicts active in-flight IDs via completed-ID capacity', async () => {
    let releaseFirstCall!: () => void;
    let firstCallActive = true;
    const fakePort: MetaModelPort = {
      async generateAssistantResponse() {
        throw new Error('Not used');
      },
      async generateRemanenciaHotelResponse(ctx) {
        if (ctx.turnId === 'turn-inflight' && firstCallActive) {
          await new Promise<void>((resolve) => {
            releaseFirstCall = resolve;
          });
          firstCallActive = false;
        }
        return {
          text: JSON.stringify({
            reply: { mode: 'SPEAK', text: 'En espera.' },
            decisionProposal: 'UNDECIDED',
          }),
          model: 'test-model',
        };
      },
    };

    const useCase = new TalkToRemanenciaHotelUseCase({
      metaModel: fakePort,
      maxCompletedTurnIdsPerConversation: 2,
    });

    const inflightPromise = useCase.execute({ ...baseRequest, turnId: 'turn-inflight' });

    // Immediate duplicate while first is still in flight -> rejected
    await assert.rejects(
      () => useCase.execute({ ...baseRequest, turnId: 'turn-inflight' }),
      DuplicateRemanenciaHotelTurnError
    );

    // Complete 3 other turns (> capacity 2) while turn-inflight is still active
    await useCase.execute({ ...baseRequest, turnId: 'turn-c1' });
    await useCase.execute({ ...baseRequest, turnId: 'turn-c2' });
    await useCase.execute({ ...baseRequest, turnId: 'turn-c3' });
    assert.equal(useCase.getRetainedCompletedTurnCount('conv-abc-1'), 2);

    // turn-inflight was NOT evicted by completed-ID capacity cleanup
    await assert.rejects(
      () => useCase.execute({ ...baseRequest, turnId: 'turn-inflight' }),
      DuplicateRemanenciaHotelTurnError
    );

    releaseFirstCall();
    const completedInflight = await inflightPromise;
    assert.equal(completedInflight.turnId, 'turn-inflight');
  });

  it('evicts oldest completed turn IDs once per-conversation capacity (128 default) is exceeded cleanly across isolated conversations', async () => {
    const fakeNowMs = 10_000;
    const mockModel = new MockMetaModelAdapter();
    const useCase = new TalkToRemanenciaHotelUseCase({
      metaModel: mockModel,
      nowFn: () => fakeNowMs,
      maxTrackedConversations: 2,
    });

    for (let i = 1; i <= REMANENCIA_HOTEL_LIMITS.maxCompletedTurnIdsPerConversation; i++) {
      await useCase.execute({ ...baseRequest, turnId: `turn-${i}` });
    }
    assert.equal(
      useCase.getRetainedCompletedTurnCount('conv-abc-1'),
      REMANENCIA_HOTEL_LIMITS.maxCompletedTurnIdsPerConversation
    );

    // Adding turn 129 evicts turn-1 cleanly
    await useCase.execute({ ...baseRequest, turnId: 'turn-129' });
    assert.equal(
      useCase.getRetainedCompletedTurnCount('conv-abc-1'),
      REMANENCIA_HOTEL_LIMITS.maxCompletedTurnIdsPerConversation
    );

    // turn-2 is still retained (duplicate rejected), while evicted turn-1 can be accepted again
    await assert.rejects(
      () => useCase.execute({ ...baseRequest, turnId: 'turn-2' }),
      DuplicateRemanenciaHotelTurnError
    );
    await useCase.execute({ ...baseRequest, turnId: 'turn-1' });

    // Second conversation has independent completed set and history; 3rd evicts oldest conversation
    await useCase.execute({ ...baseRequest, conversationId: 'conv-2', turnId: 'turn-2' });
    assert.equal(useCase.getTrackedConversationCount(), 2);
    await useCase.execute({ ...baseRequest, conversationId: 'conv-3', turnId: 'turn-2' });
    assert.equal(useCase.getTrackedConversationCount(), 2);
    assert.equal(useCase.getRetainedCompletedTurnCount('conv-abc-1'), 0);
  });

  it('does not permanently consume turnId when provider fails or model output is invalid (safe retry)', async () => {
    const mockModel = new MockMetaModelAdapter({
      shouldFail: true,
      failureError: new Error('Simulated timeout'),
    });
    const useCase = new TalkToRemanenciaHotelUseCase({ metaModel: mockModel });

    await assert.rejects(
      () => useCase.execute(baseRequest),
      RemanenciaHotelProviderUnavailableError
    );

    // Recover provider, inject markup failure on same turnId -> throws InvalidRemanenciaHotelModelOutputError
    mockModel.setShouldFail(false);
    mockModel.setCustomRemanenciaHotelResponse(() =>
      JSON.stringify({
        reply: { mode: 'SPEAK', text: '<color=red>No</color>' },
        decisionProposal: 'UNDECIDED',
      })
    );
    await assert.rejects(() => useCase.execute(baseRequest), InvalidRemanenciaHotelModelOutputError);
    assert.equal(useCase.getRetainedCompletedTurnCount('conv-abc-1'), 0);
    assert.equal(useCase.getSessionHistorySnapshot('conv-abc-1').length, 0);

    // Recover model output -> same turnId now succeeds once cleanly, then rejects subsequent duplicate
    mockModel.setCustomRemanenciaHotelResponse(undefined);
    const okRes = await useCase.execute(baseRequest);
    assert.equal(okRes.turnId, 'turn-1');
    assert.equal(useCase.getRetainedCompletedTurnCount('conv-abc-1'), 1);

    await assert.rejects(() => useCase.execute(baseRequest), DuplicateRemanenciaHotelTurnError);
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
});
