# Bosque denso y cobertura vegetal

Pasada de escenario sobre `Exterior_Fabrica`, sin regenerar edificios, descubrimientos ni objetos persistentes.

## Vegetación

- 3.271 árboles adicionales en la ampliación, con pinos, variantes del árbol joven y de copa ancha del exterior y troncos secos.
- 5.745 arbustos; 41.085 matas de pasto y helechos adicionales.
- 956 árboles de fondo sobre una prolongación del suelo al nivel del borde del Terrain. Sus bases están ajustadas por raycast contra el suelo real; la antigua franja elevada se ha eliminado.
- Se respetan la zona principal, carreteras, solares de estructuras, seis puntos de descubrimiento y estaciones de recarga. El nuevo bosque ocupa los claros exteriores de la ampliación.
- Mallas compartidas, instancias GPU, dos niveles de detalle en árboles, alcance menor para sotobosque y activación por las 113 celdas existentes. Viento suave en el shader y atenuación de hojas próximas a la cámara.
- Los troncos usan una malla de colisión estática por celda. Los arbustos permiten movimiento; su cobertura se calcula con huellas propias.

## Ocultación

Agacharse dentro de un arbusto denso oculta al jugador frente a la visión terrestre lejana. El HUD muestra cobertura disponible, ocultación o posición revelada.

- A menos de 5 m el observador puede verlo.
- Un observador situado más de 4,3 m por encima del jugador ve por encima de la vegetación.
- Disparar o usar pulso eléctrico revela durante 3 segundos. Levantarse, desplazarse demasiado rápido o salir de cobertura también elimina la ocultación.
- Conserva memoria, alertas de grupo y proyectiles existentes: entrar en un arbusto no cancela ataques ni borra el último lugar conocido.

## Autoría

`ScrapDenseForestBuilder.Build` es una pasada explícita y rechaza duplicar un bosque existente. Los datos quedan guardados en la escena; no se genera el bosque al iniciar una partida. `RefreshPrototypes` conserva referencias de mallas y `RefitHorizon` reconstruye únicamente la franja de fondo. `Bake` actualiza las seis navegaciones locales conservando sus GUID.

**SCRAP → Mapa → Actualizar modelos del bosque** reconstruye las mallas compartidas desde los prefabs de `VegetacionLowPoly` y genera la malla facetada del pino. Hornea la paleta de cada superficie en los vértices para el shader de instancias. Los árboles distantes usan versiones simplificadas de esos mismos modelos. Las posiciones, colisiones y huellas de cobertura siguen guardadas en la escena.

## Verificación

- Compilación y shader sin errores; sesión Play final sin errores de ejecución nuevos.
- 126 identificadores persistentes antes y después.
- 48 tramos de patrulla local completos después de recalcular navegación.
- Ocultación real al agacharse, detección cercana/aérea y disparo que revela comprobados en Play.
- Ocho muestras del perímetro con colisión continua; 956 árboles del fondo con error vertical de asentado cero.
- Capturas desde carretera y dentro de cobertura en `Library/SCRAP_QA/DenseForest`.
- Pruebas con guardado aislado; SHA-256 de la partida del usuario sin cambios. Inicio desde MainMenu restaurado, editor fuera de Play.

La densidad añade coste gráfico: se comprobó el funcionamiento del instancing y los alcances, pero estas pruebas en Editor no sustituyen un perfil de rendimiento en una build en los equipos del grupo. El límite sigue siendo finito y el bosque de fondo lo integra visualmente con el paisaje.

## Límite explorable y retorno seguro

`ScrapWorldBoundary` se guarda en la raíz del mapa ampliado y usa las dimensiones reales del Terrain. A 25 m del borde muestra un aviso del HUD con cuenta atrás de 5 segundos. Volver hacia el interior cancela el aviso; cruzar el rectángulo devuelve inmediatamente al jugador para que un impulsor o un guardado antiguo no lo deje fuera.

El destino es la última posición de pie y apoyada en suelo, situada como mínimo 55 m dentro del mapa. Se comprueba que tenga espacio libre; si no hay una posición válida en memoria, se busca un punto despejado de carretera a 60 m o más del borde. El robot queda orientado hacia el interior y se cancela el impulso. El retorno no reinicia vida, batería, equipo, botín ni misiones, y guarda la posición corregida.

Comprobación específica: 24 verificaciones en Play sobre los cuatro lados, esquinas, cuenta atrás, pausa, cancelación, destino alternativo y conservación de recursos. 32 muestras del suelo exterior a la misma altura del borde, con 2 cm de solape para evitar parpadeo. Guardado QA aislado y partida real intacta.

La actualización de mallas usa los setters de Mesh y vuelve a subir los datos gráficos: copiar únicamente sus campos serializados podía mantener la silueta elevada anterior en los buffers de la GPU.

## Paisaje no explorable

La franja plana de fondo tiene ahora una segunda capa decorativa: 8.484 árboles, 3.563 arbustos y 1.316 plantas bajas adicionales, repartidos en 160 sectores. Sus raíces quedan fuera del Terrain jugable, como mínimo a 2 m del borde. Se usan las mismas especies, paleta y mallas compartidas del bosque principal, con el detalle lejano de los árboles, sin sombras adicionales y descarte por frustum compartido entre sectores.

Hay 14 grupos de montañas low-poly independientes. El punto más cercano de sus bases queda a 307 m del borde: el terreno próximo al jugador sigue nivelado. Las raíces de la vegetación sobre laderas se ajustan por raycast; el collider usado para esa autoría se elimina al terminar. La decoración nueva no añade colisiones, enemigos, botín ni identificadores persistentes al área jugable.

Verificado en Play desde los lados oeste y este, con comparación visual y lectura de estadísticas en la misma vista. El retorno sigue funcionando y conserva recursos; los 126 identificadores originales permanecen. Prueba con guardado aislado y partida real intacta. Evidencia en `Library/SCRAP_QA/Backdrop`.
