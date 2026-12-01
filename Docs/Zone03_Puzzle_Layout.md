# Zona 3: espacio preparado para un puzzle

**Actualización, 1 de diciembre de 2026:** se integraron T-05, dos relés, bombeo y T-06. Véase [Recycling_Story.md](Recycling_Story.md). El texto siguiente describe la reserva original del escenario; el sensor no se exige en la implementación actual. La ruta completa con saltos todavía necesita validación manual.

La sala conserva las ocho plataformas principales y la salida elevada. La nueva vegetacion se concentra en bancos de sedimento que llegan al suelo del deposito y en decals adheridos a las paredes. Los centros de las plataformas quedan despejados.

## Propuesta para implementar despues

Reconectar dos reles de energia usando el sensor obtenido en la zona anterior. Los reles habilitan la consola de bombeo; al restaurar el sistema se puede desbloquear la salida. Es una propuesta de diseno, no una mecanica implementada.

En la jerarquia se reservaron estos puntos vacios bajo `PUZZLE 03 - Reservas de energia y bombeo (sin logica)`:

| Punto | Uso futuro |
| --- | --- |
| `01_ConsolaBombeo_Entrada` | Inicio, objetivo y control del sistema. |
| `02_ReleSensor_Isla03` | Primera conexion, accesible por la ruta de plataformas. |
| `03_ReleEnergia_Isla06` | Segunda conexion en una plataforma mas elevada. |
| `04_ReceptorSalida` | Comprobar el estado del puzzle y habilitar la puerta. |

## Comprobaciones realizadas

- Ningun collider nuevo de vegetacion invade las zonas de aterrizaje o el acceso reservado.
- La distancia horizontal minima entre bordes de plataformas consecutivas llega a 1,57 m.
- La mayor subida entre plataformas consecutivas es de 0,40 m.

Estas medidas no prueban que el recorrido sea jugable: falta validarlo con el controlador real, su velocidad, radio de colision y trayectoria de salto. Antes de implementar el puzzle hay que comprobar tambien los saltos de regreso, las caidas, el respawn y la visibilidad de los puntos interactivos.

No hay logica de reles, drenaje, puerta, consumo de energia ni dano electrico implementada en esta pasada.
