# AB-AV1 GUI 2.0 — Hito 1 (núcleo): plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Una app Avalonia multiplataforma que convierte carpetas a AV1 por CPU con una cola persistente que se reanuda por archivo tras cerrar o apagar, reglas desatendidas, verificación, papelera opcional, acción al terminar y las 68 paletas de Vine Orb.

**Architecture:** `AbAv1Gui.Core` (sin Avalonia) contiene el modelo, los parsers, las reglas y el orquestador `QueueRunner`, que solo habla con el exterior mediante `IToolRunner` (procesos) e `IFileOps` (disco). Así todo el comportamiento se prueba con dobles. `AbAv1Gui.Desktop` implementa esas interfaces para cada SO y pinta la interfaz con SukiUI. Motor del enfoque B: `ab-av1 crf-search --stdout-format json` y después `ab-av1 encode --crf X -o <final>.partial.mkv`.

**Tech Stack:** .NET 10 (`net10.0`; compila con el SDK 11.0.100 instalado), Avalonia 12.1.4, Avalonia.Desktop 12.1.4, Avalonia.Fonts.Inter 12.1.4, SukiUI 7.0.1, CommunityToolkit.Mvvm 8.4.2, xunit 2.9.3, xunit.runner.visualstudio 3.1.5, Microsoft.NET.Test.Sdk 17.14.1, Xunit.SkippableFact 1.5.85.

**Spec:** `docs/superpowers/specs/2026-11-30-ab-av1-gui-avalonia-design.md` (§7.12 hito 1). Los hitos 2–5 (GPU, decoración de temas, instaladores y actualización, extras) tendrán su propio plan.

## Global Constraints

- Valores por defecto = los de ab-av1: **VMAF mínimo 95**, **max-encoded-percent 80**, **preset 8**. Suelo de VMAF = objetivo − **3**.
- Codificación y decodificación por CPU siempre disponibles (en el hito 1 son las únicas).
- Nunca se escribe una salida con su nombre final antes de verificarla. Se escribe a `<final sin .mkv>.partial.mkv`.
- `queue.json` se guarda de forma atómica (`.tmp` → renombrar; el anterior pasa a `.bak`) **en cada cambio de estado**.
- Los originales nunca se borran de forma definitiva: solo van a la papelera del SO, solo si está activada la opción (desactivada por defecto) y solo si la verificación pasa.
- Plantilla de nombre por defecto: `{name}.av1-VMAF{vmaf}-P{preset}.mkv`. `{vmaf}` es el VMAF alcanzado truncado a entero, compatible con el script antiguo.
- Extensiones de vídeo: `.mp4 .mkv .avi .mov .webm`.
- Los procesos se lanzan con `ProcessStartInfo.ArgumentList` y stdout/stderr en UTF-8. Nunca se compone una línea de comandos como texto.
- Carpeta de datos: Windows `%APPDATA%\AB-AV1-GUI`, Linux `~/.config/ab-av1-gui`, macOS `~/Library/Application Support/AB-AV1-GUI`.
- Binarios: `ab-av1`, `ffmpeg` y `ffprobe`. Se buscan en la carpeta de la app, luego en la ruta configurada en Ajustes y luego en `PATH`.
- Idiomas: `es` (por defecto) y `en`. Todo el texto visible sale de `Assets/i18n/{es,en}.json`.
- Commits en una rama `feat/avalonia-rewrite`, nunca en `main`.

## Review Focus

1. **Corte de luz mientras se escribe `queue.json`** → al arrancar se carga el `.bak` y la cola sigue. *Test en Tarea 2 (`Load_FallsBackToBak_WhenMainCorrupt`).*
2. **Archivo con salida a medias de una sesión anterior** (`.partial.mkv` existente) → se borra y el archivo se recodifica, pero sin repetir la búsqueda si ya tenía CRF. *Test en Tarea 3 (`NormalizeOnStartup_ResetsInFlight_KeepsCrf_ReturnsPartials`).*
3. **El escáner ve `X.partial.mkv` o `X.av1-VMAF95-P8.mkv`** → no se encola ninguno de los dos y el original `X.mkv` se considera hecho solo con la salida final. *Tests en Tarea 4.*
4. **El destino ya tiene un archivo con el nombre final** (de una tanda anterior) → no se sobrescribe; se añade ` (2)` al nombre. *Test en Tarea 4 (`Render_AvoidsExistingFile`).*
5. **"Failed to find a suitable crf" porque las muestras alcanzan el VMAF pero superan el 80 %** → `NoCompensa`, no se baja el VMAF. *Test en Tarea 6 (`AfterSearch_VmafReachedButTooBig_IsNotWorth`).*

---

## Estructura de archivos

```
.gitignore                                  (bin/obj, ab-av1*, ffmpeg*, ffprobe*, *.partial.mkv)
AbAv1Gui.slnx
Directory.Build.props                       (net10.0, Nullable, ImplicitUsings, Version 2.0.0)
src/AbAv1Gui.Core/
  Settings/AppSettings.cs                   AppSettings, EncodeProfile y enums
  Persistence/AtomicJsonStore.cs            carga y guardado atómico con .bak
  Queue/QueueItem.cs, EncodeQueue.cs        modelo y reanudación
  Naming/OutputNaming.cs                    plantilla, carpeta espejo, .partial, colisiones
  Naming/LibraryScanner.cs                  escaneo y detección de "ya hecho"
  Tools/AbAv1Events.cs, AbAv1Parser.cs      eventos y parser de stdout/stderr
  Tools/CommandBuilder.cs                   argumentos de ab-av1, ffmpeg y ffprobe
  Tools/IToolRunner.cs, IFileOps.cs         puertos al exterior
  Rules/RuleEngine.cs                       decisiones desatendidas
  Verify/MediaVerifier.cs                   parser de ffprobe y comprobación
  Runner/QueueRunner.cs                     orquestador
src/AbAv1Gui.Desktop/
  Program.cs, App.axaml(.cs), app.manifest, icon.ico (movido desde la raíz)
  Services/BinaryLocator.cs, ProcessToolRunner.cs, ProcessTree.cs
  Services/SystemFileOps.cs, PowerActions.cs, AppPaths.cs, Localizer.cs, TrExtension.cs
  Services/VineThemes.cs (portado), ThemeService.cs (solo paletas)
  ViewModels/ShellViewModel.cs, QueueViewModel.cs, SettingsViewModel.cs
  Views/MainWindow.axaml, QueueView.axaml, SettingsView.axaml
  Controls/CrfVmafChart.cs
  Assets/i18n/es.json, en.json
tests/AbAv1Gui.Tests/                       referencia Core y Desktop
  Fixtures/crf-search-fail.jsonl, crf-search-ok.jsonl, encode-stderr.txt, ffprobe.json
```

---

### Tarea 1: Esqueleto de la solución

**Files:**
- Create: `AbAv1Gui.slnx`, `Directory.Build.props`, `.gitignore`, `src/AbAv1Gui.Core/AbAv1Gui.Core.csproj`, `src/AbAv1Gui.Desktop/AbAv1Gui.Desktop.csproj`, `src/AbAv1Gui.Desktop/{Program.cs,App.axaml,App.axaml.cs,app.manifest}`, `src/AbAv1Gui.Desktop/Views/MainWindow.axaml(.cs)`, `tests/AbAv1Gui.Tests/AbAv1Gui.Tests.csproj`, `tests/AbAv1Gui.Tests/SmokeTests.cs`
- Delete: `AB-AV1-GUI.py`, `build.cmd`, `build.sh`
- Move: `icon.ico` → `src/AbAv1Gui.Desktop/icon.ico` (como `ApplicationIcon` y como icono de la ventana)

**Interfaces:**
- Produces: proyectos que compilan. El namespace raíz es `AbAv1Gui.Core` / `AbAv1Gui.Desktop`. `App.axaml` carga `<sukiUi:SukiTheme ThemeColor="Blue"/>` y la ventana es `SukiWindow` con título "AB-AV1 GUI".

- [ ] **Step 1:** `git switch -c feat/avalonia-rewrite`.
- [ ] **Step 2:** Crea los archivos. El `.csproj` de Desktop es `WinExe` con `<BuiltInComInteropSupport>true</BuiltInComInteropSupport>` y referencia Core. El de tests referencia los dos.
- [ ] **Step 3:** Test `SmokeTests.CoreAssemblyLoads`: `Assert.Equal("AbAv1Gui.Core", typeof(AbAv1Gui.Core.Settings.AppSettings).Assembly.GetName().Name)`. Para que compile, crea `AppSettings` vacío. La Tarea 2 lo completa.
- [ ] **Step 4:** `dotnet build AbAv1Gui.slnx` → `Build succeeded`. `dotnet test` → 1 passed. `dotnet run --project src/AbAv1Gui.Desktop` abre una ventana vacía.
- [ ] **Step 5:** Commit `chore: esqueleto Avalonia y retirada del script Python`.

### Tarea 2: Ajustes, perfil y almacén atómico

**Files:**
- Create: `src/AbAv1Gui.Core/Settings/AppSettings.cs`, `src/AbAv1Gui.Core/Persistence/AtomicJsonStore.cs`
- Test: `tests/AbAv1Gui.Tests/SettingsTests.cs`, `tests/AbAv1Gui.Tests/AtomicJsonStoreTests.cs`

**Interfaces:**
- Produces:
```csharp
public enum FloorExhaustedAction { Skip, UseBest }
public enum AudioMode { Copy, Opus }
public enum OutputDestination { SameFolder, Mirror }
public enum ProcessPriority { Normal, BelowNormal, Idle }
public enum PostQueueAction { None, CloseApp, Sleep, Hibernate, Shutdown }
public sealed record EncodeProfile(
    string Name = "Anime", int Preset = 8, double MinVmaf = 95, int MaxEncodedPercent = 80,
    double VmafFloorDelta = 3, FloorExhaustedAction OnFloorExhausted = FloorExhaustedAction.Skip,
    AudioMode Audio = AudioMode.Copy, bool DownmixStereo = false, int FilmGrain = 0);
public sealed class AppSettings {   // propiedades get; set; con estos valores iniciales
    string Language = "es"; string Theme = "system"; string ThemeMode = "native";
    EncodeProfile Profile = new(); string OutputTemplate = "{name}.av1-VMAF{vmaf}-P{preset}.mkv";
    OutputDestination Destination = SameFolder; string? MirrorRoot; bool TrashOriginals = false;
    string? TempDir; ProcessPriority Priority = BelowNormal; int? Threads;
    string? ToolsDir; PostQueueAction PostAction = None; }
public sealed class AtomicJsonStore<T>(string path) where T : class {
    public T Load(Func<T> fallback); public void Save(T value); }
```
`Save` escribe `path.tmp`, hace flush a disco, copia el `path` existente a `path.bak` y mueve `.tmp` sobre `path`. `Load` usa `path`; si falta o no se puede deserializar, usa `path.bak`; si tampoco, `fallback()`. Usa System.Text.Json con `JsonStringEnumConverter` e indentación.

- [ ] **Step 1: Tests que fallan**
```csharp
[Fact] void Defaults_MatchAbAv1() { var p = new EncodeProfile();
  Assert.Equal(95, p.MinVmaf); Assert.Equal(80, p.MaxEncodedPercent); Assert.Equal(8, p.Preset); Assert.Equal(3, p.VmafFloorDelta);
  Assert.False(new AppSettings().TrashOriginals); }
[Fact] void SaveThenLoad_RoundTrips()            // guardar AppSettings con Preset=6 → Load → Preset 6
[Fact] void Load_FallsBackToBak_WhenMainCorrupt() // Save(a); Save(b); escribir "{{{" en path → Load devuelve a
[Fact] void Load_UsesFallback_WhenNothingExists()
```
En `Load_FallsBackToBak_WhenMainCorrupt`, tras `Save(a); Save(b)` el `.bak` contiene `a`. El test comprueba que se recupera `a`: se acepta perder solo el último cambio.
- [ ] **Step 2:** `dotnet test --filter "SettingsTests|AtomicJsonStoreTests"` → FAIL (no compila).
- [ ] **Step 3:** Implementa.
- [ ] **Step 4:** Mismo comando → 4 passed.
- [ ] **Step 5:** Commit `feat(core): ajustes con valores de ab-av1 y guardado atómico`.

### Tarea 3: Cola y reanudación

**Files:**
- Create: `src/AbAv1Gui.Core/Queue/QueueItem.cs`, `src/AbAv1Gui.Core/Queue/EncodeQueue.cs`
- Test: `tests/AbAv1Gui.Tests/EncodeQueueTests.cs`

**Interfaces:**
- Consumes: `EncodeProfile`.
- Produces:
```csharp
public enum ItemState { Pending, Searching, Encoding, Verifying, Done, Failed, Skipped, NotWorth }
public sealed class QueueItem {   // get; set; serializable
  Guid Id; string SourcePath; string ScanRoot; EncodeProfile Profile; ItemState State;
  double TargetVmaf; double? FoundCrf; double? FoundVmaf; double? PredictedPercent;
  string? PartialPath; string? OutputPath; string? Reason; int Attempts;
  long SourceSize; long? OutputSize; DateTimeOffset? StartedAt; DateTimeOffset? FinishedAt;
  string? CleanedInputPath; }
public sealed class EncodeQueue {
  public List<QueueItem> Items { get; set; } = new();
  public QueueItem Add(string sourcePath, string scanRoot, EncodeProfile profile, long size); // TargetVmaf = profile.MinVmaf; ignora rutas ya presentes (comparación de rutas completas)
  public IReadOnlyList<string> NormalizeOnStartup();  // devuelve rutas a borrar
  public QueueItem? NextPending();
  public bool HasUnfinished { get; }                   // algún Pending/Searching/Encoding/Verifying
  public void RetryFailed();                           // Failed → Pending, Attempts = 0, Reason = null
  public void Move(Guid id, int newIndex); }
```
`NormalizeOnStartup`: cada elemento en `Searching`, `Encoding` o `Verifying` pasa a `Pending`. Se devuelven su `PartialPath` y su `CleanedInputPath` (si no son null) y ambos se ponen a null. `FoundCrf` y `FoundVmaf` se conservan: así el archivo va directo a codificar.

- [ ] **Step 1: Tests**
```csharp
[Fact] void Add_UsesProfileVmaf_AndIgnoresDuplicates()
[Fact] void NormalizeOnStartup_ResetsInFlight_KeepsCrf_ReturnsPartials() // item Encoding, FoundCrf 28, PartialPath "x.partial.mkv" → Pending, FoundCrf 28, devuelve ["x.partial.mkv"], PartialPath null
[Fact] void NextPending_SkipsDoneAndFailed_InOrder()
[Fact] void HasUnfinished_FalseWhenAllTerminal()
[Fact] void RetryFailed_ResetsOnlyFailed()
```
- [ ] **Step 2:** `dotnet test --filter EncodeQueueTests` → FAIL.
- [ ] **Step 3:** Implementa.
- [ ] **Step 4:** → 5 passed.
- [ ] **Step 5:** Commit `feat(core): cola persistente con reanudación por archivo`.

### Tarea 4: Nombres de salida y escáner

**Files:**
- Create: `src/AbAv1Gui.Core/Naming/OutputNaming.cs`, `src/AbAv1Gui.Core/Naming/LibraryScanner.cs`
- Test: `tests/AbAv1Gui.Tests/OutputNamingTests.cs`, `tests/AbAv1Gui.Tests/LibraryScannerTests.cs`

**Interfaces:**
- Consumes: `AppSettings`, `QueueItem`.
- Produces:
```csharp
public static class OutputNaming {
  public static string FinalPath(QueueItem item, AppSettings s, double achievedVmaf, Func<string,bool> exists);
  public static string PartialPathFor(string finalPath);   // "a/b.av1-VMAF95-P8.mkv" → "a/b.av1-VMAF95-P8.partial.mkv"
  public static string OutputDirectory(QueueItem item, AppSettings s); }
public static class LibraryScanner {
  public static readonly string[] VideoExtensions = [".mp4", ".mkv", ".avi", ".mov", ".webm"];
  public static IReadOnlyList<string> Scan(string folder, IReadOnlySet<string> doneSources);
  public static bool IsGeneratedOutput(string fileName); }
```
Marcadores de plantilla: `{name}` (nombre del original sin extensión), `{vmaf}` (`(int)Math.Floor`), `{preset}`. Con `Mirror`, la carpeta es `MirrorRoot` + la ruta relativa de la carpeta del original respecto a `ScanRoot`, y se crea si no existe. Si el destino existe, se prueba `"{base} (2).mkv"`, `(3)`… hasta encontrar uno libre.

Salidas generadas (sin distinguir mayúsculas): `\.av1\.mkv$`, `\.av1-VMAF\d+-P\d+\.mkv$`, `\.hevc-VMAF\d+-Q\d+\.mkv$`, `\.partial\.mkv$`, `\.clean\.[^.]+$`. El escáner recorre la carpeta de forma recursiva y se queda con los vídeos que no son salidas generadas. Descarta los originales cuyo nombre sin extensión coincide con la base de alguna salida final de la **misma carpeta** (base = nombre sin el sufijo; un `.partial.mkv` no cuenta como hecho). También descarta los que están en `doneSources`. Devuelve la lista ordenada por ruta de forma natural (`S01E2` antes que `S01E10`).

- [ ] **Step 1: Tests**
```csharp
[Fact] void FinalPath_DefaultTemplate() // "D:/S/Ep «1».mkv", vmaf 95.7, preset 8 → "D:/S/Ep «1».av1-VMAF95-P8.mkv"
[Fact] void Render_AvoidsExistingFile()  // si existe → "... .av1-VMAF95-P8 (2).mkv"
[Fact] void PartialPathFor_InsertsPartial()
[Fact] void OutputDirectory_Mirror_ReplicatesTree() // ScanRoot "D:/In", fuente "D:/In/S1/a.mkv", MirrorRoot "E:/Out" → "E:/Out/S1"
[Fact] void Scan_SkipsOriginalsWithFinalOutput_AndGeneratedFiles() // a.mkv + a.av1-VMAF95-P8.mkv + b.mp4 + b.av1.mkv + c.mkv + c.partial.mkv + d.txt → solo c.mkv
[Fact] void Scan_NaturalOrder() // E10, E2, E1 → E1, E2, E10
[Fact] void Scan_SkipsDoneSources()
```
Los tests del escáner crean archivos vacíos en `Path.GetTempPath()/<guid>`.
- [ ] **Step 2:** `dotnet test --filter "OutputNamingTests|LibraryScannerTests"` → FAIL.
- [ ] **Step 3:** Implementa.
- [ ] **Step 4:** → 7 passed.
- [ ] **Step 5:** Commit `feat(core): nombres de salida y escáner compatible con salidas antiguas`.

### Tarea 5: Eventos de ab-av1 y constructor de comandos

**Files:**
- Create: `src/AbAv1Gui.Core/Tools/AbAv1Events.cs`, `AbAv1Parser.cs`, `CommandBuilder.cs`
- Create fixtures: `tests/AbAv1Gui.Tests/Fixtures/crf-search-fail.jsonl`, `crf-search-ok.jsonl`, `encode-stderr.txt` (copiar al output del test)
- Test: `tests/AbAv1Gui.Tests/AbAv1ParserTests.cs`, `CommandBuilderTests.cs`

**Interfaces:**
- Consumes: `EncodeProfile`, `AppSettings`.
- Produces:
```csharp
public abstract record AbAv1Event;
public sealed record SampleDone(double Crf, double Vmaf, long PredictedSize, double PredictedPercent, bool FromCache) : AbAv1Event;
public sealed record SearchDone(double Crf, double Vmaf, long PredictedSize, double PredictedPercent) : AbAv1Event;
public sealed record SearchError(string Message) : AbAv1Event;
public sealed record EncodeProgress(int Percent, double Fps, string Eta) : AbAv1Event;
public sealed record EncodeDone(double SizeMiB, int Percent) : AbAv1Event;
public static class AbAv1Parser {
  public static AbAv1Event? ParseStdout(string line);   // JSON: type sample-encode-done | crf-search-done | crf-search-error
  public static AbAv1Event? ParseStderr(string line);   // regex de progreso y de "Encoded"
  public static bool IsMetadataError(string line); }
public static class CommandBuilder {
  public static IReadOnlyList<string> CrfSearch(string input, EncodeProfile p, double targetVmaf, string tempDir, int? threads);
  public static IReadOnlyList<string> Encode(string input, EncodeProfile p, double crf, string output, int? threads);
  public static IReadOnlyList<IReadOnlyList<string>> CleanupAttempts(string input, string output, string containerFormat);
  public static IReadOnlyList<string> Probe(string input); }
```
Contenido de los fixtures (capturado con ab-av1 0.12):
- `crf-search-fail.jsonl`: las 7 líneas del intento con VMAF 95 sobre el clip sintético (6 `sample-encode-done` con VMAF 88,48/95,77/95,46/95,42/95,03/94,92 y porcentajes 39,7/162,2/150,5/144,2/139,3/138,2, y luego `{"message":"Failed to find a suitable crf","type":"crf-search-error"}`).
- `crf-search-ok.jsonl`: `{"crf":49.75,...,"type":"crf-search-done","vmaf":80.06023406982422}` (y la línea de muestra anterior).
- `encode-stderr.txt`:
```
[2026-11-30T19:22:55Z INFO  ab_av1::command::encode] encoding long.av1.mkv
[2026-11-30T19:23:12Z INFO  ab_av1::command::encode] 48%, 167 fps, eta 18 seconds
[2026-11-30T19:23:28Z INFO  ab_av1::command::encode] 95%, 170 fps, eta 2 seconds
Encoded 145.92 MiB (27%)
```
Regex del progreso: `(\d+)%, ([\d.]+) fps, eta (.+)$`. Regex de fin: `^Encoded ([\d.]+) MiB \((\d+)%\)`. Errores de metadatos (texto del script, sin distinguir mayúsculas): `invalid default display window`, `incorrect codec parameters`, `-1094995529`, `could not write header`.

Argumentos (sin el nombre del ejecutable):
- `CrfSearch`: `crf-search -i <in> --preset <P> --min-vmaf <V> --max-encoded-percent <M> --temp-dir <T> --stdout-format json`, más `--svt film-grain=<N>` si N>0 y `--svt lp=<threads>` si hay hilos.
- `Encode`: `encode -i <in> --crf <C> --preset <P> -o <out>`, más film-grain/lp igual que arriba, `--acodec libopus` si `Audio=Opus` y `--downmix-to-stereo` si se pide.
- Los números se formatean con `CultureInfo.InvariantCulture` (`95`, `27.5`).
- `CleanupAttempts`: los 3 comandos ffmpeg del script (`AB-AV1-GUI.py` líneas 1144-1153, 1189-1200 y 1227-1234), cada uno con `-y -i <in>` y la salida `<out>`. El segundo usa `-f <containerFormat>`.
- `Probe`: `-v error -print_format json -show_format -show_streams <in>`.

- [ ] **Step 1: Tests**
```csharp
[Fact] void ParseStdout_FailFixture_SixSamplesThenError()
[Fact] void ParseStdout_OkFixture_SearchDoneWithCrf49_75()
[Fact] void ParseStderr_Progress() // → EncodeProgress(48, 167, "18 seconds")
[Fact] void ParseStderr_EncodedLine() // → EncodeDone(145.92, 27)
[Fact] void ParseStdout_GarbageReturnsNull()
[Fact] void IsMetadataError_DetectsScriptPatterns()
[Fact] void CrfSearch_DefaultProfile_ExactArgs() // Assert.Equal(new[]{"crf-search","-i","in.mkv","--preset","8","--min-vmaf","95","--max-encoded-percent","80","--temp-dir","T","--stdout-format","json"}, …)
[Fact] void Encode_OpusDownmixGrain_ExactArgs()
[Fact] void Numbers_UseInvariantCulture() // con CultureInfo.CurrentCulture = es-ES, crf 27.5 → "27.5"
```
- [ ] **Step 2:** `dotnet test --filter "AbAv1ParserTests|CommandBuilderTests"` → FAIL.
- [ ] **Step 3:** Implementa.
- [ ] **Step 4:** → 9 passed.
- [ ] **Step 5:** Commit `feat(core): parser de eventos de ab-av1 y constructor de comandos`.

### Tarea 6: Motor de reglas

**Files:**
- Create: `src/AbAv1Gui.Core/Rules/RuleEngine.cs`
- Test: `tests/AbAv1Gui.Tests/RuleEngineTests.cs`

**Interfaces:**
- Consumes: `SampleDone`, `SearchDone`, `SearchError`, `EncodeProfile`.
- Produces:
```csharp
public sealed record SearchResult(IReadOnlyList<SampleDone> Samples, SearchDone? Done, SearchError? Error, int ExitCode);
public enum RuleAction { Encode, RetryLowerVmaf, Skip, NotWorth, CleanAndRetry, Fail }
public sealed record RuleDecision(RuleAction Action, double? Crf = null, double? Vmaf = null, double? NewTarget = null, string? Reason = null);
public static class RuleEngine {
  public static RuleDecision AfterSearch(SearchResult r, double currentTarget, EncodeProfile p);
  public static RuleDecision AfterFailure(int exitCode, IReadOnlyList<string> stderrTail, bool alreadyCleaned); }
```
Lógica de `AfterSearch`, en este orden:
1. Si hay `Done`, `Encode(Done.Crf, Done.Vmaf)`.
2. Si algún sample tiene `Vmaf ≥ currentTarget` y todos esos superan `p.MaxEncodedPercent`, `NotWorth` con el motivo "tamaño previsto X %" (el menor de esos porcentajes).
3. Si `currentTarget − 1 ≥ p.MinVmaf − p.VmafFloorDelta`, `RetryLowerVmaf(NewTarget: currentTarget − 1)`.
4. Si `OnFloorExhausted == UseBest`, se toma el sample de mayor VMAF entre los que tienen `PredictedPercent ≤ MaxEncodedPercent` y se devuelve `Encode(su crf, su vmaf)`. Si no hay ninguno, `NotWorth`.
5. En otro caso, `Skip` con el motivo "VMAF {target} no alcanzado".
6. Si no hay `Done` ni `Error` y `ExitCode != 0`, se delega en `AfterFailure`.

Lógica de `AfterFailure`: si alguna línea es error de metadatos y `!alreadyCleaned`, `CleanAndRetry`; en otro caso, `Fail` con el motivo "código {exitCode}: {última línea no vacía}".

- [ ] **Step 1: Tests** (los samples se construyen a mano; reutiliza los valores del fixture de fallo)
```csharp
[Fact] void AfterSearch_Done_Encodes()
[Fact] void AfterSearch_VmafReachedButTooBig_IsNotWorth() // fixture de fallo, target 95, max 80 → NotWorth
[Fact] void AfterSearch_VmafNotReached_LowersByOne() // samples con VMAF < 95 y % bajo → RetryLowerVmaf(94)
[Fact] void AfterSearch_FloorExhausted_Skip() // target 92, MinVmaf 95, delta 3 → Skip
[Fact] void AfterSearch_FloorExhausted_UseBest_PicksHighestVmafWithinSize()
[Fact] void AfterFailure_MetadataError_CleansOnce_ThenFails()
```
- [ ] **Step 2:** `dotnet test --filter RuleEngineTests` → FAIL.
- [ ] **Step 3:** Implementa.
- [ ] **Step 4:** → 6 passed.
- [ ] **Step 5:** Commit `feat(core): reglas desatendidas (suelo de VMAF, no compensa, limpieza)`.

### Tarea 7: Verificación de la salida

**Files:**
- Create: `src/AbAv1Gui.Core/Verify/MediaVerifier.cs`, fixture `tests/AbAv1Gui.Tests/Fixtures/ffprobe.json`
- Test: `tests/AbAv1Gui.Tests/MediaVerifierTests.cs`

**Interfaces:**
- Produces:
```csharp
public sealed record MediaInfo(TimeSpan Duration, int Video, int Audio, int Subtitle, string FormatName);
public static class MediaVerifier {
  public static MediaInfo Parse(string ffprobeJson);     // format.duration y conteo de streams por codec_type ("attachment" no cuenta)
  public static string? Check(MediaInfo source, MediaInfo output); }  // null = OK; si no, el motivo
```
`Check` falla si `|Δduración| > 1 s`, si `output.Video < 1`, o si el número de pistas de audio o de subtítulos no coincide. El fixture se genera con `ffprobe -v error -print_format json -show_format -show_streams` sobre un MKV con 1 vídeo, 2 audios, 1 subtítulo y 1 adjunto, creado con ffmpeg a partir de `testsrc2` y `sine`.

- [ ] **Step 1: Tests**: `Parse_CountsStreams_IgnoresAttachments`, `Check_OkWithin1s`, `Check_FailsOnDurationDiff`, `Check_FailsOnMissingAudio`.
- [ ] **Step 2:** `dotnet test --filter MediaVerifierTests` → FAIL.
- [ ] **Step 3:** Implementa.
- [ ] **Step 4:** → 4 passed.
- [ ] **Step 5:** Commit `feat(core): verificación de la salida con ffprobe`.

### Tarea 8: Orquestador `QueueRunner`

**Files:**
- Create: `src/AbAv1Gui.Core/Tools/IToolRunner.cs`, `src/AbAv1Gui.Core/Tools/IFileOps.cs`, `src/AbAv1Gui.Core/Runner/QueueRunner.cs`
- Test: `tests/AbAv1Gui.Tests/QueueRunnerTests.cs`, `tests/AbAv1Gui.Tests/Fakes.cs`

**Interfaces:**
- Consumes: todo lo de las Tareas 2–7.
- Produces:
```csharp
public enum Tool { AbAv1, Ffmpeg, Ffprobe }
public sealed record ToolResult(int ExitCode, IReadOnlyList<string> Stdout, IReadOnlyList<string> StderrTail); // las últimas 50 líneas de stderr
public interface IToolRunner {
  Task<ToolResult> RunAsync(Tool tool, IReadOnlyList<string> args, Action<string>? onStdout, Action<string>? onStderr, CancellationToken ct);
  void SuspendAll(); void ResumeAll(); }
public interface IFileOps {
  bool Exists(string path); long Size(string path); void Delete(string path);
  void Move(string from, string to); long FreeBytes(string directory); void Trash(string path);
  void EnsureDirectory(string path); string TempDir(); }
public sealed class QueueRunner(EncodeQueue queue, Func<AppSettings> settings, IToolRunner tools, IFileOps files, Action persist) {
  public event Action<QueueItem>? ItemChanged;
  public event Action<QueueItem, AbAv1Event>? Event;
  public event Action<string>? Log;
  public event Action? QueueFinished;                 // solo cuando no queda nada Pending (no al pausar ni al detener)
  public bool PauseAfterCurrent { get; set; }
  public bool IsPaused { get; }
  public Task RunAsync(CancellationToken ct);         // procesa NextPending() hasta acabar, pausar o cancelar
  public void PauseNow(); public void ResumeNow(); }
```
Ciclo de cada elemento. Se llama a `persist()` e `ItemChanged` **en cada cambio de estado**.
1. **Espacio libre.** Si `FreeBytes(dirSalida) < SourceSize × 1,2`, se registra en el log, se activa `PauseAfterCurrent = true` y el ciclo para sin tocar el estado del elemento (sigue en `Pending`).
2. **Búsqueda.** Si `FoundCrf` es null: estado `Searching`. Se ejecuta `CrfSearch` sobre `CleanedInputPath ?? SourcePath` en `settings.TempDir ?? files.TempDir()`. Se recogen los eventos de stdout y se aplica `RuleEngine.AfterSearch`.
   - `RetryLowerVmaf`: `TargetVmaf = NewTarget` y se vuelve al paso 2.
   - `Skip` / `NotWorth`: estado terminal con su motivo.
   - `CleanAndRetry`: paso 5.
   - `Fail`: `Failed`.
   - `Encode`: se guardan `FoundCrf` y `FoundVmaf`.
3. **Codificación.** Estado `Encoding`. `finalPath = OutputNaming.FinalPath(item, s, FoundVmaf, files.Exists)` y `PartialPath = PartialPathFor(finalPath)`; se persiste **antes** de lanzar `Encode`. Si el código de salida no es 0, se aplica `AfterFailure`.
4. **Verificación.** Estado `Verifying`. Se ejecuta `Probe` sobre el original y sobre el parcial y luego `MediaVerifier.Check`.
   - Si falla: se borra el parcial y el elemento pasa a `Failed` con el motivo.
   - Si pasa: `Move(partial, finalPath)`, `OutputPath`, `OutputSize`, estado `Done` y `FinishedAt`.
   - Si `TrashOriginals`, se llama a `Trash(SourcePath)`. Si `Trash` lanza una excepción, se registra en el log y el elemento sigue `Done`.
   - Se borra `CleanedInputPath` si existe.
5. **Limpieza de adjuntos.** `cleaned = <TempDir>/<nombre>.clean<ext>`. Se ejecuta `Probe` para saber el `FormatName` (el primer nombre antes de la coma). Se prueban las 3 variantes de `CleanupAttempts` en orden; vale la primera que acaba con código 0 y deja un archivo de más de 1 MiB. Entonces se asigna `CleanedInputPath` y se vuelve al paso 2 con `FoundCrf = null`. Si ninguna vale, `Failed`.
6. **Cancelación** (`ct`). Se mata el proceso (lo hace el `IToolRunner`). Se borran el parcial y el limpio y el elemento vuelve a `Pending` conservando `FoundCrf`. `RunAsync` termina sin lanzar `QueueFinished`.

Tras cada elemento: si `PauseAfterCurrent`, se pone `IsPaused = true`, `PauseAfterCurrent = false` y se sale. Cualquier excepción inesperada al procesar un elemento lo deja en `Failed` con `ex.Message` y la cola continúa.

`PauseNow` y `ResumeNow` delegan en `SuspendAll` y `ResumeAll` y cambian `IsPaused`.

Los dobles de `Fakes.cs`:
- `FakeTools` devuelve respuestas guionizadas por herramienta y primer argumento (`crf-search` devuelve las líneas de un fixture). Para `encode`, crea el archivo `-o` con 2 MiB, salvo que el guion indique error. Para `Probe`, devuelve el JSON del fixture.
- `FakeFiles` guarda en un diccionario los archivos existentes y sus tamaños, y en una lista las llamadas a `Trash`.

- [ ] **Step 1: Tests**
```csharp
[Fact] async Task HappyPath_SearchEncodeVerify_RenamesAndPersistsEachState() // estados vistos: Searching, Encoding, Verifying, Done; persist ≥ 4; existe el nombre final; no existe el parcial
[Fact] async Task ResumedItemWithCrf_SkipsSearch()                     // FoundCrf=28 → ningún crf-search ejecutado
[Fact] async Task VmafNotReached_RetriesDownToFloor_ThenSkips()        // 4 crf-search con objetivos 95, 94, 93, 92 → Skipped
[Fact] async Task TooBig_NotWorth_KeepsOriginal()
[Fact] async Task MetadataError_CleansAndRetries_ThenDone()            // encode falla 1 vez con "could not write header"
[Fact] async Task VerifyFails_DeletesPartial_MarksFailed()
[Fact] async Task Trash_OnlyWhenEnabledAndVerified()
[Fact] async Task PauseAfterCurrent_StopsBeforeNextItem()
[Fact] async Task Cancel_DuringEncode_RevertsToPendingAndDeletesPartial()
[Fact] async Task LowDisk_PausesWithoutTouchingItem()
[Fact] async Task QueueFinished_RaisedOnlyWhenNothingPending()
```
- [ ] **Step 2:** `dotnet test --filter QueueRunnerTests` → FAIL.
- [ ] **Step 3:** Implementa.
- [ ] **Step 4:** → 11 passed. `dotnet test` (todo) → verde.
- [ ] **Step 5:** Commit `feat(core): orquestador de la cola (búsqueda, codificación, verificación, reglas)`.

### Tarea 9: Procesos, binarios y operaciones de sistema

**Files:**
- Create: `src/AbAv1Gui.Desktop/Services/{AppPaths.cs,BinaryLocator.cs,ProcessTree.cs,ProcessToolRunner.cs,SystemFileOps.cs,PowerActions.cs}`
- Test: `tests/AbAv1Gui.Tests/BinaryLocatorTests.cs`, `tests/AbAv1Gui.Tests/IntegrationTests.cs`

**Interfaces:**
- Consumes: `IToolRunner`, `IFileOps`, `Tool`, `AppSettings`, `ProcessPriority`, `PostQueueAction`.
- Produces:
```csharp
public static class AppPaths { public static string DataDir { get; } public static string QueueFile => …"queue.json"; public static string SettingsFile => …"settings.json"; public static string LogsDir { get; } }
public static class BinaryLocator {
  public static string? Find(Tool tool, string? configuredDir, string appDir, string? pathEnv); // nombre con ".exe" en Windows
  public static string? Version(string exePath); } // primera línea de "--version" (ab-av1) o "-version" (ffmpeg y ffprobe)
public sealed class ProcessToolRunner(Func<AppSettings> settings) : IToolRunner;
public static class ProcessTree { public static IReadOnlyList<int> Descendants(int pid); public static void Suspend(int pid); public static void Resume(int pid); }
public sealed class SystemFileOps : IFileOps;
public static class PowerActions { public static bool IsSupported(PostQueueAction a); public static void Execute(PostQueueAction a); }
```
Detalles:
- **`ProcessToolRunner`.**
  - Arranca con `UseShellExecute=false`, `CreateNoWindow=true`, `StandardOutputEncoding` y `StandardErrorEncoding` en UTF-8 y `ArgumentList`.
  - Ajusta `PriorityClass` según `Priority`: `Normal`, `BelowNormal` o `Idle`.
  - Lee stdout y stderr línea a línea (`\r` también separa línea, porque ab-av1 y ffmpeg usan retorno de carro).
  - Al cancelar, `Kill(entireProcessTree: true)`. `SuspendAll` y `ResumeAll` aplican `ProcessTree` al proceso en curso y a sus descendientes.
  - **Recurso de emergencia** (§7.3 del diseño): si el código no es 0 y el stderr contiene `No such file or directory` o `Invalid argument` junto con el nombre del archivo de entrada, se crea un enlace duro (o, si falla, una copia) con nombre ASCII `in-<guid><ext>` en `TempDir`, se reintenta una vez con esa ruta y se borra al acabar.
- **`ProcessTree`.**
  - Windows: P/Invoke a `CreateToolhelp32Snapshot` para encontrar los hijos y a `NtSuspendProcess`/`NtResumeProcess` de ntdll.
  - Unix: `pgrep -P` recursivo y `kill(pid, SIGSTOP/SIGCONT)` de libc. Añade el comentario `// shortcut: pgrep debe existir (procps); si falta, solo se suspende el proceso raíz`.
- **`SystemFileOps.Trash`.**
  - Windows: `Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin)`.
  - Linux: `gio trash <path>`; si no existe `gio`, se mueve a `~/.local/share/Trash/files` con su `.trashinfo` (`Path=` y `DeletionDate=`).
  - macOS: `osascript -e 'tell application "Finder" to delete POSIX file "<path>"'`, pasando la ruta como argumento de `on run argv` y no interpolada.
  - Si nada funciona, se lanza una excepción; **nunca** se usa `File.Delete`.
- **`FreeBytes`.** `new DriveInfo(Path.GetPathRoot(dir)).AvailableFreeSpace`.
- **`PowerActions`.**
  - Windows: `shutdown /s /t 0`, y `SetSuspendState(false, false, false)` / `SetSuspendState(true, …)` de powrprof para suspender e hibernar.
  - Linux: `systemctl poweroff|suspend|hibernate`.
  - macOS: `osascript -e 'tell app "System Events" to shut down'` y `pmset sleepnow`. Hibernar no se admite en macOS.
  - `CloseApp` siempre se admite y lo hace la vista.

- [ ] **Step 1: Tests**
```csharp
[Fact] void Find_PrefersAppDir_ThenConfigured_ThenPath() // tres carpetas temporales con ejecutables falsos
[Fact] void Find_ReturnsNull_WhenMissing()
[SkippableFact] async Task Integration_CpuPath_EndToEnd()
```
El test de integración:
- Se salta (`Skip.If`) si `BinaryLocator.Find` no encuentra ab-av1, ffmpeg o ffprobe.
- Genera con ffmpeg un clip `testsrc2=size=640x360:rate=24`, de 40 s, con `sine` como audio, en una carpeta temporal cuyo nombre contiene `«»`.
- Ejecuta `QueueRunner` con `ProcessToolRunner` y `SystemFileOps`, perfil `Preset 12`, `MinVmaf 80`.
- Comprueba estado `Done`, que el archivo final existe y que no existe el `.partial.mkv`.
- [ ] **Step 2:** `dotnet test --filter "BinaryLocatorTests|IntegrationTests"` → FAIL.
- [ ] **Step 3:** Implementa.
- [ ] **Step 4:** Mismo comando → 3 passed. En este equipo, ab-av1, ffmpeg y ffprobe están en `C:\ffmpeg\bin`, en el `PATH`, así que la integración se ejecuta de verdad.
- [ ] **Step 5:** Commit `feat(desktop): procesos con pausa real, binarios, papelera y energía`.

### Tarea 10: Idiomas y paletas de tema

**Files:**
- Create: `src/AbAv1Gui.Desktop/Services/{Localizer.cs,TrExtension.cs,VineThemes.cs,ThemeService.cs}`, `src/AbAv1Gui.Desktop/Assets/i18n/{es,en}.json`
- Test: `tests/AbAv1Gui.Tests/ThemeAndI18nTests.cs`

**Interfaces:**
- Produces:
```csharp
public sealed class Localizer : INotifyPropertyChanged { public static Localizer Instance { get; } public string this[string key] { get; } public void SetLanguage(string code); public static IReadOnlyList<string> Keys(string code); }
// TrExtension: {l:Tr queue.start} → binding a Localizer.Instance[key]; si falta la clave, se muestra la clave
// VineThemes.cs: copia LITERAL de D:\Proyectos\vine-dashboard\desktop\src\VineOrb.Desktop\Services\VineThemes.cs (cambia solo el namespace)
public sealed class ThemeService { public void Apply(string themeKey, string mode); public void WatchSystemTheme(Action onChanged); }
```
`ThemeService.Apply` resuelve el tema con `VineThemes.WithMode(VineThemes.Resolve(key, systemPrefersDark), mode)`. Después llama a `SukiTheme.ChangeBaseTheme` y `ChangeColorTheme(new SukiColorTheme(label, primary, primaryVariant))`, dentro de un try/catch que conserva el tema anterior. Por último, escribe los recursos `VineBackgroundBrush`, `VineWindowBackgroundBrush` (opaco), `VineCardBrush`, `VineTextBrush`, `VinePrimaryBrush`, `VinePrimarySoftBrush`, `VinePrimaryVariantBrush`, `VineHoverBrush`, `VineCardHoverBrush`, `VineBorderBrush` y `VineOnPrimaryBrush`, con las mismas fórmulas que `ThemeService.cs` de Vine Orb (líneas 278-320 aprox.). Se omiten el cristal, el OLED, el daltonismo y las fuentes. Los textos de los nombres de tema y de los grupos van en el i18n (`theme.<key>`, `themeGroup.<Grupo>`), en ES y EN.

- [ ] **Step 1: Tests**
```csharp
[Fact] void VineThemes_Has68_And42Alternates()
[Fact] void ParseColor_RRGGBBAA_IsCssOrder() // "#ffffff19" → A=0x19, R=G=B=0xFF
[Fact] void WithMode_Light_OnDarkThematic_ReturnsAlternate()
[Fact] void I18n_EsAndEn_HaveSameKeys()
[Fact] void I18n_HasNameForEveryTheme() // cada VineThemes.All[i].Key tiene "theme.<key>" en ES y EN
```
- [ ] **Step 2:** `dotnet test --filter ThemeAndI18nTests` → FAIL.
- [ ] **Step 3:** Implementa.
- [ ] **Step 4:** → 5 passed.
- [ ] **Step 5:** Commit `feat(desktop): 68 paletas de Vine Orb e idiomas ES/EN`.

### Tarea 11: Ventana, página Cola y página Ajustes

**Files:**
- Create: `ViewModels/{ShellViewModel,QueueViewModel,SettingsViewModel}.cs`, `Views/{QueueView,SettingsView}.axaml(.cs)`, `Controls/CrfVmafChart.cs`
- Modify: `Views/MainWindow.axaml`, `App.axaml.cs`, `Program.cs`, `Assets/i18n/{es,en}.json`
- Test: `tests/AbAv1Gui.Tests/QueueViewModelTests.cs`

**Interfaces:**
- Consumes: `QueueRunner`, `EncodeQueue`, `AtomicJsonStore<T>`, `LibraryScanner`, `PowerActions`, `ThemeService`, `Localizer`, `ProcessToolRunner`, `SystemFileOps`, `AppPaths`.
- Produces: `QueueViewModel` con:
  - comandos `AddFiles(IEnumerable<string>)`, `AddFolder(string)`, `Start`, `PauseAfterCurrent`, `PauseNow`/`Resume`, `Stop`, `RetryFailed`, `Remove(Guid)`, `Move(Guid,int)`;
  - propiedades `Items` (ObservableCollection de filas), `Current` (nombre, estado, %, fps, ETA, CRF/VMAF, previsto), `ChartPoints` (`IReadOnlyList<(double Crf, double Vmaf)>`), `TotalDone`/`TotalCount`, `SavedBytes`, `PostAction`, `PostActionCountdown` (`int?`);
  - `CancelPostAction()`.

Comportamiento:
- **Arranque** (`App.axaml.cs`):
  - Se cargan los ajustes y la cola con `AtomicJsonStore`, se aplican el tema y el idioma, y `queue.NormalizeOnStartup()` borra las rutas devueltas con `IFileOps.Delete` si existen.
  - Si `queue.HasUnfinished`: con el argumento `--resume`, la cola arranca sola; sin él, sale un diálogo SukiUI con "Reanudar cola (n pendientes)" y "Descartar pendientes". Descartar quita los `Pending`.
  - Si faltan binarios, sale un aviso con la ruta configurable.
- **Añadir**: botones y arrastrar y soltar. Las carpetas pasan por `LibraryScanner.Scan`, con `doneSources` = fuentes `Done` de la cola. `ScanRoot` = la carpeta elegida (para un archivo suelto, su carpeta).
- **Tarjeta "En curso"**: los `Event` del runner se pasan al hilo de UI con `Dispatcher.UIThread.Post`.
  - `SampleDone` añade un punto a la gráfica.
  - `EncodeProgress` actualiza el %, los fps y la ETA.
  - El objetivo de VMAF se dibuja como línea horizontal.
- **`CrfVmafChart`**: un `Control` con `Render`. El eje X va de CRF 5 a 55 y el eje Y de VMAF 70 a 100. Pinta los puntos con `VinePrimaryBrush` y la línea objetivo con `VineBorderBrush`.
- **Lista**: una fila por elemento con un icono de estado, el nombre, el motivo si lo hay y los tamaños antes y después. El orden se cambia arrastrando.
- **Al acabar la cola** (`QueueFinished`):
  - Si `PostAction != None`, cuenta atrás de 60 s visible y cancelable con `CancelPostAction`; al llegar a 0, `PowerActions.Execute`. Con `CloseApp`, se cierra la ventana.
  - Siempre: notificación interna "Cola terminada · ahorrados X GB".
- **Cerrar la ventana con la cola en marcha** → diálogo con tres opciones: "Pausar al terminar este archivo y cerrar", "Detener ahora y cerrar" (el archivo vuelve a Pendiente) y "Cancelar".
- **Ajustes** (todo `AppSettings`):
  - Perfil: preset (0-13), VMAF (0-100), tamaño máximo % (1-100), suelo Δ (0-10), acción al agotar el suelo, audio, estéreo y film-grain (0-50).
  - Salida: plantilla, destino/carpeta espejo y papelera, con el texto "solo tras verificar duración y pistas".
  - Sistema: carpeta temporal, prioridad, hilos, carpeta de binarios (con las versiones detectadas), idioma, tema (lista agrupada con icono y nombre de cada uno de los 68) y modo nativo/claro/oscuro.
  - Cada cambio se guarda de inmediato y el tema se aplica en vivo.
- **Persistencia**: `persist` = `AtomicJsonStore<EncodeQueue>.Save(queue)`.
- **Log**: cada elemento escribe su log en `AppPaths.LogsDir/<nombre>.log` y hay un botón "Ver log" por fila.

- [ ] **Step 1: Tests** (el VM con `FakeTools`/`FakeFiles` de la Tarea 8 y un `persist` en memoria)
```csharp
[Fact] void AddFolder_UsesScannerAndSkipsQueuedDone()
[Fact] async Task PostAction_CountsDownFrom60_AndCancelPreventsExecute() // el reloj se inyecta: Func<Task> delay1s
[Fact] async Task SampleEvents_FillChartPoints()
```
`QueueViewModel` recibe por constructor un `Action<PostQueueAction> executePower` y un `Func<TimeSpan, Task> delay`, para poder probarlo sin apagar el equipo.
- [ ] **Step 2:** `dotnet test --filter QueueViewModelTests` → FAIL.
- [ ] **Step 3:** Implementa el VM y las vistas.
- [ ] **Step 4:** → 3 passed. `dotnet test` → todo en verde.
- [ ] **Step 5: Verificación manual.**
  - `dotnet run --project src/AbAv1Gui.Desktop`. Añade una carpeta con 3 clips generados (`testsrc2`, 40 s cada uno).
  - Inicia y pulsa "Pausar al terminar este archivo" durante el primero. Cierra la app con el segundo pendiente.
  - Reabre: aparece el diálogo de reanudar y la cola sigue desde el segundo.
  - Repite cerrando durante "Codificando" con "Detener ahora": al reabrir, el archivo empieza a codificar sin repetir la búsqueda y no queda ningún `.partial.mkv`.
  - Cambia tres temas (uno claro, uno oscuro y un temático en modo claro) y el idioma a EN.
- [ ] **Step 6:** Commit `feat(desktop): ventana con cola, gráfica CRF/VMAF, ajustes y acción final`.

### Tarea 12: README

**Files:**
- Modify: `README.md` (crearlo si no existe)

- [ ] **Step 1:** Escribe el README en español: qué hace, requisitos (.NET 10, ab-av1, ffmpeg y ffprobe en `PATH` o junto a la app), cómo compilar, ejecutar y probar (`dotnet build AbAv1Gui.slnx`, `dotnet run --project src/AbAv1Gui.Desktop`, `dotnet test`), dónde se guardan la cola y los ajustes, y cómo reanudar (`--resume`).
- [ ] **Step 2:** Commit `docs: README del núcleo`.
