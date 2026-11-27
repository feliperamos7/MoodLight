<#
.SYNOPSIS
  Compila a solution e executa os testes.
.EXAMPLE
  .\build.ps1                 # Release + testes
  .\build.ps1 -Configuration Debug -SkipTests
  .\build.ps1 -Publish        # + gera publish\MoodLight.exe (self-contained, win-x64)
#>
param(
    [ValidateSet('Debug', 'Release')] [string] $Configuration = 'Release',
    [switch] $SkipTests,
    [switch] $Publish
)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

# Privacidade: desliga a telemetria do CLI do .NET durante o build.
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'

# Usa o SDK local (.\.dotnet) se existir, senão o dotnet do sistema.
$dotnet = Join-Path $PSScriptRoot '.dotnet\dotnet.exe'
if (-not (Test-Path $dotnet)) { $dotnet = 'dotnet' }

& $dotnet build MoodLight.slnx -c $Configuration -nologo
if ($LASTEXITCODE -ne 0) { throw "Falha na compilação ($LASTEXITCODE)." }

if (-not $SkipTests) {
    & $dotnet test MoodLight.slnx -c $Configuration --no-build -nologo
    if ($LASTEXITCODE -ne 0) { throw "Testes falharam ($LASTEXITCODE)." }
}

if ($Publish) {
    # Arquivo único, self-contained: roda em qualquer Windows 10/11 x64 sem instalar o .NET.
    # Sem compressão de propósito: a versão comprimida tem ~59 MB, mas dobra a memória em uso (ver docs/DECISIONS.md, D14).
    & $dotnet publish src\MoodLight.App -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None `
        -o publish -nologo
    if ($LASTEXITCODE -ne 0) { throw "Falha na publicação ($LASTEXITCODE)." }
    Write-Host "OK: publish\MoodLight.exe" -ForegroundColor Green
    return
}

Write-Host "OK: src\MoodLight.App\bin\$Configuration\net10.0-windows\MoodLight.exe" -ForegroundColor Green
