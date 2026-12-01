# SCRAP: historia y capítulo 01

## Base narrativa aprobada

SCRAP, un robot de mantenimiento reconstruido con componentes de distintas unidades, despierta en una fábrica industrial abandonada. Una evacuación dejó activo el protocolo de aislamiento: el sistema central restringe energía y las unidades de seguridad consideran intrusos a los robots cuyas credenciales se han deteriorado. Los robots de servicio siguen cumpliendo sus tareas mientras pierden acceso a la red de recarga.

Mara, una técnica de mantenimiento, dejó instrucciones en terminales locales antes de marcharse. SCRAP busca recuperar su cuerpo y el enlace con el Núcleo, pero recibe una advertencia incompleta que parece contradecir su misión. La explicación se descubrirá gradualmente: debe revisar el aislamiento antes de reconectar la red.

BRIDA es una unidad de mantenimiento con recuerdos incompletos. Conserva la estación de SCRAP y reconoce su señal de confirmación. Su relación con el protagonista aporta el vínculo emocional del primer capítulo. El misterio del intento anterior de SCRAP y la situación completa de la fábrica se reservan para capítulos posteriores.

El desenlace previsto consiste en detener el protocolo y recuperar la red de mantenimiento, permitiendo que los robots reparen lo que queda. La fábrica conserva su aspecto abandonado y su vegetación; no se plantea restaurar toda su producción industrial.

## Capítulo 01: Quedan unidades por recuperar

Implementado en `Zone01_Taller`, con un encuentro breve en `Exterior_Fabrica`.

1. Introducción: diagnóstico de reinicio, orden incompleta y transmisión de advertencia.
2. Contacto con BRIDA cerca del punto de inicio.
3. Visita a la estación de recarga. Si la batería está llena, comprobar la estación también cuenta.
4. Recoger, equipar y probar la linterna.
5. Empujar la caja a la placa y desbloquear el mecanismo existente.
6. Abrir la puerta desde la consola de la plataforma.
7. Leer la advertencia en la terminal de diagnóstico T-01.
8. Recuperar y equipar un arma. Se señala el cañón de chatarra existente.
9. Derrotar a una unidad individual de seguridad en la ruta exterior, cerca de X43/Z6.
10. Recoger una pieza de esa unidad.
11. Confirmar un intento de instalación. Cuenta aunque falle; no se exige alcanzar nivel 2.
12. Regresar y completar la conversación con BRIDA.
13. Leer la nota de Mara en T-02, junto a la salida elevada. El capítulo termina y señala Ensamblaje.

Las acciones previas siguen siendo válidas: leer T-01 pronto, haber desbloqueado la puerta o haber probado una mejora no obliga a repetir esos pasos. Leer la terminal final requiere la autorización de BRIDA. Una conversación interrumpida puede retomarse hablando de nuevo con el personaje.

## Controles y presentación

- E: hablar con BRIDA o consultar una terminal cercana, con comprobación de línea de visión.
- Continuar / Espacio: completar la aparición del texto y avanzar el diálogo. Enter activa el botón seleccionado.
- Esc: cerrar una conversación o el archivo.
- J: abrir el archivo de registros recuperados desde cualquier punto de la partida.
- Rueda o barra lateral: desplazar los registros largos.

El mundo se pausa durante la lectura, se bloquean movimiento, combate e inventario y se oculta temporalmente el HUD. Al cerrar se restaura la escala de tiempo, cursor y HUD anteriores. Paneles translúcidos, fuentes Barlow, marco y sonidos compartidos con la interfaz existente. Los diálogos son de texto; no hay doblaje de voces integrado.

Las conversaciones incorporan una voz sintética breve sincronizada con la aparición del texto: BRIDA usa un tono suave, las terminales uno electrónico más agudo y las transmisiones uno más grave. Son clips originales generados en memoria, no muestras de Undertale. Se omiten espacios y puntuación, se limita la cadencia y se sigue el volumen de interfaz. Completar el texto de golpe o cerrar corta el sonido; el archivo J permanece sin esta voz. Funciona con el mundo pausado, usando tiempo sin escala y una fuente 2D que ignora la pausa del listener.

T-01 conserva la advertencia sin remitente y el informe de aislamiento. T-02 contiene la nota de Mara sobre la reparación de SCRAP y el diagnóstico pendiente en Ensamblaje. El contenido editable está en `Assets/Resources/ScrapStory/Workshop.json`.

## Integración y guardado

`ScrapWorkshopStory` coordina objetivos, diálogos y registros. `ScrapStoryInteractable` controla proximidad/visibilidad y `ScrapStoryView` presenta conversación y archivo. HUD y mapas consultan el objetivo actual. Se conservan el puzzle y los sistemas de linterna, armas, botín y mejoras existentes.

La unidad exterior reutiliza el atacante individual con identificador `24a26dfad9b04ce1ade0f82d0d1097d2`, sin crear duplicados. Conserva su identificador, usa 30 puntos de integridad y una patrulla local cerca del Taller. Se resuelve por identificador al cargar las escenas, evitando referencias serializadas entre escenas.

El guardado versión 1 añade un bloque `story` opcional y `sourceId` en las recompensas. Persisten el paso, introducción, conversaciones completadas, registros e intentos de instalación. Las partidas antiguas conservan inventario, mejoras, puertas y enemigos derrotados; se inicializa la historia sin reiniciar esos sistemas.

## Comprobaciones realizadas

Compilación, introducción única, conversación inicial, detección de BRIDA y ambas terminales desde posiciones accesibles, recarga con batería llena, recogida/equipamiento/prueba de linterna, activación de placa y puerta, lectura de T-01, arma equipada, ruta de navegación completa hacia el enemigo, dos piezas identificadas del enemigo, recogida, instalación fallida que permite avanzar, regreso a BRIDA, bloqueo previo de T-02, cierre del capítulo y reanudación con ambos registros. Restauración de un guardado anterior sin alterar su inventario ni el desbloqueo de la puerta. Pausa y restauración de tiempo al abrir/cerrar archivo. Pruebas bajo `Temp/QA_WorkshopStory_20261129`, separadas de la partida real.

Respaldo previo de los archivos modificados en `Temp/restore/WorkshopStory_20261129`.

## Continuación en Ensamblaje

La lectura de T-02 ahora enlaza con el capítulo 02, documentado en [Assembly_Story.md](Assembly_Story.md). Se conservan los identificadores y las etapas originales del Taller. La continuación añade el puzzle de distribución local, dos registros y una nueva conversación de BRIDA; el archivo J reúne ambos capítulos.
