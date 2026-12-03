/**
 * Authoritative Single Source of Truth for the Hidden-in-Plain-Sight Corridor Code
 * displayed on the unpowered "Cambios Bonanza" dead exchange-rate board (`USD XX.XXXX`)
 * and deduced by "El Riman" during his morning crutch walk from South Av. Benito Juárez.
 *
 * Design Invariants:
 * 1. Today operates in `fixed` mode returning `141347` (`14.1347` — simultaneously a realistic
 *    2014 Banxico FIX USD/MXN rate and the first non-trivial Riemann zeta zero 14.134725...).
 * 2. Architected cleanly for future periodic rotation (`daily` | `weekly` | `custom_interval_days`)
 *    evaluated deterministically from `America/Ciudad_Juarez` civil date — so when rotation is
 *    enabled later, Cambios Bonanza's dead board, El Riman's knowledge, and the Secret Keypad Door
 *    stay 100% synchronized automatically from one single authoritative resolver.
 * 3. SecretKeypadDoorController is NOT forced to consume this yet; it remains decoupled until
 *    explicitly linked later.
 */

import { deriveCivilTime } from './civil-time.js';

export const BONANZA_CODE_TIME_ZONE = 'America/Ciudad_Juarez' as const;
export const DEFAULT_FIXED_BONANZA_CODE = '141347' as const;

export type BonanzaCodeRotationMode = 'fixed' | 'daily' | 'weekly';

export interface BonanzaSecretCodeConfig {
  readonly mode: BonanzaCodeRotationMode;
  readonly fixedCode: string;
  readonly timeZone: string;
}

export interface BonanzaSecretCodeSnapshot {
  /** Authoritative 6-digit combination (e.g. "141347"). */
  readonly code: string;
  /** Disguised 4-decimal Banxico FIX exchange-rate string (e.g. "14.1347"). */
  readonly formattedExchangeRate: string;
  /** Compact header displayed on the dead board (e.g. "USD"). */
  readonly currencyLabel: 'USD';
  /** Active rotation policy ("fixed" today; ready for "daily" / "weekly"). */
  readonly rotationMode: BonanzaCodeRotationMode;
  /** Local Ciudad Juárez civil date key (YYYY-MM-DD). */
  readonly civilDate: string;
  readonly evaluatedAt: string;
  readonly timeZone: string;
}

/**
 * Curated realistic Juárez USD/MXN 4-decimal rates (starting with Riemann zeta zeros
 * whose imaginary parts match authentic historical Juárez peso rates: 14.1347, 21.0220,
 * plus realistic 16..20 MXN 4-decimal figures) for deterministic future rotation modes.
 */
const ROTATION_CANDIDATE_CODES: readonly string[] = Object.freeze([
  '141347', // γ1 ≈ 14.134725 (late 2014 USD/MXN)
  '210220', // γ2 ≈ 21.022040 (2020–2021 USD/MXN)
  '178435',
  '184265',
  '169315',
  '192740',
  '175190',
  '188625',
  '164875',
  '196410',
  '171955',
  '181530',
  '203485',
  '158920',
]);

export const DEFAULT_BONANZA_CODE_CONFIG: BonanzaSecretCodeConfig = Object.freeze({
  mode: 'fixed',
  fixedCode: DEFAULT_FIXED_BONANZA_CODE,
  timeZone: BONANZA_CODE_TIME_ZONE,
});

function isSixDigitCode(value: string): boolean {
  return /^\d{6}$/.test(value);
}

/**
 * Formats any 6-digit code "ABCDEF" into an authentic 4-decimal Banxico FIX rate "AB.CDEF".
 */
export function formatCodeAsBanxicoFixRate(code: string): string {
  const clean = isSixDigitCode(code) ? code : DEFAULT_FIXED_BONANZA_CODE;
  return `${clean.slice(0, 2)}.${clean.slice(2, 6)}`;
}

function deterministicHashIndex(seed: string, modulo: number): number {
  let h = 2166136261 >>> 0;
  for (let i = 0; i < seed.length; i++) {
    h ^= seed.charCodeAt(i);
    h = Math.imul(h, 16777619) >>> 0;
  }
  return modulo > 0 ? h % modulo : 0;
}

/**
 * Pure deterministic resolver for the current hidden 6-digit code displayed on
 * the dead Cambios Bonanza sign and known silently by El Riman.
 */
export function evaluateBonanzaSecretCode(
  evaluatedAt: Date | string | number,
  config: Partial<BonanzaSecretCodeConfig> = {}
): BonanzaSecretCodeSnapshot {
  const evalDate = evaluatedAt instanceof Date ? evaluatedAt : new Date(evaluatedAt);
  const evalIso = evalDate.toISOString();
  const timeZone = config.timeZone ?? DEFAULT_BONANZA_CODE_CONFIG.timeZone;
  const mode: BonanzaCodeRotationMode = config.mode ?? DEFAULT_BONANZA_CODE_CONFIG.mode;
  const fixedCode =
    typeof config.fixedCode === 'string' && isSixDigitCode(config.fixedCode)
      ? config.fixedCode
      : DEFAULT_FIXED_BONANZA_CODE;

  const civil = deriveCivilTime(evalDate, timeZone);
  const civilDate = `${String(civil.year).padStart(4, '0')}-${String(civil.month).padStart(2, '0')}-${String(civil.day).padStart(2, '0')}`;

  let activeCode = fixedCode;
  if (mode === 'daily') {
    const idx = deterministicHashIndex(`bonanza-daily:${civilDate}`, ROTATION_CANDIDATE_CODES.length);
    activeCode = ROTATION_CANDIDATE_CODES[idx] ?? fixedCode;
  } else if (mode === 'weekly') {
    // Deterministic week bucket from civil date
    const utcDay = Math.floor(Date.UTC(civil.year, civil.month - 1, civil.day) / 86_400_000);
    const weekBucket = Math.floor((utcDay + 3) / 7); // Monday-aligned week number
    const idx = deterministicHashIndex(`bonanza-weekly:${weekBucket}`, ROTATION_CANDIDATE_CODES.length);
    activeCode = ROTATION_CANDIDATE_CODES[idx] ?? fixedCode;
  }

  return Object.freeze({
    code: activeCode,
    formattedExchangeRate: formatCodeAsBanxicoFixRate(activeCode),
    currencyLabel: 'USD',
    rotationMode: mode,
    civilDate,
    evaluatedAt: evalIso,
    timeZone,
  });
}
