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
}

interface HotelSessionState {
  readonly completedTurnIds: Set<string>;
  readonly inFlightTurnIds: Set<string>;
  readonly history: RemanenciaHotelConversationTurn[];
}

/**
 * Orchestrates provider-neutral conversations for Remanencia — Nivel 0 ("Hotel de las Palomas").
 *
 * Authority & Isolation Invariants:
 * - Zero dependency on WorldCorePort, DEFAULT_PLAYER_ID, El Riman, Unity, or /api/secret-vault/*.
 * - Conversation history is ephemeral, session-scoped, bounded, and never persisted to saves or World Core.
 * - Returns narrative proposals only — never authorizes phone calls, permits, or transitions.
 */
export class TalkToRemanenciaHotelUseCase {
  private readonly metaModel?: MetaModelPort;
  private readonly maxHistoryTurns: number;
  private readonly maxTrackedConversations: number;
  private readonly sessions = new Map<string, HotelSessionState>();

  constructor(options: TalkToRemanenciaHotelOptions = {}) {
    this.metaModel = options.metaModel;
    this.maxHistoryTurns = Math.max(
      0,
      Math.min(options.maxHistoryTurns ?? REMANENCIA_HOTEL_LIMITS.maxHistoryTurns, 32)
    );
    this.maxTrackedConversations = Math.max(1, options.maxTrackedConversations ?? 256);
  }

  public getSessionHistorySnapshot(
    conversationId: string
  ): readonly RemanenciaHotelConversationTurn[] {
    const session = this.sessions.get(conversationId);
    return session ? [...session.history] : [];
  }

  public clearSession(conversationId: string): void {
    this.sessions.delete(conversationId);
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
      completedTurnIds: new Set<string>(),
      inFlightTurnIds: new Set<string>(),
      history: [],
    };
    this.sessions.set(conversationId, created);
    return created;
  }

  public async execute(rawRequest: unknown): Promise<RemanenciaHotelConversationResponse> {
    const request = validateRemanenciaHotelRequest(rawRequest);
    const session = this.getOrCreateSession(request.conversationId);

    if (
      session.completedTurnIds.has(request.turnId) ||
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
    const { reply, decisionProposal } = parseRemanenciaHotelModelOutput(rawModelText, {
      conversationId: request.conversationId,
      turnId: request.turnId,
    });

    session.completedTurnIds.add(request.turnId);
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
