# SCRAP

Proyecto de Unity de un juego 3D de puzzles protagonizado por un robot.

## Abrir el proyecto

1. Instala Git LFS y ejecuta `git lfs install` antes de clonar.
2. Clona este repositorio y ejecuta `git lfs pull` si faltan los archivos grandes.
3. Desde Unity Hub, agrega la carpeta del repositorio y abre el proyecto con Unity **6000.6.7f1**.
4. Espera a que Unity restaure los paquetes e importe los assets.
5. Abre `Assets/Scenes/Zone01_Taller.unity`.

## Zona 2: planta de ensamblaje

Abre `Assets/Scenes/Zone02_Ensamblaje.unity`. Es una escena independiente de aproximadamente 24 x 28 m, con tres prensas, cintas transportadoras, pasarela de mantenimiento, acceso norte desde el taller, punto visual de sensor y salida al este.

Las cintas y prensas son elementos estáticos del escenario. El sensor y las puertas son referencias visuales pendientes de mecánicas; todavía no hay traslado automático entre escenas ni patrullas de drones. La zona 2 mantiene el ambiente industrial abandonado del taller.

`AgentScripts/zone02-dependencies.txt` enumera las dependencias detectadas por Unity. Las excepciones de `.gitignore` incluyen la escena nueva y sus recursos necesarios.

La zona 1 contiene una propuesta visual del taller con área de reactivación, almacenamiento, espacio para un puzzle y pasarela elevada. Las interacciones del puzzle están pendientes.

## Archivos del proyecto

- `Assets/`: escenas, scripts, modelos, materiales y sus archivos `.meta`.
- `Packages/` y `ProjectSettings/`: dependencias y configuración de Unity.
- `AgentScripts/workshop-dependencies.txt`: lista de archivos necesarios para el taller.
- `AgentScripts/CollectWorkshopDependencies.ps1`: revisión de dependencias por GUID, incluidas referencias de importación y renderizado.
- `WorkshopPreview.png`: vista general del taller.

`Library/`, `Temp/`, `Logs/`, ajustes personales y respaldos locales están excluidos. Los modelos, texturas, audio y otros binarios se almacenan con Git LFS.

Esta rama incluye las cuatro zonas y sus dependencias seleccionadas (aproximadamente 983 MiB), además de los archivos que ya estaban en la rama base. Los otros packs del proyecto local no se incluyen. `.gitignore` contiene una selección explícita de assets; si agregas nuevos recursos, actualiza esa selección antes de subirlos.

## Escenas disponibles

- `Assets/Scenes/Zone01_Taller.unity`: taller y tutorial.
- `Assets/Scenes/Zone02_Ensamblaje.unity`: planta de ensamblaje.
- `Assets/Scenes/Zone03_Reciclaje.unity`: reciclaje y plataformas.
- `Assets/Scenes/Zone04_NucleoEnergetico.unity`: núcleo energético y final.

Son escenas independientes. Sus puzzles tienen preparación visual y puntos reservados; la lógica jugable y las transiciones siguen pendientes. `Docs/Zone01_Puzzle_Layout.md` y los documentos equivalentes de las otras zonas describen cada propuesta.

`AgentScripts/workshop-dependencies.txt` reúne ahora las dependencias de las cuatro zonas. El recolector combina las listas exportadas por Unity con referencias por GUID y archivos incluidos por shaders. Las capturas de revisión, respaldos y scripts temporales quedan fuera de Git.

Los assets de terceros conservan sus licencias originales. Este repositorio no concede derechos de redistribución adicionales sobre esos assets.
