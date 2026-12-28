import { createReadStream, existsSync, readFileSync, statSync } from 'node:fs';
import { createServer, IncomingMessage, ServerResponse } from 'node:http';
import { extname, resolve } from 'node:path';
import { InMemoryWorldCoreAdapter } from '../adapters/in-memory-world-core-adapter.js';
import { MetaModelApiAdapter } from '../adapters/meta-model-api-adapter.js';
import { MockMetaModelAdapter } from '../adapters/mock-meta-model-adapter.js';
import {
  RemoteWorldCoreAdapter,
  WorldCoreConnectionError,
  WorldCoreTimeoutError,
  WorldCoreHttpError,
  WorldCoreResponseValidationError,
} from '../adapters/remote-world-core-adapter.js';
import {
  AnswerBusinessHoursQueryUseCase,
  BusinessNotFoundError,
  InvalidEvaluationTimeError,
  InvalidQueryError,
} from '../application/answer-business-hours-query.js';
import { AppConfig, loadConfig, maskApiKey } from '../config/index.js';
import { InvalidBusinessIdError, parseBusinessId } from '../domain/business-id.js';
import { PASO_DEL_NORTE_CORRIDOR } from '../domain/spatial-corridor.js';
import { CbpBorderWaitTimeAdapter } from '../adapters/cbp-border-wait-time-adapter.js';
import { LocalArchMediaAdapter } from '../adapters/local-arch-media-adapter.js';
import { OpenMeteoWeatherAdapter } from '../adapters/open-meteo-weather-adapter.js';
import { PublicExchangeRateAdapter } from '../adapters/public-exchange-rate-adapter.js';
import { GetBorderWaitTimesUseCase } from '../application/get-border-wait-times.js';
import {
  InvalidWitnessMessageError,
  TalkToSyntheticWitnessUseCase,
  UnknownWitnessError,
} from '../application/talk-to-synthetic-witness.js';
import {
  InvalidElRimanMessageError,
  TalkToElRimanUseCase,
} from '../application/talk-to-el-riman.js';
import {
  InvalidElSenorMessageError,
  TalkToElSenorUseCase,
} from '../application/talk-to-el-senor-de-los-suelos.js';
import {
  InvalidElYuriMessageError,
  TalkToElYuriUseCase,
} from '../application/talk-to-el-yuri.js';
import {
  ElGueroMustangInteractionDisabledError,
  InvalidElGueroMustangMessageError,
  TalkToElGueroMustangUseCase,
} from '../application/talk-to-el-guero-mustang.js';
import {
  DuplicateRemanenciaHotelTurnError,
  RemanenciaHotelProviderUnavailableError,
  TalkToRemanenciaHotelUseCase,
} from '../application/talk-to-remanencia-hotel.js';
import {
  InvalidRemanenciaHotelModelOutputError,
  InvalidRemanenciaHotelRequestError,
} from '../domain/remanencia-hotel-entity.js';
import {
  DuplicateRemanenciaLaptopTurnError,
  RemanenciaLaptopProviderUnavailableError,
  TalkToRemanenciaLaptopUseCase,
} from '../application/talk-to-remanencia-laptop.js';
import {
  InvalidRemanenciaLaptopModelOutputError,
  InvalidRemanenciaLaptopRequestError,
} from '../domain/remanencia-laptop-character.js';
import {
  EvaluateSourceEvidenceUseCase,
  SourceEvidenceProviderUnavailableError,
} from '../application/evaluate-source-evidence.js';
import {
  InvalidSourceEvidenceModelOutputError,
  InvalidSourceEvidenceRequestError,
  UnknownSourceEvidenceSourceError,
} from '../domain/source-evidence.js';
import { SourceEvidenceEvaluatorPort } from '../ports/source-evidence-evaluator-port.js';
import { MockSourceEvidenceEvaluatorAdapter } from '../adapters/mock-source-evidence-evaluator-adapter.js';
import { evaluateElRimanWorldState } from '../domain/el-riman-character.js';
import {
  deriveElSenorNightKey,
  evaluateElSenorWorldState,
} from '../domain/el-senor-de-los-suelos-character.js';
import { evaluateElYuriWorldState } from '../domain/el-yuri-character.js';
import { evaluateElGueroMustangWorldState } from '../domain/el-guero-mustang-character.js';
import { evaluateBonanzaSecretCode } from '../domain/bonanza-secret-code.js';
import {
  AskBorderConciergeUseCase,
  InvalidConciergeMessageError,
} from '../application/ask-border-concierge.js';
import {
  BusinessSnapshotUnavailableError,
  InvalidAttendantMessageError,
  TalkToBusinessAttendantUseCase,
  UnknownBusinessAttendantError,
} from '../application/talk-to-business-attendant.js';
import {
  CITIZEN_REPRESENTATIVE_PROFILE,
  ISSUE_CATEGORY_CATALOG,
} from '../domain/citizen-report.js';
import {
  CreateCitizenReportDraftUseCase,
  InvalidImageEvidenceError,
  InvalidReportDescriptionError,
} from '../application/create-citizen-report-draft.js';
import {
  DraftNotFoundError,
  PlayerConfirmationRequiredError,
  SubmitCitizenReportUseCase,
} from '../application/submit-citizen-report.js';
import { GetCitizenReportUseCase } from '../application/get-citizen-report.js';
import {
  validateNpcInteraction,
  InvalidInteractionRequestError,
  WorldCoreCapabilityMissingError,
} from '../application/validate-npc-interaction.js';
import {
  DEFAULT_PLAYER_ID,
  InvalidPlayerMovementInputError,
  UnauthorizedPlayerIdentityError,
} from '../domain/player-movement.js';
import { movePlayer } from '../application/move-player.js';
import {
  isValidBarrierState,
  LaneBarrierId,
  createDefaultBorderLaneBarriers,
} from '../domain/border-lane-barriers.js';
import { ArchMediaPort } from '../ports/arch-media-port.js';
import { BorderCrossingPort } from '../ports/border-crossing-port.js';
import { ExchangeRatePort } from '../ports/exchange-rate-port.js';
import { MetaModelPort } from '../ports/meta-model-port.js';
import { WeatherPort } from '../ports/weather-port.js';
import { WorldCorePort } from '../ports/world-core-port.js';

export interface AssistantServerOptions {
  readonly config?: AppConfig;
  readonly worldCore?: WorldCorePort;
  readonly metaModel?: MetaModelPort;
  readonly borderCrossingPort?: BorderCrossingPort;
  readonly weatherPort?: WeatherPort;
  readonly exchangeRatePort?: ExchangeRatePort;
  readonly archMediaPort?: ArchMediaPort;
  readonly archMediaDir?: string;
  readonly witnessUseCase?: TalkToSyntheticWitnessUseCase;
  readonly elRimanUseCase?: TalkToElRimanUseCase;
  readonly elSenorUseCase?: TalkToElSenorUseCase;
  readonly elYuriUseCase?: TalkToElYuriUseCase;
  readonly elGueroMustangUseCase?: TalkToElGueroMustangUseCase;
  readonly remanenciaHotelUseCase?: TalkToRemanenciaHotelUseCase;
  readonly remanenciaLaptopUseCase?: TalkToRemanenciaLaptopUseCase;
  readonly sourceEvidenceEvaluator?: SourceEvidenceEvaluatorPort;
  readonly evaluateSourceEvidenceUseCase?: EvaluateSourceEvidenceUseCase;
  readonly conciergeUseCase?: AskBorderConciergeUseCase;
  readonly businessAttendantUseCase?: TalkToBusinessAttendantUseCase;
  readonly createDraftUseCase?: CreateCitizenReportDraftUseCase;
  readonly submitReportUseCase?: SubmitCitizenReportUseCase;
  readonly getReportUseCase?: GetCitizenReportUseCase;
  readonly publicDir?: string;
  readonly nowFn?: () => number;
}

export function createAssistantServer(options: AssistantServerOptions = {}) {
  const config = options.config ?? loadConfig();
  const publicDir = options.publicDir ?? resolve(process.cwd(), 'public');
  const nowFn = options.nowFn ?? (() => Date.now());

  let worldCore: WorldCorePort;
  let isExplicitRemoteWorldCore = false;
  if (options.worldCore) {
    worldCore = options.worldCore;
    isExplicitRemoteWorldCore =
      (worldCore as any).mode === 'remote' || worldCore instanceof RemoteWorldCoreAdapter;
  } else if (config.worldCore.isRemote && config.worldCore.baseURL) {
    worldCore = new RemoteWorldCoreAdapter({ baseURL: config.worldCore.baseURL });
    isExplicitRemoteWorldCore = true;
  } else {
    const defaultReportsPath = resolve(process.cwd(), '.runtime', 'citizen-reports.json');
    const inMemoryWorldCore = new InMemoryWorldCoreAdapter({ persistenceFilePath: defaultReportsPath });
    const envSimulatedTime = process.env.WORLD_SIMULATED_TIME?.trim();
    if (envSimulatedTime) {
      const envScaleRaw = process.env.WORLD_TIME_SCALE?.trim();
      const envScale = envScaleRaw ? Number(envScaleRaw) : 1;
      try {
        inMemoryWorldCore.setSimulatedClock({
          simulatedTime: envSimulatedTime,
          timeScale: Number.isFinite(envScale) && envScale >= 0 ? envScale : 1,
          paused: envScale === 0,
        });
      } catch {
        // Ignore invalid optional env simulated clock override and keep real clock
      }
    }
    worldCore = inMemoryWorldCore;
    isExplicitRemoteWorldCore = false;
  }

  let metaModel: MetaModelPort;
  let isExplicitLiveMeta = false;
  if (options.metaModel) {
    metaModel = options.metaModel;
    isExplicitLiveMeta =
      (metaModel as any).mode === 'live-api' || metaModel instanceof MetaModelApiAdapter;
  } else if (config.meta.isConfigured && config.meta.apiKey) {
    metaModel = new MetaModelApiAdapter({ config: config.meta });
    isExplicitLiveMeta = true;
  } else {
    metaModel = new MockMetaModelAdapter({ modelName: `${config.meta.model}-local-mock` });
    isExplicitLiveMeta = false;
  }

  const useCase = new AnswerBusinessHoursQueryUseCase({
    worldCore,
    metaModel,
  });

  const borderCrossingPort: BorderCrossingPort =
    options.borderCrossingPort ?? new CbpBorderWaitTimeAdapter();

  const weatherPort: WeatherPort =
    options.weatherPort ?? new OpenMeteoWeatherAdapter();

  const exchangeRatePort: ExchangeRatePort =
    options.exchangeRatePort ?? new PublicExchangeRateAdapter();

  const archMediaPort: ArchMediaPort =
    options.archMediaPort ?? new LocalArchMediaAdapter({ mediaDir: options.archMediaDir });

  const borderUseCase = new GetBorderWaitTimesUseCase({
    borderCrossingPort,
  });

  const witnessUseCase =
    options.witnessUseCase ??
    new TalkToSyntheticWitnessUseCase({
      metaModel,
    });

  const elRimanUseCase =
    options.elRimanUseCase ??
    new TalkToElRimanUseCase({
      metaModel,
    });

  // El Señor de Los Suelos speaks only through the closed deterministic set:
  // no MetaModelPort is passed (or exists) for him.
  const elSenorUseCase = options.elSenorUseCase ?? new TalkToElSenorUseCase();
  const elYuriUseCase = options.elYuriUseCase ?? new TalkToElYuriUseCase({ metaModel });
  const elGueroMustangUseCase =
    options.elGueroMustangUseCase ?? new TalkToElGueroMustangUseCase({ metaModel });

  const remanenciaHotelUseCase =
    options.remanenciaHotelUseCase ??
    new TalkToRemanenciaHotelUseCase({
      metaModel,
    });

  const remanenciaLaptopUseCase =
    options.remanenciaLaptopUseCase ??
    new TalkToRemanenciaLaptopUseCase({
      metaModel,
    });

  const sourceEvidenceEvaluator: SourceEvidenceEvaluatorPort =
    options.sourceEvidenceEvaluator ??
    (metaModel instanceof MetaModelApiAdapter
      ? metaModel
      : new MockSourceEvidenceEvaluatorAdapter());

  const evaluateSourceEvidenceUseCase =
    options.evaluateSourceEvidenceUseCase ??
    new EvaluateSourceEvidenceUseCase({
      evaluator: sourceEvidenceEvaluator,
    });

  const conciergeUseCase =
    options.conciergeUseCase ??
    new AskBorderConciergeUseCase({
      getBorderWaitTimesUseCase: borderUseCase,
      metaModel,
    });

  const businessAttendantUseCase =
    options.businessAttendantUseCase ??
    new TalkToBusinessAttendantUseCase({
      worldCore,
      metaModel,
    });

  const createDraftUseCase =
    options.createDraftUseCase ??
    new CreateCitizenReportDraftUseCase({
      metaModel,
    });

  const submitReportUseCase =
    options.submitReportUseCase ??
    new SubmitCitizenReportUseCase({
      worldCore,
    });

  const getReportUseCase =
    options.getReportUseCase ??
    new GetCitizenReportUseCase({
      worldCore,
    });

  // Authoritative Secret Vault / Backrooms Level 1 single-occupant session state
  // When occupied by another player, newcomers see the small real room completely empty ("decoy_empty").
  const SECRET_VAULT_STALE_MS = 20 * 60 * 1000;
  let secretVaultOccupantPlayerId: string | null = null;
  let secretVaultEnteredAtMs: number = 0;

  const pruneStaleSecretVaultOccupant = () => {
    if (secretVaultOccupantPlayerId && Date.now() - secretVaultEnteredAtMs > SECRET_VAULT_STALE_MS) {
      secretVaultOccupantPlayerId = null;
      secretVaultEnteredAtMs = 0;
    }
  };

  const sendJson = (res: ServerResponse, statusCode: number, payload: unknown) => {
    res.statusCode = statusCode;
    res.setHeader('Content-Type', 'application/json; charset=utf-8');
    res.end(JSON.stringify(payload, null, 2));
  };

  const readBody = async (req: IncomingMessage, maxBytes: number = 64 * 1024): Promise<any> => {
    return new Promise((resolveBody, rejectBody) => {
      let body = '';
      req.on('data', (chunk) => {
        body += chunk;
        if (body.length > maxBytes) {
          rejectBody(new Error(`Request body exceeded ${maxBytes} bytes limit`));
        }
      });
      req.on('end', () => {
        if (!body.trim()) {
          resolveBody({});
          return;
        }
        try {
          resolveBody(JSON.parse(body));
        } catch {
          rejectBody(new Error('Invalid JSON in request body'));
        }
      });
      req.on('error', rejectBody);
    });
  };

  const server = createServer(async (req, res) => {
    const method = req.method ?? 'GET';
    const parsedUrl = new URL(req.url ?? '/', `http://${req.headers.host || 'localhost'}`);
    const pathname = parsedUrl.pathname;

    try {
      // 1. Static file serving for browser client
      if (method === 'GET' && !pathname.startsWith('/api/') && pathname !== '/health') {
        const safeRelativePath = pathname === '/' ? 'index.html' : pathname.replace(/^\/+/, '');
        const targetPath = resolve(publicDir, safeRelativePath);

        // Security check: ensure target path is strictly within publicDir and is an existing file
        if (targetPath.startsWith(resolve(publicDir)) && existsSync(targetPath)) {
          try {
            const stat = statSync(targetPath);
            if (stat.isFile()) {
              const ext = extname(targetPath).toLowerCase();
              const mimeMap: Record<string, string> = {
                '.html': 'text/html; charset=utf-8',
                '.css': 'text/css; charset=utf-8',
                '.js': 'application/javascript; charset=utf-8',
                '.json': 'application/json; charset=utf-8',
                '.png': 'image/png',
                '.jpg': 'image/jpeg',
                '.jpeg': 'image/jpeg',
                '.svg': 'image/svg+xml',
                '.ico': 'image/x-icon',
                '.woff': 'font/woff',
                '.woff2': 'font/woff2',
                '.ttf': 'font/ttf',
              };
              const contentType = mimeMap[ext] ?? 'application/octet-stream';
              const content = readFileSync(targetPath);
              res.statusCode = 200;
              res.setHeader('Content-Type', contentType);
              res.setHeader('Content-Length', content.length);
              res.end(content);
              return;
            }
          } catch {
            // Fall through to API or 404
          }
        }
      }

      // 2. Health check
      if (method === 'GET' && pathname === '/health') {
        const worldCoreMode: 'remote' | 'in-memory' = isExplicitRemoteWorldCore ? 'remote' : 'in-memory';
        const metaProvider: 'live-api' | 'local-mock' = isExplicitLiveMeta ? 'live-api' : 'local-mock';

        let reachability: 'connected' | 'disconnected' | 'not-applicable' = 'not-applicable';
        let latencyMs: number | undefined = undefined;

        if (worldCoreMode === 'remote') {
          if (typeof (worldCore as any).probeHealth === 'function') {
            const probeResult = await (worldCore as any).probeHealth(500);
            reachability = probeResult.connected ? 'connected' : 'disconnected';
            latencyMs = probeResult.latencyMs;
          } else {
            // Fallback probe for custom injected WorldCorePort with strict 500ms timeout
            const controller = new AbortController();
            const timeoutHandle = setTimeout(() => controller.abort(), 500);
            const start = performance.now();
            try {
              await Promise.race([
                worldCore.getCurrentWorldTime(),
                new Promise((_, reject) => {
                  controller.signal.addEventListener('abort', () => reject(new Error('timeout')));
                }),
              ]);
              reachability = 'connected';
              latencyMs = Math.round(performance.now() - start);
            } catch {
              reachability = 'disconnected';
              latencyMs = Math.round(performance.now() - start);
            } finally {
              clearTimeout(timeoutHandle);
            }
          }
        } else {
          reachability = 'not-applicable';
        }

        sendJson(res, 200, {
          status: 'ok',
          service: 'MyVirtualCommunity AI Hackathon Assistant',
          metaModelConfigured: config.meta.isConfigured,
          model: config.meta.model,
          metaProvider,
          sourceEvidenceEvaluatorMode: evaluateSourceEvidenceUseCase.getEvaluatorMode(),
          worldCore: {
            mode: worldCoreMode,
            reachability,
            connected: reachability === 'connected',
            ...(latencyMs !== undefined ? { latencyMs } : {}),
          },
          timestamp: new Date().toISOString(),
        });
        return;
      }

      // 3. GET /api/spatial/corridor (Authoritative Spatial Slice definition)
      if (method === 'GET' && pathname === '/api/spatial/corridor') {
        sendJson(res, 200, {
          success: true,
          corridor: PASO_DEL_NORTE_CORRIDOR,
        });
        return;
      }

      // 4. List registered businesses
      if (method === 'GET' && pathname === '/api/businesses') {
        const ids =
          'listBusinessIds' in worldCore &&
          typeof (worldCore as any).listBusinessIds === 'function'
            ? (worldCore as any).listBusinessIds()
            : [];
        const businesses = [];
        for (const id of ids) {
          const schedule = await worldCore.getBusinessSchedule(id);
          if (schedule) {
            businesses.push({
              id: schedule.businessId,
              name: schedule.name,
              timeZone: schedule.timeZone,
              operatingDays: schedule.operatingDays,
              hours: schedule.hours,
              ...(schedule.hoursByDay ? { hoursByDay: schedule.hoursByDay } : {}),
              ...(schedule.is24Hours ? { is24Hours: schedule.is24Hours } : {}),
            });
          }
        }
        sendJson(res, 200, { businesses });
        return;
      }

      // 4. GET /api/businesses/:id/status
      if (method === 'GET' && pathname.startsWith('/api/businesses/') && pathname.endsWith('/status')) {
        const parts = pathname.split('/');
        const rawId = decodeURIComponent(parts[3] ?? '');
        const parseResult = parseBusinessId(rawId);
        if (!parseResult.success) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-business-id', message: parseResult.error },
          });
          return;
        }

        const atParam = parsedUrl.searchParams.get('at');
        const status = await worldCore.getBusinessOperationalStatus(
          parseResult.data,
          atParam ?? undefined
        );

        if (!status) {
          sendJson(res, 404, {
            success: false,
            error: { code: 'business-not-found', message: `Business "${rawId}" not found` },
          });
          return;
        }

        const schedule = await worldCore.getBusinessSchedule(parseResult.data);
        sendJson(res, 200, { success: true, status, schedule: schedule ?? undefined });
        return;
      }

      // 4b. GET /api/world/npcs/activity (Authoritative Roster NPC Activity)
      if (method === 'GET' && (pathname === '/api/world/npcs/activity' || pathname === '/api/npcs/activity')) {
        const atParam = parsedUrl.searchParams.get('at');
        if ('getNpcRosterActivity' in worldCore && typeof worldCore.getNpcRosterActivity === 'function') {
          const rosterActivity = await worldCore.getNpcRosterActivity(atParam ?? undefined);
          sendJson(res, 200, {
            success: true,
            ...rosterActivity,
          });
        } else {
          sendJson(res, 501, {
            success: false,
            error: { code: 'not-supported', message: 'World Core does not implement getNpcRosterActivity' },
          });
        }
        return;
      }

      // 4c. GET /api/world/npcs/:id/activity (Individual NPC Authoritative Activity)
      const npcActivityMatch = pathname.match(/^\/api\/(?:world\/)?npcs\/([a-zA-Z0-9_-]+)\/activity$/);
      if (method === 'GET' && npcActivityMatch && npcActivityMatch[1]) {
        const npcId = npcActivityMatch[1];
        const atParam = parsedUrl.searchParams.get('at');
        if ('getNpcActivity' in worldCore && typeof worldCore.getNpcActivity === 'function') {
          const activity = await worldCore.getNpcActivity(npcId, atParam ?? undefined);
          if (!activity) {
            sendJson(res, 404, {
              success: false,
              error: { code: 'npc-not-found', message: `NPC "${npcId}" not found in authoritative roster.` },
            });
            return;
          }
          sendJson(res, 200, {
            success: true,
            activity,
          });
        } else {
          sendJson(res, 501, {
            success: false,
            error: { code: 'not-supported', message: 'World Core does not implement getNpcActivity' },
          });
        }
        return;
      }

      // 4d. GET /api/world/environment (Authoritative Environmental Lighting & World Time)
      if (
        method === 'GET' &&
        (pathname === '/api/world/environment' ||
          pathname === '/api/environment' ||
          pathname === '/api/world/time' ||
          pathname === '/api/time')
      ) {
        const atParam = parsedUrl.searchParams.get('at');
        if ('getWorldEnvironment' in worldCore && typeof worldCore.getWorldEnvironment === 'function') {
          const envSnapshot = await worldCore.getWorldEnvironment(atParam ?? undefined);
          sendJson(res, 200, {
            success: true,
            ...envSnapshot,
          });
        } else {
          sendJson(res, 501, {
            success: false,
            error: { code: 'not-supported', message: 'World Core does not implement getWorldEnvironment' },
          });
        }
        return;
      }

      // 4d-2. GET/POST /api/world/clock (Dev/Demo Simulated World Clock Control — never alters schedules)
      if (pathname === '/api/world/clock' || pathname === '/api/clock') {
        if (method === 'GET') {
          if (worldCore instanceof InMemoryWorldCoreAdapter) {
            const clockStatus = worldCore.getSimulatedClockStatus();
            sendJson(res, 200, { success: true, clock: clockStatus });
          } else {
            const currentWorldTime = await worldCore.getCurrentWorldTime();
            sendJson(res, 200, {
              success: true,
              clock: { isSimulated: false, currentWorldTime, timeScale: 1, paused: false },
            });
          }
          return;
        }
        if (method === 'POST') {
          if (!(worldCore instanceof InMemoryWorldCoreAdapter)) {
            sendJson(res, 501, {
              success: false,
              error: {
                code: 'not-supported',
                message: 'Simulated World Clock control is only available on in-memory World Core.',
              },
            });
            return;
          }
          const rawBody = await readBody(req);
          if (!rawBody || typeof rawBody !== 'object' || Array.isArray(rawBody)) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'invalid-request', message: 'Request body must be a JSON object.' },
            });
            return;
          }
          const body = rawBody as Record<string, unknown>;
          const simulatedTime =
            body.simulatedTime === null || body.reset === true
              ? null
              : typeof body.simulatedTime === 'string' && body.simulatedTime.trim() !== ''
              ? body.simulatedTime.trim()
              : undefined;
          if (simulatedTime === undefined) {
            sendJson(res, 400, {
              success: false,
              error: {
                code: 'invalid-simulated-time',
                message: 'Provide "simulatedTime" (ISO-8601 string or null) or "reset": true.',
              },
            });
            return;
          }
          const timeScale = typeof body.timeScale === 'number' ? body.timeScale : undefined;
          const paused = typeof body.paused === 'boolean' ? body.paused : undefined;
          try {
            const clockStatus = worldCore.setSimulatedClock({ simulatedTime, timeScale, paused });
            sendJson(res, 200, { success: true, clock: clockStatus });
          } catch (err) {
            sendJson(res, 400, {
              success: false,
              error: {
                code: 'invalid-simulated-time',
                message: err instanceof Error ? err.message : String(err),
              },
            });
          }
          return;
        }
      }

      // 4e. GET /api/world/npcs/movement (Authoritative Roster NPC Waypoint Movement)
      if (method === 'GET' && (pathname === '/api/world/npcs/movement' || pathname === '/api/npcs/movement')) {
        const atParam = parsedUrl.searchParams.get('at');
        if ('getNpcRosterMovement' in worldCore && typeof worldCore.getNpcRosterMovement === 'function') {
          const rosterMovement = await worldCore.getNpcRosterMovement(atParam ?? undefined);
          sendJson(res, 200, {
            success: true,
            ...rosterMovement,
          });
        } else {
          sendJson(res, 501, {
            success: false,
            error: { code: 'not-supported', message: 'World Core does not implement getNpcRosterMovement' },
          });
        }
        return;
      }

      // 4f. GET /api/world/npcs/:id/movement (Individual NPC Authoritative Waypoint Movement)
      const npcMovementMatch = pathname.match(/^\/api\/(?:world\/)?npcs\/([a-zA-Z0-9_-]+)\/movement$/);
      if (method === 'GET' && npcMovementMatch && npcMovementMatch[1]) {
        const npcId = npcMovementMatch[1];
        const atParam = parsedUrl.searchParams.get('at');
        if ('getNpcMovement' in worldCore && typeof worldCore.getNpcMovement === 'function') {
          const movement = await worldCore.getNpcMovement(npcId, atParam ?? undefined);
          if (!movement) {
            sendJson(res, 404, {
              success: false,
              error: { code: 'npc-not-found', message: `NPC "${npcId}" not found in authoritative movement roster.` },
            });
            return;
          }
          sendJson(res, 200, {
            success: true,
            movement,
          });
        } else {
          sendJson(res, 501, {
            success: false,
            error: { code: 'not-supported', message: 'World Core does not implement getNpcMovement' },
          });
        }
        return;
      }

      // 4g. GET /api/world/npcs/interaction-context (Authoritative Roster NPC Interaction Context)
      if (
        method === 'GET' &&
        (pathname === '/api/world/npcs/interaction-context' || pathname === '/api/npcs/interaction-context')
      ) {
        const atParam = parsedUrl.searchParams.get('at');
        if (atParam !== null && Number.isNaN(Date.parse(atParam))) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-evaluation-time', message: `Invalid "at" timestamp: "${atParam}"` },
          });
          return;
        }
        const playerIdParam = parsedUrl.searchParams.get('playerId') ?? undefined;
        const activeNpcParam = parsedUrl.searchParams.get('activePlayerInteractionNpcId') ?? undefined;
        if ('getNpcRosterInteractionContext' in worldCore && typeof worldCore.getNpcRosterInteractionContext === 'function') {
          const rosterContext = await (worldCore.getNpcRosterInteractionContext as any)(
            atParam ?? undefined,
            playerIdParam,
            activeNpcParam
          );
          sendJson(res, 200, {
            success: true,
            ...rosterContext,
          });
        } else {
          sendJson(res, 501, {
            success: false,
            error: { code: 'not-supported', message: 'World Core does not implement getNpcRosterInteractionContext' },
          });
        }
        return;
      }

      // 4h. GET /api/world/npcs/:id/interaction-context (Individual NPC Authoritative Interaction Context)
      const npcInteractionContextMatch = pathname.match(/^\/api\/(?:world\/)?npcs\/([a-zA-Z0-9_-]+)\/interaction-context$/);
      if (method === 'GET' && npcInteractionContextMatch && npcInteractionContextMatch[1]) {
        const npcId = npcInteractionContextMatch[1];
        const atParam = parsedUrl.searchParams.get('at');
        if (atParam !== null && Number.isNaN(Date.parse(atParam))) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-evaluation-time', message: `Invalid "at" timestamp: "${atParam}"` },
          });
          return;
        }
        const playerIdParam = parsedUrl.searchParams.get('playerId') ?? undefined;
        const activeNpcParam = parsedUrl.searchParams.get('activePlayerInteractionNpcId') ?? undefined;
        if ('getNpcInteractionContext' in worldCore && typeof worldCore.getNpcInteractionContext === 'function') {
          const context = await (worldCore.getNpcInteractionContext as any)(
            npcId,
            atParam ?? undefined,
            playerIdParam,
            activeNpcParam
          );
          if (!context) {
            sendJson(res, 404, {
              success: false,
              error: { code: 'npc-not-found', message: `NPC "${npcId}" not found in authoritative interaction roster.` },
            });
            return;
          }
          sendJson(res, 200, {
            success: true,
            context,
            interactionContext: context,
          });
        } else {
          sendJson(res, 501, {
            success: false,
            error: { code: 'not-supported', message: 'World Core does not implement getNpcInteractionContext' },
          });
        }
        return;
      }

      // 4h-2. GET /api/world/npcs/social-awareness (Aggregate Authoritative NPC Social Awareness)
      if (
        method === 'GET' &&
        (pathname === '/api/world/npcs/social-awareness' || pathname === '/api/npcs/social-awareness')
      ) {
        const atParam = parsedUrl.searchParams.get('at');
        if (atParam !== null && Number.isNaN(Date.parse(atParam))) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-evaluation-time', message: `Invalid "at" timestamp: "${atParam}"` },
          });
          return;
        }
        const playerIdParam = parsedUrl.searchParams.get('playerId') ?? undefined;
        if ('getNpcRosterSocialAwareness' in worldCore && typeof worldCore.getNpcRosterSocialAwareness === 'function') {
          const rosterAwareness = await worldCore.getNpcRosterSocialAwareness(playerIdParam, atParam ?? undefined);
          sendJson(res, 200, {
            success: true,
            ...rosterAwareness,
          });
        } else {
          sendJson(res, 501, {
            success: false,
            error: { code: 'not-supported', message: 'World Core does not implement getNpcRosterSocialAwareness' },
          });
        }
        return;
      }

      // 4h-3. GET /api/world/npcs/:id/social-awareness (Individual NPC Authoritative Social Awareness)
      const npcSocialAwarenessMatch = pathname.match(/^\/api\/(?:world\/)?npcs\/([a-zA-Z0-9_-]+)\/social-awareness$/);
      if (method === 'GET' && npcSocialAwarenessMatch && npcSocialAwarenessMatch[1]) {
        const npcId = npcSocialAwarenessMatch[1];
        const atParam = parsedUrl.searchParams.get('at');
        if (atParam !== null && Number.isNaN(Date.parse(atParam))) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-evaluation-time', message: `Invalid "at" timestamp: "${atParam}"` },
          });
          return;
        }
        const playerIdParam = parsedUrl.searchParams.get('playerId') ?? undefined;
        if ('getNpcSocialAwareness' in worldCore && typeof worldCore.getNpcSocialAwareness === 'function') {
          const awareness = await worldCore.getNpcSocialAwareness(npcId, playerIdParam, atParam ?? undefined);
          if (!awareness) {
            sendJson(res, 404, {
              success: false,
              error: { code: 'npc-not-found', message: `NPC "${npcId}" not found in authoritative social awareness roster.` },
            });
            return;
          }
          sendJson(res, 200, {
            success: true,
            awareness,
          });
        } else {
          sendJson(res, 501, {
            success: false,
            error: { code: 'not-supported', message: 'World Core does not implement getNpcSocialAwareness' },
          });
        }
        return;
      }

      // 4h-4. GET /api/world/npcs/social-interactions (Aggregate Autonomous NPC Social Interaction Lifecycle)
      if (
        method === 'GET' &&
        (pathname === '/api/world/npcs/social-interactions' || pathname === '/api/npcs/social-interactions')
      ) {
        const atParam = parsedUrl.searchParams.get('at');
        if (atParam !== null && Number.isNaN(Date.parse(atParam))) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-evaluation-time', message: `Invalid "at" timestamp: "${atParam}"` },
          });
          return;
        }
        const playerIdParam = parsedUrl.searchParams.get('playerId') ?? undefined;
        const activePlayerNpcParam = parsedUrl.searchParams.get('activePlayerInteractionNpcId') ?? undefined;
        if ('getNpcRosterSocialInteractions' in worldCore && typeof worldCore.getNpcRosterSocialInteractions === 'function') {
          try {
            const interactions = await worldCore.getNpcRosterSocialInteractions(
              playerIdParam,
              atParam ?? undefined,
              activePlayerNpcParam
            );
            sendJson(res, 200, {
              success: true,
              ...interactions,
            });
          } catch (err) {
            if (err instanceof WorldCoreHttpError && (err.statusCode === 501 || err.errorCode === 'not-supported')) {
              sendJson(res, 501, {
                success: false,
                error: { code: 'not-supported', message: err.message },
              });
              return;
            }
            throw err;
          }
        } else {
          sendJson(res, 501, {
            success: false,
            error: { code: 'not-supported', message: 'World Core does not implement getNpcRosterSocialInteractions' },
          });
        }
        return;
      }

      // 4h-5. GET /api/world/npcs/:id/social-interaction (Individual NPC Autonomous Social Interaction Participation)
      const npcSocialInteractionMatch = pathname.match(/^\/api\/(?:world\/)?npcs\/([a-zA-Z0-9_-]+)\/social-interaction$/);
      if (method === 'GET' && npcSocialInteractionMatch && npcSocialInteractionMatch[1]) {
        const npcId = npcSocialInteractionMatch[1];
        const atParam = parsedUrl.searchParams.get('at');
        if (atParam !== null && Number.isNaN(Date.parse(atParam))) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-evaluation-time', message: `Invalid "at" timestamp: "${atParam}"` },
          });
          return;
        }
        const playerIdParam = parsedUrl.searchParams.get('playerId') ?? undefined;
        const activePlayerNpcParam = parsedUrl.searchParams.get('activePlayerInteractionNpcId') ?? undefined;
        if ('getNpcSocialInteraction' in worldCore && typeof worldCore.getNpcSocialInteraction === 'function') {
          try {
            const participation = await worldCore.getNpcSocialInteraction(
              npcId,
              playerIdParam,
              atParam ?? undefined,
              activePlayerNpcParam
            );
            if (!participation) {
              sendJson(res, 404, {
                success: false,
                error: { code: 'npc-not-found', message: `NPC "${npcId}" not found in authoritative social interaction roster.` },
              });
              return;
            }
            sendJson(res, 200, {
              success: true,
              interaction: participation,
            });
          } catch (err) {
            if (err instanceof WorldCoreHttpError && (err.statusCode === 501 || err.errorCode === 'not-supported')) {
              sendJson(res, 501, {
                success: false,
                error: { code: 'not-supported', message: err.message },
              });
              return;
            }
            throw err;
          }
        } else {
          sendJson(res, 501, {
            success: false,
            error: { code: 'not-supported', message: 'World Core does not implement getNpcSocialInteraction' },
          });
        }
        return;
      }

      // 4i. POST /api/world/npcs/:id/interact & POST /api/world/interactions/validate (Server-Authoritative Interaction Validation)
      const npcInteractMatch = pathname.match(/^\/api\/(?:world\/)?npcs\/([a-zA-Z0-9_-]+)\/interact$/);
      const isValidateRoute =
        pathname === '/api/world/interactions/validate' || pathname === '/api/interactions/validate';
      if (method === 'POST' && ((npcInteractMatch && npcInteractMatch[1]) || isValidateRoute)) {
        const rawBody = await readBody(req);
        if (!rawBody || typeof rawBody !== 'object' || Array.isArray(rawBody)) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-request', message: 'Request body must be a JSON object' },
          });
          return;
        }

        const body = rawBody as Record<string, unknown>;
        const npcId = npcInteractMatch?.[1] ?? (typeof body.npcId === 'string' ? body.npcId : '');
        const playerId = typeof body.playerId === 'string' ? body.playerId : DEFAULT_PLAYER_ID;
        const intent = body.intent as string | undefined;
        const requestId = typeof body.requestId === 'string' ? body.requestId : null;
        const atParam = parsedUrl.searchParams.get('at');

        if (atParam !== null && Number.isNaN(Date.parse(atParam))) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-evaluation-time', message: `Invalid "at" timestamp: "${atParam}"` },
          });
          return;
        }

        try {
          const decision = await validateNpcInteraction(worldCore, {
            playerId,
            npcId,
            intent,
            requestId,
            evaluatedAt: atParam ?? undefined,
          });

          if (decision.reasonCode === 'player_not_found' || decision.reasonCode === 'npc_not_found') {
            sendJson(res, 404, {
              success: false,
              error: {
                code: decision.reasonCode.replace(/_/g, '-'),
                message: decision.message.en,
              },
              ...decision,
            });
            return;
          }

          sendJson(res, 200, {
            success: true,
            ...decision,
          });
        } catch (err) {
          if (err instanceof InvalidInteractionRequestError) {
            sendJson(res, 400, {
              success: false,
              error: { code: err.code, message: err.message },
            });
            return;
          }
          if (err instanceof WorldCoreCapabilityMissingError) {
            sendJson(res, 501, {
              success: false,
              error: { code: 'not-supported', message: err.message },
            });
            return;
          }
          if (err instanceof WorldCoreHttpError) {
            sendJson(res, err.statusCode, {
              success: false,
              error: { code: err.errorCode ?? 'world-core-error', message: err.message },
            });
            return;
          }
          throw err;
        }
        return;
      }

      // 4i-2. POST /api/world/interactions/end & POST /api/world/npcs/:id/interact/end (Release Player Interaction Movement Suspension)
      const npcEndInteractMatch = pathname.match(/^\/api\/(?:world\/)?npcs\/([a-zA-Z0-9_-]+)\/interact\/end$/);
      if (
        method === 'POST' &&
        (pathname === '/api/world/interactions/end' ||
          pathname === '/api/interactions/end' ||
          Boolean(npcEndInteractMatch))
      ) {
        const atParam = parsedUrl.searchParams.get('at');
        if (atParam !== null && Number.isNaN(Date.parse(atParam))) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-evaluation-time', message: `Invalid "at" timestamp: "${atParam}"` },
          });
          return;
        }

        const rawBody = await readBody(req);
        if (!rawBody || typeof rawBody !== 'object' || Array.isArray(rawBody)) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-request', message: 'Request body must be a JSON object.' },
          });
          return;
        }

        const body = rawBody as Record<string, unknown>;
        const playerId = typeof body.playerId === 'string' ? body.playerId.trim() : DEFAULT_PLAYER_ID;
        const npcId = npcEndInteractMatch?.[1]
          ? npcEndInteractMatch[1]
          : typeof body.npcId === 'string'
          ? body.npcId.trim()
          : undefined;

        if ('releaseNpcMovementFromInteraction' in worldCore && typeof worldCore.releaseNpcMovementFromInteraction === 'function') {
          try {
            const movement = await worldCore.releaseNpcMovementFromInteraction(
              playerId,
              npcId,
              atParam ?? undefined
            );
            sendJson(res, 200, {
              success: true,
              released: true,
              playerId,
              npcId: npcId ?? movement?.npcId ?? null,
              movement,
            });
          } catch (err) {
            if (err instanceof WorldCoreHttpError) {
              sendJson(res, err.statusCode, {
                success: false,
                error: { code: err.errorCode ?? 'world-core-error', message: err.message },
              });
              return;
            }
            throw err;
          }
        } else {
          sendJson(res, 501, {
            success: false,
            error: { code: 'not-supported', message: 'World Core does not implement releaseNpcMovementFromInteraction' },
          });
        }
        return;
      }

      // 4j. GET /api/world/players/:id & POST /api/world/players/:id/movement (Authoritative Player Movement)
      const playerStateMatch = pathname.match(/^\/api\/(?:world\/)?players\/([a-zA-Z0-9_-]+)$/);
      if (method === 'GET' && playerStateMatch && playerStateMatch[1]) {
        const playerId = playerStateMatch[1];
        if (playerId !== DEFAULT_PLAYER_ID) {
          sendJson(res, 403, {
            success: false,
            error: {
              code: 'unauthorized-player-identity',
              message: `Player "${playerId}" is not authorized in this single-player corridor session.`,
            },
          });
          return;
        }
        if ('getPlayerState' in worldCore && typeof worldCore.getPlayerState === 'function') {
          try {
            const player = await worldCore.getPlayerState(playerId);
            if (!player) {
              sendJson(res, 404, {
                success: false,
                error: { code: 'player-not-found', message: `Player "${playerId}" not found in authoritative World Core.` },
              });
              return;
            }
            sendJson(res, 200, {
              success: true,
              player,
            });
          } catch (err) {
            if (err instanceof WorldCoreHttpError) {
              sendJson(res, err.statusCode, {
                success: false,
                error: { code: err.errorCode ?? 'world-core-error', message: err.message },
              });
              return;
            }
            throw err;
          }
        } else {
          sendJson(res, 501, {
            success: false,
            error: { code: 'not-supported', message: 'World Core does not implement getPlayerState' },
          });
        }
        return;
      }

      // Direct client-supplied absolute position mutation is disabled.
      const playerPosMatch = pathname.match(/^\/api\/(?:world\/)?players\/([a-zA-Z0-9_-]+)\/position$/);
      if (playerPosMatch) {
        sendJson(res, 403, {
          success: false,
          error: {
            code: 'absolute-position-forbidden',
            message:
              'Client-supplied absolute player positions are disabled. Submit movement intent to POST /api/world/players/:id/movement instead.',
          },
        });
        return;
      }

      const playerMoveMatch = pathname.match(/^\/api\/(?:world\/)?players\/([a-zA-Z0-9_-]+)\/movement$/);
      if (method === 'POST' && playerMoveMatch && playerMoveMatch[1]) {
        const playerId = playerMoveMatch[1];
        const rawBody = await readBody(req);
        if (!rawBody || typeof rawBody !== 'object' || Array.isArray(rawBody)) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-request', message: 'Request body must be a JSON object.' },
          });
          return;
        }

        const body = rawBody as Record<string, unknown>;
        try {
          const step = await movePlayer(
            worldCore,
            {
              playerId,
              direction: body.direction as { x: number; z: number },
              movementMode: body.movementMode as string | undefined,
              sequenceNumber: body.sequenceNumber as number | undefined,
            },
            nowFn()
          );

          sendJson(res, 200, {
            success: true,
            ...step,
          });
        } catch (err) {
          if (err instanceof UnauthorizedPlayerIdentityError) {
            sendJson(res, 403, {
              success: false,
              error: { code: err.code, message: err.message },
            });
            return;
          }
          if (err instanceof InvalidPlayerMovementInputError) {
            sendJson(res, 400, {
              success: false,
              error: { code: err.code, message: err.message },
            });
            return;
          }
          if (err instanceof WorldCoreCapabilityMissingError) {
            sendJson(res, 501, {
              success: false,
              error: { code: 'not-supported', message: err.message },
            });
            return;
          }
          if (err instanceof WorldCoreHttpError) {
            sendJson(res, err.statusCode, {
              success: false,
              error: { code: err.errorCode ?? 'world-core-error', message: err.message },
            });
            return;
          }
          throw err;
        }
        return;
      }

      // 5. POST /api/assistant/query
      if (method === 'POST' && pathname === '/api/assistant/query') {
        const body = await readBody(req);
        if (!body || typeof body !== 'object' || Array.isArray(body)) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-request', message: 'Request body must be a JSON object' },
          });
          return;
        }

        const { businessId, question, userQuery, language, evaluationTime, evaluatedAt } = body;
        const queryText = question ?? userQuery;

        if (!businessId || typeof businessId !== 'string' || businessId.trim() === '') {
          sendJson(res, 400, {
            success: false,
            error: { code: 'missing-business-id', message: 'businessId is required and must be a non-empty string' },
          });
          return;
        }

        if (!queryText || typeof queryText !== 'string' || queryText.trim() === '') {
          sendJson(res, 400, {
            success: false,
            error: { code: 'missing-question', message: 'question is required and must be a non-empty string' },
          });
          return;
        }

        if (queryText.trim().length > 500) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'question-too-long', message: 'question must not exceed 500 characters' },
          });
          return;
        }

        if (language !== undefined && language !== null && !['en', 'es'].includes(String(language).toLowerCase())) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-language', message: 'language must be "en" or "es"' },
          });
          return;
        }

        const result = await useCase.execute({
          businessId,
          question: queryText,
          language,
          evaluationTime: evaluationTime ?? evaluatedAt,
        });

        sendJson(res, 200, result);
        return;
      }

      // 6. GET /api/border/wait-times (Official Pedestrian Wait Times: PDN vs BOTA)
      if (method === 'GET' && pathname === '/api/border/wait-times') {
        const refreshParam = parsedUrl.searchParams.get('refresh') ?? parsedUrl.searchParams.get('bypassCache');
        const bypassCache = refreshParam === 'true' || refreshParam === '1';
        try {
          const comparison = await borderUseCase.execute({ bypassCache });
          sendJson(res, 200, {
            success: true,
            comparison,
          });
        } catch {
          sendJson(res, 502, {
            success: false,
            error: {
              code: 'border-source-error',
              message: 'Failed to retrieve border crossing wait times from official sources.',
            },
          });
        }
        return;
      }

      // 6A. GET /api/world/weather (Authoritative Ciudad Juárez Centro Weather Observation)
      if (method === 'GET' && pathname === '/api/world/weather') {
        const refreshParam = parsedUrl.searchParams.get('refresh') ?? parsedUrl.searchParams.get('bypassCache');
        const bypassCache = refreshParam === 'true' || refreshParam === '1';
        const weather = await weatherPort.getCurrentWeather(bypassCache);
        sendJson(res, 200, {
          success: true,
          weather,
        });
        return;
      }

      // 6A-1. GET /api/world/exchange-rate (Authoritative USD -> MXN Border Cash Exchange Rate)
      if (method === 'GET' && pathname === '/api/world/exchange-rate') {
        const refreshParam = parsedUrl.searchParams.get('refresh') ?? parsedUrl.searchParams.get('bypassCache');
        const bypassCache = refreshParam === 'true' || refreshParam === '1';
        const exchangeRate = await exchangeRatePort.getCurrentExchangeRate(bypassCache);
        sendJson(res, 200, {
          success: true,
          exchangeRate,
        });
        return;
      }

      // 6A-2. GET /api/world/arch-playlist (Authoritative Av. Juárez Arch Billboard Video Playlist)
      if (method === 'GET' && pathname === '/api/world/arch-playlist') {
        const atParam = parsedUrl.searchParams.get('at')?.trim() || undefined;
        let evalIso = atParam;
        if (!evalIso && 'getWorldTime' in worldCore && typeof worldCore.getWorldTime === 'function') {
          try {
            const wt = await worldCore.getWorldTime();
            evalIso = wt?.utcInstant;
          } catch {
            evalIso = undefined;
          }
        }
        const playlist = await archMediaPort.getActivePlaylist(evalIso);
        sendJson(res, 200, {
          success: true,
          ...playlist,
        });
        return;
      }

      // 6A-3. GET / HEAD /api/media/arch/:fileName (Serves video billboard assets with HTTP Range support)
      const archMediaMatch = pathname.match(/^\/api\/media\/arch\/([^/]+)$/);
      if ((method === 'GET' || method === 'HEAD') && archMediaMatch && archMediaMatch[1]) {
        let decodedFileName = '';
        try {
          decodedFileName = decodeURIComponent(archMediaMatch[1]);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-media-filename', message: 'Invalid media file encoding.' },
          });
          return;
        }

        const resolved = await archMediaPort.resolveMediaFile(decodedFileName);
        if (!resolved) {
          sendJson(res, 404, {
            success: false,
            error: { code: 'arch-media-not-found', message: 'Requested billboard video asset was not found.' },
          });
          return;
        }

        const totalSize = resolved.sizeBytes;
        const rangeHeader = req.headers.range;
        res.setHeader('Content-Type', resolved.mimeType);
        res.setHeader('Accept-Ranges', 'bytes');
        res.setHeader('ETag', `"${resolved.sha256}"`);
        res.setHeader('Cache-Control', 'public, max-age=60');

        if (typeof rangeHeader === 'string' && rangeHeader.startsWith('bytes=')) {
          const rangeSpec = rangeHeader.slice('bytes='.length).split(',')[0] ?? '';
          const parts = rangeSpec.split('-');
          const start = parts[0] ? Number.parseInt(parts[0], 10) : 0;
          const end = parts[1] ? Number.parseInt(parts[1], 10) : totalSize - 1;

          if (
            !Number.isFinite(start) ||
            !Number.isFinite(end) ||
            start < 0 ||
            end >= totalSize ||
            start > end
          ) {
            res.statusCode = 416;
            res.setHeader('Content-Range', `bytes */${totalSize}`);
            res.end();
            return;
          }

          const chunkSize = end - start + 1;
          res.statusCode = 206;
          res.setHeader('Content-Range', `bytes ${start}-${end}/${totalSize}`);
          res.setHeader('Content-Length', String(chunkSize));
          if (method === 'HEAD') {
            res.end();
            return;
          }
          createReadStream(resolved.absolutePath, { start, end }).pipe(res);
          return;
        }

        res.statusCode = 200;
        res.setHeader('Content-Length', String(totalSize));
        if (method === 'HEAD') {
          res.end();
          return;
        }
        createReadStream(resolved.absolutePath).pipe(res);
        return;
      }

      // 6B. GET /api/border/lane-barriers (Authoritative 4-Lane Toll Barriers Status)
      if (method === 'GET' && pathname === '/api/border/lane-barriers') {
        const barriers =
          'getBorderLaneBarriers' in worldCore && typeof worldCore.getBorderLaneBarriers === 'function'
            ? await worldCore.getBorderLaneBarriers()
            : createDefaultBorderLaneBarriers();

        sendJson(res, 200, {
          success: true,
          worldTime: barriers.worldTime,
          lanes: barriers.lanes,
          lanesList: Object.values(barriers.lanes),
        });
        return;
      }

      // 6C. POST /api/border/lane-barriers/:laneId (Update physical barrier status: open / closed)
      const laneBarrierMatch = pathname.match(/^\/api\/border\/lane-barriers\/(lane-[1-4])$/);
      if (method === 'POST' && laneBarrierMatch && laneBarrierMatch[1]) {
        const laneId = laneBarrierMatch[1] as LaneBarrierId;
        let rawBody: any;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-json-body', message: 'Request body must be valid JSON.' },
          });
          return;
        }

        const requestedStatus = rawBody?.status;
        if (!isValidBarrierState(requestedStatus)) {
          sendJson(res, 400, {
            success: false,
            error: {
              code: 'invalid-barrier-status',
              message: `Barrier status must be either 'open' or 'closed'. Received: ${String(requestedStatus)}`,
            },
          });
          return;
        }

        const reason = typeof rawBody?.reason === 'string' ? rawBody.reason.trim() : undefined;

        if ('setBorderLaneBarrierStatus' in worldCore && typeof worldCore.setBorderLaneBarrierStatus === 'function') {
          const updatedLane = await worldCore.setBorderLaneBarrierStatus(laneId, requestedStatus, reason);
          sendJson(res, 200, {
            success: true,
            lane: updatedLane,
          });
          return;
        }

        sendJson(res, 501, {
          success: false,
          error: { code: 'not-implemented', message: 'World Core does not support barrier mutation.' },
        });
        return;
      }

      // 7. GET /api/border/witnesses (Synthetic Community Witnesses Roster)
      if (method === 'GET' && pathname === '/api/border/witnesses') {
        const roster = witnessUseCase.getRoster();
        sendJson(res, 200, {
          success: true,
          ...roster,
        });
        return;
      }

      // 8. POST /api/border/witnesses/chat (Conversations with Synthetic Witnesses)
      if (method === 'POST' && pathname === '/api/border/witnesses/chat') {
        let rawBody: any;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-body', message: 'Request body must be valid JSON' },
          });
          return;
        }

        const { npcId, message, language } = rawBody ?? {};
        if (!npcId || typeof npcId !== 'string') {
          sendJson(res, 400, {
            success: false,
            error: { code: 'missing-witness-id', message: 'Field "npcId" is required.' },
          });
          return;
        }

        try {
          const chatResult = await witnessUseCase.execute({
            npcId,
            message,
            language,
          });
          sendJson(res, 200, {
            success: true,
            response: chatResult,
          });
          return;
        } catch (chatErr) {
          if (chatErr instanceof UnknownWitnessError) {
            sendJson(res, 404, {
              success: false,
              error: { code: 'witness-not-found', message: chatErr.message },
            });
            return;
          }
          if (chatErr instanceof InvalidWitnessMessageError) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'invalid-message', message: chatErr.message },
            });
            return;
          }
          sendJson(res, 500, {
            success: false,
            error: {
              code: 'server-error',
              message: 'Internal server error processing witness conversation.',
            },
          });
          return;
        }
      }

      // 8b. GET /api/world/bonanza-sign (Authoritative Hidden Exchange Rate for Dead Cambios Bonanza Sign)
      if (
        method === 'GET' &&
        (pathname === '/api/world/bonanza-sign' || pathname === '/api/bonanza-sign')
      ) {
        const atParam = parsedUrl.searchParams.get('at');
        if (atParam !== null && Number.isNaN(Date.parse(atParam))) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-evaluation-time', message: `Invalid "at" timestamp: "${atParam}"` },
          });
          return;
        }
        const evalTime = atParam ?? (await worldCore.getCurrentWorldTime());
        const sign = evaluateBonanzaSecretCode(evalTime);
        sendJson(res, 200, {
          success: true,
          sign,
        });
        return;
      }

      // 8b-2. GET /api/world/peripheral-npcs/el-riman(/state) (Peripheral Corridor Savant "El Riman" State & Profile)
      if (
        method === 'GET' &&
        (pathname === '/api/world/peripheral-npcs/el-riman' ||
          pathname === '/api/world/peripheral-npcs/el-riman/state' ||
          pathname === '/api/peripheral-npcs/el-riman/state')
      ) {
        const atParam = parsedUrl.searchParams.get('at');
        if (atParam !== null && Number.isNaN(Date.parse(atParam))) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-evaluation-time', message: `Invalid "at" timestamp: "${atParam}"` },
          });
          return;
        }
        const playerIdParam = parsedUrl.searchParams.get('playerId') ?? DEFAULT_PLAYER_ID;
        const hasMoney = elRimanUseCase.hasPlayerGivenMoney(playerIdParam);
        const state =
          typeof worldCore.getElRimanWorldState === 'function'
            ? await worldCore.getElRimanWorldState(atParam ?? undefined, playerIdParam, hasMoney)
            : evaluateElRimanWorldState(
                atParam ?? (await worldCore.getCurrentWorldTime()),
                { activePlayerId: playerIdParam, hasReceivedMoney: hasMoney }
              );
        sendJson(res, 200, {
          success: true,
          profile: elRimanUseCase.getProfile(),
          state,
        });
        return;
      }

      // 8c. POST /api/world/peripheral-npcs/el-riman/money (Establish / Update Money-Received State for El Riman)
      if (
        method === 'POST' &&
        (pathname === '/api/world/peripheral-npcs/el-riman/money' ||
          pathname === '/api/peripheral-npcs/el-riman/money')
      ) {
        let rawBody: any;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-body', message: 'Request body must be valid JSON' },
          });
          return;
        }
        const playerId =
          typeof rawBody?.playerId === 'string' && rawBody.playerId.trim() !== ''
            ? rawBody.playerId.trim()
            : DEFAULT_PLAYER_ID;
        const granted = rawBody?.granted !== false;
        const hasReceivedMoney = elRimanUseCase.setPlayerGivenMoney(playerId, granted);
        sendJson(res, 200, {
          success: true,
          playerId,
          hasReceivedMoney,
        });
        return;
      }

      // 8d. POST /api/world/peripheral-npcs/el-riman/chat (Grounded AI Conversations with "El Riman")
      if (
        method === 'POST' &&
        (pathname === '/api/world/peripheral-npcs/el-riman/chat' ||
          pathname === '/api/peripheral-npcs/el-riman/chat')
      ) {
        let rawBody: any;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-body', message: 'Request body must be valid JSON' },
          });
          return;
        }

        const { playerId, message, language } = rawBody ?? {};
        try {
          const evalTime = await worldCore.getCurrentWorldTime();
          const chatResult = await elRimanUseCase.execute({
            playerId,
            message,
            language,
            evaluatedAt: evalTime,
          });
          sendJson(res, 200, {
            success: true,
            response: chatResult,
          });
          return;
        } catch (err) {
          if (err instanceof InvalidElRimanMessageError) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'invalid-message', message: err.message },
            });
            return;
          }
          sendJson(res, 500, {
            success: false,
            error: {
              code: 'server-error',
              message: 'Internal server error processing El Riman conversation.',
            },
          });
          return;
        }
      }

      // 8b-3. GET /api/world/peripheral-npcs/el-senor-de-los-suelos(/state) (Nightly Sewer Keeper "El Señor de Los Suelos" State & Profile)
      if (
        method === 'GET' &&
        (pathname === '/api/world/peripheral-npcs/el-senor-de-los-suelos' ||
          pathname === '/api/world/peripheral-npcs/el-senor-de-los-suelos/state' ||
          pathname === '/api/peripheral-npcs/el-senor-de-los-suelos/state')
      ) {
        const atParam = parsedUrl.searchParams.get('at');
        if (atParam !== null && Number.isNaN(Date.parse(atParam))) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-evaluation-time', message: `Invalid "at" timestamp: "${atParam}"` },
          });
          return;
        }
        const playerIdParam = parsedUrl.searchParams.get('playerId') ?? DEFAULT_PLAYER_ID;
        const evalTimeForNight = atParam ?? (await worldCore.getCurrentWorldTime());
        const nightDate = deriveElSenorNightKey(evalTimeForNight);
        const hasPaid = elSenorUseCase.hasPlayerPaid(playerIdParam, nightDate);
        const state =
          typeof worldCore.getElSenorWorldState === 'function'
            ? await worldCore.getElSenorWorldState(atParam ?? undefined, playerIdParam, hasPaid)
            : evaluateElSenorWorldState(
                atParam ?? (await worldCore.getCurrentWorldTime()),
                { hasPaidSenor: hasPaid }
              );
        sendJson(res, 200, {
          success: true,
          profile: elSenorUseCase.getProfile(),
          state,
        });
        return;
      }

      // 8c-2. POST /api/world/peripheral-npcs/el-senor-de-los-suelos/pay (Simulated Crossing Payment for El Señor de Los Suelos)
      // Simulated and free (there is no currency). One payment buys ONE
      // CROSSING for this player on this night — never the key: HasTunnelKey
      // is untouched and RecordTunnelKeyAcquired is never called from here
      // (Unity-side). `/money` is accepted as an alias for symmetry with
      // El Riman's endpoint. Phase gating lives in the client (canPay in the
      // world state); the server records the payment for the night regardless.
      if (
        method === 'POST' &&
        (pathname === '/api/world/peripheral-npcs/el-senor-de-los-suelos/pay' ||
          pathname === '/api/world/peripheral-npcs/el-senor-de-los-suelos/money' ||
          pathname === '/api/peripheral-npcs/el-senor-de-los-suelos/pay' ||
          pathname === '/api/peripheral-npcs/el-senor-de-los-suelos/money')
      ) {
        let rawBody: any;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-body', message: 'Request body must be valid JSON' },
          });
          return;
        }
        const playerId =
          typeof rawBody?.playerId === 'string' && rawBody.playerId.trim() !== ''
            ? rawBody.playerId.trim()
            : DEFAULT_PLAYER_ID;
        const granted = rawBody?.granted !== false;
        const nightDate = deriveElSenorNightKey(await worldCore.getCurrentWorldTime());
        const hasPaidSenor = elSenorUseCase.setPlayerHasPaid(playerId, nightDate, granted);
        sendJson(res, 200, {
          success: true,
          playerId,
          nightDate,
          hasPaidSenor,
        });
        return;
      }

      // 8d-2. POST /api/world/peripheral-npcs/el-senor-de-los-suelos/chat (Deterministic Conversations with "El Señor de Los Suelos")
      if (
        method === 'POST' &&
        (pathname === '/api/world/peripheral-npcs/el-senor-de-los-suelos/chat' ||
          pathname === '/api/peripheral-npcs/el-senor-de-los-suelos/chat')
      ) {
        let rawBody: any;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-body', message: 'Request body must be valid JSON' },
          });
          return;
        }

        const { playerId, message, language } = rawBody ?? {};
        try {
          const evalTime = await worldCore.getCurrentWorldTime();
          const nightDate = deriveElSenorNightKey(evalTime);
          const cleanPlayerId =
            typeof playerId === 'string' && playerId.trim() !== ''
              ? playerId.trim()
              : DEFAULT_PLAYER_ID;
          const hasPaid = elSenorUseCase.hasPlayerPaid(cleanPlayerId, nightDate);
          const state =
            typeof worldCore.getElSenorWorldState === 'function'
              ? await worldCore.getElSenorWorldState(evalTime, cleanPlayerId, hasPaid)
              : evaluateElSenorWorldState(evalTime, { hasPaidSenor: hasPaid });
          const chatResult = await elSenorUseCase.execute({
            playerId: cleanPlayerId,
            message,
            language,
            evaluatedAt: evalTime,
            nightDate,
            hasPaidSenorOverride: state.hasPaidSenor,
            isLastCallWindow: state.isLastCallWindow,
          });
          sendJson(res, 200, {
            success: true,
            response: chatResult,
          });
          return;
        } catch (err) {
          if (err instanceof InvalidElSenorMessageError) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'invalid-message', message: err.message },
            });
            return;
          }
          sendJson(res, 500, {
            success: false,
            error: {
              code: 'server-error',
              message: 'Internal server error processing El Señor de Los Suelos conversation.',
            },
          });
          return;
        }
      }

      // 8b-4. GET /api/world/peripheral-npcs/el-yuri(/state) (Noon Cotton Candy Vendor "El Yuri" State & Profile)
      if (
        method === 'GET' &&
        (pathname === '/api/world/peripheral-npcs/el-yuri' ||
          pathname === '/api/world/peripheral-npcs/el-yuri/state' ||
          pathname === '/api/peripheral-npcs/el-yuri/state')
      ) {
        const atParam = parsedUrl.searchParams.get('at');
        if (atParam !== null && Number.isNaN(Date.parse(atParam))) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-evaluation-time', message: `Invalid "at" timestamp: "${atParam}"` },
          });
          return;
        }
        const playerIdParam = parsedUrl.searchParams.get('playerId') ?? DEFAULT_PLAYER_ID;
        const boughtCount = elYuriUseCase.getPlayerBoughtCount(playerIdParam);
        const state =
          typeof worldCore.getElYuriWorldState === 'function'
            ? await worldCore.getElYuriWorldState(atParam ?? undefined, playerIdParam, boughtCount)
            : evaluateElYuriWorldState(
                atParam ?? (await worldCore.getCurrentWorldTime()),
                { activePlayerId: playerIdParam, cottonCandiesBoughtByPlayer: boughtCount }
              );
        sendJson(res, 200, {
          success: true,
          profile: elYuriUseCase.getProfile(),
          state,
        });
        return;
      }

      // 8c-3. POST /api/world/peripheral-npcs/el-yuri/buy (Simulated 30-Peso Cotton Candy Purchase)
      if (
        method === 'POST' &&
        (pathname === '/api/world/peripheral-npcs/el-yuri/buy' ||
          pathname === '/api/peripheral-npcs/el-yuri/buy')
      ) {
        let rawBody: any;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-body', message: 'Request body must be valid JSON' },
          });
          return;
        }
        const playerId =
          typeof rawBody?.playerId === 'string' && rawBody.playerId.trim() !== ''
            ? rawBody.playerId.trim()
            : DEFAULT_PLAYER_ID;
        const result = elYuriUseCase.recordPurchase(playerId);
        sendJson(res, 200, {
          success: true,
          playerId,
          ...result,
        });
        return;
      }

      // 8d-3. POST /api/world/peripheral-npcs/el-yuri/chat (Colloquial Conversations with "El Yuri")
      if (
        method === 'POST' &&
        (pathname === '/api/world/peripheral-npcs/el-yuri/chat' ||
          pathname === '/api/peripheral-npcs/el-yuri/chat')
      ) {
        let rawBody: any;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-body', message: 'Request body must be valid JSON' },
          });
          return;
        }
        const { playerId, message, language, presencePhase } = rawBody ?? {};
        try {
          const chatResult = await elYuriUseCase.execute({
            playerId,
            message,
            language,
            presencePhase,
          });
          sendJson(res, 200, {
            success: true,
            response: chatResult,
          });
          return;
        } catch (err) {
          if (err instanceof InvalidElYuriMessageError) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'invalid-message', message: err.message },
            });
            return;
          }
          sendJson(res, 500, {
            success: false,
            error: {
              code: 'server-error',
              message: 'Internal server error processing El Yuri conversation.',
            },
          });
          return;
        }
      }

      // 8b-5. GET /api/world/peripheral-npcs/el-guero-mustang(/state) (10:00 AM Street-Only Imaginary Mustang Driver)
      if (
        method === 'GET' &&
        (pathname === '/api/world/peripheral-npcs/el-guero-mustang' ||
          pathname === '/api/world/peripheral-npcs/el-guero-mustang/state' ||
          pathname === '/api/peripheral-npcs/el-guero-mustang/state')
      ) {
        const atParam = parsedUrl.searchParams.get('at');
        if (atParam !== null && Number.isNaN(Date.parse(atParam))) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-evaluation-time', message: `Invalid "at" timestamp: "${atParam}"` },
          });
          return;
        }
        const playerIdParam = parsedUrl.searchParams.get('playerId') ?? DEFAULT_PLAYER_ID;
        const state =
          typeof worldCore.getElGueroMustangWorldState === 'function'
            ? await worldCore.getElGueroMustangWorldState(atParam ?? undefined, playerIdParam)
            : evaluateElGueroMustangWorldState(
                atParam ?? (await worldCore.getCurrentWorldTime()),
                { activePlayerId: playerIdParam }
              );
        sendJson(res, 200, {
          success: true,
          profile: elGueroMustangUseCase.getProfile(),
          state,
        });
        return;
      }

      // 8d-4. POST /api/world/peripheral-npcs/el-guero-mustang/chat (Latent Non-Verbal Mustang Sounds Endpoint)
      if (
        method === 'POST' &&
        (pathname === '/api/world/peripheral-npcs/el-guero-mustang/chat' ||
          pathname === '/api/peripheral-npcs/el-guero-mustang/chat')
      ) {
        let rawBody: any;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-body', message: 'Request body must be valid JSON' },
          });
          return;
        }
        const { playerId, message, language, presencePhase } = rawBody ?? {};
        try {
          const chatResult = await elGueroMustangUseCase.execute({
            playerId,
            message,
            language,
            presencePhase,
          });
          sendJson(res, 200, {
            success: true,
            response: chatResult,
          });
          return;
        } catch (err) {
          if (err instanceof ElGueroMustangInteractionDisabledError) {
            sendJson(res, 403, {
              success: false,
              error: { code: 'interaction-disabled', message: err.message },
            });
            return;
          }
          if (err instanceof InvalidElGueroMustangMessageError) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'invalid-message', message: err.message },
            });
            return;
          }
          sendJson(res, 500, {
            success: false,
            error: {
              code: 'server-error',
              message: 'Internal server error processing El Güero Mustang conversation.',
            },
          });
          return;
        }
      }

      // 8e. POST /api/remanencia/hotel/conversation (Remanencia Nivel 0 Hotel Entity Conversation Boundary)
      if (method === 'POST' && pathname === '/api/remanencia/hotel/conversation') {
        let rawBody: unknown;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-body', message: 'Request body must be valid JSON' },
          });
          return;
        }

        try {
          const hotelResponse = await remanenciaHotelUseCase.execute(rawBody);
          sendJson(res, 200, hotelResponse);
          return;
        } catch (err) {
          if (err instanceof InvalidRemanenciaHotelRequestError) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'invalid-hotel-request', message: err.message },
            });
            return;
          }
          if (err instanceof DuplicateRemanenciaHotelTurnError) {
            sendJson(res, 409, {
              success: false,
              error: { code: 'duplicate-hotel-turn', message: err.message },
            });
            return;
          }
          if (err instanceof InvalidRemanenciaHotelModelOutputError) {
            sendJson(res, 502, {
              success: false,
              error: {
                code: 'invalid-hotel-model-output',
                message: 'Hotel model returned an invalid proposal payload.',
              },
            });
            return;
          }
          if (err instanceof RemanenciaHotelProviderUnavailableError) {
            sendJson(res, 503, {
              success: false,
              error: {
                code: 'hotel-provider-unavailable',
                message: 'Hotel conversation service is temporarily unavailable.',
              },
            });
            return;
          }
          sendJson(res, 503, {
            success: false,
            error: {
              code: 'hotel-conversation-error',
              message: 'Hotel conversation service encountered an unexpected failure.',
            },
          });
          return;
        }
      }

      // 8f. POST /api/remanencia/laptop/conversation (Remanencia Nivel 0 Independent Laptop Character)
      if (method === 'POST' && pathname === '/api/remanencia/laptop/conversation') {
        let rawBody: unknown;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-body', message: 'Request body must be valid JSON' },
          });
          return;
        }

        try {
          const laptopResponse = await remanenciaLaptopUseCase.execute(rawBody);
          sendJson(res, 200, laptopResponse);
          return;
        } catch (err) {
          if (err instanceof InvalidRemanenciaLaptopRequestError) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'invalid-laptop-request', message: err.message },
            });
            return;
          }
          if (err instanceof DuplicateRemanenciaLaptopTurnError) {
            sendJson(res, 409, {
              success: false,
              error: { code: 'duplicate-laptop-turn', message: err.message },
            });
            return;
          }
          if (err instanceof InvalidRemanenciaLaptopModelOutputError) {
            sendJson(res, 502, {
              success: false,
              error: {
                code: 'invalid-laptop-model-output',
                message: 'Laptop model returned an invalid response payload.',
              },
            });
            return;
          }
          if (err instanceof RemanenciaLaptopProviderUnavailableError) {
            sendJson(res, 503, {
              success: false,
              error: {
                code: 'laptop-provider-unavailable',
                message: 'Laptop conversation service is temporarily unavailable.',
              },
            });
            return;
          }
          sendJson(res, 503, {
            success: false,
            error: {
              code: 'laptop-conversation-error',
              message: 'Laptop conversation service encountered an unexpected failure.',
            },
          });
          return;
        }
      }

      // 8g. POST /api/remanencia/source-evidence/evaluate (07.43B Source-Aware Semantic Evidence Evaluator — Shadow Mode)
      if (method === 'POST' && pathname === '/api/remanencia/source-evidence/evaluate') {
        let rawBody: unknown;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-body', message: 'Request body must be valid JSON' },
          });
          return;
        }

        const evaluatorMode = evaluateSourceEvidenceUseCase.getEvaluatorMode();
        try {
          const evaluationResponse = await evaluateSourceEvidenceUseCase.execute(rawBody);
          sendJson(res, 200, evaluationResponse);
          return;
        } catch (err) {
          if (err instanceof InvalidSourceEvidenceRequestError) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'invalid-source-evidence-request', message: err.message, evaluatorMode },
            });
            return;
          }
          if (err instanceof UnknownSourceEvidenceSourceError) {
            sendJson(res, 404, {
              success: false,
              error: { code: 'unknown-source-evidence-source', message: err.message, evaluatorMode },
            });
            return;
          }
          if (err instanceof InvalidSourceEvidenceModelOutputError) {
            sendJson(res, 502, {
              success: false,
              error: {
                code: 'invalid-source-evidence-model-output',
                message: 'Source evidence evaluator returned an invalid response payload.',
                evaluatorMode,
              },
            });
            return;
          }
          if (err instanceof SourceEvidenceProviderUnavailableError) {
            sendJson(res, 503, {
              success: false,
              error: {
                code: 'source-evidence-provider-unavailable',
                message: 'Source evidence evaluator service is temporarily unavailable.',
                evaluatorMode,
              },
            });
            return;
          }
          sendJson(res, 503, {
            success: false,
            error: {
              code: 'source-evidence-evaluation-error',
              message: 'Source evidence evaluator service encountered an unexpected failure.',
              evaluatorMode,
            },
          });
          return;
        }
      }

      // 9. GET /api/border/concierge (Border Concierge Profile & Suggested Prompts)
      if (method === 'GET' && pathname === '/api/border/concierge') {
        const profile = conciergeUseCase.getProfile();
        sendJson(res, 200, {
          success: true,
          concierge: profile,
        });
        return;
      }

      // 10. POST /api/border/concierge/chat (Grounded Traveler Guidance)
      if (method === 'POST' && pathname === '/api/border/concierge/chat') {
        let rawBody: any;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-body', message: 'Request body must be valid JSON' },
          });
          return;
        }

        const { message, language } = rawBody ?? {};
        if (typeof message !== 'string' || message.trim().length === 0) {
          sendJson(res, 400, {
            success: false,
            error: {
              code: 'invalid-message',
              message: 'Field "message" must be a non-empty string.',
            },
          });
          return;
        }

        try {
          const result = await conciergeUseCase.execute({
            message,
            language,
          });
          sendJson(res, 200, {
            success: true,
            ...result,
          });
          return;
        } catch (conciergeErr) {
          if (conciergeErr instanceof InvalidConciergeMessageError) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'invalid-message', message: conciergeErr.message },
            });
            return;
          }
          sendJson(res, 500, {
            success: false,
            error: {
              code: 'server-error',
              message: 'Internal server error processing concierge inquiry.',
            },
          });
          return;
        }
      }

      // 11. GET /api/businesses/attendants (Storefront Business Attendants Roster)
      if (
        method === 'GET' &&
        (pathname === '/api/businesses/attendants' || pathname === '/api/business-attendants')
      ) {
        const roster = businessAttendantUseCase.getRoster();
        sendJson(res, 200, {
          success: true,
          ...roster,
        });
        return;
      }

      // 12. POST /api/businesses/attendants/chat (Storefront Business Attendant Interaction)
      if (
        method === 'POST' &&
        (pathname === '/api/businesses/attendants/chat' ||
          pathname === '/api/business-attendants/chat')
      ) {
        let rawBody: any;
        try {
          rawBody = await readBody(req);
        } catch {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-body', message: 'Request body must be valid JSON' },
          });
          return;
        }

        const { attendantId, message, language, evaluationTime } = rawBody ?? {};

        if (!attendantId || typeof attendantId !== 'string') {
          sendJson(res, 400, {
            success: false,
            error: {
              code: 'missing-attendant-id',
              message: 'Field "attendantId" is required and must be a string.',
            },
          });
          return;
        }

        if (typeof message !== 'string' || message.trim().length === 0) {
          sendJson(res, 400, {
            success: false,
            error: {
              code: 'invalid-message',
              message: 'Field "message" must be a non-empty string.',
            },
          });
          return;
        }

        if (message.trim().length > 500) {
          sendJson(res, 400, {
            success: false,
            error: {
              code: 'message-too-long',
              message: 'Message must not exceed 500 characters.',
            },
          });
          return;
        }

        if (
          language !== undefined &&
          language !== null &&
          language !== '' &&
          !['en', 'es'].includes(String(language).toLowerCase())
        ) {
          sendJson(res, 400, {
            success: false,
            error: { code: 'invalid-language', message: 'Language must be "en" or "es".' },
          });
          return;
        }

        const cleanEvalTime =
          evaluationTime !== undefined &&
          evaluationTime !== null &&
          String(evaluationTime).trim() !== ''
            ? evaluationTime
            : undefined;

        try {
          const result = await businessAttendantUseCase.execute({
            attendantId,
            message,
            language,
            evaluationTime: cleanEvalTime,
          });
          sendJson(res, 200, {
            success: true,
            response: result,
          });
          return;
        } catch (attendantErr) {
          if (attendantErr instanceof UnknownBusinessAttendantError) {
            sendJson(res, 404, {
              success: false,
              error: { code: 'attendant-not-found', message: attendantErr.message },
            });
            return;
          }
          if (attendantErr instanceof InvalidAttendantMessageError) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'invalid-message', message: attendantErr.message },
            });
            return;
          }
          if (attendantErr instanceof BusinessSnapshotUnavailableError) {
            sendJson(res, 502, {
              success: false,
              error: {
                code: 'business-source-unavailable',
                message: attendantErr.message,
              },
            });
            return;
          }
          sendJson(res, 500, {
            success: false,
            error: {
              code: 'server-error',
              message: 'Internal server error processing business attendant inquiry.',
            },
          });
          return;
        }
      }

      // 13. GET /api/citizen-reports/representative (Enlace de Atención Ciudadana Profile)
      if (
        method === 'GET' &&
        (pathname === '/api/citizen-reports/representative' ||
          pathname === '/api/citizen-report/representative')
      ) {
        sendJson(res, 200, {
          success: true,
          representative: CITIZEN_REPRESENTATIVE_PROFILE,
        });
        return;
      }

      // 13b. GET /api/citizen-reports/categories (Municipal Issue Categories Catalog)
      if (
        method === 'GET' &&
        (pathname === '/api/citizen-reports/categories' ||
          pathname === '/api/citizen-report/categories')
      ) {
        sendJson(res, 200, {
          success: true,
          categories: ISSUE_CATEGORY_CATALOG,
        });
        return;
      }

      // 14. POST /api/citizen-reports/draft (Draft Preparation with SAM 3.1 & Muse Spark)
      if (
        method === 'POST' &&
        (pathname === '/api/citizen-reports/draft' || pathname === '/api/citizen-report/draft')
      ) {
        let rawBody: any;
        try {
          // Allow up to 10MB payload to accommodate photographic evidence base64 data
          rawBody = await readBody(req, 10 * 1024 * 1024);
        } catch (bodyErr) {
          sendJson(res, 400, {
            success: false,
            error: {
              code: 'invalid-body',
              message: bodyErr instanceof Error ? bodyErr.message : 'Invalid request body or size exceeded',
            },
          });
          return;
        }

        try {
          const draftResult = await createDraftUseCase.execute(rawBody);
          sendJson(res, 200, {
            success: true,
            draft: draftResult,
          });
          return;
        } catch (draftErr) {
          if (draftErr instanceof InvalidReportDescriptionError) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'invalid-description', message: draftErr.message },
            });
            return;
          }
          if (draftErr instanceof InvalidImageEvidenceError) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'invalid-image-evidence', message: draftErr.message },
            });
            return;
          }
          sendJson(res, 500, {
            success: false,
            error: {
              code: 'server-error',
              message: 'Internal server error preparing citizen report draft.',
            },
          });
          return;
        }
      }

      // 15. POST /api/citizen-reports/submit (Authoritative World Core Report Registration)
      if (
        method === 'POST' &&
        (pathname === '/api/citizen-reports/submit' || pathname === '/api/citizen-report/submit')
      ) {
        let rawBody: any;
        try {
          rawBody = await readBody(req, 10 * 1024 * 1024);
        } catch (bodyErr) {
          sendJson(res, 400, {
            success: false,
            error: {
              code: 'invalid-body',
              message: bodyErr instanceof Error ? bodyErr.message : 'Invalid request body',
            },
          });
          return;
        }

        try {
          const submitResult = await submitReportUseCase.execute(rawBody);
          sendJson(res, 201, submitResult);
          return;
        } catch (submitErr) {
          if (submitErr instanceof PlayerConfirmationRequiredError) {
            sendJson(res, 400, {
              success: false,
              error: { code: 'confirmation-required', message: submitErr.message },
            });
            return;
          }
          if (submitErr instanceof DraftNotFoundError) {
            sendJson(res, 404, {
              success: false,
              error: { code: 'draft-not-found', message: submitErr.message },
            });
            return;
          }
          sendJson(res, 500, {
            success: false,
            error: {
              code: 'server-error',
              message: 'Internal server error registering citizen report in World Core.',
            },
          });
          return;
        }
      }

      // 16. GET /api/citizen-reports/:id (Get Report by ID)
      if (
        method === 'GET' &&
        pathname.startsWith('/api/citizen-reports/') &&
        pathname !== '/api/citizen-reports/representative' &&
        pathname !== '/api/citizen-reports/categories' &&
        pathname !== '/api/citizen-reports/draft' &&
        pathname !== '/api/citizen-reports/submit'
      ) {
        const parts = pathname.split('/');
        const reportId = decodeURIComponent(parts[3] ?? '').trim();
        const report = await getReportUseCase.getById(reportId);
        if (!report) {
          sendJson(res, 404, {
            success: false,
            error: { code: 'report-not-found', message: `Citizen report "${reportId}" not found.` },
          });
          return;
        }
        sendJson(res, 200, {
          success: true,
          report,
        });
        return;
      }

      // 17. GET /api/citizen-reports (List Reports)
      if (
        method === 'GET' &&
        (pathname === '/api/citizen-reports' || pathname === '/api/citizen-reports/')
      ) {
        const reports = await getReportUseCase.list();
        sendJson(res, 200, {
          success: true,
          count: reports.length,
          reports,
        });
        return;
      }

      // 17b. Secret Vault / Backrooms Level 1 Authoritative Occupancy API
      if (method === 'GET' && pathname === '/api/secret-vault/status') {
        pruneStaleSecretVaultOccupant();
        const requesterId = (parsedUrl.searchParams.get('playerId') ?? DEFAULT_PLAYER_ID).trim() || DEFAULT_PLAYER_ID;
        const occupiedByOther =
          secretVaultOccupantPlayerId !== null && secretVaultOccupantPlayerId !== requesterId;
        sendJson(res, 200, {
          success: true,
          occupied: secretVaultOccupantPlayerId !== null,
          occupiedByOther,
          occupantPlayerId: secretVaultOccupantPlayerId ?? '',
          modeForPlayer: occupiedByOther ? 'decoy_empty' : 'backrooms',
        });
        return;
      }

      if (method === 'POST' && pathname === '/api/secret-vault/enter') {
        pruneStaleSecretVaultOccupant();
        const rawBody = await readBody(req);
        const body = rawBody && typeof rawBody === 'object' && !Array.isArray(rawBody)
          ? (rawBody as Record<string, unknown>)
          : {};
        const requesterId =
          typeof body.playerId === 'string' && body.playerId.trim() !== ''
            ? body.playerId.trim()
            : DEFAULT_PLAYER_ID;

        if (secretVaultOccupantPlayerId === null || secretVaultOccupantPlayerId === requesterId) {
          secretVaultOccupantPlayerId = requesterId;
          secretVaultEnteredAtMs = Date.now();
          sendJson(res, 200, {
            success: true,
            granted: true,
            occupied: true,
            occupiedByOther: false,
            occupantPlayerId: secretVaultOccupantPlayerId,
            modeForPlayer: 'backrooms',
          });
        } else {
          sendJson(res, 200, {
            success: true,
            granted: false,
            occupied: true,
            occupiedByOther: true,
            occupantPlayerId: secretVaultOccupantPlayerId,
            modeForPlayer: 'decoy_empty',
          });
        }
        return;
      }

      if (method === 'POST' && pathname === '/api/secret-vault/leave') {
        pruneStaleSecretVaultOccupant();
        const rawBody = await readBody(req);
        const body = rawBody && typeof rawBody === 'object' && !Array.isArray(rawBody)
          ? (rawBody as Record<string, unknown>)
          : {};
        const requesterId =
          typeof body.playerId === 'string' && body.playerId.trim() !== ''
            ? body.playerId.trim()
            : DEFAULT_PLAYER_ID;
        const returnAnchor: 'hotel_street_exit' | 'surface_start' =
          body.returnAnchor === 'surface_start' ? 'surface_start' : 'hotel_street_exit';

        let relocatedPlayer: Awaited<ReturnType<NonNullable<typeof worldCore.relocatePlayerToCanonicalAnchor>>> = null;
        if (typeof worldCore.relocatePlayerToCanonicalAnchor === 'function') {
          try {
            relocatedPlayer = await worldCore.relocatePlayerToCanonicalAnchor(requesterId, returnAnchor);
          } catch (err) {
            if (!(err instanceof WorldCoreHttpError && err.errorCode === 'not-supported')) {
              throw err;
            }
          }
        }

        const released =
          secretVaultOccupantPlayerId === null || secretVaultOccupantPlayerId === requesterId;
        if (released) {
          secretVaultOccupantPlayerId = null;
          secretVaultEnteredAtMs = 0;
        }
        sendJson(res, 200, {
          success: true,
          released,
          occupied: secretVaultOccupantPlayerId !== null,
          occupiedByOther:
            secretVaultOccupantPlayerId !== null && secretVaultOccupantPlayerId !== requesterId,
          occupantPlayerId: secretVaultOccupantPlayerId ?? '',
          modeForPlayer: secretVaultOccupantPlayerId === null ? 'backrooms' : 'decoy_empty',
          returnAnchor,
          playerPosition: relocatedPlayer?.position ?? null,
        });
        return;
      }

      // 404 Route Not Found
      sendJson(res, 404, {
        success: false,
        error: { code: 'not-found', message: 'Route not found' },
      });
    } catch (err) {
      if (err instanceof WorldCoreConnectionError || err instanceof WorldCoreTimeoutError) {
        sendJson(res, 502, {
          success: false,
          error: {
            code: 'world-core-unavailable',
            message: 'The authoritative World Core server is currently unreachable. Please ensure the local World Core simulation is running.',
          },
        });
        return;
      }

      if (err instanceof WorldCoreHttpError) {
        sendJson(res, err.statusCode >= 500 ? 502 : err.statusCode, {
          success: false,
          error: {
            code: err.errorCode || 'world-core-error',
            message: err.message,
          },
        });
        return;
      }

      if (err instanceof WorldCoreResponseValidationError) {
        sendJson(res, 502, {
          success: false,
          error: {
            code: 'world-core-invalid-response',
            message: err.message,
          },
        });
        return;
      }

      if (err instanceof InvalidEvaluationTimeError) {
        sendJson(res, 400, {
          success: false,
          error: { code: 'invalid-evaluation-time', message: err.message },
        });
        return;
      }

      if (err instanceof InvalidBusinessIdError || err instanceof InvalidQueryError) {
        sendJson(res, 400, {
          success: false,
          error: { code: 'invalid-request', message: err.message },
        });
        return;
      }

      if (err instanceof BusinessNotFoundError) {
        sendJson(res, 404, {
          success: false,
          error: { code: 'business-not-found', message: err.message },
        });
        return;
      }

      const errorMessage = err instanceof Error ? err.message : 'Internal Server Error';
      sendJson(res, 500, {
        success: false,
        error: { code: 'internal-error', message: errorMessage },
      });
    }
  });

  return {
    server,
    config,
    worldCore,
    useCase,
    start: (port: number = config.server.port, host: string = config.server.host) => {
      return new Promise<void>((resolve) => {
        server.listen(port, host, () => {
          console.log(`[Assistant Server] Running at http://${host}:${port}`);
          console.log(
            `[Assistant Server] Meta Model: ${config.meta.model} (API Key: ${maskApiKey(config.meta.apiKey)})`
          );
          if (config.worldCore.isRemote) {
            console.log(`[Assistant Server] World Core: Remote (${config.worldCore.baseURL})`);
          } else {
            console.log('[Assistant Server] World Core: In-Memory Development Fixture');
          }
          if (!config.meta.isConfigured) {
            console.log(
              '[Assistant Server] Running in offline mode with MockMetaModelAdapter (zero external dependencies).'
            );
          }
          resolve();
        });
      });
    },
    stop: () => {
      return new Promise<void>((resolve, reject) => {
        server.close((err) => (err ? reject(err) : resolve()));
      });
    },
  };
}

// Direct execution entrypoint
if (process.argv[1]?.endsWith('index.ts') || process.argv[1]?.endsWith('index.js')) {
  const assistantServer = createAssistantServer();
  assistantServer.start();
}
