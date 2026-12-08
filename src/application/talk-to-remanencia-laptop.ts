import {
  CAMILA_CORRECTIVE_REGENERATION_REMINDER,
  REMANENCIA_LAPTOP_CONTRACT_VERSION,
  REMANENCIA_LAPTOP_LIMITS,
  RemanenciaLaptopConversationResponse,
  RemanenciaLaptopConversationTurn,
  detectRemanenciaLaptopOutOfCharacterViolation,
  generateDeterministicLaptopFallbackReply,
  parseRemanenciaLaptopModelOutput,
  resolveRemanenciaLaptopMessageLanguage,
  validateRemanenciaLaptopRequest,
} from '../domain/remanencia-laptop-character.js';
import { getCamilaLocalizedReferenceDisclosure } from '../domain/remanencia-laptop-reference-registry.js';
import { MetaModelPort } from '../ports/meta-model-port.js';

export class DuplicateRemanenciaLaptopTurnError extends Error {
  constructor(message: string = 'Duplicate turnId for this laptop conversation.') {
    super(message);
    this.name = 'DuplicateRemanenciaLaptopTurnError';
  }
}

export class RemanenciaLaptopProviderUnavailableError extends Error {
  constructor(message: string = 'Laptop conversation model provider is currently unavailable.') {
    super(message);
    this.name = 'RemanenciaLaptopProviderUnavailableError';
  }
}

export interface TalkToRemanenciaLaptopOptions {
  readonly metaModel?: MetaModelPort;
  /** Maximum number of individual conversation messages (1 exchange = 2 entries: player + assistant). */
  readonly maxHistoryTurns?: number;
  readonly maxTrackedConversations?: number;
  readonly maxCompletedTurnIdsPerConversation?: number;
  readonly completedTurnIdTtlMs?: number;
  readonly nowFn?: () => number;
}

interface LaptopSessionState {
  readonly completedTurnTimestamps: Map<string, number>;
  readonly inFlightTurnIds: Set<string>;
  readonly history: RemanenciaLaptopConversationTurn[];
}

/**
 * Orchestrates provider-neutral conversations for the Remanencia Nivel 0 workstation laptop character (07.42).
 *
 * Isolation & Privacy Invariants:
 * - Strictly separate from TalkToRemanenciaHotelUseCase and WorldCorePort.
 * - Process-local, in-memory bounded sessions only (never persisted to saves or World Core,
 *   never logs raw player message text).
 * - Supplies only high-level verificationState ("information_insufficient" | "information_sufficient")
 *   and never forwards article text, answer keys, or Unity progression flags.
 */
export class TalkToRemanenciaLaptopUseCase {
  private readonly metaModel?: MetaModelPort;
  private readonly maxHistoryTurns: number;
  private readonly maxTrackedConversations: number;
  private readonly maxCompletedTurnIdsPerConversation: number;
  private readonly completedTurnIdTtlMs: number;
  private readonly nowFn: () => number;
  private readonly sessions = new Map<string, LaptopSessionState>();

  constructor(options: TalkToRemanenciaLaptopOptions = {}) {
    this.metaModel = options.metaModel;
    // maxHistoryTurns counts individual conversation messages (not complete exchanges);
    // default 24 retains 12 player/assistant exchanges while preserving the 32-entry safety cap.
    this.maxHistoryTurns = Math.max(
      0,
      Math.min(options.maxHistoryTurns ?? REMANENCIA_LAPTOP_LIMITS.maxHistoryTurns, 32)
    );
    this.maxTrackedConversations = Math.max(
      1,
      options.maxTrackedConversations ?? REMANENCIA_LAPTOP_LIMITS.maxTrackedConversations
    );
    this.maxCompletedTurnIdsPerConversation = Math.max(
      1,
      options.maxCompletedTurnIdsPerConversation ??
        REMANENCIA_LAPTOP_LIMITS.maxCompletedTurnIdsPerConversation
    );
    this.completedTurnIdTtlMs = Math.max(
      1,
      options.completedTurnIdTtlMs ?? REMANENCIA_LAPTOP_LIMITS.completedTurnIdTtlMs
    );
    this.nowFn = options.nowFn ?? (() => Date.now());
  }

  public getSessionHistorySnapshot(
    conversationId: string
  ): readonly RemanenciaLaptopConversationTurn[] {
    const session = this.sessions.get(conversationId);
    return session ? [...session.history] : [];
  }

  public getTrackedConversationCount(): number {
    return this.sessions.size;
  }

  public clearSession(conversationId: string): void {
    this.sessions.delete(conversationId);
  }

  private expireCompletedTurnIds(session: LaptopSessionState, nowMs: number): void {
    for (const [turnId, completedAtMs] of session.completedTurnTimestamps.entries()) {
      if (nowMs - completedAtMs >= this.completedTurnIdTtlMs) {
        session.completedTurnTimestamps.delete(turnId);
      }
    }
  }

  private recordCompletedTurnId(session: LaptopSessionState, turnId: string, nowMs: number): void {
    this.expireCompletedTurnIds(session, nowMs);
    if (session.completedTurnTimestamps.has(turnId)) {
      session.completedTurnTimestamps.delete(turnId);
    }
    session.completedTurnTimestamps.set(turnId, nowMs);
    while (session.completedTurnTimestamps.size > this.maxCompletedTurnIdsPerConversation) {
      const oldestTurnId = session.completedTurnTimestamps.keys().next().value;
      if (oldestTurnId === undefined) break;
      session.completedTurnTimestamps.delete(oldestTurnId);
    }
  }

  private getOrCreateSession(conversationId: string): LaptopSessionState {
    const existing = this.sessions.get(conversationId);
    if (existing) {
      this.sessions.delete(conversationId);
      this.sessions.set(conversationId, existing);
      return existing;
    }

    if (this.sessions.size >= this.maxTrackedConversations) {
      const oldestKey = this.sessions.keys().next().value;
      if (oldestKey !== undefined) {
        this.sessions.delete(oldestKey);
      }
    }

    const created: LaptopSessionState = {
      completedTurnTimestamps: new Map<string, number>(),
      inFlightTurnIds: new Set<string>(),
      history: [],
    };
    this.sessions.set(conversationId, created);
    return created;
  }

  public async execute(rawRequest: unknown): Promise<RemanenciaLaptopConversationResponse> {
    const request = validateRemanenciaLaptopRequest(rawRequest);
    const session = this.getOrCreateSession(request.conversationId);
    const requestTimeMs = this.nowFn();

    this.expireCompletedTurnIds(session, requestTimeMs);

    if (
      session.completedTurnTimestamps.has(request.turnId) ||
      session.inFlightTurnIds.has(request.turnId)
    ) {
      throw new DuplicateRemanenciaLaptopTurnError();
    }

    if (!this.metaModel || typeof this.metaModel.generateRemanenciaLaptopResponse !== 'function') {
      throw new RemanenciaLaptopProviderUnavailableError();
    }

    const effectiveLanguage = resolveRemanenciaLaptopMessageLanguage(
      request.message,
      request.language
    );

    session.inFlightTurnIds.add(request.turnId);
    let rawModelText: string;
    try {
      const historySnapshot = [...session.history];
      const modelResponse = await this.metaModel.generateRemanenciaLaptopResponse({
        conversationId: request.conversationId,
        turnId: request.turnId,
        userMessage: request.message,
        language: effectiveLanguage,
        verificationState: request.verificationState,
        history: historySnapshot,
      });
      rawModelText = modelResponse?.text;
    } catch {
      throw new RemanenciaLaptopProviderUnavailableError();
    } finally {
      session.inFlightTurnIds.delete(request.turnId);
    }

    let reply = parseRemanenciaLaptopModelOutput(rawModelText);
    const violation = detectRemanenciaLaptopOutOfCharacterViolation(reply.text, request.message);
    if (violation) {
      const correctiveReminder = CAMILA_CORRECTIVE_REGENERATION_REMINDER;
      let regeneratedOk = false;
      try {
        const retryResponse = await this.metaModel.generateRemanenciaLaptopResponse({
          conversationId: request.conversationId,
          turnId: `${request.turnId}--retry`,
          userMessage: request.message,
          language: effectiveLanguage,
          verificationState: request.verificationState,
          correctiveReminder,
          history: [...session.history],
        });
        const retryParsed = parseRemanenciaLaptopModelOutput(retryResponse?.text);
        if (!detectRemanenciaLaptopOutOfCharacterViolation(retryParsed.text, request.message)) {
          reply = retryParsed;
          regeneratedOk = true;
        }
      } catch {
        // Fall through cleanly to bounded in-character fallback.
      }
      if (!regeneratedOk) {
        reply = {
          text: generateDeterministicLaptopFallbackReply({
            language: effectiveLanguage,
            message: request.message,
            verificationState: request.verificationState,
            history: [...session.history],
          }),
        };
      }
    }

    let memoryFragmentDisclosed = false;
    const localizedDisclosure = getCamilaLocalizedReferenceDisclosure(
      request.memoryFragment,
      effectiveLanguage
    );
    if (localizedDisclosure) {
      const alreadyIncluded = reply.text.includes(localizedDisclosure);
      reply = {
        text: alreadyIncluded ? reply.text : `${reply.text}\n\n${localizedDisclosure}`,
      };
      memoryFragmentDisclosed = true;
    }

    this.recordCompletedTurnId(session, request.turnId, this.nowFn());
    if (this.maxHistoryTurns > 0) {
      session.history.push({ speaker: 'player', text: request.message });
      session.history.push({ speaker: 'assistant', text: reply.text });
      while (session.history.length > this.maxHistoryTurns) {
        session.history.shift();
      }
    }

    return {
      contractVersion: REMANENCIA_LAPTOP_CONTRACT_VERSION,
      conversationId: request.conversationId,
      turnId: request.turnId,
      reply,
      memoryFragmentDisclosed,
    };
  }
}
