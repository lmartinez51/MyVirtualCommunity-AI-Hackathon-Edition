import { SourceDefinition } from './source-evidence.js';

export const REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024 =
  'remanencia-tvazteca-hotel-cobalt-2024' as const;

const TVAZTECA_HOTEL_COBALT_2024_DEFINITION: SourceDefinition = {
  sourceId: REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024,
  type: 'article',
  publisher: 'TV Azteca Ciudad Juárez',
  author: 'Blaire Michel',
  publicationDate: '2024-11-10',
  url: 'https://www.aztecaciudadjuarez.com/noticias/cobalto-60-que-paso-el-hotel-abandonado-en-la-zona-pronaf-ciudad-juarez/',
  brief:
    'Published November 10, 2024 by Blaire Michel on TV Azteca Ciudad Juárez. ' +
    'The report profiles the abandoned Hotel de las Palomas and associates it with an unconfirmed rumor involving Cobalt-60 contamination. ' +
    'It explicitly notes that no official documents or scientific studies substantiate the hotel-contamination claim. ' +
    'According to the article, the property remained abandoned since the 1990s and was reportedly sold in 2024 to continue the project. ' +
    'The article attributes the hotel location to the PRONAF area; this geographic attribution belongs strictly to the article and is not independently verified fact.',
  nonSourceDistinctions: [
    'The fictional newspaper municipal-renewal cover story is completely unrelated and is not part of this article.',
    'The inconsistent 1983/1984 historical anecdote is not an essential evaluation concept in this pilot.',
    'Generic statements alone — such as finding a QR code, opening a website, saying "I read the article", or mentioning only "an abandoned hotel" without any distinctive source detail — do not establish source access.',
    'Article-attributed location (PRONAF) must be treated strictly as a claim attributed to the article, never independently verified geography.',
  ],
  concepts: [
    {
      conceptId: 'hotel_cobalt60_rumor',
      description:
        'The player indicates the article links the abandoned hotel (Hotel de las Palomas) to alleged Cobalt-60 contamination, including tentative or paraphrased wording (e.g., "al parecer esta contaminado por Cobalto 60", rumor, or urban legend) without requiring exact phrasing.',
      attribution: 'Claimed/described within the TV Azteca Ciudad Juárez article.',
      uncertaintyConstraint:
        'Cobalt-60 contamination at the hotel is described as an unconfirmed rumor, allegation, or legend rather than established fact.',
    },
    {
      conceptId: 'lack_of_official_support',
      description:
        'The player notes that the article says there are no official documents, proof, or scientific studies supporting the Cobalt-60 contamination claim as the cause of abandonment.',
      attribution: 'Explicitly stated by the TV Azteca Ciudad Juárez article.',
      uncertaintyConstraint:
        'Must reflect lack of official/scientific confirmation rather than proving contamination occurred or did not occur.',
    },
    {
      conceptId: 'abandoned_since_1990s',
      description:
        'The player mentions that the article reports the hotel remained unfinished or abandoned during/since the 1990s.',
      attribution: 'Reported by the TV Azteca Ciudad Juárez article.',
      uncertaintyConstraint: 'Attributed to the article report.',
    },
    {
      conceptId: 'sold_2024_to_resume_project',
      description:
        'The player notes that the article reports the property was sold in 2024 to resume or continue the project.',
      attribution: 'Reported by the TV Azteca Ciudad Juárez article.',
      uncertaintyConstraint: 'Attributed to the article report.',
    },
    {
      conceptId: 'article_places_hotel_in_pronaf',
      description:
        'The player notes that the article attributes the hotel location to the PRONAF area.',
      attribution: 'Article-attributed location claim only; never an independently verified fact.',
      uncertaintyConstraint:
        'Sufficient as one source-specific detail indicating access when attributed to the article; never independently verified geography.',
    },
  ],
  sufficiencyPolicy: {
    mode: 'any_one_qualifying_detail',
    qualifyingConceptIds: [
      'hotel_cobalt60_rumor',
      'lack_of_official_support',
      'abandoned_since_1990s',
      'sold_2024_to_resume_project',
      'article_places_hotel_in_pronaf',
    ],
  },
};

const SOURCE_REGISTRY = new Map<string, SourceDefinition>([
  [REMANENCIA_SOURCE_TVAZTECA_HOTEL_COBALT_2024, TVAZTECA_HOTEL_COBALT_2024_DEFINITION],
]);

export function getRemanenciaSourceById(sourceId: string): SourceDefinition | undefined {
  return SOURCE_REGISTRY.get(sourceId);
}

export function listRemanenciaSources(): readonly SourceDefinition[] {
  return Array.from(SOURCE_REGISTRY.values());
}
