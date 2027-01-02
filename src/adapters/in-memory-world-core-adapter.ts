import { existsSync, mkdirSync, readFileSync, writeFileSync, renameSync } from 'node:fs';
import { dirname } from 'node:path';
import { BusinessId, createBusinessId } from '../domain/business-id.js';
import { BusinessSchedule, validateBusinessSchedule } from '../domain/business-schedule.js';
import {
  BusinessOperationalStatus,
  evaluateBusinessOperationalStatus,
} from '../domain/operational-status.js';
import {
  CitizenReportRecord,
  normalizeCitizenReportRecord,
} from '../domain/citizen-report.js';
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
  EvaluateAutonomousMovementOptions,
  NpcInteractionPauseInterval,
  isPlayerInsideOpticaInterior,
} from '../domain/npc-autonomous-locomotion.js';
import { MAX_INTERACTION_DISTANCE_METERS } from '../domain/npc-interaction-validation.js';
import {
  evaluateNpcInteractionContext,
  evaluateRosterInteractionContext,
  NpcInteractionContext,
  NpcRosterInteractionContext,
} from '../domain/npc-interaction-context.js';
import {
  evaluateRosterSocialAwareness,
  NpcRosterSocialAwarenessSnapshot,
  NpcSocialAwarenessContext,
} from '../domain/npc-social-awareness.js';
import {
  evaluateRosterSocialInteractions,
  NpcRosterSocialInteractionsSnapshot,
  NpcSocialInteractionParticipation,
} from '../domain/npc-social-interaction.js';
import {
  CanonicalPlayerReturnAnchor,
  DEFAULT_PLAYER_ID,
  PlayerMovementIntent,
  PlayerMovementStepResult,
  PlayerSpatialState,
  UnauthorizedPlayerIdentityError,
  applyAuthoritativePlayerMovement,
  createInitialPlayerState,
  resolveCanonicalReturnAnchorPosition,
} from '../domain/player-movement.js';
import {
  EL_RIMAN_NPC_ID,
  ElRimanWorldStateSnapshot,
  buildElRimanActivitySnapshot,
  buildElRimanInteractionContext,
  buildElRimanMovementSnapshot,
  evaluateElRimanWorldState,
} from '../domain/el-riman-character.js';
import {
  EL_YURI_NPC_ID,
  ElYuriWorldStateSnapshot,
  buildElYuriActivitySnapshot,
  buildElYuriInteractionContext,
  buildElYuriMovementSnapshot,
  evaluateElYuriWorldState,
} from '../domain/el-yuri-character.js';
import {
  EL_GUERO_MUSTANG_NPC_ID,
  ElGueroMustangWorldStateSnapshot,
  buildElGueroMustangActivitySnapshot,
  buildElGueroMustangInteractionContext,
  buildElGueroMustangMovementSnapshot,
  evaluateElGueroMustangWorldState,
} from '../domain/el-guero-mustang-character.js';
import {
  CECY_NPC_ID,
  CECY_PLACE_ID,
  buildCecyActivitySnapshot,
  buildCecyInteractionContext,
  buildCecyMovementSnapshot,
  ESTEBAN_NPC_ID,
  ESTEBAN_PLACE_ID,
  buildEstebanActivitySnapshot,
  buildEstebanInteractionContext,
  buildEstebanMovementSnapshot,
} from '../domain/business-attendant.js';
import {
  EL_SENOR_NPC_ID,
  EL_SENOR_TEST_MODE,
  ElSenorWorldStateSnapshot,
  buildElSenorActivitySnapshot,
  buildElSenorInteractionContext,
  buildElSenorMovementSnapshot,
  deriveElSenorNightKey,
  evaluateElSenorWorldState,
} from '../domain/el-senor-de-los-suelos-character.js';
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

export interface InMemoryWorldCoreOptions {
  readonly initialSchedules?: readonly BusinessSchedule[];
  readonly persistenceFilePath?: string | null;
  readonly persistencePath?: string | null;
  readonly nowFn?: () => number;
  readonly initialPauseIntervals?: Readonly<Record<string, readonly NpcInteractionPauseInterval[]>>;
}

/**
 * Clearly labeled Development Fixture & In-Memory Adapter for the World Core.
 *
 * Current World Core status:
 * The pre-existing repository does not expose an active, callable HTTP or RPC interface
 * for business operating hours and operational status queries.
 * This adapter serves as a documented development fixture fulfilling the WorldCorePort
 * contract using verified domain fixtures grounded in the Ciudad Juárez regional setting.
 *
 * Connecting a real World Core will simply require writing an HTTP or RPC adapter
 * implementing the same WorldCorePort boundary once the World Core exposes the endpoint.
 */
export class InMemoryWorldCoreAdapter implements WorldCorePort {
  public readonly mode = 'in-memory' as const;
  private schedules: Map<string, BusinessSchedule> = new Map();
  private simulatedWorldTime: string | null = null;
  private simulatedClockStartMs: number | null = null;
  private simulatedClockAnchorRealMs: number | null = null;
  private simulatedClockScale: number = 0;
  private simulatedClockPaused: boolean = false;
  private citizenReports: Map<string, CitizenReportRecord> = new Map();
  private persistenceFilePath: string | null = null;
  private laneBarriers: BorderLaneBarriersRoster = createDefaultBorderLaneBarriers();
  private players: Map<string, PlayerSpatialState> = new Map();
  private interactionPauseIntervals: Map<string, NpcInteractionPauseInterval[]> = new Map();
  /**
   * El Señor de Los Suelos, first-night tracking: night key (YYYY-MM-DD) →
   * whether that night was the first-night surface entry. The first night
   * ever evaluated fixes `true` for its date; every later night fixes
   * `false`. The value is frozen per night so repeated evaluations mid-night
   * cannot flip it. A server restart repeats the surface walk once for the
   * next evaluated night — acceptable, and useful for tests.
   */
  private elSenorFirstNightByDate: Map<string, boolean> = new Map();
  /**
   * El Señor de Los Suelos, test-mode arrival anchor (epoch ms). Fixed on the
   * first getElSenorWorldState call while EL_SENOR_TEST_MODE is true:
   * anchor = Date.now() + 30000, so the visit starts 30 s after the first
   * evaluation instead of at 23:50:00 local.
   */
  private elSenorTestArrivalAnchorMs: number | null = null;
  private readonly nowFn: () => number;

  constructor(optionsOrSchedules?: readonly BusinessSchedule[] | InMemoryWorldCoreOptions) {
    let schedules: readonly BusinessSchedule[] | undefined;
    let customNowFn: (() => number) | undefined;
    let initialPauses: Readonly<Record<string, readonly NpcInteractionPauseInterval[]>> | undefined;
    if (Array.isArray(optionsOrSchedules)) {
      schedules = optionsOrSchedules;
    } else if (optionsOrSchedules && typeof optionsOrSchedules === 'object') {
      const opts = optionsOrSchedules as InMemoryWorldCoreOptions;
      schedules = opts.initialSchedules;
      this.persistenceFilePath = opts.persistenceFilePath ?? opts.persistencePath ?? null;
      customNowFn = opts.nowFn;
      initialPauses = opts.initialPauseIntervals;
    }
    this.nowFn = customNowFn ?? (() => Date.now());

    if (schedules && schedules.length > 0) {
      for (const s of schedules) {
        this.schedules.set(s.businessId, s);
      }
      this.players.set(DEFAULT_PLAYER_ID, createInitialPlayerState(DEFAULT_PLAYER_ID, this.nowFn()));
    } else {
      this.resetToDefaults();
    }

    if (initialPauses) {
      for (const [npcId, list] of Object.entries(initialPauses)) {
        if (Array.isArray(list)) {
          this.interactionPauseIntervals.set(npcId, list.map((item) => Object.freeze({ ...item })));
        }
      }
    }

    this.loadReportsFromDisk();
  }

  private loadReportsFromDisk(): void {
    if (!this.persistenceFilePath) return;
    try {
      if (existsSync(this.persistenceFilePath)) {
        const raw = readFileSync(this.persistenceFilePath, 'utf-8');
        const list = JSON.parse(raw);
        if (Array.isArray(list)) {
          for (const item of list) {
            if (item && typeof item.reportId === 'string') {
              const normalized = normalizeCitizenReportRecord(item);
              this.citizenReports.set(normalized.reportId, normalized);
            }
          }
        }
      }
    } catch {
      // Graceful fallback to memory on read error
    }
  }

  private saveReportsToDisk(): void {
    if (!this.persistenceFilePath) return;
    try {
      const dir = dirname(this.persistenceFilePath);
      if (!existsSync(dir)) {
        mkdirSync(dir, { recursive: true });
      }
      const data = JSON.stringify(Array.from(this.citizenReports.values()), null, 2);
      const tempPath = `${this.persistenceFilePath}.tmp.${Date.now()}`;
      writeFileSync(tempPath, data, 'utf-8');
      renameSync(tempPath, this.persistenceFilePath);
    } catch {
      // Gracefully ignore write errors
    }
  }

  /**
   * Resets schedules to the canonical Ciudad Juárez development fixtures.
   */
  public resetToDefaults(): void {
    this.schedules.clear();

    const wingSpot = validateBusinessSchedule({
      businessId: 'restaurant:wing-spot',
      name: 'Wing Spot Gómez Morín',
      timeZone: 'America/Ciudad_Juarez',
      operatingDays: [1, 2, 3, 4, 5, 6], // Mon-Sat (closed Sunday)
      hours: {
        openHour: 9,
        openMinute: 0,
        closeHour: 18,
        closeMinute: 0,
      },
      lastEntryCutoffMinutes: 15,
    });

    const tiaLupe = validateBusinessSchedule({
      businessId: 'restaurant:pasteleria-tia-lupe',
      name: 'Pastelerías La Tía Lupe',
      timeZone: 'America/Ciudad_Juarez',
      operatingDays: [0, 1, 2, 3, 4, 5, 6], // Everyday
      hours: {
        openHour: 8,
        openMinute: 30,
        closeHour: 20,
        closeMinute: 0,
      },
      lastEntryCutoffMinutes: 15,
    });

    const farmaciasBenavides = validateBusinessSchedule({
      businessId: 'pharmacy:farmacias-benavides',
      name: 'Farmacias Benavides',
      timeZone: 'America/Ciudad_Juarez',
      operatingDays: [1, 2, 3, 4, 5, 6], // Mon-Sat (closed Sunday)
      hours: {
        openHour: 7,
        openMinute: 0,
        closeHour: 22,
        closeMinute: 0,
      },
      lastEntryCutoffMinutes: 0,
    });

    const opticaFashion = validateBusinessSchedule({
      businessId: 'optical:optica-fashion',
      name: 'Óptica Fashion',
      timeZone: 'America/Ciudad_Juarez',
      operatingDays: [1, 2, 3, 4, 5, 6], // Mon-Sat (closed Sunday)
      hours: {
        openHour: 9,
        openMinute: 0,
        closeHour: 17,
        closeMinute: 0,
      },
      lastEntryCutoffMinutes: 0,
    });

    const farmaciaJuarez = validateBusinessSchedule({
      businessId: 'pharmacy:farmacia-juarez',
      name: 'Farmacia Juárez',
      timeZone: 'America/Ciudad_Juarez',
      operatingDays: [0, 1, 2, 3, 4, 5], // Mon-Fri & Sunday (closed Saturday)
      hours: {
        openHour: 8,
        openMinute: 0,
        closeHour: 20,
        closeMinute: 0,
      },
      hoursByDay: {
        0: { openHour: 8, openMinute: 0, closeHour: 16, closeMinute: 0 }, // Sunday 8AM-4PM
      },
      lastEntryCutoffMinutes: 0,
    });

    const dentalMexico = validateBusinessSchedule({
      businessId: 'dental:dental-mexico',
      name: 'Dental México',
      timeZone: 'America/Ciudad_Juarez',
      operatingDays: [1, 2, 3, 4, 5, 6], // Mon-Sat (closed Sunday)
      hours: {
        openHour: 9,
        openMinute: 0,
        closeHour: 17,
        closeMinute: 0,
      },
      hoursByDay: {
        6: { openHour: 9, openMinute: 0, closeHour: 15, closeMinute: 0 }, // Saturday 9AM-3PM
      },
      lastEntryCutoffMinutes: 0,
    });

    const casaCambioJuarezSur = validateBusinessSchedule({
      businessId: 'exchange:casa-cambio-juarez-sur',
      name: 'Casa de Cambio (Av. Juárez)',
      timeZone: 'America/Ciudad_Juarez',
      operatingDays: [0, 1, 2, 3, 4, 5, 6], // 24/7
      hours: {
        openHour: 0,
        openMinute: 0,
        closeHour: 23,
        closeMinute: 59,
      },
      is24Hours: true,
      lastEntryCutoffMinutes: 0,
    });

    const mexicoMagico = validateBusinessSchedule({
      businessId: 'cafe:mexico-magico',
      name: 'México Mágico',
      timeZone: 'America/Ciudad_Juarez',
      operatingDays: [0, 1, 2, 3, 4, 5, 6], // Sunday through Saturday
      hours: {
        openHour: 8,
        openMinute: 0,
        closeHour: 22,
        closeMinute: 0,
      },
      hoursByDay: {
        5: { openHour: 8, openMinute: 0, closeHour: 24, closeMinute: 0 }, // Friday 8:00 AM - 12:00 AM
        6: { openHour: 8, openMinute: 0, closeHour: 24, closeMinute: 0 }, // Saturday 8:00 AM - 12:00 AM
      },
      lastEntryCutoffMinutes: 0,
    });

    const laEsquinaDeChihuas = validateBusinessSchedule({
      businessId: 'restaurant:la-esquina-de-chihuas',
      name: 'La Esquina de Chihuas',
      timeZone: 'America/Ciudad_Juarez',
      operatingDays: [0, 1, 2, 3, 4, 5, 6], // Sunday through Saturday
      hours: {
        openHour: 13,
        openMinute: 0,
        closeHour: 2,
        closeMinute: 0,
      },
      crossesMidnight: true,
      lastEntryCutoffMinutes: 0,
    });

    const laEsquinaDeChihuasInnerDoors = validateBusinessSchedule({
      businessId: 'restaurant:la-esquina-de-chihuas-inner-doors',
      name: 'La Esquina de Chihuas (Puertas Negras Pasillo)',
      timeZone: 'America/Ciudad_Juarez',
      operatingDays: [0, 1, 2, 3, 4, 5, 6], // Sunday through Saturday
      hours: {
        openHour: 12,
        openMinute: 59,
        closeHour: 2,
        closeMinute: 1,
      },
      crossesMidnight: true,
      lastEntryCutoffMinutes: 0,
    });

    const eastBridgeOfficesParking = validateBusinessSchedule({
      businessId: 'government:bridge-east-offices-parking',
      name: 'Estacionamiento Oficinas del Puente (Lado Este)',
      timeZone: 'America/Ciudad_Juarez',
      operatingDays: [1, 2, 3, 4, 5], // Monday through Friday
      hours: {
        openHour: 8,
        openMinute: 0,
        closeHour: 17,
        closeMinute: 0,
      },
      lastEntryCutoffMinutes: 0,
    });

    this.schedules.set(wingSpot.businessId, wingSpot);
    this.schedules.set(tiaLupe.businessId, tiaLupe);
    this.schedules.set(farmaciasBenavides.businessId, farmaciasBenavides);
    this.schedules.set(opticaFashion.businessId, opticaFashion);
    this.schedules.set(farmaciaJuarez.businessId, farmaciaJuarez);
    this.schedules.set(dentalMexico.businessId, dentalMexico);
    this.schedules.set(casaCambioJuarezSur.businessId, casaCambioJuarezSur);
    this.schedules.set(mexicoMagico.businessId, mexicoMagico);
    this.schedules.set(laEsquinaDeChihuas.businessId, laEsquinaDeChihuas);
    this.schedules.set(laEsquinaDeChihuasInnerDoors.businessId, laEsquinaDeChihuasInnerDoors);
    this.schedules.set(eastBridgeOfficesParking.businessId, eastBridgeOfficesParking);
    this.simulatedWorldTime = null;
    this.simulatedClockStartMs = null;
    this.simulatedClockAnchorRealMs = null;
    this.simulatedClockScale = 0;
    this.simulatedClockPaused = false;
    this.players.clear();
    this.players.set(DEFAULT_PLAYER_ID, createInitialPlayerState(DEFAULT_PLAYER_ID, this.nowFn()));
  }

  /**
   * Allows setting a simulated authoritative world time (frozen instant) for testing or demo purposes.
   */
  public setSimulatedWorldTime(isoString: string | null): void {
    this.simulatedWorldTime = isoString;
    this.simulatedClockStartMs = null;
    this.simulatedClockAnchorRealMs = null;
    this.simulatedClockScale = 0;
    this.simulatedClockPaused = false;
  }

  /**
   * Configures a deterministic simulated World Clock for manual acceptance testing and accelerated
   * test-day runs without modifying any authoritative business schedule or NPC routine definitions.
   */
  public setSimulatedClock(options: {
    readonly simulatedTime: string | null;
    readonly timeScale?: number;
    readonly paused?: boolean;
  }): {
    readonly isSimulated: boolean;
    readonly currentWorldTime: string;
    readonly timeScale: number;
    readonly paused: boolean;
  } {
    if (options.simulatedTime === null) {
      this.setSimulatedWorldTime(null);
      return {
        isSimulated: false,
        currentWorldTime: new Date(this.nowFn()).toISOString(),
        timeScale: 1,
        paused: false,
      };
    }

    const parsedMs = Date.parse(options.simulatedTime);
    if (Number.isNaN(parsedMs)) {
      throw new Error(`Invalid simulatedTime timestamp: "${options.simulatedTime}"`);
    }

    const scale =
      typeof options.timeScale === 'number' && Number.isFinite(options.timeScale) && options.timeScale >= 0
        ? Math.min(3600, options.timeScale)
        : 1;
    const paused = Boolean(options.paused) || scale === 0;

    this.simulatedWorldTime = null;
    this.simulatedClockStartMs = parsedMs;
    this.simulatedClockAnchorRealMs = this.nowFn();
    this.simulatedClockScale = paused ? 0 : scale;
    this.simulatedClockPaused = paused;

    return this.getSimulatedClockStatus();
  }

  public getSimulatedClockStatus(): {
    readonly isSimulated: boolean;
    readonly currentWorldTime: string;
    readonly timeScale: number;
    readonly paused: boolean;
  } {
    if (this.simulatedClockStartMs !== null && this.simulatedClockAnchorRealMs !== null) {
      const realElapsedMs = Math.max(0, this.nowFn() - this.simulatedClockAnchorRealMs);
      const effectiveMs = this.simulatedClockPaused
        ? this.simulatedClockStartMs
        : this.simulatedClockStartMs + realElapsedMs * this.simulatedClockScale;
      return {
        isSimulated: true,
        currentWorldTime: new Date(effectiveMs).toISOString(),
        timeScale: this.simulatedClockScale,
        paused: this.simulatedClockPaused,
      };
    }
    if (this.simulatedWorldTime) {
      return {
        isSimulated: true,
        currentWorldTime: this.simulatedWorldTime,
        timeScale: 0,
        paused: true,
      };
    }
    return {
      isSimulated: false,
      currentWorldTime: new Date(this.nowFn()).toISOString(),
      timeScale: 1,
      paused: false,
    };
  }

  /**
   * Registers or updates a schedule fixture in memory.
   */
  public registerSchedule(schedule: BusinessSchedule): void {
    this.schedules.set(schedule.businessId, schedule);
  }

  /**
   * Lists all currently registered business IDs.
   */
  public listBusinessIds(): BusinessId[] {
    return Array.from(this.schedules.keys()).map((id) => createBusinessId(id));
  }

  public async getBusinessSchedule(businessId: BusinessId): Promise<BusinessSchedule | null> {
    const found = this.schedules.get(businessId);
    return found ?? null;
  }

  public async getCurrentWorldTime(): Promise<string> {
    if (this.simulatedClockStartMs !== null && this.simulatedClockAnchorRealMs !== null) {
      const realElapsedMs = Math.max(0, this.nowFn() - this.simulatedClockAnchorRealMs);
      const effectiveMs = this.simulatedClockPaused
        ? this.simulatedClockStartMs
        : this.simulatedClockStartMs + realElapsedMs * this.simulatedClockScale;
      return new Date(effectiveMs).toISOString();
    }
    if (this.simulatedWorldTime) {
      return this.simulatedWorldTime;
    }
    return new Date().toISOString();
  }

  /**
   * Health probe for in-memory development fixture.
   * Reports fixture status with zero network latency.
   */
  public async probeHealth(): Promise<{ connected: boolean; latencyMs: number }> {
    return { connected: true, latencyMs: 0 };
  }

  public async getBusinessOperationalStatus(
    businessId: BusinessId,
    evaluatedAt?: Date | string | number
  ): Promise<BusinessOperationalStatus | null> {
    const snapshot = await this.getBusinessScheduleSnapshot(businessId, evaluatedAt);
    return snapshot ? snapshot.operationalStatus : null;
  }

  public async getBusinessScheduleSnapshot(
    businessId: BusinessId,
    evaluatedAt?: Date | string | number
  ): Promise<BusinessScheduleSnapshot | null> {
    const schedule = await this.getBusinessSchedule(businessId);
    if (!schedule) {
      return null;
    }

    let effectiveTime: string;
    if (evaluatedAt !== undefined && evaluatedAt !== null && String(evaluatedAt).trim() !== '') {
      const parsedDate = new Date(evaluatedAt);
      if (!Number.isNaN(parsedDate.getTime())) {
        effectiveTime = parsedDate.toISOString();
      } else {
        effectiveTime = await this.getCurrentWorldTime();
      }
    } else {
      effectiveTime = await this.getCurrentWorldTime();
    }

    let operationalStatus = evaluateBusinessOperationalStatus(schedule, effectiveTime);

    // Increment 5.23.2: Single authoritative business lifecycle & shutter synchronization for Óptica Fashion
    if (businessId === 'optical:optica-fashion') {
      const valeriaProfile = NPC_MOVEMENT_PROFILES['valeria-optica-attendant'];
      if (valeriaProfile) {
        const valeriaSnap = evaluateNpcMovement(
          valeriaProfile,
          effectiveTime,
          this.buildMovementOptions(DEFAULT_PLAYER_ID)
        );
        const lifecycleState = valeriaSnap.businessLifecycleState;
        const shutterClosedPermitted = valeriaSnap.shutterClosedPermitted ?? !operationalStatus.isOpen;

        if (lifecycleState === 'closing_pending') {
          operationalStatus = Object.freeze({
            ...operationalStatus,
            status: 'CLOSING_SOON',
            availabilityState: 'CLOSING_SOON',
            isOpen: false,
            admissionPermitted: false,
            businessLifecycleState: lifecycleState,
            shutterClosedPermitted: false,
            summaryMessage: `${schedule.name} is closing; shutter remains open until staff return inside and the storefront is clear.`,
            localizedSummary: Object.freeze({
              en: `${schedule.name} is closing; shutter remains open until staff return inside and the storefront is clear.`,
              es: `${schedule.name} está cerrando; la cortina permanece abierta hasta que el personal regrese al interior y el acceso quede libre.`,
            }),
          });
        } else {
          operationalStatus = Object.freeze({
            ...operationalStatus,
            ...(lifecycleState !== undefined ? { businessLifecycleState: lifecycleState } : {}),
            shutterClosedPermitted,
          });
        }
      }
    }

    return Object.freeze({
      businessId,
      businessName: schedule.name,
      timeZone: schedule.timeZone,
      worldTime: effectiveTime,
      schedule,
      operationalStatus,
    });
  }

  public async registerCitizenReport(report: CitizenReportRecord): Promise<CitizenReportRecord> {
    const normalized = normalizeCitizenReportRecord(report);
    this.citizenReports.set(normalized.reportId, normalized);
    this.saveReportsToDisk();
    return normalized;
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
    if (npcId === EL_RIMAN_NPC_ID) {
      const state = await this.getElRimanWorldState(evaluatedAt);
      return buildElRimanActivitySnapshot(state);
    }
    if (npcId === EL_SENOR_NPC_ID) {
      const state = await this.getElSenorWorldState(evaluatedAt);
      return buildElSenorActivitySnapshot(state);
    }
    if (npcId === EL_YURI_NPC_ID) {
      const state = await this.getElYuriWorldState(evaluatedAt);
      return buildElYuriActivitySnapshot(state);
    }
    if (npcId === CECY_NPC_ID) {
      const status = await this.getBusinessOperationalStatus(createBusinessId(CECY_PLACE_ID), evaluatedAt);
      return status ? buildCecyActivitySnapshot(status) : null;
    }
    if (npcId === ESTEBAN_NPC_ID) {
      const status = await this.getBusinessOperationalStatus(createBusinessId(ESTEBAN_PLACE_ID), evaluatedAt);
      return status ? buildEstebanActivitySnapshot(status) : null;
    }
    if (npcId === EL_GUERO_MUSTANG_NPC_ID) {
      const state = await this.getElGueroMustangWorldState(evaluatedAt);
      return buildElGueroMustangActivitySnapshot(state);
    }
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

  private buildMovementOptions(playerId: string = DEFAULT_PLAYER_ID): EvaluateAutonomousMovementOptions {
    const normalizedPlayerId =
      typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    const player = this.players.get(normalizedPlayerId) ?? null;
    return {
      pauseIntervalsByNpcId: this.getNpcInteractionPauseIntervals(),
      player,
    };
  }

  public getNpcInteractionPauseIntervals(
    npcId?: string
  ): Readonly<Record<string, readonly NpcInteractionPauseInterval[]>> {
    if (typeof npcId === 'string' && npcId.trim() !== '') {
      const key = npcId.trim();
      const list = this.interactionPauseIntervals.get(key) ?? [];
      return Object.freeze({ [key]: Object.freeze([...list]) });
    }
    const out: Record<string, readonly NpcInteractionPauseInterval[]> = {};
    for (const [k, list] of this.interactionPauseIntervals.entries()) {
      out[k] = Object.freeze([...list]);
    }
    return Object.freeze(out);
  }

  public async getElRimanWorldState(
    evaluatedAt?: Date | string | number,
    playerId: string = DEFAULT_PLAYER_ID,
    hasReceivedMoney: boolean = false
  ): Promise<ElRimanWorldStateSnapshot> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    const cleanPlayerId =
      typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    const pauseList = this.interactionPauseIntervals.get(EL_RIMAN_NPC_ID) ?? [];
    return evaluateElRimanWorldState(effectiveTime, {
      pauseIntervals: pauseList,
      activePlayerId: cleanPlayerId,
      hasReceivedMoney,
    });
  }

  /**
   * Evaluates deterministic nightly presence for "El Señor de Los Suelos"
   * (mirror of getElRimanWorldState). El Señor never pauses for conversation,
   * so no pause intervals are passed: his schedule is absolute.
   *
   * First-night rule: the first night ever evaluated on this server instance
   * is the surface-entry night (on foot along Av. Juárez); every later night
   * enters through the date-hash manhole. The flag is frozen per night in
   * `elSenorFirstNightByDate`. In test mode every night counts as the first
   * night and arrival is "now + 30 s" (anchor fixed on first call).
   *
   * NOTE: `hasPaidSenor` buys ONE CROSSING, never the key. HasTunnelKey is
   * untouched and RecordTunnelKeyAcquired is never called here (Unity-side).
   */
  public async getElSenorWorldState(
    evaluatedAt?: Date | string | number,
    // Accepted for signature parity with getElRimanWorldState; El Señor never
    // suspends for interaction, so the player is not used here.
    _playerId: string = DEFAULT_PLAYER_ID,
    hasPaidSenor: boolean = false
  ): Promise<ElSenorWorldStateSnapshot> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    const nightDate = deriveElSenorNightKey(effectiveTime);

    let isFirstNight: boolean;
    if (EL_SENOR_TEST_MODE) {
      isFirstNight = true;
    } else {
      const recorded = this.elSenorFirstNightByDate.get(nightDate);
      if (recorded === undefined) {
        isFirstNight = this.elSenorFirstNightByDate.size === 0;
        this.elSenorFirstNightByDate.set(nightDate, isFirstNight);
      } else {
        isFirstNight = recorded;
      }
    }

    let testArrivalAnchorMs: number | undefined;
    if (EL_SENOR_TEST_MODE) {
      if (this.elSenorTestArrivalAnchorMs === null) {
        this.elSenorTestArrivalAnchorMs = Date.now() + 30000;
      }
      testArrivalAnchorMs = this.elSenorTestArrivalAnchorMs;
    }

    return evaluateElSenorWorldState(effectiveTime, {
      isFirstNight,
      hasPaidSenor,
      testArrivalAnchorMs,
    });
  }

  public async getElYuriWorldState(
    evaluatedAt?: Date | string | number,
    playerId: string = DEFAULT_PLAYER_ID,
    cottonCandiesBoughtByPlayer: number = 0
  ): Promise<ElYuriWorldStateSnapshot> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    const cleanPlayerId =
      typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    const pauseList = this.interactionPauseIntervals.get(EL_YURI_NPC_ID) ?? [];
    return evaluateElYuriWorldState(effectiveTime, {
      pauseIntervals: pauseList,
      activePlayerId: cleanPlayerId,
      cottonCandiesBoughtByPlayer,
    });
  }

  public async getElGueroMustangWorldState(
    evaluatedAt?: Date | string | number,
    playerId: string = DEFAULT_PLAYER_ID
  ): Promise<ElGueroMustangWorldStateSnapshot> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    const cleanPlayerId =
      typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    return evaluateElGueroMustangWorldState(effectiveTime, {
      activePlayerId: cleanPlayerId,
    });
  }

  public async suspendNpcMovementForInteraction(
    playerId: string,
    npcId: string,
    suspendedAt?: Date | string | number
  ): Promise<NpcMovementSnapshot | null> {
    const cleanNpcId = typeof npcId === 'string' ? npcId.trim() : '';
    const cleanPlayerId =
      typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;

    const effectiveTime =
      suspendedAt !== undefined
        ? typeof suspendedAt === 'string'
          ? suspendedAt
          : new Date(suspendedAt).toISOString()
        : await this.getCurrentWorldTime();
    const suspendedAtMs = Date.parse(effectiveTime);

    if (cleanNpcId === EL_RIMAN_NPC_ID) {
      for (const [otherNpcId, intervals] of this.interactionPauseIntervals.entries()) {
        if (otherNpcId === cleanNpcId) continue;
        const updated = intervals.map((iv) =>
          iv.playerId === cleanPlayerId && iv.endedAtMs === null
            ? Object.freeze({ ...iv, endedAtMs: Math.max(iv.startedAtMs, suspendedAtMs) })
            : iv
        );
        this.interactionPauseIntervals.set(otherNpcId, updated);
      }

      const list = [...(this.interactionPauseIntervals.get(EL_RIMAN_NPC_ID) ?? [])];
      const alreadyActive = list.some(
        (iv) =>
          iv.playerId === cleanPlayerId &&
          iv.startedAtMs <= suspendedAtMs &&
          (iv.endedAtMs === null || suspendedAtMs < iv.endedAtMs)
      );
      if (!alreadyActive) {
        list.push(
          Object.freeze({
            npcId: EL_RIMAN_NPC_ID,
            playerId: cleanPlayerId,
            startedAtMs: suspendedAtMs,
            endedAtMs: null,
            reason: 'authorized_player_interaction',
          })
        );
        this.interactionPauseIntervals.set(EL_RIMAN_NPC_ID, list);
      }

      const state = await this.getElRimanWorldState(effectiveTime, cleanPlayerId);
      return buildElRimanMovementSnapshot(state);
    }

    if (cleanNpcId === EL_SENOR_NPC_ID) {
      // El Señor never pauses for conversation: his schedule is absolute.
      const state = await this.getElSenorWorldState(effectiveTime, cleanPlayerId);
      return buildElSenorMovementSnapshot(state);
    }

    if (cleanNpcId === EL_GUERO_MUSTANG_NPC_ID) {
      // El Güero Mustang never pauses for conversation.
      const state = await this.getElGueroMustangWorldState(effectiveTime, cleanPlayerId);
      return buildElGueroMustangMovementSnapshot(state);
    }

    if (cleanNpcId === EL_YURI_NPC_ID) {
      for (const [otherNpcId, intervals] of this.interactionPauseIntervals.entries()) {
        if (otherNpcId === cleanNpcId) continue;
        const updated = intervals.map((iv) =>
          iv.playerId === cleanPlayerId && iv.endedAtMs === null
            ? Object.freeze({ ...iv, endedAtMs: Math.max(iv.startedAtMs, suspendedAtMs) })
            : iv
        );
        this.interactionPauseIntervals.set(otherNpcId, updated);
      }

      const list = [...(this.interactionPauseIntervals.get(EL_YURI_NPC_ID) ?? [])];
      const alreadyActive = list.some(
        (iv) => iv.playerId === cleanPlayerId && iv.endedAtMs === null
      );
      if (!alreadyActive) {
        list.push(
          Object.freeze({
            npcId: EL_YURI_NPC_ID,
            playerId: cleanPlayerId,
            startedAtMs: suspendedAtMs,
            endedAtMs: null,
            reason: 'authorized_player_interaction' as const,
          })
        );
        this.interactionPauseIntervals.set(EL_YURI_NPC_ID, list);
      }

      const state = await this.getElYuriWorldState(effectiveTime, cleanPlayerId);
      return buildElYuriMovementSnapshot(state);
    }

    const profile = NPC_MOVEMENT_PROFILES[cleanNpcId];
    if (!profile) return null;

    const currentSnap = evaluateNpcMovement(
      profile,
      effectiveTime,
      this.buildMovementOptions(cleanPlayerId)
    );

    // Release any previous active suspension held by this player on other NPCs
    for (const [otherNpcId, intervals] of this.interactionPauseIntervals.entries()) {
      if (otherNpcId === cleanNpcId) continue;
      const updated = intervals.map((iv) =>
        iv.playerId === cleanPlayerId && iv.endedAtMs === null
          ? Object.freeze({ ...iv, endedAtMs: Math.max(iv.startedAtMs, suspendedAtMs) })
          : iv
      );
      this.interactionPauseIntervals.set(otherNpcId, updated);
    }

    // Autonomous bridge_patrol, autonomous_business_local, and Valeria's full daily business
    // lifecycle (including calibration, pre-closing return, closing_pending, and off_duty_inside)
    // suspend movement on authorized player interaction while preserving exact position and progress.
    if (
      currentSnap.controlMode === 'autonomous_bridge_patrol' ||
      currentSnap.controlMode === 'autonomous_business_local' ||
      currentSnap.controlMode === 'player_interaction_suspended' ||
      cleanNpcId === 'valeria-optica-attendant'
    ) {
      const list = [...(this.interactionPauseIntervals.get(cleanNpcId) ?? [])];
      const alreadyActive = list.some(
        (iv) =>
          iv.playerId === cleanPlayerId &&
          iv.startedAtMs <= suspendedAtMs &&
          (iv.endedAtMs === null || suspendedAtMs < iv.endedAtMs)
      );
      if (!alreadyActive) {
        list.push(
          Object.freeze({
            npcId: cleanNpcId,
            playerId: cleanPlayerId,
            startedAtMs: suspendedAtMs,
            endedAtMs: null,
            reason: 'authorized_player_interaction',
          })
        );
        this.interactionPauseIntervals.set(cleanNpcId, list);
      }
    }

    return evaluateNpcMovement(profile, effectiveTime, this.buildMovementOptions(cleanPlayerId));
  }

  public async releaseNpcMovementFromInteraction(
    playerId: string,
    npcId?: string,
    releasedAt?: Date | string | number
  ): Promise<NpcMovementSnapshot | null> {
    const cleanPlayerId =
      typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    const cleanNpcId = typeof npcId === 'string' && npcId.trim() !== '' ? npcId.trim() : null;

    const effectiveTime =
      releasedAt !== undefined
        ? typeof releasedAt === 'string'
          ? releasedAt
          : new Date(releasedAt).toISOString()
        : await this.getCurrentWorldTime();
    const releasedAtMs = Date.parse(effectiveTime);

    let targetNpcId: string | null = cleanNpcId;
    for (const [id, intervals] of this.interactionPauseIntervals.entries()) {
      if (cleanNpcId && id !== cleanNpcId) continue;
      let changed = false;
      const updated = intervals.map((iv) => {
        if (iv.playerId === cleanPlayerId && (iv.endedAtMs === null || iv.endedAtMs > releasedAtMs)) {
          changed = true;
          if (!targetNpcId) targetNpcId = id;
          return Object.freeze({
            ...iv,
            endedAtMs: Math.max(iv.startedAtMs, releasedAtMs),
          });
        }
        return iv;
      });
      if (changed) {
        this.interactionPauseIntervals.set(id, updated);
      }
    }

    if (targetNpcId === EL_RIMAN_NPC_ID) {
      const state = await this.getElRimanWorldState(effectiveTime, cleanPlayerId);
      return buildElRimanMovementSnapshot(state);
    }
    if (targetNpcId === EL_SENOR_NPC_ID) {
      const state = await this.getElSenorWorldState(effectiveTime, cleanPlayerId);
      return buildElSenorMovementSnapshot(state);
    }
    if (targetNpcId === EL_YURI_NPC_ID) {
      const state = await this.getElYuriWorldState(effectiveTime, cleanPlayerId);
      return buildElYuriMovementSnapshot(state);
    }
    if (targetNpcId === EL_GUERO_MUSTANG_NPC_ID) {
      const state = await this.getElGueroMustangWorldState(effectiveTime, cleanPlayerId);
      return buildElGueroMustangMovementSnapshot(state);
    }

    if (targetNpcId && NPC_MOVEMENT_PROFILES[targetNpcId]) {
      return evaluateNpcMovement(
        NPC_MOVEMENT_PROFILES[targetNpcId]!,
        effectiveTime,
        this.buildMovementOptions(cleanPlayerId)
      );
    }
    return null;
  }

  public async getNpcMovement(
    npcId: string,
    evaluatedAt?: Date | string | number,
    playerId: string = DEFAULT_PLAYER_ID
  ): Promise<NpcMovementSnapshot | null> {
    if (npcId === EL_RIMAN_NPC_ID) {
      const state = await this.getElRimanWorldState(evaluatedAt, playerId);
      return buildElRimanMovementSnapshot(state);
    }
    if (npcId === EL_SENOR_NPC_ID) {
      const state = await this.getElSenorWorldState(evaluatedAt, playerId);
      return buildElSenorMovementSnapshot(state);
    }
    if (npcId === EL_YURI_NPC_ID) {
      const state = await this.getElYuriWorldState(evaluatedAt, playerId);
      return buildElYuriMovementSnapshot(state);
    }
    if (npcId === EL_GUERO_MUSTANG_NPC_ID) {
      const state = await this.getElGueroMustangWorldState(evaluatedAt, playerId);
      return buildElGueroMustangMovementSnapshot(state);
    }
    if (npcId === CECY_NPC_ID) {
      const status = await this.getBusinessOperationalStatus(createBusinessId(CECY_PLACE_ID), evaluatedAt);
      return status ? buildCecyMovementSnapshot(status) : null;
    }
    if (npcId === ESTEBAN_NPC_ID) {
      const status = await this.getBusinessOperationalStatus(createBusinessId(ESTEBAN_PLACE_ID), evaluatedAt);
      return status ? buildEstebanMovementSnapshot(status) : null;
    }
    const profile = NPC_MOVEMENT_PROFILES[npcId];
    if (!profile) return null;
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    return evaluateNpcMovement(profile, effectiveTime, this.buildMovementOptions(playerId));
  }

  public async getNpcRosterMovement(
    evaluatedAt?: Date | string | number,
    playerId: string = DEFAULT_PLAYER_ID
  ): Promise<NpcRosterMovementSnapshot> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    return evaluateRosterMovement(
      NPC_MOVEMENT_PROFILES,
      effectiveTime,
      this.buildMovementOptions(playerId)
    );
  }

  public async getNpcInteractionContext(
    npcId: string,
    evaluatedAt?: Date | string | number,
    playerId: string = DEFAULT_PLAYER_ID,
    activePlayerInteractionNpcId?: string | null
  ): Promise<NpcInteractionContext | null> {
    if (npcId === EL_RIMAN_NPC_ID) {
      const state = await this.getElRimanWorldState(evaluatedAt, playerId);
      return buildElRimanInteractionContext(state);
    }
    if (npcId === EL_SENOR_NPC_ID) {
      const state = await this.getElSenorWorldState(evaluatedAt, playerId);
      return buildElSenorInteractionContext(state);
    }
    if (npcId === EL_YURI_NPC_ID) {
      const state = await this.getElYuriWorldState(evaluatedAt, playerId);
      return buildElYuriInteractionContext(state);
    }
    if (npcId === EL_GUERO_MUSTANG_NPC_ID) {
      const state = await this.getElGueroMustangWorldState(evaluatedAt, playerId);
      return buildElGueroMustangInteractionContext(state);
    }
    if (npcId === CECY_NPC_ID) {
      const status = await this.getBusinessOperationalStatus(createBusinessId(CECY_PLACE_ID), evaluatedAt);
      return status ? buildCecyInteractionContext(status) : null;
    }
    if (npcId === ESTEBAN_NPC_ID) {
      const status = await this.getBusinessOperationalStatus(createBusinessId(ESTEBAN_PLACE_ID), evaluatedAt);
      return status ? buildEstebanInteractionContext(status) : null;
    }
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    const movOpts = this.buildMovementOptions(playerId);
    const baseContext = evaluateNpcInteractionContext(npcId, effectiveTime, movOpts);
    if (!baseContext) return null;

    const awarenessRoster = await this.getNpcRosterSocialAwareness(playerId, effectiveTime);
    const interactionsRoster = await this.getNpcRosterSocialInteractions(
      playerId,
      effectiveTime,
      activePlayerInteractionNpcId
    );
    const awareness = awarenessRoster.npcs[npcId];
    const socialInteraction = interactionsRoster.npcs[npcId];
    return Object.freeze({
      ...baseContext,
      ...(awareness ? { socialAwareness: awareness } : {}),
      ...(socialInteraction ? { socialInteraction } : {}),
    });
  }

  public async getNpcRosterInteractionContext(
    evaluatedAt?: Date | string | number,
    playerId: string = DEFAULT_PLAYER_ID,
    activePlayerInteractionNpcId?: string | null
  ): Promise<NpcRosterInteractionContext> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    const normalizedPlayerId = typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    const player = this.players.get(normalizedPlayerId) ?? null;
    const movOpts = this.buildMovementOptions(normalizedPlayerId);
    const interactionRoster = evaluateRosterInteractionContext(effectiveTime, movOpts);
    const movementRoster = evaluateRosterMovement(NPC_MOVEMENT_PROFILES, effectiveTime, movOpts);

    const awarenessRoster = evaluateRosterSocialAwareness({
      evaluatedAt: effectiveTime,
      player,
      interactionRoster,
      movementRoster,
    });
    const interactionsRoster = evaluateRosterSocialInteractions({
      evaluatedAt: effectiveTime,
      interactionRoster,
      movementRoster,
      activePlayerInteractionNpcId,
    });

    const enrichedNpcs: Record<string, NpcInteractionContext> = {};
    const enrichedList: NpcInteractionContext[] = [];
    for (const ctx of interactionRoster.npcsList) {
      const awareness = awarenessRoster.npcs[ctx.npcId];
      const socialInteraction = interactionsRoster.npcs[ctx.npcId];
      const enriched = Object.freeze({
        ...ctx,
        ...(awareness ? { socialAwareness: awareness } : {}),
        ...(socialInteraction ? { socialInteraction } : {}),
      });
      enrichedNpcs[ctx.npcId] = enriched;
      enrichedList.push(enriched);
    }

    return Object.freeze({
      ...interactionRoster,
      npcs: Object.freeze(enrichedNpcs),
      npcsList: Object.freeze(enrichedList),
      socialAwarenessSummary: awarenessRoster.summary,
      activeSocialPairs: awarenessRoster.activeSocialPairs,
      activeSocialInteractions: interactionsRoster.sessions,
      socialInteractionsSummary: interactionsRoster.summary,
      playerPosition: awarenessRoster.playerPosition,
    });
  }

  public async getNpcSocialAwareness(
    npcId: string,
    playerId: string = DEFAULT_PLAYER_ID,
    evaluatedAt?: Date | string | number
  ): Promise<NpcSocialAwarenessContext | null> {
    if (typeof npcId !== 'string' || npcId.trim() === '') {
      return null;
    }
    const roster = await this.getNpcRosterSocialAwareness(playerId, evaluatedAt);
    return roster.npcs[npcId.trim()] ?? null;
  }

  public async getNpcRosterSocialAwareness(
    playerId: string = DEFAULT_PLAYER_ID,
    evaluatedAt?: Date | string | number
  ): Promise<NpcRosterSocialAwarenessSnapshot> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    const normalizedPlayerId =
      typeof playerId === 'string' && playerId.trim() !== '' ? playerId.trim() : DEFAULT_PLAYER_ID;
    const player = this.players.get(normalizedPlayerId) ?? null;
    const movOpts = this.buildMovementOptions(normalizedPlayerId);

    return evaluateRosterSocialAwareness({
      evaluatedAt: effectiveTime,
      player,
      interactionRoster: evaluateRosterInteractionContext(effectiveTime, movOpts),
      movementRoster: evaluateRosterMovement(NPC_MOVEMENT_PROFILES, effectiveTime, movOpts),
    });
  }

  public async getNpcSocialInteraction(
    npcId: string,
    playerId: string = DEFAULT_PLAYER_ID,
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
    playerId: string = DEFAULT_PLAYER_ID,
    evaluatedAt?: Date | string | number,
    activePlayerInteractionNpcId?: string | null
  ): Promise<NpcRosterSocialInteractionsSnapshot> {
    const effectiveTime =
      evaluatedAt !== undefined
        ? typeof evaluatedAt === 'string'
          ? evaluatedAt
          : new Date(evaluatedAt).toISOString()
        : await this.getCurrentWorldTime();
    const movOpts = this.buildMovementOptions(playerId);

    return evaluateRosterSocialInteractions({
      evaluatedAt: effectiveTime,
      interactionRoster: evaluateRosterInteractionContext(effectiveTime, movOpts),
      movementRoster: evaluateRosterMovement(NPC_MOVEMENT_PROFILES, effectiveTime, movOpts),
      activePlayerInteractionNpcId,
    });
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
      ...this.laneBarriers,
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
    this.laneBarriers = updateLaneBarrierStatus(this.laneBarriers, laneId, status, reason, worldTime);
    return this.laneBarriers.lanes[laneId];
  }

  public async getPlayerState(playerId: string): Promise<PlayerSpatialState | null> {
    if (!playerId || typeof playerId !== 'string') return null;
    return this.players.get(playerId.trim()) ?? null;
  }

  public async applyPlayerMovement(
    playerId: string,
    movementIntent: PlayerMovementIntent,
    serverTimeMs?: number
  ): Promise<PlayerMovementStepResult> {
    const normalizedId = typeof playerId === 'string' ? playerId.trim() : '';
    const existing = normalizedId ? this.players.get(normalizedId) ?? null : null;
    if (!existing) {
      throw new UnauthorizedPlayerIdentityError(normalizedId || String(playerId));
    }

    const effectiveNowMs =
      typeof serverTimeMs === 'number' && Number.isFinite(serverTimeMs) ? serverTimeMs : this.nowFn();

    let stepResult = applyAuthoritativePlayerMovement(existing, movementIntent, effectiveNowMs);
    if (stepResult.accepted) {
      const currentWorldIso = await this.getCurrentWorldTime();

      // Increment 5.23.2: Never allow a player standing outside Óptica Fashion to walk through
      // a closed storefront roller shutter in the abstract server integrator (which would otherwise
      // falsely trigger the interior non-trap exit guard and pop the closed shutter open!).
      if (!isPlayerInsideOpticaInterior(existing) && isPlayerInsideOpticaInterior(stepResult.player)) {
        const valeriaProf = NPC_MOVEMENT_PROFILES['valeria-optica-attendant'];
        if (valeriaProf) {
          const preMoveSnap = evaluateNpcMovement(
            valeriaProf,
            currentWorldIso,
            this.buildMovementOptions(normalizedId)
          );
          if (preMoveSnap.shutterClosedPermitted) {
            const blockedPlayer: PlayerSpatialState = Object.freeze({
              ...stepResult.player,
              position: Object.freeze({
                x: Math.max(stepResult.player.position.x, -11.55),
                y: stepResult.player.position.y,
                z: stepResult.player.position.z,
              }),
            });
            stepResult = Object.freeze({
              ...stepResult,
              player: blockedPlayer,
            });
          }
        }
      } else if (isPlayerInsideOpticaInterior(existing) && stepResult.player.position.x < -12.02) {
        // Keep authoritative server position strictly inside Óptica Fashion's physical interior
        // perimeter walls (DeepBackWall X=-19.17, SouthWall Z=-1.78, NorthWall Z=+3.03) with
        // player capsule clearance so bumping against interior walls never advances serverPos
        // into the void outside the interior floor.
        const clampedX = Math.max(stepResult.player.position.x, -18.80);
        const clampedZ = Math.max(-1.42, Math.min(2.68, stepResult.player.position.z));
        if (
          clampedX !== stepResult.player.position.x ||
          clampedZ !== stepResult.player.position.z
        ) {
          const containedPlayer: PlayerSpatialState = Object.freeze({
            ...stepResult.player,
            position: Object.freeze({
              x: clampedX,
              y: stepResult.player.position.y,
              z: clampedZ,
            }),
          });
          stepResult = Object.freeze({
            ...stepResult,
            player: containedPlayer,
          });
        }
      }

      this.players.set(normalizedId, stepResult.player);
      for (const [npcId, intervals] of this.interactionPauseIntervals.entries()) {
        const hasOpen = intervals.some((iv) => iv.playerId === normalizedId && iv.endedAtMs === null);
        if (!hasOpen) continue;
        if (npcId === EL_RIMAN_NPC_ID) {
          const rimanState = await this.getElRimanWorldState(currentWorldIso, normalizedId);
          const rDist = Math.hypot(
            stepResult.player.position.x - rimanState.position.x,
            stepResult.player.position.y - rimanState.position.y,
            stepResult.player.position.z - rimanState.position.z
          );
          if (rDist > MAX_INTERACTION_DISTANCE_METERS + 1.5) {
            await this.releaseNpcMovementFromInteraction(normalizedId, npcId, currentWorldIso);
          }
          continue;
        }
        if (npcId === EL_YURI_NPC_ID) {
          const yuriState = await this.getElYuriWorldState(currentWorldIso, normalizedId);
          const yDist = Math.hypot(
            stepResult.player.position.x - yuriState.position.x,
            stepResult.player.position.y - yuriState.position.y,
            stepResult.player.position.z - yuriState.position.z
          );
          if (yDist > MAX_INTERACTION_DISTANCE_METERS + 1.5) {
            await this.releaseNpcMovementFromInteraction(normalizedId, npcId, currentWorldIso);
          }
          continue;
        }
        const prof = NPC_MOVEMENT_PROFILES[npcId];
        if (!prof) continue;
        const npcSnap = evaluateNpcMovement(prof, currentWorldIso, this.buildMovementOptions(normalizedId));
        const dist = Math.hypot(
          stepResult.player.position.x - npcSnap.position.x,
          stepResult.player.position.y - npcSnap.position.y,
          stepResult.player.position.z - npcSnap.position.z
        );
        if (dist > MAX_INTERACTION_DISTANCE_METERS + 1.5) {
          await this.releaseNpcMovementFromInteraction(normalizedId, npcId, currentWorldIso);
        }
      }
    }
    return stepResult;
  }

  public async relocatePlayerToCanonicalAnchor(
    playerId: string,
    anchor: CanonicalPlayerReturnAnchor,
    serverTimeMs?: number
  ): Promise<PlayerSpatialState | null> {
    const normalizedId = typeof playerId === 'string' ? playerId.trim() : '';
    const existing = normalizedId ? this.players.get(normalizedId) ?? null : null;
    if (!existing) {
      return null;
    }

    const effectiveNowMs =
      typeof serverTimeMs === 'number' && Number.isFinite(serverTimeMs) ? serverTimeMs : this.nowFn();
    const anchorPos = resolveCanonicalReturnAnchorPosition(anchor);

    const relocated: PlayerSpatialState = Object.freeze({
      playerId: existing.playerId,
      position: anchorPos,
      lastMovementServerTimeMs: effectiveNowMs,
      lastSequenceNumber: existing.lastSequenceNumber,
      updatedAt: new Date(effectiveNowMs).toISOString(),
    });
    this.players.set(normalizedId, relocated);

    // Release any stale NPC interaction pauses held by this player before/during the Hotel visit
    const currentWorldIso = await this.getCurrentWorldTime();
    for (const [npcId, intervals] of this.interactionPauseIntervals.entries()) {
      const hasOpen = intervals.some((iv) => iv.playerId === normalizedId && iv.endedAtMs === null);
      if (hasOpen) {
        await this.releaseNpcMovementFromInteraction(normalizedId, npcId, currentWorldIso);
      }
    }

    return relocated;
  }
}
