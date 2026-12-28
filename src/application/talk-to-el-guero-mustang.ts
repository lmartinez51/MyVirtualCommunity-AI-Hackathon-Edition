import {
  BilingualText,
  detectLanguage,
} from '../domain/synthetic-witness.js';
import {
  EL_GUERO_MUSTANG_CANONICAL_NAME,
  EL_GUERO_MUSTANG_INTERACTION_ENABLED,
  EL_GUERO_MUSTANG_NPC_ID,
  EL_GUERO_MUSTANG_PLACE_ID,
  EL_GUERO_MUSTANG_PROFILE,
  EL_GUERO_MUSTANG_SYSTEM_PROMPT,
  ElGueroMustangConversationTurn,
  ElGueroMustangInquiryCategory,
  ElGueroMustangProfile,
  classifyElGueroMustangInquiry,
  generateDeterministicElGueroMustangResponse,
  validateElGueroMustangMessage,
} from '../domain/el-guero-mustang-character.js';
import { DEFAULT_PLAYER_ID } from '../domain/player-movement.js';
import { MetaModelPort } from '../ports/meta-model-port.js';

export class InvalidElGueroMustangMessageError extends Error {
  constructor(message: string) {
    super(message);
    this.name = 'InvalidElGueroMustangMessageError';
  }
}

export class ElGueroMustangInteractionDisabledError extends Error {
  constructor(message: string = 'El Güero Mustang interaction is currently disabled.') {
    super(message);
    this.name = 'ElGueroMustangInteractionDisabledError';
  }
}

export interface TalkToElGueroMustangInput {
  readonly playerId?: string;
  readonly message: string;
  readonly language?: 'en' | 'es';
  readonly presencePhase?: string;
  readonly allowWhenDisabledForTest?: boolean;
}

export interface ElGueroMustangChatProvenance {
  readonly type: 'peripheral-corridor-character';
  readonly marker: BilingualText;
  readonly locationId: string;
  readonly provider: 'meta-muse-spark-1.3' | 'deterministic-fallback' | 'mock-meta';
  readonly inquiryCategory: ElGueroMustangInquiryCategory;
}

export interface TalkToElGueroMustangResult {
  readonly npcId: typeof EL_GUERO_MUSTANG_NPC_ID;
  readonly characterName: string;
  readonly avatar: string;
  readonly role: BilingualText;
  readonly text: string;
  readonly language: 'en' | 'es';
  readonly provenance: ElGueroMustangChatProvenance;
}

export interface TalkToElGueroMustangOptions {
  readonly metaModel?: MetaModelPort;
}

export const EL_GUERO_MUSTANG_PROVENANCE_MARKER: BilingualText = Object.freeze({
  en: 'Peripheral AI Resident · Avenida Benito Juárez',
  es: 'Habitante IA Periférico · Avenida Benito Juárez',
});

export class TalkToElGueroMustangUseCase {
  private readonly metaModel?: MetaModelPort;
  private readonly sessionHistories = new Map<string, ElGueroMustangConversationTurn[]>();

  constructor(options: TalkToElGueroMustangOptions = {}) {
    this.metaModel = options.metaModel;
  }

  public getProfile(): ElGueroMustangProfile {
    return EL_GUERO_MUSTANG_PROFILE;
  }

  public async execute(input: TalkToElGueroMustangInput): Promise<TalkToElGueroMustangResult> {
    if (!EL_GUERO_MUSTANG_INTERACTION_ENABLED && !input.allowWhenDisabledForTest) {
      throw new ElGueroMustangInteractionDisabledError();
    }

    const validation = validateElGueroMustangMessage(input.message);
    if (!validation.valid || !validation.trimmed) {
      throw new InvalidElGueroMustangMessageError(validation.error || 'Invalid message');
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

    const inquiryCategory = classifyElGueroMustangInquiry(cleanMessage);
    const history = this.sessionHistories.get(playerId) ?? [];

    let responseText: string | null = null;
    let provider: 'meta-muse-spark-1.3' | 'deterministic-fallback' | 'mock-meta' =
      'deterministic-fallback';

    const simpleCompletion = (this.metaModel as any)?.generateSimpleCompletion;
    if (this.metaModel && typeof simpleCompletion === 'function') {
      try {
        const recentTranscript = history
          .slice(-4)
          .map((t) => `${t.role === 'user' ? 'Jugador' : 'El Güero Mustang'}: ${t.content}`)
          .join('\n');
        const userPrompt = [
          `Idioma de acotaciones: ${language === 'es' ? 'Español' : 'English'}.`,
          `Fase actual: ${input.presencePhase ?? 'juarez_northbound_street'}.`,
          recentTranscript ? `Historial reciente:\n${recentTranscript}` : '',
          `Mensaje del jugador: "${cleanMessage}"`,
          'Responde SOLO con sonidos de motor/claxon de Mustang y una acotación breve entre asteriscos.',
        ]
          .filter(Boolean)
          .join('\n');

        const raw = await simpleCompletion.call(
          this.metaModel,
          userPrompt,
          EL_GUERO_MUSTANG_SYSTEM_PROMPT
        );
        if (typeof raw === 'string' && raw.trim().length > 0 && raw.trim().length < 400) {
          responseText = raw.trim();
          provider =
            (this.metaModel as any).mode === 'local-mock' ? 'mock-meta' : 'meta-muse-spark-1.3';
        }
      } catch {
        responseText = null;
      }
    }

    if (!responseText) {
      responseText = generateDeterministicElGueroMustangResponse({
        userMessage: cleanMessage,
        language,
      });
      provider = 'deterministic-fallback';
    }

    const updatedHistory: ElGueroMustangConversationTurn[] = [
      ...history,
      { role: 'user' as const, content: cleanMessage },
      { role: 'assistant' as const, content: responseText },
    ].slice(-8);
    this.sessionHistories.set(playerId, updatedHistory);

    return {
      npcId: EL_GUERO_MUSTANG_NPC_ID,
      characterName: EL_GUERO_MUSTANG_CANONICAL_NAME,
      avatar: EL_GUERO_MUSTANG_PROFILE.avatar,
      role: EL_GUERO_MUSTANG_PROFILE.role,
      text: responseText,
      language,
      provenance: {
        type: 'peripheral-corridor-character',
        marker: EL_GUERO_MUSTANG_PROVENANCE_MARKER,
        locationId: EL_GUERO_MUSTANG_PLACE_ID,
        provider,
        inquiryCategory,
      },
    };
  }
}
