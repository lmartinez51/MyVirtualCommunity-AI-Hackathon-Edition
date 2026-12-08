import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import { MockMetaModelAdapter } from '../../src/adapters/mock-meta-model-adapter.js';
import {
  DuplicateRemanenciaLaptopTurnError,
  RemanenciaLaptopProviderUnavailableError,
  TalkToRemanenciaLaptopUseCase,
} from '../../src/application/talk-to-remanencia-laptop.js';
import { TalkToRemanenciaHotelUseCase } from '../../src/application/talk-to-remanencia-hotel.js';

describe('TalkToRemanenciaLaptopUseCase Application Tests', () => {
  it('maintains bounded session history completely isolated from TalkToRemanenciaHotelUseCase', async () => {
    const mockModel = new MockMetaModelAdapter();
    const laptopUseCase = new TalkToRemanenciaLaptopUseCase({
      metaModel: mockModel,
      maxHistoryTurns: 4,
    });
    const hotelUseCase = new TalkToRemanenciaHotelUseCase({
      metaModel: mockModel,
    });

    const r1 = await laptopUseCase.execute({
      contractVersion: '1.0',
      conversationId: 'conv-shared-id-check',
      turnId: 't1',
      language: 'en',
      message: 'I found a newspaper with a QR code.',
      verificationState: 'information_insufficient',
    });
    assert.match(r1.reply.text.toLowerCase(), /where does it lead|qr/);

    // Verify Hotel use case has zero shared history with laptop session
    assert.equal(hotelUseCase.getSessionHistorySnapshot('conv-shared-id-check').length, 0);

    // Send 2 more turns -> history bounded at 4 messages (2 user + 2 assistant)
    await laptopUseCase.execute({
      contractVersion: '1.0',
      conversationId: 'conv-shared-id-check',
      turnId: 't2',
      language: 'en',
      message: 'I scanned it and it opened a news article.',
      verificationState: 'information_insufficient',
    });
    await laptopUseCase.execute({
      contractVersion: '1.0',
      conversationId: 'conv-shared-id-check',
      turnId: 't3',
      language: 'en',
      message: 'Here are the remaining details.',
      verificationState: 'information_sufficient',
    });

    const hist = laptopUseCase.getSessionHistorySnapshot('conv-shared-id-check');
    assert.equal(hist.length, 4);
    assert.equal(hist[0]?.text, 'I scanned it and it opened a news article.');
    assert.equal(mockModel.lastRemanenciaLaptopContextReceived?.verificationState, 'information_sufficient');
  });

  it('rejects duplicate turnId and wraps provider outages safely without losing state', async () => {
    const mockModel = new MockMetaModelAdapter();
    const useCase = new TalkToRemanenciaLaptopUseCase({ metaModel: mockModel });

    await useCase.execute({
      contractVersion: '1.0',
      conversationId: 'laptop-c2',
      turnId: 'turn-dup',
      language: 'es',
      message: 'Hola terminal.',
      verificationState: 'information_insufficient',
    });

    await assert.rejects(
      () =>
        useCase.execute({
          contractVersion: '1.0',
          conversationId: 'laptop-c2',
          turnId: 'turn-dup',
          language: 'es',
          message: 'Hola terminal.',
          verificationState: 'information_insufficient',
        }),
      DuplicateRemanenciaLaptopTurnError
    );

    mockModel.setShouldFail(true);
    await assert.rejects(
      () =>
        useCase.execute({
          contractVersion: '1.0',
          conversationId: 'laptop-c2',
          turnId: 'turn-retry',
          language: 'es',
          message: '¿Sigues ahí?',
          verificationState: 'information_insufficient',
        }),
      RemanenciaLaptopProviderUnavailableError
    );

    // After recovery, turn-retry can be retried cleanly
    mockModel.setShouldFail(false);
    const recovered = await useCase.execute({
      contractVersion: '1.0',
      conversationId: 'laptop-c2',
      turnId: 'turn-retry',
      language: 'es',
      message: '¿Sigues ahí?',
      verificationState: 'information_insufficient',
    });
    assert.ok(recovered.reply.text.length > 0);
  });

  it('response contract contains only conversational reply without progression or evidence authority', async () => {
    const mockModel = new MockMetaModelAdapter({
      customRemanenciaLaptopResponse: () => 'Gracias, eso empieza a tener sentido.',
    });
    const useCase = new TalkToRemanenciaLaptopUseCase({ metaModel: mockModel });

    const res = await useCase.execute({
      contractVersion: '1.0',
      conversationId: 'laptop-c3',
      turnId: 'turn-1',
      language: 'es',
      message: 'La nota menciona los detalles completos.',
      verificationState: 'information_sufficient',
    });

    assert.deepEqual(Object.keys(res).sort(), [
      'contractVersion',
      'conversationId',
      'memoryFragmentDisclosed',
      'reply',
      'turnId',
    ]);
    assert.equal(res.memoryFragmentDisclosed, false);
    assert.deepEqual(Object.keys(res.reply), ['text']);
  });

  it('07.42A: starts every brand-new conversation with empty history and submits player greeting first', async () => {
    const mockModel = new MockMetaModelAdapter();
    const useCase = new TalkToRemanenciaLaptopUseCase({ metaModel: mockModel });

    assert.equal(useCase.getSessionHistorySnapshot('brand-new-1').length, 0);

    const firstReply = await useCase.execute({
      contractVersion: '1.0',
      conversationId: 'brand-new-1',
      turnId: 'turn-1',
      language: 'es',
      message: 'Hola.',
      verificationState: 'information_insufficient',
    });

    assert.equal(mockModel.lastRemanenciaLaptopContextReceived?.history?.length, 0);
    assert.equal(mockModel.lastRemanenciaLaptopContextReceived?.userMessage, 'Hola.');
    assert.equal(firstReply.reply.text.toLowerCase().includes('qr'), false);
    assert.equal(firstReply.reply.text.toLowerCase().includes('periódico'), false);
    assert.equal(firstReply.reply.text.toLowerCase().includes('palomas'), false);
    assert.equal(useCase.getSessionHistorySnapshot('brand-new-1').length, 2);
    assert.equal(useCase.getSessionHistorySnapshot('brand-new-1')[0]?.speaker, 'player');

    // A genuinely new conversation ID must also start completely empty
    assert.equal(useCase.getSessionHistorySnapshot('brand-new-2').length, 0);
  });

  it('07.42B: delivers reported_missing_leg_rumor memory fragment when supplied and stays silent on hotel/confinement', async () => {
    const mockModel = new MockMetaModelAdapter();
    const useCase = new TalkToRemanenciaLaptopUseCase({ metaModel: mockModel });

    const hotelMention = await useCase.execute({
      contractVersion: '1.0',
      conversationId: 'identity-check-1',
      turnId: 't1',
      language: 'en',
      message: 'I am standing inside a strange Hotel and want to leave.',
      verificationState: 'information_insufficient',
    });
    const hotelLower = hotelMention.reply.text.toLowerCase();
    assert.equal(hotelLower.includes('i am in the hotel'), false);
    assert.equal(hotelLower.includes('this terminal'), false);

    const memTurn = await useCase.execute({
      contractVersion: '1.0',
      conversationId: 'identity-check-1',
      turnId: 't2',
      language: 'en',
      message: 'I shared all the article details.',
      verificationState: 'information_sufficient',
      memoryFragment: 'reported_missing_leg_rumor',
    });
    // 07.45: model receives no duplicate memoryFragment instruction; disclosure is deterministically composed
    assert.equal(mockModel.lastRemanenciaLaptopContextReceived?.memoryFragment, undefined);
    assert.equal(memTurn.memoryFragmentDisclosed, true);
    assert.match(memTurn.reply.text.toLowerCase(), /lost a leg/);
    assert.equal(memTurn.reply.text.toLowerCase().includes('mission'), false);
    assert.equal(memTurn.reply.text.toLowerCase().includes('el riman'), false);
  });

  it('07.42C: performs at most one corrective regeneration on OOC reply and falls back safely if violation persists', async () => {
    let calls = 0;
    const mockRecoverable = new MockMetaModelAdapter({
      customRemanenciaLaptopResponse: (ctx) => {
        calls++;
        if (!ctx.correctiveReminder) {
          return 'En este videojuego puedes abrir el menú de pausa o revisar el mapa.';
        }
        return 'Qué extraño suena lo de esa puerta sellada. ¿Viste algo cerca de la entrada?';
      },
    });
    const uc1 = new TalkToRemanenciaLaptopUseCase({ metaModel: mockRecoverable });
    const recovered = await uc1.execute({
      contractVersion: '1.0',
      conversationId: 'ooc-recover-1',
      turnId: 't1',
      language: 'es',
      message: 'La puerta está sellada, ¿tienes alguna sugerencia?',
      verificationState: 'information_insufficient',
    });
    assert.equal(calls, 2);
    assert.equal(recovered.reply.text.toLowerCase().includes('videojuego'), false);
    assert.match(recovered.reply.text.toLowerCase(), /puerta sellada/);

    // Persistent OOC violation across initial + single retry falls back to in-character Camila response (no infinite retry)
    let persistentCalls = 0;
    const mockPersistentOoc = new MockMetaModelAdapter({
      customRemanenciaLaptopResponse: () => {
        persistentCalls++;
        return 'Llama al 911 o contacta a servicios de emergencia y comparte tu ubicación.';
      },
    });
    const uc2 = new TalkToRemanenciaLaptopUseCase({ metaModel: mockPersistentOoc });
    const safeReply = await uc2.execute({
      contractVersion: '1.0',
      conversationId: 'ooc-fallback-1',
      turnId: 't1',
      language: 'es',
      message: 'Estoy dentro de un hotel abandonado pero no encuentro la salida.',
      verificationState: 'information_insufficient',
    });
    assert.equal(persistentCalls, 2);
    assert.equal(safeReply.reply.text.includes('911'), false);
    assert.equal(safeReply.reply.text.toLowerCase().includes('emergencia'), false);
    assert.match(safeReply.reply.text.toLowerCase(), /ordenar la informaci[oó]n/);

    // 07.42D: meta_framing triggers one corrective regeneration with developer reminder and falls back if persistent
    let metaCalls = 0;
    const mockMetaFraming = new MockMetaModelAdapter({
      customRemanenciaLaptopResponse: (ctx) => {
        metaCalls++;
        assert.equal(
          typeof ctx.correctiveReminder,
          metaCalls === 1 ? 'undefined' : 'string'
        );
        return 'Dentro de tu historia suena tenso lo que pasa en la narración.';
      },
    });
    const ucMeta = new TalkToRemanenciaLaptopUseCase({ metaModel: mockMetaFraming });
    const metaFallback = await ucMeta.execute({
      contractVersion: '1.0',
      conversationId: 'meta-framing-fallback-1',
      turnId: 't1',
      language: 'es',
      message: 'La puerta por donde entré está sellada. ¿Qué sugieres?',
      verificationState: 'information_insufficient',
    });
    assert.equal(metaCalls, 2);
    assert.equal(
      metaFallback.reply.text,
      'Entiendo que la entrada está sellada. Si quieres, podemos repasar lo que ya encontraste o leíste para ver si algún detalle encaja.'
    );
  });

  it('07.42G: retains 24 bounded message entries (12 exchanges) and limits physical_absence_disclaimer retry to 1', async () => {
    const mockHistory = new MockMetaModelAdapter({
      customRemanenciaLaptopResponse: (ctx) => `Respuesta sobre: ${ctx.userMessage}`,
    });
    const ucHistory = new TalkToRemanenciaLaptopUseCase({ metaModel: mockHistory });

    // Execute 13 exchanges (26 individual entries generated -> bounded to latest 24 = 12 exchanges)
    for (let i = 1; i <= 13; i++) {
      await ucHistory.execute({
        contractVersion: '1.0',
        conversationId: 'bounded-24-check',
        turnId: `turn-${i}`,
        language: 'es',
        message: `Mensaje ${i}`,
        verificationState: 'information_insufficient',
      });
    }

    const snapshot = ucHistory.getSessionHistorySnapshot('bounded-24-check');
    assert.equal(snapshot.length, 24);
    // Exchange 1 (Mensaje 1 + Respuesta sobre: Mensaje 1) evicted; Exchange 2 is now oldest
    assert.equal(snapshot[0]?.speaker, 'player');
    assert.equal(snapshot[0]?.text, 'Mensaje 2');
    assert.equal(snapshot[1]?.speaker, 'assistant');
    assert.equal(snapshot[1]?.text, 'Respuesta sobre: Mensaje 2');
    assert.equal(snapshot[22]?.text, 'Mensaje 13');
    assert.equal(snapshot[23]?.text, 'Respuesta sobre: Mensaje 13');

    // Physical-absence disclaimer triggers at most 1 retry with reminder and falls back safely
    let calls = 0;
    const mockPhysicalAbsence = new MockMetaModelAdapter({
      customRemanenciaLaptopResponse: (ctx) => {
        calls++;
        assert.equal(typeof ctx.correctiveReminder, calls === 1 ? 'undefined' : 'string');
        if (calls === 2) {
          assert.match(ctx.correctiveReminder ?? '', /physical absence/i);
        }
        return 'No puedo ver el lugar porque no estoy físicamente ahí.';
      },
    });
    const ucAbsence = new TalkToRemanenciaLaptopUseCase({ metaModel: mockPhysicalAbsence });
    const fallbackRes = await ucAbsence.execute({
      contractVersion: '1.0',
      conversationId: 'absence-retry-1',
      turnId: 't1',
      language: 'es',
      message: 'Quiero salir de aquí, ayúdame.',
      verificationState: 'information_insufficient',
    });
    assert.equal(calls, 2);
    assert.match(fallbackRes.reply.text.toLowerCase(), /ordenar la informaci[oó]n/);
  });

  it('07.45: deterministically composes localized memory disclosure into live replies, history, and language fallback', async () => {
    // Live model omits the missing leg entirely; use case must append localized ES disclosure
    // (detecting Spanish input even if UI fallback language was "en") and persist it in history.
    const mockOmittingModel = new MockMetaModelAdapter({
      customRemanenciaLaptopResponse: () =>
        'Entiendo lo que mencionas sobre el artículo y el hotel.',
    });
    const uc = new TalkToRemanenciaLaptopUseCase({ metaModel: mockOmittingModel });

    const res = await uc.execute({
      contractVersion: '1.0',
      conversationId: 'mem-compose-es-1',
      turnId: 't1',
      language: 'en',
      message: 'Si, habla de un hotel abandonado con Cobalto 60.',
      verificationState: 'information_sufficient',
      memoryFragment: 'reported_missing_leg_rumor',
    });

    assert.equal(res.memoryFragmentDisclosed, true);
    assert.equal(mockOmittingModel.lastRemanenciaLaptopContextReceived?.language, 'es');
    assert.equal(mockOmittingModel.lastRemanenciaLaptopContextReceived?.memoryFragment, undefined);
    assert.match(res.reply.text, /registros que conservo/i);
    assert.match(res.reply.text, /perdido una pierna/i);

    // Final composed reply (including disclosure) is stored in backend session history
    const hist = uc.getSessionHistorySnapshot('mem-compose-es-1');
    assert.equal(hist.length, 2);
    assert.equal(hist[1]?.text, res.reply.text);

    // When no memoryFragment is supplied, no disclosure is injected and memoryFragmentDisclosed === false
    const plainRes = await uc.execute({
      contractVersion: '1.0',
      conversationId: 'mem-compose-es-1',
      turnId: 't2',
      language: 'es',
      message: 'Gracias Camila.',
      verificationState: 'information_sufficient',
    });
    assert.equal(plainRes.memoryFragmentDisclosed, false);
    assert.equal(plainRes.reply.text.includes('perdido una pierna'), false);
  });
});
