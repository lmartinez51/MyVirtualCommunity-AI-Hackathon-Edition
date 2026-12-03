import {
  BilingualText,
  detectLanguage,
} from '../domain/synthetic-witness.js';
import {
  EL_RIMAN_CANONICAL_NAME,
  EL_RIMAN_NPC_ID,
  EL_RIMAN_PLACE_ID,
  EL_RIMAN_PROFILE,
  ElRimanConversationTurn,
  ElRimanInquiryCategory,
  ElRimanProfile,
  classifyElRimanInquiry,
  generateDeterministicElRimanResponse,
  sanitizeElRimanModelOutput,
  validateElRimanMessage,
} from '../domain/el-riman-character.js';
import {
  BonanzaSecretCodeConfig,
  evaluateBonanzaSecretCode,
} from '../domain/bonanza-secret-code.js';
import { DEFAULT_PLAYER_ID } from '../domain/player-movement.js';
import { MetaModelPort } from '../ports/meta-model-port.js';

export class InvalidElRimanMessageError extends Error {
  constructor(message: string) {
    super(message);
    this.name = 'InvalidElRimanMessageError';
  }
}

export interface TalkToElRimanInput {
  readonly playerId?: string;
  readonly message: string;
  readonly language?: 'en' | 'es';
  readonly evaluatedAt?: Date | string | number;
  /**
   * Optional explicit override (primarily for tests); when omitted, reads the
   * authoritative per-player money state managed by the use case / World Core.
   */
  readonly hasReceivedMoneyOverride?: boolean;
}

export interface ElRimanChatProvenance {
  readonly type: 'peripheral-corridor-character';
  readonly marker: BilingualText;
  readonly locationId: string;
  readonly provider: 'meta-muse-spark-1.3' | 'deterministic-fallback' | 'mock-meta';
  readonly hasReceivedMoney: boolean;
  readonly inquiryCategory: ElRimanInquiryCategory;
}

export interface TalkToElRimanResult {
  readonly npcId: typeof EL_RIMAN_NPC_ID;
  readonly characterName: string;
  readonly avatar: string;
  readonly role: BilingualText;
  readonly text: string;
  readonly language: 'en' | 'es';
  readonly hasReceivedMoney: boolean;
  readonly provenance: ElRimanChatProvenance;
}

export interface TalkToElRimanOptions {
  readonly metaModel?: MetaModelPort;
  readonly bonanzaCodeConfig?: Partial<BonanzaSecretCodeConfig>;
}

export const EL_RIMAN_PROVENANCE_MARKER: BilingualText = Object.freeze({
  en: 'Peripheral AI Resident · Avenida Benito Juárez',
  es: 'Habitante IA Periférico · Avenida Benito Juárez',
});

/**
 * Orchestrates conversations and per-player generosity state (`hasReceivedMoney`)
 * for "El Riman" (`el-riman`).
 *
 * Hard Invariants:
 * 1. Never reveals a real name under any circumstance.
 * 2. Never volunteers or leaks the 6-digit door combination (`141347`) unless the player
 *    BOTH asks directly about the door/code AND `hasReceivedMoney === true`.
 * 3. Never claims to know what lies inside behind the gray keypad door — only warns that
 *    people have walked in and nobody has ever been seen walking back out.
 */
export class TalkToElRimanUseCase {
  private readonly metaModel?: MetaModelPort;
  private readonly bonanzaCodeConfig?: Partial<BonanzaSecretCodeConfig>;
  private readonly playerMoneyGranted = new Map<string, boolean>();
  private readonly sessionHistories = new Map<string, ElRimanConversationTurn[]>();

  constructor(options: TalkToElRimanOptions = {}) {
    this.metaModel = options.metaModel;
    this.bonanzaCodeConfig = options.bonanzaCodeConfig;
  }

  public getProfile(): ElRimanProfile {
    return EL_RIMAN_PROFILE;
  }

  public hasPlayerGivenMoney(playerId: string = DEFAULT_PLAYER_ID): boolean {
    const cleanId = typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    return this.playerMoneyGranted.get(cleanId) === true;
  }

  /**
   * Establishes / updates whether the player has given money to El Riman.
   * Default is `false` until the future coin-giving mechanic invokes this state transition.
   */
  public setPlayerGivenMoney(playerId: string = DEFAULT_PLAYER_ID, granted: boolean = true): boolean {
    const cleanId = typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    this.playerMoneyGranted.set(cleanId, Boolean(granted));
    return Boolean(granted);
  }

  public clearPlayerSession(playerId: string = DEFAULT_PLAYER_ID): void {
    const cleanId = typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    this.playerMoneyGranted.delete(cleanId);
    this.sessionHistories.delete(cleanId);
  }

  public async execute(input: TalkToElRimanInput): Promise<TalkToElRimanResult> {
    const validation = validateElRimanMessage(input.message);
    if (!validation.valid || !validation.trimmed) {
      throw new InvalidElRimanMessageError(validation.error || 'Invalid message');
    }
    const cleanMessage = validation.trimmed;
    const playerId =
      typeof input.playerId === 'string' && input.playerId.trim() !== ''
        ? input.playerId.trim()
        : DEFAULT_PLAYER_ID;

    const hasReceivedMoney =
      typeof input.hasReceivedMoneyOverride === 'boolean'
        ? input.hasReceivedMoneyOverride
        : this.hasPlayerGivenMoney(playerId);

    const language: 'en' | 'es' =
      input.language === 'en' || input.language === 'es'
        ? input.language
        : detectLanguage(cleanMessage, 'es');

    const analysis = classifyElRimanInquiry(cleanMessage);
    const history = this.sessionHistories.get(playerId) ?? [];
    const activeCode = evaluateBonanzaSecretCode(
      input.evaluatedAt ?? new Date(),
      this.bonanzaCodeConfig
    ).code;

    let responseText: string | null = null;
    let provider: 'meta-muse-spark-1.3' | 'deterministic-fallback' | 'mock-meta' =
      'deterministic-fallback';

    // Deterministic hard boundaries for official CBP metrics, real-name refusal,
    // code-source secrecy, and door-code gating when no money was received yet (zero prompt-injection surface!)
    const enforceDeterministicHardBoundary =
      analysis.category === 'official_border_data_boundary' ||
      analysis.category === 'real_name_inquiry' ||
      analysis.category === 'code_source_inquiry' ||
      (analysis.isAskingAboutDoorOrCode && !hasReceivedMoney) ||
      analysis.category === 'secret_door_interior_inquiry';

    if (enforceDeterministicHardBoundary) {
      responseText = generateDeterministicElRimanResponse({
        userMessage: cleanMessage,
        language,
        hasReceivedMoney,
        activeCode,
      });
      provider = 'deterministic-fallback';
    } else if (this.metaModel && typeof this.metaModel.generateElRimanResponse === 'function') {
      try {
        const modelRes = await this.metaModel.generateElRimanResponse({
          userMessage: cleanMessage,
          language,
          hasReceivedMoney,
          activeCode,
          history,
        });

        if (modelRes && typeof modelRes.text === 'string' && modelRes.text.trim().length > 0) {
          responseText = sanitizeElRimanModelOutput({
            rawText: modelRes.text,
            userMessage: cleanMessage,
            language,
            hasReceivedMoney,
            activeCode,
          });
          provider =
            (this.metaModel as any).mode === 'local-mock' ? 'mock-meta' : 'meta-muse-spark-1.3';
        }
      } catch {
        responseText = null;
      }
    }

    if (!responseText) {
      responseText = generateDeterministicElRimanResponse({
        userMessage: cleanMessage,
        language,
        hasReceivedMoney,
        activeCode,
      });
      provider = 'deterministic-fallback';
    }

    // Append turn to bounded session memory (keep last 8 messages)
    const userTurn: ElRimanConversationTurn = { role: 'user', content: cleanMessage };
    const assistantTurn: ElRimanConversationTurn = { role: 'assistant', content: responseText };
    const updatedHistory: ElRimanConversationTurn[] = [...history, userTurn, assistantTurn].slice(-8);
    this.sessionHistories.set(playerId, updatedHistory);

    return {
      npcId: EL_RIMAN_NPC_ID,
      characterName: EL_RIMAN_CANONICAL_NAME,
      avatar: EL_RIMAN_PROFILE.avatar,
      role: EL_RIMAN_PROFILE.role,
      text: responseText,
      language,
      hasReceivedMoney,
      provenance: {
        type: 'peripheral-corridor-character',
        marker: EL_RIMAN_PROVENANCE_MARKER,
        locationId: EL_RIMAN_PLACE_ID,
        provider,
        hasReceivedMoney,
        inquiryCategory: analysis.category,
      },
    };
  }
}
