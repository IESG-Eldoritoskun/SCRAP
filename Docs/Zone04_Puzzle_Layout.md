# Zona 4: núcleo energético ampliado y puzzle final

**Diseño actualizado:** [Puzzles_y_Arco_Narrativo.md](Puzzles_y_Arco_Narrativo.md) detalla aislamiento de memorias, caja para refrigeración y secuencia A-C-B con pistas. El sensor pasa a ser opcional. La lógica de este puzzle final sigue pendiente.

Escena: Assets/Scenes/Zone04_NucleoEnergetico.unity.

La sala octagonal pasó de 24 x 24 m a 36 x 36 m, con una segunda ampliación del 50% sobre la versión de 29,394 m. El aumento total de superficie respecto al original es 125% y se conserva el octágono; no aumenta la escala del reactor, servidores ni consolas. Los cuatro bancos de servidores se desplazaron completos hacia el perímetro.

La ampliación incorpora dos intercambiadores de refrigeración anclados al suelo y al techo, un banco de mantenimiento de potencia, recambios sobre pallet y seis luminarias adicionales. También hay dos transformadores de reserva sobre bancadas, con aletas de refrigeración, aisladores y barras superiores. Dos luminarias tienen fallas intermitentes con partículas y audio. El núcleo conserva su emisión violeta y su movimiento ambiental.

El portón del acceso sur utiliza ScrapAssemblyLockdown: cierra al entrar, espera si el jugador ocupa el umbral y dispone de ResolvePuzzle() para la futura lógica. Por ahora no hay un puzzle resoluble que lo reabra; se puede probar la reapertura con el menú de contexto del controlador en Play.

El terreno exterior utiliza NucleoGround.asset, una copia de ReciclajeGround.asset que conserva el trabajo de reciclaje y elimina vegetación del nuevo interior. El minimapa y el área de música se ajustaron a la nueva superficie.

## Secuencia propuesta, todavía sin lógica jugable

1. Reconocer el terminal de reinicio bloqueado.
2. Usar el sensor en el panel norte para revelar la secuencia de los tres relés.
3. Empujar la caja hasta la placa oeste para alimentar el relé A.
4. Activar A, B y C en el orden revelado.
5. Conectar el resultado a ResolvePuzzle() y al reinicio final.

Los puntos bajo PUZZLE 04 - Sincronizacion y reinicio (sin logica) se conservaron y desplazaron junto con sus consolas. La caja y placa oeste comparten un corredor despejado. Las canaletas visuales se extendieron a las nuevas posiciones.

Quedan para la implementación del puzzle el escaneo, secuencia, empuje y reinicio de caja, estados de relés, condiciones de resolución y final del juego. La decoración no implementa esas mecánicas.
