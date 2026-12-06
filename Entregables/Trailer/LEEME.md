# Tráiler SCRAP — 90 segundos

Formato de entrega: MP4, horizontal 16:9, 1920×1080, 30 fps, H.264 con audio AAC estéreo. Los planos de juego se capturaron a 1280×720 y se escalan para el montaje; los rótulos y el cierre se componen a 1080p.

Primera versión sin narrador, con textos en español. No anuncia fecha de lanzamiento ni plataformas. La partida utilizada para las capturas está aislada del guardado del jugador.

## Montaje

| Tiempo | Contenido |
|---|---|
| 00–04 | SCRAP TEAM: emblema ensamblándose |
| 04–10 | Vista del mundo y llamada inicial |
| 10–16 | Módulos y ambiente del Taller |
| 16–22 | Presentación del robot del jugador |
| 22–25 | Energía y decisiones |
| 25–32 | Bosque ampliado |
| 32–38 | Recorrido exterior |
| 38–43 | LUMA |
| 43–46 | Advertencia sobre las unidades hostiles |
| 46–52 | Robot pesado |
| 52–59 | Combate |
| 59–64 | Pulso eléctrico |
| 64–69 | Inventario y equipamiento actuales |
| 69–74 | Núcleo energético |
| 74–80 | Transmisión: «No restablezcas el enlace» |
| 80–90 | Portada de SCRAP y crédito SCRAP TEAM |

## Fuentes

- Capturas nuevas de la versión local de mechanics con esenaries integrado (fcfd7c1). Se usan los modelos y escenarios del proyecto, sin generar escenas de gameplay con IA.
- Arte de cierre: Assets/UI/MainMenu/Art/SCRAP_MenuBackground_LowPoly.png, portada existente del juego.
- Tipografías Barlow del proyecto y emblema SCRAP TEAM reproducido desde la presentación del menú.
- Música: Assets/Resources/ScrapAudio/Score/Menu.mp3.
- Sonidos del banco del juego: Wind.wav, UI/Open.wav, Combat/ShotArc.wav, Combat/pulse.ogg e Immersion/BatteryDischarge.ogg. La banda sonora está montada aparte; no es una grabación continua del audio de la sesión.
- El texto de la transmisión procede de la historia de Workshop.json.
- No se reutilizaron los vídeos de noviembre porque mostraban modelos y escenarios anteriores.

## Archivos de edición

MontarTrailer.ps1 reproduce los rótulos, montaje y mezcla. Las once tomas seleccionadas están incluidas en Tomas/ para poder reeditar el tráiler. El script utiliza los recursos de música, sonidos y fuentes que ya contiene el proyecto y el codificador portátil de Library/TrailerTools. En otro equipo se debe proporcionar un ejecutable FFmpeg compatible en la variable encoder del script. Library/TrailerWork contiene intermedios y pruebas; puede regenerarse y no forma parte de la entrega.

Captura desde Unity mediante su codificador nativo y montaje local con FFmpeg. No se instalaron paquetes de Unity ni se modificaron escenas o scripts del juego para grabar.
