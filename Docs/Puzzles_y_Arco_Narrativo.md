# SCRAP — Historia y puzzles por zona

Continuidad actualizada, 1 de diciembre de 2026. Los cuatro capítulos principales están integrados. Los encuentros secundarios descritos aquí siguen siendo propuestas de diseño, no contenido ya implementado.

## Intención

La fábrica ejecuta la última orden de recuperación como si las unidades fueran componentes. Mara y SCRAP aislaron la red para proteger sus memorias. La transferencia interrumpida explica los reinicios de SCRAP; BRIDA conserva hábitos de cuidado aunque ha perdido parte de sus recuerdos. La tensión nace de reconocer señales propias anteriores al despertar y de descubrir a quién afectaría una reconexión apresurada. No se confirma que Mara siga en la fábrica.

El objetivo final es recuperar energía sin sobrescribir las memorias de los robots de servicio. La fábrica seguirá abandonada, con vegetación y reparación parcial: no se transforma en una instalación nueva. El combate protege rutas y recompensa la exploración; derrotar a todos los robots no es una condición del desenlace.

## Progresión principal

| Zona | Pregunta narrativa | Puzzle | Lo que aprende el jugador | Estado |
|---|---|---|---|---|
| Taller | ¿Quién me esperaba? | Caja sobre placa para habilitar el control de la puerta | Empujar, recolocar, usar controles; recoger/equipar linterna y primera instalación | Jugable |
| Ensamblaje | ¿Por qué mi propia señal me advierte? | Reserva de 3 U: B transporte 2 + C accesos 1; A prensa 3 apagada | Leer cargas y asignar energía según su función | Jugable |
| Reciclaje | ¿A quién intenté recuperar? | Ruta elevada, dos relés persistentes y bombeo local en T-06 | Reconocer conexiones, planear el recorrido y proteger un archivo antes de alimentar maquinaria | Integrado; recorrido completo pendiente de prueba manual |
| Núcleo | ¿Podemos encender la red sin borrarlos? | Aislar memorias, habilitar refrigeración y sincronizar tres relés | Combinar observación, manipulación y una secuencia razonada | Integrado; ver Nucleus_Story.md |

## Capítulo 3 — Los nombres que quedan

T-05 acepta la firma recuperada en T-04. Su informe explica que la lista de unidades fue sustituida por un inventario de materiales, da los destinos de los relés y permite releer las instrucciones desde J.

El relé A protege el archivo; el B recupera la reserva de bombeo. Están al borde de las plataformas tercera y sexta, fuera de sus centros de aterrizaje. Se pueden conectar en cualquier orden y quedan fijados: no se deshacen al caer, morir, salir de la zona o cargar la partida. No requieren un sensor ni gastan batería adicional; el viaje mantiene el consumo normal del juego.

En T-06, junto a la salida elevada, E intenta arrancar las bombas. Si falta un relé, explica cuál revisar y no aplica castigos. Con ambos conectados autoriza los portones de Reciclaje, estabiliza el nivel y reproduce una breve conversación de BRIDA. Una segunda consulta recupera el archivo final. El cambio visual del agua es leve; no se añade daño eléctrico ni se altera la geometría del recorrido.

T-06 completa la advertencia: «No restablezcas la conexión hasta comprobar quién sigue respondiendo». La lista contiene a BRIDA, a SCRAP y otras unidades. Mara dejó instrucciones para mantener sus memorias fuera de un reinicio global; su última señal humana no está confirmada. BRIDA ofrece una conversación nueva al regresar al Taller.

**Pistas:** objetivo HUD, nombres de los relés, ubicación explícita en T-05 y estados ámbar/turquesa. Color acompañado de texto, nunca como único indicador. Los saltos ascendentes requieren probarse con el controlador base y correr; ningún salto debe exigir mejoras de probabilidad, dash o asistencia de salto.

**Recuperación:** las conexiones se guardan inmediatamente. Una caída no consume una pieza ni restablece el puzzle; se vuelve por los accesos existentes. Antes de añadir un peligro al agua se deberá implementar recuperación local de caída y comprobar que no permite atravesar el puzzle por debajo. La muerte conserva el sistema de botín perdido actual.

## Capítulo 4 — Una red para los que quedan

La implementación y sus comprobaciones están en [Nucleus_Story.md](Nucleus_Story.md). Los apartados siguientes conservan la intención de diseño del capítulo.

### Entrada y observación

Una terminal T-07 muestra dos líneas: MEMORIAS y DISTRIBUCIÓN. Informa de que un restablecimiento de fábrica eliminaría los identificadores deteriorados. BRIDA solicita conservar la línea de mantenimiento. La salida de emergencia debe permanecer utilizable si el jugador todavía no cumple los requisitos; no encerrar al jugador tras una habilidad ausente.

### Aislamiento y refrigeración

Primero el jugador abre físicamente el interruptor de enlace global y mantiene encendido el circuito local de mantenimiento. Los nombres, cableado y testigos muestran el resultado. A continuación mueve la caja hasta la placa oeste para alimentar el relé de refrigeración A. La caja usa la recolocación ya aprendida; no exige una mejora aleatoria de fuerza.

La placa alimenta un circuito auxiliar, no el reactor completo. Una vez confirmado el aislamiento, se fija esa alimentación para que la caja no invalide el final por una vibración o una recarga de escena. Antes de confirmar puede retirarse y el panel avisa de que falta refrigeración.

### Sincronización

El panel norte revela el orden con nombres y símbolos: REFRIGERACIÓN A → ESTABILIZACIÓN C → DISTRIBUCIÓN B. La secuencia se deduce del procedimiento de T-07; no es un código aleatorio invisible. Cada relé correcto añade un tono y un indicador persistente. Una pulsación incorrecta reinicia solo el intento de secuencia, conserva aislamiento/caja y muestra la pista; nunca destruye objetos ni reduce estadísticas.

No se impone cronómetro en la primera versión. Se debe poder consultar el procedimiento durante el intento. Si en el futuro hay un sensor, añade una pista de cableado y acceso a secretos; no será obligatorio para terminar la campaña.

### Confirmación y cierre

T-08 resume las tres condiciones antes de habilitar «Restaurar distribución local»: memorias aisladas, refrigeración estable y sincronización completa. No se ofrece un botón engañoso que borre una partida por elegir mal. El jugador confirma el reinicio seguro; la iluminación cambia gradualmente y BRIDA responde por radio.

Se conserva la lista de unidades y se desbloquea exploración posterior. Un último registro de Mara sugiere una señal fuera del complejo, sin resolver por completo su paradero. El juego reconoce haber reparado la red sin afirmar que la fábrica entera volvió a producir.

**Persistencia prevista:** aislamiento, refrigeración fijada, secuencia parcial, capítulo terminado y archivo final. Una carga no debe reproducir el desenlace ni volver a cerrar los portones resueltos. La victoria de historia no reinicia inventario, mapa ni enemigos por sí sola.

## Sitios secundarios del mapa ampliado (diseño)

| Sitio | Encuentro | Recompensa prevista |
|---|---|---|
| Refugio del Pinar | Seguir tres señales de mantenimiento con texto/símbolos hasta un depósito | Material y mensaje breve de una unidad civil |
| Depósito Norte | Elegir entre alimentar una puerta de almacén o un cargador; conmutar permite recuperar ambos sin bloqueo | Núcleo y punto de recarga |
| Cantera | Abrir una ruta corta moviendo una carga, con un camino largo siempre disponible | Material pesado y atajo |
| Puesto Este | Observar la patrulla y usar cobertura, camuflaje opcional o combate para consultar una terminal | Pieza y registro de seguridad |
| Desguace del Humedal | Seguir un cable interrumpido por dos tramos accesibles desde tierra | Módulo opcional o material de mejora |
| Patio Raíces | Localizar una unidad de servicio por sus señales y reparar un contacto local | Reserva de batería y relato ambiental |

Las recompensas no se duplican al cargar. Un módulo de habilidad ya poseído debe convertirse en una alternativa útil; estas recompensas y encuentros no están colocados todavía. Las rarezas determinan el botín, no la posibilidad de avanzar la misión principal.

## Criterios antes de dar una zona por terminada

- Resolver con estadísticas base y sin depender del éxito de una instalación aleatoria.
- Probar pistas, combinación errónea, interacción repetida y estado ya resuelto.
- Guardar/cargar a mitad y después de resolver; conservar partidas de capítulos anteriores.
- Probar ida, regreso, caída, muerte y recuperación de botín sin encierros.
- Confirmar que la pausa de diálogos restaura HUD, cámara y controles.
- Revisar legibilidad y audio desde la cámara de juego, no solo desde Scene.
