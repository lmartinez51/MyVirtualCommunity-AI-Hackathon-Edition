import {
  BilingualText,
  detectLanguage,
} from '../domain/synthetic-witness.js';
import {
  EL_SENOR_CANONICAL_NAME,
  EL_SENOR_NPC_ID,
  EL_SENOR_PLACE_ID,
  EL_SENOR_PROFILE,
  ElSenorConversationTurn,
  ElSenorInquiryCategory,
  ElSenorProfile,
  classifyElSenorInquiry,
  deriveElSenorNightKey,
  generateDeterministicElSenorResponse,
  validateElSenorMessage,
} from '../domain/el-senor-de-los-suelos-character.js';
import { DEFAULT_PLAYER_ID } from '../domain/player-movement.js';

export class InvalidElSenorMessageError extends Error {
  constructor(message: string) {
    super(message);
    this.name = 'InvalidElSenorMessageError';
  }
}

export interface TalkToElSenorInput {
  readonly playerId?: string;
  readonly message: string;
  readonly language?: 'en' | 'es';
  readonly evaluatedAt?: Date | string | number;
  /**
   * Night key (YYYY-MM-DD) the payment lookup belongs to. When omitted it is
   * derived from `evaluatedAt` (or now) via deriveElSenorNightKey.
   */
  readonly nightDate?: string;
  /**
   * Optional explicit override (primarily for tests and for the server chat
   * endpoint, which reads the authoritative per-player pay state from the
   * world state before calling the use case); when omitted, reads the
   * per-player, per-night pay state managed by this use case.
   */
  readonly hasPaidSenorOverride?: boolean;
  /**
   * True inside the last-call window (wait >= 270 s). The server computes it
   * from the world state and passes it in; defaults to false.
   */
  readonly isLastCallWindow?: boolean;
}

export interface ElSenorChatProvenance {
  readonly type: 'peripheral-sewer-character';
  readonly marker: BilingualText;
  readonly locationId: string;
  readonly provider: 'deterministic-fallback';
  readonly hasPaidSenor: boolean;
  readonly isLastCallWindow: boolean;
  readonly inquiryCategory: ElSenorInquiryCategory;
}

export interface TalkToElSenorResult {
  readonly npcId: typeof EL_SENOR_NPC_ID;
  readonly characterName: string;
  readonly avatar: string;
  readonly role: BilingualText;
  readonly text: string;
  readonly language: 'en' | 'es';
  readonly hasPaidSenor: boolean;
  readonly isLastCallWindow: boolean;
  readonly provenance: ElSenorChatProvenance;
}

export const EL_SENOR_PROVENANCE_MARKER: BilingualText = Object.freeze({
  en: 'AI Tunnel Keeper · 1958 Sewer',
  es: 'Guardián IA del Túnel · Alcantarillado 1958',
});

/**
 * Orchestrates conversations and per-player, per-night payment state
 * (`hasPaidSenor`) for "El Señor de Los Suelos" (`el-senor-de-los-suelos`).
 *
 * DETERMINISTIC CHAT ONLY — there is deliberately NO MetaModelPort here and
 * no model call anywhere in this file. Dialogue is a closed deterministic
 * set (classifyElSenorInquiry + generateDeterministicElSenorResponse) so the
 * hard invariants below hold by construction, with zero prompt-injection
 * surface. A live model can be plugged in later with the same shape El Riman
 * uses (build prompt messages → generate → sanitizeElSenorModelOutput), but
 * that requires a new MetaModelPort method and is out of scope for this file.
 *
 * Hard Invariants:
 * 1. Never reveals a real name under any circumstance.
 * 2. Never says where he keeps the key — fixed deflection only.
 * 3. There is no code or combination: it is a key, not a code.
 * 4. Never opens the door without payment — "Sin pago no hay puerta."
 * 5. Never expands what BLC stands for (Lorenzo decides the expansion, not
 *    the code) — fixed deflection only.
 * 6. About the tunnel itself, only: "Cruza, no hables, no te detengas."
 * 7. Last call (wait >= 270 s, unpaid): the ONLY answer to ANY message is
 *    "Me voy en treinta segundos. Si vienes, paga ahora."
 * 8. Already paid: the ONLY answer to ANY message is "Ya pagaste. Quédate
 *    cerca: cuando termine la espera te llevo a la puerta."
 * 9. Payment buys ONE CROSSING, never the key: HasTunnelKey never changes
 *    and RecordTunnelKeyAcquired is never called from here (Unity-side).
 */
export class TalkToElSenorUseCase {
  private readonly playerPaidNights = new Map<string, Set<string>>();
  private readonly sessionHistories = new Map<string, ElSenorConversationTurn[]>();

  public getProfile(): ElSenorProfile {
    return EL_SENOR_PROFILE;
  }

  public hasPlayerPaid(playerId: string = DEFAULT_PLAYER_ID, nightDate?: string): boolean {
    const cleanId =
      typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    const night = nightDate ?? deriveElSenorNightKey(new Date());
    return this.playerPaidNights.get(cleanId)?.has(night) === true;
  }

  /**
   * Establishes / updates whether the player has paid for one crossing on the
   * given night. Simulated and free (there is no currency). Default night is
   * tonight, derived from the current time. A payment buys ONE CROSSING, never
   * the key.
   */
  public setPlayerHasPaid(
    playerId: string = DEFAULT_PLAYER_ID,
    nightDate?: string,
    granted: boolean = true
  ): boolean {
    const cleanId =
      typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    const night = nightDate ?? deriveElSenorNightKey(new Date());
    let nights = this.playerPaidNights.get(cleanId);
    if (!nights) {
      nights = new Set<string>();
      this.playerPaidNights.set(cleanId, nights);
    }
    if (granted) {
      nights.add(night);
    } else {
      nights.delete(night);
    }
    return Boolean(granted);
  }

  public clearPlayerSession(playerId: string = DEFAULT_PLAYER_ID): void {
    const cleanId =
      typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    this.playerPaidNights.delete(cleanId);
    this.sessionHistories.delete(cleanId);
  }

  public async execute(input: TalkToElSenorInput): Promise<TalkToElSenorResult> {
    const validation = validateElSenorMessage(input.message);
    if (!validation.valid || !validation.trimmed) {
      throw new InvalidElSenorMessageError(validation.error || 'Invalid message');
    }
    const cleanMessage = validation.trimmed;
    const playerId =
      typeof input.playerId === 'string' && input.playerId.trim() !== ''
        ? input.playerId.trim()
        : DEFAULT_PLAYER_ID;

    const nightDate =
      typeof input.nightDate === 'string' && input.nightDate.trim() !== ''
        ? input.nightDate.trim()
        : deriveElSenorNightKey(input.evaluatedAt ?? new Date());

    const hasPaidSenor =
      typeof input.hasPaidSenorOverride === 'boolean'
        ? input.hasPaidSenorOverride
        : this.hasPlayerPaid(playerId, nightDate);

    const isLastCallWindow = input.isLastCallWindow === true;

    const language: 'en' | 'es' =
      input.language === 'en' || input.language === 'es'
        ? input.language
        : detectLanguage(cleanMessage, 'es');

    const analysis = classifyElSenorInquiry(cleanMessage);
    const history = this.sessionHistories.get(playerId) ?? [];

    // Deterministic-only: the closed response set enforces every hard
    // invariant by construction. (A future live model would be called here
    // and its output passed through sanitizeElSenorModelOutput first.)
    const responseText = generateDeterministicElSenorResponse({
      userMessage: cleanMessage,
      language,
      hasPaidSenor,
      isLastCallWindow,
    });
    const provider: 'deterministic-fallback' = 'deterministic-fallback';

    // Append turn to bounded session memory (keep last 8 messages). The
    // history is not consumed by the deterministic responses; it is kept in
    // the same shape as El Riman's so a future model plug-in can use it.
    const userTurn: ElSenorConversationTurn = { role: 'user', content: cleanMessage };
    const assistantTurn: ElSenorConversationTurn = { role: 'assistant', content: responseText };
    const updatedHistory: ElSenorConversationTurn[] = [...history, userTurn, assistantTurn].slice(-8);
    this.sessionHistories.set(playerId, updatedHistory);

    return {
      npcId: EL_SENOR_NPC_ID,
      characterName: EL_SENOR_CANONICAL_NAME,
      avatar: EL_SENOR_PROFILE.avatar,
      role: EL_SENOR_PROFILE.role,
      text: responseText,
      language,
      hasPaidSenor,
      isLastCallWindow,
      provenance: {
        type: 'peripheral-sewer-character',
        marker: EL_SENOR_PROVENANCE_MARKER,
        locationId: EL_SENOR_PLACE_ID,
        provider,
        hasPaidSenor,
        isLastCallWindow,
        inquiryCategory: analysis.category,
      },
    };
  }
}
