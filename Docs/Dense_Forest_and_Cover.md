# Bosque denso y cobertura vegetal

Pasada de escenario sobre `Exterior_Fabrica`, sin regenerar edificios, descubrimientos ni objetos persistentes.

## Vegetación

- 3.271 árboles adicionales en la ampliación, con pinos, variantes del árbol joven y de copa ancha del exterior y troncos secos.
- 5.745 arbustos; 41.085 matas de pasto y helechos adicionales.
- 956 árboles de fondo sobre un relieve continuo que oculta el corte del Terrain. Sus bases están ajustadas por raycast contra ese mismo relieve.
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

La densidad añade coste gráfico: se comprobó el funcionamiento del instancing y los alcances, pero estas pruebas en Editor no sustituyen un perfil de rendimiento en una build en los equipos del grupo. El límite sigue siendo finito; las pendientes y el bosque de fondo lo integran visualmente con el paisaje.
