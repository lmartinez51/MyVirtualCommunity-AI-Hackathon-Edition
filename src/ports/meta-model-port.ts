import { BorderCrossingComparison } from '../domain/border-crossing.js';
import { ConciergeIntent } from '../domain/border-concierge.js';
import { BusinessSchedule } from '../domain/business-schedule.js';
import { BusinessOperationalStatus } from '../domain/operational-status.js';
import { SyntheticWitnessProfile } from '../domain/synthetic-witness.js';
import { BusinessAttendantProfile } from '../domain/business-attendant.js';
import {
  MuseSparkInterpretation,
  SamSegmentationResult,
} from '../domain/citizen-report.js';
import { ElRimanConversationTurn } from '../domain/el-riman-character.js';
import {
  RemanenciaHotelConversationTurn,
  RemanenciaHotelInteractionPhase,
  RemanenciaHotelLanguage,
  RemanenciaHotelObservedContext,
} from '../domain/remanencia-hotel-entity.js';
import {
  RemanenciaLaptopConversationTurn,
  RemanenciaLaptopLanguage,
  RemanenciaLaptopMemoryFragmentId,
  RemanenciaLaptopVerificationState,
} from '../domain/remanencia-laptop-character.js';

/**
 * Context provided to the Meta Model for grounded, hallucination-free generation.
 *
 * Invariant:
 * The prompt context contains verified, authoritative operational facts.
 * The model's role is to formulate a courteous, user-friendly natural language
 * explanation grounded strictly in these verified facts.
 */
export interface AssistantPromptContext {
  readonly userQuery: string;
  readonly verifiedData: BusinessOperationalStatus;
  readonly schedule: BusinessSchedule;
  readonly systemPrompt?: string;
}

/**
 * Context provided to the Meta Model for synthetic witness NPC conversations.
 *
 * Invariant:
 * The model is bounded strictly to the character's scenario profile and permitted knowledge.
 * The model has zero authority over world state, business schedules, or official border metrics.
 */
export interface WitnessPromptContext {
  readonly witness: SyntheticWitnessProfile;
  readonly userMessage: string;
  readonly language: 'en' | 'es';
}

/**
 * Context provided to the Meta Model for Border Concierge guidance.
 *
 * Invariant:
 * The prompt context contains verified, authoritative CBP observation facts and comparison data.
 * The model has zero authority to invent numbers, change status, or pretend to inspect video feeds.
 */
export interface ConciergePromptContext {
  readonly userMessage: string;
  readonly intent: ConciergeIntent;
  readonly comparison: BorderCrossingComparison;
  readonly language: 'en' | 'es';
}

/**
 * Context provided to the Meta Model for local storefront business attendants.
 *
 * Invariant:
 * The model receives the attendant's profile and verified business snapshot from World Core.
 * The model cannot invent inventory, prices, appointments, or medical advice.
 */
export interface BusinessAttendantPromptContext {
  readonly attendant: BusinessAttendantProfile;
  readonly status: BusinessOperationalStatus;
  readonly schedule: BusinessSchedule;
  readonly userMessage: string;
  readonly language: 'en' | 'es';
}

/**
 * Options provided to SAM 3.1 for visual segmentation of urban issues.
 */
export interface SamSegmentOptions {
  readonly imageBase64: string;
  readonly mimeType: 'image/jpeg' | 'image/png';
  readonly promptText?: string;
  readonly timeoutMs?: number;
  readonly imageDimensions?: { readonly width: number; readonly height: number };
}

/**
 * Options provided to Muse Spark 1.3 for structuring citizen reports.
 */
export interface InterpretReportOptions {
  readonly citizenDescription: string;
  readonly locationDescription?: string;
  readonly language?: 'en' | 'es';
  readonly visualAnalysis?: SamSegmentationResult;
  readonly timeoutMs?: number;
}

export interface MetaModelUsageDetails {
  readonly reasoningTokens?: number;
  readonly acceptedPredictionTokens?: number;
  readonly rejectedPredictionTokens?: number;
}

export interface MetaModelUsage {
  readonly promptTokens?: number;
  readonly completionTokens?: number;
  readonly totalTokens?: number;
  readonly reasoningTokens?: number;
  readonly completionTokensDetails?: MetaModelUsageDetails;
}

export interface MetaModelResponse {
  readonly text: string;
  readonly model: string;
  readonly usage?: MetaModelUsage;
  readonly rawResponse?: unknown;
}

/**
 * Context provided to the Meta Model for "El Riman" conversations.
 */
export interface ElRimanPromptContext {
  readonly userMessage: string;
  readonly language: 'en' | 'es';
  readonly hasReceivedMoney: boolean;
  readonly activeCode?: string;
  readonly history?: readonly ElRimanConversationTurn[];
}

/**
 * Context provided to the Meta Model for Remanencia — Nivel 0 Hotel Entity conversations.
 *
 * Invariant:
 * The Hotel context is strictly isolated from El Riman and all surface NPCs,
 * contains only explicitly allowlisted narrative context, and grants zero
 * authority over Unity transitions, saves, or World Core state.
 */
export interface RemanenciaHotelPromptContext {
  readonly conversationId: string;
  readonly turnId: string;
  readonly userMessage: string;
  readonly language: RemanenciaHotelLanguage;
  readonly interactionPhase?: RemanenciaHotelInteractionPhase;
  readonly observedContext: RemanenciaHotelObservedContext;
  readonly history?: readonly RemanenciaHotelConversationTurn[];
}

/**
 * Context provided to the Meta Model for the Remanencia workstation laptop AI character (07.42).
 *
 * Invariant:
 * Strictly isolated from Hotel entity prompts, World Core state, hidden progression flags,
 * newspaper attention status, QR presence, article text, and verifier answer keys.
 */
export interface RemanenciaLaptopPromptContext {
  readonly conversationId: string;
  readonly turnId: string;
  readonly userMessage: string;
  readonly language: RemanenciaLaptopLanguage;
  readonly verificationState: RemanenciaLaptopVerificationState;
  readonly memoryFragment?: RemanenciaLaptopMemoryFragmentId;
  readonly correctiveReminder?: string;
  readonly history?: readonly RemanenciaLaptopConversationTurn[];
}

/**
 * Port contract for Meta Model API integrations.
 * Can be implemented by real Meta Model API (muse-spark-1.3) or test mock adapters.
 */
export interface MetaModelPort {
  /**
   * Generates a natural language response grounded in verified domain facts.
   */
  generateAssistantResponse(context: AssistantPromptContext): Promise<MetaModelResponse>;

  /**
   * Generates dialogue for a synthetic community witness grounded in their scenario profile.
   */
  generateWitnessResponse?(context: WitnessPromptContext): Promise<MetaModelResponse>;

  /**
   * Generates grounded dialogue for peripheral corridor savant "El Riman".
   */
  generateElRimanResponse?(context: ElRimanPromptContext): Promise<MetaModelResponse>;

  /**
   * Generates a structured narrative proposal and reply for Hotel de las Palomas.
   */
  generateRemanenciaHotelResponse?(
    context: RemanenciaHotelPromptContext
  ): Promise<MetaModelResponse>;

  /**
   * Generates conversational dialogue for the independent Remanencia workstation laptop AI character.
   */
  generateRemanenciaLaptopResponse?(
    context: RemanenciaLaptopPromptContext
  ): Promise<MetaModelResponse>;

  /**
   * Generates natural language guidance for the Border Concierge grounded in official CBP observations.
   */
  generateConciergeResponse?(context: ConciergePromptContext): Promise<MetaModelResponse>;

  /**
   * Generates grounded dialogue for a storefront business attendant.
   */
  generateBusinessAttendantResponse?(context: BusinessAttendantPromptContext): Promise<MetaModelResponse>;

  /**
   * Performs visual segmentation on photographic evidence using SAM 3.1.
   */
  segmentImage?(options: SamSegmentOptions): Promise<SamSegmentationResult>;

  /**
   * Interprets and structures a citizen issue report using Muse Spark 1.3.
   */
  interpretCitizenReport?(options: InterpretReportOptions): Promise<MuseSparkInterpretation>;
}
