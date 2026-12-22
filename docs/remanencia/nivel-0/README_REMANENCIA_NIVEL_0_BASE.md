# Remanencia — Nivel 0: Documentos base

**Paquete:** Fundamentos narrativos, dirección creativa y diseño de Nivel 0  
**Versión:** 0.2 — actualización de continuidad narrativa  
**Fecha:** 20 de diciembre de 2026  
**Estado:** Documentación viva; referencia de diseño sujeta a revisión y actualización durante el desarrollo  
**Base técnica revisada:** rama `product/unity-fellowship-2027`, commit `4997df4021d5f26206f63836fef10bf61376c307`

## Propósito y alcance

Este paquete reúne los principios narrativos vigentes de **Remanencia — Nivel 0: Hotel de las Palomas**, la investigación basada en evidencias, el papel de las dos criaturas y la dirección futura de la respuesta del Hotel.

**No es una biblia narrativa inmutable ni un guion que deba seguirse a ciegas.** Es una referencia de trabajo que conserva decisiones aprobadas, describe la intención vigente y documenta qué partes ya existen en el juego. Puede modificarse, ampliarse o corregirse cuando el diseño evolucione, una prueba revele una limitación o el creador tome una nueva decisión.

Las secciones distinguen entre:

- **BASE / APROBADO:** principio o dirección creativa aceptada actualmente.
- **IMPLEMENTADO Y VERIFICADO:** comportamiento respaldado por código o pruebas identificables.
- **DISEÑO OBJETIVO:** experiencia que se pretende alcanzar, pero que todavía no está completa o validada en el juego.
- **PROVISIONAL:** propuesta útil para orientar el trabajo; puede cambiar.
- **ABIERTO:** decisión pendiente. No debe convertirse en requisito por interpretación del agente.
- **FUERA DE ALCANCE POR AHORA:** idea aplazada, no cancelada.

## Cómo resolver diferencias entre documentos

Los documentos tienen distintas fechas y alcances. No deben interpretarse como si todos fueran igual de recientes ni como órdenes independientes.

1. Una decisión creativa explícita y posterior del creador prevalece sobre una formulación anterior.
2. Este índice y el **Fundamento narrativo** describen la dirección general vigente.
3. `REMANENCIA_LEVEL_0_CREATURE_NARRATIVE_DESIGN.md` es la referencia específica para los papeles de la hembra y el macho, los objetos asociados y la secuencia de evidencias.
4. `REMANENCIA_HOTEL_ENTITY_AND_EXIT_RULES.md` describe la dirección futura de la respuesta del Hotel y sus límites.
5. Los documentos técnicos de incrementos anteriores describen el alcance de esos incrementos. No deben ampliarse retroactivamente para afirmar que algo quedó implementado si sus pruebas no lo demuestran.
6. Los documentos históricos de diseño ambiental siguen siendo válidos para su ámbito. Una frase como “fauna aún no implementada” debe leerse en el contexto y fecha del incremento que documenta, no como una descripción automática del estado actual del proyecto.

Cuando exista una diferencia que afecte una decisión de implementación y no pueda resolverse con esta jerarquía, el agente debe señalarla y solicitar criterio; no debe escoger silenciosamente una versión.

## Documentos del paquete

### Fundamentos

1. **[Fundamento narrativo](foundation/REMANENCIA_NIVEL_0_NARRATIVE_FOUNDATION.md)** — premisa actual, Hotel como entidad, jugador, Cobalto-60, investigación y estructura de tres evidencias.
2. **[Entidad del Hotel y reglas de respuesta](foundation/REMANENCIA_HOTEL_ENTITY_AND_EXIT_RULES.md)** — autoridad del Hotel, llamada telefónica futura, retención en el monitor y límites de la futura interacción.
3. **[Hoja de ruta y decisiones abiertas](foundation/REMANENCIA_NIVEL_0_IMPLEMENTATION_ROADMAP.md)** — estado de 07.52/07.53, siguiente integración necesaria y dependencia previa a 07.54.
4. `REMANENCIA_HOTEL_ENTITY_TECHNICAL_CONTRACT.md` — contrato técnico de la futura entidad; subordinado a las decisiones narrativas vigentes y pendiente de revisión cuando comience su implementación.

### Diseño narrativo y ambiental

1. **[Diseño narrativo de las criaturas](design/REMANENCIA_LEVEL_0_CREATURE_NARRATIVE_DESIGN.md)** — referencia actual para la hembra, el macho, sus objetos, sus refugios, la evidencia y los huecos de implementación.
2. `REMANENCIA_LEVEL_0_CREATIVE_DESIGN_BRIEF.md` — dirección creativa general de Remanencia, principios de exploración, identidad visual y límites de ficción.
3. `REMANENCIA_LEVEL_0_HOTEL_NARRATIVE_DESIGN.md` — primera capa ambiental del Hotel (incremento 07.6): documentos, anomalías arquitectónicas y rumor ficticio de Cobalto-60. No sustituye la historia actual de las criaturas.
4. `REMANENCIA_LEVEL_0_EARLY_ECOLOGY_DESIGN.md`, `REMANENCIA_LEVEL_0_FIRST_FAUNAL_TRACES_DESIGN.md` y `REMANENCIA_LEVEL_0_FIRST_LIVING_MICROFAUNA_DESIGN.md` — capas ecológicas históricas 07.7–07.9, cada una limitada a su propio alcance.
5. `REMANENCIA_07_41_NEWSPAPER_LAPTOP_DISCOVERY_SPEC.md` — especificación de descubrimiento del periódico QR y la conversación con Camila.
6. `REMANENCIA_LEVEL_0_HOUSEKEEPING_SURVEILLANCE_STATION_DESIGN.md` — diseño espacial de la estación de vigilancia/monitoreo.

## Dirección narrativa vigente — resumen

- El **Hotel de las Palomas** es la entidad antagonista de Nivel 0. No es solamente el escenario ni un monstruo convencional. Observa, responde, altera el recorrido y puede permitir, retener o redirigir al jugador. Sus motivaciones permanecen desconocidas.
- El jugador no tiene protagonista, nombre, personalidad ni biografía obligatorios.
- La investigación se apoya en tres evidencias principales: **el artículo del periódico QR**, **los restos originales de la pierna de Riemann** y **la placa de identificación de Jorge Bernardo Riemann**.
- La hembra transporta y oculta los restos de la pierna. El macho protege su escondite, donde están la placa de Riemann, el zapato izquierdo original y una segunda placa con las iniciales azules `JMAS`.
- El zapato es ambientación narrativa, no evidencia. La placa `JMAS` es un easter egg visual, no evidencia. Ninguno debe activar progreso.
- Las tres evidencias deben ser descubiertas por curiosidad y observación. No se deben presentar como misiones, contadores de objetivos, marcadores HUD ni instrucciones de tutorial. La confirmación puede llegar de manera diegética y reflejarse después en el diario.
- La llamada telefónica y la respuesta directa del Hotel pertenecen al futuro incremento 07.54. No deben implementarse antes de cerrar y validar la coherencia de los papeles de ambas criaturas.

## Estado resumido de implementación

**Verificado en la base técnica indicada arriba:**

- El periódico QR y los restos de Riemann tienen identificadores de evidencia primaria existentes.
- La hembra puede adquirir el objeto original de restos, depositarlo en Supply Storage y, bajo amenaza, trasladarlo a Linen Hideout. Existe una prueba PlayMode de esa secuencia.
- Existe una prueba PlayMode de bloqueo físico en F1 y abandono de los restos una vez confirmada la obstrucción; la prueba verifica que la animación de soltar termina y que el descubrimiento del jugador sigue siendo independiente.
- El ciclo de recolección genérica de `Remanencia_Fauna_ScavengedFragment_01` está implementado como comportamiento separado.
- El escondite masculino contiene la placa de Riemann, el zapato original movido desde Room 111-B, la placa `JMAS` y piezas de escombro. La defensa territorial local está implementada y `territorialModeEnabled` permanece desactivado.

**Todavía no demostrado como una experiencia narrativa completa:**

- La prioridad y arbitraje conjunto entre el ciclo de recolección genérica y el transporte narrativo de los restos.
- El recorrido de los mismos restos a través de Room 201 y Room 203, con validación de animaciones, navegación y refugios.
- El abandono de los restos en el refugio final Room 203.
- La inspección de la placa de Riemann como tercera evidencia primaria: actualmente la placa del escondite no tiene interactuable ni `EvidenceId`.
- La secuencia telefónica/monitor y la respuesta del Hotel.

## Convenciones permanentes

- Usar **Remanencia** como nombre propio, sin anteponerle el artículo “El”.
- Mantener la separación entre ficción del Hotel dentro de Remanencia y hechos del edificio real de Ciudad Juárez.
- El rumor de Cobalto-60 es ficción y presión ambiental, no una explicación científica confirmada ni una llave narrativa.
- No convertir los restos, el zapato, la placa o el contador Geiger en acertijos de combinación.
- No añadir diálogos, señales o interacciones que expliquen de más lo que el jugador debe descubrir.

## Evolución del paquete

Actualizar el documento afectado cuando cambie una decisión creativa, se cierre una pregunta abierta o una prueba obligue a ajustar la intención. Mantener separados el diseño objetivo y el comportamiento verificado. Los cambios de una capa no deben borrar ni reinterpretar una decisión aceptada sin dejar constancia.


---

## Estado Actual de Producción — Autoridad Vigente (07.53C.8)

- **Documento autoritativo de comportamiento faunal:** [`REMANENCIA_LEVEL_0_CREATURE_NARRATIVE_DESIGN.md`](design/REMANENCIA_LEVEL_0_CREATURE_NARRATIVE_DESIGN.md) (sección `07.53C.8 — Accepted Ambient Fauna Production Baseline`).
- **Dirección de fauna vigente:** Ambos seres operan exclusivamente como **fauna ambiental** (`RemanenciaAmbientFaunaBehavior`: `Roaming ↔ IdlePause → DetectingPlayer → Evading → Recovering → Roaming`). Las descripciones anteriores de la hembra cargando restos de Riemann o del macho defendiendo su alijo quedan **superseded / históricas** para producción.
- **Evidencias estáticas preservadas:** `Hotel_Evidence_RiemannRemains` en `(-10.10, -50.00, 22.10)`, `Stash_RiemannBadge` (`ProgressionIds.ClueRemanenciaHotelRiemannBadge07` / `clue:remanencia-hotel-riemann-badge-07`, implementado y verificado en `DiscoveryJournalCatalog.cs`, `RemanenciaPrimaryClueInteractable.cs` y `AcceptanceF`), `ElRiman_AbandonedLeftShoe` y `Stash_JMASBadge` (estáticos, sin progresión).
- **Decisiones abiertas:** Experiencia de descubrimiento de la 2.ª y 3.ª evidencia sin depender de comportamiento autónomo de criaturas; `07.54` (teléfono del Hotel) permanece diferido.
