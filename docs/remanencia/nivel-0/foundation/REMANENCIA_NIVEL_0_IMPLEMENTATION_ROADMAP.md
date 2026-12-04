# Remanencia — Nivel 0: Hoja de ruta y decisiones abiertas

**Versión:** 0.1 — borrador fundacional  
**Fecha:** 1 de diciembre de 2026  
**Estado:** Orientación de trabajo; las fases se ajustarán según los prototipos

## 1. Propósito

Esta hoja de ruta traduce los fundamentos narrativos en una secuencia de trabajo incremental. No es una orden para implementar todas las fases de inmediato ni una especificación técnica completa.

La prioridad es conservar la calidad del Nivel 0 existente, introducir la nueva premisa sin romper sistemas ya aceptados y validar primero la experiencia central: el jugador se dirige al hotel, el hotel decide y la salida depende de esa decisión.

## 2. Restricciones y continuidad del proyecto

Las siguientes condiciones deben preservarse durante cualquier trabajo relacionado con esta dirección:

- El proyecto activo es `MyVirtualCommunity-AI-Hackathon-Edition`, en la rama de trabajo `product/unity-fellowship-2027`.
- El repositorio de referencia `MyVirtualCommunity` permanece estrictamente de solo lectura y no debe modificarse.
- World Core es la autoridad del estado del mundo; Unity es la capa de presentación.
- La progresión narrativa de Remanencia debe permanecer aislada del estado real del World Core y de la capa comunitaria de MyVirtualCommunity.
- La entrada al hotel es una entrada de solo ida dentro de la ficción. La puerta convencional de entrada no se debe reutilizar como salida.
- La Habitación 111-B permanece oculta en el directorio público.
- Threshold of Trust es actualmente el único punto de salida autorizado de Nivel 0 y debe integrarse con la nueva decisión del hotel, no duplicarse con un segundo sistema de escape.
- El trabajo aceptado de los elevadores Bay 1 y Bay 2 debe conservarse. Ninguna ampliación narrativa debe reabrir su geometría, lógica o presentación sin una razón explícita y un alcance aprobado.
- Se conserva el inventario actual de iluminación como restricción de regresión; cualquier cambio en el número de luces requiere aprobación explícita.
- No realizar commits, pushes ni sincronizaciones en nombre del usuario. La revisión y sincronización del repositorio siguen bajo su control.

Antes de cada tarea, el agente de implementación debe verificar el estado real del repositorio y proteger cualquier cambio local no sincronizado. No debe asumir que un informe anterior describe el estado actual.

## 3. Estrategia general

**Construir la experiencia central antes de ampliar el mundo.**

No se recomienda empezar construyendo otro territorio, nuevos acertijos o una red extensa de personajes. Primero debe comprobarse que el hotel como entidad resulta convincente y que su procedimiento de salida es comprensible sin resultar obvio.

El orden recomendado es:

1. consolidar los puntos narrativos y las decisiones de diseño;
2. auditar cómo encajan la 111-B y Threshold of Trust con el nuevo flujo;
3. definir y mantener el contrato técnico entre la propuesta del modelo del hotel, la autoridad narrativa local en Unity (`HotelNarrativeCoordinator` / `PlayerProgressionService`) y la ejecución física de la transición, manteniendo el diálogo y las decisiones por jugador aislados del estado compartido del World Core (ver [REMANENCIA_HOTEL_ENTITY_TECHNICAL_CONTRACT.md](REMANENCIA_HOTEL_ENTITY_TECHNICAL_CONTRACT.md));
4. prototipar la interacción de texto y sus resultados;
5. integrar el intercomunicador en el entorno y validar el ritmo narrativo;
6. añadir voz como modalidad alternativa, si la calidad y la privacidad de la experiencia lo justifican;
7. integrar teléfono, llamada y activación del umbral;
8. probar los estados de regreso, retención y salida engañosa;
9. ajustar la presión ambiental y el sistema de radiación por separado;
10. considerar expansiones futuras solo cuando el núcleo funcione.

## 4. Fases recomendadas

### Fase 0 — Base documental y preflight

**Objetivo:** asegurar que narrativa, reglas y estado técnico actual están alineados.

Trabajo:

- incorporar estos documentos al repositorio activo cuando el usuario lo indique;
- revisar los documentos de diseño existentes de Nivel 0, 111-B, Threshold of Trust y progresión narrativa;
- identificar qué partes del flujo actual de salida se conservan y cuáles solo requieren quedar condicionadas por la decisión del hotel;
- inspeccionar el estado real de escenas, builders, scripts, pruebas y cambios locales antes de editar.

**No hacer:** modificar escenas o scripts en esta fase únicamente por haber creado estos documentos.

**Criterio de salida:** existe una descripción fiel del flujo actual y una lista acotada de cambios necesarios, sin alterar la experiencia funcional.

### Fase 1 — Contrato narrativo y técnico de la entidad

**Objetivo:** establecer cómo una petición se convierte en una decisión local autorizada sin acoplar la narrativa individual al estado compartido de World Core ni permitir que el modelo controle Unity directamente. *(Base contractual provisional documentada en [REMANENCIA_HOTEL_ENTITY_TECHNICAL_CONTRACT.md](REMANENCIA_HOTEL_ENTITY_TECHNICAL_CONTRACT.md).)*

Trabajo:

- definir los estados de interacción y del procedimiento telefónico (`READY`, `SUBMITTING`, `UNDECIDED`, `RETAINED`, `CALL_PENDING`, `CALL_ANSWERED`, `EXIT_READY`, `TRANSITIONING`, `COMPLETED`);
- definir la lista cerrada de contexto observable permitido (`observedContext`) que puede recibir la entidad;
- definir los resultados estructurados permitidos (`UNDECIDED`, `RETAIN`, `GRANT_ORIGIN`, `GRANT_OTHER_REMANENCIA`), silencio válido (`SILENCE`) y la emisión de autorización de un solo uso vinculada al destino;
- separar la interpretación generativa (orquestación HTTP neutral respecto al proveedor en Node.js) de la autoridad narrativa local en Unity (`HotelNarrativeCoordinator` + migración de esquema de `PlayerProgressionService`), manteniendo el World Core únicamente para el estado compartido de `MyVirtualCommunity` y la ocupación existente en `/api/secret-vault/*`;
- definir los casos de error técnico, duplicados/desorden, destino alternativo no registrado y fallo de guardado local sin confundir errores con `RETAIN`;
- definir límites de uso y retención de texto/audio según las necesidades del proyecto.

**Criterio de salida:** contrato revisable y acotado en [REMANENCIA_HOTEL_ENTITY_TECHNICAL_CONTRACT.md](REMANENCIA_HOTEL_ENTITY_TECHNICAL_CONTRACT.md), sin dependencia de un proveedor concreto hasta que se apruebe.

### Fase 2 — Prototipo de interacción por texto

**Objetivo:** validar primero la personalidad y el criterio del hotel sin añadir complejidad de voz.

Trabajo:

- prototipar una interacción libre de texto desde el intercomunicador;
- comprobar que el hotel no actúa como chatbot genérico;
- probar peticiones accidentales, curiosas, evasivas, contradictorias y claramente arrepentidas;
- verificar que repetir palabras clave no revela ni garantiza una salida;
- validar los tres resultados narrativos sin mostrar puntuaciones.

**Criterio de salida:** la interacción se siente como una solicitud dirigida a una institución extraña y no como un examen de palabras correctas.

### Fase 3 — Integración ambiental del intercomunicador

**Objetivo:** hacer que la interacción pertenezca físicamente al hotel.

Trabajo:

- seleccionar una ubicación coherente con la circulación y el lenguaje arquitectónico existentes;
- diseñar el dispositivo, su señalización y su respuesta sonora;
- asegurar que el jugador pueda descubrirlo sin un marcador de misión excesivo;
- mantener el graffiti como pista ambiental, no como instrucción emergente de interfaz.

**Criterio de salida:** el jugador entiende que puede dirigirse al hotel sin recibir una explicación extensa.

### Fase 4 — Voz opcional

**Objetivo:** permitir hablarle al hotel sin que el micrófono sea obligatorio.

Trabajo:

- incorporar captura y transcripción con consentimiento explícito;
- conservar el canal de texto como alternativa completa;
- probar ruido ambiental, acentos, silencios, errores de transcripción y permisos denegados;
- no evaluar identidad, emociones, tono, volumen ni rasgos biométricos;
- revisar los indicadores de grabación y la política de tratamiento de datos.

**Criterio de salida:** voz y texto permiten expresar la misma petición y ninguna modalidad ofrece una ventaja injusta.

### Fase 5 — Teléfono y llamada

**Objetivo:** convertir la decisión del hotel en una señal diegética memorable.

Trabajo:

- seleccionar el teléfono que sonará y su ubicación;
- definir la pausa entre la decisión y el timbre;
- implementar la respuesta «Habitación 111-B» sin explicaciones añadidas;
- impedir que el teléfono suene por un error técnico o antes de una decisión válida.

**Criterio de salida:** el jugador puede interpretar la llamada como una acción deliberada del edificio.

### Fase 6 — Threshold of Trust y destinos

**Objetivo:** conectar el permiso del hotel con el umbral existente.

Trabajo:

- condicionar la manifestación o activación del umbral a una decisión válida;
- conservar la 111-B como espacio oculto;
- verificar que no existe otra salida accidental por la puerta de entrada ni por el elevador;
- separar la autorización de salida de la selección del destino;
- probar el regreso a Ciudad Juárez y preparar, sin construir todavía, la posibilidad de un destino alternativo.

**Criterio de salida:** el umbral es la única salida narrativa y su destino corresponde al resultado autorizado por el sistema.

### Fase 7 — Presión ambiental y supervivencia

**Objetivo:** ajustar la amenaza relacionada con la radiación sin convertirla en el mecanismo de escape.

Trabajo posible:

- estudiar el ritmo de exploración antes de fijar cualquier temporizador;
- decidir si la presión se mide por tiempo activo, exposición por zona u otra regla;
- evaluar si se incorpora un contador Geiger/dosímetro como herramienta de lectura ambiental;
- asegurar que pausar o cerrar el juego no provoque una muerte fuera de pantalla;
- mantener los efectos como ficción y evitar afirmaciones médicas falsas.

**Criterio de salida:** la amenaza añade tensión y decisiones ambientales, pero el jugador sigue entendiendo que el hotel controla la salida.

### Fase 8 — Validación integral

**Objetivo:** comprobar que la experiencia completa funciona y conserva el tono.

Pruebas narrativas:

- jugador que entró accidentalmente y lo explica;
- jugador que entró por curiosidad y no se arrepiente;
- jugador que reconoce la intrusión y pide salir;
- jugador que intenta manipular al hotel repitiendo palabras;
- jugador que se niega a usar voz y utiliza texto;
- jugador que no recibe respuesta;
- jugador que recibe una llamada y no conoce el destino real.

Pruebas técnicas:

- respuesta válida, respuesta inválida, timeout y pérdida de conexión;
- evitar transiciones de estado duplicadas;
- persistencia de la progresión narrativa cuando corresponda;
- regresión de 111-B, Threshold of Trust, entrada, elevadores y escenas protegidas;
- ejecución repetida para comprobar que los builders y migraciones siguen siendo idempotentes cuando aplique.

**Criterio de salida:** el flujo es consistente, recuperable y no depende de que la IA devuelva texto perfecto.

## 5. Decisiones abiertas

No deben resolverse por suposición durante la implementación.

| Tema | Estado | Nota de trabajo |
|---|---|---|
| Naturaleza real del hotel | ABIERTO | Mantenerla ambigua; no revelar una explicación definitiva. |
| Motivo del hotel | ABIERTO | No fijar si castiga, conserva, prueba o actúa por otra lógica. |
| Criterio de la IA | PROVISIONAL | Interpretar reconocimiento, responsabilidad, intención, petición y coherencia contextual; sin puntuación visible. |
| Resultado engañoso | BASE NARRATIVA / DETALLE ABIERTO | Puede enviar a otro territorio de Remanencia; destino aún no diseñado. |
| Territorio alternativo | FUERA DE ALCANCE POR AHORA | Diseñarlo en una fase futura. |
| Ubicación del intercomunicador | ABIERTO | Elegir tras revisar circulación y composición espacial. |
| Modalidad de voz | PROVISIONAL | Texto primero; voz opcional después. |
| Ubicación del teléfono | ABIERTO | Debe sentirse integrado y no ser un marcador de misión. |
| Temporizador de incursión | ABIERTO | Se recomienda tiempo activo, nunca castigo mientras el juego está cerrado. |
| Duración de la incursión | ABIERTO | No fijar todavía una duración rígida. |
| Radiación por zonas | ABIERTO | Ajustar mediante pruebas de ritmo y legibilidad. |
| Contador Geiger/dosímetro | OPCIONAL | Herramienta ambiental, nunca artefacto de escape. |
| Criaturas y microfauna | OPCIONAL | Pueden aportar atmósfera; no convertirlas automáticamente en combate o shooter de supervivencia. |
| Destino del autor del graffiti | ABIERTO | Mantener la incógnita. |
| Presentación visual del umbral | ABIERTO | Reutilizar el concepto y ubicación de Threshold of Trust; ajustar representación después. |

## 6. Fuera de alcance para el siguiente paso

Hasta que el núcleo narrativo esté validado, no se recomienda:

- diseñar o construir un segundo mundo;
- añadir una red de acertijos, códigos o artefactos;
- crear un sistema extenso de criaturas y combate;
- construir un sistema de moralidad o reputación visible;
- implementar un temporizador real que avance mientras el jugador está desconectado;
- reescribir de forma amplia el sistema de progresión o el World Core;
- modificar el trabajo aceptado de los elevadores o de la geometría del hotel sin una necesidad comprobada.

## 7. Próximo trabajo recomendado

- **Implementación `07.39A` (Experimento técnico activo en CCTV):** corrige `07.39` trasladando la revelación óptica temporal ORE-03 (`"111-B"`, `m = 0.174`, `N = 2`) directamente a `RealityBridge_CctvPhotoFrame/CctvFrame_Feed` en `BackroomsLevel1Scene.unity`, con activación automática indefinida al cargar la escena y sin restricciones de FPS/VSync (`30` y `60 FPS`) para validación directa con cámara de smartphone; los componentes previos de laptop y teléfono auxiliar permanecen en la escena pero deshabilitados (ver [REMANENCIA_TEMPORAL_OPTICAL_REVEAL_PROTOTYPE.md](../design/REMANENCIA_TEMPORAL_OPTICAL_REVEAL_PROTOTYPE.md)).
- **Implementación `07.39` (Historial de prototipo):** primera integración sobre `Laptop_DisplayScreen` y `Hotel_AuxDeskPhone`, conservada como referencia y deshabilitada en `07.39A` sin mutar World Core, guardados ni salidas.
- **Integración conversacional del intercomunicador (diferida, no cancelada):** el contrato técnico provisional sigue vigente en [REMANENCIA_HOTEL_ENTITY_TECHNICAL_CONTRACT.md](REMANENCIA_HOTEL_ENTITY_TECHNICAL_CONTRACT.md) junto con su base API (`07.38` / `07.38A`). La integración de la interfaz del intercomunicador en Unity, la auditoría de compatibilidad de `111-B` / `Threshold of Trust` y el teléfono de salida autorizado del hotel quedan diferidos para incrementos posteriores sin cancelarse.
