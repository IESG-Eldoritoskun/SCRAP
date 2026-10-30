# Exterior de la fabrica: colonia industrial abandonada

La escena `Assets/Scenes/Exterior_Fabrica.unity` incorpora diez conjuntos de ambientacion en el grupo `DISENO - Colonia industrial abandonada`.

## Contenido

- Cuatro viviendas/casetas con cubiertas a dos aguas, chimeneas, ventanas tapiadas, puertas clausuradas, bajantes y desconchados. Una vivienda tiene parte de la cubierta perdida y las costillas expuestas.
- Cuatro edificios de dos a cuatro plantas con ladrillo, forjados, ventanas deterioradas, pretiles y casetas de azotea.
- Cuatro naves de almacenamiento/mantenimiento con portones, muelles y cubiertas de chapa.
- Quince vehiculos abandonados: automoviles, furgonetas y pickups, con carroceria modelada, cristales agrietados, ruedas, llantas oxidadas, pilotos y algunos capos levantados.
- Dos remolques reutilizados del proyecto, con pintura envejecida, perfiles y escurrimientos de oxido. Sus luces heredadas se apagaron.
- Cercas deterioradas, barriles, tablas, escombros, hierbas, farolas y patios de asfalto.

Se reutilizaron recursos locales y se generaron las mallas que faltaban. No hubo compras ni descargas externas.

## Materiales y terreno

`Assets/ExteriorUpgrade` contiene materiales URP Lit, texturas repetibles de ladrillo/asfalto/suelo forestal con mapas normales y mallas con UV a escala fisica. Los caminos existentes recibieron concreto erosionado; los edificios y vehiculos usan materiales de pintura desconchada, madera, oxido y cristales sucios.

El terreno nuevo `Assets/ExteriorUpgrade/Terrain/AbandonedGround.asset` es una copia independiente del original. Sus capas combinan suelo forestal y terreno removido junto a patios y carreteras. Se nivelaron los solares con transiciones suaves y se anadieron accesos inclinados. El terreno original se conserva. Cuarenta y dos elementos de vegetacion que coincidian con las nuevas construcciones quedaron desactivados en esta escena.

Las construcciones son elementos de ambientacion con accesos tapiados. Los caminos y las entradas de las cuatro zonas se reservaron antes de colocar los conjuntos.

## Iluminacion y comprobaciones

Los renderers y luces del exterior usan la capa de renderizado 2. La luz direccional nueva y las cinco luces residuales de patio se limitan a esa capa. Las luces de los remolques quedan apagadas.

- 27 tramos de camino revisados con una capsula de 0.30 m de radio y 1.80 m de alto: 1,422 muestras de eje sin bloqueos nuevos detectados.
- Sin scripts, prefabs ni materiales ausentes; el TerrainCollider referencia el mismo terreno que el Terrain.
- Se revisaron capturas generales y cercanas con las zonas cargadas en conjunto.
- Comparacion del taller con la luz exterior apagada/encendida: diferencia media normalizada aproximada de 0.00065 (0.065%). El ambiente oscuro del interior se conserva visualmente.

El muestreo del camino no sustituye una prueba completa de todas las rutas con el controlador del jugador.

## Archivos

- `AgentScripts/DecorateFactoryExterior.cs`: generador del diseno. La entrada `Main` exige guardar cambios pendientes y se detiene si el grupo ya existe, para evitar duplicados. La entrada `RefineTrailers` aplica los detalles de los remolques existentes.
- `AgentScripts/ValidateFactoryExterior.cs`: comprobacion de rutas, referencias y capas.
- `AgentScripts/exterior-design-dependencies.txt`: dependencias de la escena, con sus `.meta`.
- `.gitignore` incluye los nuevos recursos y `.gitattributes` asigna el terreno binario a Git LFS.
- Respaldo local previo a esta pasada: `Temp/ExteriorDesignBackup/Exterior_Fabrica.unity` (temporal).

## Capturas

[Viviendas y vehiculos](ExteriorPreviews/Viviendas_Abandonadas.png) · [Patio de chatarra](ExteriorPreviews/Patio_Chatarra.png) · [Cruce principal](ExteriorPreviews/Cruce_Principal.png) · [Vista general](ExteriorPreviews/Vista_General.png)
