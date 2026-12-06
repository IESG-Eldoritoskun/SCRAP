# Reaparición y consecuencias de atacar unidades no hostiles

## Enemigos comunes

- Reaparecen con integridad completa tras **600 segundos de juego activo**. El reloj se conserva en el guardado; cerrar el juego no lo adelanta.
- Pausa, inventario/equipamiento, mapa, conversaciones que bloquean el control, muerte y jugador deshabilitado no consumen tiempo.
- Cumplido el plazo, esperan a que el jugador esté al menos a **80 m** tanto de su origen como de su posición de derrota, sin combate reciente durante **10 s**. Ataques, daño al jugador y amenazas cercanas bloquean la reaparición.
- No aparecen en un origen visible y sin obstáculos desde la cámara. El punto debe estar en su NavMesh y libre de colisiones. Si no es seguro, siguen esperando.
- Vuelven al origen de su patrulla, con ataques anteriores cancelados. La activación por distancia de los sectores no revive unidades antes de tiempo.
- Jefes de los encuentros de zona y el enemigo vinculado a la misión inicial permanecen derrotados. Sus botines no se repiten al cargar.

## Robots de servicio

- Todas las unidades con ScrapServiceRobot reciben integridad (60 puntos si no tenían vida). Armas y pulso pueden dañarlas.
- El primer ataque hace perder la confianza a la unidad y a su grupo. Huyen por rutas válidas; dejan de esperar al jugador durante esa respuesta.
- Las unidades de carga que han perdido la confianza ya no permiten recargar. Las estaciones fijas siguen funcionando.
- Su destrucción es permanente y entrega **un componente común o poco común**, nunca los núcleos raros de un enemigo pesado. La pérdida de confianza y el daño/destrucción quedan guardados.
- La identificación cercana muestra su vida y el estado de confianza/servicio. Apuntar a ellas las identifica como no hostiles.
- **LUMA es esencial:** puede perder integridad, pero queda como mínimo a 1 punto, sin morir ni entregar botín. Mantiene los diálogos y servicios necesarios para continuar la historia, y se autorrepara a 8 puntos/s tras 15 s sin recibir ataques. Su identificación y el aviso de impacto explican esta protección.

## Persistencia y compatibilidad

ScrapRobotWorld registra la flota y mantiene el reloj de las unidades desactivadas. ScrapRobotLifecycle captura su origen y serializa el temporizador en cada Entity de ScrapSaveData. ScrapCivilianRobot conserva la confianza y conduce la huida; la vitalidad y el botín siguen usando ScrapEnemyVitality.

Se conservaron los identificadores existentes y se añadieron IDs permanentes a 17 unidades de servicio de Exterior_Fabrica y Zone01_Taller que no tenían ninguno, sin cambiar sus posiciones. Los objetos nuevos creados en ejecución disponen de una identificación determinista de respaldo.

Los guardados versión 1 siguen siendo compatibles: una unidad de servicio anterior no se interpreta como muerta porque su antiguo registro tenía hp=0. Un enemigo común derrotado en un guardado anterior recibe el plazo completo de 10 minutos. Los jefes siguen excluidos.

Cada sesión conserva su propio destino de guardado, incluso tras una recarga de scripts del Editor. Una sesión QA no puede escribir en el archivo real, ni una instancia antigua sobrescribir la nueva durante una transición de escena.

## Validación

- 26 comprobaciones sobre IDs, daño, muerte, botín, 599/600 segundos, cercanía, visibilidad, combate, navegación, LUMA, jefes, migración y restauración de datos.
- 7 comprobaciones en ejecución: ruta de escape, movimiento real y alejamiento, reloj detenido en pausa/jugador deshabilitado/inventario, y reloj que avanza jugando.
- 5 comprobaciones de aislamiento del guardado, incluido el restablecimiento de variables estáticas y las instancias antiguas.
- Descarga y recarga reales de las cinco escenas: temporizador, destrucción no hostil, confianza y botín conservados, sin duplicación; 65 unidades registradas en la sesión de validación, sin IDs de respaldo para esa flota.
- El plazo de 600 segundos se comprobó adelantando el reloj del componente; no se esperaron diez minutos de pared. El avance y la pausa del reloj sí se comprobaron con tiempo de ejecución.
- Durante una recarga del Editor se detectó un autoguardado QA en el destino real. Se restauró la copia previa y se reforzó el aislamiento; los ensayos posteriores dejaron el archivo real idéntico por SHA256. La copia de auditoría está en Library/SCRAP_QA/RobotLifecycle.

## Repetir QA

Los scripts están fuera de Assets, en Tools/QA/RobotLifecycle; no se incluyen en el juego. Usar `unity command eval_file --file <archivo>` con el proyecto abierto y fuera de una partida real:

1. Entrar a Play desde MainMenu y ejecutar PrepareRobotLifecycleQA.cs. Esperar Library/SCRAP_QA/RobotLifecycle/ready.json.
2. Ejecutar VerifyRobotLifecycleQA.cs (26 comprobaciones).
3. Ejecutar VerifyRobotLifecycleRuntimeQA.cs y esperar runtime-result.json (7).
4. Ejecutar VerifyRobotSaveIsolationQA.cs (5).
5. Ejecutar VerifyRobotLifecycleReloadQA.cs y esperar reload-result.json.
6. Salir de Play. Los verificadores rechazan una sesión cuyo guardado no esté dentro del directorio QA específico.
