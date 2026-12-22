# Remanencia — Hotel de las Palomas: Entidad y reglas de respuesta

**Versión:** 0.2 — actualización de dirección narrativa  
**Fecha:** 20 de diciembre de 2026  
**Estado:** Contrato narrativo provisional; la secuencia telefónica permanece fuera de implementación  
**Fundamento relacionado:** [Fundamento narrativo](REMANENCIA_NIVEL_0_NARRATIVE_FOUNDATION.md)

## 1. Propósito

Este documento describe cómo debe comportarse el Hotel de las Palomas como entidad y cómo puede responder al jugador a medida que la investigación de Nivel 0 progresa. Define límites narrativos para una futura implementación conversacional y para los eventos diegéticos asociados al teléfono y a la estación de monitoreo.

No es un guion cerrado ni un contrato técnico completo. Las decisiones de arquitectura, API, esquema de datos y validación siguen perteneciendo al contrato técnico y a los incrementos que se autoricen para implementarlos.

## 2. Regla fundamental

**El Hotel tiene autoridad sobre el destino del jugador dentro de Nivel 0.**

El jugador no abre una salida por resolver una combinación, encontrar un artefacto místico o ejecutar una secuencia exacta de botones. El Hotel puede permitir, negar, retener o redirigir. La entidad no está obligada a explicar su criterio ni a actuar de forma justa o transparente.

La investigación de las tres evidencias principales prepara el contexto para que el Hotel responda. No convierte las evidencias en llaves físicas de una puerta ni garantiza que la llamada telefónica sea una autorización de salida.

## 3. El Hotel no es una prueba de arrepentimiento

Las propuestas iniciales contemplaban una petición asociada al arrepentimiento y al graffiti «ARREPIÉNTETE Y SAL DE AQUÍ». Esa formulación es parte del historial de diseño y puede conservarse como referencia, pero no debe tratarse como requisito inmutable.

La dirección vigente **no exige disculpas, confesiones, arrepentimiento ni una frase correcta**. Tampoco debe existir una puntuación moral visible o secreta que premie la palabra «perdón».

El Hotel puede interpretar lo que el jugador comunica, pero no puede conocer sus sentimientos reales. No inferir sinceridad mediante biometría, prosodia, tono de voz, expresiones faciales o supuestos detectores de emociones.

## 4. Investigación y condición previa a la llamada

La llamada telefónica futura debe depender del descubrimiento de las tres evidencias principales:

1. Periódico **El Umbral Fronterizo** y su QR (`clue:remanencia-hotel-newspaper-qr-05`).
2. Restos originales de la pierna de Riemann (`clue:remanencia-hotel-riemann-remains-06`).
3. Placa desgastada de **Jorge Bernardo Riemann** (`clue:remanencia-hotel-riemann-badge-07`), conservada en la guarida del macho e implementada en `07.53D` (bloqueada hasta la revelación de Camila).

La condición de tres evidencias es el umbral de la **respuesta completa del Hotel (`07.54`)**, no un contador de misiones en el HUD. La confirmación de hallazgos es diegética y el diario puede reflejarlos después.

**Distinción `07.53D` vs. `07.54`:** en `07.53D` (implementado), la **primera lectura válida post-Camila** de la placa de Riemann dispara **una sola vez** la señal temprana del timbre auxiliar (`Hotel_AuxDeskPhone`) y enciende el monitor (`HotelSurveillanceMonitor`) en blanco fosforado (sin texto ni carga óptica `111-B`), siempre tras persistencia exitosa. La **secuencia telefónica completa** y la retención en la estación de monitoreo pertenecen a `07.54` y requieren las **tres evidencias principales** (`HasCompletedPrimaryHotelEvidence()`).

## 5. La llamada y la estación de monitoreo — dirección 07.54

**Diseño objetivo, todavía no implementado:** al descubrirse las tres evidencias principales, el Hotel activa la secuencia telefónica. El teléfono antiguo suena como un acto intencional del Hotel, no como una notificación de misión.

Después de contestar, el Hotel interviene sobre el recorrido y retiene o conduce al jugador hacia la estación de monitoreo. Allí debe hacerse evidente que el Hotel ha observado la investigación y que el jugador no ha tenido el control completo de la situación. Una reacción del tipo «te atrapé» es una referencia de intención, no una línea aprobada palabra por palabra.

La retención en el monitor es el beat dramático elegido para esta etapa. No debe confundirse con un final definitivo, una autorización automática de salida ni una explicación completa de las motivaciones del Hotel. El resultado posterior permanece abierto hasta que se diseñe y apruebe.

### Reglas de presentación

- El teléfono debe ser un objeto físico del Hotel, coherente con su estética y época aparente.
- No presentar la llamada mediante una notificación de interfaz, un marcador luminoso o un mensaje de misión.
- No reproducir instrucciones extensas por teléfono.
- La estación de monitoreo debe integrarse como lugar del Hotel, no como menú de videojuego.
- La secuencia debe poder interrumpir el recorrido de manera deliberada, pero no debe quitar control al jugador sin una transición comprensible y validada.
- El texto definitivo del monitor, las frases telefónicas y la mecánica exacta de retención siguen abiertos.

## 6. Personalidad y límites conversacionales

El Hotel no es un asistente general ni un compañero del jugador. Su voz debe ser institucional, distante, breve y difícil de interpretar.

Puede:

- reconocer que detectó una presencia o recibió una comunicación;
- responder con cortesía formal o lenguaje administrativo;
- hacer una observación que sugiera que conoce más de lo que debería;
- guardar silencio o cerrar una interacción;
- evitar una pregunta sin explicar por qué;
- responder de forma distinta en contextos diferentes.

Debe evitar:

- explicar el origen de Remanencia o revelar sus motivaciones;
- dar instrucciones que se conviertan en una estrategia garantizada;
- mostrar una lista de evidencias pendientes;
- decirle al jugador qué frase debe usar para salir;
- explicar que existe una puntuación interna;
- comportarse como un chatbot casual que responde extensamente a cualquier tema.

Ejemplos de tono —referencias, no líneas obligatorias—:

- «Su presencia ha sido registrada.»
- «El establecimiento conoce su ubicación.»
- «Permanezca donde se encuentra.»

El silencio es una respuesta válida.

## 7. Tres posibilidades de respuesta del Hotel

Estas posibilidades siguen siendo una guía de diseño abierta, no una matriz moral cerrada.

### A. Permitir

El Hotel puede decidir permitir que el jugador abandone Nivel 0. La forma física de esa autorización y el destino deben resolverse en un diseño posterior. La llamada telefónica por sí sola no basta para asumir que se concedió el regreso.

### B. Retener

El Hotel puede negar, aplazar o dejar sin respuesta la salida. La retención puede manifestarse mediante silencio, alteraciones del recorrido, bloqueo de accesos o una intervención directa en la estación de monitoreo. No equivale necesariamente a una pantalla inmediata de derrota.

### C. Redirigir

El Hotel puede ofrecer un recorrido que parezca una salida y conducir a otro territorio de Remanencia. Este desenlace no debe revelarse de antemano ni presentarse como una opción explícita para el jugador. El territorio alternativo y su transición quedan fuera de alcance por ahora.

## 8. Habitación 111-B y Threshold of Trust

La Habitación 111-B y el `Threshold of Trust` forman parte de la continuidad y de implementaciones anteriores. Su función futura debe revisarse a la luz de la dirección actual del Hotel como entidad.

No asumir que 111-B es el destino automático de la llamada, que `Threshold of Trust` puede autorizar una salida por sí solo o que el jugador puede usarlo libremente. Cualquier reactivación o conexión con 07.54 requiere una decisión narrativa explícita y una revisión técnica.

## 9. Principios técnicos para una futura IA

Cuando se implemente la interacción conversacional, deben mantenerse estos límites:

1. **La IA interpreta y propone; no ejecuta.** No controla directamente escenas, inventario, guardados, posiciones, puertas, teléfonos, umbrales ni estado de World Core.
2. **La autoridad narrativa local valida.** Unity y la capa de progresión local validan los estados permitidos, las evidencias registradas y cualquier evento de un solo uso.
3. **World Core conserva su dominio.** La narrativa individual de Remanencia no debe mutar indebidamente el estado compartido del mundo comunitario.
4. **Respuestas estructuradas y acotadas.** El texto libre del modelo nunca debe controlar directamente una transición de juego.
5. **Fallos cerrados.** Un error de red, respuesta inválida, timeout o indisponibilidad del modelo no puede conceder salida, activar el teléfono ni convertirse en una decisión narrativa de retención.
6. **Sin evaluación biométrica.** No analizar identidad, voz, acento, prosodia o expresiones para deducir estados emocionales.
7. **Persistencia mínima.** Registrar únicamente señales de progresión necesarias; no persistir transcripciones completas del jugador como estado narrativo autoritativo.

El contrato técnico existente sigue siendo una referencia de arquitectura, pero debe revisarse antes de conectar sus estados de salida con la secuencia 07.54 actualizada.

## 10. Presión ambiental

Cobalto-60 y las condiciones del Hotel pueden contribuir a la urgencia, pero no reemplazan la voluntad del Hotel como antagonista.

Los temporizadores, si se usan, deben avanzar únicamente durante juego activo y seguir sujetos a pruebas. No imponer una muerte fuera de pantalla mientras el jugador está desconectado o tiene el juego pausado. No presentar la amenaza ficticia como un simulador médico.

## 11. Reglas negativas esenciales

- No convertir el arrepentimiento o la disculpa en una condición obligatoria de salida.
- No usar una frase clave ni un código universal.
- No disparar la **respuesta completa del Hotel (`07.54`)** antes de descubrir las tres evidencias principales (`HasCompletedPrimaryHotelEvidence()`). La señal temprana única de `07.53D` (timbre auxiliar + pantalla en blanco fosforado tras la primera lectura post-Camila de la placa) sí es parte del flujo vigente.
- No implementar 07.54 antes de validar la narrativa integrada de la hembra y el macho.
- No mostrar progreso de misión, marcadores o lista de evidencias pendientes en el HUD.
- No permitir que la IA modifique directamente el estado autoritativo del juego.
- No revelar las motivaciones definitivas del Hotel.
- No convertir un fallo técnico en una decisión narrativa.


---

## 07.53D — Resumen vigente de la señal temprana vs. 07.54

- **Señal temprana `07.53D` (implementada y cerrada en `c3cb494`):** no espera a las tres evidencias primarias y no se activa con `Hotel_Evidence_RiemannRemains` por sí solo. Se dispara **una sola vez** tras la persistencia transaccional exitosa de la primera lectura post-Camila de `Stash_RiemannBadge` (`remanencia_riemann_badge_read_after_camila`). Hace sonar `Hotel_AuxDeskPhone` una vez y enciende `HotelSurveillanceMonitor` en **blanco fosforado** (sin texto ni carga óptica `111-B`). En recargas posteriores restaura la pantalla en blanco **sin repetir** el timbre. No equivale a `CALL_PENDING`, `CALL_ANSWERED` ni a una autorización de salida.
- **Autorización de salida pos-retención (`07.55`, implementada para `origin`):** solo tras persistirse `HELD_AT_MONITOR`, el jugador puede regresar voluntariamente al mismo `Hotel_AuxDeskPhone` (sin timbre automático) para iniciar `POST_RETENTION_DEPARTURE_REQUEST`. Únicamente un `GRANT_ORIGIN` validado y persistido localmente genera un permiso **de un solo uso** ligado a `origin` (`EXIT_READY`). `Threshold of Trust` es solo un punto de cruce físico que exige y consume atómicamente ese permiso; el string crudo `"threshold-of-trust"` y la antigua permanencia de 20 s ya no autorizan salida. `GRANT_OTHER_REMANENCIA` sigue no registrado y el timeout de supervivencia conserva su ruta independiente.
