# Mapa ampliado de SCRAP

El exterior pasa de 500 × 400 m (0,20 km²) a 900 × 850 m (0,765 km²): 3,825 veces la superficie. Las cuatro escenas principales siguen en sus posiciones originales; el reactor continúa siendo único.

## Lugares opcionales

| Sector | Centro X / Z | Paisaje |
| --- | --- | --- |
| Refugio del Pinar | −110 / 110 | Coníferas y colinas |
| Depósito del Norte | 100 / 270 | Pradera y bosque mixto |
| Cantera Olvidada | 345 / 250 | Suelo gris y afloramientos |
| Puesto del Este | 540 / 130 | Laderas abiertas |
| Desguace del Humedal | 475 / −230 | Juncos y agua somera al sur |
| Patio de Raíces | 160 / −350 | Vegetación entre instalaciones |

La red exterior añade aproximadamente 3,34 km de calzadas, con un circuito, cuatro conexiones al complejo original y accesos a los seis sectores. Se reutilizan almacenes, talleres y patios de chatarra sin sus componentes de misión, conservando la escala de puertas y pasillos.

Cada sector tiene tres variantes de arquitectura y materiales recuperables; se activa una por partida. Hay tres recogibles por sector activo (18 en total) y nueve recargas nuevas. Los materiales conservan su brillo de rareza y alimentan el sistema de mejoras existente. No se han añadido misiones nuevas; la flota adicional se describe más adelante.

## Parte fija y parte variable

- Fijo: terreno, biomas, carreteras, recargas, zonas principales y posiciones de los sectores.
- Variable: edificio secundario y selección de materiales de cada sector.
- La semilla y los sectores descubiertos se guardan junto a la partida. Los objetos recogidos mantienen su identificador y no reaparecen al continuar.
- Las partidas anteriores usan la semilla de compatibilidad `68317`; las nuevas reciben una semilla propia.

M muestra el mapa ampliado. Los sectores aparecen numerados hasta descubrirlos y después muestran su nombre. Los bosquetes lejanos se desactivan por grupos con margen de distancia; el terreno, las carreteras, los edificios y las recargas permanecen activos.

## Arte y edición

Se utilizan doce variantes basadas en los árboles jóvenes y copas anchas del exterior original: 751 árboles nuevos, incluidos tres bosques densos. También hay 63 afloramientos con las cinco formas de roca originales, helechos y juncos agrupados en mallas. Los 113 grupos de vegetación se activan por proximidad. Se conserva el terreno original como fuente y se usa un TerrainData nuevo, `Assets/World/MapExpansion/Terreno ampliado 900x850.asset`.

La ampliación comparte la textura facetada y la escala de repetición (24 m) del suelo principal. Los biomas usan variaciones próximas de esa misma textura y una transición de 60 m desde el terreno original. Los arcenes, marcas ocres, concreto erosionado, roca y capa de iluminación se reutilizan del exterior establecido. Las texturas derivadas se importan como PNG comprimidos. `ScrapMapStyleContinuity` aplica este acabado al terminar la herramienta de ampliación; sus cambios son de arte y conservan recorridos, identificadores y recogibles.

Los nuevos objetos están bajo `SCRAP · Mapa ampliado` en `Exterior_Fabrica`. Las variantes se identifican con `ScrapHybridVariant`; no copiar identificadores de recogibles al crear nuevos sectores. El generador de Editor es una herramienta de autoría explícita, no se ejecuta al importar ni al iniciar el juego y rechaza una segunda creación sobre el mapa existente.

La ampliación no convierte el mundo en infinito ni regenera el terreno al cargar. Es una primera distribución híbrida preparada para añadir encuentros y objetivos secundarios después.

## Robots de los sectores nuevos

Hay treinta actores adicionales bajo `07 · Robots de la ampliación`, cinco por sector:

- 18 hostiles: seis exploradores, seis atacantes cuerpo a cuerpo, dos tiradores ligeros, un guardián pesado, un artillero pesado y dos centinelas fijos.
- 12 no hostiles: tres recolectores, tres unidades de mantenimiento, dos transportistas, dos drones reparadores y dos unidades de recarga móvil.

El guardián pesado está en Cantera Olvidada y el artillero pesado en Desguace del Humedal. Los centinelas están en Refugio del Pinar y Patio de Raíces. Se mantienen los daños y recompensas existentes: los ligeros atacan batería y los pesados integridad; cada enemigo conserva un identificador nuevo y único.

Cada sector tiene una patrulla hostil y otra de servicio, separadas a ambos lados del área edificada. Se hornearon seis superficies locales de navegación mediante colisiones físicas, sin reemplazar los NavMesh anteriores. Un volumen común excluye el espacio de las tres variantes del edificio, de modo que la semilla no introduce paredes en las rutas.

`ScrapRobotPopulationZone` activa los actores a 180 m, con 30 m adicionales antes de desactivarlos al alejarse. La navegación permanece cargada; se cambia únicamente el estado del padre de los robots. El estado individual de un enemigo derrotado permanece desactivado. La flota usa los modelos Tripo, rigs, animación, efectos y lógica de combate/servicio existentes.

En una partida aislada se comprobaron las doce rutas completas, movimiento de los 28 agentes móviles en los seis sectores, vinculación al NavMesh y activación local. Los dos centinelas se mantienen inmóviles intencionalmente. Una baja produjo dos recompensas; tanto la baja como las recompensas persistieron después de recargar las cinco escenas. La partida real no se modificó.

## Ambientación adicional

Se añadieron doce conjuntos junto al circuito exterior: tres casetas de inspección, tres talleres auxiliares en ruinas, tres patios con vehículos abandonados y tres almacenes clausurados. Reutilizan la arquitectura, utilería y materiales del exterior principal. Sus solares y accesos de terreno están nivelados; no duplican misiones, luces activas ni identificadores de objetos.

El sotobosque incorpora 3.114 grupos de pasto verde/seco, 411 arbustos y 203 helechos. Se reúnen en 88 mallas distribuidas bajo las celdas de vegetación existentes. No tienen colisiones; cada grupo añade un LOD de recorte a distancia para evitar dibujar plantas pequeñas en todo el horizonte. No se ha medido el rendimiento de una build final.

Las estructuras están en `06 · Estructuras y vegetación adicional`; las plantas aparecen como `Pasto y arbustos adicionales` bajo los bosquetes. Se reservaron las calzadas, los accesos a los seis sectores y las recargas. Los árboles y rocas que coincidían con solares se desplazaron al borde, y las plantas cercanas se ajustaron al relieve nuevo.

## Verificación

Se comprobó en Play la selección por semilla, una sola variante activa por sector, la recolección de materiales y su persistencia tras recargar las cinco escenas. También se probó la lectura del guardado anterior conservando el inventario, el descubrimiento persistente de sectores, los límites del mapa y la activación por distancia. La comprobación de física encontró suelo continuo en las nuevas rutas; no hay identificadores duplicados ni mallas o materiales ausentes en la ampliación.

Las pruebas usaron un directorio de guardado separado bajo `Library/SCRAP_QA`. La partida real se comprobó por hash antes y después. Queda pendiente ajustar recorridos y recompensas con partidas del equipo; no es una medición de rendimiento de una build final.
