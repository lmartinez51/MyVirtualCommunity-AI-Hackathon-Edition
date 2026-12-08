import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import {
  buildCamilaPrivateReferenceInstruction,
  getCamilaInWorldReference,
  getCamilaLocalizedReferenceDisclosure,
} from '../../src/domain/remanencia-laptop-reference-registry.js';
import { getRemanenciaSourceById } from '../../src/domain/remanencia-source-registry.js';
import {
  CAMILA_DEVELOPER_PROMPT,
  buildRemanenciaLaptopPromptMessages,
  generateDeterministicLaptopFallbackReply,
} from '../../src/domain/remanencia-laptop-character.js';

describe('Camila In-World Reference Registry Tests (07.44 / 07.45)', () => {
  it('returns only the curated missing-leg reference record and stays isolated from source-evidence registry', () => {
    const rec = getCamilaInWorldReference('reported_missing_leg_rumor');
    assert.ok(rec);
    assert.equal(rec.referenceId, 'reported_missing_leg_rumor');
    assert.match(rec.subject, /Hotel de las Palomas/i);
    assert.match(rec.reportedDetail, /lost a leg/i);
    assert.match(rec.reliability, /unverified|fragmentary/i);
    assert.equal(rec.unknowns.length >= 5, true);

    const instruction = buildCamilaPrivateReferenceInstruction(rec);
    assert.equal(instruction.includes('unos registros que conservo'), true);
    assert.equal(instruction.includes('Do NOT claim or imply that the person escaped'), true);

    assert.equal(getCamilaInWorldReference('nonexistent_ref'), undefined);
    assert.equal(getCamilaInWorldReference(undefined), undefined);

    // Separate from remanencia-source-registry
    assert.equal(getRemanenciaSourceById('reported_missing_leg_rumor'), undefined);
    assert.equal(
      getCamilaInWorldReference('remanencia-tvazteca-hotel-cobalt-2024'),
      undefined
    );
  });

  it('07.45: provides authoritative localized ES/EN disclosures and prevents duplicate prompt-side memory generation', () => {
    const esDisclosure = getCamilaLocalizedReferenceDisclosure('reported_missing_leg_rumor', 'es')!;
    const enDisclosure = getCamilaLocalizedReferenceDisclosure('reported_missing_leg_rumor', 'en')!;
    assert.match(esDisclosure, /registros que conservo/i);
    assert.match(esDisclosure, /Hotel/i);
    assert.match(esDisclosure, /perdido una pierna/i);
    assert.match(esDisclosure, /leyenda urbana/i);
    assert.match(esDisclosure, /sigues recorriendo el edificio/i);
    assert.equal(/escap[oó]|sali[oó] por|el rim[aá]n|\bpista\b/i.test(esDisclosure), false);

    assert.match(enDisclosure, /records I keep/i);
    assert.match(enDisclosure, /Hotel/i);
    assert.match(enDisclosure, /lost a leg/i);
    assert.match(enDisclosure, /urban legend/i);
    assert.match(enDisclosure, /keep looking around the building/i);
    assert.equal(/escaped|found the exit|el riman|\bclue\b/i.test(enDisclosure), false);

    // Prompt builder leaves ordinary conversation untouched and does not emit duplicate reference instructions
    const withMemoryPrompt = buildRemanenciaLaptopPromptMessages({
      language: 'en',
      message: 'Thanks for checking that.',
      verificationState: 'information_sufficient',
      memoryFragment: 'reported_missing_leg_rumor',
    });
    const devContent = withMemoryPrompt[0]?.content ?? '';
    assert.equal(devContent.startsWith(CAMILA_DEVELOPER_PROMPT), true);
    assert.equal(devContent.includes('PRIVATE IN-WORLD REFERENCE'), false);

    const lowerDev = devContent.toLowerCase();
    for (const forbidden of [
      'source_access_indicated',
      'evaluatormode',
      'hotel_cobalt60_rumor',
      'lack_of_official_support',
      'abandoned_since_1990s',
      'sold_2024_to_resume_project',
      'remanencia-tvazteca-hotel-cobalt-2024',
      'f1_hotel_reference',
      'el riman',
      'clue:remanencia',
    ]) {
      assert.equal(lowerDev.includes(forbidden), false, `Prompt must never contain "${forbidden}"`);
    }
  });

  it('supports bilingual offline fallback responses that associate the unverified lead with the Hotel without claiming escape', () => {
    const esFallback = generateDeterministicLaptopFallbackReply({
      language: 'es',
      message: 'Entiendo.',
      verificationState: 'information_sufficient',
      memoryFragment: 'reported_missing_leg_rumor',
    });
    assert.match(esFallback, /Hotel/i);
    assert.match(esFallback, /registros que conservo/i);
    assert.match(esFallback, /perdido una pierna/i);
    assert.match(esFallback, /leyenda urbana/i);
    assert.equal(/escap[oó]|sali[oó] por|el rim[aá]n/i.test(esFallback), false);

    const enFallback = generateDeterministicLaptopFallbackReply({
      language: 'en',
      message: 'I see.',
      verificationState: 'information_sufficient',
      memoryFragment: 'reported_missing_leg_rumor',
    });
    assert.match(enFallback, /Hotel/i);
    assert.match(enFallback, /records I keep/i);
    assert.match(enFallback, /lost a leg/i);
    assert.match(enFallback, /urban legend/i);
    assert.equal(/escaped|found the exit|el riman/i.test(enFallback), false);
  });
});
