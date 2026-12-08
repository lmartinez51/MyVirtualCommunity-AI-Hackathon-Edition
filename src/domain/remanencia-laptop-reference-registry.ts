/**
 * Curated in-world reference collection for Camila's narrative recollections (07.44).
 *
 * Isolation & Knowledge Boundaries:
 * - Completely separate from `remanencia-source-registry.ts` and the semantic source-evidence evaluator.
 * - Deterministic local lookup only; never performs external web requests or exposes verifier rubrics.
 */

export interface CamilaInWorldReferenceRecord {
  readonly referenceId: string;
  readonly subject: string;
  readonly reportedDetail: string;
  readonly reliability: string;
  readonly unknowns: readonly string[];
}

const REPORTED_MISSING_LEG_REFERENCE: CamilaInWorldReferenceRecord = {
  referenceId: 'reported_missing_leg_rumor',
  subject: 'An incomplete, unverified account of an accident associated with Hotel de las Palomas.',
  reportedDetail: 'A person may have lost a leg in connection with that accident.',
  reliability: 'Unverified, fragmentary, and without reliable corroborating documentation.',
  unknowns: [
    'The person\'s identity.',
    'The date of the alleged incident.',
    'The exact circumstances and cause.',
    'Whether it definitely occurred inside the Hotel.',
    'Whether the account is accurate.',
    'Whether the person left the building independently or by any particular route.',
  ],
};

const CAMILA_REFERENCE_REGISTRY = new Map<string, CamilaInWorldReferenceRecord>([
  ['reported_missing_leg_rumor', REPORTED_MISSING_LEG_REFERENCE],
]);

export function getCamilaInWorldReference(
  referenceId: string | undefined
): CamilaInWorldReferenceRecord | undefined {
  if (!referenceId) return undefined;
  return CAMILA_REFERENCE_REGISTRY.get(referenceId);
}

const LOCALIZED_DISCLOSURES: Readonly<
  Record<string, { readonly es: string; readonly en: string }>
> = {
  reported_missing_leg_rumor: {
    es: 'Ahora que tengo algunas referencias más concretas del Hotel, quise revisar unos registros que conservo. Encontré una mención bastante imprecisa a un accidente que podría estar relacionado con ese lugar: según ese relato, una persona habría perdido una pierna. No hay nada que permita confirmarlo ni saber exactamente dónde, cuándo o cómo ocurrió; circula casi como una leyenda urbana, aunque si sigues recorriendo el edificio quizá valga la pena fijarte bien en lo que haya quedado por ahí.',
    en: 'Now that I have a bit more context about the Hotel, I looked through some records I keep. I found a rather vague mention of an accident that might relate to that place: according to that account, someone may have lost a leg. There is nothing to confirm it reliably or clarify where, when, or how it happened; it reads almost like an urban legend, though if you keep looking around the building it might be worth paying close attention to whatever was left behind.',
  },
};

export function getCamilaLocalizedReferenceDisclosure(
  referenceId: string | undefined,
  language: 'es' | 'en'
): string | undefined {
  if (!referenceId) return undefined;
  const entry = LOCALIZED_DISCLOSURES[referenceId];
  if (!entry) return undefined;
  return language === 'es' ? entry.es : entry.en;
}

export function buildCamilaPrivateReferenceInstruction(
  record: CamilaInWorldReferenceRecord
): string {
  return `PRIVATE IN-WORLD REFERENCE FOR THIS RESPONSE ONLY:

You checked some records you keep ("unos registros que conservo" / "some records I keep") and found the following vague, unverified reference:
- Subject: ${record.subject}
- Reported detail: ${record.reportedDetail}
- Reliability: ${record.reliability}
- Unresolved unknowns: ${record.unknowns.join(' ')}

BEHAVIORAL RULES FOR SHARING THIS REFERENCE:
- Share this briefly and naturally in this response only, transitioning naturally into sharing a tentative lead that might relate to the Hotel.
- Do NOT state as established fact that the accident definitely happened or that someone definitely lost a leg.
- Do NOT claim or imply that the person escaped or found an exit.
- Do NOT invent a person's name, date, room, route, witness, or external source.
- Do NOT tell the person to visit a room or inspect a physical object.
- Do NOT mention quests, missions, rewards, objectives, games, application flags, verification gates, or pretend to have browsed an external website.`;
}
