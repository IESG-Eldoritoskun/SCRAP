# Familia de robots Tripo

Se sustituyeron los 31 actores hostiles y de servicio de `Exterior_Fabrica` por los once diseños entregados en `Downloads/new_models`. El jugador conserva su modelo. Los FBX descargados y los modelos anteriores se conservan; las correcciones usan mallas derivadas dentro de `Assets/Characters/Enemies/Tripo`.

| Carpeta / diseño | Unidades | Función | Identificador de la fuente Tripo |
| --- | ---: | --- | --- |
| Scout | 5 | Explorador hostil volador | db8f9b95-95b6-42db-a07e-9642e0e5c08e |
| Attacker | 5 | Ataque cuerpo a cuerpo, batería | 1177f5f1-1398-4b3c-b86c-01bf8fa40a31 |
| Gunner | 2 | Cañón ligero, batería | 698505d9-d5fb-4c2b-ac79-fb6246c97ef8 |
| HeavyGuardian | 1 | Golpe pesado, integridad | 1384c669-c420-4d30-bba4-58f92440e9f2 |
| HeavyGunner | 1 | Minigun pesada, integridad | 628a1da7-a2c3-4f1a-b316-d4b834b63b62 |
| Sentinel | 1 | Centinela fijo, detección y alerta | 20e3b4db-c19f-4b5a-8593-d03cfb2d0eba |
| Collector | 6 | Recolector no hostil | 0958dd34-bd3d-4445-85b0-d634be5f6440 |
| Maintenance | 3 | Mantenimiento no hostil | 46db2d84-ce7d-435c-af17-31481d580e8f |
| Charger | 2 | Recarga móvil no hostil | b1ca3a16-e479-42f1-919a-a4a848ce2a69 |
| Transporter | 2 | Transporte cuadrúpedo no hostil | e92dd2fb-f355-45c5-a021-0e29e0872264 |
| RepairDrone | 3 | Dron reparador no hostil | a0d641bb-a973-411e-8b94-222faacede41 |

Cada carpeta contiene el prefab `SCRAP_{diseño}`, materiales URP mates, texturas limitadas a 2K y geometría derivada. Las señales luminosas usan una máscara separada para evitar iluminar toda la carrocería. Los renderers usan la capa de iluminación exterior (máscara 2).

## Rig y movimiento

Los siete humanoides usan su propio avatar Humanoid válido y controladores que mezclan Idle, Walking y Running existentes. No se modificaron los clips del jugador. NavMeshAgent controla el desplazamiento, sin root motion. Los pesados usan cadencias más lentas.

Se corrigieron pesos en piezas mecánicas: herramientas y cañones se vinculan al antebrazo, pinzas/puños rígidos a la mano y dedos de los pies al pie; se redujo la deformación de las mochilas. `ScrapRobotVisualMotion` suaviza velocidad, inclinación y apuntado, añade apoyo de pies mediante IK y corrige la altura visual usando la suela de la malla. El atacante conserva su golpe anticipado, con comprobación de alcance y un único impacto; las poses respetan la pausa.

El transportista está dividido en cuerpo y cuatro cadenas de tres piezas, con pivotes derivados de sus articulaciones y marcha diagonal mediante IK. Los voladores usan suspensión suave y rotores; el centinela gira su sensor y alerta a los enemigos cercanos. Los brazos de los tiradores orientan la boca real del arma hacia el objetivo. La minigun mantiene su conjunto rígido: no se aplica giro independiente a los cañones porque la segmentación automática cortaba triángulos compartidos. Ese detalle requiere separar y cerrar la geometría antes de animarlo.

## Comportamiento y compatibilidad

Se conservaron rutas, grupos, posiciones, los 15 identificadores persistentes de enemigos y las dos estaciones móviles de recarga. Los tiradores ligeros drenan batería; los pesados dañan integridad y mantienen reducción de daño por armadura. El centinela es intencionalmente fijo. Los originales antiguos siguen disponibles como respaldo, pero los actores de la escena usan la familia Tripo.

## Validación

- Compilación sin errores.
- Revisión de los 31 actores, referencias, materiales, avatares y estaciones de recarga.
- Muestreo de tres poses por cada humanoide: transformaciones finitas y cambios de pose presentes.
- Revisión visual de locomoción, apoyo, marcha del transportista y apuntado de ambos tiradores.
- Pruebas de daño ligero a batería, daño pesado a integridad y clasificación de armadura.
- Ataque cuerpo a cuerpo anticipado, daño único y esquiva por distancia.
- Activación de las dos estaciones móviles de recarga.
- Pruebas bajo `Temp/QA_RobotFleet_20261129`, separadas de la partida del usuario.

Las fuentes tienen aproximadamente entre 10.000 y 49.000 triángulos por diseño. El estilo visual es low-poly, pero la geometría generada aún admite una optimización posterior para equipos modestos. No se ejecutó la optimización opcional que reescribía mallas; la revisión automática la rechazó por riesgo de pérdida de geometría o referencias.

## Revisión de proporciones y locomoción (2026-12-01)

Se normalizaron los 62 robots presentes en las escenas y los once prefabs. Alturas de referencia: atacante 1,70 m; tirador 1,85 m; recolector 1,55 m; mantenimiento y recarga 1,70 m; guardián pesado 2,80 m; artillero pesado 3,00 m; centinela 1,80 m; transportista 1,35 m. Los dos drones conservan cuerpos compactos con una envergadura de 1,20 m. Estas medidas corresponden a la geometría en reposo, no a la altura instantánea de una pose.

El frente real del transportista era -X: se corrigió su orientación visual 90 grados para que avance hacia +Z del agente. La marcha diagonal usa distancia recorrida, apoyo de suelas e inclinación sobre el terreno. Los humanoides ajustan la velocidad de su estado Locomotion al desplazamiento y a su estatura mediante LocomotionRate; los estados de ataque conservan su temporización. Colisiones y rótulos acompañan las nuevas dimensiones.

La primera prueba aislada recorrió seis sectores: los 28 actores móviles avanzaron sobre NavMesh y se verificó la orientación de los cuerpos. El centinela sigue siendo fijo por diseño. Después se añadió una corrección adicional de altura e inclinación del transportista sobre pendientes; compila correctamente, pero su segunda comprobación en Play quedó limitada por respuestas intermitentes del editor. Revisar visualmente ese último ajuste en pendientes durante la siguiente sesión. Informes y respaldos: Library/SCRAP_QA/RobotMotionAudit. Se restauró el arranque MainMenu y se comprobó que el archivo de partida del usuario conserva su hash.
