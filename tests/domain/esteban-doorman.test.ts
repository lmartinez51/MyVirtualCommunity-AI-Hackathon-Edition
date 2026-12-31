import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import {
  BUSINESS_ATTENDANT_ROSTER,
  ESTEBAN_NPC_ID,
  ESTEBAN_PLACE_ID,
  buildEstebanActivitySnapshot,
  buildEstebanInteractionContext,
  buildEstebanMovementSnapshot,
  classifyEstebanInquiry,
  getDeterministicAttendantResponse,
  isEstebanOnDuty,
} from '../../src/domain/business-attendant.js';
import { validateBusinessSchedule } from '../../src/domain/business-schedule.js';
import { evaluateBusinessOperationalStatus } from '../../src/domain/operational-status.js';

describe('Esteban Hernández (La Esquina de Chihuas Doorman)', () => {
  const chihuasSchedule = validateBusinessSchedule({
    businessId: ESTEBAN_PLACE_ID,
    name: 'La Esquina de Chihuas',
    timeZone: 'America/Ciudad_Juarez',
    operatingDays: [0, 1, 2, 3, 4, 5, 6],
    hours: { openHour: 13, openMinute: 0, closeHour: 2, closeMinute: 0 },
    crossesMidnight: true,
    lastEntryCutoffMinutes: 0,
  });

  const esteban = BUSINESS_ATTENDANT_ROSTER[ESTEBAN_NPC_ID];

  it('is registered in BUSINESS_ATTENDANT_ROSTER bound to La Esquina de Chihuas', () => {
    assert.ok(esteban);
    assert.equal(esteban.name, 'Esteban Hernández');
    assert.equal(esteban.businessId, 'restaurant:la-esquina-de-chihuas');
    assert.equal(esteban.businessCanonicalName, 'La Esquina de Chihuas');
  });

  it('is ON DUTY during 13:00-01:54 and transitions OFF DUTY at 01:55 (5 min before 02:00 close)', () => {
    // 2026-10-26 is Monday, Ciudad Juárez = UTC-06:00 MDT
    // 13:00 local = 19:00 UTC -> ON DUTY
    const sOpen = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-26T19:00:00.000Z');
    assert.equal(isEstebanOnDuty(sOpen), true);
    assert.equal(buildEstebanActivitySnapshot(sOpen).canInteract, true);
    assert.equal(buildEstebanMovementSnapshot(sOpen).currentWaypointId, 'chihuas-entrance-stool');

    // 01:54 local next day = 2026-10-27T07:54:00.000Z -> ON DUTY
    const s0154 = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-27T07:54:00.000Z');
    assert.equal(isEstebanOnDuty(s0154), true);
    assert.equal(buildEstebanInteractionContext(s0154).canInitiateConversation, true);

    // 01:55 local next day = 2026-10-27T07:55:00.000Z -> OFF DUTY (5 min pre-close!)
    const s0155 = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-27T07:55:00.000Z');
    assert.equal(isEstebanOnDuty(s0155), false);
    assert.equal(buildEstebanActivitySnapshot(s0155).canInteract, false);
    assert.equal(buildEstebanActivitySnapshot(s0155).state, 'off_duty');
    assert.equal(buildEstebanMovementSnapshot(s0155).currentWaypointId, 'chihuas-salon1-bar-offduty');
    assert.equal(buildEstebanInteractionContext(s0155).canInitiateConversation, false);

    // 12:59 local = 18:59 UTC -> CLOSED / OFF DUTY
    const sClosed = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-26T18:59:00.000Z');
    assert.equal(isEstebanOnDuty(sClosed), false);
  });

  it('politely declines unrelated/off-topic questions', () => {
    const sOpen = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-26T22:00:00.000Z');
    const queries = [
      '¿Sabes cuál es el tipo de cambio del dólar?',
      '¿Qué te parece el clima el día de hoy?',
      '¿A qué hora llega El Riman?',
    ];

    for (const q of queries) {
      const topic = classifyEstebanInquiry(q);
      assert.equal(topic, 'off_topic', `Expected off_topic for: ${q}`);
      const reply = getDeterministicAttendantResponse(esteban, sOpen, chihuasSchedule, topic, q, 'es');
      assert.match(reply, /disculp/i);
      assert.match(reply, /trabajando/i);
    }
  });

  it('answers NO politely for business-related items not sold', () => {
    const sOpen = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-26T22:00:00.000Z');
    const queries = ['¿Venden sandías?', '¿Venden cigarros aquí adentro?'];

    for (const q of queries) {
      const topic = classifyEstebanInquiry(q);
      assert.equal(topic, 'unavailable_item', `Expected unavailable_item for: ${q}`);
      const reply = getDeterministicAttendantResponse(esteban, sOpen, chihuasSchedule, topic, q, 'es');
      assert.match(reply, /^No,/);
      assert.match(reply, /La Esquina de Chihuas/);
    }
  });

  it('answers hours and services accurately', () => {
    const sOpen = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-26T22:00:00.000Z');
    assert.equal(classifyEstebanInquiry('¿Qué servicios ofrecen?'), 'services');
    assert.equal(classifyEstebanInquiry('¿Cuál es su horario?'), 'hours');
    const svcReply = getDeterministicAttendantResponse(esteban, sOpen, chihuasSchedule, 'services', '¿Qué servicios ofrecen?', 'es');
    assert.match(svcReply, /alitas/i);
    assert.match(svcReply, /13:00 a 02:00/);
  });

  it('uses resto-bar appropriate responses for inventory, pricing, and appointment (never Óptica text)', () => {
    const sOpen = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-26T22:00:00.000Z');
    const topics = ['inventory', 'pricing', 'appointment'] as const;
    for (const t of topics) {
      const reply = getDeterministicAttendantResponse(esteban, sOpen, chihuasSchedule, t, 'test', 'es');
      assert.doesNotMatch(reply, /armazones|óptica|optométricos|encargada virtual/i);
      assert.match(reply, /La Esquina de Chihuas/);
    }
  });
});
