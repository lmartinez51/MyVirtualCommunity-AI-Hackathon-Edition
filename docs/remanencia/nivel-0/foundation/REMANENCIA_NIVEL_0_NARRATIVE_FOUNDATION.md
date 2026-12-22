# Remanencia — Nivel 0: Fundamento narrativo

**Versión:** 0.3 — reconciliación final pos-`07.53D`  
**Fecha:** 22 de diciembre de 2026  
**Estado:** Fundamento vigente alineado con producción (`c3cb494`)  
**Documento relacionado:** [Diseño narrativo de las criaturas](../design/REMANENCIA_LEVEL_0_CREATURE_NARRATIVE_DESIGN.md)

## 1. Identidad y alcance

**Remanencia** es el nombre propio del universo ficticio. Su primer territorio explorable es **Nivel 0 — Hotel de las Palomas**, una contraparte dimensional inspirada en la arquitectura y la condición inconclusa del Hotel de las Palomas de Ciudad Juárez.

La inspiración arquitectónica no convierte los sucesos, anomalías, personajes, habitaciones o leyendas de Remanencia en hechos del edificio real. La ficción debe mantener esa separación con claridad.

Este documento fija la dirección narrativa vigente de Nivel 0, pero no pretende explicar el origen completo de Remanencia ni definir todos sus futuros territorios. Los detalles pueden cambiar conforme se prueben las mecánicas y se desarrolle el mundo.

## 2. Premisa central

El jugador entra al Hotel de las Palomas. La razón puede ser accidental, curiosa, imprudente o la que el propio jugador quiera atribuirse. Al cruzar el límite, el Hotel lo reconoce como una presencia que no controla.

El edificio no es simplemente un hotel abandonado. Tiene voluntad y capacidad de decisión, y se manifiesta a través de su arquitectura, sus sistemas, sus sonidos, los recorridos que permite y las respuestas que decide ofrecer. Puede observar, ignorar, responder, retener, engañar o redirigir al jugador.

El jugador comienza investigando un lugar que parece guardar rastros de otras personas y de sucesos que no encajan. La investigación se desarrolla mediante observación, exploración y descubrimiento de evidencias. La respuesta del Hotel aparece más adelante, cuando la investigación ya ha reunido suficiente contexto.

**El Hotel es el antagonista central y la autoridad última sobre el destino del jugador dentro de Nivel 0.** No es necesario revelar si esa voluntad pertenece a una inteligencia, una conciencia distribuida en la arquitectura, una anomalía dimensional o algo que no encaja en categorías humanas.

## 3. El Hotel como entidad

### 3.1. Naturaleza y presencia

**BASE:** El Hotel debe sentirse como una entidad y no como un monstruo convencional ni como un escenario pasivo.

Puede manifestarse mediante puertas, pasillos, elevadores, iluminación, teléfonos, intercomunicadores, cámaras, monitores, sonidos y cambios en la circulación. Su intervención no necesita una forma física visible.

El Hotel puede ser cortés, formal, burocrático o aparentemente servicial. La cortesía no demuestra bondad ni garantiza que sus intenciones sean comprensibles.

### 3.2. Motivaciones desconocidas

No fijar prematuramente que el Hotel quiere matar al jugador, alimentarse de la radiación, coleccionar almas o cumplir un objetivo humano reconocible. Puede conservar al jugador, ponerlo a prueba, proteger algo, castigar una intrusión o actuar según una lógica que todavía no comprendemos. Son interpretaciones posibles, no explicaciones canónicas que deban exponerse.

### 3.3. Autoridad

El Hotel puede permitir, negar, retener o redirigir la salida. El jugador puede observarlo e intentar comunicarse, pero no puede exigir una respuesta ni convertir su comportamiento en una fórmula garantizada.

El Hotel no tiene que explicar por qué actúa. La incertidumbre forma parte de su identidad.

## 4. El jugador

No existe un protagonista predeterminado con nombre, biografía, personalidad o motivación obligatoria. El jugador es quien entra al Hotel y decide cómo interpretar su propia presencia.

La experiencia debe permitir que haya entrado por accidente, curiosidad, exploración, imprudencia o cualquier motivo compatible con lo que decida expresar. El sistema puede considerar acciones observables dentro del juego, pero nunca afirmar que conoce sus pensamientos o sentimientos reales.

## 5. Cobalto-60 y la presión ambiental

El rumor de contaminación por Cobalto-60 forma parte de la ficción de Remanencia. Puede explicar de manera aparente ciertas señales, peligros, síntomas ficticios o comportamientos ambientales, pero no desplaza al Hotel como antagonista principal.

**Límites narrativos y científicos:**

- No presentar la contaminación del Hotel real como un hecho histórico.
- No atribuir a la radiación real mutaciones instantáneas o transformaciones monstruosas.
- No presentar síntomas, medidores o reglas de exposición ficticias como simulación médica científicamente exacta.
- El contador Geiger y los efectos ambientales sirven para crear presión y comunicar condiciones del lugar; no son llaves, contraseñas ni soluciones del misterio.

La intensidad, duración y consecuencias de la exposición siguen sujetas a diseño y pruebas. La radiación no debe convertirse en el eje que explique todas las anomalías.

## 6. Estructura de investigación: tres evidencias principales

La investigación actual de Nivel 0 se organiza alrededor de tres evidencias principales. No son tres llaves de un acertijo, ni una cadena de misiones explícitas. Son rastros separados que el jugador puede comprender progresivamente.

| Orden conceptual | Evidencia | Función narrativa | Estado actual (`07.53D` @ `c3cb494`) |
|---|---|---|---|
| 1 | Periódico **El Umbral Fronterizo** con QR | Conecta el rumor local con un artículo externo, la laptop y la conversación con **Camila** (revelación de la pierna faltante). | **Implementada y aceptada:** `clue:remanencia-hotel-newspaper-qr-05`. |
| 2 | Restos originales de la pierna de Riemann | Introduce una presencia humana ausente mediante un objeto estático en la guarida del macho (`BackroomsLevel1_Root/Remanencia_MaleTerritorialStash`, `(-26.42, -50.00, 14.68)`). | **Implementada y verificada:** `clue:remanencia-hotel-riemann-remains-06`. |
| 3 | Placa desgastada con el nombre **Jorge Bernardo Riemann** | Permite relacionar los restos con una identidad (credencial UACJ 1994–1998). Permanece bloqueada hasta la revelación de Camila. | **Implementada y verificada:** `clue:remanencia-hotel-riemann-badge-07`. |

Las tres evidencias no deben revelarse mediante una lista de objetivos. El jugador debe descubrirlas por curiosidad y observación. La confirmación de un hallazgo llega mediante cambios diegéticos y se refleja después en el diario de descubrimientos. No añadir contadores HUD de misión, marcadores de objetivo ni mensajes de “misión completada”.

En la guarida del macho también permanecen dos objetos ambientales sin progresión: `ElRiman_AbandonedLeftShoe` (coherencia ambiental únicamente) y `Stash_JMASBadge` (easter egg visual con solo las iniciales azules `JMAS`, sin interacción).

## 7. Las dos criaturas en producción (fauna ambiental)

En la línea base vigente (`07.53C` / `07.53D`), ambas criaturas operan exclusivamente como **fauna ambiental** mediante `RemanenciaAmbientFaunaBehavior`:

`Roaming → DetectingPlayer → Evading → Recovering → Roaming`

- **Deambulan, detectan al jugador, evaden, se recuperan y vuelven a deambular.**
- **No transportan** `Hotel_Evidence_RiemannRemains` ni otros objetos entre refugios.
- **No recolectan** fragmentos genéricos en producción.
- **No defienden** territorialmente la guarida ni el alijo.
- **No controlan** ni registran el descubrimiento de evidencias.

La conexión entre los restos (`-06`) y la placa (`-07`) surge de la exploración del jugador en el espacio de la guarida (`Remanencia_MaleTerritorialStash`, nombre técnico de jerarquía que no implica IA territorial). No existe coordinación directa entre ambas criaturas.

Los diseños anteriores en los que la hembra transportaba los restos por cuatro refugios y el macho defendía localmente su escondite se conservan únicamente como archivo histórico en [Diseño narrativo de las criaturas](../design/REMANENCIA_LEVEL_0_CREATURE_NARRATIVE_DESIGN.md).

## 8. El teléfono y la respuesta del Hotel — distinción 07.53D vs. 07.54

- **Señal temprana única (`07.53D`, implementada):** tras la revelación de Camila, la **primera lectura válida** de la placa de Riemann (`clue:remanencia-hotel-riemann-badge-07`) —solo después de persistirse transaccionalmente `FlagRemanenciaRiemannBadgeReadAfterCamila`— dispara **una sola vez** el timbre auxiliar de `Hotel_AuxDeskPhone` y enciende el monitor de vigilancia (`HotelSurveillanceMonitor`) en **pantalla en blanco con brillo fosforado** (sin texto ni carga óptica `111-B`). En recargas posteriores se restaura la pantalla en blanco **sin repetir** el timbre.
- **Respuesta completa del Hotel (`07.54`, A+C — implementada sin salida física):** cuando las **tres evidencias principales** (`HasCompletedPrimaryHotelEvidence()`: `-05`, `-06`, `-07`) existen y están persistidas, el único `Hotel_AuxDeskPhone` pasa a `CALL_PENDING`. Al contestar, el jugador escribe texto libre hacia `POST /api/remanencia/hotel/conversation` (`UNDECIDED` mantiene la línea abierta; `RETAIN` ejecuta la intervención única de retención en `HotelSurveillanceMonitor` y persiste `HELD_AT_MONITOR`). **`07.54` no concede salida física**, no desbloquea `Threshold of Trust` y rechaza `GRANT_ORIGIN`/`GRANT_OTHER_REMANENCIA` como no soportados en esta fase.

## 9. Tono y presentación

- Horror ambiental, psicológico y espacial; no depender de sustos repentinos.
- El Hotel se comporta como una institución que administra espacios, accesos y presencias.
- Las criaturas deben parecer organismos con necesidades y conductas propias, no actores que esperan al jugador para activar una misión.
- La información se comunica principalmente mediante el espacio, los sonidos, los objetos, las rutas y las consecuencias.
- El silencio, la observación y las respuestas incompletas son herramientas narrativas válidas.
- No confirmar prematuramente el origen o la naturaleza del Hotel, de Remanencia o de sus criaturas.

## 10. Elementos anteriores que pueden evolucionar

Las propuestas anteriores —incluido el graffiti «ARREPIÉNTETE Y SAL DE AQUÍ», la petición al Hotel y la asociación del desenlace con el arrepentimiento— forman parte del historial del diseño, pero **no constituyen una obligación narrativa inmutable**.

La dirección vigente no debe convertir la salida en una prueba moral, en una petición de disculpas o en una frase correcta que el jugador tenga que pronunciar. El concepto del Hotel como autoridad sobre la salida se conserva; el modo en que el jugador llega a su respuesta puede evolucionar mediante la investigación y las decisiones del propio Hotel.

La Habitación 111-B y el `Threshold of Trust` pertenecen a la continuidad y a implementaciones anteriores. Su función concreta dentro de la secuencia futura debe revisarse antes de reactivarlos o vincularlos al teléfono. No se debe asumir que constituyen una salida disponible libremente.

## 11. Lo que esta historia no debe convertirse en

- Un juego de misiones visibles, marcadores, listas de objetivos o contadores que expliquen cada paso.
- Una búsqueda de códigos, combinaciones o artefactos místicos para abrir la salida.
- Un sistema moral con puntuación de sinceridad, culpa o arrepentimiento.
- Una historia que obliga al jugador a fingir una biografía o pronunciar una frase exacta.
- Un juego de combate donde las criaturas solo funcionan como enemigos.
- Una explicación científica falsa de la radiación o de las transformaciones biológicas ficticias.
- Un chatbot genérico que revele los motivos del Hotel o rompa su carácter institucional.

## 12. Estado de decisiones (reconciliado en `07.53D` @ `c3cb494`)

- **Resuelto en `07.53D`:**
  - Evidencia 1 preservada: periódico *El Umbral Fronterizo* + QR, laptop y conversación con Camila (`-05`).
  - Evidencia 2 ubicada estáticamente en la guarida del macho: `BackroomsLevel1_Root/Remanencia_MaleTerritorialStash/Hotel_Evidence_RiemannRemains` en `(-26.42, -50.00, 14.68)` (`-06`).
  - Evidencia 3 implementada y bloqueada hasta la revelación de Camila: `Stash_RiemannBadge` (`-07`) con modal de credencial UACJ 1994–1998.
  - Objetos ambientales: `ElRiman_AbandonedLeftShoe` (sin progresión) y `Stash_JMASBadge` (easter egg visual sin interacción).
  - Fauna ambiental aceptada (`07.53C` / `07.53D`): sin transporte narrativo, recolección ni defensa territorial/alijo.
  - Señal temprana `07.53D`: timbre único de `Hotel_AuxDeskPhone` + monitor `HotelSurveillanceMonitor` en blanco fosforado (sin carga óptica `111-B`) tras persistencia exitosa de la primera lectura post-Camila de la placa; recarga sin repetir timbre.
- **Abierto para `07.54+`:**
  - Momento, diálogo, puesta en escena y control del jugador durante la respuesta telefónica completa de `07.54` (bajo umbral de 3 evidencias principales: `HasCompletedPrimaryHotelEvidence()`).
  - Función final de la Habitación 111-B y del `Threshold of Trust` dentro de la respuesta del Hotel.
  - Naturaleza última del Hotel y de Remanencia.
