import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import {
  InvalidRemanenciaHotelModelOutputError,
  InvalidRemanenciaHotelRequestError,
  REMANENCIA_HOTEL_CONTRACT_VERSION,
  REMANENCIA_HOTEL_DECISION_PROPOSALS,
  REMANENCIA_HOTEL_LIMITS,
  buildRemanenciaHotelPromptMessages,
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
      entryRoute: 'building-a-south-keypad',
      inspectedEvidenceIds: ['clue:remanencia-hotel-plan-01'],
      narrativeFlags: ['visited-room-111b'],
    },
  };

  it('validates valid Spanish and English requests cleanly', () => {
    const esReq = validateRemanenciaHotelRequest(validPayload);
    assert.equal(esReq.contractVersion, '1.0');
    assert.equal(esReq.conversationId, 'conv-hotel-001');
    assert.equal(esReq.turnId, 'turn-0001');
    assert.equal(esReq.language, 'es');
    assert.deepEqual(esReq.observedContext.inspectedEvidenceIds, [
      'clue:remanencia-hotel-plan-01',
    ]);

    const enReq = validateRemanenciaHotelRequest({
      ...validPayload,
      language: 'en',
      message: '  I entered by mistake. May I leave?  ',
      observedContext: {},
    });
    assert.equal(enReq.language, 'en');
    assert.equal(enReq.message, 'I entered by mistake. May I leave?');
    assert.deepEqual(enReq.observedContext.inspectedEvidenceIds, []);
    assert.deepEqual(enReq.observedContext.narrativeFlags, []);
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
      (_, i) => `clue:item-${i}`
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

  it('parses all four permitted decisionProposal values and both SPEAK and SILENCE modes', () => {
    for (const proposal of REMANENCIA_HOTEL_DECISION_PROPOSALS) {
      const speakOut = parseRemanenciaHotelModelOutput(
        JSON.stringify({
          reply: { mode: 'SPEAK', text: 'Su petición quedó registrada.' },
          decisionProposal: proposal,
        }),
        { conversationId: 'conv-1', turnId: 'turn-1' }
      );
      assert.equal(speakOut.reply.mode, 'SPEAK');
      assert.equal(speakOut.reply.text, 'Su petición quedó registrada.');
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

  it('rejects malformed JSON, extra prose, unknown decision enums, unexpected fields, oversized text, and forbidden technical leakage', () => {
    assert.throws(
      () => parseRemanenciaHotelModelOutput('Here is your JSON: {"reply":{"mode":"SILENCE"},"decisionProposal":"UNDECIDED"}'),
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
            reply: { mode: 'SPEAK', text: 'x'.repeat(REMANENCIA_HOTEL_LIMITS.maxReplyTextLength + 1) },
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
        entryRoute: 'azucenas-manhole',
        inspectedEvidenceIds: ['clue:remanencia-hotel-register-02'],
        narrativeFlags: [],
      },
      history: [{ speaker: 'player', mode: 'SPEAK', text: 'Hello?' }],
    });
    assert.equal(messages[0]?.role, 'system');
    assert.match(messages[0]?.content ?? '', /Hotel de las Palomas/);
    assert.match(messages[0]?.content ?? '', /English \(en\)/);
    assert.equal(messages[1]?.role, 'user');
    assert.equal(messages[1]?.content, 'Hello?');
    assert.match(messages[2]?.content ?? '', /azucenas-manhole/);
    assert.match(messages[2]?.content ?? '', /clue:remanencia-hotel-register-02/);
  });
});
