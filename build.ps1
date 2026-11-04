#Requires -Version 7
<#
.SYNOPSIS
    Tester, AOT-publiserer og (valgfritt) bygger MSI for TND Utils.
.DESCRIPTION
    Kjører fra hvilken som helst mappe; alle stier løses fra scriptets egen mappe.
    Steg: dotnet test -> dotnet publish (artifacts/publish, tømmes først) -> MSI (artifacts/TndUtils-<versjon>.msi,
    hoppes over med -SkipInstaller).
    Krav: .NET 10 SDK, Visual Studio med C++-verktøy (AOT-lenking) og nett til NuGet første gang
    (WixToolset.Sdk). Ingen admin. TND Utils kan ikke kjøre fra artifacts/publish mens scriptet går.
.EXAMPLE
    pwsh -NoProfile -File build.ps1
.EXAMPLE
    pwsh -NoProfile -File build.ps1 -SkipInstaller
#>
[CmdletBinding()]
param([switch]$SkipInstaller)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

# ===== PARAMETERE =====
$Root          = $PSScriptRoot
$Solution      = Join-Path $Root 'TndUtils.slnx'
$AppProject    = Join-Path $Root 'src\TndUtils'
$PublishDir    = Join-Path $Root 'artifacts\publish'
$InstallerProj = Join-Path $Root 'installer\TndUtils.Installer.wixproj'
$PropsFile     = Join-Path $Root 'Directory.Build.props'                     # Version leses herfra
$VsInstaller   = 'C:\Program Files (x86)\Microsoft Visual Studio\Installer'  # vswhere.exe for ILCompiler
$Config        = 'Release'
$MaxExeMb      = 5                                                           # øvre grense for TndUtils.exe

# Stopper med norsk melding hvis forrige eksterne kommando feilet.
function Test-Exit([string]$Steg) {
    if ($LASTEXITCODE -ne 0) { throw "$Steg feilet (exit $LASTEXITCODE). Bygget er avbrutt." }
}

$Exe = Join-Path $PublishDir 'TndUtils.exe'

# Versjonen styrer MSI-navnet (OutputName=TndUtils-$(Version) i wixproj), så stien er fast og kjent på forhånd.
$Version = (Select-Xml -LiteralPath $PropsFile -XPath '/Project/PropertyGroup/Version').Node.InnerText
if (-not $Version) { throw "Fant ikke <Version> i $PropsFile." }
$Msi = Join-Path $Root "artifacts\TndUtils-$Version.msi"

# Sjekk forutsetninger før noe kjøres.
if (-not $SkipInstaller -and -not (Test-Path -LiteralPath $InstallerProj)) {
    throw 'installer/TndUtils.Installer.wixproj finnes ikke ennå — kjør med -SkipInstaller'
}
$Kjorer = @(Get-Process -Name 'TndUtils' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $Exe })
if ($Kjorer.Count -gt 0) {
    throw "TND Utils kjører fra $Exe (PID $($Kjorer[0].Id)), og fila er låst. Avslutt appen og kjør på nytt. Ingenting er endret."
}

# ILCompiler (findvcvarsall) trenger vswhere.exe på PATH. Gjelder bare denne prosessen.
$env:PATH = "$VsInstaller;$env:PATH"

Write-Host '== 1/3 Tester ==' -ForegroundColor Cyan
dotnet test $Solution -c $Config
Test-Exit 'dotnet test'

Write-Host '== 2/3 Publiserer (AOT) ==' -ForegroundColor Cyan
if (Test-Path -LiteralPath $PublishDir) {
    Remove-Item -LiteralPath $PublishDir -Recurse -Force
    Write-Host "Tømte $PublishDir"
}
dotnet publish $AppProject -c $Config -o $PublishDir
Test-Exit 'dotnet publish'

if (-not (Test-Path -LiteralPath $Exe)) { throw "Fant ikke $Exe etter publish." }
$ExeMb = (Get-Item -LiteralPath $Exe).Length / 1MB
if ($ExeMb -gt $MaxExeMb) {
    throw ('TndUtils.exe er {0:N2} MB, over grensen på {1} MB. Sjekk om AOT-publiseringen har dratt inn noe nytt.' -f $ExeMb, $MaxExeMb)
}

if ($SkipInstaller) {
    Write-Host '== 3/3 MSI hoppet over (-SkipInstaller) ==' -ForegroundColor Yellow
} else {
    Write-Host '== 3/3 Bygger MSI ==' -ForegroundColor Cyan
    # Fjern gammel MSI, så en feilet bygging aldri etterlater en utdatert fil som ser riktig ut.
    if (Test-Path -LiteralPath $Msi) { Remove-Item -LiteralPath $Msi -Force }
    # --no-incremental: ellers kan en MSI som feilet ICE-valideringen bli kopiert ut ved neste bygging.
    dotnet build $InstallerProj -c $Config --no-incremental
    if ($LASTEXITCODE -ne 0) {
        throw "MSI-bygget feilet (exit $LASTEXITCODE). Se WiX-feilene over (installer\Package.wxs). Publisert exe ligger i $PublishDir."
    }
    if (-not (Test-Path -LiteralPath $Msi)) {
        throw "MSI-bygget gikk gjennom, men $Msi finnes ikke. Sjekk OutputName/OutputPath i installer\TndUtils.Installer.wixproj."
    }
}

Write-Host ('OK: {0} ({1:N2} MB)' -f $Exe, $ExeMb) -ForegroundColor Green
if (-not $SkipInstaller) {
    Write-Host ('OK: {0} ({1:N2} MB)' -f $Msi, ((Get-Item -LiteralPath $Msi).Length / 1MB)) -ForegroundColor Green
}
