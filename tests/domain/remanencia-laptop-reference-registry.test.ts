import assert from 'node:assert/strict';
import { describe, it } from 'node:test';
import {
  getCamilaInWorldReference,
} from '../../src/domain/remanencia-laptop-reference-registry.js';
import { getRemanenciaSourceById } from '../../src/domain/remanencia-source-registry.js';
import {
  CAMILA_DEVELOPER_PROMPT,
  buildRemanenciaLaptopPromptMessages,
  generateDeterministicLaptopFallbackReply,
} from '../../src/domain/remanencia-laptop-character.js';

describe('Camila In-World Reference Registry Tests (07.44)', () => {
  it('returns only the curated missing-leg reference record and stays isolated from source-evidence registry', () => {
    const rec = getCamilaInWorldReference('reported_missing_leg_rumor');
    assert.ok(rec);
    assert.equal(rec.referenceId, 'reported_missing_leg_rumor');
    assert.match(rec.subject, /Hotel de las Palomas/i);
    assert.match(rec.reportedDetail, /lost a leg/i);
    assert.match(rec.reliability, /unverified|fragmentary/i);
    assert.equal(rec.unknowns.length >= 5, true);

    assert.equal(getCamilaInWorldReference('nonexistent_ref'), undefined);
    assert.equal(getCamilaInWorldReference(undefined), undefined);

    // Separate from remanencia-source-registry
    assert.equal(getRemanenciaSourceById('reported_missing_leg_rumor'), undefined);
    assert.equal(
      getCamilaInWorldReference('remanencia-tvazteca-hotel-cobalt-2024'),
      undefined
    );
  });

  it('includes private reference instruction ONLY when memoryFragment is supplied and preserves epistemic/narrative boundaries', () => {
    const withoutMemory = buildRemanenciaLaptopPromptMessages({
      language: 'es',
      message: 'Hola Camila, ¿cómo estás?',
      verificationState: 'information_insufficient',
    });
    assert.equal(withoutMemory[0]?.content, `${CAMILA_DEVELOPER_PROMPT}\n\nCONFIGURED FALLBACK LANGUAGE: Spanish`);
    assert.equal(withoutMemory[0]?.content.includes('PRIVATE IN-WORLD REFERENCE'), false);

    const withMemory = buildRemanenciaLaptopPromptMessages({
      language: 'en',
      message: 'Thanks for checking that.',
      verificationState: 'information_sufficient',
      memoryFragment: 'reported_missing_leg_rumor',
    });
    const devContent = withMemory[0]?.content ?? '';
    assert.equal(devContent.includes('PRIVATE IN-WORLD REFERENCE FOR THIS RESPONSE ONLY'), true);
    assert.equal(devContent.includes('unos registros que conservo'), true);
    assert.equal(devContent.includes('Do NOT claim or imply that the person escaped'), true);
    assert.equal(devContent.includes('Do NOT invent a person\'s name'), true);

    // Must never expose evaluator statuses, modes, concepts, rubric, or internal identifiers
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
