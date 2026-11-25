# Colorimetría de SCRAP

Paleta del entorno: fábrica industrial low-poly abandonada, materiales desgastados, vegetación viva y sombras suaves. Aplicada al exterior y a las cuatro zonas; los colores de personajes, enemigos, rarezas e interfaces conservan su semántica propia.

| Color | Código | Uso |
|---|---|---|
| Azul grisáceo | #75869E | Maquinaria, pintura y estructuras metálicas |
| Gris lavanda | #9392A8 | Concreto, edificios y variaciones de suelo |
| Marfil envejecido | #C9C3AF | Paneles y señalización |
| Naranja óxido | #B97850 | Corrosión localizada y pintura industrial |
| Carbón azulado | #303943 | Asfalto, caucho y estructuras oscuras |
| Verde hoja | #70A84F | Vegetación principal y pasto vivo |
| Verde claro | #96BD62 | Brotes y hojas iluminadas |
| Verde profundo | #416447 | Arbustos y vegetación en sombra |
| Oliva seco | #92905A | Hierba seca, sedimento y plantas envejecidas |
| Turquesa tecnológico | #32DFC0 | Energía activa e interacción |
| Ámbar | #FFBF47 | Luminarias y advertencias |

## Aplicación

- Los materiales conservan sus texturas y desgaste. Las pinturas de maquinaria con verde incorporado en la textura usan la variante gris existente del mismo acabado desconchado.
- Los materiales de follaje con verde incorporado y el asfalto texturizado utilizan tintes compensados: multiplicarlos directamente por el color de la tabla los oscurecería demasiado. El color final depende también de la textura, exposición y luz.
- Los prototipos de detalle del terreno NucleoGround usan verdes hoja/profundo y oliva seco. Se conservan la distribución de vegetación y los huecos de interiores.
- Acabados con poco brillo; óxido localizado, turquesa reservado a tecnología y ámbar a focos y advertencias.
- Perfiles ExteriorDystopiaVolume y DarkIndustrial: saturación +5, contraste 5 y exposición +0.12. El ciclo adapta estos valores de forma moderada por la noche.
- Luz exterior con sombras suaves y fuerza 0.72. Dos luces de rebote suaves sin sombras por interior ayudan a leer los materiales sin eliminar las zonas oscuras.
- Las luces de galería del núcleo mantienen un tono cálido neutro; el reactor usa turquesa.
- ExteriorDayNightCycle aplica la misma dirección cromática durante la ejecución. Se mantienen cinco minutos por fase y la transición de treinta segundos.
- El estado activo del tutorial de la linterna usa el turquesa de la paleta.

## Verificación

Compilación de Unity completada sin errores. Revisión de cinco vistas con la cámara del jugador y su posprocesado. Prueba en Play de ambas fases del ciclo: intensidad principal 2.2 de día / 0.84 de noche, sombras suaves y cinco minutos por fase. Se restauraron la cámara y la fase después de las capturas, y se salió de Play.

No se modificaron la distribución de las zonas, el respawn ni las mecánicas de los puzzles como parte de este cambio.