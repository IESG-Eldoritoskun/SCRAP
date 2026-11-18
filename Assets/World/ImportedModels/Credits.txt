# Modelos incorporados a SCRAP

Importación: 18 de noviembre de 2026. Fuente local: C:/Users/etant/Downloads/modelos. Los originales no se modificaron.

## Autoría

- **Mech Drone** — Willy Decarpentrie (https://sketchfab.com/skudgee). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/mech-drone-8d06874aac5246c59edb4adbe3606e0e
- **Utility Robot** — nickheitzman (https://sketchfab.com/nickheitzman). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/utility-robot-efe7b67fc77748949562e51c30795dd8
- **space maintenance robot** — (Andy An)norbyscook (https://sketchfab.com/norbyscook). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/space-maintenance-robot-a612ed4feea14fc390beeb3a47943054
- **Flcl core** — tehsourse (https://sketchfab.com/tehsourse). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/flcl-core-87948bf407d846d4865b100ec80adca0
- **NGI 000 - WP_A_8989** — VIRKM (https://sketchfab.com/VIRKM). CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/). Fuente: https://sketchfab.com/3d-models/ngi-000-wp-a-8989-d41013ebd3a6423c82a98a060c04df59

Adaptaciones realizadas: conversión GLB a FBX, extracción y ajuste de texturas a un máximo de 2048 px, conversión de metallic/roughness a metallic/smoothness de URP, escala, origen y prefabs. El dron conserva su toma combinada de animación como clip Generic en bucle. Los robots sin esqueleto permanecen estacionarios con movimiento sutil de reposo; no se les ha añadido locomoción.

## Integración

- Exterior_Fabrica: un dron patrulla tres puntos entre x=80 y x=100. Detecta a 13 m (menos al agacharse), persigue a 2,8 m/s y resta 5 de batería cada 1,5 s a menos de 1,8 m con visión despejada. Pierde la persecución y regresa a su ruta si el jugador se aleja o se oculta. Tiene territorio limitado y se detiene durante las interfaces y la carga.
- Asistente del Taller: robot no hostil junto a la salida, en (31, -7) del plano XZ.
- Robot de mantenimiento: no hostil y punto de recarga con E en (61, -7). Aparece como recarga en el mapa existente.
- 12 recogibles de mejora: flcl_core para núcleos universales y NGI 000 para el resto de componentes. Conservan indicador, rareza, cantidades y recogida con E. Los nombres se muestran en el HUD al acercarse para evitar textos superpuestos.

## Navegación

NavMeshSurface regional en SCRAP - Navegación del dron, volumen centrado en (96,2,0), tamaño (76,10,48), geometría de colliders y agente base. Datos: Assets/World/ImportedModels/DroneNavigation.asset. Se verificaron rutas completas entre los tres puntos. Si cambian calles u obstáculos de esta zona, volver a hornear esta superficie.

No se incluyeron walker_robot_422 ni los otros robots que requieren optimización o animación adicional.
