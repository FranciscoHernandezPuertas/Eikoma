# Eikoma

**一コマに、美を。** · *Beauty in every frame.*

> Proyecto independiente: no es oficial ni está afiliado con ab-av1. Hasta la 2.0 se llamaba AB-AV1 GUI.

App de escritorio (Windows, Linux y macOS) para convertir carpetas de vídeo a AV1 con
[ab-av1](https://github.com/alexheretic/ab-av1) sin estar delante: toda la noche o mientras
estás fuera. Hecha con .NET 10, Avalonia 12 y SukiUI, con las paletas de Vine Orb.

## Qué hace

- **Cola que sobrevive a cierres y apagados.** Cada cambio de estado se guarda en disco.
  Si cierras la app o se apaga el equipo en el archivo 8, al volver sigue en el 9. Si se
  cortó a mitad de un archivo, ese archivo vuelve a codificarse sin repetir la búsqueda de calidad.
- **Búsqueda de calidad y codificación por separado.** Primero `ab-av1 crf-search` busca el CRF
  que da el VMAF objetivo, con gráfica en vivo. Después `ab-av1 encode` codifica a un `.partial.mkv`
  que solo recibe su nombre final tras verificarlo.
- **Reglas en vez de ventanas que esperan un clic:**
  - Si no se alcanza el VMAF, se baja de 1 en 1 hasta un suelo (por defecto 3 puntos).
  - Si el archivo no compensaría (más del 80 % del original), se deja tal cual.
  - Si fallan los adjuntos o metadatos, se limpian y se reintenta.
- **Verificación** de duración y pistas antes de dar el archivo por bueno. Opcionalmente, envía
  el original a la papelera, nunca lo borra de forma definitiva.
- **Pausar al terminar el archivo actual**, pausa inmediata (suspende ab-av1 y ffmpeg), detener,
  y acción al acabar la cola (cerrar, suspender, hibernar o apagar) con 60 s para cancelarla.
- **GPU opcional:** decodificación por GPU (si falla, sigue con CPU), AV1 por hardware (RTX 4000+, RX 7000+,
  Arc) y un **modo rápido HEVC** (RTX 3000+, RX 6000+) con búsqueda de VMAF propia: muestras de 20 s, cada QP
  medido con libvmaf, y los ajustes de máxima calidad de cada fabricante en 10 bits. La app averigua lo que
  tu GPU puede hacer probándolo, no por su nombre.
- Valores por defecto de ab-av1: **VMAF 95**, **tamaño máximo 80 %**, **preset 8**.
- 68 temas de Vine Orb con su variante clara u oscura, en español e inglés.

## Instalar

Descarga el instalador de tu sistema en [Releases](https://github.com/FranciscoHernandezPuertas/Eikoma/releases).
Todos traen ab-av1, ffmpeg y ffprobe; no hace falta instalar nada más.

| Sistema | Archivo | Actualización |
| --- | --- | --- |
| Windows | `…-win-x64-vX.Y.Z-Setup.exe` (por usuario, sin permisos de administrador) | Automática |
| Linux | `.AppImage` | Automática |
| Linux | `.deb` o `.rpm` | Abre la página de la versión nueva |
| Linux y macOS | `.tar.gz` portable, descomprimido en una carpeta tuya | Automática |
| macOS | `.dmg` (arm64 o x64) | Abre la página de la versión nueva |

Los instaladores **no están firmados**, así que el sistema avisa la primera vez. Los pasos
para abrirla de todos modos están en [docs/INSTALL.md](docs/INSTALL.md).

La app busca versiones nuevas al abrirse y una vez al día (se puede desactivar en Ajustes →
Actualizaciones). **Nunca actualiza con la cola en marcha**: espera a que pare, se reinicia y
la cola sigue donde estaba.

## Requisitos para compilar

- [.NET SDK 10](https://dotnet.microsoft.com/) o superior.
- `ab-av1`, `ffmpeg` y `ffprobe` (ffmpeg con `libsvtav1` y `libvmaf`), en uno de estos sitios:
  junto al ejecutable, en la carpeta indicada en Ajustes o en el `PATH`. Las versiones que
  incluyen los instaladores están en `installers/tools.json`.

## Compilar, ejecutar y probar

```powershell
dotnet build AbAv1Gui.slnx
dotnet run --project src/AbAv1Gui.Desktop
dotnet test
```

La prueba de integración convierte un clip sintético de principio a fin. Se omite sola si no
encuentra ab-av1, ffmpeg y ffprobe.

## Dónde guarda sus datos

| Sistema | Carpeta |
| --- | --- |
| Windows | `%APPDATA%\Eikoma` |
| Linux | `~/.config/eikoma` (o `$XDG_CONFIG_HOME/eikoma`) |
| macOS | `~/Library/Application Support/Eikoma` |

Ahí están `settings.json`, `queue.json` (con su copia `.bak`) y `logs/`, con un log por archivo.

## Reanudar

Al abrir la app con archivos pendientes, pregunta si reanudar o descartar. Con
`--resume` reanuda sin preguntar:

```powershell
Eikoma.exe --resume
```

## Publicar una versión

Sube un tag `vX.Y.Z` y `.github/workflows/release.yml` construye Windows, Linux y macOS,
comprueba ffmpeg, prueba el instalador de Windows y publica la release con un `.sha256` por
archivo. Desde Actions, "Run workflow" construye lo mismo sin publicar.

## Estado

Hechos los **hitos 1 (núcleo)**, **2 (GPU)**, **3 (temas)** y **4 (instaladores y
autoactualización)** del rediseño (`docs/superpowers/specs/`). Falta el hito 5: horario,
carpetas vigiladas, avisos al móvil, comparador e historial.
