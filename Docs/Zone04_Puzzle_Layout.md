# Zona 4: nucleo energetico y puzzle final

Escena: Assets/Scenes/Zone04_NucleoEnergetico.unity.
Sala octagonal de 24 x 24 m, con acceso sur, reactor violeta central, cuatro bancos radiales de servidores, tres consolas de rele y terminal de reinicio. Se reutilizan materiales y modelos del proyecto. Las zonas anteriores conservan sus escenas independientes.

## Secuencia propuesta (sin logica jugable)

1. Entrar desde reciclaje y reconocer el terminal central bloqueado.
2. Usar el sensor en el panel norte para revelar la secuencia de los tres reles. Los signos de interrogacion son referencias visuales; todavia no se ocultan ni revelan mediante codigo.
3. Usar fuerza para empujar la caja hasta la placa del sector oeste. La placa alimentaria el rele A mientras la caja permanezca encima.
4. Activar A, B y C en el orden revelado por el sensor; un orden incorrecto reiniciaria la secuencia, conservando la posibilidad de intentarlo otra vez.
5. Con la carga estable y los tres reles sincronizados, habilitar el boton del terminal sur para reiniciar la instalacion y terminar el nivel.

La secuencia exacta, el castigo al fallar y las condiciones del final quedan para el diseno y programacion posterior. El circuito visible es decoracion y no representa conexiones electricas ya implementadas.

## Puntos reservados

Grupo de jerarquia: PUZZLE 04 - Sincronizacion y reinicio (sin logica).

- 01_EscanearProtocolo: panel norte.
- 02_Rele_A: oeste; 03_Rele_B: norte; 04_Rele_C: este.
- 05_Caja_Inicial: (-8.4, 0, -6.5), referencia del pivote sobre el suelo.
- 06_Placa_ReleA: (-8.4, 0.06, -3.2).
- 07_Terminal_Reinicio y 08_Boton_Final: consola al sur del reactor.
- 09_Entrada_Jugador y 10_Reset_Caja.
- Acceso_Rele_A/B/C, Acceso_Terminal y Acceso_Sensor: posiciones de aproximacion.
- Trigger de placa sin scripts. Su deteccion futura debe comprobar identidad, centrado y estabilidad de la caja.

## Espacio y comprobaciones

El reactor esta contenido en el centro y deja un pasillo interior circular de aproximadamente 4.1 m de radio. Los servidores se disponen en las cuatro diagonales y los accesos a consolas usan los ejes cardinales. La caja tiene un corredor recto al oeste, separado de los servidores; la placa visual no tiene collider solido.

Se revisaron nueve accesos, 48 muestras del pasillo interior y 13 muestras del volumen de la caja en su recorrido. Estas comprobaciones geometricas con capsula de radio 0.22 m no sustituyen pruebas con el robot real, sus habilidades y fisicas.

## Pendiente

Controlador y spawn, transicion desde zona 3, escaneo y secuencia, fisicas/empuje/reinicio de caja, estados de reles y terminal, feedback audiovisual, animacion del nucleo y final del juego. Las luces, indicadores, nucleo y servidores actuales son estaticos. No hay un puzzle resoluble en Play todavia.
