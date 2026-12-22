# Remanencia — Nivel 0: Hoja de ruta y decisiones abiertas

**Versión:** 0.3 — reconciliación final pos-`07.53D`  
**Fecha:** 22 de diciembre de 2026  
**Estado:** Hoja de ruta vigente de referencia  
**Base técnica revisada:** rama `product/unity-fellowship-2027`, commit `c3cb49427a75e9455ee8d2e2a0adc6fa03c52891`

## 1. Propósito

Esta hoja de ruta refleja el estado real de producción de Nivel 0 tras el cierre integral de `07.53D` (`c3cb494`) y define **`07.54`** como el siguiente hito planificado.

## 2. Restricciones de continuidad

- Repositorio activo: `MyVirtualCommunity-AI-Hackathon-Edition`, rama `product/unity-fellowship-2027`.
- El repositorio de referencia `MyVirtualCommunity` permanece estrictamente de solo lectura.
- Preservar World Core, los identificadores de progresión existentes y la compatibilidad de guardados.
- No duplicar objetos narrativos originales (`Hotel_Evidence_RiemannRemains`, `Stash_RiemannBadge`, `ElRiman_AbandonedLeftShoe`, `Hotel_AuxDeskPhone`).
- `ElRiman_AbandonedLeftShoe` permanece como coherencia ambiental sin progresión; `Stash_JMASBadge` permanece como easter egg visual sin interacción ni progresión.
- No añadir marcadores HUD, contadores de misión ni listas de objetivos.
- No reactivar mecánicas retiradas de transporte de restos, recolección genérica ni defensa territorial/alijo sin una decisión explícita del creador.

## 3. Estado y secuencia vigente de trabajo

### Etapa A — Base narrativa y documentación

**Estado: COMPLETADA Y RECONCILIADA.**

- Hotel de las Palomas consolidado como entidad antagonista central de Nivel 0.
- Estructura de tres evidencias primarias definida y alineada con producción.
- Documentación reconciliada con la línea base `c3cb494` (22 de diciembre de 2026).

### Etapa B — `07.53C`: Fauna ambiental de producción

**Estado: CERRADA.**

- Ambas criaturas operan exclusivamente mediante `RemanenciaAmbientFaunaBehavior`: `Roaming → DetectingPlayer → Evading → Recovering → Roaming`.
- Validados desplazamiento físico, evasión, recuperación, obstrucción dinámica e invariante de umbral de portal (`07.53C.8` / `17b08cf` y regresión `3/3 PASS` en `07.53D`).
- Los sistemas previos de transporte de restos, recolección genérica, cuatro refugios, acorralamiento y defensa territorial/alijo están **retirados/superseded** para producción.

### Etapa C — `07.53D`: Evidencias estáticas, lectura de placa y señal temprana del Hotel

**Estado: CERRADA (`c3cb49427a75e9455ee8d2e2a0adc6fa03c52891`).**

Implementado y aceptado:

- `Hotel_Evidence_RiemannRemains` (`clue:remanencia-hotel-riemann-remains-06`) reubicado de forma estática en `BackroomsLevel1_Root/Remanencia_MaleTerritorialStash` en `(-26.42, -50.00, 14.68)`.
- `Stash_RiemannBadge` (`clue:remanencia-hotel-riemann-badge-07`) en la misma guarida, estrictamente bloqueado hasta la revelación de Camila (`remanencia_laptop_memory_leg_disclosed`), con `BoxCollider` trigger ajustado (`size = (1, 1, 0.06)`).
- Targeting real y tecla `[E]` de `FirstPersonPlayer` validados en PlayMode E2E (`Remanencia0753DPlayModeTests`: `2/2 PASS`).
- Modal de credencial institucional UACJ (1994–1998) de **Jorge Bernardo Riemann**.
- Persistencia transaccional de `remanencia_riemann_badge_read_after_camila` con rollback completo (incluyendo `updatedAtUtc` y `hasUnsavedChanges`) y reintento.
- Señal temprana única: timbre de `Hotel_AuxDeskPhone` y encendido en **blanco fosforado** de `HotelSurveillanceMonitor` (`RemanenciaTemporalOpticalReveal`, sin carga óptica `111-B`). En recargas posteriores se restaura la pantalla en blanco **sin repetir** el timbre.
- Contrato explícito de progresión: `HasCompletedPrimaryHotelEvidence()` exige las **tres** evidencias primarias; `HasCompletedInitialTwoHotelClues()` conserva el checkpoint intermedio de dos pistas.
- Builder y migración deterministas e idempotentes; regresión EditMode `14/14 PASS`, PlayMode fauna `3/3 PASS` y build standalone de Windows `exit 0`.

### Etapa D — `07.54`: Llamada telefónica completa, IA del Hotel y retención en monitor

**Estado: IMPLEMENTADA (pendiente de verificación final si algún criterio falla; sin salida física).**

- Compuerta estricta de tres evidencias (`HasCompletedPrimaryHotelEvidence()`), independiente del cue temprano `07.53D` (con coalescing de timbre a un solo audio si la placa es la 3.ª pista).
- `HotelNarrativeCoordinator` sobre el único `Hotel_AuxDeskPhone`, persistencia transaccional en flags `schema v1` (`NOT_STARTED → CALL_PENDING → CALL_ANSWERED → RETENTION_SEQUENCE → HELD_AT_MONITOR`).
- Backend `POST /api/remanencia/hotel/conversation` actualizado con `-05`, `-06`, `-07` en la allowlist y política de prompt `07.54` (`UNDECIDED` / `RETAIN` únicamente).
- `GRANT_ORIGIN` y `GRANT_OTHER_REMANENCIA` se rechazan sin avanzar estado ni conceder salida; `RemanenciaHotelSurvivalTimer` se pausa durante la llamada/retención sin reiniciarse.
- Intervención única en `HotelSurveillanceMonitor` preservando la configuración ORE-03 serializada en escena.

### Etapa E — `07.55`: Decisión pos-retención, permiso de salida `origin` y `Threshold of Trust`

**Estado: IMPLEMENTADA (solo destino `origin`; destino alterno no registrado).**

- Payload óptico de `CctvFrame_Feed` corregido a `108-B` (conservando `surfaceRole: 1`, `autoStartOnLoad: 0`, `modulationDepthM: 0.15`, `flipHorizontalUv: 0`).
- Contrato backend con `interactionPhase` estricto (`INITIAL_CALL` vs `POST_RETENTION_DEPARTURE_REQUEST`).
- `INITIAL_CALL` acepta solo `UNDECIDED` / `RETAIN`; `POST_RETENTION_DEPARTURE_REQUEST` acepta `UNDECIDED`, `RETAIN` (sin repetir retención del monitor) y `GRANT_ORIGIN`.
- Registro local `RemanenciaHotelDestinationRegistry` con un único destino ejecutable (`origin`) y permiso de salida persistido, de un solo uso, consumido atómicamente antes de la transición física.
- `Threshold of Trust` deja de aceptar `"threshold-of-trust"` como string crudo y desactiva la antigua autorización por permanencia de 20 s; exige el permiso válido de `origin`. El timeout de supervivencia permanece independiente.
- **Pendiente futuro:** diseñar y registrar un destino alterno para `GRANT_OTHER_REMANENCIA`.

## 4. Matriz de aceptación vigente (`07.53D` / preparación `07.54`)

| Elemento | Comportamiento vigente | Límite obligatorio |
|---|---|---|
| Evidencia 1 (Periódico QR + laptop + Camila) | Flujo aceptado (`-05`) y revelación de pierna faltante. | No presentar como misión ni checklist. |
| Evidencia 2 (Restos de Riemann) | Objeto estático (`-06`) en `Remanencia_MaleTerritorialStash` (`(-26.42, -50.00, 14.68)`). | Ninguna criatura lo mueve ni registra su descubrimiento. |
| Evidencia 3 (Placa Riemann) | Objeto estático (`-07`), bloqueado antes de Camila; modal UACJ 1994–1998. | No depende de defensa territorial. |
| Zapato original (`ElRiman_AbandonedLeftShoe`) | Coherencia ambiental en la guarida. | Sin interacción, `EvidenceId` ni progresión. |
| Placa `JMAS` (`Stash_JMASBadge`) | Easter egg visual (solo iniciales azules `JMAS`). | Sin nombre, interacción ni progresión. |
| Fauna (hembra y macho) | Fauna ambiental (`RemanenciaAmbientFaunaBehavior`). | Sin transporte, recolección ni defensa territorial. |
| Señal temprana `07.53D` | Timbre único + monitor en blanco fosforado tras persistencia exitosa post-Camila. | No espera a las 3 evidencias; no activa `111-B`; no repite timbre en recarga. |
| Respuesta completa `07.54` | Diferida; requiere las 3 evidencias (`HasCompletedPrimaryHotelEvidence()`). | No concede salida automática ni revela las motivaciones del Hotel. |

## 5. Decisiones abiertas (solo `07.54+`)

- Momento, diálogo, puesta en escena y control del jugador durante la llamada interactiva completa de `07.54`.
- Texto/manifestación final de la estación de monitoreo durante la retención o respuesta del Hotel.
- Función definitiva de la Habitación 111-B y de `Threshold of Trust` dentro de la salida futura.
- Política de frecuencia/enfriamiento tras un `RETAIN` y posible destino alterno de Remanencia.

## 6. Archivo histórico — etapas retiradas de producción

Las antiguas etapas B–E del diseño de diciembre de 2026 describían un modelo en el que la hembra transportaba `Hotel_Evidence_RiemannRemains` por cuatro refugios (`Supply Storage`, `Linen Hideout`, `Room 201`, `Room 203`) con acorralamiento/abandono físico y arbitraje de recolección genérica, mientras el macho defendía localmente su alijo para custodiar la placa.

**Esas etapas quedaron retiradas/superseded para producción** tras la adopción de fauna ambiental en `07.53C.8` (`17b08cf`) y la consolidación de evidencias estáticas y señal temprana en `07.53D` (`c3cb494`). No constituyen trabajo pendiente ni bloqueos para `07.54`.
