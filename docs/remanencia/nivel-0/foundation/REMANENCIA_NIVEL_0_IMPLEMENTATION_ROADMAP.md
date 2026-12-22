# Remanencia — Nivel 0: Hoja de ruta y decisiones abiertas

**Versión:** 0.2 — actualización de secuencia narrativa y estado técnico  
**Fecha:** 20 de diciembre de 2026  
**Estado:** Hoja de ruta de referencia; se ajusta según pruebas y decisiones del creador  
**Base técnica revisada:** `4997df4021d5f26206f63836fef10bf61376c307`

## 1. Propósito

Esta hoja de ruta organiza el trabajo narrativo y técnico de Nivel 0 según la dirección vigente. No ordena implementar todas las fases de inmediato. Distingue el trabajo ya realizado, el alcance que todavía requiere integración y la secuencia futura de la respuesta del Hotel.

La prioridad actual no es el teléfono. Primero deben quedar coherentes y validados los papeles de las dos criaturas y las tres evidencias que conectan su investigación.

## 2. Restricciones de continuidad

- El repositorio activo es `MyVirtualCommunity-AI-Hackathon-Edition`, rama `product/unity-fellowship-2027`.
- El repositorio de referencia `MyVirtualCommunity` permanece estrictamente de solo lectura.
- No realizar commits ni pushes como parte de una tarea de implementación delegada, salvo solicitud expresa del creador.
- Preservar World Core, las identificaciones de progresión existentes y la compatibilidad de guardados.
- No duplicar los objetos narrativos originales. El objeto de restos que transporta la hembra debe ser la misma instancia/objeto original.
- El zapato original `ElRiman_AbandonedLeftShoe` debe moverse, no duplicarse.
- La placa del macho y la placa `JMAS` deben permanecer en su escondite; la hembra no debe transportarlas.
- Mantener `territorialModeEnabled = false`; la defensa del macho es estrictamente local.
- No añadir marcadores HUD, contadores de misión, objetivos visibles ni prompts de tutorial que conviertan la observación en una lista de tareas.
- No implementar 07.54 antes de la aceptación integrada de la fauna y sus evidencias.

## 3. Secuencia de trabajo

### Etapa A — Base narrativa y documentación

**Estado: esta actualización documental.**

- Consolidar la dirección del Hotel como entidad y la estructura de tres evidencias.
- Documentar por separado el papel de la hembra y del macho.
- Diferenciar intención narrativa, implementación existente y trabajo pendiente.
- Asegurar que los documentos antiguos se lean dentro de su alcance histórico, no como reglas inmutables.

### Etapa B — 07.52: transporte narrativo de los restos por la hembra

**Estado: implementación parcial con pruebas PlayMode específicas.**

Verificado en la base técnica revisada:

- La hembra puede adquirir `Hotel_Evidence_RiemannRemains`, el objeto original de los restos.
- Puede depositarlo en Supply Storage y, ante amenaza al escondite, recuperarlo y trasladarlo a Linen Hideout.
- El evento de descubrimiento del jugador bloquea adquisiciones/traslados posteriores y mantiene `discoveredEvidenceIds` como autoridad persistente.
- La prueba de esquina F1 verifica obstrucción física del jugador, temporizador de confirmación, animación real de soltar, desprendimiento del objeto y descubrimiento posterior por el jugador.

Límites demostrados:

- El transporte de la misma evidencia a través de Room 201 y Room 203 no está cubierto por una prueba PlayMode completa.
- La prueba actual de abandono ocurre en F1, no en Room 203 como refugio final.
- El controlador narrativo configura actualmente dos destinos de depósito (Supply Storage y Linen). La máquina de evasión contempla cuatro refugios, pero eso no demuestra por sí mismo que el objeto narrativo complete todo el recorrido.
- La escena conserva los restos en Maintenance Corridor como punto de partida actual; la propuesta narrativa anterior de colocarlos inicialmente en Linen Hideout debe resolverse explícitamente.

### Etapa C — Recolección ecológica genérica y arbitraje narrativo

**Estado: ciclo genérico implementado; integración conjunta pendiente.**

El fragmento `Remanencia_Fauna_ScavengedFragment_01` es un objeto de recolección genérica, independiente de `Hotel_Evidence_RiemannRemains`. Su recogida y depósito en Supply Storage están probados de forma separada.

El siguiente trabajo debe integrar ambos comportamientos sin permitir que dos controladores compitan por el mismo motor, el comportamiento de carga o el estado de la criatura. Se debe preservar la ecología genérica; no eliminarla como solución fácil. Definir y probar prioridades claras para que la evidencia de Riemann mantenga su legibilidad narrativa.

La aceptación debe cubrir la secuencia completa en una sola ejecución de prueba, no inferirse de dos pruebas aisladas.

### Etapa D — 07.53: escondite y defensa territorial del macho

**Estado: composición y defensa local implementadas; evidencia de placa incompleta.**

Verificado:

- Escondite independiente de los 13 anchors de hábitat, en el bolsillo suroeste de Unfinished Construction Bay, con anchor `Remanencia_Fauna_MaleStashAnchor`.
- `Stash_RiemannBadge`: placa desgastada con `Jorge Bernardo Riemann`.
- `ElRiman_AbandonedLeftShoe`: objeto original movido desde Room 111-B, sin duplicación.
- `Stash_JMASBadge`: placa con las iniciales azules `JMAS`, sin nombre ni texto adicional.
- Cinco piezas de escombro que dan al conjunto apariencia de escondite y acumulación, no de altar.
- Defensa local con estados de alerta, confrontación y retirada; sin daño, ataques ni persecución global; `territorialModeEnabled` permanece en `false`.

Pendiente:

- La placa de Riemann debe ser inspeccionable y registrarse como la tercera evidencia primaria. Actualmente la placa está configurada sin interactuable y sin `EvidenceId`.
- Probar la experiencia de descubrimiento de la placa junto con la defensa local: el jugador debe poder observar, anticipar o evadir el perímetro y examinarla sin convertir el encuentro en combate obligatorio.
- Mantener el zapato como elemento ambiental sin progreso y `JMAS` como easter egg sin interacción ni progresión.

### Etapa E — Siguiente incremento: aceptación integrada de la narrativa de las criaturas

**Estado: siguiente prioridad; número de incremento por asignar.**

El objetivo es cerrar los huecos de las etapas B–D mediante una integración acotada y pruebas de aceptación end-to-end:

1. Arbitraje explícito entre recolección genérica y transporte narrativo de restos.
2. Transporte de la misma evidencia a través de los refugios aprobados, incluyendo F-R1, Room 201 y Room 203, con navegación y animaciones verificadas.
3. Abandono físico en el punto final previsto cuando el jugador acorrale a la hembra y no exista una ruta válida; mantener la prueba F1 como regresión.
4. Placa de Riemann como tercera evidencia, con identidad, descubrimiento y persistencia definidos.
5. Prueba combinada de la hembra y el macho que demuestre que los objetos y sus papeles narrativos no se mezclan.
6. Regresión de zapato, `JMAS`, 13 anchors, locomoción y defensa local.

No añadir coordinación directa entre las criaturas: la relación narrativa se produce mediante los objetos y la investigación del jugador.

### Etapa F — 07.54: teléfono y respuesta del Hotel

**Estado: diseño narrativo definido a nivel de intención; implementación diferida.**

Iniciar solo cuando la etapa E esté aceptada. La llamada requiere que las tres evidencias primarias estén descubiertas. Después de contestar, el Hotel retiene o redirige al jugador hacia la estación de monitoreo y revela que conoce más de la investigación de lo que el jugador suponía.

La secuencia no es una salida automática ni un final definitivo. Deben definirse el control del jugador, el mensaje del monitor, el comportamiento del teléfono, la transición y la relación con los sistemas heredados antes de tocar el código.

### Etapa G — Decisión final de salida y destinos

**Estado: abierto / futuro.**

Después de validar 07.54, definir cómo puede el Hotel permitir el regreso, retener o redirigir a otro territorio de Remanencia. Revisar la función futura de la Habitación 111-B y de `Threshold of Trust`; no asumir que el umbral heredado conserva autoridad independiente.

## 4. Matriz de aceptación narrativa

| Elemento | Debe ocurrir | No debe ocurrir |
|---|---|---|
| Periódico QR | El jugador descubre la fuente y su contexto. | El QR se presenta como una misión con pasos obligatorios. |
| Restos | La hembra transporta el objeto original y lo oculta. | Se crean copias o se confunden con el fragmento genérico. |
| Fragmento genérico | Conserva su ciclo ecológico separado. | Se registra como evidencia o desplaza arbitrariamente la evidencia narrativa. |
| Placa Riemann | El jugador la descubre en el escondite del macho como tercera evidencia. | El macho entiende o explica la identidad humana de la placa. |
| Zapato original | Permanece en el escondite como continuidad ambiental. | Se vuelve interactuable, evidencia o requisito de progresión. |
| Placa `JMAS` | Se ve como detalle de humor oscuro; solo iniciales azules. | Se le añade nombre, historia, foto, interacción o progresión. |
| Teléfono | Se activa después de las tres evidencias y de la aceptación de la fauna. | Suena al entrar o después de una sola pista. |
| Hotel | Interviene y retiene/redirige al jugador en la estación de monitoreo. | Revela todas sus motivaciones o concede una salida automática. |

## 5. Decisiones abiertas

- Posición inicial definitiva de los restos: Maintenance Corridor (estado actual de escena) o Linen Hideout (propuesta anterior).
- Recorrido definitivo del objeto y el estado de la hembra al pasar por cada refugio.
- Condiciones exactas para abandonar los restos en Room 203.
- Identificador y texto de la tercera evidencia de la placa, manteniendo su presentación visual actual.
- Cómo se arbitran de forma determinista los dos ciclos de carga de la hembra.
- Momento, frase, puesta en escena y control de jugador durante 07.54.
- Función de 111-B y Threshold of Trust en la salida futura.

## 6. Reglas de trabajo para agentes

- Empezar inspeccionando `git status --short` y el HEAD local; conservar cualquier cambio preexistente.
- No limpiar, resetear, revertir ni borrar trabajo del usuario.
- No modificar el repositorio de referencia.
- No ejecutar commits ni pushes.
- Evitar builds en carpetas alternativas. Cuando se necesite un build normal, actualizar `unity-client/Builds/Windows/MyVirtualCommunity.exe` con respaldo previo.
- Mantener los identificadores de progresión existentes y evitar duplicación de objetos.
- Ejecutar pruebas PlayMode integradas además de las pruebas unitarias/Editor relevantes. Un conjunto de pruebas separado no demuestra por sí solo una secuencia completa.


---

## Nota de Reconciliación del Roadmap (07.53C.8 → Siguiente Etapa)

- **Completado y aceptado (`07.53C.8`):** Ambos seres convertidos a fauna ambiental (`RemanenciaAmbientFaunaBehavior`), con roaming físico, evasión, recuperación y manejo de obstrucción dinámica validados (`0753C8_playmode_final.xml`, `3/3 PASS`), y build de Windows generado.
- **Superseded para producción:** Hitos previos de transporte narrativo por la hembra, progresión de 4 refugios, acorralamiento/abandono y defensa territorial del macho.
- **Siguiente paso (`07.54`):** Implementar la secuencia telefónica interactiva y la respuesta completa del Hotel condicionada a las **tres evidencias principales** (`HasCompletedPrimaryHotelEvidence()`).


---

## 07.53D — Updated Roadmap Status

- **07.53C (Closed):** Ambient fauna roaming, evasion, recovery, portal threshold invariant, and dynamic obstruction hardening (`17b08cf`). Superseded female carrying, 4-refuge progression, scavenging, abandonment, and male stash defense remain historical only.
- **07.53D (Cerrado tras verificación integral):** `Hotel_Evidence_RiemannRemains` reubicado en `Remanencia_MaleTerritorialStash` (`(-26.42, -50.00, 14.68)`), `Stash_RiemannBadge` (`clue:remanencia-hotel-riemann-badge-07`) bloqueado hasta la revelación de Camila (`FlagRemanenciaLaptopMemoryLegDisclosed`), `BoxCollider` ajustado y raycast dedicado en `FirstPersonPlayer`, modal UACJ 1994–1998, persistencia transaccional con rollback completo de `FlagRemanenciaRiemannBadgeReadAfterCamila`, contrato de tres evidencias en `HasCompletedPrimaryHotelEvidence()`, rol explícito `HotelSurveillanceMonitor` en `RemanenciaTemporalOpticalReveal`, timbre único de `Hotel_AuxDeskPhone` y pantalla en blanco fosforado sin carga óptica `111-B`.
- **Diferido (`07.54+`):** Conversación telefónica completa, retención en la estación de monitoreo, respuesta integral del Hotel bajo umbral de 3 evidencias y autorización de salida.
