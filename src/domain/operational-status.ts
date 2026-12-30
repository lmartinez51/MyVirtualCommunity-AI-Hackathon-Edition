import { BusinessId } from './business-id.js';
import { BusinessSchedule } from './business-schedule.js';
import { CivilTime, deriveCivilTime } from './civil-time.js';
import type { BusinessLifecycleState } from './npc-autonomous-locomotion.js';

export type BusinessAvailabilityState =
  | 'OPEN'
  | 'CLOSING_SOON'
  | 'CLOSED_TODAY'
  | 'OUTSIDE_BUSINESS_HOURS'
  | 'SPECIAL_CLOSURE'
  | 'SCHEDULE_UNKNOWN'
  | 'UPSTREAM_UNAVAILABLE'
  | 'INTERNAL_ERROR';

export type BusinessStatus =
  | 'OPEN'
  | 'CLOSING_SOON'
  | 'CLOSED'
  | 'CLOSED_TODAY'
  | 'OUTSIDE_BUSINESS_HOURS'
  | 'SPECIAL_CLOSURE'
  | 'SCHEDULE_UNKNOWN'
  | 'UPSTREAM_UNAVAILABLE'
  | 'INTERNAL_ERROR';

export interface BusinessOperationalStatus {
  readonly businessId: BusinessId;
  readonly businessName: string;
  readonly status: BusinessStatus;
  readonly availabilityState?: BusinessAvailabilityState;
  readonly isOpen: boolean;
  readonly admissionPermitted: boolean;
  readonly evaluatedAtUtc: string;
  readonly civilTime: CivilTime;
  readonly openTimeCivil: string;
  readonly closeTimeCivil: string;
  readonly cutoffTimeCivil: string;
  readonly timeZone: string;
  readonly summaryMessage: string;
  readonly localizedSummary?: {
    readonly en: string;
    readonly es: string;
  };
  // Increment 5.23.2 Authoritative business lifecycle & shutter synchronization fields
  readonly businessLifecycleState?: BusinessLifecycleState;
  readonly shutterClosedPermitted?: boolean;
}

const DAY_NAMES = [
  'Sunday',
  'Monday',
  'Tuesday',
  'Wednesday',
  'Thursday',
  'Friday',
  'Saturday',
] as const;

const DAY_NAMES_ES: Record<number, string> = {
  0: 'domingos',
  1: 'lunes',
  2: 'martes',
  3: 'miércoles',
  4: 'jueves',
  5: 'viernes',
  6: 'sábados',
};

/**
 * Pure, deterministic evaluation of business operational availability and admission status.
 *
 * Grounded in the business's local civil time projection.
 *
 * Invariant:
 * The language model must NEVER invent or determine operational status.
 * Status and admission decisions are authoritatively derived here.
 */
export function evaluateBusinessOperationalStatus(
  schedule: BusinessSchedule,
  evaluatedAt: Date | string | number
): BusinessOperationalStatus {
  if (!schedule) {
    throw new Error('BusinessSchedule is required');
  }

  const civil = deriveCivilTime(evaluatedAt, schedule.timeZone);

  const effectiveHours = schedule.hoursByDay?.[civil.dayOfWeek] ?? schedule.hours;
  const pad2 = (n: number) => n.toString().padStart(2, '0');
  const openTimeCivil = schedule.is24Hours
    ? '00:00'
    : `${pad2(effectiveHours.openHour)}:${pad2(effectiveHours.openMinute)}`;
  const closeTimeCivil = schedule.is24Hours
    ? '24:00'
    : `${pad2(effectiveHours.closeHour)}:${pad2(effectiveHours.closeMinute)}`;

  const openMinutesOfDay = effectiveHours.openHour * 60 + effectiveHours.openMinute;
  const closeMinutesOfDay = effectiveHours.closeHour * 60 + effectiveHours.closeMinute;
  const isOvernightToday = Boolean(schedule.crossesMidnight && closeMinutesOfDay < openMinutesOfDay);
  const cutoffMinutesOfDay = isOvernightToday
    ? ((closeMinutesOfDay - schedule.lastEntryCutoffMinutes) % 1440 + 1440) % 1440
    : closeMinutesOfDay - schedule.lastEntryCutoffMinutes;

  const cutoffHour = Math.floor(cutoffMinutesOfDay / 60);
  const cutoffMinute = cutoffMinutesOfDay % 60;
  const cutoffTimeCivil = schedule.is24Hours
    ? '24:00'
    : `${pad2(cutoffHour)}:${pad2(cutoffMinute)}`;

  const dayName = DAY_NAMES[civil.dayOfWeek] ?? 'Unknown';
  const dayNameEs = DAY_NAMES_ES[civil.dayOfWeek] ?? 'este día';
  const civilDateStr = `${civil.year}-${pad2(civil.month)}-${pad2(civil.day)}`;

  // Evaluate instant as UTC ISO string for provenance
  const dateObj =
    evaluatedAt instanceof Date
      ? evaluatedAt
      : typeof evaluatedAt === 'number'
      ? new Date(evaluatedAt)
      : new Date(Date.parse(evaluatedAt));
  const evaluatedAtUtc = dateObj.toISOString();
  const currentMinutesOfDay = civil.hour * 60 + civil.minute;

  // 0. Overnight tail check: when crossesMidnight is enabled, 00:00..close belongs to yesterday's shift
  if (schedule.crossesMidnight && !schedule.is24Hours) {
    const prevDate = new Date(Date.UTC(civil.year, civil.month - 1, civil.day - 1));
    const prevDayOfWeek = prevDate.getUTCDay();
    const prevDateStr = `${prevDate.getUTCFullYear()}-${pad2(prevDate.getUTCMonth() + 1)}-${pad2(prevDate.getUTCDate())}`;
    const prevHours = schedule.hoursByDay?.[prevDayOfWeek] ?? schedule.hours;
    const prevOpenMin = prevHours.openHour * 60 + prevHours.openMinute;
    const prevCloseMin = prevHours.closeHour * 60 + prevHours.closeMinute;
    const prevWasOvernight = prevCloseMin < prevOpenMin;
    const prevWasOpenDay =
      schedule.operatingDays.includes(prevDayOfWeek) &&
      !(schedule.closureOverrides && schedule.closureOverrides.includes(prevDateStr));

    if (prevWasOpenDay && prevWasOvernight && currentMinutesOfDay < prevCloseMin) {
      const prevOpenCivil = `${pad2(prevHours.openHour)}:${pad2(prevHours.openMinute)}`;
      const prevCloseCivil = `${pad2(prevHours.closeHour)}:${pad2(prevHours.closeMinute)}`;
      const prevCutoffMin = ((prevCloseMin - schedule.lastEntryCutoffMinutes) % 1440 + 1440) % 1440;
      const prevCutoffCivil = `${pad2(Math.floor(prevCutoffMin / 60))}:${pad2(prevCutoffMin % 60)}`;
      const minutesUntilClose = prevCloseMin - currentMinutesOfDay;

      if (schedule.lastEntryCutoffMinutes > 0 && minutesUntilClose <= schedule.lastEntryCutoffMinutes) {
        return Object.freeze({
          businessId: schedule.businessId,
          businessName: schedule.name,
          status: 'CLOSING_SOON',
          availabilityState: 'CLOSING_SOON',
          isOpen: true,
          admissionPermitted: false,
          evaluatedAtUtc,
          civilTime: civil,
          openTimeCivil: prevOpenCivil,
          closeTimeCivil: prevCloseCivil,
          cutoffTimeCivil: prevCutoffCivil,
          timeZone: schedule.timeZone,
          summaryMessage: `${schedule.name} is closing soon at ${prevCloseCivil}. Last entry was at ${prevCutoffCivil}; no new customer admissions are permitted.`,
          localizedSummary: Object.freeze({
            en: `${schedule.name} is closing soon at ${prevCloseCivil}. Last entry was at ${prevCutoffCivil}; no new customer admissions are permitted.`,
            es: `${schedule.name} está por cerrar a las ${prevCloseCivil}. El último ingreso fue a las ${prevCutoffCivil}; ya no se admiten nuevos clientes.`,
          }),
        });
      }

      return Object.freeze({
        businessId: schedule.businessId,
        businessName: schedule.name,
        status: 'OPEN',
        availabilityState: 'OPEN',
        isOpen: true,
        admissionPermitted: true,
        evaluatedAtUtc,
        civilTime: civil,
        openTimeCivil: prevOpenCivil,
        closeTimeCivil: prevCloseCivil,
        cutoffTimeCivil: prevCutoffCivil,
        timeZone: schedule.timeZone,
        summaryMessage: `${schedule.name} is open until ${prevCloseCivil} ${schedule.timeZone}. New admissions are permitted until ${prevCutoffCivil}.`,
        localizedSummary: Object.freeze({
          en: `${schedule.name} is open until ${prevCloseCivil} ${schedule.timeZone}. New admissions are permitted until ${prevCutoffCivil}.`,
          es: `${schedule.name} está abierto hasta las ${prevCloseCivil} (${schedule.timeZone}). Se permite el ingreso hasta las ${prevCutoffCivil}.`,
        }),
      });
    }
  }

  // 1. Check special closure overrides (e.g. holiday or full-day closure)
  if (schedule.closureOverrides && schedule.closureOverrides.includes(civilDateStr)) {
    return Object.freeze({
      businessId: schedule.businessId,
      businessName: schedule.name,
      status: 'SPECIAL_CLOSURE',
      availabilityState: 'SPECIAL_CLOSURE',
      isOpen: false,
      admissionPermitted: false,
      evaluatedAtUtc,
      civilTime: civil,
      openTimeCivil,
      closeTimeCivil,
      cutoffTimeCivil,
      timeZone: schedule.timeZone,
      summaryMessage: `${schedule.name} is closed today (${civilDateStr}) for a scheduled closure/holiday.`,
      localizedSummary: Object.freeze({
        en: `${schedule.name} is closed today (${civilDateStr}) for a scheduled closure/holiday.`,
        es: `${schedule.name} se encuentra cerrado hoy (${civilDateStr}) por cierre programado o día festivo.`,
      }),
    });
  }

  // 2. Check 24/7 continuous operation (after special closure overrides & operating day checks)
  if (schedule.is24Hours && schedule.operatingDays.includes(civil.dayOfWeek)) {
    return Object.freeze({
      businessId: schedule.businessId,
      businessName: schedule.name,
      status: 'OPEN',
      availabilityState: 'OPEN',
      isOpen: true,
      admissionPermitted: true,
      evaluatedAtUtc,
      civilTime: civil,
      openTimeCivil: '00:00',
      closeTimeCivil: '24:00',
      cutoffTimeCivil: '24:00',
      timeZone: schedule.timeZone,
      summaryMessage: `${schedule.name} is open 24 hours (${schedule.timeZone}).`,
      localizedSummary: Object.freeze({
        en: `${schedule.name} is open 24 hours a day, 7 days a week (${schedule.timeZone}).`,
        es: `${schedule.name} opera las 24 horas del día, los 7 días de la semana (${schedule.timeZone}).`,
      }),
    });
  }

  // 3. Check operating days (e.g. closed on Sunday)
  if (!schedule.operatingDays.includes(civil.dayOfWeek)) {
    return Object.freeze({
      businessId: schedule.businessId,
      businessName: schedule.name,
      status: 'CLOSED',
      availabilityState: 'CLOSED_TODAY',
      isOpen: false,
      admissionPermitted: false,
      evaluatedAtUtc,
      civilTime: civil,
      openTimeCivil,
      closeTimeCivil,
      cutoffTimeCivil,
      timeZone: schedule.timeZone,
      summaryMessage: `${schedule.name} is closed on ${dayName}s.`,
      localizedSummary: Object.freeze({
        en: `${schedule.name} is closed on ${dayName}s. Please check its regular opening hours before visiting.`,
        es: `${schedule.name} permanece cerrado los ${dayNameEs}. Consulta su horario habitual para planificar tu visita.`,
      }),
    });
  }

  // 3. Time of day check
  if (isOvernightToday) {
    if (currentMinutesOfDay < openMinutesOfDay) {
      return Object.freeze({
        businessId: schedule.businessId,
        businessName: schedule.name,
        status: 'CLOSED',
        availabilityState: 'OUTSIDE_BUSINESS_HOURS',
        isOpen: false,
        admissionPermitted: false,
        evaluatedAtUtc,
        civilTime: civil,
        openTimeCivil,
        closeTimeCivil,
        cutoffTimeCivil,
        timeZone: schedule.timeZone,
        summaryMessage: `${schedule.name} is currently closed. Opens today at ${openTimeCivil} ${schedule.timeZone}.`,
        localizedSummary: Object.freeze({
          en: `${schedule.name} is currently outside its operating hours. Opens today at ${openTimeCivil} ${schedule.timeZone}.`,
          es: `El establecimiento está fuera de su horario de atención. Abre hoy a las ${openTimeCivil} (${schedule.timeZone}).`,
        }),
      });
    }

    const minutesUntilClose = (1440 - currentMinutesOfDay) + closeMinutesOfDay;
    if (schedule.lastEntryCutoffMinutes > 0 && minutesUntilClose <= schedule.lastEntryCutoffMinutes) {
      return Object.freeze({
        businessId: schedule.businessId,
        businessName: schedule.name,
        status: 'CLOSING_SOON',
        availabilityState: 'CLOSING_SOON',
        isOpen: true,
        admissionPermitted: false,
        evaluatedAtUtc,
        civilTime: civil,
        openTimeCivil,
        closeTimeCivil,
        cutoffTimeCivil,
        timeZone: schedule.timeZone,
        summaryMessage: `${schedule.name} is closing soon at ${closeTimeCivil}. Last entry was at ${cutoffTimeCivil}; no new customer admissions are permitted.`,
        localizedSummary: Object.freeze({
          en: `${schedule.name} is closing soon at ${closeTimeCivil}. Last entry was at ${cutoffTimeCivil}; no new customer admissions are permitted.`,
          es: `${schedule.name} está por cerrar a las ${closeTimeCivil}. El último ingreso fue a las ${cutoffTimeCivil}; ya no se admiten nuevos clientes.`,
        }),
      });
    }

    return Object.freeze({
      businessId: schedule.businessId,
      businessName: schedule.name,
      status: 'OPEN',
      availabilityState: 'OPEN',
      isOpen: true,
      admissionPermitted: true,
      evaluatedAtUtc,
      civilTime: civil,
      openTimeCivil,
      closeTimeCivil,
      cutoffTimeCivil,
      timeZone: schedule.timeZone,
      summaryMessage: `${schedule.name} is open until ${closeTimeCivil} ${schedule.timeZone}. New admissions are permitted until ${cutoffTimeCivil}.`,
      localizedSummary: Object.freeze({
        en: `${schedule.name} is open until ${closeTimeCivil} ${schedule.timeZone}. New admissions are permitted until ${cutoffTimeCivil}.`,
        es: `${schedule.name} está abierto hasta las ${closeTimeCivil} (${schedule.timeZone}). Se permite el ingreso hasta las ${cutoffTimeCivil}.`,
      }),
    });
  }

  if (currentMinutesOfDay < openMinutesOfDay) {
    return Object.freeze({
      businessId: schedule.businessId,
      businessName: schedule.name,
      status: 'CLOSED',
      availabilityState: 'OUTSIDE_BUSINESS_HOURS',
      isOpen: false,
      admissionPermitted: false,
      evaluatedAtUtc,
      civilTime: civil,
      openTimeCivil,
      closeTimeCivil,
      cutoffTimeCivil,
      timeZone: schedule.timeZone,
      summaryMessage: `${schedule.name} is currently closed. Opens today at ${openTimeCivil} ${schedule.timeZone}.`,
      localizedSummary: Object.freeze({
        en: `${schedule.name} is currently outside its operating hours. Opens today at ${openTimeCivil} ${schedule.timeZone}.`,
        es: `El establecimiento está fuera de su horario de atención. Abre hoy a las ${openTimeCivil} (${schedule.timeZone}).`,
      }),
    });
  }

  if (currentMinutesOfDay >= closeMinutesOfDay) {
    return Object.freeze({
      businessId: schedule.businessId,
      businessName: schedule.name,
      status: 'CLOSED',
      availabilityState: 'OUTSIDE_BUSINESS_HOURS',
      isOpen: false,
      admissionPermitted: false,
      evaluatedAtUtc,
      civilTime: civil,
      openTimeCivil,
      closeTimeCivil,
      cutoffTimeCivil,
      timeZone: schedule.timeZone,
      summaryMessage: `${schedule.name} is closed for the day. Closed at ${closeTimeCivil} ${schedule.timeZone}.`,
      localizedSummary: Object.freeze({
        en: `${schedule.name} is closed for the day. Its recorded opening hours are ${openTimeCivil} to ${closeTimeCivil}.`,
        es: `El establecimiento concluyó su jornada por hoy. Su horario registrado es de ${openTimeCivil} a ${closeTimeCivil}.`,
      }),
    });
  }

  if (currentMinutesOfDay >= cutoffMinutesOfDay) {
    return Object.freeze({
      businessId: schedule.businessId,
      businessName: schedule.name,
      status: 'CLOSING_SOON',
      availabilityState: 'CLOSING_SOON',
      isOpen: true,
      admissionPermitted: false,
      evaluatedAtUtc,
      civilTime: civil,
      openTimeCivil,
      closeTimeCivil,
      cutoffTimeCivil,
      timeZone: schedule.timeZone,
      summaryMessage: `${schedule.name} is closing soon at ${closeTimeCivil}. Last entry was at ${cutoffTimeCivil}; no new customer admissions are permitted.`,
      localizedSummary: Object.freeze({
        en: `${schedule.name} is closing soon at ${closeTimeCivil}. Last entry was at ${cutoffTimeCivil}; no new customer admissions are permitted.`,
        es: `${schedule.name} está por cerrar a las ${closeTimeCivil}. El último ingreso fue a las ${cutoffTimeCivil}; ya no se admiten nuevos clientes.`,
      }),
    });
  }

  return Object.freeze({
    businessId: schedule.businessId,
    businessName: schedule.name,
    status: 'OPEN',
    availabilityState: 'OPEN',
    isOpen: true,
    admissionPermitted: true,
    evaluatedAtUtc,
    civilTime: civil,
    openTimeCivil,
    closeTimeCivil,
    cutoffTimeCivil,
    timeZone: schedule.timeZone,
    summaryMessage: `${schedule.name} is open until ${closeTimeCivil} ${schedule.timeZone}. New admissions are permitted until ${cutoffTimeCivil}.`,
    localizedSummary: Object.freeze({
      en: `${schedule.name} is open until ${closeTimeCivil} ${schedule.timeZone}. New admissions are permitted until ${cutoffTimeCivil}.`,
      es: `${schedule.name} está abierto hasta las ${closeTimeCivil} (${schedule.timeZone}). Se permite el ingreso hasta las ${cutoffTimeCivil}.`,
    }),
  });
}
