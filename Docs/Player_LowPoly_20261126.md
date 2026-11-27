# Robot low-poly del jugador

Se integró el robot creado por el equipo en Tripo y riggeado en Mixamo, descargado en `Downloads/NewAnima` el 26 de noviembre de 2026.

- El modelo y la animación Walking proceden de `SUBIR A MIXAMO@Walking.fbx`.
- Animaciones nuevas: Breathing Idle, Idle, Running, Standard Run, Run To Stop, Taking Item, Standing To Crouched, Crouching Idle, Crouched Walking y Crouched To Standing.
- Standard Run queda disponible como alternativa. Running mantiene el estado de carrera actual.
- Idle reemplaza las animaciones secundarias Happy Idle y Dwarf Idle. Se conservan sus nombres de estado para mantener compatibilidad.
- Jump In Place permanece del robot anterior, con retargeting Humanoid, porque no se proporcionó un salto nuevo.
- Todos los FBX nuevos tienen avatar Humanoid válido, escala de importación 100 para compensar el tamaño de exportación de Mixamo y movimiento de raíz desactivado. El controlador de personaje conserva el control del desplazamiento.
- Los bucles se aplican a reposo, caminar, correr y locomoción agachada. Las transiciones y recogida no se repiten.
- Material URP Lit con la textura de color del robot; superficies mate y desgaste localizado.
- El prefab SCRAP_Robot_Mixamo conserva su ruta y GUID para actualizar las referencias existentes. Se reemplazaron su malla, huesos y avatar. Los modelos anteriores siguen disponibles como respaldo.
- Se generó una superficie de brazos de primera persona a partir de la nueva malla y sus pesos: 2.617 triángulos. Cuerpo en capa 2 y brazos en capa 9, conforme al controlador de cámara existente.
- Se actualizaron las referencias del Taller y Dev_CombatLab. El retrato de equipamiento clona el nuevo modelo y reproduce Breathing Idle.

Validación: importación de 11 rigs Humanoid válidos; estados de movimiento, agachado, salto y recogida con geometría finita; rifle equipado y disparo correcto con brazos de primera persona; retrato de equipamiento con avatar nuevo y textura de 640 px de ancho. Las pruebas de partida usaron una ruta de guardado aislada y después se restauró la configuración normal.

## Corrección de animaciones y deformaciones

Las animaciones sin malla ahora comparten el avatar del modelo principal, en lugar de generar referencias independientes. Se desactivaron el estiramiento y la distribución automática de torsión de brazos y piernas en el avatar del robot.

El controlador usa copias ajustadas en `Assets/Characters/SCRAP/LowPoly/Animations/Robot`: se moderan las flexiones del torso, los giros laterales, los hombros y la torsión de piernas y pies. Se mantienen los tiempos, los bucles y el desplazamiento originales. Los dedos mantienen una postura relajada estable y los dedos de los pies dejan de flexionarse durante la locomoción. Los FBX descargados se conservan.

ScrapWeaponPose restaura la pose animada antes de cada evaluación del Animator para evitar acumular correcciones procedurales en huesos no escritos por un clip. El cierre adicional de los dedos al sujetar armas es más suave. Una prueba de 120 evaluaciones con el rifle equipado registró 0 grados de deriva del dedo comprobado; disparo y brazos de primera persona siguieron funcionando.

Se compararon renders aislados de las poses antes y después. Se descartaron los experimentos de rigidización de pesos porque empeoraban las uniones; la malla conserva los pesos originales de Mixamo. Los artefactos de diagnóstico y el guardado de prueba están fuera de Assets y no forman parte del juego.

### Vaivén al caminar y correr

Se redujo la oscilación de RootT.y de Walking al 35 % y de Running/Standard Run al 45 %, conservando la altura media y los tiempos del ciclo. La corrección visual al suelo usa SmoothDamp de 0,18 segundos para evitar perseguir cada elevación de los pies. La comparación de los ciclos con el algoritmo de ajuste sobre un suelo plano redujo el recorrido vertical aproximado de 9,7 a 4,1 cm al caminar y de 15 a 6,4 cm al correr. Son medidas de la simulación del ciclo, no de una ruta completa sobre el terreno.
