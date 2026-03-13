# ATM API - Developer CLI
# Uso: ./dev.ps1

$ErrorActionPreference = "Stop"
$SolutionDir = Join-Path $PSScriptRoot "atm-api"

function Write-Header {
    param([string]$Text)
    Write-Host ""
    Write-Host "=== $Text ===" -ForegroundColor Cyan
    Write-Host ""
}

function Write-Success {
    param([string]$Text)
    Write-Host $Text -ForegroundColor Green
}

function Write-Fail {
    param([string]$Text)
    Write-Host $Text -ForegroundColor Red
}

function Invoke-Step {
    param([string]$Description, [scriptblock]$Action)
    Write-Host "  > $Description" -ForegroundColor Yellow
    & $Action
    if ($LASTEXITCODE -and $LASTEXITCODE -ne 0) {
        Write-Fail "  FALLO: $Description"
        return $false
    }
    return $true
}

# --- Acciones ---

function Start-DockerCompose {
    Write-Header "Docker Compose - Build and Up"
    Push-Location $PSScriptRoot
    try {
        docker compose up --build
    }
    finally {
        Pop-Location
    }
}

function Ensure-SqlServer {
    $container = docker ps --filter "ancestor=mcr.microsoft.com/mssql/server:2022-latest" --format "{{.Names}}" | Select-Object -First 1
    if (-not $container) {
        $container = docker ps --filter "name=db" --format "{{.Names}}" | Select-Object -First 1
    }
    if (-not $container) {
        Write-Host "  SQL Server no esta corriendo. Levantando con docker compose..." -ForegroundColor Yellow
        Push-Location $PSScriptRoot
        try {
            docker compose up -d db
            Write-Host "  Esperando a que SQL Server este listo..." -ForegroundColor Yellow
            $ready = $false
            for ($i = 0; $i -lt 30; $i++) {
                Start-Sleep -Seconds 2
                $container = docker ps --filter "name=db" --format "{{.Names}}" | Select-Object -First 1
                if ($container) {
                    $health = docker inspect --format "{{.State.Health.Status}}" $container 2>$null
                    if ($health -eq "healthy") { $ready = $true; break }
                }
                Write-Host "  ..." -ForegroundColor Gray
            }
            if (-not $ready) {
                Write-Fail "SQL Server no respondio despues de 60 segundos."
                return $null
            }
        }
        finally {
            Pop-Location
        }
        $container = docker ps --filter "name=db" --format "{{.Names}}" | Select-Object -First 1
    }
    Write-Host "  Contenedor SQL Server: $container" -ForegroundColor Gray
    return $container
}

function New-DevDatabase {
    Write-Header "Crear base de datos de desarrollo - AtmApi_Dev"

    $container = Ensure-SqlServer
    if (-not $container) { return }

    Write-Host "  Contenedor SQL Server: $container" -ForegroundColor Gray

    Invoke-Step "Creando base de datos AtmApi_Dev si no existe" {
        docker exec $container /opt/mssql-tools18/bin/sqlcmd `
            -S localhost -U sa -P 'YourStrong@Passw0rd' -C `
            -Q "IF DB_ID('AtmApi_Dev') IS NULL CREATE DATABASE AtmApi_Dev"
    } | Out-Null

    Push-Location $SolutionDir
    try {
        Invoke-Step "Aplicando migraciones a AtmApi_Dev" {
            dotnet ef database update `
                --project src/AtmApi.Infrastructure `
                --startup-project src/AtmApi.Api
        } | Out-Null
    }
    finally {
        Pop-Location
    }

    Write-Success "Base de datos AtmApi_Dev lista."
}

function New-IntegrationDatabase {
    Write-Header "Crear base de datos de integracion - AtmApi_Integration"

    $container = Ensure-SqlServer
    if (-not $container) { return }

    Invoke-Step "Creando base de datos AtmApi_Integration si no existe" {
        docker exec $container /opt/mssql-tools18/bin/sqlcmd `
            -S localhost -U sa -P 'YourStrong@Passw0rd' -C `
            -Q "IF DB_ID('AtmApi_Integration') IS NULL CREATE DATABASE AtmApi_Integration"
    } | Out-Null

    Push-Location $SolutionDir
    try {
        Invoke-Step "Aplicando migraciones a AtmApi_Integration" {
            dotnet ef database update `
                --project src/AtmApi.Infrastructure `
                --startup-project src/AtmApi.Api `
                -- --environment Integration
        } | Out-Null
    }
    finally {
        Pop-Location
    }

    Write-Success "Base de datos AtmApi_Integration lista."
}

function New-AllDatabases {
    New-DevDatabase
    New-IntegrationDatabase
}

function Invoke-UnitTests {
    Write-Header "Tests unitarios"
    Push-Location $SolutionDir
    try {
        dotnet test -c Release --filter "Category=Unit" --verbosity normal
        if ($LASTEXITCODE -eq 0) {
            Write-Success "Todos los tests unitarios pasaron."
        } else {
            Write-Fail "Algunos tests unitarios fallaron."
        }
    }
    finally {
        Pop-Location
    }
}

function Invoke-IntegrationTests {
    Write-Header "Tests de integracion"
    Write-Host "  Requiere SQL Server corriendo y AtmApi_Integration creada." -ForegroundColor Gray
    Push-Location $SolutionDir
    try {
        dotnet test -c Release --filter "Category=Integration.Api" --verbosity normal
        if ($LASTEXITCODE -eq 0) {
            Write-Success "Todos los tests de integracion pasaron."
        } else {
            Write-Fail "Algunos tests de integracion fallaron."
        }
    }
    finally {
        Pop-Location
    }
}

function Invoke-AllTests {
    Invoke-UnitTests
    Invoke-IntegrationTests
}

# --- Menu ---

function Show-Menu {
    Write-Host ""
    Write-Host "  ATM API - Developer CLI" -ForegroundColor Cyan
    Write-Host "  -----------------------" -ForegroundColor DarkGray
    Write-Host ""
    Write-Host '  1. Levantar Docker Compose'
    Write-Host '  2. Crear bases de datos [Dev + Integration]'
    Write-Host '  3. Crear solo DB de desarrollo [AtmApi_Dev]'
    Write-Host '  4. Crear solo DB de integracion [AtmApi_Integration]'
    Write-Host '  5. Correr tests unitarios'
    Write-Host '  6. Correr tests de integracion'
    Write-Host '  7. Correr todos los tests'
    Write-Host '  0. Salir'
    Write-Host ""
}

# --- Main loop ---

do {
    Show-Menu
    $choice = Read-Host "  Elegir opcion"

    switch ($choice) {
        "1" { Start-DockerCompose }
        "2" { New-AllDatabases }
        "3" { New-DevDatabase }
        "4" { New-IntegrationDatabase }
        "5" { Invoke-UnitTests }
        "6" { Invoke-IntegrationTests }
        "7" { Invoke-AllTests }
        "0" { Write-Host "Chau!" -ForegroundColor Cyan; break }
        default { Write-Host "  Opcion invalida." -ForegroundColor Red }
    }
} while ($choice -ne "0")
