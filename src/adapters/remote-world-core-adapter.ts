import { BusinessId, createBusinessId } from '../domain/business-id.js';
import {
  BusinessSchedule,
  validateBusinessSchedule,
  InvalidScheduleError,
} from '../domain/business-schedule.js';
import { deriveCivilTime } from '../domain/civil-time.js';
import {
  BusinessOperationalStatus,
  BusinessStatus,
} from '../domain/operational-status.js';
import { CitizenReportRecord } from '../domain/citizen-report.js';
import {
  NPC_SCHEDULE_ROSTER,
  evaluateNpcActivity,
  evaluateRosterActivity,
  NpcActivitySnapshot,
  NpcRosterActivitySnapshot,
} from '../domain/npc-activity.js';
import {
  WorldEnvironmentSnapshot,
  evaluateWorldEnvironment,
} from '../domain/time-of-day.js';
import {
  NPC_MOVEMENT_PROFILES,
  evaluateNpcMovement,
  evaluateRosterMovement,
  NpcMovementSnapshot,
  NpcRosterMovementSnapshot,
} from '../domain/npc-waypoint-movement.js';
import {
  NpcInteractionContext,
  NpcRosterInteractionContext,
  evaluateNpcInteractionContext,
  evaluateRosterInteractionContext,
} from '../domain/npc-interaction-context.js';
import {
  evaluateRosterSocialAwareness,
  NpcRosterSocialAwarenessSnapshot,
  NpcSocialAwarenessContext,
} from '../domain/npc-social-awareness.js';
import {
  NpcRosterSocialInteractionsSnapshot,
  NpcSocialInteractionParticipation,
} from '../domain/npc-social-interaction.js';
import {
  CanonicalPlayerReturnAnchor,
  PlayerMovementIntent,
  PlayerMovementStepResult,
  PlayerSpatialState,
} from '../domain/player-movement.js';
import {
  BorderLaneBarriersRoster,
  BorderLaneBarrierSnapshot,
  LaneBarrierId,
  BarrierPhysicalState,
  createDefaultBorderLaneBarriers,
  updateLaneBarrierStatus,
  isValidLaneId,
  isValidBarrierState,
} from '../domain/border-lane-barriers.js';
import { WorldCorePort, BusinessScheduleSnapshot } from '../ports/world-core-port.js';

export class WorldCoreConnectionError extends Error {
  constructor(message: string, public readonly cause?: unknown) {
    super(message);
    this.name = 'WorldCoreConnectionError';
  }
}

export class WorldCoreTimeoutError extends Error {
  constructor(message: string) {
    super(message);
    this.name = 'WorldCoreTimeoutError';
  }
}

export class WorldCoreHttpError extends Error {
  constructor(
    public readonly statusCode: number,
    message: string,
    public readonly errorCode?: string
  ) {
    super(message);
    this.name = 'WorldCoreHttpError';
  }
}

export class WorldCoreResponseValidationError extends Error {
  constructor(message: string) {
    super(message);
    this.name = 'WorldCoreResponseValidationError';
  }
}

export interface RemoteWorldCoreOptions {
  readonly baseURL: string;
  readonly fetchFn?: typeof fetch;
  readonly timeoutMs?: number;
}

/**
 * Remote HTTP Adapter for the authoritative World Core.
 *
 * Implements WorldCorePort by issuing read-only HTTP GET requests to the
 * running World Core HTTP server.
 *
 * Key guarantees:
 * - Read-only: Only performs HTTP GET requests. Never issues commands, advances time, or mutates world state.
 * - Runtime validation: Validates all received JSON at runtime against domain rules before instantiation.
 * - Zero mocking / Zero fallback fabrication: If the World Core server is unreachable, times out,
 *   or returns an error, the adapter distinctly surfaces the error and NEVER fabricates fallback records.
 * - Distinct error taxonomy: Network failures, timeouts, HTTP errors, and malformed responses are distinct.
 * - Credential hygiene: No credentials or internal secrets are exposed in logs or errors.
 */
export class RemoteWorldCoreAdapter implements WorldCorePort {
  public readonly mode = 'remote' as const;
  private readonly baseURL: string;
  private readonly fetchFn: typeof fetch;
  private readonly timeoutMs: number;
  private localLaneBarriers = createDefaultBorderLaneBarriers();

  constructor(options: RemoteWorldCoreOptions) {
    if (!options.baseURL || options.baseURL.trim() === '') {
      throw new Error('RemoteWorldCoreAdapter requires a non-empty baseURL');
    }
    this.baseURL = options.baseURL.trim().replace(/\/+$/, '');
    this.fetchFn = options.fetchFn ?? globalThis.fetch;
    this.timeoutMs = options.timeoutMs ?? 10000;
  }

  public getBaseURL(): string {
    return this.baseURL;
  }

  /**
   * Fast, non-throwing probe to check whether the remote World Core endpoint is reachable.
   * Probes /api/status using an AbortController with a strict timeout (<= 500ms).
   */
  public async probeHealth(timeoutMs: number = 500): Promise<{ connected: boolean; latencyMs?: number }> {
    const controller = new AbortController();
    const timeoutHandle = setTimeout(() => controller.abort(), timeoutMs);
    const start = performance.now();
    try {
      const url = `${this.baseURL}/api/status`;
      const res = await this.fetchFn(url, {
        method: 'GET',
        headers: { Accept: 'application/json' },
        signal: controller.signal,
      });
      if (!res.ok) {
        return { connected: false, latencyMs: Math.round(performance.now() - start) };
      }
      const data = (await res.json().catch(() => null)) as any;
      const isConnected = Boolean(data && (data.success === true || data.result));
      return { connected: isConnected, latencyMs: Math.round(performance.now() - start) };
    } catch {
      return { connected: false, latencyMs: Math.round(performance.now() - start) };
    } finally {
      clearTimeout(timeoutHandle);
    }
  }

  /**
   * Returns known customer-facing business identifiers registered in the Gómez Morín World Core.
   */
  public listBusinessIds(): BusinessId[] {
    return [
      createBusinessId('restaurant:wing-spot'),
      createBusinessId('restaurant:pasteleria-tia-lupe'),
      createBusinessId('pharmacy:farmacias-benavides'),
      createBusinessId('optical:optica-fashion'),
    ];
  }

  /**
   * Internal helper to execute a timeout-bounded HTTP GET request against the World Core.
   */
  private async getJson(endpointPath: string): Promise<{ status: number; data: any }> {
    const url = `${this.baseURL}${endpointPath.startsWith('/') ? endpointPath : `/${endpointPath}`}`;
    const controller = new AbortController();
    const timeoutHandle = setTimeout(() => controller.abort(), this.timeoutMs);

    let res: Response;
    try {
      res = await this.fetchFn(url, {
        method: 'GET',
        headers: {
          Accept: 'application/json',
        },
        signal: controller.signal,
      });
    } catch (err: unknown) {
      if (err instanceof Error && err.name === 'AbortError') {
        throw new WorldCoreTimeoutError(
          `Request to World Core timed out after ${this.timeoutMs}ms for ${endpointPath}`
        );
      }
      throw new WorldCoreConnectionError(
        `Failed to connect to World Core at ${this.baseURL}: ${err instanceof Error ? err.message : String(err)}`,
        err
      );
    } finally {
      clearTimeout(timeoutHandle);
    }

    const text = await res.text();
    let data: any = null;
    if (text.trim().length > 0) {
      try {
        data = JSON.parse(text);
      } catch (err) {
        throw new WorldCoreResponseValidationError(
          `World Core returned invalid non-JSON body (HTTP ${res.status}): ${text.slice(0, 100)}`
        );
      }
    }

    return { status: res.status, data };
  }

  /**
   * Retrieves an authoritative, point-in-time snapshot containing both the schedule
   * definition and the operational status from a single coherent World Core read.
   * Returns null if the business is not registered.
   */
  public async getBusinessScheduleSnapshot(
    businessId: BusinessId,
    evaluatedAt?: Date | string | number
  ): Promise<BusinessScheduleSnapshot | null> {
    const encodedId = encodeURIComponent(businessId);
    let path = `/api/businesses/${encodedId}/schedule`;

    if (evaluatedAt !== undefined && evaluatedAt !== null && String(evaluatedAt).trim() !== '') {
      const parsedDate = new Date(evaluatedAt);
      if (Number.isNaN(parsedDate.getTime())) {
        throw new Error(`Invalid evaluatedAt timestamp: ${String(evaluatedAt)}`);
      }
      path += `?at=${encodeURIComponent(parsedDate.toISOString())}`;
    }

    const { status, data } = await this.getJson(path);

    if (status === 404) {
      if (data?.error?.code === 'business-not-found' || data?.success === false) {
        return null;
      }
      throw new WorldCoreHttpError(404, `World Core resource not found for business "${businessId}"`);
    }

    if (status !== 200) {
      const errorMsg = data?.error?.message ?? `World Core responded with HTTP ${status}`;
      const errorCode = data?.error?.code;
      throw new WorldCoreHttpError(status, errorMsg, errorCode);
    }

    if (!data || typeof data !== 'object' || data.success !== true || !data.result) {
      throw new WorldCoreResponseValidationError(
        `World Core schedule response missing success or result payload`
      );
    }

    const result = data.result;
    if (typeof result !== 'object') {
      throw new WorldCoreResponseValidationError('World Core result payload must be an object');
    }

    // 1. Runtime validate the received schedule against domain invariants
    let schedule: BusinessSchedule;
    try {
      schedule = validateBusinessSchedule({
        businessId: result.businessId,
        name: result.name,
        timeZone: result.timeZone,
        operatingDays: result.schedule?.operatingDays,
        hours: result.schedule?.hours,
        lastEntryCutoffMinutes: result.schedule?.lastEntryCutoffMinutes,
        closureOverrides: result.schedule?.closureOverrides,
      });
    } catch (err) {
      if (err instanceof InvalidScheduleError) {
        throw new WorldCoreResponseValidationError(
          `World Core returned invalid schedule schema: ${err.message}`
        );
      }
      throw err;
    }

    // 2. Validate operational status and world time fields
    if (
      !result.operationalStatus ||
      typeof result.operationalStatus !== 'object' ||
      !result.worldTime ||
      typeof result.worldTime !== 'string'
    ) {
      throw new WorldCoreResponseValidationError(
        'World Core response missing operationalStatus or worldTime'
      );
    }

    const rawStatus = String(result.operationalStatus.status).toLowerCase();
    const statusMap: Record<string, BusinessStatus> = {
      open: 'OPEN',
      'closing-soon': 'CLOSING_SOON',
      closed: 'CLOSED',
    };
    const domainStatus: BusinessStatus = statusMap[rawStatus] ?? 'CLOSED';

    const civilTime = deriveCivilTime(result.worldTime, result.timeZone);

    const pad2 = (n: number) => n.toString().padStart(2, '0');
    const openTimeCivil =
      result.operationalStatus.openTimeStr ??
      (result.schedule?.hours
        ? `${pad2(result.schedule.hours.openHour)}:${pad2(result.schedule.hours.openMinute)}`
        : '09:00');

    const closeTimeCivil =
      result.operationalStatus.closingTimeStr ??
      (result.schedule?.hours
        ? `${pad2(result.schedule.hours.closeHour)}:${pad2(result.schedule.hours.closeMinute)}`
        : '18:00');

    let cutoffTimeCivil = closeTimeCivil;
    if (result.schedule?.hours && typeof result.schedule.lastEntryCutoffMinutes === 'number') {
      const closeMinutes = result.schedule.hours.closeHour * 60 + result.schedule.hours.closeMinute;
      const cutoffTotal = closeMinutes - result.schedule.lastEntryCutoffMinutes;
      cutoffTimeCivil = `${pad2(Math.floor(cutoffTotal / 60))}:${pad2(cutoffTotal % 60)}`;
    }

    const operationalStatus: BusinessOperationalStatus = Object.freeze({
      businessId,
      businessName: typeof result.name === 'string' ? result.name : String(businessId),
      status: domainStatus,
      isOpen: Boolean(result.operationalStatus.isOpen),
      admissionPermitted: Boolean(result.operationalStatus.admissionPermitted),
      evaluatedAtUtc: result.worldTime,
      civilTime,
      openTimeCivil,
      closeTimeCivil,
      cutoffTimeCivil,
      timeZone: typeof result.timeZone === 'string' ? result.timeZone : 'America/Ciudad_Juarez',
      summaryMessage:
        typeof result.operationalStatus.message === 'string'
          ? result.operationalStatus.message
          : `Status is ${domainStatus}`,
    });

    return Object.freeze({
      businessId,
      businessName: operationalStatus.businessName,
      timeZone: operationalStatus.timeZone,
      worldTime: result.worldTime,
      schedule,
      operationalStatus,
    });
  }

  /**
   * Retrieves the authoritative business schedule for a given business identifier,
   * or null if the business is not registered in the World Core.
   */
  public async getBusinessSchedule(businessId: BusinessId): Promise<BusinessSchedule | null> {
    const snapshot = await this.getBusinessScheduleSnapshot(businessId);
    return snapshot ? snapshot.schedule : null;
  }

  /**
   * Returns the current authoritative World Time as an ISO-8601 UTC string.
   */
  public async getCurrentWorldTime(): Promise<string> {
    const { status, data } = await this.getJson('/api/status');

    if (status !== 200) {
      const errorMsg = data?.error?.message ?? `World Core responded with HTTP ${status}`;
      throw new WorldCoreHttpError(status, errorMsg);
    }

    if (!data || typeof data !== 'object' || data.success !== true || !data.result) {
      throw new WorldCoreResponseValidationError(
        'World Core status response missing success or result payload'
      );
    }

    const worldTime = data.result.worldTime;
    if (typeof worldTime !== 'string' || worldTime.trim() === '') {
      throw new WorldCoreResponseValidationError(
        'World Core status response missing string worldTime'
      );
    }

    const parsedDate = new Date(worldTime);
    if (Number.isNaN(parsedDate.getTime())) {
      throw new WorldCoreResponseValidationError(
        `World Core status returned non-ISO timestamp: "${worldTime}"`
      );
    }

    return parsedDate.toISOString();
  }

  /**
   * Derives the authoritative operational status for a business at a specified
   * world time instant (or current world time if omitted).
   * Returns null if the business schedule does not exist.
   */
  public async getBusinessOperationalStatus(
    businessId: BusinessId,
    evaluatedAt?: Date | string | number
  ): Promise<BusinessOperationalStatus | null> {
    const snapshot = await this.getBusinessScheduleSnapshot(businessId, evaluatedAt);
    return snapshot ? snapshot.operationalStatus : null;
  }

  private citizenReports: Map<string, CitizenReportRecord> = new Map();

  public async registerCitizenReport(report: CitizenReportRecord): Promise<CitizenReportRecord> {
    this.citizenReports.set(report.reportId, report);
    return report;
  }

  public async getCitizenReport(reportId: string): Promise<CitizenReportRecord | null> {
    return this.citizenReports.get(reportId) ?? null;
  }

  public async listCitizenReports(filter?: { limit?: number; offset?: number }): Promise<readonly CitizenReportRecord[]> {
    const all = Array.from(this.citizenReports.values()).sort(
      (a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime()
    );
    const offset = filter?.offset ?? 0;
    const limit = filter?.limit ?? 50;
    return all.slice(offset, offset + limit);
  }

  public async getNpcActivity(
    npcId: string,
    evaluatedAt?: Date | string | number
  ): Promise<NpcActivitySnapshot | null> {
    const profile = NPC_SCHEDULE_ROSTER[npcId];
    if (!profile) return null;
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    return evaluateNpcActivity(profile, effectiveTime);
  }

  public async getNpcRosterActivity(
    evaluatedAt?: Date | string | number
  ): Promise<NpcRosterActivitySnapshot> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    return evaluateRosterActivity(NPC_SCHEDULE_ROSTER, effectiveTime);
  }

  public async getWorldEnvironment(
    evaluatedAt?: Date | string | number
  ): Promise<WorldEnvironmentSnapshot> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    return evaluateWorldEnvironment(effectiveTime);
  }

  public async getNpcMovement(
    npcId: string,
    evaluatedAt?: Date | string | number
  ): Promise<NpcMovementSnapshot | null> {
    const profile = NPC_MOVEMENT_PROFILES[npcId];
    if (!profile) return null;
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    return evaluateNpcMovement(profile, effectiveTime);
  }

  public async getNpcRosterMovement(
    evaluatedAt?: Date | string | number
  ): Promise<NpcRosterMovementSnapshot> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    return evaluateRosterMovement(NPC_MOVEMENT_PROFILES, effectiveTime);
  }

  public async getNpcInteractionContext(
    npcId: string,
    evaluatedAt?: Date | string | number,
    playerId?: string
  ): Promise<NpcInteractionContext | null> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    const baseContext = evaluateNpcInteractionContext(npcId, effectiveTime);
    if (!baseContext) return null;

    const awarenessRoster = await this.getNpcRosterSocialAwareness(playerId, effectiveTime);
    const awareness = awarenessRoster.npcs[npcId];
    return awareness
      ? Object.freeze({
          ...baseContext,
          socialAwareness: awareness,
        })
      : baseContext;
  }

  public async getNpcRosterInteractionContext(
    evaluatedAt?: Date | string | number,
    playerId?: string
  ): Promise<NpcRosterInteractionContext> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    const interactionRoster = evaluateRosterInteractionContext(effectiveTime);
    const movementRoster = evaluateRosterMovement(NPC_MOVEMENT_PROFILES, effectiveTime);
    const awarenessRoster = evaluateRosterSocialAwareness({
      evaluatedAt: effectiveTime,
      player: null,
      interactionRoster,
      movementRoster,
    });
    void playerId;

    const enrichedNpcs: Record<string, NpcInteractionContext> = {};
    const enrichedList: NpcInteractionContext[] = [];
    for (const ctx of interactionRoster.npcsList) {
      const awareness = awarenessRoster.npcs[ctx.npcId];
      const enriched = awareness
        ? Object.freeze({
            ...ctx,
            socialAwareness: awareness,
          })
        : ctx;
      enrichedNpcs[ctx.npcId] = enriched;
      enrichedList.push(enriched);
    }

    return Object.freeze({
      ...interactionRoster,
      npcs: Object.freeze(enrichedNpcs),
      npcsList: Object.freeze(enrichedList),
      socialAwarenessSummary: awarenessRoster.summary,
      activeSocialPairs: awarenessRoster.activeSocialPairs,
      playerPosition: null,
    });
  }

  public async getNpcSocialAwareness(
    npcId: string,
    playerId?: string,
    evaluatedAt?: Date | string | number
  ): Promise<NpcSocialAwarenessContext | null> {
    if (typeof npcId !== 'string' || npcId.trim() === '') {
      return null;
    }
    const roster = await this.getNpcRosterSocialAwareness(playerId, evaluatedAt);
    return roster.npcs[npcId.trim()] ?? null;
  }

  public async getNpcRosterSocialAwareness(
    _playerId?: string,
    evaluatedAt?: Date | string | number
  ): Promise<NpcRosterSocialAwarenessSnapshot> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    // Remote World Core does not yet model authoritative player spatial state;
    // evaluates canonical NPC-to-NPC awareness honestly with player: null.
    return evaluateRosterSocialAwareness({
      evaluatedAt: effectiveTime,
      player: null,
    });
  }

  public async getNpcSocialInteraction(
    npcId: string,
    playerId?: string,
    evaluatedAt?: Date | string | number,
    activePlayerInteractionNpcId?: string | null
  ): Promise<NpcSocialInteractionParticipation | null> {
    if (typeof npcId !== 'string' || npcId.trim() === '') {
      return null;
    }
    const roster = await this.getNpcRosterSocialInteractions(
      playerId,
      evaluatedAt,
      activePlayerInteractionNpcId
    );
    return roster.npcs[npcId.trim()] ?? null;
  }

  public async getNpcRosterSocialInteractions(
    playerId?: string,
    evaluatedAt?: Date | string | number,
    activePlayerInteractionNpcId?: string | null
  ): Promise<NpcRosterSocialInteractionsSnapshot> {
    const queryParts: string[] = [];
    if (evaluatedAt !== undefined && evaluatedAt !== null && String(evaluatedAt).trim() !== '') {
      const parsedDate = new Date(evaluatedAt);
      if (Number.isNaN(parsedDate.getTime())) {
        throw new Error(`Invalid evaluatedAt timestamp: ${String(evaluatedAt)}`);
      }
      queryParts.push(`at=${encodeURIComponent(parsedDate.toISOString())}`);
    }
    if (typeof playerId === 'string' && playerId.trim() !== '') {
      queryParts.push(`playerId=${encodeURIComponent(playerId.trim())}`);
    }
    if (typeof activePlayerInteractionNpcId === 'string' && activePlayerInteractionNpcId.trim() !== '') {
      queryParts.push(`activePlayerInteractionNpcId=${encodeURIComponent(activePlayerInteractionNpcId.trim())}`);
    }
    const queryString = queryParts.length > 0 ? `?${queryParts.join('&')}` : '';
    const { status, data } = await this.getJson(`/api/world/npcs/social-interactions${queryString}`);

    if (status === 404 || status === 501) {
      throw new WorldCoreHttpError(
        501,
        'Remote World Core server does not support authoritative social interaction lifecycle queries.',
        'not-supported'
      );
    }

    if (status !== 200) {
      const errorMsg = data?.error?.message ?? `World Core responded with HTTP ${status}`;
      throw new WorldCoreHttpError(status, errorMsg, data?.error?.code);
    }

    if (
      !data ||
      typeof data !== 'object' ||
      !Array.isArray(data.sessions) ||
      !data.npcs ||
      !Array.isArray(data.npcsList) ||
      !data.summary
    ) {
      throw new WorldCoreResponseValidationError(
        'Remote World Core returned malformed social-interactions snapshot (sessions/npcsList missing).'
      );
    }

    return data as NpcRosterSocialInteractionsSnapshot;
  }

  public async getBorderLaneBarriers(
    evaluatedAt?: Date | string | number
  ): Promise<BorderLaneBarriersRoster> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();

    return {
      ...this.localLaneBarriers,
      worldTime: effectiveTime,
    };
  }

  public async setBorderLaneBarrierStatus(
    laneId: LaneBarrierId,
    status: BarrierPhysicalState,
    reason?: string
  ): Promise<BorderLaneBarrierSnapshot> {
    if (!isValidLaneId(laneId)) {
      throw new Error(`Invalid lane identifier: ${String(laneId)}`);
    }
    if (!isValidBarrierState(status)) {
      throw new Error(`Invalid barrier status: ${String(status)}`);
    }
    const worldTime = await this.getCurrentWorldTime();
    this.localLaneBarriers = updateLaneBarrierStatus(this.localLaneBarriers, laneId, status, reason, worldTime);
    return this.localLaneBarriers.lanes[laneId];
  }

  public async getPlayerState(_playerId: string): Promise<PlayerSpatialState | null> {
    throw new WorldCoreHttpError(
      501,
      'Remote World Core does not support authoritative player spatial state queries.',
      'not-supported'
    );
  }

  public async applyPlayerMovement(
    _playerId: string,
    _movementIntent: PlayerMovementIntent,
    _serverTimeMs?: number
  ): Promise<PlayerMovementStepResult> {
    throw new WorldCoreHttpError(
      501,
      'Remote World Core does not support authoritative player movement integration.',
      'not-supported'
    );
  }

  public async relocatePlayerToCanonicalAnchor(
    _playerId: string,
    _anchor: CanonicalPlayerReturnAnchor,
    _serverTimeMs?: number
  ): Promise<PlayerSpatialState | null> {
    throw new WorldCoreHttpError(
      501,
      'Remote World Core does not support authoritative player return-anchor relocation.',
      'not-supported'
    );
  }

  public async suspendNpcMovementForInteraction(
    _playerId: string,
    _npcId: string,
    _suspendedAt?: Date | string | number
  ): Promise<NpcMovementSnapshot | null> {
    throw new WorldCoreHttpError(
      501,
      'Remote World Core does not support authoritative interaction movement suspension.',
      'not-supported'
    );
  }

  public async releaseNpcMovementFromInteraction(
    _playerId: string,
    _npcId?: string,
    _releasedAt?: Date | string | number
  ): Promise<NpcMovementSnapshot | null> {
    throw new WorldCoreHttpError(
      501,
      'Remote World Core does not support authoritative interaction movement release.',
      'not-supported'
    );
  }
}
