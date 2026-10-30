# Acabado de las cuatro zonas

Se reutilizaron texturas del proyecto; no se descargaron ni compraron assets.

## Superficies y detalle

- Materiales URP Lit independientes en `Assets/EnvironmentUpgrade/Materials`, con mapas normales y mascaras de metalicidad/rugosidad. Los materiales originales de los packs se conservan.
- La pintura tiene una respuesta principalmente no metalica; los desconchados exponen metal. Se evita que toda la superficie se vuelva negra o reflectante.
- Mallas con UV a escala fisica para superficies grandes: aproximadamente una repeticion cada dos metros. Se evita estirar una sola textura a lo largo de paredes, suelos y vigas.
- Paneles de mantenimiento con juntas, tornillos, lamas y tiradores; carpinteria de ventanas industriales; nervios de cubierta y luz lateral.
- Un cubemap interior precalculado de 128 px por zona, con proyeccion de caja. No se recalcula durante el juego.

## Cerramientos

- Taller: cubierta continua de nave y bahia; cierre bajo la salida elevada y jambas laterales. Se conserva la puerta sobre la pasarela.
- Ensamblaje: cubierta continua, coronacion perimetral, remate sobre la salida y cubrejuntas macizos en las esquinas. Se conserva la entrada norte.
- Reciclaje: cubierta completa, tragaluces sellados, cierre superior de paredes bajas y reparacion de dos brechas del oeste. Se conserva el acceso oeste previsto.
- Nucleo: cubierta octagonal con espesor, cierre sobre el vestibulo, techo del vestibulo y remates en las uniones del perimetro.

Las ventanas y tragaluces usan vidrio opaco esmerilado con bastidor: no permiten ver el vacio exterior. Las puertas y accesos de circulacion previstos no se sustituyen por paredes. El techo nuevo de reciclaje conserva las cerchas antiguas como detalle interior.

## Revision

`AgentScripts/ValidateZoneInteriors.cs` examina 3,866 muestras de cerramientos (paredes a varias alturas y rejillas de cubierta), excluyendo los accesos previstos. Las cuatro zonas terminaron sin huecos detectados en esas muestras, sin scripts ni prefabs ausentes y sin shaders incompatibles. Este muestreo no es una prueba exhaustiva de todas las lineas de vision.

Se compararon capturas interiores antes y despues de las cuatro zonas. La logica de puzzles, el controlador, las puertas y las rutas existentes se conservaron. Esta pasada no implementa mecanicas pendientes ni sustituye una prueba completa de jugabilidad.

Capturas finales: [Taller](InteriorPreviews/Zone01_Taller.png), [Ensamblaje](InteriorPreviews/Zone02_Ensamblaje.png), [Reciclaje](InteriorPreviews/Zone03_Reciclaje.png), [Nucleo](InteriorPreviews/Zone04_NucleoEnergetico.png).

## Archivos y mantenimiento

- `AgentScripts/UpgradeZoneInteriors.cs`: generador de la pasada, ejecutable con `unity command run_script --caller plugin --skill unity-cli -- --file AgentScripts/UpgradeZoneInteriors.cs --entry UpgradeZoneInteriors.Main`. Crea o sustituye solamente el grupo `ACABADO - Cerramientos y detalle industrial`, reasigna materiales seleccionados y guarda las cuatro escenas. Exige salir de Play y guardar cambios pendientes antes de ejecutarlo.
- `AgentScripts/ValidateZoneInteriors.cs`: comprobacion geometrica y de referencias, ejecutable con el mismo comando y la entrada `ValidateZoneInteriors.Main`.
- `AgentScripts/interior-upgrade-dependencies.txt`: dependencias exportadas desde Unity, con sus `.meta`.
- `.gitignore` incluye los materiales, mapas, mallas y cubemaps nuevos. Deben subirse junto con las cuatro escenas y sus metadatos.

El respaldo previo a esta pasada esta en `Temp/ZoneUpgradeBackup` de esta copia local. Es temporal y no forma parte del repositorio.

## Iluminacion oscura

La pasada `AgentScripts/DarkenZoneLighting.cs` reduce el ambiente frio, desactiva los siete rellenos direccionales interiores y concentra la iluminacion en los focos existentes. Dos focos principales por zona proyectan sombras suaves de 512 px. Los materiales luminosos usan emision HDR y los reflejos precalculados se atenúan al 25%.

Cada zona tiene un Volume local de prioridad 30, con transicion de 1.5 m, asociado a `Assets/EnvironmentUpgrade/Lighting/DarkIndustrial.asset`. El exterior y el menu quedan fuera de esos volumenes. Las cinco camaras de las zonas, incluida la del jugador, tienen HDR, postprocesado y FXAA activados.

Perfil: ACES, bloom con umbral 0.7 e intensidad 1.1, contraste 14, exposicion +0.05 EV, saturacion -7 y vineta 0.2. La oscuridad se obtiene reduciendo la luz de relleno; la ligera compensacion de exposicion conserva la lectura de las rutas. El ajuste de sombras suaves esta habilitado en el URP Asset activo.

El respaldo inmediatamente anterior a este ajuste esta en `Temp/DarkLightingBackup`. Esta pasada cambia luces, materiales luminosos, camaras y Volumes; no modifica la geometria.

Vistas oscuras: [Taller](InteriorPreviews/Dark_Zone01_Taller.png), [Ensamblaje](InteriorPreviews/Dark_Zone02_Ensamblaje.png), [Reciclaje](InteriorPreviews/Dark_Zone03_Reciclaje.png), [Nucleo](InteriorPreviews/Dark_Zone04_NucleoEnergetico.png).

## Textos ocultos por la geometria

Las etiquetas del escenario usan prueba de profundidad `ZTest LEqual`: las paredes y objetos opacos situados entre la camara y las letras las ocultan. Se conservaron fuentes, colores y contenido. Se aplico a 83 componentes TextMesh de las cuatro zonas y a 13 textos TMP en espacio 3D (uno del taller y doce del exterior). Los materiales de interfaz del HUD y del menu se conservan.

`AgentScripts/FixWorldTextOcclusion.cs` asigna materiales compartidos por fuente. Los shaders TMP derivados conservan las propiedades SDF del proyecto y fijan la prueba de profundidad, sin modificar el material del atlas compartido con la interfaz.

`AgentScripts/VerifyWorldTextOcclusion.cs` comprueba por renderizado los tres materiales: texto libre, pared cubriendo la mitad y pared cubriendo todo. Los tres pasaron: hubo glifos visibles sin obstruccion, recorte parcial y cero pixeles de texto con oclusion completa. No se usan raycasts por etiqueta durante el juego.

El respaldo anterior al ajuste de texto esta en `Temp/TextOcclusionBackup`. El listado de dependencias incluye ahora tambien `Exterior_Fabrica.unity`.
