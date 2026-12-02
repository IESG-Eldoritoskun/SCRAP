# Custodios de zona y apoyo de robots

## Corrección del suelo

En el recolector se reprodujo una separación de 52–66 cm entre la malla animada y el suelo. Su collider quedaba unos 32 cm elevado. La compensación visual se limitaba a 45 cm y no actualizaba la base física.

`ScrapRobotVisualMotion` amplía el margen de corrección según la talla, busca suelo desde una altura estable y alinea las cápsulas/cajas físicas de los robots terrestres con la superficie real. La navegación sigue controlando el desplazamiento; el ajuste no aplica gravedad ni root motion. Los drones mantienen su suspensión intencional. También se ajusta el apoyo de centinelas estáticos.

La comparación del mismo recolector dio una separación visual de -1 a -7 cm durante sus pasos y 2 cm de separación de collider. El barrido posterior incluyó varios tipos y regiones. La medida del punto más bajo de toda la malla puede incluir un arma o martillo; por eso se comprobó también la geometría ponderada de las suelas de mantenimiento, atacante y guardián. Sus apoyos quedaron dentro de unos 8 cm del suelo durante la animación. Falta valorar visualmente el ajuste en la copia del compañero después de sincronizar estos cambios.

## Encuentros

| Zona | Custodio | Integridad | Ataque | Recompensa |
|---|---|---:|---|---:|
| Ensamblaje | Prensador A-02 | 260 | Golpe pesado de área, anticipado; daña integridad | 4 objetos raros/épicos |
| Reciclaje | Dron de contención R-03 | 190 | Ráfagas que dañan batería; desplazamiento durante recuperación | 4 objetos raros/épicos |
| Núcleo | Custodio del Núcleo | 420 | Ráfagas de minigun que dañan integridad | 6 objetos raros/épicos |

Cada custodio cambia de fase al bajar del 50%: anticipación algo menor y más disparos en los tiradores, con recuperación suficiente para responder. Conservan barreras, pulso, cobertura, escudo y camuflaje del sistema existente. Los avisos de ataque usan las animaciones, líneas y sonidos existentes. El nombre, integridad y fase aparecen sobre el enemigo; no se modifica el diseño de los diálogos del HUD.

Se requiere un arma equipada para iniciar el bloqueo. Llegar sin ella deja el portón abierto y muestra una indicación. Una vez iniciado, resolver un puzzle no permite saltarse al custodio: la puerta se libera al derrotarlo. Los puzzles siguen siendo necesarios para avanzar la historia. En el Núcleo el reinicio seguro exige que el custodio haya sido neutralizado.

Los enemigos conservan su integridad parcial mediante el guardado existente. Su derrota se registra con identificadores `arena.boss.Zone02_Ensamblaje`, `arena.boss.Zone03_Reciclaje` y `arena.boss.Zone04_NucleoEnergetico`. El controlador del encuentro no entrega botín al cargar; solo `ScrapEnemyVitality` lo genera al derrotar por primera vez. El primer objeto de un custodio es un núcleo de habilidad; todos sus premios son raros o épicos.

Los portones mantienen la protección del umbral. La salida de mantenimiento del Núcleo no libera un combate activo. Al morir, regresar al Taller permite salir del encuentro y conservar la integridad restante del enemigo. Las partidas anteriores, sin esos identificadores, encuentran los nuevos custodios vivos; no se reinician los puzzles ni sus registros.

## Navegación y trabajo en equipo

El recorrido de integración detectó y corrigió el margen de persecución del Prensador y los solapamientos del dron de Reciclaje. El dron utiliza ahora el tipo de agente `SCRAP Custodio volador` y una superficie de vuelo solo para navegación a 3 m, sin geometría ni colisión visible. Su bake usa altura 3,5 m y radio 1,2 m; sus consultas no mezclan la navegación terrestre de los demás robots. Véase `Full_Playthrough_QA.md` para las pruebas y sus límites.

Los encuentros se añaden bajo `SCRAP · Custodio de zona` en cada una de las tres escenas. Utilizan los modelos Tripo existentes sin modificar sus mallas ni rigs. La navegación de las arenas se guarda en `Assets/World/BossEncounters`; se construye con colisiones físicas y HeightMesh. Los pesados usan una altura de bake de 3,4 m y margen de radio, para no dirigirse bajo maquinaria baja.

Si se cambia el escenario, abrir las escenas afectadas y usar **SCRAP > Combate > Reconstruir navegación de custodios** fuera de Play. Este comando conserva los assets y sus GUID. El código de autoría utiliza el colector interno de la versión instalada de AI Navigation para respetar sus modificadores y la exclusión de agentes; revisar ese adaptador si se actualiza el paquete.

`ScrapGameplayViewGuard` mantiene una cámara de juego y un Audio Listener cuando una interfaz desactiva temporalmente el componente de movimiento. Las cámaras de minimapa o previsualización con RenderTexture se conservan. La prueba de desactivar/reactivar movimiento mantuvo un solo listener.

## Comprobaciones

48 comprobaciones iniciales superadas: entrada sin arma, activación, cierre físico, rechazo de apertura por puzzle mientras el custodio sigue vivo, navegación, ataques que alcanzan al jugador, fase de emergencia, integridad parcial guardada, derrota, liberación, cantidades/rarezas de botín y ausencia de premios duplicados.

Informes, capturas y respaldos de esta tarea: `Library/SCRAP_QA/ZoneBosses`. El guardado de prueba está separado del archivo habitual. Estos cambios todavía requieren sincronizarse para que el compañero los pruebe en su copia.

La recarga completa conserva los tres custodios derrotados y las 14 recompensas sin duplicarlas. Tres regresiones adicionales verifican que acercarse al portón y usar mantenimiento no cancelan el combate. El collider del Custodio quedó con base a 0,02 m del suelo y techo a 2,25 m (hueso de cabeza a 2,17 m). Se restauró el inicio desde MainMenu y se comprobó por SHA-256 que la partida real permanece intacta.
