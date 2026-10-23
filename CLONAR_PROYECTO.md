# Abrir SCRAP desde GitHub

Usa Unity **6000.4.8f1** y Git LFS. El contenido del taller esta en la rama **esenaries**; main todavia no contiene estas escenas.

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

Abre la carpeta del proyecto desde Unity Hub con 6000.4.8f1. Espera a que termine de restaurar paquetes e importar assets. Abre `Assets/Scenes/Zone01_Taller.unity` desde Project.

No uses un ZIP como sustituto de estos comandos: puede contener punteros LFS en lugar de los binarios. Si un FBX o PNG tiene apenas unos 130 bytes y empieza con `version https://git-lfs.github.com/spec/v1`, falta descargar LFS. No edites ese puntero: ejecuta `git lfs pull`.

Si falla LFS, conserva el mensaje exacto: un error de autenticacion, cuota o archivo ausente requiere una solucion distinta. No hace falta subir Library, Temp, Logs ni el resto de packs que no usa la escena.

## Antes de subir otra escena

Incluye la escena, sus dependencias, los `.meta` y cualquier recurso referenciado por ProjectSettings o cargado desde codigo. La seleccion de `.gitignore` debe actualizarse para recursos nuevos. No basta con instalar LFS: los archivos deben entrar en un commit y el push debe terminar sin errores.
