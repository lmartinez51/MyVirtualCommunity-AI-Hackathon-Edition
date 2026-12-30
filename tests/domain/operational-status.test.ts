import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import { validateBusinessSchedule } from '../../src/domain/business-schedule.js';
import { evaluateBusinessOperationalStatus } from '../../src/domain/operational-status.js';

describe('Deterministic Operational Status Evaluation', () => {
  // Wing Spot: 09:00 - 18:00, Mon-Sat (1-6), Cutoff 15 mins (17:45), Closed Sun (0)
  // Timezone: America/Ciudad_Juarez (UTC-06:00 MDT in Oct 2026)
  const wingSpotSchedule = validateBusinessSchedule({
    businessId: 'restaurant:wing-spot',
    name: 'Wing Spot Gómez Morín',
    timeZone: 'America/Ciudad_Juarez',
    operatingDays: [1, 2, 3, 4, 5, 6],
    hours: {
      openHour: 9,
      openMinute: 0,
      closeHour: 18,
      closeMinute: 0,
    },
    lastEntryCutoffMinutes: 15,
    closureOverrides: ['2026-12-25'],
  });

  it('evaluates status as OPEN during normal operating hours (e.g. 14:30)', () => {
    // 2026-10-26 is Monday.
    // 14:30 local Ciudad Juárez = 20:30 UTC
    const evalInstant = '2026-10-26T20:30:00.000Z';
    const status = evaluateBusinessOperationalStatus(wingSpotSchedule, evalInstant);

    assert.equal(status.status, 'OPEN');
    assert.equal(status.isOpen, true);
    assert.equal(status.admissionPermitted, true);
    assert.equal(status.openTimeCivil, '09:00');
    assert.equal(status.closeTimeCivil, '18:00');
    assert.equal(status.cutoffTimeCivil, '17:45');
    assert.match(status.summaryMessage, /is open until 18:00/);
  });

  it('evaluates status at exact boundary: 09:00 local is OPEN', () => {
    // 09:00 local = 15:00 UTC
    const status = evaluateBusinessOperationalStatus(wingSpotSchedule, '2026-10-26T15:00:00.000Z');
    assert.equal(status.status, 'OPEN');
    assert.equal(status.isOpen, true);
    assert.equal(status.admissionPermitted, true);
  });

  it('evaluates status 1 minute before opening: 08:59 local is CLOSED', () => {
    // 08:59 local = 14:59 UTC
    const status = evaluateBusinessOperationalStatus(wingSpotSchedule, '2026-10-26T14:59:00.000Z');
    assert.equal(status.status, 'CLOSED');
    assert.equal(status.isOpen, false);
    assert.equal(status.admissionPermitted, false);
    assert.match(status.summaryMessage, /Opens today at 09:00/);
  });

  it('evaluates status at exact cutoff: 17:45 local is CLOSING_SOON (no new admissions)', () => {
    // 17:45 local = 23:45 UTC
    const status = evaluateBusinessOperationalStatus(wingSpotSchedule, '2026-10-26T23:45:00.000Z');
    assert.equal(status.status, 'CLOSING_SOON');
    assert.equal(status.isOpen, true);
    assert.equal(status.admissionPermitted, false);
    assert.match(status.summaryMessage, /closing soon at 18:00/);
    assert.match(status.summaryMessage, /no new customer admissions are permitted/);
  });

  it('evaluates status 1 minute before cutoff: 17:44 local is still OPEN', () => {
    // 17:44 local = 23:44 UTC
    const status = evaluateBusinessOperationalStatus(wingSpotSchedule, '2026-10-26T23:44:00.000Z');
    assert.equal(status.status, 'OPEN');
    assert.equal(status.isOpen, true);
    assert.equal(status.admissionPermitted, true);
  });

  it('evaluates status 1 minute before close: 17:59 local is CLOSING_SOON', () => {
    // 17:59 local = 23:59 UTC
    const status = evaluateBusinessOperationalStatus(wingSpotSchedule, '2026-10-26T23:59:00.000Z');
    assert.equal(status.status, 'CLOSING_SOON');
    assert.equal(status.isOpen, true);
    assert.equal(status.admissionPermitted, false);
  });

  it('evaluates status at exact close: 18:00 local is CLOSED', () => {
    // 18:00 local = 2026-10-27T00:00:00.000Z
    const status = evaluateBusinessOperationalStatus(wingSpotSchedule, '2026-10-27T00:00:00.000Z');
    assert.equal(status.status, 'CLOSED');
    assert.equal(status.isOpen, false);
    assert.equal(status.admissionPermitted, false);
    assert.match(status.summaryMessage, /closed for the day/);
  });

  it('evaluates status on closed operating day (Sunday 2026-10-25)', () => {
    // 2026-10-25 is Sunday.
    // 14:00 local = 20:00 UTC
    const status = evaluateBusinessOperationalStatus(wingSpotSchedule, '2026-10-25T20:00:00.000Z');
    assert.equal(status.status, 'CLOSED');
    assert.equal(status.availabilityState, 'CLOSED_TODAY');
    assert.equal(status.isOpen, false);
    assert.equal(status.admissionPermitted, false);
    assert.match(status.summaryMessage, /closed on Sundays/);
    assert.match(status.localizedSummary?.es ?? '', /permanece cerrado los domingos/);
    assert.match(status.localizedSummary?.en ?? '', /closed on Sundays/);
  });

  it('evaluates status outside business hours as OUTSIDE_BUSINESS_HOURS', () => {
    // Monday at 08:00 (before 09:00 opening)
    const statusBefore = evaluateBusinessOperationalStatus(wingSpotSchedule, '2026-10-26T14:00:00.000Z');
    assert.equal(statusBefore.status, 'CLOSED');
    assert.equal(statusBefore.availabilityState, 'OUTSIDE_BUSINESS_HOURS');
    assert.match(statusBefore.localizedSummary?.es ?? '', /fuera de su horario/);

    // Monday at 21:00 (after 18:00 close)
    const statusAfter = evaluateBusinessOperationalStatus(wingSpotSchedule, '2026-10-27T03:00:00.000Z');
    assert.equal(statusAfter.status, 'CLOSED');
    assert.equal(statusAfter.availabilityState, 'OUTSIDE_BUSINESS_HOURS');
  });

  it('evaluates status on scheduled holiday / closure override', () => {
    // 2026-12-25 is in closureOverrides
    // 11:00 local Ciudad Juárez (in Dec: UTC-07:00 MST = 18:00 UTC)
    const status = evaluateBusinessOperationalStatus(wingSpotSchedule, '2026-12-25T18:00:00.000Z');
    assert.equal(status.status, 'SPECIAL_CLOSURE');
    assert.equal(status.availabilityState, 'SPECIAL_CLOSURE');
    assert.equal(status.isOpen, false);
    assert.equal(status.admissionPermitted, false);
    assert.match(status.summaryMessage, /scheduled closure\/holiday/);
  });

  describe('Overnight Schedule (La Esquina de Chihuas 13:00-02:00)', () => {
    const chihuasSchedule = validateBusinessSchedule({
      businessId: 'restaurant:la-esquina-de-chihuas',
      name: 'La Esquina de Chihuas',
      timeZone: 'America/Ciudad_Juarez',
      operatingDays: [0, 1, 2, 3, 4, 5, 6],
      hours: { openHour: 13, openMinute: 0, closeHour: 2, closeMinute: 0 },
      crossesMidnight: true,
      lastEntryCutoffMinutes: 0,
    });

    // 2026-10-26 is Monday, Ciudad Juárez is UTC-06:00 MDT
    it('evaluates 12:59 local as CLOSED', () => {
      const s = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-26T18:59:00.000Z');
      assert.equal(s.isOpen, false);
      assert.equal(s.availabilityState, 'OUTSIDE_BUSINESS_HOURS');
    });

    it('evaluates 13:00 local as OPEN', () => {
      const s = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-26T19:00:00.000Z');
      assert.equal(s.isOpen, true);
      assert.equal(s.status, 'OPEN');
      assert.equal(s.admissionPermitted, true);
    });

    it('evaluates 23:30 local as OPEN', () => {
      const s = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-27T05:30:00.000Z');
      assert.equal(s.isOpen, true);
      assert.equal(s.status, 'OPEN');
    });

    it('evaluates 00:30 local next day as OPEN', () => {
      const s = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-27T06:30:00.000Z');
      assert.equal(s.isOpen, true);
      assert.equal(s.status, 'OPEN');
    });

    it('evaluates 01:59 local next day as OPEN', () => {
      const s = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-27T07:59:00.000Z');
      assert.equal(s.isOpen, true);
      assert.equal(s.status, 'OPEN');
    });

    it('evaluates 02:00 local next day as CLOSED', () => {
      const s = evaluateBusinessOperationalStatus(chihuasSchedule, '2026-10-27T08:00:00.000Z');
      assert.equal(s.isOpen, false);
      assert.equal(s.availabilityState, 'OUTSIDE_BUSINESS_HOURS');
    });

    it('handles overnight shift when previous day is closed or special closure', () => {
      const weekendOff = validateBusinessSchedule({
        businessId: 'restaurant:test-bar',
        name: 'Test Bar',
        timeZone: 'America/Ciudad_Juarez',
        operatingDays: [5, 6], // Fri-Sat only
        hours: { openHour: 13, openMinute: 0, closeHour: 2, closeMinute: 0 },
        crossesMidnight: true,
        lastEntryCutoffMinutes: 15,
      });
      // Sunday 01:30 local (Saturday shift still OPEN!) = 2026-10-25T07:30:00Z
      const sunEarly = evaluateBusinessOperationalStatus(weekendOff, '2026-10-25T07:30:00.000Z');
      assert.equal(sunEarly.isOpen, true);
      assert.equal(sunEarly.status, 'OPEN');

      // Sunday 01:50 local (Saturday shift CLOSING_SOON, cutoff 01:45)
      const sunClosing = evaluateBusinessOperationalStatus(weekendOff, '2026-10-25T07:50:00.000Z');
      assert.equal(sunClosing.isOpen, true);
      assert.equal(sunClosing.status, 'CLOSING_SOON');
      assert.equal(sunClosing.admissionPermitted, false);

      // Sunday 02:00 local (CLOSED_TODAY)
      const sunClosed = evaluateBusinessOperationalStatus(weekendOff, '2026-10-25T08:00:00.000Z');
      assert.equal(sunClosed.isOpen, false);
      assert.equal(sunClosed.availabilityState, 'CLOSED_TODAY');
    });
  });
});
