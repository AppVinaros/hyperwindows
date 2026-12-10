<#
.SYNOPSIS
    Sube la historia limpia y deja el repositorio de GitHub público y de solo lectura.

.DESCRIPTION
    Necesita GitHub CLI con sesión iniciada como dueño del repositorio:
        winget install GitHub.cli
        gh auth login

    Pasos (cada uno se puede saltar con su parámetro):
      1. -Subir: sube main y las etiquetas con la historia reescrita (--force-with-lease).
         Mientras tanto desactiva el flujo «Publicar versión», para que las etiquetas
         reescritas no vuelvan a crear instaladores.
      2. -Configurar: hace público el repositorio y lo deja de solo lectura:
         sin incidencias, wiki, proyectos ni discusiones; solo los colaboradores pueden
         interactuar (límite de GitHub de 6 meses: vuelve a ejecutar con -SoloLimite para renovarlo);
         main protegida: no se puede borrar ni reescribir y exige el flujo «Calidad» en verde.
         Activa el aviso privado de vulnerabilidades, Dependabot y el análisis de secretos.

.EXAMPLE
    ./herramientas/configurar-github.ps1 -Subir -Configurar
.EXAMPLE
    ./herramientas/configurar-github.ps1 -SoloLimite
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [string] $Repositorio = 'AppVinaros/hyperwindows',
    [switch] $Subir,
    [switch] $Configurar,
    [switch] $SoloLimite
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Set-Location (Split-Path $PSScriptRoot -Parent)

function Invoke-Gh {
    & gh @args
    if ($LASTEXITCODE) { throw "Ha fallado: gh $($args -join ' ')" }
}

function Invoke-Api([string] $metodo, [string] $ruta, [hashtable] $cuerpo) {
    $archivo = New-TemporaryFile
    try {
        # Sin BOM: en Windows PowerShell 5.1, Set-Content -Encoding utf8 lo pone y la API no entiende el JSON.
        [IO.File]::WriteAllText($archivo.FullName, ($cuerpo | ConvertTo-Json -Depth 6), [Text.UTF8Encoding]::new($false))
        Invoke-Gh api -X $metodo "repos/$Repositorio$ruta" --input $archivo.FullName -H 'Accept: application/vnd.github+json' | Out-Null
    }
    finally { Remove-Item $archivo }
}

function Set-LimiteInteraccion {
    # Solo quien colabora puede abrir incidencias, pull requests o comentar. GitHub lo limita a 6 meses.
    Invoke-Api PUT '/interaction-limits' @{ limit = 'collaborators_only'; expiry = 'six_months' }
    Write-Host 'Interacción limitada a colaboradores durante 6 meses.'
}

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { throw 'Falta GitHub CLI: winget install GitHub.cli; gh auth login' }
Invoke-Gh auth status | Out-Null

if ($SoloLimite) { Set-LimiteInteraccion; return }

if ($Subir -and $PSCmdlet.ShouldProcess($Repositorio, 'Subir main y etiquetas reescritas')) {
    git fetch origin
    $flujo = 'publicar.yml'
    Invoke-Gh workflow disable $flujo -R $Repositorio
    try {
        git push --force-with-lease origin main
        if ($LASTEXITCODE) { throw 'No se ha podido subir main.' }
        git push --force origin --tags
        if ($LASTEXITCODE) { throw 'No se han podido subir las etiquetas.' }
    }
    finally { Invoke-Gh workflow enable $flujo -R $Repositorio }
    Write-Host 'Historia subida. Las versiones publicadas siguen en Releases.'
}

if ($Configurar -and $PSCmdlet.ShouldProcess($Repositorio, 'Hacer público y de solo lectura')) {
    Invoke-Gh repo edit $Repositorio `
        --visibility public --accept-visibility-change-consequences `
        --enable-issues=false --enable-wiki=false --enable-projects=false --enable-discussions=false `
        --description 'Pon una ventana en el centro y las de detrás se adaptan a su forma. Windows 11.' `
        --homepage 'https://appvinaros.com' `
        --add-topic windows --add-topic windows-11 --add-topic window-manager --add-topic tiling --add-topic dotnet

    Set-LimiteInteraccion

    Invoke-Api PUT '/branches/main/protection' @{
        required_status_checks        = @{ strict = $false; contexts = @('calidad') }
        enforce_admins                = $false
        required_pull_request_reviews = $null
        restrictions                  = $null
        allow_force_pushes            = $false
        allow_deletions               = $false
    }
    Write-Host 'main protegida.'

    Invoke-Api PUT '/private-vulnerability-reporting' @{}
    Invoke-Api PUT '/vulnerability-alerts' @{}
    Invoke-Api PUT '/automated-security-fixes' @{}
    Invoke-Api PATCH '' @{ security_and_analysis = @{
            secret_scanning                 = @{ status = 'enabled' }
            secret_scanning_push_protection = @{ status = 'enabled' }
        }
    }
    Write-Host "Listo: https://github.com/$Repositorio"
}

if (-not ($Subir -or $Configurar)) { Write-Host 'Nada que hacer: usa -Subir, -Configurar o -SoloLimite.' }
