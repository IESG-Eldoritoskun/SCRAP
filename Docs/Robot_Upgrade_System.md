# SCRAP — Sistema de mejoras, primera versión

Tab abre equipamiento, el robot en idle, sus estadísticas y dos espacios de habilidades. I abre el inventario y las instalaciones de mejoras. E recoge piezas.

La ayuda automática aparece una sola vez al recuperar el primer objeto. Las fichas pueden consultarse después con el botón ? AYUDA de ambas pantallas.

## Reglas

- Las piezas de fuerza, velocidad, capacidad y eficiencia son consumibles: una instalación exitosa concede una bonificación permanente durante la partida. No ocupan ranuras.
- Se pueden equipar dos habilidades cualesquiera a la vez. Equipar y retirar es seguro; la habilidad se conserva en el inventario.
- Todas las habilidades se mejoran con el mismo tipo de consumible: núcleo universal. Se elige un destino recuperado, equipado o no. Límite: nivel 5.
- El intento consume una pieza, tenga éxito o falle. Un fallo conserva todas las mejoras anteriores.
- Probabilidad por rareza: común 60 %, poco común 70 %, rara 80 %, épica 90 %, legendaria 95 %.
- Cada fallo suma 10 puntos porcentuales al siguiente intento, hasta un 95 %. El contador vuelve a cero al acertar. La pantalla muestra la probabilidad final antes de confirmar.
- No se aleatoriza la bonificación de un objeto. La rareza fija sus valores y probabilidad.

## Estadísticas

| Estadística | Común | Poco común | Rara | Épica | Legendaria | Límite acumulado |
|---|---:|---:|---:|---:|---:|---:|
| Fuerza | +5 % | +7,5 % | +10 % | +15 % | +20 % | +100 % |
| Velocidad | +3 % | +4,5 % | +6 % | +9 % | +12 % | +50 % |
| Capacidad | +5 | +7,5 | +10 | +15 | +20 | +100 unidades |
| Eficiencia | +2 % | +3 % | +4 % | +6 % | +8 % | 50 % de ahorro |

La capacidad adicional se recarga: instalar una celda no crea energía. La eficiencia reduce movimiento y habilidades; no modifica costes fijos de atajos. La fuerza mejora la rapidez de empuje de las cajas guiadas sin modificar la placa de presión.

## Habilidades iniciales

- Linterna: F. Nivel 1: 14 m y 0,08 energía/s. Nivel 2: 24 m y 0,06/s. Niveles siguientes: +3 m y −0,005/s por nivel. El ahorro global se aplica al consumo. Su mejora usa núcleos universales, sustituyendo la antigua mejora de 5 de batería.
- Asistente de salto: potencia Espacio un 25 % en nivel 1, +12,5 puntos por nivel hasta un 75 %. Consume 2 de energía por salto antes de eficiencia. Si falta energía, se conserva el salto normal.

## Integración y alcance

Catálogo: `Assets/World/RobotUpgrades`. Hay 27 definiciones editables y 12 recogibles de prueba distribuidos por el complejo. Los del Taller permiten probar el tutorial. Las recogidas son fijas; todavía no hay tablas de botín aleatorio.

Esta versión mantiene estadísticas, inventario y recogidas durante la partida. No incorpora guardado entre sesiones: al empezar una partida se vuelve al estado inicial, como el resto del progreso actual. Los valores requieren pruebas de equilibrio con las distancias y el consumo del mapa.
