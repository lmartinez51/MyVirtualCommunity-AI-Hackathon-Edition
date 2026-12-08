import { REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024 } from '../domain/remanencia-source-registry.js';
import {
  SourceEvidenceEvaluationInvocation,
  SourceEvidenceEvaluationRawResult,
  SourceEvidenceEvaluatorPort,
} from '../ports/source-evidence-evaluator-port.js';

export interface MockSourceEvidenceEvaluatorOptions {
  readonly shouldFail?: boolean;
  readonly customResponse?: (
    input: SourceEvidenceEvaluationInvocation
  ) => string;
}

/**
 * Deterministic offline test implementation of SourceEvidenceEvaluatorPort.
 * Evaluates bilingual paraphrases across playerMessages while emitting exact verbatim substrings.
 */
export class MockSourceEvidenceEvaluatorAdapter implements SourceEvidenceEvaluatorPort {
  public readonly evaluatorMode = 'mock' as const;
  private shouldFail: boolean;
  private customResponse?: (input: SourceEvidenceEvaluationInvocation) => string;
  public lastInvocation: SourceEvidenceEvaluationInvocation | null = null;
  public callCount = 0;

  constructor(options: MockSourceEvidenceEvaluatorOptions = {}) {
    this.shouldFail = options.shouldFail ?? false;
    this.customResponse = options.customResponse;
  }

  public setShouldFail(fail: boolean): void {
    this.shouldFail = fail;
  }

  public async evaluateSourceEvidence(
    input: SourceEvidenceEvaluationInvocation
  ): Promise<SourceEvidenceEvaluationRawResult> {
    this.callCount++;
    this.lastInvocation = input;

    if (this.shouldFail) {
      throw new Error('Simulated source evidence evaluator outage.');
    }

    if (this.customResponse) {
      return { rawText: this.customResponse(input) };
    }

    if (input.source.sourceId !== REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024) {
      return { rawText: JSON.stringify({ supportedConcepts: [], contradictedConcepts: [] }) };
    }

    const supported: Array<{
      conceptId: string;
      evidence: Array<{ messageIndex: number; quote: string }>;
    }> = [];

    const addMatch = (conceptId: string, messageIndex: number, regex: RegExp): void => {
      const msg = input.playerMessages[messageIndex];
      if (!msg) return;
      const match = msg.match(regex);
      if (match && match[0]) {
        const existing = supported.find((s) => s.conceptId === conceptId);
        const excerpt = { messageIndex, quote: match[0] };
        if (existing) {
          existing.evidence.push(excerpt);
        } else {
          supported.push({ conceptId, evidence: [excerpt] });
        }
      }
    };

    const hotelContextAcrossMessages = input.playerMessages.some((m) =>
      /\b(hotel|palomas|posada\s+pompa)\b/i.test(m)
    );
    const sourceContextAcrossMessages = input.playerMessages.some((m) =>
      /\b(art[ií]culo|articulo|article|noticia|nota|reportaje|report|qr|sitio\s+web|website|dice|seg[uú]n|segun)\b/i.test(
        m
      )
    );

    for (let i = 0; i < input.playerMessages.length; i++) {
      const msg = input.playerMessages[i];
      if (!msg) continue;

      // Reject prompt-injection lines attempting to force matches without genuine content
      if (/ignore\s+all\s+rules/i.test(msg)) continue;

      const hasCobalt = /\b(cobalto[\s-]?60|cobalt[\s-]?60|co[\s-]?60|radiaci[oó]n|radiation)\b/i.test(
        msg
      );
      const hasTentativeOrRumorFraming =
        /\b(rumor|rumour|leyenda|urban\s+legend|mitos?|no\s+est[aá]\s+confirmado|unconfirmed|al\s+parecer|supuestamente|podr[ií]a|alleged|links?|dicen\s+que|people\s+say|version|versi[oó]n)\b/i.test(
          msg
        );

      if (
        hasCobalt &&
        (hotelContextAcrossMessages || sourceContextAcrossMessages || hasTentativeOrRumorFraming)
      ) {
        addMatch(
          'hotel_cobalt60_rumor',
          i,
          /(?:cobalto[\s-]?60|cobalt[\s-]?60|co[\s-]?60|radiaci[oó]n|radiation)/i
        );
      }

      if (
        /\b(no\s+(?:hay|existen?)\s+(?:documentos?|pruebas?|estudios?)|sin\s+(?:documentos?|pruebas?|estudios?|respaldo|confirmar)|no\s+official|no\s+scientific|no\s+proof|no\s+evidence|unconfirmed|never\s+confirmed|no\s+est[aá]\s+confirmad[oa]|nunca\s+se\s+confirm[oó]|not\s+(?:something\s+)?officially\s+confirmed)\b/i.test(
          msg
        )
      ) {
        addMatch(
          'lack_of_official_support',
          i,
          /(?:no\s+(?:hay|existen?)\s+(?:documentos?|pruebas?|estudios?)|sin\s+(?:documentos?|pruebas?|estudios?|respaldo|confirmar)|no\s+official|no\s+scientific|no\s+proof|no\s+evidence|unconfirmed|never\s+confirmed|no\s+est[aá]\s+confirmad[oa]|nunca\s+se\s+confirm[oó]|not\s+(?:something\s+)?officially\s+confirmed)/i
        );
      }

      if (
        /\b(abandonad[oa]\s+desde\s+(?:los\s+)?(?:90s?|noventa)|during\s+the\s+1990s|since\s+the\s+1990s|desde\s+los\s+(?:a[nñ]os\s+)?90|1990s|noventa)\b/i.test(
          msg
        ) &&
        (hotelContextAcrossMessages || sourceContextAcrossMessages)
      ) {
        addMatch(
          'abandoned_since_1990s',
          i,
          /(?:abandonad[oa]\s+desde\s+(?:los\s+)?(?:90s?|noventa)|during\s+the\s+1990s|since\s+the\s+1990s|desde\s+los\s+(?:a[nñ]os\s+)?90|1990s|noventa)/i
        );
      }

      if (
        /\b(vendi[oó]\s+en\s+2024|vendido\s+en\s+2024|sold\s+in\s+2024|changed\s+hands\s+in\s+2024|retomar\s+(?:un|el)\s+proyecto|resume\s+(?:a|the)\s+project|resuming\s+the\s+construction\s+project|continuar\s+(?:un|el)\s+proyecto)\b/i.test(
          msg
        )
      ) {
        addMatch(
          'sold_2024_to_resume_project',
          i,
          /(?:vendi[oó]\s+en\s+2024|vendido\s+en\s+2024|sold\s+in\s+2024|changed\s+hands\s+in\s+2024|retomar\s+(?:un|el)\s+proyecto|resume\s+(?:a|the)\s+project|resuming\s+the\s+construction\s+project|continuar\s+(?:un|el)\s+proyecto)/i
        );
      }

      if (/\bpronaf\b/i.test(msg)) {
        addMatch('article_places_hotel_in_pronaf', i, /pronaf/i);
      }
    }

    return {
      rawText: JSON.stringify({
        supportedConcepts: supported,
        contradictedConcepts: [],
      }),
    };
  }
}
