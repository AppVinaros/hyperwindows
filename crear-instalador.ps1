# Compila HyperWindows y crea salida\HyperWindows-Instalador.exe. Necesita el SDK de .NET 10 e Inno Setup 6.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (Test-Path publicado) { Remove-Item publicado -Recurse -Force }
dotnet publish src/HyperWindows/HyperWindows.csproj -c Release -o publicado -v q
if ($LASTEXITCODE) { throw 'No compila.' }
$iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Falta Inno Setup 6: https://jrsoftware.org/isdl.php' }
& $iscc /Qp instalador\HyperWindows.iss
if ($LASTEXITCODE) { throw 'No se ha podido crear el instalador.' }
Get-Item salida\HyperWindows-Instalador.exe | Select-Object Name, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } }
