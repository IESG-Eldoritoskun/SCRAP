# Materiales recuperables de robots

Los enemigos derrotados dejan piezas individuales del catálogo de mejoras, con su modelo 3D y un halo suave sobre el suelo. Acercarse y pulsar E recoge la pieza. Los robots de servicio conservan su función no hostil.

- Enemigo normal: dos piezas para fuerza, velocidad, capacidad o eficiencia.
- Pesado: cuatro piezas; la primera es un núcleo de habilidad, las otras tres son piezas de estadísticas.
- Probabilidades existentes conservadas: normales 60 % común, 25 % poco común, 11 % rara, 3,5 % épica y 0,5 % legendaria. Pesados 75 % rara y 25 % épica por pieza.
- Común: blanco grisáceo. Poco común: verde. Rara: azul. Épica: violeta. Legendaria: dorado. Los colores provienen de `ScrapUpgradeItem.RarityColor`, igual que en inventario.

`ScrapEnemyVitality` distribuye las piezas alrededor del enemigo, evitando atravesar paredes y buscando suelo sólido. `ScrapLostLoot` conserva el formato de guardado existente: las recompensas sin recoger se restauran como objetos y mantienen rareza/modelo. El contenedor de botín perdido por muerte del jugador conserva su comportamiento. Las recompensas nuevas usan `Add`, para notificar la adquisición al inventario y al sistema de ayuda; la recuperación del botín perdido sigue usando `RestoreLoot`.

`ScrapLootGlow` y el shader `SCRAP/Loot Rarity Halo` dibujan un halo vivo con pulso lento, columna de luz de entre 1,05 y 1,57 metros según rareza y chispas ascendentes. Usan colores HDR, transparencia aditiva y prueba de profundidad. El efecto respeta paredes y no necesita luces adicionales. Las partículas están limitadas a doce por objeto y se pausan al dejar de ser visibles. También se aplica a los objetos `ScrapUpgradePickup` ya colocados en el mapa; sus indicadores existentes reciben el mismo color de rareza. El material compartido se carga desde `Resources/ScrapWorld/LootGlow` y debe incluirse junto con su archivo meta.

Validado en Play con guardado aislado: dos recompensas normales, cuatro pesadas, daño repetido sin duplicación de botín, recogida por proximidad una sola vez, diez recompensas conservadas tras guardar/restaurar, los cinco colores, escala de los modelos y apoyo de los halos en el suelo. Revisión visual de las cinco columnas y emisión de partículas. C# y shader compilan correctamente. El archivo de partida real conserva su hash original.
