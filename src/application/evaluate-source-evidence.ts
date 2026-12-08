import {
  InvalidSourceEvidenceModelOutputError,
  SOURCE_EVIDENCE_CONTRACT_VERSION,
  SOURCE_EVIDENCE_LIMITS,
  SourceEvidenceEvaluateResponse,
  SourceEvidenceEvaluatorMode,
  UnknownSourceEvidenceSourceError,
  computeSourceEvidenceStatus,
  parseAndValidateSourceEvidenceModelOutput,
  validateSourceEvidenceRequest,
} from '../domain/source-evidence.js';
import { getRemanenciaSourceById } from '../domain/remanencia-source-registry.js';
import { SourceEvidenceEvaluatorPort } from '../ports/source-evidence-evaluator-port.js';

export class SourceEvidenceProviderUnavailableError extends Error {
  constructor(message: string = 'Source evidence evaluator provider is currently unavailable.') {
    super(message);
    this.name = 'SourceEvidenceProviderUnavailableError';
  }
}

export interface EvaluateSourceEvidenceOptions {
  readonly evaluator?: SourceEvidenceEvaluatorPort;
  readonly maxTrackedConversations?: number;
}

/**
 * Orchestrates Shadow Mode source-aware semantic evidence evaluation (07.43B).
 * Never alters Camila replies, World Core state, or Unity progression saves.
 */
export class EvaluateSourceEvidenceUseCase {
  private readonly evaluator?: SourceEvidenceEvaluatorPort;
  private readonly maxTrackedConversations: number;
  private readonly accumulatedBySessionSource = new Map<string, Set<string>>();

  constructor(options: EvaluateSourceEvidenceOptions = {}) {
    this.evaluator = options.evaluator;
    this.maxTrackedConversations = Math.max(
      1,
      options.maxTrackedConversations ?? SOURCE_EVIDENCE_LIMITS.maxTrackedConversations
    );
  }

  private getSessionKey(conversationId: string, sourceId: string): string {
    return `${conversationId}::${sourceId}`;
  }

  private getOrCreateAccumulatedSet(conversationId: string, sourceId: string): Set<string> {
    const key = this.getSessionKey(conversationId, sourceId);
    const existing = this.accumulatedBySessionSource.get(key);
    if (existing) {
      this.accumulatedBySessionSource.delete(key);
      this.accumulatedBySessionSource.set(key, existing);
      return existing;
    }

    if (this.accumulatedBySessionSource.size >= this.maxTrackedConversations) {
      const oldestKey = this.accumulatedBySessionSource.keys().next().value;
      if (oldestKey !== undefined) {
        this.accumulatedBySessionSource.delete(oldestKey);
      }
    }

    const created = new Set<string>();
    this.accumulatedBySessionSource.set(key, created);
    return created;
  }

  public getEvaluatorMode(): SourceEvidenceEvaluatorMode {
    const mode = this.evaluator?.evaluatorMode;
    return mode === 'live' || mode === 'mock' ? mode : 'custom';
  }

  public getAccumulatedConcepts(conversationId: string, sourceId: string): readonly string[] {
    const existing = this.accumulatedBySessionSource.get(
      this.getSessionKey(conversationId, sourceId)
    );
    return existing ? Array.from(existing) : [];
  }

  public async execute(rawRequest: unknown): Promise<SourceEvidenceEvaluateResponse> {
    const request = validateSourceEvidenceRequest(rawRequest);
    const source = getRemanenciaSourceById(request.sourceId);
    if (!source) {
      throw new UnknownSourceEvidenceSourceError(request.sourceId);
    }

    if (!this.evaluator || typeof this.evaluator.evaluateSourceEvidence !== 'function') {
      throw new SourceEvidenceProviderUnavailableError();
    }

    let rawResult: { readonly rawText: string };
    try {
      rawResult = await this.evaluator.evaluateSourceEvidence({
        conversationId: request.conversationId,
        turnId: request.turnId,
        source,
        playerMessages: request.playerMessages,
      });
    } catch (err) {
      if (err instanceof InvalidSourceEvidenceModelOutputError) {
        throw err;
      }
      throw new SourceEvidenceProviderUnavailableError();
    }

    const validated = parseAndValidateSourceEvidenceModelOutput(
      rawResult?.rawText,
      source,
      request.playerMessages
    );

    const accumulatedSet = this.getOrCreateAccumulatedSet(request.conversationId, source.sourceId);
    const newlySupportedConcepts: string[] = [];

    for (const item of validated.supportedConcepts) {
      if (!accumulatedSet.has(item.conceptId)) {
        accumulatedSet.add(item.conceptId);
        newlySupportedConcepts.push(item.conceptId);
      }
    }

    const accumulatedSupportedConcepts = Array.from(accumulatedSet);
    const status = computeSourceEvidenceStatus(source, accumulatedSupportedConcepts);
    const evaluatorMode = this.getEvaluatorMode();

    return {
      contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
      conversationId: request.conversationId,
      turnId: request.turnId,
      sourceId: source.sourceId,
      status,
      evaluatorMode,
      newlySupportedConcepts,
      accumulatedSupportedConcepts,
      validatedEvidence: validated.supportedConcepts,
      contradictedConcepts: validated.contradictedConcepts,
    };
  }
}
