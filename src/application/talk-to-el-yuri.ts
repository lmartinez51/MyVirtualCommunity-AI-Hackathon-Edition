import {
  BilingualText,
  detectLanguage,
} from '../domain/synthetic-witness.js';
import {
  EL_YURI_CANONICAL_NAME,
  EL_YURI_COTTON_CANDY_PRICE_MXN,
  EL_YURI_MAX_POLE_STOCK,
  EL_YURI_NPC_ID,
  EL_YURI_PLACE_ID,
  EL_YURI_PROFILE,
  EL_YURI_SYSTEM_PROMPT,
  ElYuriConversationTurn,
  ElYuriInquiryCategory,
  ElYuriProfile,
  classifyElYuriInquiry,
  generateDeterministicElYuriResponse,
  validateElYuriMessage,
} from '../domain/el-yuri-character.js';
import { DEFAULT_PLAYER_ID } from '../domain/player-movement.js';
import { MetaModelPort } from '../ports/meta-model-port.js';

export class InvalidElYuriMessageError extends Error {
  constructor(message: string) {
    super(message);
    this.name = 'InvalidElYuriMessageError';
  }
}

export interface TalkToElYuriInput {
  readonly playerId?: string;
  readonly message: string;
  readonly language?: 'en' | 'es';
  readonly presencePhase?: string;
}

export interface ElYuriChatProvenance {
  readonly type: 'peripheral-corridor-character';
  readonly marker: BilingualText;
  readonly locationId: string;
  readonly provider: 'meta-muse-spark-1.3' | 'deterministic-fallback' | 'mock-meta';
  readonly cottonCandyPricePesos: number;
  readonly cottonCandiesRemaining: number;
  readonly cottonCandiesBoughtByPlayer: number;
  readonly inquiryCategory: ElYuriInquiryCategory;
}

export interface TalkToElYuriResult {
  readonly npcId: typeof EL_YURI_NPC_ID;
  readonly characterName: string;
  readonly avatar: string;
  readonly role: BilingualText;
  readonly text: string;
  readonly language: 'en' | 'es';
  readonly cottonCandyPricePesos: number;
  readonly cottonCandiesRemaining: number;
  readonly cottonCandiesBoughtByPlayer: number;
  readonly provenance: ElYuriChatProvenance;
}

export interface TalkToElYuriOptions {
  readonly metaModel?: MetaModelPort;
}

export const EL_YURI_PROVENANCE_MARKER: BilingualText = Object.freeze({
  en: 'Peripheral AI Resident · Avenida Benito Juárez',
  es: 'Habitante IA Periférico · Avenida Benito Juárez',
});

export class TalkToElYuriUseCase {
  private readonly metaModel?: MetaModelPort;
  private readonly playerPurchases = new Map<string, number>();
  private readonly sessionHistories = new Map<string, ElYuriConversationTurn[]>();

  constructor(options: TalkToElYuriOptions = {}) {
    this.metaModel = options.metaModel;
  }

  public getProfile(): ElYuriProfile {
    return EL_YURI_PROFILE;
  }

  public getPlayerBoughtCount(playerId: string = DEFAULT_PLAYER_ID): number {
    const cleanId = typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    return this.playerPurchases.get(cleanId) ?? 0;
  }

  public getRemainingStock(playerId: string = DEFAULT_PLAYER_ID): number {
    return Math.max(0, EL_YURI_MAX_POLE_STOCK - this.getPlayerBoughtCount(playerId));
  }

  public recordPurchase(playerId: string = DEFAULT_PLAYER_ID): {
    readonly purchased: boolean;
    readonly cottonCandyPricePesos: number;
    readonly cottonCandiesBoughtByPlayer: number;
    readonly cottonCandiesRemaining: number;
  } {
    const cleanId = typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    const current = this.playerPurchases.get(cleanId) ?? 0;
    if (current >= EL_YURI_MAX_POLE_STOCK) {
      return {
        purchased: false,
        cottonCandyPricePesos: EL_YURI_COTTON_CANDY_PRICE_MXN,
        cottonCandiesBoughtByPlayer: current,
        cottonCandiesRemaining: 0,
      };
    }
    const next = current + 1;
    this.playerPurchases.set(cleanId, next);
    return {
      purchased: true,
      cottonCandyPricePesos: EL_YURI_COTTON_CANDY_PRICE_MXN,
      cottonCandiesBoughtByPlayer: next,
      cottonCandiesRemaining: Math.max(0, EL_YURI_MAX_POLE_STOCK - next),
    };
  }

  public async execute(input: TalkToElYuriInput): Promise<TalkToElYuriResult> {
    const validation = validateElYuriMessage(input.message);
    if (!validation.valid || !validation.trimmed) {
      throw new InvalidElYuriMessageError(validation.error || 'Invalid message');
    }
    const cleanMessage = validation.trimmed;
    const playerId =
      typeof input.playerId === 'string' && input.playerId.trim() !== ''
        ? input.playerId.trim()
        : DEFAULT_PLAYER_ID;
    const language: 'en' | 'es' =
      input.language === 'en' || input.language === 'es'
        ? input.language
        : detectLanguage(cleanMessage, 'es');

    const bought = this.getPlayerBoughtCount(playerId);
    const remaining = Math.max(0, EL_YURI_MAX_POLE_STOCK - bought);
    const inquiryCategory = classifyElYuriInquiry(cleanMessage);
    const history = this.sessionHistories.get(playerId) ?? [];

    let responseText: string | null = null;
    let provider: 'meta-muse-spark-1.3' | 'deterministic-fallback' | 'mock-meta' =
      'deterministic-fallback';

    const simpleCompletion = (this.metaModel as any)?.generateSimpleCompletion;
    if (this.metaModel && typeof simpleCompletion === 'function') {
      try {
        const recentTranscript = history
          .slice(-6)
          .map((t) => `${t.role === 'user' ? 'Jugador' : 'El Yuri'}: ${t.content}`)
          .join('\n');
        const userPrompt = [
          `Idioma de respuesta: ${language === 'es' ? 'Español mexicano coloquial de Ciudad Juárez' : 'Casual border English with light Mexican flavor'}.`,
          `Estado actual: fase=${input.presencePhase ?? 'en_ruta'}, precio=$${EL_YURI_COTTON_CANDY_PRICE_MXN} MXN, algodones_restantes=${remaining}, comprados_por_este_jugador=${bought}.`,
          recentTranscript ? `Historial reciente:\n${recentTranscript}` : '',
          `Mensaje del jugador: "${cleanMessage}"`,
          'Responde como El Yuri en 2 a 4 oraciones cortas, sin comillas ni prefijo de nombre.',
        ]
          .filter(Boolean)
          .join('\n');

        const raw = await simpleCompletion.call(this.metaModel, userPrompt, EL_YURI_SYSTEM_PROMPT);
        if (typeof raw === 'string' && raw.trim().length > 0 && raw.trim().length < 700) {
          responseText = raw.trim();
          provider =
            (this.metaModel as any).mode === 'local-mock' ? 'mock-meta' : 'meta-muse-spark-1.3';
        }
      } catch {
        responseText = null;
      }
    }

    if (!responseText) {
      responseText = generateDeterministicElYuriResponse({
        userMessage: cleanMessage,
        language,
        cottonCandiesRemaining: remaining,
        cottonCandiesBoughtByPlayer: bought,
      });
      provider = 'deterministic-fallback';
    }

    const updatedHistory: ElYuriConversationTurn[] = [
      ...history,
      { role: 'user' as const, content: cleanMessage },
      { role: 'assistant' as const, content: responseText },
    ].slice(-8);
    this.sessionHistories.set(playerId, updatedHistory);

    return {
      npcId: EL_YURI_NPC_ID,
      characterName: EL_YURI_CANONICAL_NAME,
      avatar: EL_YURI_PROFILE.avatar,
      role: EL_YURI_PROFILE.role,
      text: responseText,
      language,
      cottonCandyPricePesos: EL_YURI_COTTON_CANDY_PRICE_MXN,
      cottonCandiesRemaining: remaining,
      cottonCandiesBoughtByPlayer: bought,
      provenance: {
        type: 'peripheral-corridor-character',
        marker: EL_YURI_PROVENANCE_MARKER,
        locationId: EL_YURI_PLACE_ID,
        provider,
        cottonCandyPricePesos: EL_YURI_COTTON_CANDY_PRICE_MXN,
        cottonCandiesRemaining: remaining,
        cottonCandiesBoughtByPlayer: bought,
        inquiryCategory,
      },
    };
  }
}
