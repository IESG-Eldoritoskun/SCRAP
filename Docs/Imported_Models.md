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

Los contenedores duran durante la partida actual. Volver al menú finaliza esa sesión, igual que el resto del progreso todavía no persistente.
