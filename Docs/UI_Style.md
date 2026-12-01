# Interfaz low-poly de SCRAP

Tema compartido en ScrapUiTheme: paneles pizarra #202D3E, superficies #2D3E52, bordes #60758A, texto marfil #F0EADC y secundario #AFBFC9. Verde hoja #A7CE7D para selección y energía; turquesa #63D1C2 para integridad; ámbar y coral para advertencias y daño. Los colores de rareza se conservan.

Tipografía Barlow Regular y Semibold, procedente de Google Fonts, bajo SIL Open Font License 1.1. La licencia acompaña a los archivos originales y a los recursos incluidos en el juego. Atlas TMP con caracteres españoles y signos habituales precargados.

Se unificaron HUD, menú principal, opciones, créditos, salida, carga, inventario, equipamiento, mapa, pausa y ayuda. Los botones tienen selección, foco, presión y estado deshabilitado. El inventario conserva modelos 3D y filtros. El equipamiento presenta el robot animado, dos ranuras y estadísticas en cuatro bloques.

Se revisaron capturas de los paneles en partida y exportaciones a 720p y 1080p. Los últimos ajustes amplían los textos de rareza y mantienen la proporción del retrato para evitar recortes. Las pruebas utilizan UIStyle-QA fuera del proyecto; no se publicaron cambios en GitHub.

## HUD compacto

Minimapa de 250 × 252 y objetivo de 360 × 144, con márgenes de 30 unidades. Energía e integridad agrupadas abajo a la izquierda, en paneles de 310 × 64 y 310 × 58; habilidades en dos líneas encima. Los paneles principales ocupan aproximadamente la mitad del área anterior. Se mantienen las fuentes legibles y el estilo low-poly compartido.

La lista completa de controles se muestra con H. Los accesos Tab/I/M/J/H permanecen en un bloque pequeño abajo a la derecha. Los avisos de guardado exitoso duran tres segundos; los errores permanecen visibles. Las acciones contextuales conservan sus indicaciones y el panel de interacción se redujo al 82 %.

Revisado a 1920 × 1080 y 1280 × 720. Los trece objetivos del Taller caben en el panel reducido. Pruebas bajo Temp/QA_CompactHUD_20261129 y respaldo previo en Temp/restore/CompactHUD_20261129, sin modificar el guardado real.
