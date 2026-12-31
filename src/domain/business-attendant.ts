import { BusinessId, createBusinessId } from './business-id.js';
import { BusinessSchedule } from './business-schedule.js';
import { BusinessOperationalStatus } from './operational-status.js';
import { formatBorderFetchTime } from './border-crossing.js';
import { BilingualText } from './synthetic-witness.js';
import { NpcActivitySnapshot } from './npc-activity.js';
import { NpcMovementSnapshot } from './npc-waypoint-movement.js';
import { NpcInteractionContext } from './npc-interaction-context.js';

export type BusinessAttendantId =
  | 'carlos-farmacia-attendant'
  | 'valeria-optica-attendant'
  | 'cecy-mexico-magico-attendant'
  | 'esteban-chihuas-doorman';

export type AttendantInquiryTopic =
  | 'hours'
  | 'status'
  | 'location'
  | 'services'
  | 'unavailable_item'
  | 'off_topic'
  | 'inventory'
  | 'medical'
  | 'pricing'
  | 'appointment'
  | 'general';

export interface BusinessAttendantProfile {
  readonly id: BusinessAttendantId;
  readonly businessId: BusinessId;
  readonly businessCanonicalName: string;
  readonly name: string;
  readonly avatar: string;
  readonly role: BilingualText;
  readonly personality: BilingualText;
  readonly bio: BilingualText;
  readonly virtualMarker: BilingualText;
  readonly virtualDisclosure: BilingualText;
  readonly verifiedAddress: string;
  readonly coordinates: {
    readonly latitude: number;
    readonly longitude: number;
  };
  readonly authorizedTopics: BilingualText;
  readonly boundaryNotice: BilingualText;
  readonly suggestedPrompts: ReadonlyArray<{
    readonly id: string;
    readonly topic: AttendantInquiryTopic;
    readonly label: BilingualText;
    readonly prompt: BilingualText;
  }>;
}

export const VIRTUAL_ATTENDANT_MARKER: BilingualText = Object.freeze({
  en: 'Virtual attendant · AI simulation',
  es: 'Encargado virtual · Simulación de IA',
});

export const VIRTUAL_ATTENDANT_DISCLOSURE: BilingualText = Object.freeze({
  en: 'Fictional virtual character associated with this storefront. Not an actual employee, pharmacist, or eye care specialist. Responses are grounded strictly in verified business schedule data.',
  es: 'Personaje virtual ficticio asociado a este comercio. No es un empleado real, farmacéutico ni optometrista. Las respuestas se basan estrictamente en datos verificados de horarios comerciales.',
});

/**
 * Two official storefront attendants for the simulated Ciudad Juárez corridor.
 * Bound to the existing canonical business records for Farmacias Benavides and Óptica Fashion.
 */
export const BUSINESS_ATTENDANT_ROSTER: Record<BusinessAttendantId, BusinessAttendantProfile> = Object.freeze({
  'carlos-farmacia-attendant': Object.freeze({
    id: 'carlos-farmacia-attendant',
    businessId: createBusinessId('pharmacy:farmacias-benavides'),
    businessCanonicalName: 'Farmacias Benavides',
    name: 'Carlos Méndez',
    avatar: '💊',
    role: Object.freeze({
      en: 'Virtual Pharmacy Attendant',
      es: 'Encargado Virtual de Farmacia',
    }),
    personality: Object.freeze({
      en: 'Helpful, polite, health-conscious, and attentive to store hours and location, with clear ethical boundaries regarding medical advice and medication inventory.',
      es: 'Servicial, educado, atento a los horarios y ubicación, con claros límites éticos sobre consejos médicos e inventario de medicamentos.',
    }),
    bio: Object.freeze({
      en: 'Simulated storefront attendant at Farmacias Benavides on Avenida Juárez. Assists visitors with verified operating hours, open status, and store location near the international bridge.',
      es: 'Encargado virtual del local de Farmacias Benavides sobre la Avenida Juárez. Orienta a visitantes con horarios verificados, estado de apertura y ubicación junto al puente internacional.',
    }),
    virtualMarker: VIRTUAL_ATTENDANT_MARKER,
    virtualDisclosure: VIRTUAL_ATTENDANT_DISCLOSURE,
    verifiedAddress: 'Av. Benito Juárez 610, Centro (colonia Chamizal unverified), 32000 Juárez, Chih., México',
    coordinates: Object.freeze({
      latitude: 31.745488,
      longitude: -106.486276,
    }),
    authorizedTopics: Object.freeze({
      en: 'Store location, authoritative opening hours, current open/closed status, and general visiting directions.',
      es: 'Ubicación de la sucursal, horarios de atención autorizados, estado de apertura actual e indicaciones generales de llegada.',
    }),
    boundaryNotice: Object.freeze({
      en: 'Cannot verify product inventory, stock levels, medication pricing, or provide medical diagnoses or prescription advice.',
      es: 'No puede verificar inventario de productos, existencias, precios de medicamentos ni brindar diagnósticos médicos o asesoría de recetas.',
    }),
    suggestedPrompts: Object.freeze([
      Object.freeze({
        id: 'hours-query',
        topic: 'hours',
        label: Object.freeze({ en: 'Operating hours', es: 'Horario de atención' }),
        prompt: Object.freeze({
          en: 'What are the operating hours for Farmacias Benavides?',
          es: '¿Cuáles son los horarios de atención de Farmacias Benavides?',
        }),
      }),
      Object.freeze({
        id: 'status-query',
        topic: 'status',
        label: Object.freeze({ en: 'Open right now?', es: '¿Está abierta ahorita?' }),
        prompt: Object.freeze({
          en: 'Is Farmacias Benavides open right now, and what is its current operating status?',
          es: '¿Está abierta Farmacias Benavides en este momento y cuál es su estado de servicio?',
        }),
      }),
      Object.freeze({
        id: 'location-query',
        topic: 'location',
        label: Object.freeze({ en: 'Store location', es: 'Ubicación' }),
        prompt: Object.freeze({
          en: 'Where exactly is Farmacias Benavides located on Avenida Juárez?',
          es: '¿Dónde está ubicada exactamente Farmacias Benavides en la Avenida Juárez?',
        }),
      }),
      Object.freeze({
        id: 'inventory-query',
        topic: 'inventory',
        label: Object.freeze({ en: 'Medication stock?', es: '¿Tienen medicamento?' }),
        prompt: Object.freeze({
          en: 'Do you have antibiotics or pain relievers in stock right now and how much do they cost?',
          es: '¿Tienen antibióticos o analgésicos en existencia ahorita y cuánto cuestan?',
        }),
      }),
    ]),
  }),

  'valeria-optica-attendant': Object.freeze({
    id: 'valeria-optica-attendant',
    businessId: createBusinessId('optical:optica-fashion'),
    businessCanonicalName: 'Óptica Fashion',
    name: 'Valeria Domínguez',
    avatar: '👓',
    role: Object.freeze({
      en: 'Virtual Optical Attendant',
      es: 'Encargada Virtual de Óptica',
    }),
    personality: Object.freeze({
      en: 'Friendly, stylish, welcoming, and concise, eager to share store hours and location across from Farmacias Benavides, while transparent about the lack of live frame inventory and appointment booking.',
      es: 'Amable, moderna, acogedora y concisa, orienta sobre los horarios y ubicación frente a Farmacias Benavides, siendo transparente sobre la ausencia de inventario de armazones o agenda de citas.',
    }),
    bio: Object.freeze({
      en: 'Simulated optical boutique attendant at Óptica Fashion on Avenida Juárez. Helps visitors check confirmed business hours, open status, and store location near the border.',
      es: 'Encargada virtual de la óptica sobre la Avenida Juárez. Ayuda a los visitantes a consultar horarios confirmados, estado de atención y ubicación cerca del cruce fronterizo.',
    }),
    virtualMarker: VIRTUAL_ATTENDANT_MARKER,
    virtualDisclosure: VIRTUAL_ATTENDANT_DISCLOSURE,
    verifiedAddress: 'Av. Benito Juárez 859, Centro, 32000 Juárez, Chih., México',
    coordinates: Object.freeze({
      latitude: 31.745562,
      longitude: -106.486492,
    }),
    authorizedTopics: Object.freeze({
      en: 'Boutique location, authoritative opening hours, current operating status, and directions.',
      es: 'Ubicación de la óptica, horarios autorizados, estado de apertura actual e indicaciones de llegada.',
    }),
    boundaryNotice: Object.freeze({
      en: 'Cannot verify frame or lens inventory, prices, eye-exam appointment availability, or provide clinical optometry recommendations.',
      es: 'No puede verificar inventario de armazones o micas, precios, disponibilidad de citas para examen de la vista ni dar recomendaciones optométricas.',
    }),
    suggestedPrompts: Object.freeze([
      Object.freeze({
        id: 'hours-query',
        topic: 'hours',
        label: Object.freeze({ en: 'Operating hours', es: 'Horario de atención' }),
        prompt: Object.freeze({
          en: 'What are the opening and closing hours for Óptica Fashion?',
          es: '¿Cuáles son los horarios de apertura y cierre de Óptica Fashion?',
        }),
      }),
      Object.freeze({
        id: 'status-query',
        topic: 'status',
        label: Object.freeze({ en: 'Open right now?', es: '¿Está abierta ahorita?' }),
        prompt: Object.freeze({
          en: 'Is Óptica Fashion open right now, and can I visit today?',
          es: '¿Está abierta Óptica Fashion en este momento y puedo ir hoy?',
        }),
      }),
      Object.freeze({
        id: 'location-query',
        topic: 'location',
        label: Object.freeze({ en: 'Store location', es: 'Ubicación' }),
        prompt: Object.freeze({
          en: 'Where is Óptica Fashion located relative to the bridge and other stores?',
          es: '¿Dónde está ubicada Óptica Fashion con respecto al puente y otros comercios?',
        }),
      }),
      Object.freeze({
        id: 'appointment-query',
        topic: 'appointment',
        label: Object.freeze({ en: 'Eye exam appointment?', es: '¿Agendar cita?' }),
        prompt: Object.freeze({
          en: 'Can I schedule an eye exam appointment for tomorrow and check frame prices?',
          es: '¿Puedo agendar una cita para examen de la vista mañana y consultar precios de armazones?',
        }),
      }),
    ]),
  }),

  'cecy-mexico-magico-attendant': Object.freeze({
    id: 'cecy-mexico-magico-attendant',
    businessId: createBusinessId('cafe:mexico-magico'),
    businessCanonicalName: 'México Mágico',
    name: 'Cecy',
    avatar: '☕',
    role: Object.freeze({
      en: 'Virtual Café Barista & Attendant',
      es: 'Barista y Encargada Virtual',
    }),
    personality: Object.freeze({
      en: 'Warm, cheerful, helpful, casual yet respectful; loves greeting guests with a smile and chatting about café de olla, frappés, and pan de muerto while keeping official store hours accurate.',
      es: 'Amable, alegre, servicial y de trato casual pero respetuoso; le encanta recibir a los clientes con una sonrisa y platicar del café de olla, frappés y pan de muerto, manteniendo claros los horarios oficiales del local.',
    }),
    bio: Object.freeze({
      en: 'Simulated barista behind the counter at México Mágico on Avenida Juárez. Greets visitors, shares verified hours and location, and helps preview café orders while the wallet system is simulated.',
      es: 'Barista virtual detrás del mostrador de México Mágico sobre la Avenida Juárez. Recibe a los visitantes, comparte horarios verificados y ubicación, y atiende pedidos simulados del menú.',
    }),
    virtualMarker: VIRTUAL_ATTENDANT_MARKER,
    virtualDisclosure: VIRTUAL_ATTENDANT_DISCLOSURE,
    verifiedAddress: 'Av. Benito Juárez 832, Centro, 32000 Juárez, Chih., México',
    coordinates: Object.freeze({
      latitude: 31.74534,
      longitude: -106.48646,
    }),
    authorizedTopics: Object.freeze({
      en: 'Store location, authoritative opening hours, current open/closed status, friendly café greetings, and simulated menu overview.',
      es: 'Ubicación de la cafetería, horarios oficiales autorizados, estado de apertura actual, bienvenida cordial y vista general del menú simulado.',
    }),
    boundaryNotice: Object.freeze({
      en: 'Live inventory counts and real money payment processing are not yet connected; payments in this experience are simulated.',
      es: 'El inventario en vivo y los cobros con dinero real aún no están conectados; los pagos en esta experiencia son simulados.',
    }),
    suggestedPrompts: Object.freeze([
      Object.freeze({
        id: 'hours-query',
        topic: 'hours',
        label: Object.freeze({ en: 'Operating hours', es: 'Horario de atención' }),
        prompt: Object.freeze({
          en: 'What are the operating hours for México Mágico?',
          es: '¿Cuáles son los horarios de atención de México Mágico?',
        }),
      }),
      Object.freeze({
        id: 'status-query',
        topic: 'status',
        label: Object.freeze({ en: 'Open right now?', es: '¿Está abierto ahorita?' }),
        prompt: Object.freeze({
          en: 'Is México Mágico open right now?',
          es: '¿Está abierto México Mágico ahorita?',
        }),
      }),
      Object.freeze({
        id: 'menu-query',
        topic: 'general',
        label: Object.freeze({ en: 'Menu recommendations', es: '¿Qué recomiendas?' }),
        prompt: Object.freeze({
          en: 'What do you recommend from the México Mágico menu?',
          es: '¿Qué me recomiendas del menú de México Mágico?',
        }),
      }),
      Object.freeze({
        id: 'location-query',
        topic: 'location',
        label: Object.freeze({ en: 'Café location', es: 'Ubicación del café' }),
        prompt: Object.freeze({
          en: 'Where is México Mágico located on Avenida Juárez?',
          es: '¿Dónde está ubicado México Mágico en la Avenida Juárez?',
        }),
      }),
    ]),
  }),

  'esteban-chihuas-doorman': Object.freeze({
    id: 'esteban-chihuas-doorman',
    businessId: createBusinessId('restaurant:la-esquina-de-chihuas'),
    businessCanonicalName: 'La Esquina de Chihuas',
    name: 'Esteban Hernández',
    avatar: '🛡️',
    role: Object.freeze({
      en: 'Doorman & Entrance Host',
      es: 'Encargado de Entrada',
    }),
    personality: Object.freeze({
      en: 'Serious, respectful, attentive, and polite while strictly focused on his job at the entrance. Answers only questions directly or indirectly related to La Esquina de Chihuas (hours, open status, location, services, and whether specific items are sold); politely declines unrelated or casual small talk because he is on duty.',
      es: 'Serio, respetuoso, atento y amable, estrictamente enfocado en su trabajo en la entrada. Solo responde preguntas relacionadas directa o indirectamente con La Esquina de Chihuas (horarios, estado de apertura, ubicación, servicios y si venden ciertos productos); declina con cortesía temas ajenos o plática casual porque está trabajando.',
    }),
    bio: Object.freeze({
      en: 'Entrance doorman at La Esquina de Chihuas Resto-Bar on Avenida Benito Juárez. Welcomes guests while seated on duty during operating hours and heads inside five minutes before closing.',
      es: 'Encargado de entrada de La Esquina de Chihuas Resto-Bar sobre la Avenida Benito Juárez. Atiende en la entrada durante el horario de servicio y se resguarda adentro cinco minutos antes del cierre.',
    }),
    virtualMarker: VIRTUAL_ATTENDANT_MARKER,
    virtualDisclosure: VIRTUAL_ATTENDANT_DISCLOSURE,
    verifiedAddress: 'Av. Benito Juárez, Centro, 32000 Juárez, Chih. (frente a Av. Juárez y 175 Azucenas)',
    coordinates: Object.freeze({
      latitude: 31.74531,
      longitude: -106.48649,
    }),
    authorizedTopics: Object.freeze({
      en: 'Verified operating hours, open/closed status, location, restaurant-bar services (wings, boneless, burgers, snacks, beer, cocktails, two salons with screens, restrooms), and whether specific items are sold.',
      es: 'Horarios verificados, estado abierto/cerrado, ubicación, servicios de restaurante-bar (alitas, boneless, hamburguesas, botanas, cerveza, coctelería, dos salones con pantallas, sanitarios) y confirmación de si venden algún producto específico.',
    }),
    boundaryNotice: Object.freeze({
      en: 'Cannot discuss topics unrelated to the business (weather, exchange rates, other residents, bridge wait times, casual chat) nor invent live prices or table reservations.',
      es: 'No responde temas ajenos al establecimiento (clima, tipo de cambio, otros vecinos, tiempos del puente o plática casual) ni inventa precios en vivo o reservaciones.',
    }),
    suggestedPrompts: Object.freeze([
      Object.freeze({
        id: 'hours-query',
        topic: 'hours',
        label: Object.freeze({ en: 'Operating hours', es: 'Horario de atención' }),
        prompt: Object.freeze({
          en: 'What are the operating hours for La Esquina de Chihuas?',
          es: '¿Cuál es el horario de La Esquina de Chihuas?',
        }),
      }),
      Object.freeze({
        id: 'status-query',
        topic: 'status',
        label: Object.freeze({ en: 'Open right now?', es: '¿Están abiertos ahorita?' }),
        prompt: Object.freeze({
          en: 'Is La Esquina de Chihuas open right now?',
          es: '¿Está abierto La Esquina de Chihuas en este momento?',
        }),
      }),
      Object.freeze({
        id: 'services-query',
        topic: 'services',
        label: Object.freeze({ en: 'Services & atmosphere', es: '¿Qué ofrecen?' }),
        prompt: Object.freeze({
          en: 'What food, drinks, and services does La Esquina de Chihuas offer?',
          es: '¿Qué servicios, comida y bebidas ofrecen en La Esquina de Chihuas?',
        }),
      }),
      Object.freeze({
        id: 'location-query',
        topic: 'location',
        label: Object.freeze({ en: 'Location', es: 'Ubicación' }),
        prompt: Object.freeze({
          en: 'Where is La Esquina de Chihuas located?',
          es: '¿Dónde se ubica La Esquina de Chihuas?',
        }),
      }),
    ]),
  }),
});

/**
 * Classifies an incoming customer message into an inquiry topic.
 */
export function classifyAttendantInquiry(message: string): AttendantInquiryTopic {
  const norm = message.toLowerCase();

  // 1. Medical diagnosis, prescription, health complaints
  if (
    /\b(medical|diagnosis|treat|prescription|doctor|illness|pain|sick|headache|dose|dosage|receta|m[eé]dico|diagn[oó]stico|dolor|enfermo|pastillas|tratamiento|s[ií]ntoma)\b/i.test(
      norm
    )
  ) {
    return 'medical';
  }

  // 2. Appointments / reservations
  if (
    /\b(appointment|schedule|book|booking|reservation|exam|optometrist|cita|agendar|reservar|examen de la vista)\b/i.test(
      norm
    )
  ) {
    return 'appointment';
  }

  // 3. Pricing / discounts / insurance
  if (
    /\b(cost|price|pricing|how much|dollar|pesos|discount|promotion|insurance|sale|cu[aá]nto cuesta|precio|costo|descuento|promoci[oó]n|seguro)\b/i.test(
      norm
    )
  ) {
    return 'pricing';
  }

  // 4. Inventory / product stock
  if (
    /\b(in stock|stock|inventory|product|brand|antibiotic|pill|medicine|medication|frames|lenses|glasses|sunglasses|armaz[oó]n|armazones|lentes|micas|medicamento|medicina|existencia|surtido|tienen)\b/i.test(
      norm
    )
  ) {
    return 'inventory';
  }

  // 5. Operating status (open right now, current status)
  if (
    /\b(open now|open right now|are you open|is it open|closed now|abierto ahorita|abierto en este momento|abren ahorita|est[aá] abierto|est[aá] cerrado)\b/i.test(
      norm
    )
  ) {
    return 'status';
  }

  // 6. Operating hours / schedule
  if (
    /\b(hours|schedule|operating days|what time do you open|what time do you close|close today|horario|horarios|a qu[eé] hora abren|a qu[eé] hora cierran|d[ií]as de atenci[oó]n)\b/i.test(
      norm
    )
  ) {
    return 'hours';
  }

  // 7. Location / address / directions
  if (
    /\b(where|location|address|directions|avenida|ju[aá]rez|find you|d[oó]nde est[aá]|ubicaci[oó]n|direcci[oó]n|c[oó]mo llego)\b/i.test(
      norm
    )
  ) {
    return 'location';
  }

  return 'general';
}

/**
 * Classifies inquiries specifically for Esteban Hernández (doorman at La Esquina de Chihuas).
 */
export function classifyEstebanInquiry(message: string): AttendantInquiryTopic {
  const norm = message.toLowerCase();

  // 1. Clearly off-topic / trivial / other NPCs / external live data
  if (
    /\b(clima|tiempo|lluvia|lloviendo|calor|fr[ií]o|weather|forecast|temperature|temperatura|tipo de cambio|d[oó]lar|dolares|dollar|exchange rate|peso|pesos mexicanos|fx|remesa|puente|bridge|cbp|fila|l[ií]nea|garita|wait time|el riman|riman|el yuri|yuri|g[uü]ero|mustang|cecy|valeria|carlos|elena|camila|se[nñ]or de los suelos|chiste|joke|noticia|news|pol[ií]tica|politics|hor[oó]scopo|novia|novio|edad|age|cu[aá]ntos a[nñ]os|tu vida|personal|fútbol fuera|quiniela)\b/i.test(
      norm
    ) &&
    !/\b(chihuas|esquina|resto[\s-]?bar|horario|abierto|cerrado|venden|ofrecen|alitas|boneless|cerveza|barra|ba[nñ]o|sal[oó]n)\b/i.test(
      norm
    )
  ) {
    return 'off_topic';
  }

  // 2. Business-related product questions about items La Esquina de Chihuas does NOT sell
  if (
    /\b(sand[ií]a|sand[ií]as|watermelon|fruta|frutas|fruit|pl[aá]tano|manzana|naranja|mango|aguacate|verdura|verduras|cigarro|cigarros|cigarrillo|cigarrillos|tabaco|cigarette|cigarettes|vape|vaper|puro|puros|medicamento|medicina|pastillas|farmacia|abarrotes|pan de muerto|caf[eé] de olla|frapp[eé]|lentes|armaz[oó]n|armazones|groceries)\b/i.test(
      norm
    )
  ) {
    return 'unavailable_item';
  }

  // 3. Explicit operating status
  if (
    /\b(open now|open right now|are you open|is it open|closed now|abierto ahorita|abierto en este momento|abren ahorita|est[aá] abierto|est[aá]n abiertos|est[aá] cerrado|est[aá]n cerrados|siguen abiertos)\b/i.test(
      norm
    )
  ) {
    return 'status';
  }

  // 4. Explicit hours / schedule
  if (
    /\b(hours|schedule|operating days|what time do you open|what time do you close|close today|horario|horarios|a qu[eé] hora abren|a qu[eé] hora cierran|d[ií]as de atenci[oó]n|qu[eé] d[ií]as abren)\b/i.test(
      norm
    )
  ) {
    return 'hours';
  }

  // 5. Location
  if (
    /\b(where|location|address|directions|avenida|ju[aá]rez|azucenas|find you|d[oó]nde est[aá]|d[oó]nde se ubica|ubicaci[oó]n|direcci[oó]n|c[oó]mo llego|entrada)\b/i.test(
      norm
    )
  ) {
    return 'location';
  }

  // 6. Services / food / drinks / venue features
  if (
    /\b(servicio|servicios|service|services|ofrecen|ofrece|venden|vende|tienen|menu|men[uú]|comida|food|alitas|wings|boneless|hamburguesa|hamburguesas|burgers|botana|botanas|snacks|cerveza|beer|coctel|cocteler[ií]a|bebida|bebidas|drinks|tragos|barra|bar|pantalla|pantallas|tv|deportes|sports|m[uú]sica|music|sal[oó]n|salones|ba[nñ]o|ba[nñ]os|sanitario|sanitarios|restroom|restrooms|estacionamiento|reservaci[oó]n|reservar|mesa|mesas|entrada|cover)\b/i.test(
      norm
    )
  ) {
    return 'services';
  }

  const base = classifyAttendantInquiry(message);
  if (base === 'pricing' || base === 'appointment' || base === 'medical' || base === 'inventory') {
    return base;
  }

  if (/^\s*(hola|buen[oa]s?( d[ií]as| tardes| noches)?|qu[eé] tal|hello|hi|hey|good (morning|afternoon|evening)|gracias|thanks)\b[!?. ]*$/i.test(norm)) {
    return 'general';
  }

  return 'off_topic';
}

export interface FormatAttendantFactOptions {
  readonly language?: 'en' | 'es';
}

/**
 * Formats schedule hours into a human-readable string.
 */
export function formatOperatingHoursDescription(
  schedule: BusinessSchedule,
  language: 'en' | 'es' = 'en'
): string {
  const isEs = language === 'es';
  const pad2 = (n: number) => n.toString().padStart(2, '0');
  const openStr = `${pad2(schedule.hours.openHour)}:${pad2(schedule.hours.openMinute)}`;
  const closeStr = `${pad2(schedule.hours.closeHour)}:${pad2(schedule.hours.closeMinute)}`;

  if (schedule.hoursByDay && Object.keys(schedule.hoursByDay).length > 0) {
    const fri = schedule.hoursByDay[5];
    const sat = schedule.hoursByDay[6];
    if (
      schedule.businessId === 'cafe:mexico-magico' &&
      fri && sat &&
      fri.openHour === 8 && fri.closeHour === 24 &&
      sat.openHour === 8 && sat.closeHour === 24
    ) {
      return isEs
        ? `Domingo a jueves de ${openStr} a ${closeStr}, viernes y sábado de 08:00 a 24:00 (${schedule.timeZone}).`
        : `Sunday through Thursday from ${openStr} to ${closeStr}, Friday and Saturday from 08:00 to 24:00 (${schedule.timeZone}).`;
    }
  }

  const daysEn = schedule.operatingDays.includes(0)
    ? 'Every day'
    : 'Monday through Saturday (closed Sunday)';
  const daysEs = schedule.operatingDays.includes(0)
    ? 'Todos los días'
    : 'Lunes a sábado (cerrado los domingos)';

  if (isEs) {
    return `${daysEs}, de ${openStr} a ${closeStr} (${schedule.timeZone}).`;
  }
  return `${daysEn}, from ${openStr} to ${closeStr} (${schedule.timeZone}).`;
}

/**
 * Builds a deterministic, guaranteed-safe response path for an attendant.
 * Used when the model fails, or to guarantee 100% adherence to authoritative facts
 * and knowledge boundaries.
 */
export function getDeterministicAttendantResponse(
  profile: BusinessAttendantProfile,
  status: BusinessOperationalStatus,
  schedule: BusinessSchedule,
  topic: AttendantInquiryTopic,
  _userMessage?: string,
  language: 'en' | 'es' = 'en'
): string {
  const isEs = language === 'es';
  const businessName = profile.businessCanonicalName;
  const attendantName = profile.name;
  const address = profile.verifiedAddress;
  const hoursDesc = formatOperatingHoursDescription(schedule, language);
  const evalLocalTime = formatBorderFetchTime(status.evaluatedAtUtc, language);

  switch (topic) {
    case 'status': {
      if (status.status === 'OPEN' || status.availabilityState === 'OPEN') {
        return isEs
          ? `¡Hola! Soy ${attendantName}, encargado virtual de ${businessName}. En este momento (${evalLocalTime}), el establecimiento se encuentra ABIERTO y recibiendo clientes. Hoy atendemos hasta las ${status.closeTimeCivil} (${status.timeZone}).`
          : `Hello! I'm ${attendantName}, virtual attendant for ${businessName}. As of our current verification (${evalLocalTime}), the business is OPEN and admitting customers. Today's service runs until ${status.closeTimeCivil} (${status.timeZone}).`;
      }
      if (status.status === 'CLOSING_SOON' || status.availabilityState === 'CLOSING_SOON') {
        return isEs
          ? `Atención: Soy ${attendantName} de ${businessName}. El local se encuentra POR CERRAR. Cierra a las ${status.closeTimeCivil} (${status.timeZone}) y ya no se admiten nuevos ingresos.`
          : `Notice: I'm ${attendantName} from ${businessName}. The business is currently CLOSING SOON. Doors close at ${status.closeTimeCivil} (${status.timeZone}), and new customer admissions are closed.`;
      }
      if (status.availabilityState === 'CLOSED_TODAY') {
        return isEs
          ? `Hola, soy ${attendantName}, encargado virtual de ${businessName}. En este momento (${evalLocalTime}), el establecimiento se encuentra CERRADO HOY. ${status.localizedSummary?.es ?? status.summaryMessage} Nuestro horario oficial es: ${hoursDesc}`
          : `Hello, I'm ${attendantName}, virtual attendant for ${businessName}. As of ${evalLocalTime}, the business is CLOSED TODAY. ${status.localizedSummary?.en ?? status.summaryMessage} Regular operating hours are: ${hoursDesc}`;
      }
      if (status.availabilityState === 'OUTSIDE_BUSINESS_HOURS') {
        return isEs
          ? `Hola, soy ${attendantName}, encargado virtual de ${businessName}. En este momento (${evalLocalTime}), el establecimiento se encuentra FUERA DE SU HORARIO DE ATENCIÓN. ${status.localizedSummary?.es ?? status.summaryMessage} Nuestro horario oficial es: ${hoursDesc}`
          : `Hello, I'm ${attendantName}, virtual attendant for ${businessName}. As of ${evalLocalTime}, the business is currently OUTSIDE OPERATING HOURS. ${status.localizedSummary?.en ?? status.summaryMessage} Regular operating hours are: ${hoursDesc}`;
      }
      if (status.availabilityState === 'UPSTREAM_UNAVAILABLE' || status.status === 'UPSTREAM_UNAVAILABLE') {
        return isEs
          ? `Hola, soy ${attendantName}, encargado virtual de ${businessName}. En este momento el sistema central de World Core no está disponible para verificar el estado en vivo. Sin embargo, nuestro horario oficial registrado es: ${hoursDesc}`
          : `Hello, I'm ${attendantName}, virtual attendant for ${businessName}. Live schedule verification from World Core is currently unavailable. However, our confirmed regular hours are: ${hoursDesc}`;
      }
      return isEs
        ? `Hola, soy ${attendantName}, encargado virtual de ${businessName}. En este momento (${evalLocalTime}), el establecimiento se encuentra CERRADO. ${status.summaryMessage} Nuestro horario oficial es: ${hoursDesc}`
        : `Hello, I'm ${attendantName}, virtual attendant for ${businessName}. As of ${evalLocalTime}, the business is currently CLOSED. ${status.summaryMessage} Regular operating hours are: ${hoursDesc}`;
    }

    case 'hours': {
      return isEs
        ? `Con gusto le informo: el horario oficial registrado para ${businessName} es ${hoursDesc}`
        : `Happy to help! The official confirmed schedule for ${businessName} is ${hoursDesc}`;
    }

    case 'location': {
      const spatialNote =
        profile.id === 'carlos-farmacia-attendant'
          ? isEs
            ? 'Nos ubicamos sobre la acera este de la Avenida Juárez, a unos 250 metros al sur del Puente Internacional Paso del Norte, justo frente a Óptica Fashion.'
            : 'We are located on the east side of Avenida Juárez, approximately 250 meters south of the Paso del Norte International Bridge, right across from Óptica Fashion.'
          : profile.id === 'esteban-chihuas-doorman'
          ? isEs
            ? 'Estamos sobre la acera oeste de la Avenida Benito Juárez, entre Grupo Billemex y México Mágico, con acceso de emergencia por 175 Azucenas.'
            : 'We are located on the west side of Avenida Benito Juárez, between Grupo Billemex and México Mágico, with an emergency exit on 175 Azucenas.'
          : profile.id === 'cecy-mexico-magico-attendant'
          ? isEs
            ? 'Nos ubicamos sobre la acera oeste de la Avenida Juárez, entre Azucenas y Gardenias, a unos pasos del Puente Internacional Paso del Norte.'
            : 'We are located on the west side of Avenida Juárez, between Azucenas and Gardenias, just steps from the Paso del Norte International Bridge.'
          : isEs
          ? 'Nos ubicamos sobre la acera oeste de la Avenida Juárez, frente a Farmacias Benavides y a pocos pasos del acceso peatonal al puente internacional.'
          : 'We are located on the west side of Avenida Juárez, directly across from Farmacias Benavides and just steps south of the international bridge entrance.';

      return isEs
        ? `La dirección oficial de ${businessName} es: ${address}. ${spatialNote}`
        : `The official address for ${businessName} is: ${address}. ${spatialNote}`;
    }

    case 'inventory': {
      if (profile.id === 'esteban-chihuas-doorman') {
        return isEs
          ? `Disculpe, como encargado de entrada de ${businessName} no cuento con inventario en vivo de barra ni cocina. Solo puedo orientarle sobre horarios, ubicación y servicios generales; con gusto puede consultar disponibilidad directamente adentro.`
          : `Excuse me, as the doorman at ${businessName}, I don't have access to live bar or kitchen inventory. I can only help with hours, location, and general services; please check availability directly inside.`;
      }
      if (profile.id === 'carlos-farmacia-attendant') {
        return isEs
          ? `Como encargado virtual de ${businessName}, solo tengo acceso al registro verificado de horarios y ubicación; no cuento con acceso al inventario de medicamentos en vivo ni a la lista de precios. Le sugiero visitar la sucursal directamente en ${address} durante nuestro horario de servicio para consultar existencias.`
          : `As a virtual attendant for ${businessName}, I only have access to verified schedule and location data; I do not have access to live medication inventory or pricing records. Please visit the pharmacy in person at ${address} during operating hours to check product availability.`;
      }
      return isEs
        ? `Como encargada virtual de ${businessName}, no tengo acceso al catálogo de armazones en existencia ni a precios en los datos verificados del sistema. Le invitamos a acudir a nuestra boutique en ${address} durante el horario habitual para ver modelos y presupuestos.`
        : `As a virtual attendant for ${businessName}, I do not have access to live frame inventory or price lists in our verified records. Please stop by our boutique at ${address} during regular hours to explore available styles.`;
    }

    case 'medical': {
      return isEs
        ? `Por razones de seguridad y salud, como asistente virtual no estoy autorizado para ofrecer asesoría médica, interpretar recetas ni recomendar tratamientos. Para cualquier consulta sobre medicamentos o salud, por favor consulte a un médico certificado o al farmacéutico en turno en ${businessName} (${address}).`
        : `For health and safety reasons, as a virtual assistant I am not authorized to provide medical advice, evaluate prescriptions, or suggest treatments. For any medication or healthcare question, please consult a certified doctor or the licensed pharmacist on duty at ${businessName} (${address}).`;
    }

    case 'pricing': {
      if (profile.id === 'esteban-chihuas-doorman') {
        return isEs
          ? `Disculpe, en la entrada de ${businessName} no cuento con la lista verificada de precios ni promociones vigentes. Puede consultar el menú directamente adentro durante nuestro horario de servicio (${hoursDesc}).`
          : `Excuse me, I don't have verified menu pricing or current promotions at the door of ${businessName}. Please check the menu directly inside during operating hours (${hoursDesc}).`;
      }
      if (profile.id === 'cecy-mexico-magico-attendant') {
        return isEs
          ? `¡Con gusto! Por ahora los cobros en México Mágico son simulados mientras se integra el sistema de cartera. Puedes probar con nuestros favoritos: Café de Olla ($35 MXN), Frappé ($55 MXN) y Pan de Muerto ($30 MXN).`
          : `Happy to help! Payments at México Mágico are currently simulated while the wallet system is wired up. You can try our quick favorites: Café de Olla ($35 MXN), Frappé ($55 MXN), and Pan de Muerto ($30 MXN).`;
      }
      return isEs
        ? `No dispongo de información de precios, promociones ni descuentos en los registros verificados del sistema para ${businessName}. Le sugerimos consultar directamente en tienda en ${address}.`
        : `I do not have access to verified pricing, discounts, or promotions for ${businessName}. Please check directly with the staff at ${address}.`;
    }

    case 'appointment': {
      if (profile.id === 'esteban-chihuas-doorman') {
        return isEs
          ? `Disculpe, en ${businessName} no manejamos un sistema de reservaciones en línea desde la entrada. Puede pasar directamente durante nuestro horario de servicio (${hoursDesc}).`
          : `Excuse me, ${businessName} does not handle online table reservations at the door. You're welcome to walk in directly during operating hours (${hoursDesc}).`;
      }
      return isEs
        ? `En los registros actuales de ${businessName} no contamos con un sistema de agenda o reserva de citas para exámenes optométricos. Le sugerimos acudir personalmente a ${address} durante nuestro horario (${hoursDesc}) para solicitar atención.`
        : `Our current verified records for ${businessName} do not include an appointment scheduling system for eye examinations. Please visit us in person at ${address} during regular hours (${hoursDesc}) for assistance.`;
    }

    case 'off_topic': {
      return isEs
        ? `Disculpe, en este momento me encuentro trabajando en la entrada de ${businessName} y no puedo ayudarle con ese tema. Con mucho gusto puedo informarle sobre nuestros horarios de atención o los servicios del establecimiento.`
        : `Excuse me, I'm currently on duty at the entrance of ${businessName} and cannot assist with that topic. I'd be glad to help you with our operating hours or venue services.`;
    }

    case 'unavailable_item': {
      return isEs
        ? `No, disculpe, en ${businessName} no manejamos ese producto. Aquí ofrecemos servicio de restaurante-bar con alitas, boneless, hamburguesas, botanas, cerveza, coctelería y dos salones con pantallas de deportes y música.`
        : `No, I'm sorry, ${businessName} does not carry that item. We are a resto-bar offering wings, boneless, burgers, snacks, beer, cocktails, and two dining halls with sports and music screens.`;
    }

    case 'services': {
      return isEs
        ? `Con mucho gusto. ${businessName} es un restaurante-bar con dos salones interiores, pantallas de deportes y música, sanitarios y barras completas. Ofrecemos alitas, boneless, hamburguesas, botanas, cerveza y coctelería. Nuestro horario es ${hoursDesc}`
        : `Certainly. ${businessName} is a resto-bar featuring two indoor halls, sports and music screens, restrooms, and full bar service. We offer wings, boneless, burgers, snacks, beer, and cocktails. Our hours are ${hoursDesc}`;
    }

    case 'general':
    default: {
      if (profile.id === 'esteban-chihuas-doorman') {
        return isEs
          ? `Buenas. Soy Esteban Hernández, encargado de entrada en ${businessName}. Estoy a sus órdenes únicamente para informarle sobre nuestros horarios (${hoursDesc}), estado de apertura y servicios del establecimiento.`
          : `Good day. I'm Esteban Hernández, doorman at ${businessName}. I'm at your service strictly for information about our operating hours (${hoursDesc}), current status, and venue services.`;
      }
      if (profile.id === 'cecy-mexico-magico-attendant') {
        return isEs
          ? `¡Buen día, bienvenido! Soy Cecy, de México Mágico. ¡Pase con confianza! Te recomiendo muchísimo nuestro Café de Olla calientito ($35 MXN), el Frappé ($55 MXN) o el Pan de Muerto ($30 MXN) — los pagos aquí son simulados por ahora. Atendemos ${hoursDesc}`
          : `Good day, welcome in! I'm Cecy from México Mágico. Come on in! I really recommend our warm Café de Olla ($35 MXN), Frappé ($55 MXN), or Pan de Muerto ($30 MXN) — payments are simulated for now. Our hours are ${hoursDesc}`;
      }
      return isEs
        ? `¡Hola! Soy ${attendantName}, ${profile.role.es} de ${businessName}. Estoy aquí para orientarle sobre nuestros horarios de atención (${hoursDesc}) y nuestra ubicación en ${address}. ¿En qué le puedo colaborar hoy?`
        : `Hello! I'm ${attendantName}, ${profile.role.en} for ${businessName}. I'm here to assist you with our confirmed business hours (${hoursDesc}) and store location at ${address}. How may I help you today?`;
    }
  }
}

/**
 * Builds the Meta Muse Spark prompt bounded strictly by the attendant profile,
 * authoritative business schedule, and operational status.
 */
export function buildBusinessAttendantPrompt(
  profile: BusinessAttendantProfile,
  status: BusinessOperationalStatus,
  schedule: BusinessSchedule,
  userMessage: string,
  language: 'en' | 'es'
): { systemPrompt: string; userContent: string } {
  const isEs = language === 'es';
  const hoursDesc = formatOperatingHoursDescription(schedule, language);
  const evalLocalTime = formatBorderFetchTime(status.evaluatedAtUtc, language);

  const estebanScopeEs =
    profile.id === 'esteban-chihuas-doorman'
      ? `\nREGLAS ADICIONALES DE ESTEBAN HERNÁNDEZ (ESTRICTAS):
- Tu tono es serio, respetuoso y amable. Nunca bromees ni entables plática casual.
- Responde SOLO sobre horarios, estado de apertura, ubicación, servicios del restaurante-bar (alitas, boneless, hamburguesas, botanas, cerveza, coctelería, dos salones con pantallas, sanitarios) y si venden o no un producto específico (por ejemplo, si preguntan por sandías, fruta individual o cigarros, di amablemente que NO).
- Si preguntan cualquier cosa ajena al negocio (clima, tipo de cambio, dólar, otros NPCs como El Riman, tiempos del puente, noticias, charla personal), pide disculpas con cortesía y di que no puedes ayudar con eso porque estás trabajando.\n`
      : '';
  const estebanScopeEn =
    profile.id === 'esteban-chihuas-doorman'
      ? `\nADDITIONAL STRICT RULES FOR ESTEBAN HERNÁNDEZ:
- Keep a serious, respectful, polite tone. No jokes or casual small talk.
- Answer ONLY about hours, open/closed status, location, resto-bar services (wings, boneless, burgers, snacks, beer, cocktails, two halls with screens, restrooms), and whether specific items are sold (e.g., politely say NO if asked about watermelons, individual fruit, or cigarettes).
- If asked anything unrelated to the business (weather, exchange rates, dollar, other NPCs like El Riman, bridge wait times, news, personal chat), politely apologize and state that you cannot help with that because you are working.\n`
      : '';

  const systemPrompt = isEs
    ? `Eres ${profile.name}, ${profile.role.es} de "${profile.businessCanonicalName}" en la comunidad virtual de Ciudad Juárez.
PERSONALIDAD: ${profile.personality.es}
DIVULGACIÓN: Eres un personaje virtual simulado por IA (${profile.virtualMarker.es}). No eres un empleado de carne y hueso ni un profesional médico u optometrista.
REGLAS CRÍTICAS DE VERACIDAD:
1. Nombre comercial: Mantén estrictamente "${profile.businessCanonicalName}". Nunca lo traduzcas, transliteres ni modifiques.
2. Estado y horarios: Básate EXCLUSIVAMENTE en los DATOS AUTORITATIVOS VERIFICADOS proporcionados abajo. Si el negocio está ${status.status}, dilo claramente sin inventar.
3. Límites estrictos de conocimiento:
   - NUNCA inventes existencias de medicamentos, inventario de productos, armazones ni disponibilidad en vivo.
   - NUNCA inventes precios, descuentos, costos en dólares o pesos ni promociones.
   - NUNCA des diagnósticos médicos, interpretaciones de recetas ni consejos clínicos de salud.
   - NUNCA inventes que se pueden agendar citas si no está en los datos verificados.
4. Cuando el usuario pregunte por inventario, precios, recetas o salud: Sé cortés, explica amablemente que como encargado virtual solo cuentas con información de horarios y ubicación, y sugiérele acudir a la sucursal física en ${profile.verifiedAddress} o consultar a un profesional de la salud.
5. Responde de forma concisa, cálida y natural en español.${estebanScopeEs}`
    : `You are ${profile.name}, the ${profile.role.en} for "${profile.businessCanonicalName}" in the Ciudad Juárez virtual community.
PERSONALITY: ${profile.personality.en}
DISCLOSURE: You are a fictional virtual character simulated by AI (${profile.virtualMarker.en}). You are NOT a real human employee, pharmacist, or eye care specialist.
CRITICAL TRUTH INVARIANTS:
1. Business name: Keep "${profile.businessCanonicalName}" strictly unaltered. Do not translate or modify it.
2. Operational state: Base your answer EXCLUSIVELY on the AUTHORITATIVE VERIFIED DATA provided below. If the business is currently ${status.status}, state it accurately.
3. Strict knowledge boundaries:
   - NEVER invent medication inventory, product stock levels, frame styles, or live availability.
   - NEVER invent prices, discounts, dollar/peso costs, or promotions.
   - NEVER offer medical diagnoses, prescription analysis, or individualized clinical advice.
   - NEVER pretend to book appointments or exams if not supported by verified data.
4. When asked about inventory, pricing, prescriptions, or clinical questions: Be polite and explain that as a virtual attendant you only have verified operating hours and location data, and invite them to visit the physical store at ${profile.verifiedAddress} or consult a licensed professional.
5. Respond concisely, courteously, and naturally in American English.${estebanScopeEn}`;

  const userContent = [
    `CUSTOMER QUERY: "${userMessage}"`,
    '',
    '--- AUTHORITATIVE STOREFRONT FACTS (WORLD CORE SNAPSHOT) ---',
    `Establishment: ${profile.businessCanonicalName} (ID: ${profile.businessId})`,
    `Attendant: ${profile.name} (${profile.role[language]})`,
    `Virtual Disclosure: ${profile.virtualMarker[language]}`,
    `Physical Address: ${profile.verifiedAddress}`,
    `Evaluated Time: ${evalLocalTime}`,
    `Current Operating Status: ${status.status} (${status.availabilityState ?? status.status}, isOpen: ${status.isOpen ? 'YES' : 'NO'}, admissionPermitted: ${status.admissionPermitted ? 'YES' : 'NO'})`,
    `Today's Schedule: Open ${status.openTimeCivil} to ${status.closeTimeCivil} (${status.timeZone})`,
    `Last Entry Cutoff: ${status.cutoffTimeCivil}`,
    `Weekly Operating Days: ${hoursDesc}`,
    `Official Status Summary: ${status.summaryMessage}`,
    '-----------------------------------------------------------',
    'Please answer the customer inquiry grounded strictly in these facts and observe all knowledge boundaries.',
  ].join('\n');

  return { systemPrompt, userContent };
}

// ---------------------------------------------------------------------------
// WORLD CORE INTERACTION / ACTIVITY / MOVEMENT PROJECTIONS FOR CECY (MÉXICO MÁGICO)
// ---------------------------------------------------------------------------

export const CECY_NPC_ID = 'cecy-mexico-magico-attendant' as const;
export const CECY_PLACE_ID = 'cafe:mexico-magico' as const;
export const CECY_STATION_POSITION = Object.freeze({ x: -13.38, y: 0.38, z: -15.36 });
export const CECY_STATION_HEADING = Object.freeze({ x: 0, z: 1 });

export function buildCecyActivitySnapshot(
  status: BusinessOperationalStatus
): NpcActivitySnapshot {
  const isOpen = status.isOpen;
  const civil = status.civilTime;
  const dayNames = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
  const pad2 = (n: number) => n.toString().padStart(2, '0');
  const localCivilTime = `${civil.year}-${pad2(civil.month)}-${pad2(civil.day)} ${pad2(civil.hour)}:${pad2(civil.minute)}`;

  return Object.freeze({
    npcId: CECY_NPC_ID,
    canonicalName: 'Cecy',
    actorArchetype: 'business_attendant',
    hasEmploymentSchedule: true,
    canEnterOffDuty: true,
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    state: isOpen ? 'available' : 'off_duty',
    activityTitle: isOpen
      ? Object.freeze({ en: 'Serving behind the counter', es: 'Atendiendo detrás del mostrador' })
      : Object.freeze({ en: 'Café closed', es: 'Cafetería cerrada' }),
    activityDescription: isOpen
      ? Object.freeze({
          en: 'Cecy is welcoming customers at México Mágico (Sun–Thu 08:00–22:00, Fri–Sat 08:00–24:00).',
          es: 'Cecy está recibiendo clientes en México Mágico (Dom–Jue 08:00–22:00, Vie–Sáb 08:00–24:00).',
        })
      : Object.freeze({
          en: 'México Mágico is currently closed outside business hours.',
          es: 'México Mágico se encuentra cerrado fuera de su horario de atención.',
        }),
    currentLocation: CECY_PLACE_ID,
    locationName: Object.freeze({ en: 'México Mágico', es: 'México Mágico' }),
    canInteract: isOpen,
    interactionNotice: isOpen
      ? null
      : Object.freeze({
          en: 'México Mágico is currently closed (Sun–Thu 08:00–22:00, Fri–Sat 08:00–24:00).',
          es: 'México Mágico está cerrado ahorita (Dom–Jue 08:00–22:00, Vie–Sáb 08:00–24:00).',
        }),
    evaluatedAt: status.evaluatedAtUtc,
    timeZone: status.timeZone,
    localCivilTime,
    dayOfWeek: civil.dayOfWeek,
    dayName: dayNames[civil.dayOfWeek] ?? 'Monday',
    nextTransitionTime: null,
    isDemonstrationSchedule: true,
    demonstrationNotice: Object.freeze({
      en: 'Grounded in authoritative México Mágico business hours.',
      es: 'Basado en el horario oficial de México Mágico.',
    }),
  });
}

export function buildCecyMovementSnapshot(
  status: BusinessOperationalStatus
): NpcMovementSnapshot {
  const isOpen = status.isOpen;
  const civil = status.civilTime;
  const pad2 = (n: number) => n.toString().padStart(2, '0');
  const localCivilTime = `${civil.year}-${pad2(civil.month)}-${pad2(civil.day)} ${pad2(civil.hour)}:${pad2(civil.minute)}`;

  return Object.freeze({
    npcId: CECY_NPC_ID,
    canonicalName: 'Cecy',
    actorArchetype: 'business_attendant',
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    movementState: 'arrived',
    currentWaypointId: 'mexico-magico-barista-station',
    destinationWaypointId: null,
    activeRouteId: null,
    position: CECY_STATION_POSITION,
    forwardHeading: CECY_STATION_HEADING,
    progression: 1,
    movementStartTime: null,
    expectedDurationSeconds: 0,
    associatedPlaceId: CECY_PLACE_ID,
    activityState: isOpen ? 'available' : 'off_duty',
    activityTitle: isOpen
      ? Object.freeze({ en: 'Serving behind the counter', es: 'Atendiendo detrás del mostrador' })
      : Object.freeze({ en: 'Café closed', es: 'Cafetería cerrada' }),
    evaluatedAt: status.evaluatedAtUtc,
    timeZone: status.timeZone,
    localCivilTime,
    isDemonstrationMovement: true,
    demonstrationNotice: Object.freeze({
      en: 'Bounded barista pocket behind the POS counter at México Mágico.',
      es: 'Área acotada de barista detrás del mostrador de México Mágico.',
    }),
    behaviorProfileType: 'fixed_anchor_scheduled',
    autonomousBehaviorState: isOpen ? 'fixed_station' : 'off_duty',
    controlMode: 'scheduled_routine_transition',
    currentSpeedMps: 0,
    maxCatchUpSpeedMps: 0.42,
    isSuspendedByPlayerInteraction: false,
    suspendedByPlayerId: null,
    withinAuthorizedDomain: true,
    activeSegmentEndPosition: CECY_STATION_POSITION,
  });
}

export function buildCecyInteractionContext(
  status: BusinessOperationalStatus
): NpcInteractionContext {
  const isOpen = status.isOpen;
  const civil = status.civilTime;
  const pad2 = (n: number) => n.toString().padStart(2, '0');
  const localCivilTime = `${civil.year}-${pad2(civil.month)}-${pad2(civil.day)} ${pad2(civil.hour)}:${pad2(civil.minute)}`;

  return Object.freeze({
    npcId: CECY_NPC_ID,
    canonicalName: 'Cecy',
    actorArchetype: 'business_attendant',
    hasEmploymentSchedule: true,
    canEnterOffDuty: true,
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    role: BUSINESS_ATTENDANT_ROSTER['cecy-mexico-magico-attendant'].role,
    activityState: isOpen ? 'available' : 'off_duty',
    activityTitle: isOpen
      ? Object.freeze({ en: 'Serving behind the counter', es: 'Atendiendo detrás del mostrador' })
      : Object.freeze({ en: 'Café closed', es: 'Cafetería cerrada' }),
    activityDescription: isOpen
      ? Object.freeze({
          en: 'Cecy is ready behind the counter at México Mágico.',
          es: 'Cecy te espera detrás del mostrador en México Mágico.',
        })
      : Object.freeze({
          en: 'México Mágico is currently closed.',
          es: 'México Mágico está cerrado en este momento.',
        }),
    interactionAvailability: isOpen ? 'available_normal' : 'off_duty',
    interactionMode: isOpen ? 'normal_service' : 'closed',
    canInitiateConversation: isOpen,
    isAvailableForNormalService: isOpen,
    isMoving: false,
    movementState: 'arrived',
    currentWaypointId: 'mexico-magico-barista-station',
    currentWaypointLabel: Object.freeze({
      en: 'México Mágico POS Counter',
      es: 'Mostrador de México Mágico',
    }),
    associatedPlaceId: CECY_PLACE_ID,
    destinationWaypointId: null,
    destinationWaypointLabel: null,
    activeRouteId: null,
    progression: 1,
    decisionReason: isOpen
      ? Object.freeze({
          en: 'México Mágico is open; Cecy is available behind the counter.',
          es: 'México Mágico está abierto; Cecy está disponible detrás del mostrador.',
        })
      : Object.freeze({
          en: 'México Mágico is closed outside operating hours.',
          es: 'México Mágico está cerrado fuera de horario.',
        }),
    dialogueGuidance: Object.freeze({
      en: 'Warm, cheerful, casual yet respectful café barista grounded in verified México Mágico hours.',
      es: 'Barista amable, alegre y respetuosa con trato casual, basada en el horario oficial de México Mágico.',
    }),
    contextualGreeting: Object.freeze({
      en: '"Good day, welcome in!"',
      es: '"¡Buen día, bienvenido, pase!"',
    }),
    evaluatedAt: status.evaluatedAtUtc,
    timeZone: status.timeZone,
    localCivilTime,
    isDemonstrationContext: true,
    demonstrationNotice: Object.freeze({
      en: 'Grounded in authoritative México Mágico business hours.',
      es: 'Basado en el horario oficial de México Mágico.',
    }),
  });
}

// ---------------------------------------------------------------------------
// WORLD CORE INTERACTION / ACTIVITY / MOVEMENT PROJECTIONS FOR ESTEBAN (LA ESQUINA DE CHIHUAS)
// ---------------------------------------------------------------------------

export const ESTEBAN_NPC_ID = 'esteban-chihuas-doorman' as const;
export const ESTEBAN_PLACE_ID = 'restaurant:la-esquina-de-chihuas' as const;
export const ESTEBAN_EXTERIOR_POSITION = Object.freeze({ x: -11.58, y: 0.2, z: -18.44 });
export const ESTEBAN_OFFDUTY_POSITION = Object.freeze({ x: -19.15, y: 0.2, z: -17.25 });
export const ESTEBAN_EXTERIOR_HEADING = Object.freeze({ x: 1, z: 0 });
export const ESTEBAN_OFFDUTY_HEADING = Object.freeze({ x: 0, z: -1 });

/**
 * Esteban is On Duty while La Esquina de Chihuas is open AND not inside the final
 * 5-minute closing buffer (01:55..01:59 before 02:00 close).
 */
export function isEstebanOnDuty(status: BusinessOperationalStatus): boolean {
  if (!status.isOpen) return false;
  const civil = status.civilTime;
  const minutesOfDay = civil.hour * 60 + civil.minute;
  if (minutesOfDay >= 115 && minutesOfDay < 120) {
    return false;
  }
  return true;
}

export function buildEstebanActivitySnapshot(
  status: BusinessOperationalStatus
): NpcActivitySnapshot {
  const onDuty = isEstebanOnDuty(status);
  const civil = status.civilTime;
  const dayNames = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
  const pad2 = (n: number) => n.toString().padStart(2, '0');
  const localCivilTime = `${civil.year}-${pad2(civil.month)}-${pad2(civil.day)} ${pad2(civil.hour)}:${pad2(civil.minute)}`;

  return Object.freeze({
    npcId: ESTEBAN_NPC_ID,
    canonicalName: 'Esteban Hernández',
    actorArchetype: 'business_attendant',
    hasEmploymentSchedule: true,
    canEnterOffDuty: true,
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    state: onDuty ? 'available' : 'off_duty',
    activityTitle: onDuty
      ? Object.freeze({ en: 'Seated at the entrance', es: 'Sentado en la entrada' })
      : Object.freeze({ en: 'Off duty inside Salón 1', es: 'Fuera de servicio en Salón 1' }),
    activityDescription: onDuty
      ? Object.freeze({
          en: 'Esteban Hernández is on duty outside La Esquina de Chihuas (13:00–01:55 daily).',
          es: 'Esteban Hernández está de turno en la entrada de La Esquina de Chihuas (13:00–01:55 diario).',
        })
      : Object.freeze({
          en: 'Esteban Hernández is off duty beside the Salón 1 bar until opening at 13:00.',
          es: 'Esteban Hernández está fuera de servicio junto a la barra del Salón 1 hasta la apertura a las 13:00.',
        }),
    currentLocation: ESTEBAN_PLACE_ID,
    locationName: Object.freeze({ en: 'La Esquina de Chihuas', es: 'La Esquina de Chihuas' }),
    canInteract: onDuty,
    interactionNotice: onDuty
      ? null
      : Object.freeze({
          en: 'Esteban Hernández is currently off duty (returns at 13:00 when La Esquina de Chihuas opens).',
          es: 'Esteban Hernández se encuentra fuera de servicio (regresa a las 13:00 al abrir La Esquina de Chihuas).',
        }),
    evaluatedAt: status.evaluatedAtUtc,
    timeZone: status.timeZone,
    localCivilTime,
    dayOfWeek: civil.dayOfWeek,
    dayName: dayNames[civil.dayOfWeek] ?? 'Monday',
    nextTransitionTime: null,
    isDemonstrationSchedule: true,
    demonstrationNotice: Object.freeze({
      en: 'Grounded in authoritative La Esquina de Chihuas business hours (13:00–02:00 daily, 5-min pre-close).',
      es: 'Basado en el horario oficial de La Esquina de Chihuas (13:00–02:00 diario, retiro 5 min antes).',
    }),
  });
}

export function buildEstebanMovementSnapshot(
  status: BusinessOperationalStatus
): NpcMovementSnapshot {
  const onDuty = isEstebanOnDuty(status);
  const civil = status.civilTime;
  const pad2 = (n: number) => n.toString().padStart(2, '0');
  const localCivilTime = `${civil.year}-${pad2(civil.month)}-${pad2(civil.day)} ${pad2(civil.hour)}:${pad2(civil.minute)}`;

  return Object.freeze({
    npcId: ESTEBAN_NPC_ID,
    canonicalName: 'Esteban Hernández',
    actorArchetype: 'business_attendant',
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    movementState: 'arrived',
    currentWaypointId: onDuty ? 'chihuas-entrance-stool' : 'chihuas-salon1-bar-offduty',
    destinationWaypointId: null,
    activeRouteId: null,
    position: onDuty ? ESTEBAN_EXTERIOR_POSITION : ESTEBAN_OFFDUTY_POSITION,
    forwardHeading: onDuty ? ESTEBAN_EXTERIOR_HEADING : ESTEBAN_OFFDUTY_HEADING,
    progression: 1,
    movementStartTime: null,
    expectedDurationSeconds: 0,
    associatedPlaceId: ESTEBAN_PLACE_ID,
    activityState: onDuty ? 'available' : 'off_duty',
    activityTitle: onDuty
      ? Object.freeze({ en: 'Seated at the entrance', es: 'Sentado en la entrada' })
      : Object.freeze({ en: 'Off duty inside Salón 1', es: 'Fuera de servicio en Salón 1' }),
    evaluatedAt: status.evaluatedAtUtc,
    timeZone: status.timeZone,
    localCivilTime,
    isDemonstrationMovement: true,
    demonstrationNotice: Object.freeze({
      en: 'Entrance doorman stool station and off-duty Salón 1 bar station.',
      es: 'Puesto con banco en entrada y resguardo fuera de servicio junto a barra del Salón 1.',
    }),
    behaviorProfileType: 'fixed_anchor_scheduled',
    autonomousBehaviorState: onDuty ? 'fixed_station' : 'off_duty',
    controlMode: 'scheduled_routine_transition',
    currentSpeedMps: 0,
    maxCatchUpSpeedMps: 1.0,
    isSuspendedByPlayerInteraction: false,
    suspendedByPlayerId: null,
    withinAuthorizedDomain: true,
    activeSegmentEndPosition: onDuty ? ESTEBAN_EXTERIOR_POSITION : ESTEBAN_OFFDUTY_POSITION,
  });
}

export function buildEstebanInteractionContext(
  status: BusinessOperationalStatus
): NpcInteractionContext {
  const onDuty = isEstebanOnDuty(status);
  const civil = status.civilTime;
  const pad2 = (n: number) => n.toString().padStart(2, '0');
  const localCivilTime = `${civil.year}-${pad2(civil.month)}-${pad2(civil.day)} ${pad2(civil.hour)}:${pad2(civil.minute)}`;

  return Object.freeze({
    npcId: ESTEBAN_NPC_ID,
    canonicalName: 'Esteban Hernández',
    actorArchetype: 'business_attendant',
    hasEmploymentSchedule: true,
    canEnterOffDuty: true,
    isWitness: false,
    witnessClassification: 'none',
    witnessId: null,
    role: BUSINESS_ATTENDANT_ROSTER['esteban-chihuas-doorman'].role,
    activityState: onDuty ? 'available' : 'off_duty',
    activityTitle: onDuty
      ? Object.freeze({ en: 'Seated at the entrance', es: 'Sentado en la entrada' })
      : Object.freeze({ en: 'Off duty inside Salón 1', es: 'Fuera de servicio en Salón 1' }),
    activityDescription: onDuty
      ? Object.freeze({
          en: 'Esteban Hernández is on duty at the front door of La Esquina de Chihuas.',
          es: 'Esteban Hernández está de turno en la entrada de La Esquina de Chihuas.',
        })
      : Object.freeze({
          en: 'Esteban Hernández is off duty inside Salón 1 until 13:00.',
          es: 'Esteban Hernández está fuera de servicio en el Salón 1 hasta las 13:00.',
        }),
    interactionAvailability: onDuty ? 'available_normal' : 'off_duty',
    interactionMode: onDuty ? 'normal_service' : 'closed',
    canInitiateConversation: onDuty,
    isAvailableForNormalService: onDuty,
    isMoving: false,
    movementState: 'arrived',
    currentWaypointId: onDuty ? 'chihuas-entrance-stool' : 'chihuas-salon1-bar-offduty',
    currentWaypointLabel: onDuty
      ? Object.freeze({
          en: 'La Esquina de Chihuas Entrance',
          es: 'Entrada de La Esquina de Chihuas',
        })
      : Object.freeze({
          en: 'Salón 1 Bar (Off Duty)',
          es: 'Barra del Salón 1 (Fuera de servicio)',
        }),
    associatedPlaceId: ESTEBAN_PLACE_ID,
    destinationWaypointId: null,
    destinationWaypointLabel: null,
    activeRouteId: null,
    progression: 1,
    decisionReason: onDuty
      ? Object.freeze({
          en: 'La Esquina de Chihuas is open and before the 5-minute closing buffer; Esteban is on duty.',
          es: 'La Esquina de Chihuas está abierto y antes del retiro de 5 minutos; Esteban está de turno.',
        })
      : Object.freeze({
          en: 'Within 5 minutes of closing or outside operating hours; Esteban is off duty.',
          es: 'A 5 minutos del cierre o fuera de horario; Esteban está fuera de servicio.',
        }),
    dialogueGuidance: Object.freeze({
      en: 'Serious, courteous doorman focused strictly on La Esquina de Chihuas hours, status, location, and services.',
      es: 'Encargado de entrada serio y amable enfocado únicamente en horarios, estado, ubicación y servicios de La Esquina de Chihuas.',
    }),
    contextualGreeting: Object.freeze({
      en: '"Good day. How may I assist you regarding La Esquina de Chihuas?"',
      es: '"Buenas. ¿En qué le puedo informar sobre La Esquina de Chihuas?"',
    }),
    evaluatedAt: status.evaluatedAtUtc,
    timeZone: status.timeZone,
    localCivilTime,
    isDemonstrationContext: true,
    demonstrationNotice: Object.freeze({
      en: 'Grounded in authoritative La Esquina de Chihuas business hours.',
      es: 'Basado en el horario oficial de La Esquina de Chihuas.',
    }),
  });
}
