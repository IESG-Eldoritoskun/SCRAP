# Avisos de ataque e identificación cercana

Los robots Tripo reciben `ScrapRobotCombatReadout` en el propietario de su navegación al iniciar. No requiere regenerar escenas ni cambia sus identificadores de guardado.

La ficha aparece hasta 12 metros, si hay línea de visión y el robot está delante de la cámara. Muestra nombre, integridad actual/máxima y estado de combate. Los servicios, que no tienen integridad destructible, muestran una barra de estado operativo y su condición no hostil. BRIDA conserva su nombre. Las fichas se reducen al 70 % de la escala inicial; si se superponen, prima la más cercana. Las etiquetas anteriores de servicios y custodios quedan ocultas. La vida interpola su llenado; el número muestra el valor real.

Las señales de ataque funcionan independientemente de la ficha, hasta 35 metros: ámbar que pasa a coral, grosor creciente y dos avisos sonoros espaciales. Se crean una sola vez por robot, se reutilizan y no añaden luces ni colliders. El golpe humanoide marca un sector frontal de 112 grados; guardianes y drones marcan el alcance circular; artilleros dibujan su línea de tiro fijada al iniciar la preparación.

Los humanoides preparan el golpe al menos 0,75 segundos; artilleros y guardianes, al menos 0,9 segundos. Los drones que antes dañaban instantáneamente preparan una descarga de 0,85 segundos, y la cancelan al perder alcance, visión o al ocultarse el jugador. Los ataques vuelven a comprobar la situación al resolver. La pausa detiene su avance. Desactivar un atacante pesado cancela la carga y la ráfaga pendiente.

Pruebas aisladas en `Library/SCRAP_QA/Telegraphs`: 24 comprobaciones de combate (guardián, artillero pesado, atacante humanoide y dron), con preparación antes del daño, señal visible, pausa, impacto, esquiva y cancelación; cinco de proximidad, distancia, etiqueta anterior y oclusión. Los archivos de QA no forman parte de Assets ni del guardado del jugador.

La versión final superó seis comprobaciones adicionales de custodio: ficha cercana, etiqueta anterior oculta, llenado después de daño, número de integridad real, ocultación a distancia y ocultación al derrotarlo. Total: 35 comprobaciones. Se revisaron visualmente la ficha compacta y el círculo de preparación del guardián.

El diseño de la ficha usa ahora un marco recortado con bordes finos, identificación de clase, cifra de integridad separada del nombre y 18 segmentos inclinados. Los aliados usan turquesa, hostiles coral y custodios ámbar. El daño deja una estela ámbar durante 0,28 s que después converge al valor real; la integridad crítica tiene un pulso tenue. El dibujo se realiza en dos mallas reutilizables, con conversión de color para el espacio lineal y orden explícito para mantener legibles los textos. Se comprobaron el daño parcial, la convergencia de la estela y la ocultación a distancia, sin errores de consola en la revisión final.
