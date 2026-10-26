# Zona 1: tutorial de recarga, fuerza y placa de peso

Preparacion espacial y visual. La logica jugable sigue pendiente.

## Objetivo propuesto

Recargar a SCRAP, recuperar e instalar el modulo ARM y usar la nueva capacidad de fuerza para empujar la caja sobre una placa. La placa habilitaria la consola de salida; la escalera existente permite alcanzar la puerta de la pasarela.

## Secuencia del tutorial

1. Despertar en la capsula y reconocer la estacion segura.
2. Recuperar energia en la zona de carga.
3. Encontrar el modulo de fuerza en el pedestal junto a diagnostico.
4. Instalarlo y descubrir que ahora se pueden mover objetos pesados.
5. Empujar la caja hasta la placa senalada, manteniendo la caja sobre ella.
6. Subir por la escalera y activar la consola habilitada para abrir la puerta.

La puerta debe depender del estado del puzzle: alcanzar la pasarela por la escalera no debe resolverlo por si mismo. La primera recarga, la recogida del modulo y su instalacion tienen que ser accesibles antes de obtener fuerza.

## Preparacion realizada

En la jerarquia: `PUZZLE 01 - Recarga fuerza y placa (sin logica)`.

- Referencia visual del modulo ARM con una pieza existente del proyecto.
- Nueve puntos vacios para despertar, recarga, recogida, instalacion, caja, placa, consola, puerta y reinicio.
- Siete puntos para revisar el acceso.
- Un volumen trigger sin scripts sobre la placa, reservado para la futura deteccion.
- Collider de la caja ajustado a sus dimensiones visibles, aproximadamente 1,30 x 1,30 m.
- Placa de 1,80 x 1,80 m, con aproximadamente 0,25 m de margen por lado si la caja queda centrada.
- Los colliders de los detalles visuales de la placa estan deshabilitados para evitar un borde solido que atasque la caja.

## Pendiente antes de jugar

- Controlador real, interaccion y feedback de objetivos.
- Energia, recarga y equipamiento del modulo ARM.
- Rigidbody, masa, friccion, limites y sistema de empuje de la caja.
- Deteccion de la caja correcta y validacion de que esta suficientemente centrada y estable; la mera entrada en el trigger no equivale a resolverlo.
- Estados de placa, consola y puerta, apertura animada y transicion de escena.
- Reinicio de caja y recuperacion si se atasca o cae.
- Probar que el recorrido puede completarse desde el inicio y que no exige habilidades obtenidas despues.

Las comprobaciones geometricas no sustituyen probar el puzzle con las fisicas y el controlador del robot.
