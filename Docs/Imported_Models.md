# Modelos incorporados a SCRAP

Importación: 18 de noviembre de 2026. Fuente local: C:/Users/etant/Downloads/modelos. Los originales no se modificaron.

## Autoría

- **Mech Drone** — Willy Decarpentrie (https://sketchfab.com/skudgee). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/mech-drone-8d06874aac5246c59edb4adbe3606e0e
- **Utility Robot** — nickheitzman (https://sketchfab.com/nickheitzman). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/utility-robot-efe7b67fc77748949562e51c30795dd8
- **space maintenance robot** — (Andy An)norbyscook (https://sketchfab.com/norbyscook). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/space-maintenance-robot-a612ed4feea14fc390beeb3a47943054
- **Flcl core** — tehsourse (https://sketchfab.com/tehsourse). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/flcl-core-87948bf407d846d4865b100ec80adca0
- **NGI 000 - WP_A_8989** — VIRKM (https://sketchfab.com/VIRKM). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/ngi-000-wp-a-8989-d41013ebd3a6423c82a98a060c04df59
- **Combat Robot** — ILUSHANDRO (https://sketchfab.com/ILUSHANDRO). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/combat-robot-55fe65bbb4074979ac0cb44850df4ddc
- **Robot with Minigun** — Netiks (https://sketchfab.com/Netiks). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/robot-with-minigun-9526018502be401e9e9c6cffaa42dc10

Adaptaciones realizadas: conversión GLB a FBX, extracción y ajuste de texturas a un máximo de 2048 px, conversión de metallic/roughness a metallic/smoothness de URP, escala, origen y prefabs. El dron conserva su toma combinada de animación como clip Generic en bucle. Los robots de servicio sin esqueleto se desplazan con NavMeshAgent y conservan su movimiento sutil de reposo; no tienen un ciclo de caminar articulado.

## Integración

- Exterior_Fabrica: tres drones hostiles. El de la ruta exterior parte de (115, 0) del plano XZ y patrulla entre x=110 y x=127; los otros parten de (168, 118), hacia Ensamblaje, y (145, -150), hacia Reciclaje. Detectan a 13 m (menos al agacharse), persiguen a 2,8 m/s y restan 5 de batería cada 1,5 s a menos de 1,8 m con visión despejada. Sus territorios tienen radios de 22, 20 y 20 m, respectivamente, para no perseguir hasta el inicio. Se detienen durante las interfaces y la carga.
- Asistente del Taller: robot no hostil que patrulla entre (28,5; -7) y (33,5; -8,5) del plano XZ.
- Robot de mantenimiento: no hostil que patrulla entre (58,5; -7) y (63,5; -8,5), y punto de recarga con E. Ambos robots de servicio se detienen a menos de 3,5 m del jugador y durante las interfaces. La estación de recarga se desplaza con su robot.
- Dos servicios adicionales: asistente de mantenimiento cerca de (87, -12) y robot de recarga hacia Ensamblaje, cerca de (115, 95). También realizan recorridos cortos y se detienen para interactuar. Total: cuatro no hostiles y tres hostiles.
- 12 recogibles de mejora: flcl_core para núcleos universales y NGI 000 para el resto de componentes. Conservan indicador, rareza, cantidades y recogida con E. Los nombres se muestran en el HUD al acercarse para evitar textos superpuestos.

## Navegación

NavMeshSurface compartida en SCRAP - Navegación del dron, volumen centrado en (78,2,0), tamaño (114,10,48), geometría de colliders y agente base. Datos: Assets/World/ImportedModels/DroneNavigation.asset. Cubre la patrulla hostil y los dos robots de servicio. Si cambian calles u obstáculos de esta zona, volver a hornear esta superficie.

Las patrullas más lejanas usan dos superficies regionales sin solaparse con la anterior: Ensamblaje, centro (147,2,104), tamaño (94,14,56), datos DroneNavigationNorth.asset; Reciclaje, centro (145,2,-145), tamaño (44,14,52), datos DroneNavigationSouth.asset. Las siete rutas se comprobaron con caminos completos. Los datos de navegación se conservan como binarios en Git.

Los impactos hostiles dañan la batería, sin una barra de vida independiente. Durante 0,8 segundos, la batería cambia a rojo, indica BATERÍA DAÑADA y el mensaje de impacto tiene prioridad sobre los avisos de recogida. El dron recupera su posición en la navegación si se registra antes que la superficie, y ajusta su distancia de parada para poder alcanzar al jugador.

## Manadas y caravanas

Actualización del 19 de noviembre: cada una de las tres patrullas hostiles tiene ahora un líder y dos escoltas (nueve drones). Los dos robots de recarga viajan con dos asistentes cada uno; los asistentes del Taller y del cruce siguen independientes. Total: nueve hostiles y ocho no hostiles.

ScrapRobotGroup coordina una ruta compartida, formación lateral, recuperación de distancia y espera del líder si un miembro queda a más de seis metros. Los hostiles comparten el último avistamiento durante tres segundos e intentan aproximarse por destinos diferentes, respetando su territorio. Cada manada comparte un intervalo mínimo de 1,5 segundos entre impactos de cinco puntos de batería. Las caravanas se detienen completas si el jugador se acerca a menos de 3,5 metros de cualquiera de sus miembros; solo el robot original proporciona la recarga.

Las cinco agrupaciones están bajo SCRAP - Manadas coordinadas en Exterior_Fabrica. Conservan las tres superficies de navegación existentes. Verificado en Play: 17 agentes sobre navegación, caminos completos, avance de las cinco rutas, espera y reanudación de caravanas, alerta compartida y regreso a patrulla al abandonar el territorio.

## Robots individuales adicionales

Se añadieron doce patrullas independientes bajo SCRAP - Robots individuales: ocho asistentes amistosos y cuatro drones hostiles, repartidos entre los alrededores del Taller y las rutas de Ensamblaje y Reciclaje. Cada robot tiene tres puntos de recorrido sobre las superficies existentes. Los drones nuevos tienen territorio de 14 metros; los asistentes esperan al jugador y no añaden estaciones de recarga. Total actual: 29 NPC (13 hostiles y 16 amistosos), además del jugador.

## Enemigos pesados

Dos variantes de la misma familia de mechas, con funciones diferentes. Se prepararon en Blender con once huesos de pesos rígidos, sin deformación orgánica de las placas, y clips originales básicos Idle, Walk y Attack. Fuentes editables: SourceArt/HeavyRobots. Los originales de Descargas permanecen intactos. Texturas URP de hasta 2048 px, suelo de presentación eliminado y tres niveles de detalle por modelo:

- combat_robot: 87.806 / 39.512 / 15.804 triángulos; guardián de 3,5 m, cerca de Reciclaje, origen XZ (130, -145). Marcha a 0,65 m/s y persecución a 1,65 m/s. Golpe a 3,2 m con círculo de aviso durante 1,3 s, daño de 18 a la integridad y recuperación de 2,6 s.
- robot_with_minigun: 94.392 / 42.475 / 16.990 triángulos; artillero de 3,2 m, hacia Ensamblaje, origen XZ (183, 104). Persecución a 1,25 m/s. Fija una línea de tiro durante 1,5 s y dispara tres impactos de 6 de integridad separados por 0,18 s; se pueden esquivar cambiando de posición. Recuperación de 3,2 s. Las paredes bloquean los disparos.

Ambos usan ScrapHeavyRobotEnemy y patrullas independientes de tres puntos, con territorio de 18 m, pausa de combate durante interfaces y animación sin desplazamiento de raíz. Prefabs SCRAP_HeavyGuardian y SCRAP_HeavyGunner, colocados bajo SCRAP - Enemigos pesados en Exterior_Fabrica. Se reutiliza la navegación existente en recorridos abiertos; si se trasladan a pasillos estrechos, revisar el tamaño del agente y hornear una superficie apropiada para su anchura.

Es una primera versión de locomoción y ataques: no incorpora vida, armadura ni un sistema de daño del jugador hacia los enemigos. Total actual: 31 NPC (15 hostiles y 16 amistosos), además del jugador.

No se incluyó walker_robot_422: sigue pendiente de optimización y articulación.

## Integridad del jugador

La integridad estructural comienza en 100 y es independiente de la batería. Agotar cualquiera de las dos barras provoca la muerte del robot. Los dos enemigos pesados dañan integridad; los drones siguen consumiendo batería. El HUD añade una barra segmentada ámbar sobre la batería, icono de escudo y avisos de impacto y estado crítico. No hay regeneración automática ni reparación mediante estaciones de batería.

Al agotarse la integridad o la batería, la pantalla de muerte indica la causa y detiene la partida hasta elegir una opción. Volver al Taller restaura ambas barras, conserva las mejoras instaladas y los módulos equipados y concede tres segundos de protección estructural. El resto del inventario queda en un contenedor en el lugar del fallo. Menú principal finaliza la sesión y carga MainMenu sin escenas de juego superpuestas. Los menús y la carga bloquean el combate, y la barra se oculta al abrir inventario, equipamiento, mapa o ayuda.

Las puertas del encuentro de Ensamblaje vuelven a abrirse al reiniciar si su puzzle todavía no estaba resuelto, para permitir regresar desde el Taller. Los puzzles ya resueltos conservan su estado.

## Botín perdido

ScrapLostLoot conserva piezas sin instalar, núcleos y habilidades sin equipar al morir por integridad o batería. Cada muerte con objetos crea un contenedor independiente con luz tenue pulsante y una marca naranja en el minimapa y mapa M. E recupera todo el contenido a menos de 2,5 m con visión despejada; no se puede recuperar a distancia, a través de paredes ni estando muerto. No se repite la ayuda de adquisición y el contenedor se elimina tras una sola recuperación. Las muertes sin botín no dejan contenedores vacíos. Los anteriores no se borran al volver a morir. Las mejoras instaladas y una unidad de cada módulo equipado permanecen con el robot.

Los contenedores se conservan mediante el guardado, incluso al volver al menú y continuar después.

## Combate mediante módulos y guardado

Se mantienen dos espacios libres para cualquier habilidad. Además de Linterna y Salto asistido, hay Pulso eléctrico, Escudo, Impulsor evasivo, Cañón de chatarra y Rifle de arco. Los cinco módulos nuevos se encuentran en el Taller, en la fila X=6..18, Z=17. Se equipan desde I o Tab y todos se mejoran con el mismo núcleo universal. Q activa el primer espacio; C, el segundo. F y Espacio conservan linterna y salto; Alt activa el impulsor equipado y clic izquierdo dispara el arma equipada. Costes afectados por eficiencia y niveles limitados a cinco.

Balance inicial: pulso 8 de batería, radio 5 m, daño 25 y aturdimiento de drones 3 s, recarga 7 s; escudo 8 de batería, 45 puntos y duración 4 s, recarga 12 s; impulso 5 de batería y 2,7 m en 0,18 s, recarga 3,5 s, colisión mediante CharacterController. El escudo absorbe daño de batería e integridad y el impulso proporciona evasión breve. Los módulos respetan menús, muerte y dos espacios; los enfriamientos impiden activaciones repetidas.

Cyborg Weapon, de Enalrem (CC BY 4.0, https://sketchfab.com/3d-models/cyborg-weapon-8bf111f38ff34ad38068739819fdaf0d), se usa como Cañón de chatarra: 28 de daño, 4 de energía y alcance 30 m. Scifi Gun, de Slav92 (CC BY 4.0, https://sketchfab.com/3d-models/scifi-gun-7d5065a2ee0b44cf97aa560ed3c3b1fa), se usa como Rifle de arco: 10 de daño, 1,5 de energía y alcance 24 m. Texturas de hasta 2048 px, materiales URP y modelos visibles en primera y tercera persona. Se conservaron los originales de Descargas. Es una primera versión funcional sin animaciones específicas de disparo de brazos.

Los drones tienen 45 de integridad; el guardián, 240, y el artillero, 180. El blindaje pesado recibe el 35 % del daño salvo durante la recuperación de su ataque, cuando recibe el total. Los robots amistosos no son dañables. Un dron derrotado deja una pieza; un pesado, tres tiradas con al menos un núcleo y rareza Rara o Épica. La recompensa se recoge con E y se genera una sola vez. Las manadas eligen un líder vivo si el anterior cae.

ScrapSaveSystem guarda automáticamente cada 20 s, al cambiar inventario o equipo, morir, derrotar enemigos, recuperar botín, pausar la aplicación o cerrarla. F5 fuerza el guardado. Formato JSON versionado, escritura temporal y reemplazo con copia .bak. Archivo SCRAP_Save_v1.json en Application.persistentDataPath, separado del repositorio. El menú permite Continuar o Nueva partida con confirmación. Conserva posición, integridad, energía, estadísticas, niveles, dos módulos equipados, tutorial de linterna, puerta del Taller, atajos, puzzle resuelto de Ensamblaje, caja, recogibles, vida y bajas enemigas, y todos los contenedores. Continuar un guardado de muerte devuelve al Taller y conserva el botín en el mundo. Identificadores persistentes explícitos evitan depender de nombres u orden de jerarquía. Si falta un objeto de catálogo, se omite sin bloquear los demás.

Pruebas de integración: absorción de ambos tipos de daño; desplazamiento de 2,7 m y bloqueo ante paredes; pulso, aturdimiento, disparo y recompensa única; cobertura y blindaje; recarga completa tras cerrar Play; copia de respaldo ante JSON corrupto; continuidad de botín tras muerte; confirmación y cancelación de Nueva partida. Las pruebas usan una carpeta propia en visualizations para no tocar las partidas reales. Los objetivos por zona se mantienen pendientes.

## Menú de pausa

Esc abre la pausa durante el juego y vuelve a continuar; en Opciones o la confirmación, Esc vuelve al panel principal. Si hay inventario, mapa o ayuda abiertos, Esc cierra primero ese panel. La pausa congela el tiempo y el audio y bloquea movimiento, habilidades e interacciones. Incluye Continuar, Guardar partida, Opciones (volumen, sensibilidad y pantalla completa) y Volver al menú con confirmación y guardado previo. Las preferencias se comparten con el menú principal. La pantalla de muerte conserva su flujo independiente. Verificado que energía y enemigos no avanzan durante la pausa y que volver al menú restaura tiempo y audio.

## Respuesta visual y sonora de combate

Las ondas del pulso y del escudo se expanden y desvanecen, el escudo gira lentamente, los impactos generan trazos cortos y las bajas una ráfaga mayor. Los disparos tienen trazo que se desvanece y retroceso suave del arma sin mover la cámara. El HUD confirma los impactos. Impulso, salto y aterrizaje incorporan respuesta sonora; pulso, escudo, absorción, armas, impactos y bajas tienen sonidos diferenciados sintetizados localmente (sin recursos externos). Los sonidos respetan volumen general, distancia y pausa. Los efectos no añaden luces ni sombras y están limitados a 48 objetos breves simultáneos. Su tiempo y limpieza siguen la pausa del juego. Se mantienen las animaciones del esqueleto existentes. Pruebas en partida separada: activación y absorción correctas, pausa de 16 efectos y limpieza al reanudar, audio no silencioso con picos inferiores a 0,65, compilación correcta.

## Revisión de paquetes Asset Store y sonidos Kenney

Revisados los paquetes descargados sin importar sus escenas, scripts ni ajustes globales. Las cifras son triángulos de las mallas fuente (sin LOD), contados en Blender o en FBX ASCII:

| Modelo | Triángulos aprox. | Uso propuesto | Preparación pendiente |
|---|---:|---|---|
| Low poly combat drone | 1.362 | Hostil ligero flotante | Material URP y conectar IA existente |
| Robot Scout | 2.372 | Explorador hostil o vigilancia | Material URP y conectar IA |
| Robot Guardian | 2.608 | Guardia hostil | Material URP y conectar IA |
| Robot Invader | 1.490 | Hostil de ataque | Material URP y conectar IA |
| Robot Collector | 3.502 | Robot recolector amistoso | Material URP y movimiento de servicio |
| Scout Rockie | 5.004 | Variante exploradora | Material URP y conectar IA |
| Scout HyperX | 15.144 | Variante avanzada | Material URP y conectar IA |
| Robot Sphere | 42.406 | Unidad rodante que se despliega | Adaptar materiales y conectar clips incluidos; 45 mallas y rig de 10 huesos |
| The Assault Mech | 23.512 | Enemigo pesado | Paquete antiguo; revisar sus Takes de animación y adaptar materiales. No aplicar sus instrucciones de cambiar renderer/AA al proyecto |
| Robot Humanoid lowpoly | 18.806 | Trabajador amistoso | No tiene esqueleto ni clips; preparar rig antes de caminar |
| Engie / Robert | 45.868 / 46.332 | NPCs especiales | Rig presente, sin clips; el autor indica preparar un rig nuevo en Mixamo. Sin LODs |
| Catherine / Paperman | 70.446 / 69.350 | NPCs especiales | Rig presente, sin clips; más costosos, sin LODs |

Ningún robot nuevo se ha colocado en el mapa en esta revisión. Previsualizaciones y datos detallados de auditoría están en la carpeta RobotAssetAudit de visualizations.

Integrados diez sonidos de Kenney Sci-Fi Sounds (CC0) desde Downloads/Sonidos; originales conservados. Destino Assets/Resources/ScrapAudio/Combat. Mapeo: pulse=forceField_002; shield=forceField_000; shieldhit=forceField_003; dash=thrusterFire_002; cannon=laserLarge_000; rifle=laserSmall_001; impact=impactMetal_001; defeat=explosionCrunch_000; jump=thrusterFire_000; landing=impactMetal_002. Se usan en lugar de la síntesis anterior, que queda como respaldo si falta un archivo. Impulso limitado a 0,36 s, salto a 0,2 s y absorción/impacto/aterrizaje a 0,3 s, con entrada y salida suaves. Clips cargados y muestras no silenciosas verificados en Play; licencia incluida junto a los archivos. Los VFX de Asset Store siguen pendientes de integración.

## Integración de NPCs de Asset Store

Integrados exclusivamente los modelos no jugables de Sci fi Drones (Lukas Bobor) y Low poly combat drone (VoodooPlay), adquiridos por el usuario mediante Unity Asset Store. Se importaron solo modelos, texturas, materiales y prefabs necesarios: Scout, Guardian, Invader, Collector y Drone; sin scripts de demostración, escenas ni cambios de configuración del paquete. Materiales convertidos a URP/Lit conservando albedo, normales, metal y emisión. Versiones normalizadas en Assets/World/ImportedModels/Prefabs/Store_*_Visual.prefab.

En Exterior_Fabrica se cambiaron los modelos de 10 de los 13 drones hostiles: 2 Scout, 3 Guardian, 3 Invader y 2 CombatDrone. Se cambiaron 11 de los 16 robots amistosos por Collector, incluidos el asistente del Taller y unidades de las rutas de Ensamblaje y Reciclaje. No se añadieron actores: el total se conserva en 31 (15 hostiles contando los dos pesados existentes, 16 amistosos). Se mantienen rutas, grupos, colisiones, recarga, vida, recompensas e identificadores de guardado. El modelo Guardian de este paquete se comporta como enemigo ligero, distinto del guardián pesado existente.

Se omitieron los modelos humanoides para personaje jugable. Robot Sphere y Assault Mech siguen sin integrarse, pendientes de su preparación específica. Ningún archivo del modelo del jugador fue modificado.

Validación en Play con guardado de prueba independiente: 21/21 agentes modificados sobre NavMesh con rutas completas; movimiento observado; 21/21 renderers con texturas y shader compatible; Guardian entra en ATAQUE y daña batería; baja produce recompensa; Collector no tiene IA hostil. Los 34 identificadores persistentes siguen siendo únicos. Captura del Collector junto al Taller en visualizations/SCRAP-Collector-Integrated.png.

## Pulido del exterior y dos armas adicionales

Se remodelaron las cuatro estaciones de carga exteriores con gabinete biselado, base, panel de energía, rejillas, tornillos, conector y manguera. Las seis señales reciben placa biselada, perfiles, remaches y soportes; los cuatro letreros de estación usan una placa más baja para despejar el terminal. Se preservan destinos, distancias y los puntos de recarga. Los recogibles anteriores no se alteraron. Geometría decorativa agrupada por material para reducir llamadas de dibujo. Recursos reutilizables en Assets/World/ExteriorPolish.

El disparo incorpora retroceso con recuperación amortiguada, destello corto en una boca definida por arma y alineación con la cámara en tercera persona. El punto de mira elige el destino, pero un segundo trazado desde la boca impide atravesar cobertura. Es animación del arma; no se añadieron clips de brazos al esqueleto.

Dos habilidades añadidas al final del enum para conservar las partidas existentes:
- Emisor de energía (EnergyGun): 42 de daño, 6 de batería, 0,9 s entre tiros, alcance 35 m. Recogible en Ensamblaje, posición (181; 0,65; 91).
- Carabina láser (LaserCarbine): 7 de daño, 1 de batería, 0,15 s entre tiros, alcance 22 m. Recogible en Reciclaje, posición (169; 0,65; -151).

Se mantiene el límite de dos módulos equipados y las mejoras con núcleo universal. Catálogo de 34 entradas, interfaz y ayuda adaptadas a nueve habilidades. Los guardados con siete niveles restauran los anteriores y asignan nivel 1 a las habilidades nuevas. Cada recogible nuevo tiene un identificador persistente único.

Atribución de los modelos originales descargados por el usuario, ambos CC BY 4.0, convertidos y adaptados a Unity URP con texturas de hasta 2048 px:
- Energy gun — DailyArt (https://sketchfab.com/D.art), https://sketchfab.com/3d-models/energy-gun-739f663205ec4635a93293a3427246f8
- Laser Gun — Delincoter (https://sketchfab.com/Delincoter), https://sketchfab.com/3d-models/laser-gun-40d21fa900cc42ee9393e4459e1d4e60
Licencia: https://creativecommons.org/licenses/by/4.0/

Validación: compilación correcta; daño del emisor 42, cadencia, remate con carabina, bloqueo por pared y guardado de ambas habilidades verificados en una partida de prueba separada. Recarga funcional comprobada (energía 80 a 95,8). Comprobadas la asociación del arma a la cámara en primera persona y la alineación en tercera persona (producto escalar 1). Escenas guardadas y todos los identificadores persistentes únicos. Informe WeaponPolishTest.json y capturas en la carpeta de visualizations de esta sesión.

Revisión acotada del acabado: forma de estaciones/señales 4/5 — carcasas y soportes definidos en la paleta existente; respuesta del disparo 4/5 — recuperación y destello diferenciados. La postura procedural de brazos se añadió posteriormente, como se describe a continuación.
## Postura de combate y brazos del jugador

ScrapWeaponPose aplica una solución de dos huesos a los brazos después del Animator, conservando los clips existentes de piernas, salto y agachado. La mano derecha sigue el agarre de cada arma y la izquierda sostiene el cuerpo o el guardamanos, con cierre de dedos y transición al retirar el arma. Mientras hay arma equipada, el robot conserva la orientación del apuntado al desplazarse. No se sustituyen ni reexportan las animaciones Mixamo.

Los cuatro prefabs de arma tienen RightGrip y LeftGrip. ScrapCombatAbilities calcula una posición común para arma y manos, limita la posición al alcance de los dos brazos y aplica el retroceso a ambos. Esto conserva el agarre al mirar muy arriba o abajo. Clic derecho mantenido eleva y centra la postura para apuntar, sin añadir zoom ni cambiar el daño. Clic izquierdo dispara; Q y C mantienen sus funciones anteriores. HUD y ayuda muestran el nuevo control.

En primera persona se renderiza únicamente una malla de brazos del robot original: SCRAP_FirstPersonArms.asset, 6.072 vértices frente a los 34.246 de la malla completa. Comparte huesos y materiales con el jugador. La malla completa sigue usándose en tercera persona; no se duplican brazos en esa vista ni en el retrato del inventario. No se añaden colliders. La postura y los dedos se conservan durante la pausa sin acumular rotaciones.

Verificación en Play con partida separada WeaponPose-QA: cuatro armas por dos vistas, ambas manos alineadas a los agarres; apuntado real con el botón derecho; disparo con movimiento de la muñeca de aproximadamente 1,5 cm y recuperación; mirada a ±65 grados; agacharse y levantarse; pausa estable; retorno a animación normal al retirar el arma; retrato idle sin brazos duplicados. Informes WeaponPoseTests.json y WeaponLocomotionTests.json en la carpeta de visualizations. Compilación sin errores. Los assets y scripts de verificación se mantienen fuera del proyecto.

## Respuesta de combate, ambiente y camuflaje óptico

Impactos metálicos con chispas cálidas, impactos de superficie compactos, descarga al neutralizar enemigos, sonidos de impacto espacializados y reacción breve de cámara. El HUD distingue daño, blindaje y neutralización. Los efectos cortos reutilizan 48 instancias; los impactos usan tres bancos de cuatro instancias. Polvo local suave, bruma exterior excluida de los cuatro interiores y respiraderos intermitentes con motor cercano en las cuatro estaciones exteriores.

Nuevo módulo raro Camuflaje óptico, recuperable junto al acceso a Reciclaje en (174; 0,65; -151). Ocupa uno de los dos espacios; Q/C según espacio. Nivel 1: 10 de batería antes de eficiencia, 6 s activo, 18 s de recarga. Núcleos universales: +1 s por nivel y la reducción de recarga habitual. Un disparo válido rompe el efecto; retirarlo o morir también. Drones y pesados no adquieren contacto visual durante su uso, aunque buscan la última posición conocida y los ataques ya lanzados pueden dañar. No es invulnerabilidad. Materiales del cuerpo, brazos y arma vuelven a los originales al terminar. Compatible con guardados anteriores; equipo y nivel se guardan, la activación temporal no.

Recursos seleccionados de los paquetes descargados por el usuario: Particle Pack | Starter Assets (Unity Technologies), Free Stylized Impacts and Explosions URP (Captivest Games), FREE Cinematic Weather VFX Bundle (Lotus Studio Pvt Ltd), máscara de ruido de Invisible VFX HDRP (Vefects). Materiales y emisores derivados en Assets/World/Effects. El efecto HDRP se adapta con un shader propio de transparencia y contornos para URP; no se importa HDRP ni se cambia el renderizador del proyecto. Motor StationHum: engineCircular_000.ogg de Kenney Sci-Fi Sounds, CC0.

Validación en partida separada LiveEffects-QA: coste 10, duración 6, recarga 18, bloqueo de reactivación, disparo revela, compatibilidad de nueve niveles, guardado de dos módulos, detección visible/invisible tanto de dron como pesado, daño recibido durante camuflaje y restauración de materiales al retirar. Cinco reactivaciones no aumentan materiales; diez disparos no aumentan sistemas de partículas ni instancias de respuesta. Efectos importados probados con partículas activas y shaders compatibles; eliminada la geometría de demostración. Capturas de camuflaje en cuerpo/arma y efectos en la carpeta de revisión.

## Rareza y modelos en inventario/equipamiento

Paleta común para el catálogo: común gris claro, poco común verde, rara azul, épica morada y legendaria dorada. Cada casilla conserva el borde de su rareza incluso seleccionada; franja y etiqueta refuerzan la identificación y el acento turquesa indica la selección. Las dos ranuras y las diez tarjetas de módulos muestran miniaturas obtenidas del modelo 3D real, igual que el inventario y su vista ampliada. No cambia estadísticas, rarezas asignadas ni las reglas de instalación.

Se reutiliza una textura por modelo compartido. Se ajustaron tamaños y textos de las tarjetas, el nombre largo de camuflaje y el refresco de Canvas después del renderizado de una nueva miniatura. Validación visual y de datos con los 35 objetos en una partida de prueba RarityModels-QA.

## Vegetación low-poly y presentación sonora

Se integran recursos seleccionados de los paquetes descargados por el equipo, sin importar escenas de demostración ni cambiar el renderizador. Assets/World/LowPolyNature contiene tres variantes derivadas de Cartoon low poly tree (create smth): árbol frondoso, árbol seco y conífera. Atlas derivado con follaje verde hoja y madera mate; se preservan los originales. Ocho bosquetes exteriores, 24 árboles y 24 568 vértices de malla en total, con troncos sólidos, obstáculos de navegación, descarte a distancia y viento suave cercano. No se cambia la distribución de las zonas.

Música nueva en Resources/ScrapAudio/Score, reproducida por streaming estéreo Vorbis a 32 kHz, con precarga desactivada:
- Menú: Into The Fray, Armazi Sounds.
- Taller: Safehouse1, FREE Sci-Fi Horror Music, Tom Feldmann.
- Exterior: Atmosphere15, del mismo paquete.
- Reciclaje: Atmosphere20, del mismo paquete.
- Ensamblaje: MiragePort_LOOP, Industrial Sci-Fi Vol.I, Riccardo GamesSounds.
- Núcleo: Underground's_junction_LOOP, del mismo paquete.

La música del menú se desvanece al iniciar la carga; la campaña cruza las cinco pistas por ubicación y reduce el nivel al recibir daño. Se mantienen el control de volumen general, el silencio al perder el foco y la pausa. No se reproduce una pista de combate encima de los temas de exploración.

Force Field - Sci-Fi Collection (Alpine Audio): sonidos de despliegue, impacto y rotura aplicados a escudo y barrera. De estos transitorios se derivan seis sonidos breves de interfaz (foco, confirmar, volver, abrir, éxito y fallo), mono PCM, con filtro, fundidos y pico máximo 0,55. Una instancia persistente con tres voces evita acumular AudioSources; los sonidos de interfaz siguen disponibles durante la pausa y respetan el volumen general. Se conectan a botones, deslizadores, toggles, inventario, equipamiento, mapa, pausa e instalaciones.

Selección de estilo: se mantienen URP y los perfiles de color existentes. No se añaden los efectos globales de Amplify Bloom ni los shaders HDRP; no hacen falta para conseguir el acabado low-poly acordado. Los iconos 3D del paquete de interfaces no sustituyen los modelos reales de los objetos del inventario.

Validación: compilación completada; las cinco ubicaciones reproducen la pista esperada al terminar el fundido (nivel 0,091), y la música del menú llega a cero en campaña. MusicGain=0 silencia las cinco fuentes. Comprobados los seis transitorios de interfaz (45 a 210 ms, pico 0,55), prioridad de confirmación sobre foco, banco fijo de tres voces y reproducción con AudioListener.pause=true. Escudo probado: despliegue, impacto y rotura usan los clips importados. Vegetación: 24 instancias, tres siluetas, materiales URP válidos y vista final revisada; la copa cúbica se sustituyó por follaje redondeado. Pruebas en carpeta separada StyleAudio-QA, sin modificar el guardado de campaña con los datos de prueba.
