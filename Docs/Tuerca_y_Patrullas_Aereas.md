# Tuerca y patrullas aéreas

## Población añadida

Se conservan los robots anteriores y se añaden 39 unidades en Exterior_Fabrica:

- 14 exploradores hostiles, repartidos en cuatro patrullas de 3, 3, 4 y 4.
- 7 drones reparadores no hostiles, en dos patrullas de 4 y 3.
- 18 recolectores Tuerca no hostiles, en seis grupos de tres.

El mapa completo queda con 38 voladores: 26 exploradores (incluido el jefe de Reciclaje) y 12 reparadores. La flota total registrada pasa de 65 a 104 robots.

## Dónde encontrarlos

| Lugar | Patrulla aérea nueva | Tuercas |
|---|---|---:|
| Exterior del Taller, cerca de x=63, z=9 | — | 3 |
| Refugio del Pinar | 3 hostiles | 3 |
| Depósito del Norte | 4 reparadores | 3 |
| Cantera Olvidada | 3 hostiles | 3 |
| Puesto del Este | 4 hostiles | — |
| Desguace del Humedal | 3 reparadores | 3 |
| Patio de Raíces | 4 hostiles | 3 |

Las coordenadas de referencia son aproximadas; cada grupo recorre un circuito.

## Tuerca

Modelo suministrado en Downloads/new_robot, importado con sus texturas. La altura de la malla en reposo es de 0,45 m; el contacto con el suelo deja un pequeño margen de 1,2 cm. Tiene 35 puntos de integridad.

El FBX no incluía esqueleto. Se creó una articulación mecánica de cuatro patas y pinza, con locomoción procedural, apoyos adaptados al suelo y una cadencia acorde con su velocidad de 0,6 m/s. El sensor cian usa emisión localizada. Las texturas se limitan a 1024 para este personaje pequeño.

No ataca. Usa las consecuencias ya implementadas para los no hostiles: su grupo pierde la confianza al recibir daño, huye y los miembros destruidos no reaparecen. No se añaden todavía funciones de intercambio o búsqueda de recursos.

## Navegación y guardado

Se reutiliza la navegación existente, con circuitos independientes validados antes de colocarlos. Los voladores conservan el vuelo bajo y la navegación sobre el terreno del sistema actual; no realizan vuelo libre tridimensional.

Los grupos nuevos pueden seguir la posición navegable del líder cuando el desplazamiento lateral de su formación cae fuera de una ruta accesible. Esta opción queda desactivada para las manadas anteriores.

La simulación de cada grupo se activa por proximidad (180 m, con margen de salida de 30 m). Cada robot nuevo tiene un identificador permanente para guardar su estado sin alterar los identificadores anteriores. Los nuevos hostiles respetan el respawn de diez minutos; los reparadores y Tuercas destruidos no reaparecen.

## Verificación

Los scripts de comprobación están en Tools/QA/TuercaFleet y utilizan exclusivamente Library/SCRAP_QA/TuercaFleet/Save. No deben ejecutarse sobre una sesión real. Preparar desde el menú principal en Play, esperar a que termine la carga y ejecutar VerifyFleetRuntime.cs; el resultado se escribe al terminar el recorrido de todos los grupos, no inmediatamente al lanzar la corrutina.

La copia anterior de Exterior_Fabrica y el diff previo a esta tarea están en Library/SCRAP_QA/TuercaFleet/Before. Se conservaron todos los objetos anteriores de la escena.

Resultado final: 13 comprobaciones de autoría y 46 de partida superadas, con desplazamiento medido en cada miembro de los doce grupos, animación de patas, geometría estable y persistencia de las 39 unidades nuevas. La partida real conserva el hash previo a la tarea; todas las escrituras de prueba quedaron en la carpeta aislada. Unity compila sin errores. Una consulta diagnóstica intermedia produjo doce mensajes de NavMesh al leer agentes inactivos; pertenecen al evaluador de pruebas, no a los scripts del juego, y no se reprodujeron en la validación final. No se borró la consola.

Se consultaron las guías using-unity, unity-cli (common-workflows y playmode-verification-loop), initialize-ai-navigation y la documentación local NavAgentPatrol y MixingComponents del paquete de navegación instalado.
