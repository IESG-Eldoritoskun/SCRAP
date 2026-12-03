# Presentación del estudio

Pantalla uGUI integrada en Assets/Scenes/MainMenu.unity. Se mantiene el sistema Canvas/TMP y la paleta del HUD del proyecto, sin paquetes adicionales.

- Emblema geométrico: cuatro piezas entran, giran y se ensamblan alrededor de un núcleo.
- SCRAP TEAM aparece gradualmente, seguido de PRESENTA y una línea de energía.
- Señal sonora discreta reutilizada de ScrapAudio/UI/Open, respetando el volumen maestro. La música del menú espera al final de la presentación.
- Duración aproximada de ocho segundos incluyendo la transición al menú; Espacio, Enter o Escape permiten omitir después de 0,7 segundos. Mando: Start o botón sur.
- Una reproducción por ejecución. Volver al menú no la repite. Cada nueva sesión de Play en el Editor vuelve a mostrarla.
- El nombre se edita en Developer Name del componente ScrapStudioSplash de la raíz SCRAP TEAM - Presentacion del estudio.

Archivos: Assets/UI/MainMenu/ScrapStudioSplash.cs y ScrapStudioMark.cs. Integración en ScrapMainMenu.cs y ScrapInterfaceAudio.cs. No altera la pantalla de carga al pulsar Jugar ni inicia una partida por su cuenta.

Verificación en Play: secuencia natural llega al menú con su fundido terminado; texto sin desbordamientos a 1920×1080; una sola instancia de EventSystem; animación avanza; Espacio la termina sin cargar gameplay; recargar MainMenu en la misma sesión mantiene la presentación inactiva. Compilación correcta. La consola conserva avisos previos de conexión; hubo un timeout de consulta del hilo principal durante esta prueba.

Revisión visual 1: faltaba CanvasRenderer en el emblema y el tema aclaraba el fondo. Revisión 2: CanvasRenderer explícito y fondo RawImage oscuro; captura confirma emblema, nombre, subtítulo y ayuda legibles y alineados. Capturas de revisión y resultados locales en Library/SCRAP_QA/StudioIntro (no versionados). Respaldo previo de escena y scripts en Temp/restore/StudioIntro.

Guías consultadas: create-ui.md, ugui-skill.md, ui-visual-design.md y unity-cli.md del plugin Unity; documentación instalada uGUI: UICanvas.md, script-CanvasScaler.md y UIBasicLayout.md. Implementación con las APIs Canvas/TMP existentes de Unity 6000.6.7f1.
