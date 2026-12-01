# Armas del jugador — modelos Tripo

Integración del 30 de noviembre de 2026. Los cuatro modelos están en `Assets/Characters/Weapons/Tripo`, con materiales URP, texturas y prefabs independientes. Los ZIP originales de Descargas y los prefabs anteriores se conservan.

| Arma existente | Carpeta nueva | ZIP de origen | Longitud del prefab |
|---|---|---|---|
| ScrapCannon | ScrapCannon | 3406ecf6-a40c-42d9-a0de-8eadd2545272 | 0.68 m |
| ArcRifle | ArcRifle | b8b68a3b-8244-4431-a316-b13acaa2526a | 0.90 m |
| EnergyGun | EnergyEmitter | 295eff70-6958-4cd5-a0f0-87176b1d5423 | 0.44 m |
| LaserCarbine | LaserCarbine | a232ac77-494b-4b67-9d63-d12cf736b56d | 1.06 m |

Los prefabs incluyen Muzzle, RightGrip y LeftGrip para el sistema de disparo y los agarres existentes. Su frente es +Z. La presentación en tercera persona aplica la escala 0.8 existente del controlador.

Se actualizaron las referencias del jugador en Taller y Dev_CombatLab, los cuatro objetos del catálogo de mejoras y las representaciones recogibles en Taller, Ensamblaje y Reciclaje. Se mantienen los identificadores de objetos, la progresión, los indicadores y las interacciones del tutorial.

## Materiales e importación

Materiales URP/Lit mates con color original, normal suave y una máscara de emisión limitada a las señales turquesas. Texturas limitadas a 2048; mapas de datos en espacio lineal. Los mapas originales adicionales se conservan para ajustes posteriores. FBX sin animaciones ni lectura de malla en CPU.

Aunque su apariencia es estilizada, cada modelo tiene aproximadamente 44–47 mil triángulos. No se ha realizado una reducción geométrica ni generado LOD; queda pendiente si el perfil de rendimiento lo requiere.

## Validación

Ocho pruebas en Play: las cuatro armas en primera y tercera persona. Todas disparan, apuntan desde Muzzle hacia delante y aplican el daño y consumo anteriores: ScrapCannon 28/4, ArcRifle 10/1.5, EnergyGun 42/6 y LaserCarbine 7/1. Los objetivos de agarre quedan a menos de 0.4 mm de las manos en la pose probada.

Se generaron las cuatro vistas 3D del inventario con ScrapItemModelPreview a 512×512. La prueba utilizó Dev_CombatLab y una ruta de guardado temporal; la partida real conservó su SHA-256. Unity quedó fuera de Play y se restableció la configuración normal del guardado. No hubo errores de compilación ni excepciones de las armas; la consola conservaba dos tiempos de espera de Unity Pipeline durante la conexión.

## Corrección de las manos y brazos

Los marcadores de agarre ahora definen una orientación de mano: +Z sigue los dedos y +Y sale de la palma. ScrapCombatAbilities respeta esas rotaciones. ScrapWeaponPose calibra la palma con el anular cuando el avatar no tiene meñique, como ocurre con el robot actual de cuatro dedos, y corrige el signo entre manos reflejadas.

El objetivo de contacto corresponde al centro de la palma; la muñeca queda detrás según las dimensiones de la mano del avatar. Los dedos se cierran desde una rotación de referencia, con flexión distinta para pulgar e índice, evitando acumular giros de un fotograma al siguiente. Los codos se orientan principalmente hacia abajo, con una separación lateral menor. Los gestos de habilidades conservan las animaciones de dedos originales.

Tras esta corrección se repitieron las ocho pruebas de arma/cámara. La distancia antigua muñeca-marcador ya no representa un fallo: el marcador está en la palma, aproximadamente 6–7 cm por delante de la muñeca del robot actual.

Otras ocho comprobaciones con la carabina, de pie/agachado y mirando arriba/abajo en ambas cámaras, mantuvieron el contacto de las palmas con un error máximo inferior a 0.5 mm.
