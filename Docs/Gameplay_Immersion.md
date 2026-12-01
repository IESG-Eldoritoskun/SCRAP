# Gameplay: VFX, SFX y respuesta del jugador

Integración del 30 de noviembre de 2026. Se mantiene la estética industrial low-poly y la paleta del HUD. Los cambios son de presentación: no modifican daño, consumo, movimiento, probabilidades de mejora ni estados narrativos.

## Daño y cámara

ScrapBattery y ScrapRobotIntegrity emiten Damaged con el daño realmente aplicado y la posición del atacante. Drones, ataques cuerpo a cuerpo y robots pesados proporcionan ese origen; se conserva la sobrecarga anterior de TakeDamage(float).

ScrapImpactDirector aplica un impulso direccional a un muelle amortiguado. La reacción de batería es menor que la de integridad. El límite interno de giro es 2.3 grados y el desplazamiento 3.5 cm, ambos multiplicados por damageCameraStrength (0.75 de inicio). La cámara calcula su pose desde la base cada fotograma y vuelve al centro. La respuesta se limpia al abrir interfaces, pausar o morir.

El daño estructural produce chispas cálidas y uno de tres impactos metálicos; la batería produce una descarga turquesa animada y un sonido eléctrico. El tinte del HUD es breve, suave y se desvanece. El gasto normal de batería no emite daño y los golpes totalmente absorbidos conservan el efecto de escudo, sin provocar el de chasis. Se eliminó la respuesta duplicada del ataque cuerpo a cuerpo.

## Combate y contacto

Los sonidos de láser, rifle de arco y emisor de energía usan muestras diferentes de Kenney Sci-Fi Sounds. Se conserva el cañón y la variación de tono existente. Los efectos y las voces de combate reutilizan sus bancos y siguen la pausa del juego. Los sistemas de partículas del banco se almacenan una vez para evitar buscar componentes en cada golpe.

Un aterrizaje normal de más de 0.2 segundos en el aire añade una pequeña emisión de polvo y un impulso de cámara. El salto asistido conserva una respuesta mayor. No se cambia el salto ni su coste.

## Ambiente

ScrapWorldLife conserva polvo, bruma y vapor existentes y añade hojas dispersas en el exterior. El volumen sigue al jugador, pero las partículas se simulan en espacio global, de modo que las hojas ya emitidas no se arrastran al mover la cámara. La emisión se detiene bajo techo usando la detección de ScrapPlayerAudio.

La maquinaria animada genera emisores 3D locales, separados al menos nueve metros y limitados a tres por escena, más la cinta de Ensamblaje. Los mecanismos defectuosos tienen prioridad al seleccionar nodos y pueden emitir chispas breves a intervalos. Las fuentes se atenúan con la distancia y reducen volumen y frecuencias altas detrás de obstáculos. No se añaden nuevas máquinas ni se mueve la geometría de los escenarios.

El ambiente se pausa si la partida está pausada, el jugador está deshabilitado o la ventana de juego pierde el foco. El volumen general del menú sigue aplicándose mediante AudioListener.volume.

## Recursos

- Cartoon FX Remaster FREE: tres texturas seleccionadas para chispa, descarga animada y hoja. Procedencia en Assets/Resources/ScrapWorld/Immersion/Source.txt. Sus materiales nuevos son compatibles con URP.
- Kenney Sci-Fi Sounds, CC0: tres impactos metálicos, descarga, motor y tres disparos. Licencia incluida en Assets/Resources/ScrapAudio/Immersion/Kenney-License.txt.
- Continúan activos los recursos ya seleccionados de Particle Pack Starter Assets y Free Stylized Impacts and Explosions URP. No se importan escenas demo, scripts del proveedor ni paquetes HDRP completos.

## Comprobación

Pruebas aisladas bajo Temp/QA_Immersion_20261130; respaldo previo bajo Temp/restore/Immersion_20261130. Veinte comprobaciones de daño, límites y retorno de cámara, dirección izquierda/derecha, partículas, reproducción/pausa/reanudación de audio, gasto normal, escudo y reutilización del banco superadas. Se repitieron los ocho disparos de arma/cámara sin alterar su daño o coste.

Validación final tras reiniciar el editor: 15 comprobaciones adicionales superadas de hojas, movimiento por viento, parada bajo techo, señal de audio de maquinaria, chispas de mecanismos averiados, pausa/reanudación, filtro de obstáculos, desvanecimiento con distancia, aterrizaje y reutilización de partículas. Informe conservado en Library/SCRAP_QA/Immersion_20261130/world.json; los archivos Temp de la sesión anterior fueron limpiados por el reinicio. Los efectos breves se muestrean con el reloj de simulación, y el giro de aterrizaje se mide por sus componentes para evitar el redondeo de Quaternion.Angle en ángulos pequeños.

Referencias consultadas: las guías locales game-feel.md, vfx.md y game-audio.md del skill Unity; documentación oficial de ParticleSystem.Emit y AudioSource.PlayOneShot. La percepción final de volumen y comodidad requiere probarlo con los audífonos del jugador.
