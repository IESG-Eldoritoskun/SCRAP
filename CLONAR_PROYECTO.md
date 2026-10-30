# Abrir SCRAP desde GitHub

Usa Unity **6000.6.7f1** y Git LFS. El contenido de las cuatro zonas esta en la rama **esenaries**; main todavia no contiene estas escenas.

## Clon nuevo

```powershell
git lfs install
git clone --branch esenaries --single-branch https://github.com/IESG-Eldoritoskun/SCRAP.git
cd SCRAP
git lfs pull
git lfs fsck
```

Si ya clonaste el repositorio, guarda tus cambios antes de cambiar de rama:

```powershell
git lfs install
git fetch origin
git switch esenaries
git pull --ff-only
git lfs pull
git lfs checkout
git lfs fsck
```

Abre la carpeta del proyecto desde Unity Hub con 6000.6.7f1. Espera a que termine de restaurar paquetes e importar assets. Abre `Assets/Scenes/Zone01_Taller.unity` desde Project.

No uses un ZIP como sustituto de estos comandos: puede contener punteros LFS en lugar de los binarios. Si un FBX o PNG tiene apenas unos 130 bytes y empieza con `version https://git-lfs.github.com/spec/v1`, falta descargar LFS. No edites ese puntero: ejecuta `git lfs pull`.

Si falla LFS, conserva el mensaje exacto: un error de autenticacion, cuota o archivo ausente requiere una solucion distinta. No hace falta subir Library, Temp, Logs ni el resto de packs que no usan las cuatro escenas.

## Si aparecen los errores de importacion reportados

- `Could not create asset ... URP.png` o modelos que no importan: comprueba `git lfs pull` y `git lfs fsck`. Los PNG y FBX deben ser binarios reales, no archivos de punteros LFS.
- `CollectShaderKeywords` / `GetPromotedInputs` en `shdr_basic_01_part.shadergraph`: ese shader necesita `Assets/Shaders/Selection_Highlight.shadersubgraph` y su `.meta`.
- `Couldn't open include file TMPro_Properties.cginc`: deben estar los cuatro archivos `.cginc` de `Assets/TextMesh Pro/Shaders`, con sus `.meta`.
- `Missing types ... UniversalRenderPipelineGlobalSettings`: confirma Unity 6000.6.7f1 y URP / Shader Graph 17.6.0. No elimines los ajustes de URP ni cambies versiones de paquetes a ciegas. Este problema no se reproduce en el Editor local con esas versiones.
- `Missing Prefab Asset` al abrir `SampleScene.unity`: esa escena antigua contiene recursos fuera de la seleccion publicada. El taller preparado es `Zone01_Taller.unity`.
- `NoSubscription` de Unity AI: es un mensaje del asistente de IA, no una dependencia necesaria para visualizar el escenario.

Despues de actualizar el repositorio y descargar LFS, deja que Unity termine de importar. Si el error persiste, adjunta el primer error completo y las versiones de Editor y paquetes.

## Paquetes ausentes o errores CS0246 / CS0234 en PackageCache

Si `InputSystem`, `GenerateHLSL` o paquetes completos aparecen como ausentes aunque figuren en `Packages/manifest.json`, revisa `Logs/Editor.log`. Una restauracion incompleta de paquetes puede causar estos errores y dejar Unity Pipeline sin conexion.

Para regenerar el estado local de resolucion conservando un respaldo:

1. Cierra el Editor de Unity del proyecto.
2. Desde la raiz del proyecto, ejecuta:

```powershell
Move-Item -LiteralPath Library/PackageManager -Destination Library/PackageManager.before-repair
```

3. Abre el proyecto con Unity **6000.6.7f1** y espera a que Package Manager termine de restaurar y compilar.

Si ya existe `Library/PackageManager.before-repair`, usa otro nombre para el nuevo respaldo. No hace falta cambiar versiones de paquetes ni modificar los scripts de esos paquetes. Si vuelve a aparecer `EPERM` al renombrar un paquete, conserva el error completo de `Logs/upm.log` y `Logs/Editor.log` para revisar ese bloqueo concreto.

## Antes de subir otra escena

Incluye la escena, sus dependencias, los `.meta` y cualquier recurso referenciado por ProjectSettings o cargado desde codigo. La seleccion de `.gitignore` debe actualizarse para recursos nuevos. No basta con instalar LFS: los archivos deben entrar en un commit y el push debe terminar sin errores.
