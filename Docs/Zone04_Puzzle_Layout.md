# Zona 4: núcleo energético ampliado y puzzle final

**Implementado:** [Nucleus_Story.md](Nucleus_Story.md) documenta aislamiento de memorias, caja para refrigeración, secuencia A-C-B y reinicio seguro. El sensor no es obligatorio. Se conserva el escenario preparado que se describe abajo.

Escena: Assets/Scenes/Zone04_NucleoEnergetico.unity.

La sala octagonal pasó de 24 x 24 m a 36 x 36 m, con una segunda ampliación del 50% sobre la versión de 29,394 m. El aumento total de superficie respecto al original es 125% y se conserva el octágono; no aumenta la escala del reactor, servidores ni consolas. Los cuatro bancos de servidores se desplazaron completos hacia el perímetro.

La ampliación incorpora dos intercambiadores de refrigeración anclados al suelo y al techo, un banco de mantenimiento de potencia, recambios sobre pallet y seis luminarias adicionales. También hay dos transformadores de reserva sobre bancadas, con aletas de refrigeración, aisladores y barras superiores. Dos luminarias tienen fallas intermitentes con partículas y audio. El núcleo conserva su emisión violeta y su movimiento ambiental.

El portón del acceso sur utiliza ScrapAssemblyLockdown: cierra al entrar, espera si el jugador ocupa el umbral y se reabre al completar el reinicio seguro. El control de salida de mantenimiento permite abandonar el recinto sin resolverlo ni perder el progreso.

El terreno exterior utiliza NucleoGround.asset, una copia de ReciclajeGround.asset que conserva el trabajo de reciclaje y elimina vegetación del nuevo interior. El minimapa y el área de música se ajustaron a la nueva superficie.

## Secuencia jugable

1. Consultar T-07 con la copia de contingencia de Reciclaje.
2. Aislar las memorias en el panel norte, que también muestra A-C-B.
3. Empujar la caja hasta la placa oeste y confirmar la refrigeración en el control contiguo.
4. Activar A, C y B, en ese orden. Los errores reinician solo la secuencia.
5. Confirmar el reinicio seguro en T-08 y volver a consultarlo para cerrar la historia.

Los puntos bajo PUZZLE 04 - Sincronizacion y reinicio (sin logica) se conservaron y desplazaron junto con sus consolas. La caja y placa oeste comparten un corredor despejado. Las canaletas visuales se extendieron a las nuevas posiciones.

Las mecánicas se integran mediante ScrapCorePuzzle y ScrapWorkshopStory. Los marcadores antiguos se conservan como referencia; los rótulos de estado ahora se actualizan con el puzzle. El final permite seguir explorando y conserva inventario y registros.
