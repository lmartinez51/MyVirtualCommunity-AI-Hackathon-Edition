import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import { InMemoryWorldCoreAdapter } from '../../src/adapters/in-memory-world-core-adapter.js';
import { createBusinessId } from '../../src/domain/business-id.js';
import { validateBusinessSchedule } from '../../src/domain/business-schedule.js';

describe('InMemoryWorldCoreAdapter Fixture', () => {
  it('initializes with canonical Ciudad Juárez business schedules', async () => {
    const adapter = new InMemoryWorldCoreAdapter();
    const ids = adapter.listBusinessIds();

    assert.ok(ids.includes(createBusinessId('restaurant:wing-spot')));
    assert.ok(ids.includes(createBusinessId('restaurant:pasteleria-tia-lupe')));

    const wingSpot = await adapter.getBusinessSchedule(createBusinessId('restaurant:wing-spot'));
    assert.ok(wingSpot);
    assert.equal(wingSpot.name, 'Wing Spot Gómez Morín');
    assert.equal(wingSpot.timeZone, 'America/Ciudad_Juarez');
    assert.equal(wingSpot.hours.openHour, 9);
    assert.equal(wingSpot.hours.closeHour, 18);
  });

  it('returns null for non-registered business ID', async () => {
    const adapter = new InMemoryWorldCoreAdapter();
    const schedule = await adapter.getBusinessSchedule(
      createBusinessId('restaurant:unknown-place')
    );
    assert.equal(schedule, null);
  });

  it('supports simulated world time override', async () => {
    const adapter = new InMemoryWorldCoreAdapter();
    const fixedTime = '2026-10-26T20:00:00.000Z';

    adapter.setSimulatedWorldTime(fixedTime);
    assert.equal(await adapter.getCurrentWorldTime(), fixedTime);

    // Operational status should use this simulated time when not explicitly passed
    const status = await adapter.getBusinessOperationalStatus(
      createBusinessId('restaurant:wing-spot')
    );
    assert.ok(status);
    assert.equal(status.status, 'OPEN');
    assert.equal(status.evaluatedAtUtc, fixedTime);

    // Resetting simulated time returns to real time
    adapter.setSimulatedWorldTime(null);
    const realTime = await adapter.getCurrentWorldTime();
    assert.notEqual(realTime, fixedTime);
  });

  it('exposes in-memory mode and fast health probe', async () => {
    const adapter = new InMemoryWorldCoreAdapter();
    assert.strictEqual(adapter.mode, 'in-memory');
    const health = await adapter.probeHealth();
    assert.strictEqual(health.connected, true);
    assert.strictEqual(health.latencyMs, 0);
  });

  it('evaluates per-day schedules for Farmacia Juárez, Dental México, and 24/7 Casa de Cambio', async () => {
    const adapter = new InMemoryWorldCoreAdapter();
    const fjId = createBusinessId('pharmacy:farmacia-juarez');
    const dmId = createBusinessId('dental:dental-mexico');
    const ccId = createBusinessId('exchange:casa-cambio-juarez-sur');

    // Note: November 2026 in America/Ciudad_Juarez is MST (UTC-7):
    // 2026-11-20 is Friday, 2026-11-21 is Saturday, 2026-11-22 is Sunday.
    // Friday 19:30 local (2026-11-21T02:30:00Z): Farmacia Juárez OPEN (until 20:00), Dental México CLOSED (closed at 17:00), Casa de Cambio OPEN
    const friEvening = '2026-11-21T02:30:00.000Z';
    assert.equal((await adapter.getBusinessOperationalStatus(fjId, friEvening))?.isOpen, true);
    assert.equal((await adapter.getBusinessOperationalStatus(dmId, friEvening))?.isOpen, false);
    assert.equal((await adapter.getBusinessOperationalStatus(ccId, friEvening))?.isOpen, true);

    // Friday 20:05 local (2026-11-21T03:05:00Z): Farmacia Juárez CLOSED, Dental México CLOSED, Casa de Cambio OPEN
    const friNight = '2026-11-21T03:05:00.000Z';
    assert.equal((await adapter.getBusinessOperationalStatus(fjId, friNight))?.isOpen, false);
    assert.equal((await adapter.getBusinessOperationalStatus(dmId, friNight))?.isOpen, false);
    assert.equal((await adapter.getBusinessOperationalStatus(ccId, friNight))?.isOpen, true);

    // Saturday 11:00 local (2026-11-21T18:00:00Z): Farmacia Juárez CLOSED all Saturday, Dental México OPEN (9-15), Casa de Cambio OPEN
    const satMorning = '2026-11-21T18:00:00.000Z';
    assert.equal((await adapter.getBusinessOperationalStatus(fjId, satMorning))?.isOpen, false);
    assert.equal((await adapter.getBusinessOperationalStatus(dmId, satMorning))?.isOpen, true);
    assert.equal((await adapter.getBusinessOperationalStatus(ccId, satMorning))?.isOpen, true);

    // Saturday 15:15 local (2026-11-21T22:15:00Z): Dental México CLOSED after 3PM Saturday
    const satAfternoon = '2026-11-21T22:15:00.000Z';
    assert.equal((await adapter.getBusinessOperationalStatus(dmId, satAfternoon))?.isOpen, false);

    // Sunday 10:00 local (2026-11-22T17:00:00Z): Farmacia Juárez OPEN (8-16), Dental México CLOSED all Sunday, Casa de Cambio OPEN
    const sunMorning = '2026-11-22T17:00:00.000Z';
    assert.equal((await adapter.getBusinessOperationalStatus(fjId, sunMorning))?.isOpen, true);
    assert.equal((await adapter.getBusinessOperationalStatus(dmId, sunMorning))?.isOpen, false);
    assert.equal((await adapter.getBusinessOperationalStatus(ccId, sunMorning))?.isOpen, true);

    // Sunday 16:05 local (2026-11-22T23:05:00Z): Farmacia Juárez CLOSED after 4PM Sunday, Casa de Cambio OPEN 24/7
    const sunLate = '2026-11-22T23:05:00.000Z';
    assert.equal((await adapter.getBusinessOperationalStatus(fjId, sunLate))?.isOpen, false);
    assert.equal((await adapter.getBusinessOperationalStatus(ccId, sunLate))?.isOpen, true);

    // Óptica Fashion (Mon-Sat 09:00-17:00, Sun CLOSED)
    const opticaId = createBusinessId('optical:optica-fashion');
    assert.equal((await adapter.getBusinessOperationalStatus(opticaId, satMorning))?.isOpen, true); // Sat 11:00
    assert.equal((await adapter.getBusinessOperationalStatus(opticaId, satAfternoon))?.isOpen, true); // Sat 15:15 (open until 17:00)
    assert.equal((await adapter.getBusinessOperationalStatus(opticaId, friEvening))?.isOpen, false); // Fri 19:30 (closed at 17:00)
    assert.equal((await adapter.getBusinessOperationalStatus(opticaId, sunMorning))?.isOpen, false); // Sun 10:00 (closed Sundays)
  });

  it('evaluates México Mágico daily hours including midnight (24:00) close on Fri/Sat', async () => {
    const adapter = new InMemoryWorldCoreAdapter();
    const mmId = createBusinessId('cafe:mexico-magico');

    // November 2026 in America/Ciudad_Juarez is MST (UTC-7):
    // 2026-11-19 Thu, 2026-11-20 Fri, 2026-11-21 Sat, 2026-11-22 Sun.
    // Sunday 07:55 local (14:55Z) -> CLOSED
    assert.equal((await adapter.getBusinessOperationalStatus(mmId, '2026-11-22T14:55:00.000Z'))?.isOpen, false);
    // Sunday 08:00 local (15:00Z) -> OPEN
    assert.equal((await adapter.getBusinessOperationalStatus(mmId, '2026-11-22T15:00:00.000Z'))?.isOpen, true);
    // Sunday 21:55 local (2026-11-23T04:55Z) -> OPEN
    assert.equal((await adapter.getBusinessOperationalStatus(mmId, '2026-11-23T04:55:00.000Z'))?.isOpen, true);
    // Sunday 22:00 local (2026-11-23T05:00Z) -> CLOSED
    assert.equal((await adapter.getBusinessOperationalStatus(mmId, '2026-11-23T05:00:00.000Z'))?.isOpen, false);
    // Thursday 22:05 local (2026-11-20T05:05Z) -> CLOSED
    assert.equal((await adapter.getBusinessOperationalStatus(mmId, '2026-11-20T05:05:00.000Z'))?.isOpen, false);
    // Friday 22:30 local (2026-11-21T05:30Z) -> OPEN (midnight close)
    assert.equal((await adapter.getBusinessOperationalStatus(mmId, '2026-11-21T05:30:00.000Z'))?.isOpen, true);
    // Friday 23:55 local (2026-11-21T06:55Z) -> OPEN, closeTimeCivil === '24:00'
    const friLate = await adapter.getBusinessOperationalStatus(mmId, '2026-11-21T06:55:00.000Z');
    assert.equal(friLate?.isOpen, true);
    assert.equal(friLate?.closeTimeCivil, '24:00');
    // Saturday 00:05 local (2026-11-21T07:05Z) -> CLOSED
    assert.equal((await adapter.getBusinessOperationalStatus(mmId, '2026-11-21T07:05:00.000Z'))?.isOpen, false);
    // Saturday 23:45 local (2026-11-22T06:45Z) -> OPEN, closeTimeCivil === '24:00'
    const satLate = await adapter.getBusinessOperationalStatus(mmId, '2026-11-22T06:45:00.000Z');
    assert.equal(satLate?.isOpen, true);
    assert.equal(satLate?.closeTimeCivil, '24:00');
    // Sunday 00:05 local (2026-11-22T07:05Z) -> CLOSED
    assert.equal((await adapter.getBusinessOperationalStatus(mmId, '2026-11-22T07:05:00.000Z'))?.isOpen, false);

    // Invalid midnight override: closeHour 24 with non-zero closeMinute must throw
    assert.throws(() =>
      validateBusinessSchedule({
        businessId: 'cafe:invalid-midnight',
        name: 'Invalid Midnight Cafe',
        timeZone: 'America/Ciudad_Juarez',
        operatingDays: [5],
        hours: { openHour: 8, openMinute: 0, closeHour: 24, closeMinute: 15 },
        lastEntryCutoffMinutes: 0,
      })
    );
  });

  it('evaluates East Bridge Offices parking weekday schedule (Mon-Fri 08:00-17:00, closed weekends)', async () => {
    const adapter = new InMemoryWorldCoreAdapter();
    const parkingId = createBusinessId('government:bridge-east-offices-parking');
    const ids = adapter.listBusinessIds();

    assert.ok(ids.includes(parkingId));

    // November 2026 in America/Ciudad_Juarez is MST (UTC-7):
    // 2026-11-20 Fri, 2026-11-21 Sat, 2026-11-22 Sun, 2026-11-23 Mon.
    // Monday 07:59 local (14:59Z) -> CLOSED
    assert.equal((await adapter.getBusinessOperationalStatus(parkingId, '2026-11-23T14:59:00.000Z'))?.isOpen, false);
    // Monday 08:00 local (15:00Z) -> OPEN
    assert.equal((await adapter.getBusinessOperationalStatus(parkingId, '2026-11-23T15:00:00.000Z'))?.isOpen, true);
    // Friday 16:59 local (23:59Z) -> OPEN
    assert.equal((await adapter.getBusinessOperationalStatus(parkingId, '2026-11-20T23:59:00.000Z'))?.isOpen, true);
    // Friday 17:00 local (2026-11-21T00:00Z) -> CLOSED
    assert.equal((await adapter.getBusinessOperationalStatus(parkingId, '2026-11-21T00:00:00.000Z'))?.isOpen, false);
    // Saturday 11:00 local (2026-11-21T18:00Z) -> CLOSED
    assert.equal((await adapter.getBusinessOperationalStatus(parkingId, '2026-11-21T18:00:00.000Z'))?.isOpen, false);
    // Sunday 11:00 local (2026-11-22T18:00:00Z) -> CLOSED
    assert.equal((await adapter.getBusinessOperationalStatus(parkingId, '2026-11-22T18:00:00.000Z'))?.isOpen, false);
  });

  it('evaluates La Esquina de Chihuas inner black doors with 1-minute open/close offset', async () => {
    const adapter = new InMemoryWorldCoreAdapter();
    const outerId = createBusinessId('restaurant:la-esquina-de-chihuas');
    const innerId = createBusinessId('restaurant:la-esquina-de-chihuas-inner-doors');
    assert.ok(adapter.listBusinessIds().includes(innerId));

    // November 2026 in America/Ciudad_Juarez is MST (UTC-7).
    // 12:58 local (19:58Z) -> both CLOSED
    assert.equal((await adapter.getBusinessOperationalStatus(outerId, '2026-11-20T19:58:00.000Z'))?.isOpen, false);
    assert.equal((await adapter.getBusinessOperationalStatus(innerId, '2026-11-20T19:58:00.000Z'))?.isOpen, false);
    // 12:59 local (19:59Z) -> inner OPEN (before Esteban exits), outer CLOSED
    assert.equal((await adapter.getBusinessOperationalStatus(outerId, '2026-11-20T19:59:00.000Z'))?.isOpen, false);
    assert.equal((await adapter.getBusinessOperationalStatus(innerId, '2026-11-20T19:59:00.000Z'))?.isOpen, true);
    // 13:00 local (20:00Z) -> both OPEN
    assert.equal((await adapter.getBusinessOperationalStatus(outerId, '2026-11-20T20:00:00.000Z'))?.isOpen, true);
    assert.equal((await adapter.getBusinessOperationalStatus(innerId, '2026-11-20T20:00:00.000Z'))?.isOpen, true);
    // 02:00 local (09:00Z) -> outer CLOSED, inner STILL OPEN
    assert.equal((await adapter.getBusinessOperationalStatus(outerId, '2026-11-21T09:00:00.000Z'))?.isOpen, false);
    assert.equal((await adapter.getBusinessOperationalStatus(innerId, '2026-11-21T09:00:00.000Z'))?.isOpen, true);
    // 02:01 local (09:01Z) -> both CLOSED
    assert.equal((await adapter.getBusinessOperationalStatus(outerId, '2026-11-21T09:01:00.000Z'))?.isOpen, false);
    assert.equal((await adapter.getBusinessOperationalStatus(innerId, '2026-11-21T09:01:00.000Z'))?.isOpen, false);
  });
});

