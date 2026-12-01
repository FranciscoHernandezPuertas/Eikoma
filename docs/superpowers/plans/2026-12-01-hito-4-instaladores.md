# Hito 4: instaladores y autoactualización. Plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Publicar AB-AV1 GUI en GitHub Releases con instaladores para Windows, Linux y macOS (con ab-av1 y ffmpeg dentro), y que la app se actualice sola sin cortar la cola.

**Architecture:** El instalador de Windows es un port del de Vine Orb (`VineOrb.Setup`, `.Setup.Engine`, `tools/VineOrb.Setup.Pack` y sus tests), con la identidad cambiada. Linux y macOS usan las plantillas de Vine Orb (nfpm, AppImage, `.app` + `.dmg`). Un único `release.yml` construye por RID y publica en GitHub Releases. La app consulta la API de releases de GitHub, verifica el SHA-256 y actualiza solo cuando la cola no está en marcha.

**Tech Stack:** .NET 10, Avalonia 12.1.4, xUnit, GitHub Actions, nfpm 2.48.0, appimagetool, hdiutil.

**Spec:** `docs/superpowers/specs/2026-11-30-ab-av1-gui-avalonia-design.md` (§7.10 Instaladores y CI, §9).

## Global Constraints

- Publicación en GitHub Releases de `FranciscoHernandezPuertas/AB-AV1-GUI`. Del `release.yml` de Vine Orb solo se porta el trabajo de escritorio: nada de Cloudflare, Vercel, extensión, Android ni web.
- RIDs: `win-x64`, `linux-x64`, `osx-arm64`, `osx-x64`.
- Artefactos por RID (`NAME = AB-AV1-GUI-<rid>-v<versión>`): Windows `NAME-Setup.exe` + `NAME.zip`; Linux `NAME.AppImage`, `NAME.deb`, `NAME.rpm`, `NAME.tar.gz`; macOS `NAME.dmg` + `NAME.tar.gz`. Cada uno con su `.sha256` (`<hash>  <fichero>`).
- ab-av1 y ffmpeg con **versión y SHA-256 fijados** en `installers/tools.json`. ffmpeg debe traer `libsvtav1`, `libvmaf` y el hardware de la plataforma.
- Versiones fijadas (comprobadas el 2026-12-01):
  - ab-av1 `v0.12.0`: `ab-av1.exe` sha256 `773c2d9ab21e7cc2ac09d34059c52090ce47b2d31172c51f34bfea579a5cb6e7`; `ab-av1-v0.12.0-x86_64-unknown-linux-musl.tar.zst` sha256 `166eaac62b1dc680279c9962cc789eb9b280480ae33314b9b009044b4c9f9f1d`. macOS: `cargo install ab-av1 --version 0.12.0 --locked` en la CI (no hay binario oficial).
  - ffmpeg 9.1 de BtbN, release `autobuild-2026-11-30-12-45` (las de fin de mes se conservan): `ffmpeg-n9.1-7-gb19b76de55-win64-gpl-9.1.zip` sha256 `9eed0a1d7afe36f2ecb44c03104a545c62ef87cc017f7d862ea18bffe0204a14`; `ffmpeg-n9.1-7-gb19b76de55-linux64-gpl-9.1.tar.xz` sha256 `1baa4ab43583a6c9882e7c7e61ed3bf16f8f09254c9a4265d616c30fe1fdf173`.
  - ffmpeg 9.1 de macOS (martin-riedl.de, con svt-av1 y libvmaf): `https://ffmpeg.martin-riedl.de/download/macos/arm64/1795207104_9.1/{ffmpeg,ffprobe}.zip` sha256 `1f66e9a690a7f1c9e60b012379f8869c11818d1797f45b21dbb2f2564ba61ae1` / `6ef2df5f575042923a28537ab37adf936f28bf3e7b85de23a1447ed447ec1dbd`; `.../amd64/1795212433_9.1/{ffmpeg,ffprobe}.zip` sha256 `35b3d82cccc2c1d644d49d15f5e57eb913a08ef68f798042c90eecec62c51f1e` / `41ca7b7cba7992e33f1da3f1bf54db8ec103a4d387b1bfac3162062e8b1074ad`.
- Windows: `Setup.exe` propio, por usuario, con rollback. Idiomas del instalador: `es` y `en`.
- Autoactualización: al arrancar y una vez al día, desactivable. **Nunca** con la cola en marcha: espera a que esté pausada o vacía, y la cola se reanuda tras actualizar. Windows: `Setup.exe` + `.sha256`, modo `/UPDATE`. Linux/macOS: AppImage o `.tar.gz` portable en su sitio. `.deb`, `.rpm` y `.dmg`: abrir la página de la release.
- **Sin firma de código.** El README explica SmartScreen y Gatekeeper (clic derecho → Abrir, o `xattr -dr com.apple.quarantine`).
- Idiomas de la app: ES y EN, mismas claves en los dos.

## Review Focus

1. **Descarga manipulada o cortada:** un SHA-256 que no cuadra, o un asset sin checksum, descarta la descarga y no lanza nada. Test en Task 3.
2. **Release sin asset para esta plataforma** (o tag que no es semver, o una prerelease): "no hay actualización", sin excepción. Test en Task 3.
3. **Actualización pedida con la cola en marcha:** se queda pendiente y se aplica al pausar o vaciarse; tras reiniciar, la cola sigue (`--resume`). Test en Task 4.
4. **Sin red o con límite de la API de GitHub (403/429):** la app sigue normal, el error solo sale en Ajustes y el siguiente intento es al día siguiente. Test en Task 3.
5. **App instalada desde `.deb`/`.rpm`/`.dmg` (sin permiso de escritura en su carpeta):** nunca intenta reemplazarse; abre la página de la release. Test en Task 3.

---

### Task 1: Herramientas fijadas y su descarga en la CI

**Files:**
- Create: `installers/tools.json`, `installers/fetch-tools.sh`, `installers/icon-512.png` (desde `icon.ico`, reescalado; hoy solo trae 128 px)
- Test: `tests/AbAv1Gui.Tests/ToolsPinTests.cs`

**Interfaces:**
- Produces: `installers/fetch-tools.sh <rid> <destino>` deja `ab-av1`, `ffmpeg` y `ffprobe` (con `.exe` en Windows) en `<destino>`, ejecutables. Sale con error si un hash no cuadra.
- `tools.json`: `{ "<rid>": { "ab-av1": { "url", "sha256", "member"? } | { "cargo": "0.12.0" }, "ffmpeg": [ { "url", "sha256", "members": ["ruta/en/archivo/ffmpeg", ...] } ] } }`.

- [ ] **Step 1: Test** `ToolsPinTests.EveryRid_HasPinnedAbAv1AndFfmpeg`: carga `installers/tools.json` (ruta desde la raíz del repo). Para los 4 RIDs: cada entrada con `url` es `https://`, `sha256` coincide con `^[0-9a-f]{64}$`; ab-av1 tiene `url` o `cargo == "0.12.0"`; entre las entradas de ffmpeg salen `ffmpeg` y `ffprobe`.
- [ ] **Step 2:** `dotnet test --filter ToolsPinTests` → FAIL (no existe el archivo).
- [ ] **Step 3:** Crea `tools.json` con los valores de Global Constraints y `fetch-tools.sh` (bash, `set -euo pipefail`; `sha256sum` o `shasum -a 256`; extrae con `tar` (`.zip`, `.tar.xz`, `.tar.zst`), y `cargo install --root` para la entrada `cargo`).
- [ ] **Step 4:** Test → PASS. Prueba local: `bash installers/fetch-tools.sh win-x64 build/tools-test` y `build/tools-test/ffmpeg.exe -hide_banner -encoders | grep -E "libsvtav1|hevc_amf"` y `-filters | grep libvmaf`.
- [ ] **Step 5:** Commit `build: versiones fijadas de ab-av1 y ffmpeg y script de descarga`.

### Task 2: Instalador de Windows (port de VineOrb.Setup)

**Files:**
- Create: `src/AbAv1Gui.Setup.Engine/` (copia de `VineOrb.Setup.Engine`), `src/AbAv1Gui.Setup/` (copia de `VineOrb.Setup`, solo `Assets/i18n/es.json` y `en.json`), `tools/AbAv1Gui.Setup.Pack/`, `installers/windows/smoke-test.ps1`, tests en `tests/AbAv1Gui.Tests/Setup/` (copia de `VineOrb.Core.Tests/Setup/*`).
- Modify: `AbAv1Gui.slnx`, `tests/AbAv1Gui.Tests/AbAv1Gui.Tests.csproj`.

**Interfaces:**
- `Product`: `AppId` GUID nuevo, `DisplayName = "AB-AV1 GUI"`, `Publisher = "AB-AV1 GUI"`, `Url`/`ReleasesUrl = "https://github.com/FranciscoHernandezPuertas/AB-AV1-GUI/releases"`, `ExeName = "AbAv1Gui.exe"`, `ProcessName = "AbAv1Gui"`, `ShortcutName = "AB-AV1 GUI.lnk"`, sin `LegacyShortcutName` ni `RunValueName` útiles (se dejan vacíos si el código los exige), `UninstallerName = "AbAv1Gui-Uninstall.exe"`, `WorkDirectory = ".abav1-setup"`, `UserDataDirectory = %APPDATA%\AB-AV1-GUI`.
- `SetupCommandLine.Languages = ["en", "es"]` y nuevo flag `/RELAUNCH`: tras instalar o actualizar sin errores en modo desatendido, abre `ExeName` con `--resume`.
- Produces: `dotnet publish src/AbAv1Gui.Setup -r win-x64` + `dotnet run --project tools/AbAv1Gui.Setup.Pack -- pack --host <exe> --payload <dir> --version <v> --rid win-x64 --output <Setup.exe>`.

- [ ] **Step 1:** Copia los cuatro tests de Vine Orb con namespaces y nombres cambiados, y añade `SetupCommandLineTests.Relaunch_IsParsed` (`/SILENT /UPDATE /RELAUNCH` → `Relaunch == true`) y `Languages_AreEsAndEn`.
- [ ] **Step 2:** `dotnet test --filter Setup` → FAIL (no compilan).
- [ ] **Step 3:** Copia y adapta los proyectos (cabecera de procedencia en cada archivo copiado). La migración de Inno Setup se queda tal cual: con el AppId nuevo nunca encuentra nada.
- [ ] **Step 4:** Suite → PASS. Local: publica la app y el host, empaqueta y ejecuta `Setup.exe /VERIFY` → código 0. El ciclo real (instalar, actualizar con la app abierta, desinstalar) lo hace `smoke-test.ps1` en el runner, no en esta máquina.
- [ ] **Step 5:** Commit `feat(setup): instalador de Windows portado de Vine Orb`.

### Task 3: Comprobación y descarga de actualizaciones

**Files:**
- Create: `src/AbAv1Gui.Core/Updates/UpdateChecker.cs`, `src/AbAv1Gui.Core/Updates/InstallKind.cs`, `tests/AbAv1Gui.Tests/UpdateCheckerTests.cs`, `tests/AbAv1Gui.Tests/Fixtures/github-release.json`.
- Modify: `src/AbAv1Gui.Core/Settings/AppSettings.cs` (`CheckUpdates = true`, `LastUpdateCheck: DateTimeOffset?`).

**Interfaces:**
- `enum InstallKind { WindowsSetup, AppImage, Portable, Managed }` y `static InstallKind InstallKinds.Detect(string appDir, string? appImageEnv, bool isWindows)`. `Managed` = `/opt`, `/usr` o dentro de un `.app` → solo abrir la página.
- `record UpdateAsset(string Name, string Url, string? Sha256)`, `record UpdateInfo(Version Latest, string Tag, string PageUrl, UpdateAsset? Asset, bool Available)`.
- `UpdateChecker(HttpClient http)`: `Task<UpdateInfo?> CheckAsync(Version current, string rid, InstallKind kind, CancellationToken ct)` (null si falla la red o la API); `static UpdateInfo Parse(JsonDocument release, Version current, string rid, InstallKind kind)`; `Task<string> DownloadAsync(UpdateAsset asset, string dir, IProgress<double>? p, CancellationToken ct)`: lanza `InvalidDataException` si falta el SHA-256 o no cuadra, y borra lo descargado.
- SHA-256: el campo `digest` (`sha256:<hex>`) del asset de GitHub; si falta, el asset `<nombre>.sha256`.
- `static bool UpdateChecker.IsDue(DateTimeOffset? last, DateTimeOffset now)` → true si nunca o hace ≥ 24 h.

- [ ] **Step 1: Tests** (fixture con assets de los 4 RIDs): `Parse_NewerTag_PicksSetupForWindows`, `Parse_PicksAppImage_ForAppImageKind`, `Parse_PicksTarGz_ForPortable`, `Parse_Managed_HasNoAsset_ButIsAvailable`, `Parse_SameOrOlderTag_NotAvailable`, `Parse_NonSemverTagOrPrerelease_NotAvailable`, `Parse_NoAssetForRid_NotAvailable`, `Download_WrongHash_ThrowsAndDeletes`, `Download_NoHash_Throws`, `Check_Http403_ReturnsNull`, `Detect_OptAndApp_AreManaged`, `IsDue_After24h`.
- [ ] **Step 2:** → FAIL.
- [ ] **Step 3:** Implementa. API: `GET https://api.github.com/repos/FranciscoHernandezPuertas/AB-AV1-GUI/releases/latest` con `User-Agent: AB-AV1-GUI/<versión>`; ignora `draft` y `prerelease`.
- [ ] **Step 4:** → PASS. Suite en verde.
- [ ] **Step 5:** Commit `feat(core): comprobación y descarga verificada de actualizaciones`.

### Task 4: Aplicar la actualización desde la app

**Files:**
- Create: `src/AbAv1Gui.Desktop/Services/UpdateService.cs`, `src/AbAv1Gui.Desktop/Services/UpdateInstaller.cs`.
- Modify: `ViewModels/ShellViewModel.cs` (aviso), `ViewModels/QueueViewModel.cs` (estado "en marcha" ya existe: `IsRunning`), `ViewModels/SettingsViewModel.cs` + `Views/SettingsView.axaml` (tarjeta "Actualizaciones": versión actual, casilla `CheckUpdates`, "Buscar ahora", estado), `App.axaml.cs` (comprobación al arrancar y temporizador de 1 h que mira `IsDue`), i18n `es`/`en`.
- Test: `tests/AbAv1Gui.Tests/UpdateServiceTests.cs`.

**Interfaces:**
- `UpdateService(UpdateChecker, Func<bool> queueBusy, Action<UpdateInfo, string> install)`: `UpdateInfo? Pending`, `Task CheckAsync(bool manual)`, `Task RequestUpdateAsync()`, `void OnQueueIdle()`, `event Action? Changed`. `RequestUpdateAsync` descarga; si `queueBusy()` deja `ReadyToInstall` y espera a `OnQueueIdle`; si no, llama a `install`. Con `InstallKind.Managed`, abre `PageUrl` y no descarga.
- `UpdateInstaller.Install(UpdateInfo info, string downloaded, bool resume)`:
  - Windows: `Setup.exe /SILENT /UPDATE /RELAUNCH` y cierra la app.
  - AppImage: renombra el descargado sobre `$APPIMAGE` (mismo volumen; si no, copia), `chmod +x`, relanza con `--resume` y sale.
  - Portable: extrae en `<appDir>.new`, escribe un script `sh` que espera al PID, mueve `<appDir>` a `<appDir>.old`, `.new` a `<appDir>`, relanza con `--resume` y borra `.old`; lo lanza y sale.
  - `resume` = la cola tenía pendientes (`EncodeQueue.HasUnfinished`); sin pendientes se relanza sin `--resume`.
- `QueueViewModel` avisa a `UpdateService.OnQueueIdle()` cuando la cola se detiene, se pausa del todo o termina.

- [ ] **Step 1: Tests** con fakes: `Request_QueueBusy_WaitsUntilIdle` (no instala hasta `OnQueueIdle`), `Request_QueueIdle_InstallsNow`, `Request_Managed_OpensPageWithoutDownload`, `Check_Disabled_DoesNothingUnlessManual`, `Check_Failure_KeepsAppRunning_AndStoresError`.
- [ ] **Step 2:** → FAIL. **Step 3:** Implementa. **Step 4:** → PASS; suite en verde.
- [ ] **Step 5: Manual (Windows):** con un servidor local que sirva un `latest.json` falso no se puede (la URL es fija); en su lugar, `Parse` con la fixture y prueba de `UpdateInstaller` de Windows con el `Setup.exe` del Task 2 queda para la primera release real (Task 5, Step 4).
- [ ] **Step 6:** Commit `feat(desktop): actualización desde GitHub Releases sin cortar la cola`.

### Task 5: Workflow de release y documentación

**Files:**
- Create: `.github/workflows/release.yml`, `installers/linux/nfpm.yaml`, `installers/linux/ab-av1-gui.desktop`, `installers/macos/Info.plist` (adaptados de Vine Orb), `docs/INSTALL.md`.
- Modify: `README.md` (instalación, avisos sin firma, actualización).

**Interfaces:**
- `release.yml`: `on: push: tags: ['v*']` y `workflow_dispatch` (este último construye y sube artifacts, sin publicar). Jobs: `build` (matriz de los 4 RIDs: compila, tests, `dotnet publish -c Release -r <rid> --self-contained true -p:Version=<v>`, `fetch-tools.sh`, empaqueta según SO, `.sha256`), `release` (solo con tag: descarga los artifacts, comprueba que están todos los nombres esperados y crea la release con `gh release create`, permisos `contents: write`). En `win-x64` corre `smoke-test.ps1`. Acciones fijadas por SHA, como en Vine Orb.
- Linux: binario `AbAv1Gui`, paquete `ab-av1-gui`, carpeta `/opt/ab-av1-gui`, enlace `/usr/bin/ab-av1-gui`.
- macOS: `AB-AV1 GUI.app`, `CFBundleExecutable = AbAv1Gui`, `CFBundleIdentifier = io.github.franciscohernandezpuertas.abav1gui`.

- [ ] **Step 1:** Escribe los archivos.
- [ ] **Step 2:** `actionlint` si está disponible; si no, revisión a ojo de expresiones `${{ }}` y rutas.
- [ ] **Step 3:** Push de la rama y `gh workflow run release.yml --ref feat/instaladores` → los 4 builds en verde y artifacts con los nombres esperados. Descarga el de `win-x64` y ejecuta `Setup.exe /VERIFY`.
- [ ] **Step 4:** La primera release (`v2.0.0`) solo con el visto bueno del usuario: crear el tag publica en GitHub.
- [ ] **Step 5:** Commit `ci: release de escritorio en GitHub Releases e instrucciones de instalación`.

## Fuera de este hito

- Firma de código (Windows y macOS) y notarización.
- Paquetes `linux-arm64` y `win-arm64`.
