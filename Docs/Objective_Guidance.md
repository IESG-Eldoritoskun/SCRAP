# Objetivos y orientación

`ScrapWorkshopStory` conserva los pasos y flags originales de la historia. `ScrapObjectiveGuidance` presenta el objetivo vigente en el HUD, minimapa y mapa general sin avanzar ni reescribir esos pasos. El resultado se actualiza cada 0,1 segundos y se invalida al restaurar o avanzar la historia.

El HUD indica zona de destino, distancia horizontal directa, acción y control. El minimapa muestra el rombo ámbar dentro del plano o una flecha en el borde hacia el objetivo lejano. El mapa M incluye el mismo objetivo y aclara que la distancia es directa: los caminos existentes siguen siendo la referencia para recorrer el mundo.

## Indicaciones contextuales

- Linterna y armas: al recogerlas, el objetivo pasa a equipar o probar; desaparece el marcador de recogida. Un arma perdida en un botín recuperable se señala en su ubicación real.
- Caja del Taller: al acercarse a la caja se señala la placa, conservando la explicación de recolocación con R.
- Componentes del tutorial: se señala el botín generado por la unidad de misión, no la posición del robot derrotado. Si faltan materiales al intentar instalar, se indica un botín recuperable con piezas disponibles.
- Ensamblaje: señala A si hay que apagarlo, B o C si faltan y finalmente el control de confirmación. Muestra la carga actual y la reserva de 3 U.
- Reciclaje: elige el relé pendiente más cercano y muestra 0/2 o 1/2 conexiones.
- Núcleo: cambia de la caja o placa al control cuando la carga está apoyada; señala el siguiente relé A, C o B según el progreso conservado.
- Custodios: un combate que bloquea los portones tiene prioridad en la presentación. El reinicio del Núcleo señala al custodio vivo que impide restaurar la red. Si no hay un arma equipada, la indicación pide equiparla desde I/Tab. La historia subyacente queda intacta y vuelve a mostrarse tras resolver el combate.
- Instalación, equipamiento y exploración libre: no dejan un objetivo físico falso en el minimapa.

## Validación

56 comprobaciones de los 27 pasos y estados especiales, incluyendo equipamiento, botín, controles de los puzzles, requisito del custodio y flechas en ocho direcciones. Se revisaron el HUD y el mapa general en pantalla: texto de objetivo sin desbordamiento en el panel existente de 320 × 94 unidades. Pruebas y capturas en `Library/SCRAP_QA/Guidance`, con guardado aislado y respaldo del archivo habitual.
