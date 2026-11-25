# Respuesta visual, sonora y de animación de habilidades

Paleta conservada: turquesa para módulos y energía; crema para señalética; ámbar para peligro e impactos. Proyecto URP.

## Recursos usados

- Free Stylized Impacts and Explosions (Captivest Games): capas de onda, destello y partículas, a través de `Assets/World/Effects/SurfaceImpact.prefab` y sus materiales URP adaptados.
- Particle Pack / Starter Assets (Unity Technologies): vapor de propulsión y polvo, a través de `Assets/World/Effects/StationSteam.prefab`, con texturas y materiales URP ya importados.
- Invisible VFX HDRP (Vefects): se conserva la máscara de ruido y el material URP del camuflaje existentes.
- Sonidos importados de combate, interruptores, chispa y motor de `Assets/Resources/ScrapAudio`; se reutilizan con duración, tono y mezcla diferenciados. Véanse los créditos existentes de los recursos de audio.
- Robot y animaciones de locomoción existentes. Las activaciones añaden poses procedurales sobre su mismo esqueleto; no se aplican clips de rigs incompatibles.

Los originales no se sobrescriben. Los ocho efectos derivados están en `Assets/Resources/ScrapAbilityFX`.
El menú **SCRAP > Desarrollo > Preparar efectos de habilidades** crea únicamente recursos que aún no existan.

## Respuesta por habilidad

- Linterna: encendido progresivo del haz y gesto del brazo hacia el módulo, manteniendo el interruptor sonoro.
- Salto asistido: ráfaga corta de propulsión al despegar, gesto compacto, sonido reforzado y polvo al aterrizar. El salto normal mantiene su sonido habitual.
- Impulsor: estela corta de vapor, gesto de protección de brazos y ligera inclinación de cámara.
- Pulso: onda expansiva con el radio real de la habilidad, descarga de partículas, gesto de liberación y reacción breve de cámara.
- Escudo: activación, partículas al absorber daño y resonancia mientras está activo; sonido de desactivación al agotarse o retirarlo.
- Camuflaje: transición de partículas al entrar/salir, gesto breve de activación y resonancia tenue mientras dura. Se mantiene la disolución del robot y las reglas de detección.
- Armas: destello de partículas en la boca real y sonido diferenciado por tipo. Se mantiene el retroceso y las manos siguen los agarres originales fuera del gesto de activación.

`ScrapCombatAbilities` añade automáticamente `ScrapAbilityPresentation` al jugador, tanto en campaña como en laboratorio. No hace falta modificar cada escena.
El banco reserva tres instancias por tipo; las ráfagas las reutilizan. Pausa y duración siguen el tiempo de juego; no se generan luces por disparo.
Los cambios de tono respetan la duración real del sonido al devolver la instancia al banco.

Se conservan daño, consumo de batería, tiempos de recarga, progresión y límite de dos módulos.

## Prueba

Usar `Assets/Development/Dev_CombatLab.unity`: I / Tab para equipar, Q / C para activar, F para linterna, Espacio para salto y Alt para impulsor; V para revisar en tercera persona.
F6 repone recursos; F7 restaura enemigos; F8 compara nivel 1 y 5.

## Barrera desplegable y defensas refractivas

La barrera es una habilidad independiente añadida al final del enum para conservar los índices de las partidas existentes.
Está incluida en el catálogo del Taller y del laboratorio. Hay un módulo recuperable junto al escudo del Taller y el laboratorio la entrega desde el inicio.

- Equipar desde I / Tab y usar Q / C según ranura.
- Se coloca a 3,5 m delante del robot sobre suelo plano con espacio libre; no sigue al jugador.
- Seis paneles de 45 puntos cada uno, 14 segundos de duración, coste 12 de batería y 24 segundos de recarga en nivel 1.
- Cada mejora añade 10 puntos por panel y 2 segundos de duración; se aplica la reducción habitual de recarga y el ahorro energético.
- Bloquea ataques entrantes y permite disparar desde su cara posterior. Los impactos frontales dañan solo el panel alcanzado; al romperse desaparecen su superficie y su colisión.
- Los enemigos pueden ver al jugador a través del campo transparente; sus ataques deben atravesar los paneles para dañarlo. La navegación rodea los obstáculos temporales.
- Al caducar o destruirse todos sus paneles, se retiran los proyectores. Solo se conserva una barrera por jugador al volver a desplegar.
- El despliegue temporal no se guarda: el módulo, sus mejoras y el equipo sí forman parte de la progresión normal.

El escudo personal mantiene sus estadísticas y ahora muestra una capa luminosa sobre el robot y los brazos, con una trama hexagonal periférica en primera persona y un destello al absorber daño. El centro del visor queda libre.
La capa de armadura se oculta durante camuflaje; no sustituye ni modifica los materiales originales del robot.

El camuflaje usa el color opaco de la cámara de URP para refractar el escenario dentro de la silueta, con ruido animado y contorno tenue. Incluye cuerpo, brazos y arma, y conserva las reglas de detección, duración y ruptura al disparar.
Es refracción de pantalla: refracta la geometría opaca y el cielo, no las partículas transparentes dibujadas después de esa captura.

Recursos propios: `Assets/Resources/ScrapDefenses`; shaders: `ScrapEnergyDefense.shader` y `ScrapCamouflage.shader`.
La textura de color se solicita solo en la cámara del jugador. No se cambia el renderizador ni se instala otro pipeline.
