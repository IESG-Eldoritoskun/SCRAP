# Recuperación de inventario y habilidades

El cambio de escenarios b32c5bd puso a cero la referencia `ScrapRobotModules.upgradeView` del Taller. El componente ScrapUpgradeView seguía presente, pero se abría la interfaz antigua. Se restauró la referencia y se recupera automáticamente el componente local en Awake si la referencia está vacía. Los paneles nuevos funcionan aunque las vistas antiguas no estén asignadas.

Se verificó que el catálogo contiene 36 objetos, incluidos 11 módulos/armas, todos con modelo para inventario. Las escenas conservan los mismos 21 recogibles que la versión anterior de mechanics, además de la linterna del tutorial. El impulsor evasivo quedó dentro del banco de reparación actualizado y se elevó por encima de su superficie.

Se corrigió la carga de partidas antiguas que ocultaban una habilidad recogida sin conservarla ni en inventario ni en botín. En ese caso el recogible vuelve a estar disponible. No se reponen mejoras consumibles y no se duplican módulos que ya se poseen o estén en un botín. Se comprobaron los tres casos de recuperación: perdido, poseído y en botín.

Se revisaron visualmente el inventario con modelos y colores de rareza y el equipamiento con el retrato animado del robot, estadísticas, dos espacios y las 11 habilidades. Se comprobó que un tercer módulo no se puede equipar con ambos espacios ocupados. Escape en inventario o mapa deja de abrir simultáneamente la pausa.

Las capturas y resultados de revisión están fuera de Assets. No se sustituyeron escenarios ni se borró el progreso para recuperar estas funciones.
