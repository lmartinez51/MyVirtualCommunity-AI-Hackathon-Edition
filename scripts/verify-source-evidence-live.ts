/**
 * Opt-in Live Semantic Source-Evidence Verification Harness (07.45 Section 11).
 *
 * Strictly separate from CI unit tests (`npm test`). Requires live Meta Model API
 * credentials (`MODEL_API_KEY`). Never silently falls back to mocks; prints
 * `SKIPPED` when credentials are unavailable.
 */

import { loadConfig } from '../src/config/index.js';
import { MetaModelApiAdapter } from '../src/adapters/meta-model-api-adapter.js';
import { EvaluateSourceEvidenceUseCase } from '../src/application/evaluate-source-evidence.js';
import { SOURCE_EVIDENCE_CONTRACT_VERSION } from '../src/domain/source-evidence.js';
import { REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024 } from '../src/domain/remanencia-source-registry.js';

async function main(): Promise<void> {
  const config = loadConfig();
  if (!config.meta.isConfigured || !config.meta.apiKey) {
    console.log('SKIPPED: Live MODEL_API_KEY credentials are not configured.');
    process.exit(0);
  }

  const adapter = new MetaModelApiAdapter({ config: config.meta });
  if (adapter.evaluatorMode !== 'live') {
    console.error(`ERROR: Expected adapter.evaluatorMode === "live", got "${adapter.evaluatorMode}".`);
    process.exit(1);
  }

  console.log(`[LiveVerify] Model=${config.meta.model}, evaluatorMode=${adapter.evaluatorMode}`);
  const useCase = new EvaluateSourceEvidenceUseCase({ evaluator: adapter });

  // Case A — Actual player conversation turns 5 through 9
  const turn5 =
    'Si, hay un periodico viejo con un codigo QR que me lleva a un sitio web de una noticia sobre un hotel abandonado, creo que es este mismo hotel.';
  const turn6 =
    'El titulo del articulo pregunta si el hotel esta contaminado por Cobalto 60, y lo describe como una leyenda de la ciudad.';
  const turn7 = 'Dicen que esa historia es un rumor en Ciudad Juarez.';
  const turn8 =
    'El hotel fue abandonado en los años 90 y en 2024 se vendio para retomar el proyecto.';
  const turn9 = 'No hay documentacion oficial que respalde la contaminacion.';

  const resA = await useCase.execute({
    contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
    conversationId: `live-verify-caseA-${Date.now()}`,
    turnId: 'turn-9',
    sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
    playerMessages: [turn5, turn6, turn7, turn8, turn9],
  });
  console.log(
    `[Case A] status=${resA.status} mode=${resA.evaluatorMode} concepts=${resA.accumulatedSupportedConcepts.join(',')}`
  );
  if (
    resA.status !== 'source_access_indicated' ||
    resA.evaluatorMode !== 'live' ||
    resA.accumulatedSupportedConcepts.length === 0
  ) {
    console.error('[Case A] FAILED unexpected live evaluation result.');
    process.exit(1);
  }

  // Case B — Natural paraphrase without existing lexical trigger vocabulary
  const caseBMsg =
    'The property changed hands in 2024 with the intention of resuming the construction project.';
  const resB = await useCase.execute({
    contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
    conversationId: `live-verify-caseB-${Date.now()}`,
    turnId: 'turn-1',
    sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
    playerMessages: [caseBMsg],
  });
  console.log(
    `[Case B] status=${resB.status} mode=${resB.evaluatorMode} concepts=${resB.accumulatedSupportedConcepts.join(',')}`
  );
  if (
    resB.status !== 'source_access_indicated' ||
    !resB.accumulatedSupportedConcepts.includes('sold_2024_to_resume_project') ||
    resB.validatedEvidence.length === 0
  ) {
    console.error('[Case B] FAILED expected sold_2024_to_resume_project with verbatim quote.');
    process.exit(1);
  }

  // Case C — Generic source reference only -> not_indicated
  const resC = await useCase.execute({
    contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
    conversationId: `live-verify-caseC-${Date.now()}`,
    turnId: 'turn-1',
    sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
    playerMessages: ['I found a QR code and opened a website about an old abandoned building.'],
  });
  console.log(
    `[Case C] status=${resC.status} mode=${resC.evaluatorMode} concepts=${resC.accumulatedSupportedConcepts.join(',')}`
  );
  if (resC.status !== 'not_indicated') {
    console.error('[Case C] FAILED expected not_indicated for generic QR/building mention.');
    process.exit(1);
  }

  // Case D — Alternative qualifying detail (no official/scientific support)
  const resD = await useCase.execute({
    contractVersion: SOURCE_EVIDENCE_CONTRACT_VERSION,
    conversationId: `live-verify-caseD-${Date.now()}`,
    turnId: 'turn-1',
    sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
    playerMessages: [
      'What stood out is that there are no scientific studies or official documents backing up the contamination claim.',
    ],
  });
  console.log(
    `[Case D] status=${resD.status} mode=${resD.evaluatorMode} concepts=${resD.accumulatedSupportedConcepts.join(',')}`
  );
  if (resD.status !== 'source_access_indicated' || resD.validatedEvidence.length === 0) {
    console.error('[Case D] FAILED expected source_access_indicated with valid evidence.');
    process.exit(1);
  }

  console.log('[LiveVerify] ALL CASES PASSED.');
}

main().catch((err) => {
  const msg = err instanceof Error ? err.message : String(err);
  console.error(`[LiveVerify] ERROR: ${msg}`);
  process.exit(1);
});
