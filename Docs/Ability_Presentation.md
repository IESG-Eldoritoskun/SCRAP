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
