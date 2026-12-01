# Capítulo 04 — Una red para los que quedan

El Núcleo completa el arco de Taller, Ensamblaje y Reciclaje. Se conservan las etapas 0–20 y se añaden aislamiento (21), refrigeración (22), sincronización (23), reinicio (24), último registro (25) e historia completada (26).

## Recorrido y controles

1. Leer T-07 al norte del reactor. Requiere la copia T-06 de Reciclaje. El archivo explica por qué un reinicio global borraría las memorias y cómo recuperar solo la distribución local.

Actualización de combate: entrar con un arma equipada activa al Custodio del Núcleo y bloquea los portones hasta derrotarlo. El reinicio seguro de T-08 requiere su derrota, además de las condiciones del puzzle. Véase `Zone_Bosses_and_Grounding.md`.
2. Pulsar E en el panel norte para aislar el enlace global. Las memorias quedan protegidas.
3. Empujar la caja del corredor oeste hasta la placa. Tras 0,4 segundos de apoyo, su centro se ilumina; E en el control «CARGA», junto a la placa, fija la refrigeración. Solo esa caja cuenta, no el jugador. Mantener R cerca de la caja permite recolocarla.
4. Activar con E los relés A (oeste, refrigeración), C (este, estabilización) y B (norte, distribución), en ese orden. El panel norte y J conservan la pista. Una pulsación incorrecta borra solo la secuencia parcial, sin consumo adicional ni pérdida de piezas. Una secuencia completa queda fijada.
5. Confirmar el reinicio seguro en T-08, al sur del reactor. Requiere las tres condiciones. Se reabre el portón, cambia gradualmente la presentación del reactor y BRIDA responde por la red. Los diálogos conservan la voz sintética del sistema existente.
6. Consultar T-08 de nuevo para recuperar el último mensaje de Mara y completar la historia. Se mantiene la exploración libre, el inventario y el mundo. BRIDA tiene una conversación final en el Taller.

No se confirma el paradero de Mara. Las unidades de mantenimiento recuperan la red; las patrullas autónomas de seguridad pueden seguir siendo hostiles. El cierre no limpia los enemigos ni reinicia el botín.

## Salida y recuperación

El control «SALIDA», junto al acceso sur, permite abrir el portón sin resolver el puzzle cuando no hay un combate activo. Durante el enfrentamiento con el custodio rechaza la apertura. Morir y volver al Taller conserva las condiciones confirmadas de la historia y permite reintentar el encuentro. Una refrigeración fijada ya no depende de que la caja siga sobre la placa, evitando invalidaciones por recarga o recolocación.

Se conserva la caja visual original, con un contenedor de colisión y movimiento equivalente al del Taller y un identificador persistente propio. La placa funciona como trigger para no bloquear el empuje contra un pequeño escalón. Los modelos y posiciones del reactor, servidores y maquinaria se conservan.

## Estado y presentación

`ScrapWorkshopStory` sigue siendo dueño del progreso. El bloque opcional `story` del guardado versión 1 añade `coreIsolated`, `coreCoolingLatched`, `coreSequenceProgress` y `coreRestored`. Las partidas anteriores dejan estos valores en cero. Una restauración confirmada sanea las tres condiciones; las combinaciones imposibles de una secuencia sin refrigeración se descartan.

`ScrapCorePuzzle` detecta el apoyo de la caja, permite recolocarla y presenta los estados de placa, protocolo, relés y reactor. Los rótulos fijos que decían «sin sincronizar» se conservan desactivados y se sustituyen por TMP con el estilo existente. El archivo J ajusta la separación de sus ocho registros para mantenerlos dentro del panel.

`ScrapAssemblyLockdown.ReleaseForMaintenance()` permite una salida temporal sin marcar el puzzle resuelto. La resolución persistente del Núcleo se busca por su escena, sin abrir por error otros cierres.

La ruta de guardado queda fijada al iniciar cada sesión. Esto evita que una recarga de código del Editor redirija un guardado de QA al archivo habitual si se pierde la variable estática temporal. El brillo del botín también recupera su MaterialPropertyBlock y las columnas existentes al reactivarse tras una recarga.

## Verificación

La primera pasada superó 82 comprobaciones de integración: requisitos anteriores, salida sin resolver, aislamiento, rechazo de refrigeración sin caja, jugador no contado como carga, empuje físico hasta la placa sin teletransporte de recuperación, fijación de la carga, orden incorrecto y correcto, guardado parcial, reinicio bloqueado y correcto, ocho registros, diálogo final de BRIDA, exploración e inventario conservados y recuperación de referencias del brillo.

Las pruebas usan un guardado separado en `Library/SCRAP_QA/CoreStory/Save`. Respaldos, informes y capturas de esta sesión están en `Library/SCRAP_QA/CoreStory`; no son contenido del juego.

Una segunda sesión superó 12 comprobaciones de carga completa y compatibilidad con el bloque antiguo de historia: el final no vuelve a reproducirse, los ocho registros reaparecen, la refrigeración queda fijada sin caja y los rótulos muestran el estado resuelto. Otras 10 comprobaciones verificaron muerte por integridad y batería, regreso mediante la pantalla de muerte y conservación del capítulo final. Total: 104 comprobaciones superadas. No hubo errores nuevos de consola en estas pruebas.

Las capturas del reactor resuelto y del archivo se revisaron desde la cámara de juego. Los rótulos con texto horneado antiguo que contradecían el estado se conservan desactivados y se sustituyen por placas dinámicas. La legibilidad y la respuesta visual se comprobaron; todavía conviene una partida manual continua de la campaña para ajustar ritmo y dificultad. No se generó una build distribuible en esta sesión.
