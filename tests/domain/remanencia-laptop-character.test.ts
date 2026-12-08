import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import {
  CAMILA_CORRECTIVE_REGENERATION_REMINDER,
  CAMILA_DEVELOPER_PROMPT,
  CAMILA_MISSING_LEG_RECOLLECTION_INSTRUCTION,
  InvalidRemanenciaLaptopModelOutputError,
  InvalidRemanenciaLaptopRequestError,
  REMANENCIA_LAPTOP_LIMITS,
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

    const developerText = messages.find((m) => m.role === 'developer')?.content ?? '';
    const joinedAll = messages.map((m) => m.content).join('\n').toLowerCase();

    // Uses verbatim CAMILA_DEVELOPER_PROMPT in leading developer message & separates player turn cleanly
    assert.equal(messages[0]?.role, 'developer');
    assert.equal(developerText.startsWith(CAMILA_DEVELOPER_PROMPT), true);
    assert.equal(messages[1]?.role, 'user');
    assert.equal(messages[1]?.content, 'Hola');
    assert.equal(messages[2]?.role, 'user');
    assert.equal(messages[2]?.content, 'Encontré una nota digital sobre un edificio cerrado.');

    // Must never contain article dates, author, URL, PRONAF, Unity flags, evidence IDs, or meta-framing prose
    for (const forbidden of [
      'pronaf',
      '2024-11-10',
      'november 10',
      'noviembre',
      '10/11/2024',
      'blaire michel',
      'aztecaciudadjuarez',
      'remanencia_newspaper_attended',
      'clue:remanencia-hotel-newspaper-qr-05',
      'grant_origin',
      'fictional story context',
      'within their story',
      'purely as narrative conversation',
      'dentro de tu historia',
      'en la narración',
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
    assert.equal(initialPrompt[0]?.role, 'developer');
    assert.equal(initialPrompt[1]?.role, 'user');
    assert.equal(initialPrompt.some((m) => m.role === 'assistant'), false);
    assert.equal(initialPrompt[1]?.content, 'Hola.');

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
      correctiveReminder: CAMILA_CORRECTIVE_REGENERATION_REMINDER,
    });
    const memDevText = memPrompt[0]?.content ?? '';
    const memUserText = memPrompt[memPrompt.length - 1]?.content ?? '';
    assert.equal(memPrompt[0]?.role, 'developer');
    // 07.45: model prompt does NOT duplicate memory recollection; handled deterministically post-generation
    assert.equal(memDevText.includes(CAMILA_MISSING_LEG_RECOLLECTION_INSTRUCTION), false);
    assert.equal(memDevText.includes(CAMILA_CORRECTIVE_REGENERATION_REMINDER), true);
    assert.equal(memPrompt[memPrompt.length - 1]?.role, 'user');
    assert.equal(memUserText, 'Gracias por revisar eso.');
    assert.equal(memDevText.toLowerCase().includes('el riman'), false);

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

  it('07.42D: Camila developer prompt, meta_framing detector, and non-directional fallbacks work cleanly', () => {
    const prompt = buildRemanenciaLaptopPromptMessages({
      language: 'es',
      message: '¿Cómo te llamas?',
      verificationState: 'information_insufficient',
    });
    const devText = prompt[0]?.content ?? '';
    assert.equal(prompt[0]?.role, 'developer');
    assert.equal(devText.startsWith(CAMILA_DEVELOPER_PROMPT), true);
    assert.match(devText, /Do not give instructions about menus/i);
    assert.match(devText, /Do not provide emergency telephone numbers/i);

    // 07.42D meta_framing phrases in ES and EN are caught
    for (const metaSample of [
      'Puedo ayudarte dentro de tu historia si me cuentas más.',
      'Eso suena inquietante en tu historia.',
      'En la narración esa puerta parece importante.',
      'Dentro de la narración no siempre hay señales claras.',
      'Como parte de la narración conviene esperar.',
      'En esta historia hay muchas sombras.',
      'Como parte de esta historia suena tenso.',
      'We can figure this out within your story.',
      'In your story, the entrance is sealed.',
      'In the narrative it makes sense to hesitate.',
      'Within the narrative you are unsure.',
      'As part of the story, this feels eerie.',
      'As part of this narrative things are hidden.',
      'In this scenario you might want to stay calm.',
    ]) {
      assert.equal(
        detectRemanenciaLaptopOutOfCharacterViolation(metaSample, 'La puerta está sellada.'),
        'meta_framing',
        `Expected meta_framing violation for: "${metaSample}"`
      );
    }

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

    // Ordinary mentions of news articles, urban legends, hotels, doors, or uncertainty remain permitted
    for (const validSample of [
      'Qué inquietante ese hotel abandonado y la puerta sellada. ¿Qué has intentado hasta ahora?',
      '¿Qué dice esa historia periodística sobre el edificio y su fecha de publicación?',
      'Es una leyenda urbana bastante extraña; parece que la historia histórica nunca tuvo confirmación.',
    ]) {
      assert.equal(
        detectRemanenciaLaptopOutOfCharacterViolation(validSample, 'Encontré un artículo.'),
        null,
        `Must not falsely reject valid prose: "${validSample}"`
      );
    }

    // Fallback name + non-directional sealed door & hotel responses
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

    const doorFallbackEs = generateDeterministicLaptopFallbackReply({
      language: 'es',
      message: 'No hay nada que me indique cómo salir y la puerta por donde entré está sellada.',
      verificationState: 'information_insufficient',
    });
    const hotelFallbackEs = generateDeterministicLaptopFallbackReply({
      language: 'es',
      message: 'Estoy atorado en el Hotel y no sé cómo salir.',
      verificationState: 'information_insufficient',
    });
    assert.equal(detectRemanenciaLaptopOutOfCharacterViolation(doorFallbackEs), null);
    assert.equal(detectRemanenciaLaptopOutOfCharacterViolation(hotelFallbackEs), null);
    for (const directional of ['pasillo', 'alrededor', 'cerca de ti', 'revisa']) {
      assert.equal(doorFallbackEs.toLowerCase().includes(directional), false);
      assert.equal(hotelFallbackEs.toLowerCase().includes(directional), false);
    }
  });

  it('07.42F: CAMILA_DEVELOPER_PROMPT enforces source attribution and rumor uncertainty', () => {
    assert.equal(
      CAMILA_DEVELOPER_PROMPT.includes('attribute it to that source'),
      true
    );
    assert.equal(
      CAMILA_DEVELOPER_PROMPT.includes('rather than endorsing it as an independently established fact'),
      true
    );
    assert.equal(
      CAMILA_DEVELOPER_PROMPT.includes('preserve uncertainty without claiming or denying any connection'),
      true
    );
  });

  it('07.42G: contextual reasoning, Already-Seen Test, bounded 24-entry history, physical-absence OOC, and aligned fallbacks', () => {
    // 1. Contextual reasoning & collaborative problem-solving present
    assert.equal(CAMILA_DEVELOPER_PROMPT.includes('actively reason about the information they have already shared'), true);
    assert.equal(CAMILA_DEVELOPER_PROMPT.includes('COLLABORATIVE PROBLEM-SOLVING'), true);

    // 2. Old overbroad blanket rules replaced rather than kept alongside contradictory rules
    for (const removedBlanket of [
      'Let the person determine the subject and direction of the conversation.',
      'Do not initiate investigations',
      'Never label, classify, interpret, or explain the kind of situation',
      'You may ask about a publication date, a name, a place mentioned',
    ]) {
      assert.equal(
        CAMILA_DEVELOPER_PROMPT.includes(removedBlanket),
        false,
        `Removed blanket rule should not remain: "${removedBlanket}"`
      );
    }

    // 3. Already-Seen Test, source attribution, uncertainty, and hidden-info isolation
    assert.equal(CAMILA_DEVELOPER_PROMPT.includes('ALREADY-SEEN TEST'), true);
    assert.equal(
      CAMILA_DEVELOPER_PROMPT.includes('without physically inspecting something new or going somewhere else?'),
      true
    );
    assert.equal(CAMILA_DEVELOPER_PROMPT.includes('attribute it to that source'), true);
    assert.equal(CAMILA_DEVELOPER_PROMPT.includes('preserve uncertainty without claiming or denying any connection'), true);

    // 4. Developer / history / user message separation preserved
    const promptMsgs = buildRemanenciaLaptopPromptMessages({
      language: 'es',
      message: 'Quiero salir de aquí.',
      verificationState: 'information_insufficient',
      history: [
        { speaker: 'player', text: 'La entrada está sellada.' },
        { speaker: 'assistant', text: '¿Qué más has visto ahí?' },
      ],
    });
    assert.equal(promptMsgs.length, 4);
    assert.equal(promptMsgs[0]?.role, 'developer');
    assert.equal(promptMsgs[1]?.role, 'user');
    assert.equal(promptMsgs[2]?.role, 'assistant');
    assert.equal(promptMsgs[3]?.role, 'user');
    assert.equal(promptMsgs[3]?.content, 'Quiero salir de aquí.');

    // 5. Default history limit is 24 individual message entries (12 complete exchanges)
    assert.equal(REMANENCIA_LAPTOP_LIMITS.maxHistoryTurns, 24);

    // 6. Spanish & English physical-absence disclaimers caught
    for (const sample of [
      'No puedo ver el lugar.',
      'No conozco cómo es por dentro.',
      'No te puedo guiar porque no estoy ahí.',
      "I can't see the place.",
      "I'm not physically there.",
      'I cannot see your surroundings.',
    ]) {
      assert.equal(
        detectRemanenciaLaptopOutOfCharacterViolation(sample, 'Ayúdame a salir.'),
        'physical_absence_disclaimer',
        `Expected physical_absence_disclaimer for: "${sample}"`
      );
    }

    // 7. Ordinary uncertainty statements must NOT trigger false positives
    for (const validUncertainty of [
      "I can't tell what happened.",
      'No sé qué pasó ahí.',
      'No puedo confirmar si es cierto.',
      "I don't know if those details are connected.",
    ]) {
      assert.equal(
        detectRemanenciaLaptopOutOfCharacterViolation(validUncertainty, '¿Qué opinas?'),
        null,
        `Must not falsely flag ordinary uncertainty: "${validUncertainty}"`
      );
    }

    // 8. Corrective reminder explicitly addresses physical absence / inability to see environment
    assert.match(CAMILA_CORRECTIVE_REGENERATION_REMINDER, /physical absence/i);
    assert.match(CAMILA_CORRECTIVE_REGENERATION_REMINDER, /inability to see their environment/i);

    // 9. Problem-oriented fallbacks do not default to emotional redirection or physical inability
    const doorFallback = generateDeterministicLaptopFallbackReply({
      language: 'es',
      message: 'La puerta está sellada.',
      verificationState: 'information_insufficient',
    });
    const hotelFallbackEs = generateDeterministicLaptopFallbackReply({
      language: 'es',
      message: 'Estoy en el hotel y quiero salir de aquí.',
      verificationState: 'information_insufficient',
    });
    const hotelFallbackEn = generateDeterministicLaptopFallbackReply({
      language: 'en',
      message: 'I want to leave this place.',
      verificationState: 'information_insufficient',
    });
    for (const reply of [doorFallback, hotelFallbackEs, hotelFallbackEn]) {
      assert.equal(detectRemanenciaLaptopOutOfCharacterViolation(reply), null);
      for (const banned of ['preocupa', 'desconcertante', 'how are you feeling', 'cómo te sientes', 'no puedo ver']) {
        assert.equal(reply.toLowerCase().includes(banned), false);
      }
    }
    assert.match(hotelFallbackEs.toLowerCase(), /ordenar la informaci[oó]n/);
    assert.match(hotelFallbackEn.toLowerCase(), /organize the information/);
  });

  it('includes private anti-loop context note when verificationState is information_sufficient without leaking internal ids', () => {
    const sufficientPrompt = buildRemanenciaLaptopPromptMessages({
      language: 'es',
      message: '¿Qué me recomiendas hacer ahora?',
      verificationState: 'information_sufficient',
    });
    const sufficientDev = sufficientPrompt[0]?.content ?? '';
    assert.equal(sufficientDev.includes('CONTEXT NOTE (PRIVATE):'), true);
    assert.equal(sufficientDev.includes('Do NOT keep asking follow-up questions about the newspaper article'), true);
    assert.equal(sufficientDev.toLowerCase().includes('information_sufficient'), false);
    assert.equal(sufficientDev.toLowerCase().includes('clue:remanencia'), false);

    const insufficientPrompt = buildRemanenciaLaptopPromptMessages({
      language: 'es',
      message: '¿Qué me recomiendas hacer ahora?',
      verificationState: 'information_insufficient',
    });
    const insufficientDev = insufficientPrompt[0]?.content ?? '';
    assert.equal(insufficientDev.includes('CONTEXT NOTE (PRIVATE):'), false);
  });
});
