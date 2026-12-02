# Optimización de rendimiento — 2 diciembre 2026

Primera pasada sobre `mechanics`, partiendo de `92c4e9d`.

## Medición

Unity 6000.6.7f1, Windows, Intel i5-1135G7 / Iris Xe, Game View 1920 × 1080, calidad PC_RPAsset_DC. Sin VSync ni límite de FPS durante la prueba; cuatro vistas fijas, semilla 68317, día, tres segundos de calentamiento y seis de muestreo por vista. Son mediciones cortas dentro del Editor, orientativas, sin garantía de rendimiento en otros equipos.

| Vista | FPS antes | FPS después | p95 antes / después (ms) |
|---|---:|---:|---:|
| Taller | 11,0 | 17,4 | 111,0 / 70,6 |
| Carretera | 19,3 | 29,7 | 65,3 / 40,8 |
| Bosque denso | 22,6 | 34,3 | 54,8 / 36,6 |
| Bosque y robots este | 22,9 | 34,8 | 52,8 / 36,0 |

No se completó una comparación en ejecutable: las dos compilaciones de referencia se cancelaron por su larga compilación de variantes de shaders. Falta medir una build y recorridos prolongados con combate y cambios de horario. El Taller sigue siendo el punto más costoso.

Los tiempos por frame y FrameTiming de la referencia son válidos. Sus contadores ProfilerRecorder no lo son: el primer registro no activaba WrapAroundWhenCapacityReached y retenía una muestra. Se corrigió el instrumento antes de la prueba posterior; no se comparan esos contadores.

## Cambios

- Bosque: matrices de colocación precalculadas, filtrado por especie y distancia, frustum compartido entre celdas. Los árboles próximos fuera de vista conservan su paso de sombras.
- Sotobosque lejano derivado de las mismas mallas: arbusto 608 → 192 triángulos, pasto 90 → 34, helecho 1236 → 162. Conserva dimensiones, posición de raíz y colores; cerca sigue usando el original. El cambio de detalle puede percibirse durante el movimiento.
- Shader del bosque: conversión de color por vértice; el ruido de transparencia de hojas solo se calcula junto a la cámara. Mantiene viento, niebla e iluminación.
- Atlas de sombras del sol y luces adicionales: 8192 → 4096. Se conserva distancia de sombras, cuatro cascadas y calidad de sombras suaves. Puede reducir definición fina de sombras.
- Luces puntuales: hasta cuatro cercanas dentro de 40 m conservan sombras, con transición de 0,3 s, histéresis y resolución media. Todas siguen iluminando; el sol y focos como la linterna conservan su funcionamiento. El presupuesto restaura las propiedades al desactivarse.
- El generador del bosque crea los nuevos LOD al regenerar el mapa; el menú SCRAP/Mapa/Actualizar detalle lejano del sotobosque vuelve a enlazarlos en las escenas abiertas.

## Verificación

- Compilación C# correcta y recorrido de medición posterior sin errores de ejecución.
- 289 celdas, 64.420 plantas y 126 IDs persistentes conservados.
- La escena Exterior solo cambia las referencias de las tres mallas lejanas; no cambia colocaciones, colisiones, ocultación, límites ni objetos jugables.
- Dimensiones de las tres mallas lejanas equivalentes a las originales.
- Revisión visual del bosque en Play; comprobación de lámparas habilitadas de noche. No sustituye un recorrido nocturno completo.
- Guardado de prueba aislado en Library; SHA256 del guardado real idéntico antes y después. Inicio desde MainMenu y ajustes temporales de prueba restaurados.

## Repetir la medición

El instrumento optativo es `Assets/Scripts/Modules/ScrapPerformanceBenchmark.cs`. En una sesión nueva de Play, con inicio de escena temporalmente libre y Frame Timing Stats habilitado, invocar `ScrapPerformanceBenchmark.Run(rutaAbsolutaDeSalida)` desde el evaluador de Unity. Abre las cinco escenas y usa un guardado aislado; rechaza una sesión ya iniciada con guardado real. Restaurar los ajustes de prueba al terminar. Un ejecutable Development admite `-scrapBenchmark rutaAbsolutaDeSalida`; no se activa en una partida normal. Los resultados locales de esta pasada están en Library/SCRAP_QA/Performance/BeforeEditor y AfterEditor.

Referencias de instrumentación: [ProfilerRecorder](https://docs.unity.com/en-us/engine/6000.6/script-reference/unity/profiling/profilerrecorder), [FrameTimingManager](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/frametimingmanager).
