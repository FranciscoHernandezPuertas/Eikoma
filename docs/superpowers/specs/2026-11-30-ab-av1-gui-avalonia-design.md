# AB-AV1 GUI 2.0 — rediseño en Avalonia

Fecha: 2026-11-30 · Estado: borrador para aprobación

## 1. Intención

Sustituir `AB-AV1-GUI.py` (customtkinter, una ventana, ~1.570 líneas) por una app de
escritorio nativa para Windows, Linux y macOS que convierta **carpetas de series
enteras a AV1 sin nadie delante**: toda la noche o mientras el usuario está fuera.

Lo que hace especial a esta app frente al script:

- **Se puede parar y retomar entre sesiones.** Si una carpeta va por el archivo 8 y el
  usuario pausa, cierra, apaga, enciende y vuelve a abrir, la cola sigue en el 9.
- **No se queda bloqueada esperando a nadie.** Las decisiones que hoy son popups pasan
  a ser reglas configurables.
- **Busca siempre la mejor calidad posible** para el VMAF objetivo, también en el modo
  rápido HEVC por GPU (incluida AMD, cuyo codificador tiene peor calidad de serie).
- **Usa los mismos temas que Vine Orb Desktop** (`D:\Proyectos\vine-dashboard\desktop`):
  las 68 paletas, las 44 variantes claro/oscuro de los temáticos y su decoración,
  adaptadas a esta interfaz.
- Se instala con instaladores propios en los tres sistemas.

## 2. Lo que hace hoy el script (referencia de paridad)

- Selección de un archivo o una carpeta (recursiva, extensiones mp4/mkv/avi/mov/webm).
  El escaneo **omite** los vídeos que ya tienen salida (`X.av1.mkv` o
  `X.av1-VMAF<n>-P<n>.mkv`) y las propias salidas.
- `ab-av1 auto-encode -i X --preset P --min-vmaf V [--gpu]`. **`--gpu` no existe en
  ab-av1 0.12**: con "gpu" el proceso fallaba.
- **CRF no encontrado** → popup con 30 s de cuenta atrás: usar el último CRF, reintentar
  con VMAF−1 (por defecto al agotar el tiempo) o cancelar.
- **Error de metadatos/adjuntos** (`invalid default display window`, `could not write
  header`, …) → popup con 30 s: limpiar adjuntos con ffmpeg en 3 intentos escalonados
  (copiar v/a/s + capítulos + metadatos → `-map 0 -map -0:t` → recodificar a x264 crf 18)
  y reintentar, u omitir.
- Nombres con `«»` → copia temporal con `[]` (problema de codificación de Python, no de
  ab-av1).
- Renombrado final a `nombre.av1-VMAF<vmaf>-P<preset>.mkv`. Se hacía buscando "el
  `.av1.mkv` más reciente de la carpeta" 15 s después: frágil.
- Idioma ES/EN y modo claro/oscuro/sistema.

## 3. Objetivos

1. **Cola persistente** con reanudación por archivo tras cierre, apagado o fallo.
2. **Motor de dos fases**: búsqueda de calidad y luego codificación, con el resultado de
   la búsqueda guardado en la cola.
3. **Funcionamiento desatendido** con reglas, acción final y avisos.
4. **GPU**: aprovechar RTX 3000+ y RX 6000+ (decodificación por GPU con AV1 por CPU) y
   la codificación AV1 por hardware donde exista (RTX 4000+, RX 7000+, Intel Arc).
5. **Modo rápido HEVC por GPU** opcional, con búsqueda de VMAF propia y ajustes de
   máxima calidad.
6. **Temas de Vine Orb**: paletas y decoración de los temáticos.
7. **Instaladores** para Windows, Linux y macOS, con ab-av1 y ffmpeg incluidos.

## 4. No objetivos

- Reanudar **a mitad de un archivo**. Si se corta durante la codificación, ese archivo
  vuelve a empezar su codificación; la búsqueda ya hecha se conserva.
- HEVC por CPU (x265), VP9, x264 como salida.
- Codificación por trozos y en paralelo al estilo Av1an.
- Android, iOS, Windows ARM64 y Linux ARM64 en esta versión.
- Más idiomas que ES/EN en esta versión (la estructura sí lo admite).

## 5. Anti-objetivos (fracaso aunque "funcione")

- Perder o sobrescribir un original sin comprobar antes la salida.
- Dejar un archivo a medias **con el nombre final** (el escáner lo daría por hecho).
- Que una tanda nocturna se detenga esperando un clic.
- Bajar la calidad sin que se vea: si una regla rebaja el VMAF, queda registrado, se
  ve en la cola y va en el nombre del archivo.
- Que el modo HEVC por GPU se use sin saber que ocupa más que AV1.

## 6. Enfoques considerados

| | Enfoque | A favor | En contra |
|---|---|---|---|
| A | Envolver `ab-av1 auto-encode` y leer su log (como hoy) | Mínimo código | Al reanudar repite la búsqueda; datos pobres para reglas y gráfica |
| **B** | **Separar `crf-search` y `encode`, con el CRF guardado en la cola** | Reanudar se salta la búsqueda; eventos JSON limpios; el modo HEVC encaja con el mismo flujo | Algo más de código que A |
| C | Motor propio completo sin ab-av1 | Control total | Reimplementar y mantener lo que ab-av1 ya hace bien |

**Elegido: B** (decisión del usuario).

Comprobación hecha con ab-av1 0.12 y ffmpeg local: `crf-search --stdout-format json`
emite un evento por muestra (`sample-encode-done` con `crf`, `vmaf`,
`predicted_encode_size`, `predicted_encode_percent`, `from_cache`) y un evento final
(`crf-search-error` con su mensaje o el de éxito).

**Refinamiento del enfoque para codificadores por hardware** (decisión mía). Con
`-e hevc_amf`, ab-av1 genera **el mismo archivo para cualquier CRF**, con o sin
`--enc rc=cqp` (probado con una RX 6950 XT: VMAF y tamaño idénticos a CRF 30 y 45). No
traduce el CRF al QP de AMF. Por eso:

- **CPU (SVT-AV1)** → `ab-av1 crf-search` + `ab-av1 encode --crf X`.
- **Cualquier codificador por hardware** (`*_amf`, `*_nvenc`, `*_qsv`, AV1 o HEVC) →
  búsqueda propia de QP + codificación con ffmpeg directamente.

Un único camino para todo el hardware evita depender de que ab-av1 traduzca bien el
CRF de cada fabricante, cosa que no se puede verificar sin las tarjetas.

## 7. Diseño

### 7.1 Estructura y stack

Mismo stack que Vine Orb Desktop, para poder portar sus temas e instaladores casi tal cual:
.NET 10, Avalonia 12, SukiUI 7, CommunityToolkit.Mvvm, xUnit.

```
AbAv1Gui.slnx
src/AbAv1Gui.Core/        modelo de cola, parser de eventos, reglas, búsqueda de QP,
                          nombres y escáner (sin Avalonia; testeable)
src/AbAv1Gui.Desktop/     app Avalonia (vistas, servicios de SO, temas)
src/AbAv1Gui.Setup*/      instalador Windows (portado de VineOrb.Setup, .Engine y .Pack)
installers/linux|macos/   nfpm.yaml, .desktop, Info.plist (portados)
tests/AbAv1Gui.Core.Tests/
.github/workflows/release.yml
```

El `.py`, `build.cmd` y `build.sh` se eliminan; quedan en el historial de git.
`ab-av1.exe` y `ffmpeg.exe` pasan a `.gitignore` y la CI los descarga.

Datos de usuario en la carpeta estándar de cada SO (`%APPDATA%\AB-AV1-GUI`,
`~/.config/ab-av1-gui`, `~/Library/Application Support/AB-AV1-GUI`):
`settings.json`, `queue.json`, `history.jsonl` y `logs/<archivo>.log`.

### 7.2 Cola persistente y reanudación

Estados de cada elemento:

```
Pendiente → Buscando → Codificando → Verificando → Hecho
                 ↘ Fallido · Omitido(motivo) · NoCompensa
```

Cada elemento guarda: ruta, perfil aplicado, codificador, VMAF objetivo efectivo
(tras las reglas), CRF/QP encontrado, intentos, tamaños, tiempos y motivo de fallo.

- `queue.json` se reescribe **en cada cambio de estado** de forma atómica (escribir
  `queue.json.tmp` y renombrar). Si un corte deja el archivo dañado, la app cae al
  `.bak` anterior.
- La salida se escribe siempre con un nombre temporal (`<final>.partial.mkv`) y solo se
  renombra al nombre final tras verificarla. **Nunca queda un archivo a medias con el
  nombre final.**
- Al arrancar, cualquier elemento en *Buscando* o *Codificando* vuelve a *Pendiente*: se
  borra su `.partial.mkv` y **se conserva el CRF/QP** si ya estaba encontrado, así que
  pasa directo a codificar. La caché de muestras de ab-av1 (`--cache`, activa por
  defecto) abarata además las búsquedas interrumpidas.
- Si al arrancar hay una cola sin terminar, la app ofrece **Reanudar** o
  **Descartar**. La opción "Al iniciar sesión, abrir y reanudar" lo hace solo.

Controles:

- **Pausar al terminar este archivo**: es la forma segura de apagar.
- **Pausar ahora**: suspende el árbol de procesos (Windows `NtSuspendProcess` en
  ab-av1/ffmpeg y sus hijos; Unix `SIGSTOP` al grupo). Si se cierra la app en pausa,
  el archivo vuelve a *Pendiente* al reabrir.
- **Detener**, saltar el archivo, reordenar arrastrando, reintentar los fallidos.

### 7.3 Motor (enfoque B)

**Ruta CPU (SVT-AV1).**

1. `ab-av1 crf-search -i X --preset P --min-vmaf V [--max-encoded-percent M]
   [--enc-input hwaccel=…] --temp-dir T --stdout-format json`. Cada evento alimenta la
   gráfica CRF↔VMAF en vivo.
2. `ab-av1 encode -i X --crf C --preset P -o <final>.partial.mkv`, con el progreso
   (%, fps, ETA) leído de su salida.

Los procesos se lanzan con `ProcessStartInfo.ArgumentList` y salida UTF-8. Con eso
desaparece el problema de `«»` (era de Python). **Por decisión mía** se mantiene un
recurso de emergencia: si ab-av1 o ffmpeg fallan con un error de ruta, el archivo se
reintenta a través de un enlace duro o una copia con nombre ASCII en la carpeta temporal.

**Ruta hardware (búsqueda propia).**

1. Se extraen *N* muestras de 20 s repartidas por el vídeo (misma regla que ab-av1:
   una cada 12 min y como mínimo 1), copiando sin recodificar desde un fotograma clave.
2. Búsqueda binaria del **QP más alto** cuya media de VMAF (ffmpeg `libvmaf`, todos los
   hilos) alcance el objetivo, dentro del rango del codificador (AMF/NVENC 0–51).
3. Tamaño previsto = tamaño de las muestras escalado a la duración. Se aplica el
   mismo límite *max-encoded-percent*.
4. Codificación completa con ffmpeg al QP encontrado, copiando audio, subtítulos,
   capítulos y metadatos como hace ab-av1.

La búsqueda emite **los mismos eventos internos** que el parser de ab-av1, así que la
cola, la gráfica y las reglas no distinguen entre rutas.

**Ajustes de máxima calidad para hardware** (fijos, no expuestos como opción). Siempre
10 bits (`p010le`, perfil `main10` en HEVC).

- AMF: `-usage transcoding -quality quality -rc cqp -qp_i Q -qp_p Q -high_motion_quality_boost_enable 1`,
  más `-qp_b Q` en AV1 (`hevc_amf` no lo admite).
  - Medido en una RX 6950 XT: `-preanalysis` falla con 10 bits ("Invalid argument") y en 8 bits dio VMAF ~55
    con el mismo tamaño.
  - `-vbaq` lo desactiva el propio AMF con `-rc cqp`.
- NVENC: `-preset p7 -tune hq -multipass fullres -rc constqp -qp Q -spatial-aq 1
  -temporal-aq 1 -bf 4 -b_ref_mode middle` (nombres con guion, como los lista ffmpeg).
- QSV: `-preset veryslow -global_quality Q`. `-look_ahead` no existe para `hevc_qsv` ni para `av1_qsv`
  en ffmpeg.
- La detección prueba cada codificador **con estos mismos ajustes**, no solo con `-c:v`.

### 7.4 GPU: detección y modos

- **La capacidad se comprueba probando, no por el nombre de la tarjeta.** Al arrancar
  (y con un botón "Volver a detectar"), la app codifica 1 fotograma sintético con cada
  candidato (`av1_amf`, `av1_nvenc`, `av1_qsv`, `hevc_amf`, `hevc_nvenc`, `hevc_qsv`) y
  prueba la decodificación por hardware (`d3d11va`/`cuda` en Windows,
  `vaapi`/`cuda` en Linux, `videotoolbox` en macOS). El nombre de la tarjeta (WMI,
  `/sys/class/drm` o `system_profiler`) solo se muestra.
- Modos que ofrece el selector según lo detectado:
  - **AV1 · CPU** (por defecto): **codificación y decodificación por CPU**, siempre
    disponible en cualquier equipo. La decodificación es un selector aparte:
    **CPU** (por defecto) o **GPU** (`--enc-input hwaccel=…`), que solo aparece si la
    prueba pasa. Si la decodificación por GPU falla en un archivo, ese archivo se
    reintenta solo con decodificación por CPU.
  - **AV1 · GPU**: solo si la prueba de `av1_*` pasa (RTX 4000+, RX 7000+, Arc). Lleva
    un aviso: "más rápido, archivos algo mayores que con CPU para el mismo VMAF".
  - **HEVC · GPU (modo rápido)**: opcional, solo si la prueba de `hevc_*` pasa (RTX
    3000+, RX 6000+). Lleva un aviso de tamaño mayor y, en AMD, otro de calidad.
- En el equipo del usuario (RX 6950 XT): AV1 por CPU con decodificación GPU, más
  HEVC por GPU.

### 7.5 Reglas para funcionar desatendido

**Valores por defecto = los de ab-av1** (decisión del usuario): **VMAF mínimo 95**,
**tamaño máximo 80 %** del original (`--max-encoded-percent`) y **preset 8**. El script
antiguo usaba VMAF 99; ya no.

Configurables por perfil. Si el usuario está delante, sale un aviso no bloqueante con
cuenta atrás (como hoy). Si nadie responde, se aplica la regla.

| Situación | Regla por defecto |
|---|---|
| No hay CRF/QP que cumpla el VMAF | Bajar el VMAF de 1 en 1 hasta un **suelo** (por defecto objetivo−3). Después, `Omitido(VMAF)` o usar el mejor encontrado (configurable) |
| El mejor resultado supera *max-encoded-percent* | `NoCompensa`: el original se queda; se registra el ahorro previsto |
| Error de metadatos o adjuntos | Limpiar adjuntos (los 3 métodos escalonados del script) y reintentar; el temporal limpio va a la carpeta temporal y se borra al acabar |
| Otro error | `Fallido` con log; la cola continúa |
| Disco de destino con poco espacio (< tamaño previsto × 1,2) | Pausar la cola y avisar |

La distinción entre "no llega al VMAF" y "no compensa por tamaño" sale del evento
JSON (el VMAF y el porcentaje de cada muestra). El script las confundía.

### 7.6 Salida, verificación y originales

- Nombre configurable con plantilla. Por defecto (compatible con el script):
  `{nombre}.av1-VMAF{vmaf}-P{preset}.mkv`; HEVC: `{nombre}.hevc-VMAF{vmaf}-Q{qp}.mkv`.
  Si una regla bajó el VMAF, el nombre lleva el VMAF realmente alcanzado.
- Destino: la misma carpeta (por defecto) o una carpeta espejo que replica el árbol.
- El escáner considera "ya hecho" los patrones antiguos (`.av1.mkv`,
  `.av1-VMAF*-P*.mkv`), los nuevos (incluido `.hevc-…`) y lo que el historial registra.
- **Verificación** antes de renombrar: la duración no difiere en más de 1 s del original,
  hay las mismas pistas de audio y subtítulos, y ffprobe lee el archivo sin errores.
- **Originales a la papelera** (opción, desactivada por defecto): solo si la
  verificación pasa. Se usa la papelera del SO (Windows `FileSystem.DeleteFile` con
  `RecycleOption.SendToRecycleBin`; Linux especificación freedesktop Trash; macOS
  `NSFileManager trashItemAtURL`), nunca un borrado definitivo.

### 7.7 Funciones desatendidas y de comodidad

- **Acción al terminar la cola**: nada, cerrar la app, suspender, hibernar o apagar.
  Antes de ejecutarla hay un aviso cancelable de 60 s.
- **Horario**: solo procesar dentro de una franja (p. ej. 01:00–08:00). Fuera de ella,
  "pausar al terminar el archivo".
- **Pausar cuando use el PC**: si hay actividad de teclado o ratón, prioridad de proceso
  muy baja o pausa (configurable). Se reanuda tras X min de inactividad. Windows:
  `GetLastInputInfo`; macOS: `HIDIdleTime`; Linux: org.freedesktop.ScreenSaver o
  XScreenSaver. Si no hay forma de saberlo, la opción aparece deshabilitada con su
  explicación.
- **Despertar el PC para empezar** (solo Windows en esta versión): tarea programada con
  *WakeToRun* que abre la app con `--resume`. En Linux y macOS hace falta root
  (`rtcwake`/`pmset`), así que se documenta como no disponible.
- **Iniciar con el sistema** y "abrir y reanudar la cola al iniciar sesión".
- **Avisos**: notificación del escritorio y, opcionalmente, al móvil vía ntfy,
  Telegram o webhook de Discord, al terminar la cola, al fallar un archivo y al pausar
  por disco lleno.
- **Icono en la bandeja** con el progreso, y barra de progreso en la barra de tareas
  (Windows).
- **Carpetas vigiladas**: los episodios nuevos que aparecen en una carpeta vigilada
  entran solos en la cola con el perfil de esa carpeta.
- **Estimar antes de convertir**: ejecuta solo la búsqueda en toda la carpeta y muestra
  el ahorro previsto por archivo y en total. Los resultados se quedan en la cola, así que
  la conversión posterior se salta la búsqueda.
- **Perfiles**: conjuntos de preset, VMAF, suelo, codificador, audio (copiar u Opus),
  bajar a estéreo y *film-grain* de SVT. Incluidos: "Anime", "Imagen real" (film-grain)
  y "Rápido HEVC GPU". Se puede asignar un perfil a una carpeta.
- **Prioridad del proceso** (normal, baja o muy baja) y límite de hilos.
- **Carpeta temporal** para las muestras (p. ej. un SSD).
- **Comparador antes/después**: un fotograma del original y de la salida en el mismo
  instante, con un deslizador.
- **Historial y estadísticas**: espacio ahorrado por serie y en total, VMAF medio,
  tiempo por archivo y gráficas.
- Arrastrar y soltar archivos y carpetas, una sola instancia y atajos de teclado.

### 7.8 Interfaz

Ventana con barra lateral (como Vine Orb) y cuatro páginas:

```
┌──────────┬──────────────────────────────────────────────────────────┐
│ ▶ Cola   │ [+ Archivos] [+ Carpeta] [Estimar]   Perfil: Anime ▾      │
│ ◷ Histor.│ ┌ En curso ───────────────────────────────────────────┐   │
│ ⌂ Vigil. │ │ S01E09.mkv · Codificando 43% · 61 fps · ETA 0:12:40 │   │
│ ⚙ Ajust. │ │ CRF 28 → VMAF 95,3 · previsto 412 MB (38 %)         │   │
│          │ │  gráfica CRF↔VMAF (muestras)                         │   │
│          │ └─────────────────────────────────────────────────────┘   │
│          │  ✓ S01E01 … S01E08   ● S01E09   ○ S01E10 … S01E12        │
│          │ Total 9/12 · ahorrado 6,1 GB                              │
│          │ [⏸ Al terminar este] [⏸ Ahora] [⏹]   Al acabar: Apagar ▾ │
└──────────┴──────────────────────────────────────────────────────────┘
```

La página **Ajustes** incluye el selector de temas, que es el *Theme Hub* de Vine Orb
adaptado.

### 7.9 Temas

Se portan de Vine Orb Desktop:

- `VineThemes.cs` completo: las 68 paletas en sus grupos (Base, Naturales,
  Tradicionales, Estacionales, Urbanos, Artísticos y Temáticos), las 44 variantes
  claro/oscuro y "sistema".
- De `ThemeService.cs`: cómo se aplican los recursos (fondo, tarjeta, texto, primario,
  hover, borde), la decoración por temático (pinceles `Vine*Decor*`), la intensidad
  Sutil/Expresivo, el modo nativo/claro/oscuro y la fuente propia de cada temático.
- Las capas de decoración de `MainWindow.axaml`, recolocadas en la nueva ventana y
  detrás del contenido.
- `ThematicScenes` y `ThematicSceneLayer` para la transición al cambiar de página.
- `AutoThemeService` (tema según la hora del día) si se puede portar sin dependencias
  de Vine Orb (ver §9).

**Adaptación a esta app** (decisión mía): la tarjeta "En curso", la barra de progreso y
los puntos de la cola usan el primario y la variante del tema. En los temáticos, la
barra de progreso toma la tinta de decoración (`VineTxDecorBrush` o la equivalente del
tema).

### 7.10 Instaladores y CI

Se porta el sistema de Vine Orb:

- **Windows**: `Setup.exe` propio (C# + Avalonia, por usuario, con rollback), con
  `ab-av1.exe` y `ffmpeg.exe` dentro del payload.
- **Linux**: `.AppImage`, `.deb` y `.rpm` (nfpm), más `.tar.gz` portable.
- **macOS**: `.dmg` con la `.app` (arm64 y x64).
- GitHub Actions con una matriz por RID (`win-x64`, `linux-x64`, `osx-arm64`,
  `osx-x64`) que publica la app autocontenida, descarga ab-av1 y ffmpeg **con versión
  y SHA-256 fijados** en un archivo del repo y genera los instaladores.
- Requisito de ffmpeg: debe traer `libsvtav1`, `libvmaf` y los codificadores por
  hardware de la plataforma. ab-av1 publica binarios de Windows y Linux; para macOS se
  compila con `cargo` en la CI (ver §9).
- La app busca los binarios en este orden: carpeta de la app → ruta configurada en
  Ajustes → `PATH`. Muestra sus versiones en Ajustes.
- **Publicación** (decisión del usuario): en **GitHub Releases** de este repo
  (`FranciscoHernandezPuertas/AB-AV1-GUI`). Del `release.yml` de Vine Orb solo se porta
  el trabajo de escritorio; nada de Cloudflare, Vercel, extensión, Android ni web.
- **Autoactualización** (decisión del usuario): la app consulta la última release de
  GitHub (al arrancar y una vez al día, desactivable). Si hay una más nueva, ofrece
  actualizar. Nunca actualiza con la cola en marcha: espera a que esté pausada o vacía,
  y la cola se reanuda tras la actualización. En Windows se descarga `Setup.exe`, se
  comprueba su `.sha256` y se lanza en modo `/UPDATE` (portado de Vine Orb). En Linux y
  macOS se actualiza el AppImage o el `.tar.gz` portable. Con `.deb`, `.rpm` o `.dmg`,
  la app abre la página de la release.
- **Sin firma de código** (decisión del usuario). El README explica cómo abrir la app
  pese al aviso de SmartScreen en Windows y de Gatekeeper en macOS
  (clic derecho → Abrir, o `xattr -dr com.apple.quarantine`). Se puede añadir firma más
  adelante.

### 7.11 Pruebas

En `AbAv1Gui.Core.Tests` (xUnit):

- El parser de eventos JSON de ab-av1, con las líneas reales capturadas en este diseño.
- Las transiciones de la cola y la reanudación: estados intermedios al arrancar,
  conservación del CRF y borrado del `.partial`.
- La escritura atómica y la recuperación desde `.bak`.
- El escáner: patrones antiguos y nuevos, historial y nombres con `«»`.
- El motor de reglas: suelo de VMAF, "no compensa" y fallos de metadatos.
- La búsqueda de QP con un codificador falso (VMAF en función del QP).
- Las plantillas de nombre.

Prueba de integración (se omite si no están los binarios): clip sintético
`testsrc2` de 40 s por la ruta CPU de principio a fin y, si la prueba de GPU pasa, por
la ruta hardware.

### 7.12 Orden de construcción

Decisión mía: entra todo lo descrito, pero se construye por hitos. Cada hito deja una
app usable.

1. **Núcleo**: Core (cola, parser, reglas y escáner) con sus pruebas, ruta CPU,
   reanudación, pausas, verificación, papelera, acción al terminar y la ventana de Cola
   y Ajustes con las paletas.
2. **GPU**: detección por prueba, decodificación por GPU, búsqueda de QP propia, AV1 y
   HEVC por hardware.
3. **Temas completos**: decoración de los temáticos, transiciones, intensidad,
   modos y fuentes.
4. **Instaladores y actualización**: CI, Setup.exe, AppImage/deb/rpm, dmg y
   autoactualización.
5. **Extras**: horario, pausa por uso del PC, despertar el PC, avisos al móvil,
   carpetas vigiladas, Estimar, perfiles por carpeta, comparador, historial con
   gráficas, bandeja e inicio con el sistema.

## 8. Decisiones del usuario

- Rediseño completo en Avalonia, para Windows, Linux y macOS, con instaladores.
- Reanudación **por archivo** entre sesiones (no a mitad de archivo).
- Enfoque **B**.
- GPU para RTX 3000+ y RX 6000+. **HEVC por GPU como modo rápido opcional**, siempre
  buscando la máxima calidad; si no existe una herramienta como ab-av1 para HEVC, la
  hace la app.
- Temas: **paletas más la decoración de los temáticos** de Vine Orb.
- Opción de enviar los originales a la papelera tras verificar.
- Publicación en GitHub Releases, con autoactualización en la app.
- Sin firma de código, documentando cómo abrir la app.
- Valores por defecto los de ab-av1: VMAF 95, tamaño máximo 80 % y preset 8.
- Codificación y decodificación por CPU siempre disponibles; la GPU es opcional en
  ambas.

## 9. Lo que queda para quien lo construya

- Comprobar qué parámetros de AMF/NVENC/QSV acepta el ffmpeg incluido. Si uno no
  existe, quitarlo de la línea sin romper la búsqueda.
- Elegir las versiones fijadas de ffmpeg por plataforma (con svtav1, vmaf y hardware) y
  comprobar si ab-av1 tiene binario oficial para macOS.
- Qué partes de `ThemeService.cs` y `AutoThemeService` dependen de servicios de Vine Orb
  (ajustes, fuentes web, OLED) y cómo cortarlas.
- El formato exacto del progreso de `ab-av1 encode` con `--stdout-format json`.
- Los iconos (se reutiliza `icon.ico`; hacen falta los tamaños para Linux y macOS).
