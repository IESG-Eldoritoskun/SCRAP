# Zona 2: puzzle de distribucion de energia

**Actualización:** la distribución B+C ya está implementada. Este documento conserva la preparación original del escenario; el estado jugable y sus comprobaciones están en [Assembly_Story.md](Assembly_Story.md). El sensor mencionado abajo sigue siendo una idea opcional y no es un requisito actual.

Preparacion del escenario, sin mecanicas jugables implementadas.

## Objetivo propuesto

Restablecer transporte y seguridad para habilitar la puerta hacia reciclaje, sin superar una reserva auxiliar de tres unidades de energia.

| Circuito | Funcion propuesta | Carga |
| --- | --- | --- |
| A | Prensa principal | 3 |
| B | Transporte | 2 |
| C | Seguridad y salida | 1 |

La combinacion propuesta de salida es B + C: usa las tres unidades y deja A apagado. El sensor obtenido en esta sala permitiria identificar conexiones o leer las placas de los circuitos. El sensor debe poder recuperarse con la linea detenida para evitar un bloqueo de progreso.

Esta solucion y las pistas visibles son referencias para construir el prototipo. Hay que ajustar su dificultad y que informacion revela el sensor durante la implementacion.

## Recorrido previsto

1. Ver el tablero junto a la entrada y reconocer el objetivo.
2. Recorrer las cintas detenidas y el paso elevado hasta recoger el sensor.
3. Inspeccionar los circuitos junto a las tres estaciones de prensa.
4. Repartir la energia y confirmar la configuracion.
5. Habilitar la consola de seguridad y desbloquear la salida.

## Elementos preparados

En la jerarquia: `PUZZLE 02 - Distribucion de energia (sin logica)`.

- Tablero y placas estaticas en el escenario.
- Nueve puntos vacios para recogida del sensor, circuitos, confirmacion, consola, puerta y cinta objetivo.
- Seis puntos de acceso para comprobar el espacio frente a las interacciones.
- Cintas, prensas y puerta existentes, sin alterar su comportamiento.

Los marcadores no son triggers ni incluyen scripts. No hay seleccion de circuitos, escaneo, estados, puerta animada, transporte fisico ni deteccion de victoria implementados.

## Antes de hacerlo jugable

- Integrar el controlador real y comprobar que todo el recorrido es accesible.
- Definir rango de interaccion y visibilidad de las pistas.
- Mantener la recuperacion del sensor accesible con la linea apagada.
- Implementar estados, sobrecarga recuperable y reinicio sin penalizaciones arbitrarias.
- Evitar que el movimiento de cintas o prensas atrape al jugador o cierre el regreso.
- Verificar la combinacion correcta, las incorrectas, el reinicio y la apertura de la salida.

Las comprobaciones espaciales actuales muestrean capsulas de radio 0,22 m frente a los controles. No validan la navegacion completa ni sustituyen probar el juego.
