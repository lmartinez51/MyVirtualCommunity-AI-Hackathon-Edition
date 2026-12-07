import assert from 'node:assert/strict';
import { afterEach, describe, it } from 'node:test';
import { AddressInfo } from 'node:net';
import { MockMetaModelAdapter } from '../../src/adapters/mock-meta-model-adapter.js';
import { createAssistantServer } from '../../src/server/index.js';
import { WorldCorePort } from '../../src/ports/world-core-port.js';

describe('POST /api/remanencia/laptop/conversation API Integration Tests', () => {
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
            throw new Error(`WorldCore method "${String(prop)}" must not be called by Laptop API`);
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

  it('serves POST /api/remanencia/laptop/conversation with zero WorldCore calls while keeping Hotel route unchanged', async () => {
    const mockModel = new MockMetaModelAdapter();
    const { baseUrl, getWorldCoreCalls } = await startTestServer(mockModel);

    const resLaptop = await fetch(`${baseUrl}/api/remanencia/laptop/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        contractVersion: '1.0',
        conversationId: 'http-laptop-1',
        turnId: 'turn-1',
        language: 'es',
        message: 'Encontré un periódico con un código QR.',
        verificationState: 'information_insufficient',
      }),
    });
    assert.equal(resLaptop.status, 200);
    const laptopBody = (await resLaptop.json()) as any;
    assert.equal(laptopBody.contractVersion, '1.0');
    assert.equal(laptopBody.conversationId, 'http-laptop-1');
    assert.equal(laptopBody.turnId, 'turn-1');
    assert.equal(typeof laptopBody.reply?.text, 'string');
    assert.match(laptopBody.reply.text.toLowerCase(), /c[oó]digo|qr/);

    // Verify Hotel endpoint remains separate and behaves identically
    const resHotel = await fetch(`${baseUrl}/api/remanencia/hotel/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        contractVersion: '1.0',
        conversationId: 'http-hotel-1',
        turnId: 'turn-1',
        language: 'es',
        message: 'Solicito permiso para salir.',
        observedContext: {
          entryRoute: 'milestone:backrooms-entered-via-veil',
          inspectedEvidenceIds: [],
          narrativeFlags: [],
        },
      }),
    });
    assert.equal(resHotel.status, 200);
    const hotelBody = (await resHotel.json()) as any;
    assert.equal(hotelBody.decisionProposal, 'UNDECIDED');
    assert.equal(getWorldCoreCalls(), 0);
  });

  it('returns 400 on hidden Unity keys, 409 on duplicate turnId, 502 on bad model output, and 503 on outage', async () => {
    const mockModel = new MockMetaModelAdapter();
    const { baseUrl } = await startTestServer(mockModel);

    const resBad = await fetch(`${baseUrl}/api/remanencia/laptop/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        contractVersion: '1.0',
        conversationId: 'http-laptop-err',
        turnId: 't1',
        language: 'en',
        message: 'Hi',
        verificationState: 'information_insufficient',
        qrScanned: true,
      }),
    });
    assert.equal(resBad.status, 400);

    const validTurn = {
      contractVersion: '1.0',
      conversationId: 'http-laptop-err',
      turnId: 't-dup',
      language: 'en',
      message: 'Hello there.',
      verificationState: 'information_insufficient',
    };
    const ok = await fetch(`${baseUrl}/api/remanencia/laptop/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(validTurn),
    });
    assert.equal(ok.status, 200);

    const dup = await fetch(`${baseUrl}/api/remanencia/laptop/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(validTurn),
    });
    assert.equal(dup.status, 409);

    mockModel.setCustomRemanenciaLaptopResponse(() => '<b>Invalid HTML</b>');
    const badOutput = await fetch(`${baseUrl}/api/remanencia/laptop/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ ...validTurn, turnId: 't-bad-out' }),
    });
    assert.equal(badOutput.status, 502);

    mockModel.setCustomRemanenciaLaptopResponse(undefined);
    mockModel.setShouldFail(true);
    const unavailable = await fetch(`${baseUrl}/api/remanencia/laptop/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ ...validTurn, turnId: 't-unavail' }),
    });
    assert.equal(unavailable.status, 503);
  });

  it('07.42A: first POST player greeting runs against empty model history and does not inject newspaper/QR/article assumptions', async () => {
    const mockModel = new MockMetaModelAdapter();
    const { baseUrl } = await startTestServer(mockModel);

    const resGreeting = await fetch(`${baseUrl}/api/remanencia/laptop/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        contractVersion: '1.0',
        conversationId: 'http-empty-start-1',
        turnId: 'turn-1',
        language: 'es',
        message: 'Hola.',
        verificationState: 'information_insufficient',
      }),
    });

    assert.equal(resGreeting.status, 200);
    assert.equal(mockModel.lastRemanenciaLaptopContextReceived?.history?.length, 0);
    assert.equal(mockModel.lastRemanenciaLaptopContextReceived?.userMessage, 'Hola.');
    const body = (await resGreeting.json()) as any;
    const lower = String(body.reply?.text ?? '').toLowerCase();
    assert.match(lower, /hola/);
    for (const forbidden of ['terminal', 'laptop', 'hotel', 'juego', 'afuera', 'qr', 'periódico', 'palomas', 'cobalto', 'misión', 'pista', 'salida']) {
      assert.equal(lower.includes(forbidden), false, `API greeting must not include "${forbidden}".`);
    }

    // 07.42B: API accepts memoryFragment allowlist and rejects arbitrary values
    const resInvalidMem = await fetch(`${baseUrl}/api/remanencia/laptop/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        contractVersion: '1.0',
        conversationId: 'http-empty-start-1',
        turnId: 'turn-bad-mem',
        language: 'es',
        message: 'Gracias.',
        verificationState: 'information_sufficient',
        memoryFragment: 'unknown_fragment',
      }),
    });
    assert.equal(resInvalidMem.status, 400);

    const resMem = await fetch(`${baseUrl}/api/remanencia/laptop/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        contractVersion: '1.0',
        conversationId: 'http-empty-start-1',
        turnId: 'turn-2',
        language: 'es',
        message: 'Eso es todo lo que decía el artículo.',
        verificationState: 'information_sufficient',
        memoryFragment: 'reported_missing_leg_rumor',
      }),
    });
    assert.equal(resMem.status, 200);
    const memBody = (await resMem.json()) as any;
    assert.match(String(memBody.reply?.text ?? '').toLowerCase(), /perdido una pierna/);

    // 07.42C: Camila answers name question cleanly without terminal/game leaks
    const resName = await fetch(`${baseUrl}/api/remanencia/laptop/conversation`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        contractVersion: '1.0',
        conversationId: 'http-empty-start-1',
        turnId: 'turn-3',
        language: 'es',
        message: '¿Cómo te llamas?',
        verificationState: 'information_sufficient',
      }),
    });
    assert.equal(resName.status, 200);
    const nameBody = (await resName.json()) as any;
    assert.equal(nameBody.reply?.text, 'Me llamo Camila.');
  });
});
