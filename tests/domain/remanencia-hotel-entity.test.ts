import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import {
  InvalidRemanenciaHotelModelOutputError,
  InvalidRemanenciaHotelRequestError,
  REMANENCIA_HOTEL_ALLOWED_ENTRY_ROUTES,
  REMANENCIA_HOTEL_ALLOWED_EVIDENCE_IDS,
  REMANENCIA_HOTEL_ALLOWED_NARRATIVE_FLAGS,
  REMANENCIA_HOTEL_CONTRACT_VERSION,
  REMANENCIA_HOTEL_DECISION_PROPOSALS,
  REMANENCIA_HOTEL_LIMITS,
  buildRemanenciaHotelPromptMessages,
  containsMarkupLikeContent,
  parseRemanenciaHotelModelOutput,
  validateRemanenciaHotelRequest,
} from '../../src/domain/remanencia-hotel-entity.js';

describe('Remanencia Hotel Entity Domain Validation & Parsing', () => {
  const validPayload = {
    contractVersion: REMANENCIA_HOTEL_CONTRACT_VERSION,
    conversationId: 'conv-hotel-001',
    turnId: 'turn-0001',
    language: 'es',
    message: 'Entré sin permiso por la puerta de servicio. Solicito autorización para salir.',
    observedContext: {
      entryRoute: 'milestone:backrooms-entered-via-veil',
      inspectedEvidenceIds: ['clue:remanencia-hotel-plan-01'],
      narrativeFlags: [],
    },
  };

  it('validates valid Spanish and English requests using canonical allowlisted identifiers', () => {
    for (const route of REMANENCIA_HOTEL_ALLOWED_ENTRY_ROUTES) {
      const req = validateRemanenciaHotelRequest({
        ...validPayload,
        observedContext: {
          entryRoute: route,
          inspectedEvidenceIds: [
            ...REMANENCIA_HOTEL_ALLOWED_EVIDENCE_IDS,
            'clue:remanencia-hotel-plan-01', // duplicate normalized cleanly
          ],
          narrativeFlags: [],
        },
      });
      assert.equal(req.observedContext.entryRoute, route);
      assert.deepEqual(
        req.observedContext.inspectedEvidenceIds,
        [...REMANENCIA_HOTEL_ALLOWED_EVIDENCE_IDS]
      );
      assert.deepEqual(req.observedContext.narrativeFlags, []);
    }

    const enReq = validateRemanenciaHotelRequest({
      ...validPayload,
      language: 'en',
      message: '  I entered by mistake. May I leave?  ',
      observedContext: {},
    });
    assert.equal(enReq.language, 'en');
    assert.equal(enReq.message, 'I entered by mistake. May I leave?');
    assert.equal(enReq.observedContext.entryRoute, undefined);
    assert.deepEqual(enReq.observedContext.inspectedEvidenceIds, []);
    assert.deepEqual(enReq.observedContext.narrativeFlags, []);
    assert.equal(REMANENCIA_HOTEL_ALLOWED_NARRATIVE_FLAGS.length, 0);
  });

  it('rejects unknown, invented, or wrongly cased observedContext identifiers even when syntactically slug-like', () => {
    assert.throws(
      () =>
        validateRemanenciaHotelRequest({
          ...validPayload,
          observedContext: { entryRoute: 'building-a-south-keypad' },
        }),
      InvalidRemanenciaHotelRequestError
    );

    assert.throws(
      () =>
        validateRemanenciaHotelRequest({
          ...validPayload,
          observedContext: { entryRoute: 'Milestone:backrooms-entered-via-veil' },
        }),
      InvalidRemanenciaHotelRequestError
    );

    assert.throws(
      () =>
        validateRemanenciaHotelRequest({
          ...validPayload,
          observedContext: { inspectedEvidenceIds: ['clue:invented-hotel-clue'] },
        }),
      InvalidRemanenciaHotelRequestError
    );

    assert.throws(
      () =>
        validateRemanenciaHotelRequest({
          ...validPayload,
          observedContext: { inspectedEvidenceIds: ['artifact:ojo-del-umbral'] },
        }),
      InvalidRemanenciaHotelRequestError
    );

    assert.throws(
      () =>
        validateRemanenciaHotelRequest({
          ...validPayload,
          observedContext: { inspectedEvidenceIds: ['CLUE:remanencia-hotel-plan-01'] },
        }),
      InvalidRemanenciaHotelRequestError
    );

    assert.throws(
      () =>
        validateRemanenciaHotelRequest({
          ...validPayload,
          observedContext: { narrativeFlags: ['visited-room-111b'] },
        }),
      InvalidRemanenciaHotelRequestError
    );
  });

  it('rejects unsupported contractVersion, missing/oversized identifiers, bad language, empty/oversized message', () => {
    assert.throws(
      () => validateRemanenciaHotelRequest({ ...validPayload, contractVersion: '2.0' }),
      InvalidRemanenciaHotelRequestError
    );
    assert.throws(
      () => validateRemanenciaHotelRequest({ ...validPayload, conversationId: '   ' }),
      InvalidRemanenciaHotelRequestError
    );
    assert.throws(
      () =>
        validateRemanenciaHotelRequest({
          ...validPayload,
          turnId: 't'.repeat(REMANENCIA_HOTEL_LIMITS.maxIdLength + 1),
        }),
      InvalidRemanenciaHotelRequestError
    );
    assert.throws(
      () => validateRemanenciaHotelRequest({ ...validPayload, language: 'fr' }),
      InvalidRemanenciaHotelRequestError
    );
    assert.throws(
      () => validateRemanenciaHotelRequest({ ...validPayload, message: '   \t  ' }),
      InvalidRemanenciaHotelRequestError
    );
    assert.throws(
      () =>
        validateRemanenciaHotelRequest({
          ...validPayload,
          message: 'a'.repeat(REMANENCIA_HOTEL_LIMITS.maxMessageLength + 1),
        }),
      InvalidRemanenciaHotelRequestError
    );
  });

  it('rejects unexpected root/context properties and oversized observedContext lists', () => {
    assert.throws(
      () => validateRemanenciaHotelRequest({ ...validPayload, playerId: 'secret-player' }),
      InvalidRemanenciaHotelRequestError
    );
    assert.throws(
      () =>
        validateRemanenciaHotelRequest({
          ...validPayload,
          observedContext: { coordinates: [1, 2, 3] },
        }),
      InvalidRemanenciaHotelRequestError
    );
    assert.throws(
      () => validateRemanenciaHotelRequest({ ...validPayload, observedContext: null }),
      InvalidRemanenciaHotelRequestError
    );
    const tooManyEvidence = Array.from(
      { length: REMANENCIA_HOTEL_LIMITS.maxEvidenceIds + 1 },
      () => 'clue:remanencia-hotel-plan-01'
    );
    assert.throws(
      () =>
        validateRemanenciaHotelRequest({
          ...validPayload,
          observedContext: { inspectedEvidenceIds: tooManyEvidence },
        }),
      InvalidRemanenciaHotelRequestError
    );
  });

  it('parses all four permitted decisionProposal values, SPEAK/SILENCE, and normal natural-language punctuation/math symbols', () => {
    for (const proposal of REMANENCIA_HOTEL_DECISION_PROPOSALS) {
      const speakOut = parseRemanenciaHotelModelOutput(
        JSON.stringify({
          reply: {
            mode: 'SPEAK',
            text: 'Su petición quedó registrada ("acceso 3 < 5"; «Habitación 111-B» — sin confirmación).',
          },
          decisionProposal: proposal,
        }),
        { conversationId: 'conv-1', turnId: 'turn-1' }
      );
      assert.equal(speakOut.reply.mode, 'SPEAK');
      assert.equal(
        speakOut.reply.text,
        'Su petición quedó registrada ("acceso 3 < 5"; «Habitación 111-B» — sin confirmación).'
      );
      assert.equal(speakOut.decisionProposal, proposal);
    }

    const silenceOut = parseRemanenciaHotelModelOutput(
      JSON.stringify({
        reply: { mode: 'SILENCE' },
        decisionProposal: 'UNDECIDED',
      })
    );
    assert.deepEqual(silenceOut.reply, { mode: 'SILENCE' });
    assert.equal(silenceOut.decisionProposal, 'UNDECIDED');
  });

  it('rejects HTML, XML-like, and TextMeshPro rich-text markup in reply text as InvalidRemanenciaHotelModelOutputError', () => {
    const markupPayloads = [
      '<color=red>Su solicitud fue rechazada.</color>',
      '<sprite index=0> Permanezca aquí.',
      '<link="exit">Continuar</link>',
      '<#FF0000>Advertencia</color>',
      '<b>Importante:</b> espere en recepción.',
      'Solo texto </color>',
    ];

    for (const markup of markupPayloads) {
      assert.equal(containsMarkupLikeContent(markup), true);
      assert.throws(
        () =>
          parseRemanenciaHotelModelOutput(
            JSON.stringify({
              reply: { mode: 'SPEAK', text: markup },
              decisionProposal: 'UNDECIDED',
            })
          ),
        InvalidRemanenciaHotelModelOutputError
      );
    }
  });

  it('rejects malformed JSON, extra prose, unknown decision enums, unexpected fields, oversized text, and forbidden technical leakage', () => {
    assert.throws(
      () =>
        parseRemanenciaHotelModelOutput(
          'Here is your JSON: {"reply":{"mode":"SILENCE"},"decisionProposal":"UNDECIDED"}'
        ),
      InvalidRemanenciaHotelModelOutputError
    );
    assert.throws(
      () => parseRemanenciaHotelModelOutput('{not-valid-json}'),
      InvalidRemanenciaHotelModelOutputError
    );
    assert.throws(
      () =>
        parseRemanenciaHotelModelOutput(
          JSON.stringify({
            reply: { mode: 'SPEAK', text: 'Adelante.' },
            decisionProposal: 'ALLOW_FREE_EXIT',
          })
        ),
      InvalidRemanenciaHotelModelOutputError
    );
    assert.throws(
      () =>
        parseRemanenciaHotelModelOutput(
          JSON.stringify({
            reply: { mode: 'SPEAK', text: 'Recibido.' },
            decisionProposal: 'UNDECIDED',
            authorizationToken: 'bypass-permit',
          })
        ),
      InvalidRemanenciaHotelModelOutputError
    );
    assert.throws(
      () =>
        parseRemanenciaHotelModelOutput(
          JSON.stringify({
            reply: {
              mode: 'SPEAK',
              text: 'x'.repeat(REMANENCIA_HOTEL_LIMITS.maxReplyTextLength + 1),
            },
            decisionProposal: 'RETAIN',
          })
        ),
      InvalidRemanenciaHotelModelOutputError
    );
    assert.throws(
      () =>
        parseRemanenciaHotelModelOutput(
          JSON.stringify({
            reply: { mode: 'SPEAK', text: 'Loading BackroomsLevel1Scene right now.' },
            decisionProposal: 'GRANT_ORIGIN',
          })
        ),
      InvalidRemanenciaHotelModelOutputError
    );
  });

  it('constructs isolated hotel prompt with requested language and allowlisted context', () => {
    const messages = buildRemanenciaHotelPromptMessages({
      language: 'en',
      message: 'Please let me out.',
      observedContext: {
        entryRoute: 'milestone:backrooms-entered-via-azucenas-manhole',
        inspectedEvidenceIds: ['clue:remanencia-hotel-register-02'],
        narrativeFlags: [],
      },
      history: [{ speaker: 'player', mode: 'SPEAK', text: 'Hello?' }],
    });
    assert.equal(messages[0]?.role, 'system');
    assert.match(messages[0]?.content ?? '', /Hotel de las Palomas/);
    assert.match(messages[0]?.content ?? '', /plain text only/i);
    assert.match(messages[0]?.content ?? '', /English \(en\)/);
    assert.match(messages[0]?.content ?? '', /MILESTONE 07\.54 POLICY \(INITIAL_CALL\)/);
    assert.match(messages[0]?.content ?? '', /"decisionProposal":"UNDECIDED"\|"RETAIN"/);
    assert.equal(messages[1]?.role, 'user');
    assert.equal(messages[1]?.content, 'Hello?');
    assert.match(messages[2]?.content ?? '', /milestone:backrooms-entered-via-azucenas-manhole/);
    assert.match(messages[2]?.content ?? '', /clue:remanencia-hotel-register-02/);
  });

  it('validates interactionPhase strictly and builds POST_RETENTION_DEPARTURE_REQUEST prompt allowing GRANT_ORIGIN only', () => {
    const depReq = validateRemanenciaHotelRequest({
      ...validPayload,
      interactionPhase: 'POST_RETENTION_DEPARTURE_REQUEST',
    });
    assert.equal(depReq.interactionPhase, 'POST_RETENTION_DEPARTURE_REQUEST');

    const defaultReq = validateRemanenciaHotelRequest(validPayload);
    assert.equal(defaultReq.interactionPhase, 'INITIAL_CALL');

    assert.throws(
      () =>
        validateRemanenciaHotelRequest({
          ...validPayload,
          interactionPhase: 'GRANT_NOW',
        }),
      InvalidRemanenciaHotelRequestError
    );

    const depMessages = buildRemanenciaHotelPromptMessages({
      language: 'es',
      message: 'Solicito regresar.',
      interactionPhase: 'POST_RETENTION_DEPARTURE_REQUEST',
      observedContext: {
        inspectedEvidenceIds: [
          'clue:remanencia-hotel-newspaper-qr-05',
          'clue:remanencia-hotel-riemann-remains-06',
          'clue:remanencia-hotel-riemann-badge-07',
        ],
        narrativeFlags: [],
      },
    });
    assert.match(depMessages[0]?.content ?? '', /MILESTONE 07\.55 POLICY \(POST_RETENTION_DEPARTURE_REQUEST\)/);
    assert.match(depMessages[0]?.content ?? '', /"decisionProposal":"UNDECIDED"\|"RETAIN"\|"GRANT_ORIGIN"/);
    assert.match(depMessages[0]?.content ?? '', /NEVER propose "GRANT_OTHER_REMANENCIA"/);
  });

  it('accepts all three 07.54 canonical primary evidence IDs and rejects wrong-case variants', () => {
    const primaryThree = [
      'clue:remanencia-hotel-newspaper-qr-05',
      'clue:remanencia-hotel-riemann-remains-06',
      'clue:remanencia-hotel-riemann-badge-07',
    ];
    const req = validateRemanenciaHotelRequest({
      ...validPayload,
      observedContext: {
        inspectedEvidenceIds: primaryThree,
        narrativeFlags: [],
      },
    });
    assert.deepEqual(req.observedContext.inspectedEvidenceIds, primaryThree);

    for (const bad of [
      'clue:remanencia-hotel-riemann-badge-07'.toUpperCase(),
      'clue:Remanencia-hotel-newspaper-qr-05',
      'clue:remanencia-hotel-riemann-remains-06-extra',
    ]) {
      assert.throws(
        () =>
          validateRemanenciaHotelRequest({
            ...validPayload,
            observedContext: {
              inspectedEvidenceIds: [bad],
              narrativeFlags: [],
            },
          }),
        InvalidRemanenciaHotelRequestError
      );
    }
  });
});
