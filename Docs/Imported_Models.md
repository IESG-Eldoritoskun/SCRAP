# Modelos incorporados a SCRAP

Importación: 18 de noviembre de 2026. Fuente local: C:/Users/etant/Downloads/modelos. Los originales no se modificaron.

## Autoría

- **Mech Drone** — Willy Decarpentrie (https://sketchfab.com/skudgee). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/mech-drone-8d06874aac5246c59edb4adbe3606e0e
- **Utility Robot** — nickheitzman (https://sketchfab.com/nickheitzman). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/utility-robot-efe7b67fc77748949562e51c30795dd8
- **space maintenance robot** — (Andy An)norbyscook (https://sketchfab.com/norbyscook). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/space-maintenance-robot-a612ed4feea14fc390beeb3a47943054
- **Flcl core** — tehsourse (https://sketchfab.com/tehsourse). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/flcl-core-87948bf407d846d4865b100ec80adca0
- **NGI 000 - WP_A_8989** — VIRKM (https://sketchfab.com/VIRKM). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/ngi-000-wp-a-8989-d41013ebd3a6423c82a98a060c04df59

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

No se incluyeron walker_robot_422 ni los otros robots que requieren optimización o animación adicional.
