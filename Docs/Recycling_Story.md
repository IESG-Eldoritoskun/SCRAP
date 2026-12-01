# Capítulo 03 — Los nombres que quedan

Continuación de Ensamblaje. Se añade sin cambiar los valores de las etapas anteriores (0–16): relés 17, bombeo 18, copia 19 y cierre 20. La etapa 16 ahora guía a T-05 y avanza al consultar su informe.

## Contenido

- T-05 en el muelle de entrada: firma de T-04, instrucciones y pista narrativa.
- Relé A en la tercera plataforma: protección del archivo.
- Relé B en la sexta: reserva del bombeo.
- T-06 en la salida elevada: arranque y consulta de la copia.
- Conversación de enlace al resolver y respuesta nueva de BRIDA al volver al Taller.
- Archivo J ampliado de cuatro a seis registros. Textos en `Assets/Resources/ScrapStory/Workshop.json`.

E conecta cada relé. Con ambos listos, E en T-06 activa el bombeo y autoriza el cierre de seguridad de **Reciclaje**, sin resolver el de Núcleo. Tras cerrar la conversación se consulta T-06 otra vez para leer el archivo final. La copia explica por qué se interrumpió la memoria de SCRAP y enlaza con el reinicio seguro implementado en [Nucleus_Story.md](Nucleus_Story.md).

## Estado y presentación

`ScrapWorkshopStory` sigue siendo dueño del progreso. El bloque opcional `story` del guardado versión 1 añade `recyclingRelays` (máscara de dos bits) y `recyclingPumped`. Cargar un guardado anterior deja ambos sin resolver y conserva el progreso de Taller/Ensamblaje. La máscara se sanea a 0–3; un bombeo confirmado conserva ambos contactos.

Se reutiliza la terminal low-poly de Ensamblaje, a escala reducida en los relés. La consola básica de la salida se conserva desactivada como respaldo, sustituida por T-06. Los testigos y sonidos usan el sistema existente. `ScrapRecyclingPumpPresentation` refleja el estado guardado sobre el agua y sus reflejos, sin controlar la misión ni crear un estado persistente separado. No se añadió doblaje, daño de agua ni un sensor obligatorio.

El diseño de los cuatro puzzles y de encuentros secundarios está en `Puzzles_y_Arco_Narrativo.md`. Los puntos reservados de Núcleo ya están conectados con su lógica final.

## Respaldo y comprobación

Fuentes anteriores, escena y copia de seguridad del guardado: `Library/SCRAP_QA/RecyclingStory/Backup`. Los informes de las comprobaciones de esta sesión se guardan junto a ese directorio; no forman parte del contenido del juego.

Se superaron 38 comprobaciones de integración: requisito del diagnóstico anterior, instrucciones, pausa/cierre, bloqueo del bombeo incompleto, conexión B antes de A, repetición idempotente, serialización/restauración del progreso parcial y completo, apertura exclusiva de Reciclaje y seis registros sin duplicados. Además se probaron siete saltos ascendentes y siete de regreso con el CharacterController real, altura de salto 1 m, gravedad 20 y velocidad de carrera 5,5 m/s, sin mejoras. Esta prueba automatizada mueve el controlador; falta valorar manualmente la comodidad de los saltos y la orientación durante un recorrido continuo con teclado.

Se revisaron la terminal desde la cámara del jugador y los seis botones del archivo con captura que incluye la interfaz superpuesta. El catálogo fue importado explícitamente tras detectar que Unity conservaba la versión anterior. Al capturar, una actualización de recursos provocó una recarga durante la prueba y un guardado en la ruta habitual; se restauraron el archivo original y su respaldo desde la copia previa y se verificó el hash original. El editor quedó fuera de Play, con MainMenu como inicio y sin recursos de QA dentro de Assets.

La consola final conserva errores de conexión de Pipeline por tiempos de espera y una excepción de `ScrapLootGlow.Apply` al perder su MaterialPropertyBlock durante esa recarga en Play. No hay errores de compilación. La excepción del brillo pertenece al sistema de botín y queda pendiente de una corrección de su recuperación tras recarga; no se modificó ese sistema en esta integración narrativa.

Actualización: la recuperación del brillo y la fijación de la ruta de guardado por sesión se corrigieron durante la integración del Núcleo. Véase `Nucleus_Story.md`.
