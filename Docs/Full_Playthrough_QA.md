# Recorrido de integración — 1 de diciembre de 2026

## Resultado

Se alcanzó `StoryComplete` desde una partida nueva iniciada con Jugar: Taller, Ensamblaje, Reciclaje, Núcleo, ocho registros y exploración libre. Se comprobaron 148 casos únicos de progresión, interacción, combate, recursos, muerte y guardado; la regresión final de navegación aérea también pasó. Se conservan los informes y partidas de prueba en `Library/SCRAP_QA/FullRun`.

El guion utiliza las acciones públicas de juego: diálogos completos, recogida, equipamiento, recarga, empuje físico, controles de terminales y disparos del cañón inicial. No marca los puzzles ni los pasos de historia como completados desde el código de prueba. El recorrido se reanudó desde los guardados obtenidos después de corregir los problemas encontrados.

## Cobertura

| Tramo | Resultado comprobado |
|---|---|
| Inicio | Menú, carga de las cinco escenas, prólogo, partida nueva sin registros y un listener activo. |
| Taller | BRIDA, recarga, recogida/equipamiento/prueba de linterna, empuje de caja sin recuperación automática, apertura de puerta y advertencia. |
| Primera defensa | Cañón recogido y equipado, unidad de misión vencida con disparos, botín recuperado e intento de instalación consumiendo una pieza. |
| Ensamblaje | Prensador vencido, T-03, distribución B+C con A apagado, confirmación y T-04. |
| Reciclaje | Dron vencido, T-05, relés A/B, bombeo y copia de T-06. |
| Núcleo | Custodio vencido, T-07, aislamiento, caja en placa, confirmación de refrigeración, secuencia A/C/B, reinicio y epílogo T-08. |
| Final | Ocho registros, equipo conservado, exploración libre y final almacenado en disco. |
| Integridad | Muerte, pérdida de materiales y conservación del arma equipada; botón Taller y recuperación exacta del inventario. |
| Batería | Muerte y botín persistidos; botón Menú y Continuar desde el estado de fallo. |
| Recarga completa | Final y custodios derrotados conservados, puertas liberadas, botín perdido recuperable, cantidades exactas y sin duplicar recompensas. |

## Correcciones realizadas

1. **Límite de persecución del Prensador.** El volumen de entrada estaba usándose también como límite de persecución, dejando al jugador a 3,17 m de un enemigo con alcance de 3,1 m. El enemigo tenía visión, pero ya no podía acercarse. La persecución usa ahora el margen de dos metros que ya contempla el volumen de navegación, manteniendo el radio de seguridad del agente.
2. **Dron dentro de las pasarelas.** Su ruta terrestre lo llevaba a solapar el cuerpo con la pasarela este. Se creó el tipo `SCRAP Custodio volador` (altura de bake 3,5 m y radio 1,2 m), con navegación exclusiva y una superficie de vuelo a 3 m. Esa superficie existe únicamente en los datos de navegación: no crea un piso visible ni una colisión para el jugador. Las estructuras reales recortan los obstáculos. Se cambió la aparición y se guardaron puntos de movimiento válidos; la consulta de destino usa su tipo de agente y proyecta objetivos terrestres sobre la altura de vuelo.

Se guardaron `Zone03_Reciclaje`, su NavMesh y el tipo de agente del proyecto. Los modelos y las escalas de los robots no se cambiaron. El constructor y el comando de reconstrucción de custodios incorporan los mismos parámetros para conservar la corrección al regenerar navegación.

La regresión final verificó ruta válida hacia un objetivo a nivel del suelo, destino aéreo a 3,06 m y ausencia de solapamientos estáticos en la aparición.

## Recursos y límites de la prueba

Con el cañón inicial, la unidad de misión requirió dos disparos; el Prensador, diez, y el custodio final, quince. El combate final terminó con aproximadamente 37,65 de batería y 75 de integridad. Se utilizaron estaciones reales para recargar entre tramos. El dron se reintentó conservando el daño parcial del guardado, como corresponde al sistema actual.

Los desplazamientos entre puntos de interacción se automatizaron. Las patrullas ajenas a la misión se desactivaron únicamente durante la prueba para aislar las interacciones y los combates de los custodios. Por ello, estos resultados validan la progresión y la recuperación, **no certifican el equilibrio de un recorrido manual por todos los caminos**, los saltos de cada plataforma, ni el rendimiento con toda la población activa. Esa pasada manual continúa pendiente.

Los errores de selección de ángulo del propio guion se distinguieron de fallos del juego: en el Núcleo, los servidores estaban deteniendo correctamente los disparos; se corrigió la automatización para salir de cobertura antes de disparar. No se alteró la colisión de los servidores ni se permitió atravesarlos con proyectiles.

La partida habitual se respaldó antes de empezar y se comprobó por SHA-256 al finalizar. Unity quedó fuera de Play, con inicio desde MainMenu.
