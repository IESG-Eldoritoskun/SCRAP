# Efectos de interfaz en partida

Los paneles de inventario, equipamiento, mapa, ayuda y pausa usan un fondo de oscurecimiento al 16 % y placas principales al 78 % de opacidad. El HUD mantiene las placas hasta un 85 %. Los textos conservan su opacidad. El menú principal mantiene su presentación propia.

ScrapUiPanelMotion introduce los paneles mediante un fundido y un desplazamiento de 16 px durante 0,22 segundos. Se reinicia al reabrirlos y usa tiempo independiente de la pausa. ScrapUiObjectMotion añade flotación vertical de 3 px y oscilación de 1,5 grados a las imágenes de objetos; conserva las texturas de modelos ya almacenadas, sin renderizar cámaras adicionales por fotograma.

ScrapUiTheme conecta de inmediato ScrapUiSound a los botones: sonidos existentes de foco, confirmación y vuelta, junto a los sonidos de apertura/cierre ya presentes en los controladores. Se conserva la limitación de repetición del servicio de audio.

Validación en una escena temporal de Play: opacidades 0,16 y 0,78, fin del fundido a 1, reinicio a 0 al reabrir, movimiento del objeto y componente de sonido presentes con Time.timeScale en 0. La escena temporal no se guarda como contenido del juego.
