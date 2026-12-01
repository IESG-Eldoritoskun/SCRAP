# Capítulo 02 — Ecos en Ensamblaje

Continuación jugable del Taller, integrada el 30 de noviembre de 2026. El capítulo 01 conserva sus etapas y registros; al leer la nota final de Mara, el objetivo pasa a Ensamblaje.

## Secuencia

1. Consultar T-03, junto al acceso de Ensamblaje. El informe explica la reserva auxiliar de tres unidades y registra una solicitud de acceso de SCRAP anterior a su reinicio.
2. Usar los selectores del tablero existente: A alimenta la prensa (3 U), B el transporte (2 U), C la seguridad y los accesos (1 U).
3. Dejar A apagado, activar B y C y confirmar con el botón inferior. Tener tres unidades asignadas a la prensa no basta: se necesitan transporte y accesos. Una sobrecarga muestra un aviso y puede corregirse sin castigo ni consumo de la batería del jugador.
4. La distribución válida queda fijada y abre los portones existentes de Ensamblaje. BRIDA responde por el enlace local y vuelve a aparecer la transmisión incompleta. El Núcleo sigue aislado.
5. Leer T-04, junto a la línea de montaje. Mara explica que el aislamiento fue manual y que una reconexión global podría reclamar unidades atrapadas. El aviso figura como enviado por SCRAP antes de su reinicio; no se confirma si procede del mismo cuerpo.
6. El siguiente destino es Reciclaje, donde Mara dejó una copia fuera de la red central. La misión y las interacciones de Reciclaje quedan para el siguiente capítulo.

BRIDA tiene una respuesta adicional si el jugador vuelve al Taller después del diagnóstico. No hay doblaje: los diálogos usan la presentación de texto y los sonidos de interfaz existentes.

## Ubicaciones y controles

| Elemento | Posición global |
|---|---|
| T-03, informe de turno | (204, 0.1, 102) |
| Selector A, prensa | (208.92, 1.48, 103.44) |
| Selector B, transporte | (209.7, 1.48, 103.44) |
| Selector C, seguridad | (210.48, 1.48, 103.44) |
| Confirmación | (209.7, 0.45, 103.4) |
| T-04, diagnóstico | (199.5, 0.1, 73) |

E consulta las terminales y acciona el control próximo al que se mira. Los selectores se animan y sus testigos pasan a turquesa cuando están activados. El tablero muestra carga, sobrecarga o enlace estable. J permite releer los cuatro registros de Taller y Ensamblaje. La lectura pausa el mundo y restaura el HUD y los controles al cerrar.

La escena conserva la maquinaria y los cerramientos originales. Se añaden dos copias de la terminal low-poly existente y se conectan los selectores del puzzle preparado, sin sustituir el escenario.

## Guardado y compatibilidad

Los valores 0–12 de la historia anterior no cambian. Las etapas nuevas son 13–16. El bloque opcional de historia añade `assemblyCircuits` y `assemblyPowerConfirmed`; también se guardan los registros encontrados. La selección parcial persiste, y una distribución confirmada no puede romperse al volver a pulsar un selector.

El estado de apertura de Ensamblaje se busca por la escena Zone02_Ensamblaje. Las otras zonas también usan ScrapAssemblyLockdown, por lo que escoger cualquier instancia podía guardar o resolver los portones equivocados. Las referencias de objetivos entre escenas se resuelven por identificador de interacción.

## Validación

47 comprobaciones de integración superadas: transición desde T-02, diagnóstico bloqueado sin energía, instrucciones, combinación incorrecta de 3 U, sobrecarga, corrección de selectores, guardado parcial, B+C, apertura de Ensamblaje sin resolver otras zonas, distribución fijada, registro final, pausa/cierre, guardado/restauración y carga de datos antiguos conservando inventario.

Los cuatro objetivos caben en el HUD compacto sin desbordamiento. Se revisaron visualmente el tablero y el archivo de cuatro registros. Un muestreo de colisiones con el volumen del personaje confirmó recorridos conectados entre los puntos de acceso de T-03, tablero y T-04; no sustituye una partida completa con control manual.

La prueba usó `Temp/QA_AssemblyStory_20261130`, separada de la partida real. Respaldo previo en `Temp/restore/AssemblyStory_20261130`. Los textos editables siguen en Assets/Resources/ScrapStory/Workshop.json.
