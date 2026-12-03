# Remanencia — Hotel de las Palomas: Entidad y reglas de salida

**Versión:** 0.1 — borrador fundacional  
**Fecha:** 1 de diciembre de 2026  
**Estado:** Contrato narrativo y de diseño provisional

## 1. Propósito

Este documento establece el comportamiento esperado del Hotel de las Palomas cuando el jugador solicita salir. Define la experiencia narrativa y los límites que deberá respetar una futura implementación con inteligencia artificial.

No fija todavía un proveedor de modelo, un prompt de producción, un formato definitivo de datos ni una arquitectura de servicios. Esas decisiones pertenecen a la etapa de diseño técnico.

## 2. Regla fundamental

**La salida no la desbloquea el jugador: la autoriza el hotel.**

La única forma conocida de abandonar el hotel es que la entidad decida abrir o manifestar el umbral correspondiente. No habrá una ruta alternativa basada en resolver números, combinaciones, acertijos, coleccionar artefactos místicos o completar una secuencia de botones.

El jugador puede intentar comprender qué espera el hotel, pero no debe poder convertir esa comprensión en una contraseña universal.

## 3. El canal de comunicación

### 3.1. Intercomunicador de servicio

El punto de contacto principal será un intercomunicador de servicio integrado en el entorno. Debe sentirse como un dispositivo del hotel, no como una interfaz de videojuego superpuesta.

El jugador podrá utilizar:

- **Texto:** escribir libremente lo que desea comunicar.
- **Voz:** hablar mediante el micrófono, con una alternativa de texto equivalente disponible.

La voz debe convertirse en contenido de lenguaje para su interpretación. No se debe evaluar la identidad biométrica, el tono emocional, el volumen, el acento ni la calidad del micrófono como prueba de arrepentimiento.

Si el jugador no concede permiso de micrófono, no tiene micrófono o el reconocimiento de voz falla, el canal de texto debe permitir completar la interacción sin penalización narrativa.

### 3.2. Qué puede decir el jugador

El jugador debe poder explicar con sus propias palabras:

- qué lo llevó a entrar;
- si comprendía o no que no tenía permiso;
- qué reconoce ahora sobre su intrusión;
- qué lamenta, si es que lamenta algo;
- por qué solicita que se le permita salir.

No se debe obligar al jugador a declarar una emoción que no siente ni a fingir una historia personal predeterminada. El hotel interpreta la petición que recibe; no certifica el estado emocional real de la persona.

## 4. Cómo interpreta el hotel la petición

La entidad debe interpretar el significado general de lo que el jugador expresa, no buscar palabras concretas. El uso de «perdón», «arrepentimiento» o «lo siento» no debe garantizar una salida.

Como referencia interna de diseño, la interpretación puede considerar:

1. **Reconocimiento:** ¿el jugador reconoce que entró en un lugar donde no tenía autorización?
2. **Responsabilidad:** ¿asume lo ocurrido o se limita a culpar a otros, al edificio o a las circunstancias?
3. **Intención expresada:** ¿explica por qué entró y qué pretendía hacer?
4. **Petición:** ¿solicita claramente que el hotel le permita marcharse?
5. **Coherencia contextual:** cuando el juego disponga de hechos observables pertinentes, ¿lo que dice contradice de forma relevante lo que hizo durante la incursión?

Estos puntos son dimensiones de interpretación, no una lista de requisitos que deba conocer el jugador ni un cuestionario obligatorio. No deben convertirse en una puntuación visible.

### 4.1. La sinceridad no es una variable medible directamente

El sistema no puede conocer los sentimientos reales del jugador. Solo puede interpretar sus palabras y, de manera limitada, contrastarlas con acciones registradas por el juego.

La entidad puede considerar una petición convincente, insuficiente, contradictoria o imposible de interpretar. Incluso puede equivocarse o actuar de una manera que parezca injusta. Esa incertidumbre es deliberada.

No inferir sinceridad mediante análisis de voz, prosodia, expresiones faciales, biometría o supuestos detectores de emociones.

### 4.2. La coherencia no debe ser vigilancia exhaustiva

Solo deben considerarse acciones del juego que tengan relevancia narrativa clara y que estén disponibles de forma fiable. No convertir cada paso, giro o interacción menor en evidencia moral.

El jugador no debe sentir que existe un sistema secreto que lo puntúa continuamente por explorar. Si el comportamiento no aporta contexto sólido, la entidad debe basarse en la petición recibida.

## 5. Las tres decisiones narrativas

La entidad dispone de tres resultados principales. Los nombres que siguen son etiquetas de diseño; nunca deben mostrarse como opciones al jugador.

### A. Conceder el regreso

El hotel decide permitir que el jugador abandone el Nivel 0 y regrese al mundo de origen.

Comportamiento esperado:

- La entidad puede cerrar la conversación sin explicar su criterio.
- Tras una pausa narrativa, un teléfono antiguo comienza a sonar.
- Al contestarlo, se escucha únicamente «Habitación 111-B».
- El hotel permite que el acceso correspondiente se manifieste o active.
- Al atravesar el umbral, el jugador regresa a la continuidad de MyVirtualCommunity en Ciudad Juárez.

La decisión no debe presentarse como un premio moral ni como prueba de que el hotel es benevolente. Puede ser una autorización fría, administrativa o incomprensible.

### B. Retener al huésped

El hotel decide no conceder la salida. Puede no responder, dejar la solicitud sin resolver o emitir una respuesta burocrática que no confirme ni niegue nada.

Comportamiento esperado:

- No suena el teléfono de salida.
- No se activa el acceso a la 111-B como ruta de regreso.
- El jugador permanece dentro del hotel y continúa teniendo control de su recorrido mientras siga vivo y la simulación lo permita.
- La amenaza ambiental puede continuar ejerciendo presión.

No se debe forzar una pantalla inmediata de derrota solo porque la solicitud fue rechazada o ignorada. La retención es un estado narrativo jugable, no necesariamente una escena final.

### C. Conceder una salida engañosa

El hotel activa el mismo procedimiento que parece anunciar una salida auténtica, pero el destino no es Ciudad Juárez.

Comportamiento esperado:

- El jugador recibe una señal de que la solicitud fue procesada, sin saber que el destino será distinto.
- Suena el teléfono antiguo.
- La voz comunica únicamente «Habitación 111-B».
- El acceso parece ser la salida esperada.
- Al cruzarlo, el jugador aparece en otro territorio ficticio de Remanencia.

El hotel no necesita mentir explícitamente. Puede haber ofrecido una salida del edificio, no una promesa de regreso a casa. La diferencia entre ambas interpretaciones es el núcleo del engaño.

**FUERA DE ALCANCE POR AHORA:** diseñar o construir el destino alternativo. La arquitectura narrativa debe permitirlo, pero Nivel 0 no depende de que ese territorio exista ya.

## 6. El teléfono

El teléfono es la señal diegética de que el hotel ha tomado una decisión que habilita el procedimiento de salida, ya sea auténtico o engañoso.

Reglas de presentación:

- Debe ser un teléfono físicamente integrado en el hotel y coherente con su estética.
- No debe sonar mientras la solicitud continúa sin decisión.
- El momento exacto de la llamada puede tener una pausa para crear incertidumbre.
- La voz dice solo: **«Habitación 111-B»**.
- No añade instrucciones, explicaciones, advertencias ni una confirmación del destino.

La llamada no debe ser reemplazada por una notificación de interfaz, un mensaje de misión o un marcador luminoso evidente.

La ubicación del teléfono y si siempre es el mismo aparato o puede ser otro teléfono del edificio quedan abiertos.

## 7. Habitación 111-B y Threshold of Trust

La Habitación 111-B es un espacio oculto dentro de la continuidad actual de Nivel 0. No debe aparecer en el directorio público de habitaciones. El directorio ordinario conserva las habitaciones públicas previstas para el hotel; la 111-B es una excepción narrativa.

El **Threshold of Trust** es el umbral de salida asociado a esta habitación y debe seguir siendo la única ruta autorizada para abandonar el hotel dentro de esta premisa.

La nueva regla narrativa cambia el significado del acceso:

- el jugador no lo activa al encontrar un objeto o introducir una combinación;
- el umbral aparece, se vuelve accesible o cambia de estado porque el hotel lo permite;
- el destino lo determina la decisión de la entidad y la configuración válida del juego;
- el umbral no constituye una salida libre que el jugador pueda usar en cualquier momento.

La forma visual concreta del portal/umbral, sus efectos y el momento exacto de manifestación quedan abiertos a diseño ambiental y pruebas en Unity.

## 8. Personalidad y límites conversacionales del hotel

El hotel no es un asistente general ni un compañero del jugador. Su comunicación debe conservar un carácter institucional, distante y difícil de interpretar.

Puede:

- responder con cortesía formal o lenguaje administrativo;
- reconocer que recibió una solicitud sin confirmar su resultado;
- solicitar que el jugador espere;
- repetir una frase o mantener silencio;
- desviar una pregunta que no desea contestar;
- cerrar la interacción sin despedirse.

Debe evitarse:

- responder extensamente a cualquier tema como un chatbot convencional;
- explicar el origen de Remanencia o revelar sus motivaciones;
- dar pistas que equivalgan a una contraseña o estrategia garantizada;
- confirmar una puntuación interna o describir qué palabras debe utilizar el jugador;
- revelar directamente que existe un desenlace engañoso;
- hacer bromas casuales o romper el tono institucional sin una decisión narrativa deliberada.

Ejemplos de tono —solo referencias, no líneas obligatorias—:

- «Su solicitud ha sido recibida. Permanezca en línea.»
- «No encontramos una reservación asociada a su identidad.»
- «Su presencia continúa sin estar autorizada.»

El silencio también es una respuesta válida y, en ocasiones, la más adecuada.

## 9. Principios de implementación de IA

Ver el contrato técnico provisional completo en [REMANENCIA_HOTEL_ENTITY_TECHNICAL_CONTRACT.md](REMANENCIA_HOTEL_ENTITY_TECHNICAL_CONTRACT.md).

### 9.1. Separación de responsabilidades

La arquitectura distingue tres capas independientes:

1. **Modelo de la entidad (IA):** interpreta la petición del jugador a partir únicamente del contexto permitido y propone una única intención narrativa estructurada dentro de los resultados autorizados (o mantiene silencio). No tiene autoridad directa sobre escenas, inventario, guardados, posiciones, puertas, teléfonos, portales, transiciones ni estado del World Core, y no puede invocar herramientas ni comandos.
2. **Autoridad narrativa local en Unity (`HotelNarrativeCoordinator` y `PlayerProgressionService`):** valida el esquema, identificadores de correlación, resultado permitido y disponibilidad de destino; persiste por jugador el estado narrativo local de Remanencia; gestiona la llamada telefónica y emite una autorización de salida de un solo uso vinculada al destino únicamente tras contestarse la llamada. No calcula puntuaciones de sinceridad ni evalúa palabras clave por su cuenta.
3. **Presentación física y World Core:** `Artifact_ServiceIntercom`, el teléfono, `RemanenciaThresholdOfTrustTrigger` y `SecretBackroomsTransitionController` ejecutan únicamente transiciones ya autorizadas localmente. El **World Core** sigue siendo la autoridad del estado compartido de `MyVirtualCommunity` (y conserva la ocupación/reserva de `/api/secret-vault/*` al entrar o salir legítimamente), pero **no almacena ni valida el diálogo del hotel ni las decisiones narrativas individuales del jugador**.

### 9.2. Decisión estructurada y acotada

La implementación futura debe evitar que una respuesta de texto libre del modelo controle directamente el juego. La salida del modelo deberá validarse tanto en el borde del servidor como en Unity y traducirse únicamente a una respuesta localizada acotada (`SPEAK`) o silencio deliberado (`SILENCE`), junto con exactamente uno de cuatro valores internos cerrados (`decisionProposal`):

- `UNDECIDED`: solicitud aún no resuelta (con respuesta o silencio); nunca habilita el teléfono ni el umbral.
- `RETAIN`: retención explícita para la petición actual; nunca habilita el teléfono ni el umbral.
- `GRANT_ORIGIN`: salida auténtica autorizada hacia Ciudad Juárez (habilita la secuencia telefónica).
- `GRANT_OTHER_REMANENCIA`: salida engañosa autorizada hacia otro territorio de Remanencia (solo ejecutable si el destino está registrado).

El estado `RETAIN` y `UNDECIDED`/`SILENCE` nunca deben mostrarse como etiquetas técnicas al jugador, ni confundirse con una excepción técnica o un error de red. La indisponibilidad del modelo tampoco debe conceder una salida por accidente.

### 9.3. Control de fallos

La experiencia debe contemplar sin fallos silenciosos: red no disponible, tiempos de espera del proveedor, errores HTTP, respuestas vacías o mal formadas, versiones de contrato no soportadas, valores de decisión inválidos, idiomas o longitudes inválidas, respuestas duplicadas o fuera de orden, expiración de sesión, destino alternativo aún no registrado o fallos de escritura/persistencia local.

Bajo cualquier fallo técnico:

- nunca se concede una salida ni se emite permiso de umbral;
- nunca suena el teléfono;
- nunca se provoca una muerte ni penalización irreversible;
- nunca se convierte un error técnico en una decisión narrativa `RETAIN`;
- se conserva el último estado narrativo persistido válido y se permite reintentar de forma segura cuando proceda.

### 9.4. Repetición y abuso

No se debe permitir que repetir la misma frase indefinidamente garantice otro resultado. Tampoco se deben castigar automáticamente las repeticiones: el hotel puede ignorarlas, contestar de forma distinta o mantener su decisión.

La implementación debe considerar límites razonables de frecuencia y duración para proteger la experiencia y el coste operativo, sin convertirlos en un minijuego visible.

## 10. Presión ambiental y radiación

La amenaza relacionada con el Cobalto-60 puede contribuir a la urgencia, pero no sustituye la decisión del hotel como mecanismo de salida.

**PROVISIONAL:** si se utiliza un temporizador, se recomienda que mida el tiempo activo de la incursión y no el tiempo real transcurrido mientras el jugador está desconectado o tiene el juego pausado. Abandonar el juego no debería provocar una muerte fuera de pantalla.

La duración total, fases, efectos y forma de reinicio quedan abiertos. No se debe fijar todavía una ventana rígida de dos o tres horas sin probar antes el ritmo real de exploración.

La radiación no debe convertirse en una explicación científica falsa ni en un sistema de síntomas médicos presentado como realista. Es una amenaza de ficción y debe tratarse como tal.

## 11. Reglas negativas esenciales

- No introducir códigos, números, combinaciones, acertijos o artefactos místicos como métodos alternativos para salir.
- No mostrar un medidor de sinceridad, moralidad o arrepentimiento.
- No publicar una frase correcta que garantice la salida.
- No exigir micrófono ni penalizar a quien use texto.
- No analizar biometría, tono emocional o voz para inferir sentimientos.
- No permitir que la IA modifique directamente el estado autoritativo del juego.
- No revelar al jugador si está recibiendo la salida auténtica o la engañosa.
- No explicar completamente las motivaciones del hotel.
- No permitir que un fallo técnico sea interpretado como una decisión narrativa del hotel.
