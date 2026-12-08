import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import { createAssistantServer } from '../../src/server/index.js';
import { InMemoryWorldCoreAdapter } from '../../src/adapters/in-memory-world-core-adapter.js';
import { WorldCorePort } from '../../src/ports/world-core-port.js';
import { MockMetaModelAdapter } from '../../src/adapters/mock-meta-model-adapter.js';
import { MockSourceEvidenceEvaluatorAdapter } from '../../src/adapters/mock-source-evidence-evaluator-adapter.js';
import { SOURCE_EVIDENCE_CONTRACT_VERSION } from '../../src/domain/source-evidence.js';
import { REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024 } from '../../src/domain/remanencia-source-registry.js';

describe('POST /api/remanencia/source-evidence/evaluate API Integration Tests (07.43B)', () => {
  it('evaluates player messages with zero WorldCore calls while keeping Camila laptop endpoint independent', async () => {
    let worldCoreCalls = 0;
    const worldCoreSpy = new Proxy(
      {},
      {
        get(_target, prop) {
          if (prop === 'mode') return 'in-memory';
          return () => {
            worldCoreCalls++;
            throw new Error(`WorldCore method "${String(prop)}" must not be called by source evaluator`);
          };
        },
      }
    ) as unknown as WorldCorePort;

    const metaModel = new MockMetaModelAdapter();
    const evaluator = new MockSourceEvidenceEvaluatorAdapter();
    const serverInstance = createAssistantServer({
      worldCore: worldCoreSpy,
      metaModel,
      sourceEvidenceEvaluator: evaluator,
    });
    await serverInstance.start(0, '127.0.0.1');
    const addr = serverInstance.server.address() as any;
    const url = `http://127.0.0.1:${addr.port}`;

    try {
      const healthRes = await fetch(`${url}/health`);
      assert.equal(healthRes.status, 200);
      const healthData = (await healthRes.json()) as any;
      assert.equal(healthData.sourceEvidenceEvaluatorMode, 'mock');

      const res = await fetch(`${url}/api/remanencia/source-evidence/evaluate`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
          conversationId: 'api-shadow-1',
          turnId: 'turn-1',
          sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
          playerMessages: [
            'El artículo habla del Hotel de las Palomas y menciona un rumor de cobalto-60 sin pruebas oficiales.',
          ],
        }),
      });
      assert.equal(res.status, 200);
      const data = (await res.json()) as any;
      assert.equal(data.status, 'source_access_indicated');
      assert.equal(data.evaluatorMode, 'mock');
      assert.equal(worldCoreCalls, 0);

      // Laptop conversation endpoint remains unaffected and never exposes evaluatorMode
      const camilaRes = await fetch(`${url}/api/remanencia/laptop/conversation`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          contractVersion: '1.0',
          conversationId: 'api-shadow-1',
          turnId: 'turn-1',
          language: 'es',
          message: 'Hola Camila.',
          verificationState: 'information_insufficient',
        }),
      });
      assert.equal(camilaRes.status, 200);
      const camilaData = (await camilaRes.json()) as any;
      assert.equal(typeof camilaData.reply?.text, 'string');
      assert.equal(Object.prototype.hasOwnProperty.call(camilaData, 'evaluatorMode'), false);
    } finally {
      await serverInstance.stop();
    }

    // Injected custom evaluator reports evaluatorMode: "custom" (never mislabeled "live")
    const customServer = createAssistantServer({
      worldCore: new InMemoryWorldCoreAdapter(),
      metaModel: new MockMetaModelAdapter(),
      sourceEvidenceEvaluator: {
        async evaluateSourceEvidence() {
          return {
            rawText: JSON.stringify({
              supportedConcepts: [
                {
                  conceptId: 'hotel_cobalt60_rumor',
                  evidence: [{ messageIndex: 0, quote: 'cobalto-60' }],
                },
              ],
              contradictedConcepts: [],
            }),
          };
        },
      },
    });
    await customServer.start(0, '127.0.0.1');
    const customAddr = customServer.server.address() as any;
    try {
      const customRes = await fetch(
        `http://127.0.0.1:${customAddr.port}/api/remanencia/source-evidence/evaluate`,
        {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
            conversationId: 'api-shadow-custom-1',
            turnId: 'turn-1',
            sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
            playerMessages: ['El artículo habla del hotel y cobalto-60.'],
          }),
        }
      );
      assert.equal(customRes.status, 200);
      const customData = (await customRes.json()) as any;
      assert.equal(customData.evaluatorMode, 'custom');
    } finally {
      await customServer.stop();
    }
  });

  it('returns 400 on invalid input, 404 on unknown source, 502 on bad model output, and 503 on outage', async () => {
    const evaluator = new MockSourceEvidenceEvaluatorAdapter();
    const serverInstance = createAssistantServer({
      worldCore: new InMemoryWorldCoreAdapter(),
      metaModel: new MockMetaModelAdapter(),
      sourceEvidenceEvaluator: evaluator,
    });
    await serverInstance.start(0, '127.0.0.1');
    const addr = serverInstance.server.address() as any;
    const url = `http://127.0.0.1:${addr.port}`;

    try {
      const badReq = await fetch(`${url}/api/remanencia/source-evidence/evaluate`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
          conversationId: 'api-shadow-err',
          turnId: 't1',
          sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
          playerMessages: ['Hola'],
          assistantMessages: ['Should be rejected'],
        }),
      });
      assert.equal(badReq.status, 400);

      const unknownSource = await fetch(`${url}/api/remanencia/source-evidence/evaluate`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
          conversationId: 'api-shadow-err',
          turnId: 't2',
          sourceId: 'unknown-source',
          playerMessages: ['Hola'],
        }),
      });
      assert.equal(unknownSource.status, 404);

      evaluator.setShouldFail(true);
      const unavailable = await fetch(`${url}/api/remanencia/source-evidence/evaluate`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
          conversationId: 'api-shadow-err',
          turnId: 't3',
          sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
          playerMessages: ['El hotel aparece en la nota.'],
        }),
      });
      assert.equal(unavailable.status, 503);
    } finally {
      await serverInstance.stop();
    }

    const badOutputServer = createAssistantServer({
      worldCore: new InMemoryWorldCoreAdapter(),
      metaModel: new MockMetaModelAdapter(),
      sourceEvidenceEvaluator: new MockSourceEvidenceEvaluatorAdapter({
        customResponse: () => '{bad json',
      }),
    });
    await badOutputServer.start(0, '127.0.0.1');
    const badAddr = badOutputServer.server.address() as any;
    try {
      const badOutput = await fetch(`http://127.0.0.1:${badAddr.port}/api/remanencia/source-evidence/evaluate`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
          conversationId: 'api-shadow-502',
          turnId: 't1',
          sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
          playerMessages: ['El hotel aparece en la nota.'],
        }),
      });
      assert.equal(badOutput.status, 502);
    } finally {
      await badOutputServer.stop();
    }
  });
});
