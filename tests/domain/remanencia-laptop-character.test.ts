import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import {
  InvalidRemanenciaLaptopModelOutputError,
  InvalidRemanenciaLaptopRequestError,
  buildRemanenciaLaptopPromptMessages,
  detectRemanenciaLaptopOutOfCharacterViolation,
  generateDeterministicLaptopFallbackReply,
  parseRemanenciaLaptopModelOutput,
  validateRemanenciaLaptopRequest,
} from '../../src/domain/remanencia-laptop-character.js';

describe('Remanencia Laptop Character Domain Tests', () => {
  const validPayload = {
    contractVersion: '1.0',
    conversationId: 'laptop-session-1',
    turnId: 'turn-1',
    language: 'es',
    message: 'Hola, encontré esta terminal encendida.',
    verificationState: 'information_insufficient',
  };

  it('accepts valid Spanish and English requests', () => {
    const validatedEs = validateRemanenciaLaptopRequest(validPayload);
    assert.equal(validatedEs.language, 'es');
    assert.equal(validatedEs.verificationState, 'information_insufficient');

    const validatedEn = validateRemanenciaLaptopRequest({
      ...validPayload,
      language: 'en',
      message: 'Hello, who is on the other side of this terminal?',
      verificationState: 'information_sufficient',
    });
    assert.equal(validatedEn.language, 'en');
    assert.equal(validatedEn.verificationState, 'information_sufficient');
  });

  it('rejects hidden Unity flags, QR status, article facts, or unknown properties', () => {
    assert.throws(
      () =>
        validateRemanenciaLaptopRequest({
          ...validPayload,
          newspaperAttended: true,
        }),
      InvalidRemanenciaLaptopRequestError
    );
    assert.throws(
      () =>
        validateRemanenciaLaptopRequest({
          ...validPayload,
          qrScanned: true,
        }),
      InvalidRemanenciaLaptopRequestError
    );
    assert.throws(
      () =>
        validateRemanenciaLaptopRequest({
          ...validPayload,
          matchedFacts: ['F1', 'F3'],
        }),
      InvalidRemanenciaLaptopRequestError
    );
    assert.throws(
      () =>
        validateRemanenciaLaptopRequest({
          ...validPayload,
          message: '   ',
        }),
      InvalidRemanenciaLaptopRequestError
    );
    assert.throws(
      () =>
        validateRemanenciaLaptopRequest({
          ...validPayload,
          message: 'x'.repeat(1001),
        }),
      InvalidRemanenciaLaptopRequestError
    );
  });

  it('keeps prompt strictly isolated from expected article facts, dates, QR answers, and Unity state', () => {
    const messages = buildRemanenciaLaptopPromptMessages({
      language: 'es',
      message: 'Encontré una nota digital sobre un edificio cerrado.',
      verificationState: 'information_insufficient',
      history: [{ speaker: 'player', text: 'Hola' }],
    });

    const systemText = messages.find((m) => m.role === 'system')?.content ?? '';
    const joinedAll = messages.map((m) => m.content).join('\n').toLowerCase();

    // Epistemic rules explicitly present without naming article answers
    assert.match(systemText, /do not know about or mention any newspaper/i);
    assert.match(systemText, /qr code/i);
    assert.match(systemText, /when it was published/i);

    // Must never contain article answers, dates, evidence IDs, or Unity flags
    for (const forbidden of [
      'palomas',
      'pronaf',
      'cobalto',
      'cobalt',
      '2024-11-10',
      'november 10',
      'noviembre',
      '10/11/2024',
      'blaire michel',
      'aztecaciudadjuarez',
      'remanencia_newspaper_attended',
      'clue:remanencia-hotel-newspaper-qr-05',
      'grant_origin',
    ]) {
      assert.equal(joinedAll.includes(forbidden), false, `Prompt must never include "${forbidden}".`);
    }
  });

  it('rejects markup, URLs, and leaked internal identifiers in model output', () => {
    assert.throws(
      () => parseRemanenciaLaptopModelOutput('<color=red>Hola</color>'),
      InvalidRemanenciaLaptopModelOutputError
    );
    assert.throws(
      () =>
        parseRemanenciaLaptopModelOutput(
          'Revisa https://www.aztecaciudadjuarez.com/noticias/... para más datos.'
        ),
      InvalidRemanenciaLaptopModelOutputError
    );
    assert.throws(
      () => parseRemanenciaLaptopModelOutput('Unlocked clue:remanencia-hotel-newspaper-qr-05'),
      InvalidRemanenciaLaptopModelOutputError
    );
    assert.throws(
      () => parseRemanenciaLaptopModelOutput('Flag remanencia_newspaper_attended set.'),
      InvalidRemanenciaLaptopModelOutputError
    );
  });

  it('fallback never reveals QR existence unprompted and reacts naturally when mentioned', () => {
    const unprompted = generateDeterministicLaptopFallbackReply({
      language: 'en',
      message: 'Is anyone there?',
      verificationState: 'information_insufficient',
    });
    assert.equal(unprompted.toLowerCase().includes('qr'), false);
    assert.equal(unprompted.toLowerCase().includes('newspaper'), false);

    const afterQrMentioned = generateDeterministicLaptopFallbackReply({
      language: 'en',
      message: 'I found a newspaper with a QR code, I have not scanned it yet.',
      verificationState: 'information_insufficient',
    });
    assert.match(afterQrMentioned.toLowerCase(), /where does it lead|qr/);

    const afterArticleOpened = generateDeterministicLaptopFallbackReply({
      language: 'es',
      message: 'Escaneé el código y me abrió un artículo de noticias.',
      verificationState: 'information_insufficient',
    });
    assert.match(afterArticleOpened.toLowerCase(), /fecha de publicaci[oó]n/);
    assert.equal(afterArticleOpened.toLowerCase().includes('noviembre'), false);
    assert.equal(afterArticleOpened.toLowerCase().includes('palomas'), false);
  });

  it('07.42A: initial prompt contains no synthetic assistant greeting and simple greetings make no unprompted assumptions', () => {
    const initialPrompt = buildRemanenciaLaptopPromptMessages({
      language: 'es',
      message: 'Hola.',
      verificationState: 'information_insufficient',
      history: [],
    });

    assert.equal(initialPrompt.length, 2);
    assert.equal(initialPrompt[0]?.role, 'system');
    assert.equal(initialPrompt[1]?.role, 'user');
    assert.equal(initialPrompt.some((m) => m.role === 'assistant'), false);
    assert.match(initialPrompt[1]!.content, /USER_MESSAGE:\nHola\./);

    for (const sample of [
      { lang: 'es' as const, msg: 'Hola.' },
      { lang: 'en' as const, msg: 'Hello.' },
    ]) {
      const reply = generateDeterministicLaptopFallbackReply({
        language: sample.lang,
        message: sample.msg,
        verificationState: 'information_insufficient',
        history: [],
      });
      const lower = reply.toLowerCase();
      for (const forbidden of [
        'periódico',
        'periodico',
        'newspaper',
        'qr',
        'artículo',
        'articulo',
        'article',
        'palomas',
        'cobalto',
        'cobalt',
        'terminal',
        'laptop',
        'computadora',
        'hotel',
        'juego',
        'game',
        'afuera',
        'outside',
        'misión',
        'mission',
        'pista',
        'clue',
        'salida',
        'exit',
      ]) {
        assert.equal(lower.includes(forbidden), false, `Greeting fallback must not mention "${forbidden}".`);
      }
    }
  });

  it('07.42B: system prompt contains no terminal-bound framing and memory fragment is allowlisted & isolated', () => {
    const basePrompt = buildRemanenciaLaptopPromptMessages({
      language: 'es',
      message: 'Hola!',
      verificationState: 'information_insufficient',
      history: [],
    });
    const sysLower = (basePrompt[0]?.content ?? '').toLowerCase();
    for (const removedFraming of [
      'isolated workstation terminal',
      'outside this terminal',
      'whoever is at the keyboard',
      'speaking through an isolated',
      'reported_missing_leg_rumor',
      'el riman',
      'lost a leg',
    ]) {
      assert.equal(
        sysLower.includes(removedFraming),
        false,
        `System prompt must not contain "${removedFraming}".`
      );
    }

    // Valid memory fragment surfaces vague unconfirmed rumor without mission/El Riman leaks
    const memReq = validateRemanenciaLaptopRequest({
      contractVersion: '1.0',
      conversationId: 'c-mem-1',
      turnId: 't-mem-1',
      language: 'es',
      message: 'Entiendo.',
      verificationState: 'information_sufficient',
      memoryFragment: 'reported_missing_leg_rumor',
    });
    assert.equal(memReq.memoryFragment, 'reported_missing_leg_rumor');

    // Empty string from Unity JsonUtility treated safely as absent; unknown fragment rejected
    const emptyMemReq = validateRemanenciaLaptopRequest({
      contractVersion: '1.0',
      conversationId: 'c-mem-2',
      turnId: 't-mem-2',
      language: 'en',
      message: 'Hello!',
      verificationState: 'information_insufficient',
      memoryFragment: '',
    });
    assert.equal(emptyMemReq.memoryFragment, undefined);

    assert.throws(
      () =>
        validateRemanenciaLaptopRequest({
          contractVersion: '1.0',
          conversationId: 'c-mem-3',
          turnId: 't-mem-3',
          language: 'en',
          message: 'Hi',
          verificationState: 'information_insufficient',
          memoryFragment: 'invented_secret_quest',
        }),
      InvalidRemanenciaLaptopRequestError
    );

    const memPrompt = buildRemanenciaLaptopPromptMessages({
      language: 'es',
      message: 'Gracias por revisar eso.',
      verificationState: 'information_sufficient',
      memoryFragment: 'reported_missing_leg_rumor',
    });
    const memTurnText = (memPrompt[memPrompt.length - 1]?.content ?? '').toLowerCase();
    assert.match(memTurnText, /lost a leg/);
    assert.equal(memTurnText.includes('el riman'), false);

    assert.throws(
      () => parseRemanenciaLaptopModelOutput('Quizás tenga que ver con El Riman.'),
      InvalidRemanenciaLaptopModelOutputError
    );

    const memFallbackEs = generateDeterministicLaptopFallbackReply({
      language: 'es',
      message: 'La nota es del 10/11/2024.',
      verificationState: 'information_sufficient',
      memoryFragment: 'reported_missing_leg_rumor',
    });
    assert.match(memFallbackEs.toLowerCase(), /perdido una pierna/);
    assert.match(memFallbackEs.toLowerCase(), /leyenda urbana/);
    for (const forbidden of ['el riman', 'misión', 'recompensa', 'objetivo', 'terminal', 'esqueleto', 'salida']) {
      assert.equal(memFallbackEs.toLowerCase().includes(forbidden), false);
    }
  });

  it('07.42C: Camila prompt, OOC detector, and fallback block gameplay/emergency advice while permitting hotel/door fiction', () => {
    const prompt = buildRemanenciaLaptopPromptMessages({
      language: 'es',
      message: '¿Cómo te llamas?',
      verificationState: 'information_insufficient',
    });
    const sysText = prompt[0]?.content ?? '';
    assert.match(sysText, /Camila/);
    assert.match(sysText, /NEVER treat fictional hotel or sealed-door descriptions as a real-world emergency/i);
    assert.match(sysText, /NEVER break character to mention a video game/i);

    // Clear OOC violations caught
    assert.equal(
      detectRemanenciaLaptopOutOfCharacterViolation('Abre el menú de pausa o consulta el mapa.', 'La puerta está sellada.'),
      'gameplay_meta'
    );
    assert.equal(
      detectRemanenciaLaptopOutOfCharacterViolation('Si es un juego, revisa los controles.', 'No encuentro salida.'),
      'gameplay_meta'
    );
    assert.equal(
      detectRemanenciaLaptopOutOfCharacterViolation('Llama al 911 o a servicios de emergencia y comparte tu ubicación.', 'Estoy en un hotel abandonado.'),
      'unsolicited_emergency_advice'
    );
    assert.equal(
      detectRemanenciaLaptopOutOfCharacterViolation('Desde esta terminal no puedo ver mucho afuera.', 'Hola'),
      'terminal_confinement'
    );

    // Ordinary hotel / door / uncertainty discussions remain permitted
    assert.equal(
      detectRemanenciaLaptopOutOfCharacterViolation(
        'Qué inquietante ese hotel abandonado y la puerta sellada. ¿Notas algún detalle cerca del pasillo?',
        'Estoy en un hotel abandonado con una puerta sellada.'
      ),
      null
    );

    // Fallback name + sealed door + hotel checks
    assert.equal(
      generateDeterministicLaptopFallbackReply({
        language: 'es',
        message: '¿Cómo te llamas?',
        verificationState: 'information_insufficient',
      }),
      'Me llamo Camila.'
    );
    assert.equal(
      generateDeterministicLaptopFallbackReply({
        language: 'en',
        message: 'What is your name?',
        verificationState: 'information_insufficient',
      }),
      'My name is Camila.'
    );

    const doorFallback = generateDeterministicLaptopFallbackReply({
      language: 'es',
      message: 'No hay nada que me indique cómo salir y la puerta por donde entré está sellada.',
      verificationState: 'information_insufficient',
    });
    assert.equal(detectRemanenciaLaptopOutOfCharacterViolation(doorFallback), null);
  });
});
