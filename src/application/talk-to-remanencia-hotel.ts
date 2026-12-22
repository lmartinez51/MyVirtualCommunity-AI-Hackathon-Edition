import {
  REMANENCIA_HOTEL_CONTRACT_VERSION,
  REMANENCIA_HOTEL_LIMITS,
  RemanenciaHotelConversationResponse,
  RemanenciaHotelConversationTurn,
  parseRemanenciaHotelModelOutput,
  validateRemanenciaHotelRequest,
} from '../domain/remanencia-hotel-entity.js';
import { MetaModelPort } from '../ports/meta-model-port.js';

export class DuplicateRemanenciaHotelTurnError extends Error {
  constructor(message: string = 'Duplicate turnId for this conversation.') {
    super(message);
    this.name = 'DuplicateRemanenciaHotelTurnError';
  }
}

export class RemanenciaHotelProviderUnavailableError extends Error {
  constructor(message: string = 'Hotel conversation model provider is currently unavailable.') {
    super(message);
    this.name = 'RemanenciaHotelProviderUnavailableError';
  }
}

export interface TalkToRemanenciaHotelOptions {
  readonly metaModel?: MetaModelPort;
  readonly maxHistoryTurns?: number;
  readonly maxTrackedConversations?: number;
  readonly maxCompletedTurnIdsPerConversation?: number;
  readonly completedTurnIdTtlMs?: number;
  readonly nowFn?: () => number;
}

interface HotelSessionState {
  readonly completedTurnTimestamps: Map<string, number>;
  readonly inFlightTurnIds: Set<string>;
  readonly history: RemanenciaHotelConversationTurn[];
}

/**
 * Orchestrates provider-neutral conversations for Remanencia — Nivel 0 ("Hotel de las Palomas").
 *
 * Authority, Retention & Isolation Invariants:
 * - Zero dependency on WorldCorePort, DEFAULT_PLAYER_ID, El Riman, Unity, or /api/secret-vault/*.
 * - Process-local, in-memory state only (never persisted to saves or World Core).
 * - Deduplication is intentionally bounded in capacity and TTL per conversation; TTL expiration,
 *   capacity eviction, session eviction, or server restart clears deduplication state.
 * - Does not claim durable replay protection or chronological ordering across arbitrary turnIds.
 * - Returns narrative proposals only — never authorizes phone calls, permits, or transitions.
 */
export class TalkToRemanenciaHotelUseCase {
  private readonly metaModel?: MetaModelPort;
  private readonly maxHistoryTurns: number;
  private readonly maxTrackedConversations: number;
  private readonly maxCompletedTurnIdsPerConversation: number;
  private readonly completedTurnIdTtlMs: number;
  private readonly nowFn: () => number;
  private readonly sessions = new Map<string, HotelSessionState>();

  constructor(options: TalkToRemanenciaHotelOptions = {}) {
    this.metaModel = options.metaModel;
    this.maxHistoryTurns = Math.max(
      0,
      Math.min(options.maxHistoryTurns ?? REMANENCIA_HOTEL_LIMITS.maxHistoryTurns, 32)
    );
    this.maxTrackedConversations = Math.max(
      1,
      options.maxTrackedConversations ?? REMANENCIA_HOTEL_LIMITS.maxTrackedConversations
    );
    this.maxCompletedTurnIdsPerConversation = Math.max(
      1,
      options.maxCompletedTurnIdsPerConversation ??
        REMANENCIA_HOTEL_LIMITS.maxCompletedTurnIdsPerConversation
    );
    this.completedTurnIdTtlMs = Math.max(
      1,
      options.completedTurnIdTtlMs ?? REMANENCIA_HOTEL_LIMITS.completedTurnIdTtlMs
    );
    this.nowFn = options.nowFn ?? (() => Date.now());
  }

  public getSessionHistorySnapshot(
    conversationId: string
  ): readonly RemanenciaHotelConversationTurn[] {
    const session = this.sessions.get(conversationId);
    return session ? [...session.history] : [];
  }

  public getRetainedCompletedTurnCount(conversationId: string): number {
    const session = this.sessions.get(conversationId);
    if (!session) return 0;
    this.expireCompletedTurnIds(session, this.nowFn());
    return session.completedTurnTimestamps.size;
  }

  public getTrackedConversationCount(): number {
    return this.sessions.size;
  }

  public clearSession(conversationId: string): void {
    this.sessions.delete(conversationId);
  }

  private expireCompletedTurnIds(session: HotelSessionState, nowMs: number): void {
    for (const [turnId, completedAtMs] of session.completedTurnTimestamps.entries()) {
      if (nowMs - completedAtMs >= this.completedTurnIdTtlMs) {
        session.completedTurnTimestamps.delete(turnId);
      }
    }
  }

  private recordCompletedTurnId(session: HotelSessionState, turnId: string, nowMs: number): void {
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

  private getOrCreateSession(conversationId: string): HotelSessionState {
    const existing = this.sessions.get(conversationId);
    if (existing) {
      // Refresh insertion order for bounded LRU eviction.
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

    const created: HotelSessionState = {
      completedTurnTimestamps: new Map<string, number>(),
      inFlightTurnIds: new Set<string>(),
      history: [],
    };
    this.sessions.set(conversationId, created);
    return created;
  }

  public async execute(rawRequest: unknown): Promise<RemanenciaHotelConversationResponse> {
    const request = validateRemanenciaHotelRequest(rawRequest);
    const session = this.getOrCreateSession(request.conversationId);
    const requestTimeMs = this.nowFn();

    // Expire stale completed IDs before duplicate check.
    this.expireCompletedTurnIds(session, requestTimeMs);

    if (
      session.completedTurnTimestamps.has(request.turnId) ||
      session.inFlightTurnIds.has(request.turnId)
    ) {
      throw new DuplicateRemanenciaHotelTurnError();
    }

    if (!this.metaModel || typeof this.metaModel.generateRemanenciaHotelResponse !== 'function') {
      throw new RemanenciaHotelProviderUnavailableError();
    }

    session.inFlightTurnIds.add(request.turnId);
    let rawModelText: string;
    try {
      const historySnapshot = [...session.history];
      const modelResponse = await this.metaModel.generateRemanenciaHotelResponse({
        conversationId: request.conversationId,
        turnId: request.turnId,
        userMessage: request.message,
        language: request.language,
        interactionPhase: request.interactionPhase,
        observedContext: request.observedContext,
        history: historySnapshot,
      });
      rawModelText = modelResponse?.text;
    } catch {
      throw new RemanenciaHotelProviderUnavailableError();
    } finally {
      session.inFlightTurnIds.delete(request.turnId);
    }

    // Strictly parses and validates untrusted model output; throws InvalidRemanenciaHotelModelOutputError on violation.
    // Provider/validation failures above return early before completedTurnTimestamps is mutated, permitting safe retry.
    const { reply, decisionProposal } = parseRemanenciaHotelModelOutput(rawModelText, {
      conversationId: request.conversationId,
      turnId: request.turnId,
    });

    this.recordCompletedTurnId(session, request.turnId, this.nowFn());
    if (this.maxHistoryTurns > 0) {
      session.history.push({
        speaker: 'player',
        mode: 'SPEAK',
        text: request.message,
      });
      session.history.push(
        reply.mode === 'SPEAK'
          ? { speaker: 'hotel', mode: 'SPEAK', text: reply.text }
          : { speaker: 'hotel', mode: 'SILENCE' }
      );
      while (session.history.length > this.maxHistoryTurns) {
        session.history.shift();
      }
    }

    return {
      contractVersion: REMANENCIA_HOTEL_CONTRACT_VERSION,
      conversationId: request.conversationId,
      turnId: request.turnId,
      reply,
      decisionProposal,
    };
  }
}
