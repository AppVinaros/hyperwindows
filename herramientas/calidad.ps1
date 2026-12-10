<#
.SYNOPSIS
    Control de calidad de HyperWindows: lo mismo que comprueba GitHub en cada cambio.

.DESCRIPTION
    1. Formato del código (dotnet format --verify-no-changes).
    2. Compilación con el análisis estricto: cualquier aviso es un error, incluida la
       complejidad ciclomática por encima de 10 (CA1502) y el índice de mantenibilidad (CA1505).
    3. Pruebas unitarias del núcleo con cobertura, y umbrales mínimos de líneas y ramas.
    4. Pruebas del JavaScript de la terminal, con sus propios umbrales de cobertura.
    5. Con -Mutacion, pruebas de mutación (Stryker.NET): falla si la puntuación baja del umbral
       de stryker-config.json.

    Los informes quedan en artefactos/: cobertura/index.html y mutacion/reports/mutation-report.html.

.EXAMPLE
    ./herramientas/calidad.ps1
.EXAMPLE
    ./herramientas/calidad.ps1 -Mutacion
#>
[CmdletBinding()]
param(
    [switch] $Mutacion,
    [ValidateRange(0, 100)] [int] $MinimoLineas = 95,
    [ValidateRange(0, 100)] [int] $MinimoRamas = 90
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$raiz = Split-Path $PSScriptRoot -Parent
Set-Location $raiz
$artefactos = Join-Path $raiz 'artefactos'
$pruebas = 'pruebas/unitarias/HyperWindows.Nucleo.Pruebas'

function Invoke-Paso([string] $nombre, [scriptblock] $accion) {
    Write-Host "`n== $nombre" -ForegroundColor Cyan
    & $accion
    if ($LASTEXITCODE) { throw "Ha fallado: $nombre" }
}

function Test-Cobertura([string] $carpeta) {
    $xml = Get-ChildItem $carpeta -Recurse -Filter coverage.cobertura.xml | Select-Object -First 1
    if (-not $xml) { throw 'No se ha generado el informe de cobertura.' }
    $c = ([xml](Get-Content $xml.FullName)).coverage
    $lineas = [math]::Round([double]$c.'line-rate' * 100, 1)
    $ramas = [math]::Round([double]$c.'branch-rate' * 100, 1)
    Write-Host "Cobertura del núcleo: $lineas % de líneas, $ramas % de ramas"
    if ($lineas -lt $MinimoLineas) { throw "La cobertura de líneas ($lineas %) baja del mínimo ($MinimoLineas %)." }
    if ($ramas -lt $MinimoRamas) { throw "La cobertura de ramas ($ramas %) baja del mínimo ($MinimoRamas %)." }
    return $xml.FullName
}

Invoke-Paso 'Herramientas' { dotnet tool restore }
Invoke-Paso 'Formato' { dotnet format HyperWindows.slnx --verify-no-changes --severity warn }
Invoke-Paso 'Compilación con análisis estricto' { dotnet build HyperWindows.slnx -c Release -nologo }

$cobertura = Join-Path $artefactos 'cobertura-bruta'
if (Test-Path $cobertura) { Remove-Item $cobertura -Recurse -Force }
Invoke-Paso 'Pruebas unitarias' {
    dotnet test $pruebas -c Release --no-build --collect:'XPlat Code Coverage' --results-directory $cobertura --logger 'trx;LogFileName=unitarias.trx'
}
$informe = Test-Cobertura $cobertura
Invoke-Paso 'Informe de cobertura' {
    dotnet reportgenerator "-reports:$informe" "-targetdir:$(Join-Path $artefactos 'cobertura')" '-reporttypes:Html;MarkdownSummaryGithub;Badges'
}

Invoke-Paso 'Pruebas del JavaScript' { npm test --silent }

if ($Mutacion) {
    Push-Location $pruebas
    try { Invoke-Paso 'Pruebas de mutación' { dotnet stryker --output (Join-Path $artefactos 'mutacion') } }
    finally { Pop-Location }
}

Write-Host "`nTodo correcto. Informes en $artefactos" -ForegroundColor Green
