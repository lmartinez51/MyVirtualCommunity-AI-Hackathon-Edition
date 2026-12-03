import assert from 'node:assert/strict';
import { afterEach, describe, it } from 'node:test';
import { AddressInfo } from 'node:net';
import { MockMetaModelAdapter } from '../../src/adapters/mock-meta-model-adapter.js';
import { createAssistantServer } from '../../src/server/index.js';
import { WorldCorePort } from '../../src/ports/world-core-port.js';

describe('POST /api/remanencia/hotel/conversation API Integration Tests', () => {
  const serversToClose: Array<{ stop: () => Promise<void> }> = [];

  afterEach(async () => {
    while (serversToClose.length > 0) {
      const s = serversToClose.pop();
      if (s) await s.stop();
    }
  });

  async function startTestServer(mockModel: MockMetaModelAdapter) {
    let worldCoreCalls = 0;
    const worldCoreSpy = new Proxy(
      {},
      {
        get(_target, prop) {
          if (prop === 'mode') return 'in-memory';
          return () => {
            worldCoreCalls++;
            throw new Error(`WorldCore method "${String(prop)}" should not be called by Hotel API`);
          };
        },
      }
    ) as unknown as WorldCorePort;

    const assistant = createAssistantServer({
      metaModel: mockModel,
      worldCore: worldCoreSpy,
    });
    await assistant.start(0, '127.0.0.1');
    serversToClose.push(assistant);
    const addr = assistant.server.address() as AddressInfo;
    return {
      baseUrl: `http://127.0.0.1:${addr.port}`,
      getWorldCoreCalls: () => worldCoreCalls,
    };
  }

  const validRequest = {
    contractVersion: '1.0',
    conversationId: 'http-conv-1',
    turnId: 'http-turn-1',
    language: 'es',
    message: 'Solicito permiso para retirarme del edificio.',
    observedContext: {
      entryRoute: 'milestone:backrooms-entered-via-veil',
      inspectedEvidenceIds: ['clue:remanencia-hotel-register-02'],
      narrativeFlags: [],
    },
  };

  it('serves valid Spanish and English requests with exact top-level contract envelope and no World Core mutation', async () => {
    const mockModel = new MockMetaModelAdapter();
    const { baseUrl, getWorldCoreCalls } = await startTestServer(mockModel);

    const resEs = await fetch(`${baseUrl}/api/remanencia/hotel/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(validRequest),
    });
    assert.equal(resEs.status, 200);
    const bodyEs = (await resEs.json()) as any;
    assert.deepEqual(Object.keys(bodyEs).sort(), [
      'contractVersion',
      'conversationId',
      'decisionProposal',
      'reply',
      'turnId',
    ]);
    assert.equal(bodyEs.contractVersion, '1.0');
    assert.equal(bodyEs.conversationId, 'http-conv-1');
    assert.equal(bodyEs.turnId, 'http-turn-1');
    assert.equal(bodyEs.reply.mode, 'SPEAK');
    assert.equal(bodyEs.decisionProposal, 'UNDECIDED');

    const resEn = await fetch(`${baseUrl}/api/remanencia/hotel/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        ...validRequest,
        conversationId: 'http-conv-2',
        turnId: 'http-turn-1',
        language: 'en',
        message: 'May I leave now?',
      }),
    });
    assert.equal(resEn.status, 200);
    const bodyEn = (await resEn.json()) as any;
    assert.equal(bodyEn.decisionProposal, 'UNDECIDED');
    assert.match(bodyEn.reply.text, /received/i);

    assert.equal(getWorldCoreCalls(), 0);
  });

  it('returns 400 on invalid JSON, bad contractVersion, or unexpected fields', async () => {
    const { baseUrl } = await startTestServer(new MockMetaModelAdapter());

    const malformed = await fetch(`${baseUrl}/api/remanencia/hotel/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: '{invalid-json',
    });
    assert.equal(malformed.status, 400);

    const wrongVersion = await fetch(`${baseUrl}/api/remanencia/hotel/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ ...validRequest, contractVersion: '0.9' }),
    });
    assert.equal(wrongVersion.status, 400);

    const unexpectedProp = await fetch(`${baseUrl}/api/remanencia/hotel/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ ...validRequest, playerId: 'leak' }),
    });
    assert.equal(unexpectedProp.status, 400);

    const unallowlistedContext = await fetch(`${baseUrl}/api/remanencia/hotel/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        ...validRequest,
        observedContext: {
          entryRoute: 'invented-route',
          inspectedEvidenceIds: [],
          narrativeFlags: [],
        },
      }),
    });
    assert.equal(unallowlistedContext.status, 400);
  });

  it('returns 409 on duplicate turnId within the same conversation', async () => {
    const { baseUrl } = await startTestServer(new MockMetaModelAdapter());

    const first = await fetch(`${baseUrl}/api/remanencia/hotel/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(validRequest),
    });
    assert.equal(first.status, 200);

    const duplicate = await fetch(`${baseUrl}/api/remanencia/hotel/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(validRequest),
    });
    assert.equal(duplicate.status, 409);
  });

  it('returns 502 without leaking raw model text when model outputs invalid JSON or unknown enum', async () => {
    const mockModel = new MockMetaModelAdapter({
      customRemanenciaHotelResponse: () =>
        JSON.stringify({
          reply: { mode: 'SPEAK', text: 'Secret leaked phrase' },
          decisionProposal: 'FREE_EXIT_NOW',
        }),
    });
    const { baseUrl } = await startTestServer(mockModel);

    const res = await fetch(`${baseUrl}/api/remanencia/hotel/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(validRequest),
    });
    assert.equal(res.status, 502);
    const body = (await res.json()) as any;
    assert.equal(body.success, false);
    assert.equal(body.error.code, 'invalid-hotel-model-output');
    assert.equal(body.decisionProposal, undefined);
    assert.equal(JSON.stringify(body).includes('Secret leaked phrase'), false);

    mockModel.setCustomRemanenciaHotelResponse(() =>
      JSON.stringify({
        reply: { mode: 'SPEAK', text: '<color=red>Hidden markup</color>' },
        decisionProposal: 'UNDECIDED',
      })
    );
    const markupRes = await fetch(`${baseUrl}/api/remanencia/hotel/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ ...validRequest, turnId: 'http-turn-markup' }),
    });
    assert.equal(markupRes.status, 502);
    const markupBody = (await markupRes.json()) as any;
    assert.equal(markupBody.error.code, 'invalid-hotel-model-output');
    assert.equal(markupBody.decisionProposal, undefined);
  });

  it('returns 503 on provider failure and never falls back to RETAIN or a grant', async () => {
    const mockModel = new MockMetaModelAdapter({
      shouldFail: true,
      failureError: new Error('Bearer secret_leak_key_12345'),
    });
    const { baseUrl } = await startTestServer(mockModel);

    const res = await fetch(`${baseUrl}/api/remanencia/hotel/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(validRequest),
    });
    assert.equal(res.status, 503);
    const body = (await res.json()) as any;
    assert.equal(body.success, false);
    assert.equal(body.error.code, 'hotel-provider-unavailable');
    assert.equal(body.decisionProposal, undefined);
    assert.equal(JSON.stringify(body).includes('secret_leak_key_12345'), false);
  });
});
