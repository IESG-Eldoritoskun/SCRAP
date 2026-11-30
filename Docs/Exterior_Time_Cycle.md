# Ciclo del exterior

Secuencia: día → atardecer → noche → amanecer → día.

- Día y noche duran 5 minutos cada uno (`minutesPerPhase`).
- Atardecer y amanecer duran 75 segundos cada uno (`twilightMinutes`).
- Al terminar día o noche, los últimos 8 segundos aproximan suavemente la siguiente fase.
- N avanza a la fase siguiente con una transición de 8 segundos (`transitionSeconds`), durante el control del personaje.
- El reloj y las transiciones se detienen al pausar el tiempo de la partida.

El controlador `ExteriorDayNightCycle` adapta color y dirección de la luz principal, ambiente, niebla, cielo, visibilidad solar/lunar y posprocesado. El atardecer usa tonos anaranjados; el amanecer, tonos rosados y luz cálida más suave. Los valores del día luminoso y de la noche existentes se conservan como extremos.

Los 25 faroles exteriores están asociados a `lamps`: intensidad cero y componente deshabilitado durante el día, encendido gradual al atardecer, intensidad nominal de noche y apagado gradual al amanecer. Las luces de alerta de robots, la linterna del jugador y las luces interiores no pertenecen a ese grupo.

Los 49 renderizadores de bombillas y difusores están vinculados mediante `lampGlasses`. El color y la emisión cambian con bloques de propiedades por material, sin modificar los materiales compartidos. Las carcasas y bandas reflectantes se conservan.

Validación en el editor: 0 faroles activos de día, 25 de noche; intensidades intermedias de 65 % al atardecer y 45 % al amanecer. Se verificaron la vuelta automática completa y el avance manual, y se capturaron las cuatro fases sin iniciar ni modificar la partida guardada.
