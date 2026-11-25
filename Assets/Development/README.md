# Campo de pruebas de SCRAP

Abre `Dev_CombatLab.unity` o usa **SCRAP > Desarrollo > Abrir campo de pruebas** y pulsa Play.
El laboratorio inicia directamente mientras esté abierto; al cerrarlo se restaura la escena de inicio anterior del editor.
No forma parte de Build Settings y su jugador no tiene `ScrapSaveSystem`: no lee ni escribe la partida de campaña.

## Contenido

- Jugador, cámara, HUD, inventario y combate reales del Taller.
- Todas las habilidades y las cuatro armas desbloqueadas; 30 unidades de cada pieza de mejora.
- Linterna y emisor de energía equipados inicialmente. Usa I / Tab para elegir otros dos módulos.
- Tres blancos pasivos de 200 puntos, tres drones activos, un guardián y un artillero.
- Zona inicial protegida, coberturas, túnel oscuro, plataformas de salto de 0,65 / 1,2 / 1,8 / 2,4 metros, pasillo de agacharse y caja para empujar.
- NavMesh guardado junto a la escena.

## Atajos exclusivos del laboratorio

| Tecla | Acción |
|---|---|
| F6 | Restaura batería, integridad y piezas; permite recuperarse tras morir. |
| F7 | Reactiva los enemigos con salud completa, devuelve cajas y elimina botín temporal. |
| F8 | Alterna todas las habilidades entre nivel 1 y 5. |
| F9 | Regresa al punto inicial. |
| F10 | Muestra u oculta la ayuda. |

Los consumos, daño, recargas de habilidades y límite de dos módulos siguen siendo los reales del juego.
Las armas usan clic izquierdo; Q / C activan los módulos, F la linterna y Espacio el salto asistido.

## Revisión manual sugerida

Prueba cada arma contra los blancos cercanos y lejanos. Comprueba impactos, gasto de energía y derrota.
Acércate a los drones y pesados para comprobar persecución, daño, escudo y camuflaje; prueba el pulso cerca de ellos.
Compara salto y desplazamiento con módulos equipados y retirados, en ambos niveles.
Usa F6 y F7 para repetir sin volver a cargar la escena.

El creador del editor solo genera una escena nueva; se niega a sobrescribir una existente.
