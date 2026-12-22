# Remanencia — Nivel 0: Documentos base

**Paquete:** Fundamentos narrativos, dirección creativa y línea base técnica de Nivel 0  
**Versión:** 0.3 — reconciliación final pos-`07.53D`  
**Fecha:** 22 de diciembre de 2026  
**Estado:** Documentación viva reconciliada con producción  
**Base técnica revisada:** rama `product/unity-fellowship-2027`, commit `c3cb49427a75e9455ee8d2e2a0adc6fa03c52891`

## Propósito y alcance

Este paquete reúne los principios narrativos vigentes de **Remanencia — Nivel 0: Hotel de las Palomas**, la investigación basada en tres evidencias principales, el comportamiento real de fauna ambiental, la señal temprana `07.53D` y la dirección futura de la respuesta completa del Hotel (`07.54`).

Las secciones distinguen entre:

- **BASE / APROBADO:** principio o dirección creativa aceptada actualmente.
- **IMPLEMENTADO Y VERIFICADO:** comportamiento respaldado por código y pruebas de `07.53D` (`c3cb494`).
- **DISEÑO OBJETIVO / FUTURO:** experiencia prevista que todavía no está implementada (`07.54+`).
- **HISTÓRICO / SUPERSEDED:** propuestas o experimentos retirados de producción; conservados solo como trazabilidad.
- **ABIERTO:** decisión pendiente. No debe convertirse en requisito por interpretación del agente.

## Cómo resolver diferencias entre documentos

1. Una decisión creativa explícita y posterior del creador prevalece sobre una formulación anterior.
2. Este índice y el **Fundamento narrativo** describen la dirección general y la realidad de producción vigente.
3. [`REMANENCIA_HOTEL_ENTITY_AND_EXIT_RULES.md`](foundation/REMANENCIA_HOTEL_ENTITY_AND_EXIT_RULES.md) gobierna la autoridad del Hotel y la distinción entre la señal temprana `07.53D` y la respuesta completa `07.54`.
4. [`REMANENCIA_LEVEL_0_CREATURE_NARRATIVE_DESIGN.md`](design/REMANENCIA_LEVEL_0_CREATURE_NARRATIVE_DESIGN.md) documenta el comportamiento vigente de **fauna ambiental** y archiva, como **histórico / superseded**, los diseños retirados de transporte de restos, recolección genérica y defensa territorial.
5. Los documentos de incrementos anteriores describen únicamente el alcance de su fecha; no deben leerse como estado actual de producción.

## Documentos del paquete

### Fundamentos

1. **[Fundamento narrativo](foundation/REMANENCIA_NIVEL_0_NARRATIVE_FOUNDATION.md)** — premisa vigente, Hotel como entidad, jugador sin protagonista fijo, Cobalto-60, las tres evidencias principales, fauna ambiental y distinción `07.53D` / `07.54`.
2. **[Entidad del Hotel y reglas de respuesta](foundation/REMANENCIA_HOTEL_ENTITY_AND_EXIT_RULES.md)** — autoridad del Hotel, señal temprana `07.53D`, respuesta telefónica completa `07.54` (umbral de tres evidencias) y límites de la futura interacción.
3. **[Hoja de ruta y decisiones abiertas](foundation/REMANENCIA_NIVEL_0_IMPLEMENTATION_ROADMAP.md)** — cierre de `07.53C` y `07.53D` en `c3cb494`, y siguiente hito planificado: `07.54`.
4. **[Contrato técnico de la entidad del Hotel](foundation/REMANENCIA_HOTEL_ENTITY_TECHNICAL_CONTRACT.md)** — contrato técnico provisional para la futura integración de IA de `07.54`.

### Diseño narrativo y ambiental

1. **[Diseño narrativo de las criaturas](design/REMANENCIA_LEVEL_0_CREATURE_NARRATIVE_DESIGN.md)** — referencia de producción para fauna ambiental (`RemanenciaAmbientFaunaBehavior`) y archivo histórico de los diseños retirados.
2. `REMANENCIA_LEVEL_0_CREATIVE_DESIGN_BRIEF.md` — dirección creativa general de Remanencia, exploración e identidad visual.
3. `REMANENCIA_LEVEL_0_HOTEL_NARRATIVE_DESIGN.md` — primera capa ambiental del Hotel (incremento `07.6`).
4. `REMANENCIA_LEVEL_0_EARLY_ECOLOGY_DESIGN.md`, `REMANENCIA_LEVEL_0_FIRST_FAUNAL_TRACES_DESIGN.md` y `REMANENCIA_LEVEL_0_FIRST_LIVING_MICROFAUNA_DESIGN.md` — capas ecológicas históricas `07.7–07.9`.
5. `REMANENCIA_07_41_NEWSPAPER_LAPTOP_DISCOVERY_SPEC.md` — especificación de descubrimiento del periódico QR, la laptop y la conversación con Camila.
6. `REMANENCIA_LEVEL_0_HOUSEKEEPING_SURVEILLANCE_STATION_DESIGN.md` — diseño espacial de la estación de vigilancia/monitoreo.

## Línea base narrativa y de producción vigente (`07.53D` @ `c3cb494`)

- El **Hotel de las Palomas** es la entidad antagonista central de Nivel 0. Observa, responde, altera el recorrido y puede permitir, retener o redirigir al jugador. Sus motivaciones permanecen desconocidas.
- El jugador no tiene protagonista, nombre, personalidad ni biografía obligatorios.
- Las **tres evidencias principales** están implementadas y verificadas:
  1. **Evidencia 1 (`clue:remanencia-hotel-newspaper-qr-05`):** periódico *El Umbral Fronterizo* + QR/artículo → laptop → conversación con **Camila** (revelación de la pierna faltante). Previamente aceptada y preservada.
  2. **Evidencia 2 (`clue:remanencia-hotel-riemann-remains-06`):** `Hotel_Evidence_RiemannRemains` ubicado de forma **estática** en `BackroomsLevel1_Root/Remanencia_MaleTerritorialStash` en `(-26.42, -50.00, 14.68)`.
  3. **Evidencia 3 (`clue:remanencia-hotel-riemann-badge-07`):** `Stash_RiemannBadge` ubicado de forma **estática** en la misma guarida, **bloqueado** hasta la revelación de Camila (`remanencia_laptop_memory_leg_disclosed`). Muestra la credencial institucional UACJ (1994–1998) de **Jorge Bernardo Riemann**.
- **Objetos ambientales de la guarida (sin progresión):**
  - `ElRiman_AbandonedLeftShoe` — zapato izquierdo original movido desde Room 111-B; coherencia ambiental únicamente.
  - `Stash_JMASBadge` — iniciales azules `JMAS`; easter egg visual sin interacción ni progresión.
  - Escombros existentes (`Stash_CollectedDebris`) — ambientación irregular.
- **Fauna ambiental únicamente (`RemanenciaAmbientFaunaBehavior`):** ambas criaturas operan exclusivamente con el ciclo `Roaming → DetectingPlayer → Evading → Recovering → Roaming`. No transportan restos, no recolectan fragmentos, no defienden el alijo ni controlan la progresión de evidencias.
- **Señal temprana `07.53D` (implementada y cerrada):** tras la revelación de Camila, la primera lectura válida de `Stash_RiemannBadge` persiste transaccionalmente `remanencia_riemann_badge_read_after_camila` y dispara **una sola vez** el timbre auxiliar de `Hotel_AuxDeskPhone` y el encendido en **blanco fosforado** del monitor (`HotelSurveillanceMonitor`, sin texto ni carga óptica `111-B`). En recargas posteriores se restaura la pantalla en blanco **sin repetir** el timbre.
- **Decisión posterior y salida autorizada (`07.55`, implementada para destino `origin`):** tras alcanzar `HELD_AT_MONITOR`, el jugador puede regresar físicamente al mismo `Hotel_AuxDeskPhone` (sin nuevo timbre automático) para iniciar la fase `POST_RETENTION_DEPARTURE_REQUEST`. El backend valida la fase explícitamente: `UNDECIDED` mantiene la solicitud abierta, `RETAIN` regresa a `HELD_AT_MONITOR` sin repetir la intervención del monitor, y `GRANT_ORIGIN` emite un permiso local **de un solo uso** ligado al destino registrado `origin` (`EXIT_READY`). Cruzar físicamente `Threshold of Trust` consume el permiso de forma atómica antes de ejecutar el retorno existente a Ciudad Juárez. El destino alterno (`GRANT_OTHER_REMANENCIA`) permanece no registrado / no ejecutable. La ruta de timeout de supervivencia sigue siendo independiente.
- **Monitor óptico (`CctvFrame_Feed`):** payload corregido a **`108-B`** (`modulationDepthM: 0.15`, `flipHorizontalUv: 0`, `surfaceRole: 1`, `autoStartOnLoad: 0`).

## Convenciones permanentes

- Usar **Remanencia** como nombre propio, sin anteponerle el artículo “El”.
- Mantener la separación entre ficción del Hotel dentro de Remanencia y hechos del edificio real de Ciudad Juárez.
- El rumor de Cobalto-60 y el contador Geiger son ficción y presión ambiental, no llaves ni soluciones de acertijo.
- No añadir marcadores HUD, contadores de misión ni listas de objetivos que conviertan la exploración en una checklist.
- El nombre técnico de jerarquía `Remanencia_MaleTerritorialStash` se conserva por compatibilidad de escena y **no** implica comportamiento de IA territorial.

## Siguiente paso planificado

Con `07.53D` y `07.54` (llamada completa, conversación con el Hotel y retención en el monitor) implementados, el siguiente hito abierto es la **autorización de salida física y destinos** (`EXIT_READY`, `GRANT_ORIGIN`, `GRANT_OTHER_REMANENCIA`, revisión de `Threshold of Trust` y Habitación 111-B). No existe ningún hito pendiente de transporte de restos, recolección genérica o defensa territorial.
