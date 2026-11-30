# Robots NPC: adaptación low-poly

Se adaptaron las diez familias de robots hostiles y de servicio del mapa. Los FBX originales, sus licencias y texturas se conservan. El robot del jugador no cambia.

Las mallas derivadas están en `Assets/World/LowPolyRobots/Meshes`. Se simplifican mediante agrupación espacial de vértices, conservando exactamente las influencias de huesos al agrupar. Las caras tienen normales planas y colores limitados a la paleta del juego: azul grisáceo, marfil, lavanda, óxido y detalles oscuros. Los materiales son mates y responden al sol y luces adicionales de URP. Las pequeñas geometrías transparentes de propulsores se conservan.

Se mantienen las jerarquías, huesos, bindposes, animadores, LOD, colisiones y scripts de comportamiento. Los materiales Service y Hostile permiten separar el color de las señales luminosas. La forma del robot continúa siendo la principal referencia para identificar su función.

## Geometría

| Modelo / nivel | Triángulos originales | Derivados |
| --- | ---: | ---: |
| Pesado combate LOD0 | 87.806 | 28.778 |
| Pesado artillero LOD0 | 94.392 | 30.616 |
| Dron mecánico | 9.011 | 2.521 |
| Mantenimiento | 53.904 | 24.232 |
| Scout | 2.372 | 1.506 |
| Guardian | 2.608 | 1.670 |
| Invader | 1.490 | 915 |
| Collector | 3.502 | 2.243 |
| Dron de combate | 1.362 | 1.154 |
| Utilitario, dos piezas | 5.292 | 3.288 |

También se adaptan los LOD1 y LOD2 de ambos pesados. Las caras planas duplican vértices en las aristas; la reducción indicada corresponde a triángulos y no a vértices.

## Validación

Quince mallas derivadas, 31 actores y 39 renderizadores adaptados en las escenas cargadas. Se verificaron normales unitarias, posiciones finitas, pesos normalizados, correspondencia de huesos y shader compatible sin errores de compilación. Se revisó una composición de los diez modelos en una escena temporal independiente. Los ajustes de lectura de los importadores FBX se restauraron a sus valores originales.

Esta adaptación conserva las siluetas existentes. Un rediseño completo con proporciones nuevas requeriría modelado artístico adicional; no forma parte de esta conversión.
