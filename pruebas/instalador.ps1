# Instala, abre, actualiza y desinstala. No se ejecuta si HyperWindows ya está instalado o en marcha: borraría los ajustes del usuario.
$dir = "$env:LOCALAPPDATA\Programs\HyperWindows"; $datos = "$env:LOCALAPPDATA\HyperWindows"
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if ((Test-Path $dir) -or (Get-Process HyperWindows -ErrorAction SilentlyContinue)) { 'Ya está instalado o en marcha: no se prueba.'; exit 1 }
$inst = Join-Path $PSScriptRoot '..\salida\HyperWindows-Instalador.exe'
function Arranque { (Get-ItemProperty $run).HyperWindows }
function Ver($t, $ok) { if ($ok) { "OK    $t" } else { "FALLO $t" } }

$p = Start-Process $inst '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /TASKS=inicio' -PassThru -Wait
Ver 'instala sin permisos de administrador' ($p.ExitCode -eq 0 -and (Test-Path "$dir\HyperWindows.exe"))
Ver "arranca con Windows: $(Arranque)" ((Arranque) -eq "`"$dir\HyperWindows.exe`" --inicio")
Ver 'está en el menú Inicio' (Test-Path "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\HyperWindows.lnk")
$d = Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*' | Where-Object DisplayName -eq 'HyperWindows'
Ver "aparece en Aplicaciones: $($d.DisplayName) $($d.DisplayVersion), $($d.Publisher)" ($d.Publisher -eq 'App Vinaròs')

$a = Start-Process "$dir\HyperWindows.exe" -PassThru; Start-Sleep 4; $a.Refresh()
Ver "al abrirlo sale: $($a.MainWindowTitle)" ($a.MainWindowTitle -eq 'Bienvenida a HyperWindows')
[void]$a.CloseMainWindow(); Start-Sleep 1
Ver 'cerrar el tutorial no cierra el programa, y se recuerda' (-not $a.HasExited -and (Get-Content "$datos\ajustes.json" -Raw | ConvertFrom-Json).TutorialVisto)
Start-Process "$dir\HyperWindows.exe" -Wait; Start-Sleep 2; $a.Refresh()
Ver "abrirlo otra vez enseña los ajustes: $($a.MainWindowTitle)" ($a.MainWindowTitle -eq 'HyperWindows')

$p = Start-Process $inst '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -PassThru -Wait
Ver 'al actualizar cierra la anterior y conserva los ajustes' ($p.ExitCode -eq 0 -and $a.HasExited -and (Test-Path "$datos\ajustes.json"))
$a = Start-Process "$dir\HyperWindows.exe" '--inicio' -PassThru; Start-Sleep 3; $a.Refresh()
Ver 'con --inicio no abre ninguna ventana' (-not $a.HasExited -and $a.MainWindowHandle -eq 0)

Start-Process "$dir\unins000.exe" '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait; Start-Sleep 3
Ver 'al desinstalar no queda nada' ($a.HasExited -and -not (Test-Path $dir) -and -not (Test-Path $datos) -and -not (Arranque))
