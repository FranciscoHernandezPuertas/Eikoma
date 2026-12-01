<#
  Prueba real del instalador de Windows en una máquina DESECHABLE (runner de CI
  o máquina virtual). Instala de verdad en el perfil del usuario, toca HKCU y
  los accesos directos, y desinstala. Se niega a correr si ya hay AB-AV1 GUI.

  1. (Sin paso de Inno Setup: AB-AV1 GUI nunca lo usó.)
  2. Instala con el Setup en silencio y comprueba registro, accesos directos
     y staging.
  3. Abre AB-AV1 GUI y actualiza con /UPDATE: la actualización debe cerrarla.
  4. Desinstala con QuietUninstallString, exactamente como Windows.
  5. Comprueba que los datos de %APPDATA%\AB-AV1-GUI siguen intactos y los códigos de salida.

  Uso: ./smoke-test.ps1 -Setup <Setup.exe> -Payload <publish/win-x64> -Version <x.y.z> [-Logs <carpeta>]
#>
param(
    [Parameter(Mandatory)][string]$Setup,
    [Parameter(Mandatory)][string]$Payload,
    [Parameter(Mandatory)][string]$Version,
    [string]$Logs = 'setup-logs'
)
$ErrorActionPreference = 'Stop'

$AppId = '{D72C45CB-E6E3-4FCB-96EE-F7F037640ADF}'
$Key = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$AppId"
$InnoKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\${AppId}_is1"
$Dir = Join-Path $env:LOCALAPPDATA 'Programs\AB-AV1 GUI'
$StartMenu = Join-Path ([Environment]::GetFolderPath('Programs')) 'AB-AV1 GUI.lnk'
$Desktop = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'AB-AV1 GUI.lnk'
$UserData = Join-Path $env:APPDATA 'AB-AV1-GUI'

New-Item -ItemType Directory -Force $Logs | Out-Null
$Logs = (Resolve-Path $Logs).Path
$Setup = (Resolve-Path $Setup).Path

function Assert([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw "FALLO: $Message" }
    Write-Host "OK   $Message"
}

function Invoke-Setup([string]$Exe, [string[]]$Arguments, [string]$Name) {
    $process = Start-Process $Exe -ArgumentList $Arguments -Wait -PassThru
    Write-Host "$Name -> código $($process.ExitCode)"
    return $process.ExitCode
}

if ((Test-Path $Key) -or (Test-Path $InnoKey) -or (Test-Path $Dir)) {
    throw 'Ya hay una instalación de AB-AV1 GUI: esta prueba solo corre en máquinas desechables.'
}
New-Item -ItemType Directory -Force $UserData | Out-Null
Set-Content (Join-Path $UserData 'smoke-marker.txt') 'datos del usuario'

# 2. Instalación silenciosa con el instalador propio.
Assert ((Invoke-Setup $Setup @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LOG=$Logs\install.log") 'Setup') -eq 0) 'instalación silenciosa'
Assert ((Get-ItemProperty $Key).DisplayVersion -eq $Version) "Aplicaciones instaladas muestra $Version"
Assert ((Get-ItemProperty $Key).UninstallString -like '*AbAv1Gui-Uninstall.exe*') 'UninstallString apunta al desinstalador propio'
Assert (-not (Test-Path $InnoKey)) 'sin entrada duplicada de Inno'
Assert (-not (Test-Path (Join-Path $Dir 'unins000.exe'))) 'restos de Inno retirados'
Assert (Test-Path (Join-Path $Dir 'AbAv1Gui.exe')) 'AbAv1Gui.exe instalado'
Assert (Test-Path (Join-Path $Dir 'uninstall\AbAv1Gui-Uninstall.exe')) 'desinstalador propio instalado'
Assert (Test-Path $StartMenu) 'acceso del menú Inicio'
Assert (-not (Test-Path (Join-Path $Dir '.abav1-setup'))) 'sin restos de staging ni backup'

# 3. Actualización con la app abierta: debe cerrarla y terminar bien.
$app = Start-Process (Join-Path $Dir 'AbAv1Gui.exe') -PassThru
Start-Sleep -Seconds 8
$appRunning = -not $app.HasExited
if (-not $appRunning) { Write-Warning "AB-AV1 GUI no siguió abierto en el runner (código $($app.ExitCode)): se actualiza sin app abierta." }
Assert ((Invoke-Setup $Setup @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/UPDATE', "/LOG=$Logs\update.log") 'Update') -eq 0) 'actualización silenciosa (/UPDATE)'
if ($appRunning) { Assert $app.HasExited 'la actualización cerró AB-AV1 GUI' }
Assert ((Invoke-Setup $Setup @('/VERIFY', "/LOG=$Logs\verify.log") 'Verify') -eq 0) '/VERIFY del paquete publicado'

# 4. Desinstalación tal como la lanza Configuración > Aplicaciones (versión silenciosa).
$quiet = (Get-ItemProperty $Key).QuietUninstallString
$uninstaller = ($quiet -split '"')[1]
$quietArguments = (($quiet -split '"', 3)[2]).Trim() -split ' '
Assert ((Invoke-Setup $uninstaller $quietArguments 'Uninstall') -eq 0) 'desinstalación desde QuietUninstallString'
Assert (-not (Test-Path $Key)) 'entrada de Aplicaciones retirada'
Assert (-not (Test-Path $Dir)) 'carpeta de la app eliminada'
Assert (-not (Test-Path $StartMenu)) 'acceso del menú Inicio retirado'
Assert (-not (Test-Path $Desktop)) 'acceso del escritorio retirado'
Assert ((Get-Content (Join-Path $UserData 'smoke-marker.txt')) -eq 'datos del usuario') 'datos de %APPDATA%\AB-AV1-GUI conservados'

# 5. Códigos de salida para automatización.
Assert ((Invoke-Setup $Setup @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/BOGUS') 'BadArgs') -eq 2) 'argumento desconocido = 2'
Assert ((Invoke-Setup $Setup @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/UPDATE', "/LOG=$Logs\update-missing.log") 'UpdateMissing') -eq 11) '/UPDATE sin instalación = 11'
Write-Host 'Prueba real del instalador: todo correcto.'
