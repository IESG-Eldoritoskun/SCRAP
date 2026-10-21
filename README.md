# SCRAP

Proyecto de Unity de un juego 3D de puzzles protagonizado por un robot.

## Abrir el proyecto

1. Instala Git LFS y ejecuta `git lfs install` antes de clonar.
2. Clona este repositorio y ejecuta `git lfs pull` si faltan los archivos grandes.
3. Desde Unity Hub, agrega la carpeta del repositorio y abre el proyecto con Unity **6000.4.8f1**.
4. Espera a que Unity restaure los paquetes e importe los assets.
5. Abre `Assets/Scenes/Zone01_Taller.unity`.

La zona 1 contiene una propuesta visual del taller con área de reactivación, almacenamiento, espacio para un puzzle y pasarela elevada. Las interacciones del puzzle están pendientes.

## Archivos del proyecto

- `Assets/`: escenas, scripts, modelos, materiales y sus archivos `.meta`.
- `Packages/` y `ProjectSettings/`: dependencias y configuración de Unity.
- `AgentScripts/workshop-dependencies.txt`: lista de archivos necesarios para el taller.
- `AgentScripts/CollectWorkshopDependencies.ps1`: revisión de dependencias por GUID, incluidas referencias de importación y renderizado.
- `WorkshopPreview.png`: vista general del taller.

`Library/`, `Temp/`, `Logs/`, ajustes personales y respaldos locales están excluidos. Los modelos, texturas, audio y otros binarios se almacenan con Git LFS.

Esta rama agrega únicamente el taller y sus dependencias (aproximadamente 485 MiB), además de los archivos que ya estaban en la rama base. Los otros packs del proyecto local no se incluyen. `.gitignore` contiene una selección explícita de assets; si agregas nuevos recursos al taller, actualiza esa selección antes de subirlos.

Los assets de terceros conservan sus licencias originales. Este repositorio no concede derechos de redistribución adicionales sobre esos assets.
