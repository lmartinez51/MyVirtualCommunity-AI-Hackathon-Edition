import { SourceDefinition, SourceEvidenceEvaluatorMode } from '../domain/source-evidence.js';

export interface SourceEvidenceEvaluationInvocation {
  readonly conversationId: string;
  readonly turnId: string;
  readonly source: SourceDefinition;
  readonly playerMessages: readonly string[];
}

export interface SourceEvidenceEvaluationRawResult {
  readonly rawText: string;
}

/**
 * Independent port for source-aware semantic evidence evaluation (Shadow Mode).
 * Kept strictly separate from conversational laptop dialogue generation.
 */
export interface SourceEvidenceEvaluatorPort {
  readonly evaluatorMode?: SourceEvidenceEvaluatorMode;
  evaluateSourceEvidence(
    input: SourceEvidenceEvaluationInvocation
  ): Promise<SourceEvidenceEvaluationRawResult>;
}
