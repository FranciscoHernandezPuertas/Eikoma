# Instalar Eikoma sin firma de código

Los instaladores de Eikoma no están firmados con un certificado de desarrollador. Son los
mismos archivos que construye la CI pública del repositorio, y cada uno lleva al lado su
`.sha256`. Por eso Windows y macOS avisan la primera vez que los abres.

## Comprobar la descarga (opcional)

Descarga también el `.sha256` del mismo archivo y compara:

```powershell
(Get-FileHash .\Eikoma-win-x64-v2.0.0-Setup.exe -Algorithm SHA256).Hash.ToLower()
```

```sh
sha256sum -c Eikoma-linux-x64-v2.0.0.AppImage.sha256      # Linux
shasum -a 256 -c Eikoma-osx-arm64-v2.0.0.dmg.sha256         # macOS
```

## Windows: SmartScreen

1. Abre `…-Setup.exe`. Si aparece "Windows protegió su PC", pulsa **Más información**.
2. Pulsa **Ejecutar de todas formas**.

Se instala en `%LOCALAPPDATA%\Programs\Eikoma`, solo para tu usuario. Se desinstala desde
Configuración → Aplicaciones. Tus ajustes y la cola (`%APPDATA%\Eikoma`) no se borran.

## macOS: Gatekeeper

1. Abre el `.dmg` y arrastra **Eikoma** a Aplicaciones.
2. En Aplicaciones, haz **clic derecho → Abrir** y confirma con **Abrir**. Solo hace falta la
   primera vez.

Si macOS dice que la app "está dañada" o no muestra el botón Abrir, quita la marca de
cuarentena y ábrela de nuevo:

```sh
xattr -dr com.apple.quarantine "/Applications/Eikoma.app"
```

Elige `osx-arm64` en Mac con Apple Silicon (M1 o posterior) y `osx-x64` en Mac con Intel.

## Linux

- **AppImage:** `chmod +x Eikoma-linux-x64-v*.AppImage` y ábrelo. Se actualiza solo.
- **.deb / .rpm:** `sudo apt install ./Eikoma-….deb` o `sudo dnf install ./Eikoma-….rpm`.
  Queda en `/opt/eikoma` con el comando `eikoma`. Las versiones nuevas se instalan
  igual, con el paquete nuevo.
- **.tar.gz (Linux y macOS):** al descomprimirlo crea la carpeta `Eikoma`. Déjala donde
  quieras (por ejemplo en `~/apps`) y abre `Eikoma/Eikoma`. Se actualiza sola: la app
  sustituye esa carpeta entera, así que no guardes archivos tuyos dentro.

## Codificación por GPU

ffmpeg incluye los codificadores de NVIDIA (NVENC), AMD (AMF) e Intel (QSV) en Windows y
Linux. Necesitan el controlador de la tarjeta instalado. La app comprueba qué funciona al
arrancar y solo ofrece lo que tu equipo puede usar.
