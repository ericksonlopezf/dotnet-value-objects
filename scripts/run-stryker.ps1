# Copyright (c) Erickson Lopez. MIT License.
<#
.SYNOPSIS
    Runs Stryker.NET mutation testing locally across all or selected ecosystem packages.
.DESCRIPTION
    Executes Stryker with package-specific configuration files and designated output directories.
.PARAMETER Package
    Target package to mutate (default: "All"). Accepts any package key or "All".
.PARAMETER Config
    Optional explicit Stryker configuration file path (overrides -Package).
.PARAMETER MutationLevel
    Mutation level to run (Basic, Standard, Advanced). Default is Standard.
.PARAMETER TestDirectory
    Optional explicit test project working directory when using -Config.
#>

[CmdletBinding()]
param (
    [string]$Package = "All",
    [string]$Config = "",
    [ValidateSet("Basic", "Standard", "Advanced")]
    [string]$MutationLevel = "Standard",
    [string]$TestDirectory = ""
)

$ErrorActionPreference = "Stop"

$packages = [ordered]@{
    "Core"                    = @{ config = "stryker-config.json"; output = "StrykerOutput/core"; testDir = "tests/EricksonLopez.ValueObjects.UnitTests" }
    "Analyzers"               = @{ config = "stryker-analyzers-config.json"; output = "StrykerOutput/analyzers"; testDir = "tests/EricksonLopez.ValueObjects.Analyzers.UnitTests" }
    "Generators"              = @{ config = "stryker-generators-config.json"; output = "StrykerOutput/generators"; testDir = "tests/EricksonLopez.ValueObjects.Generators.UnitTests" }
    "Dapper"                  = @{ config = "stryker-dapper-config.json"; output = "StrykerOutput/dapper"; testDir = "tests/EricksonLopez.ValueObjects.Dapper.IntegrationTests" }
    "EFCore"                  = @{ config = "stryker-efcore-config.json"; output = "StrykerOutput/efcore"; testDir = "tests/EricksonLopez.ValueObjects.EntityFrameworkCore.IntegrationTests" }
    "Json"                    = @{ config = "stryker-json-config.json"; output = "StrykerOutput/json"; testDir = "tests/EricksonLopez.ValueObjects.Serialization.Json.IntegrationTests" }
    "DomainPrimitives"        = @{ config = "stryker-domainprimitives-config.json"; output = "StrykerOutput/domainprimitives"; testDir = "tests/EricksonLopez.ValueObjects.DomainPrimitives.UnitTests" }
    "FiscalArgentina"         = @{ config = "stryker-fiscal-argentina-config.json"; output = "StrykerOutput/fiscal-argentina"; testDir = "tests/EricksonLopez.ValueObjects.Fiscal.Argentina.UnitTests" }
    "FiscalChile"             = @{ config = "stryker-fiscal-chile-config.json"; output = "StrykerOutput/fiscal-chile"; testDir = "tests/EricksonLopez.ValueObjects.Fiscal.Chile.UnitTests" }
    "FiscalColombia"          = @{ config = "stryker-fiscal-colombia-config.json"; output = "StrykerOutput/fiscal-colombia"; testDir = "tests/EricksonLopez.ValueObjects.Fiscal.Colombia.UnitTests" }
    "FiscalDominicanRepublic" = @{ config = "stryker-fiscal-dominicanrepublic-config.json"; output = "StrykerOutput/fiscal-dominicanrepublic"; testDir = "tests/EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests" }
    "FiscalMexico"            = @{ config = "stryker-fiscal-mexico-config.json"; output = "StrykerOutput/fiscal-mexico"; testDir = "tests/EricksonLopez.ValueObjects.Fiscal.Mexico.UnitTests" }
    "FiscalPeru"              = @{ config = "stryker-fiscal-peru-config.json"; output = "StrykerOutput/fiscal-peru"; testDir = "tests/EricksonLopez.ValueObjects.Fiscal.Peru.UnitTests" }
    "Testing"                 = @{ config = "stryker-testing-config.json"; output = "StrykerOutput/testing"; testDir = "tests/EricksonLopez.ValueObjects.Testing.UnitTests" }
}

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path

dotnet tool restore 2>$null
if ($LASTEXITCODE -ne 0) {
    $hasStryker = Get-Command dotnet-stryker -ErrorAction SilentlyContinue
    if (-not $hasStryker) {
        dotnet tool install --global dotnet-stryker
    }
}

if (-not [string]::IsNullOrWhiteSpace($Config)) {
    $configPath = if ([System.IO.Path]::IsPathRooted($Config)) { $Config } else { Join-Path $repoRoot $Config }
    if (-not (Test-Path $configPath)) {
        throw "Stryker configuration file not found: $configPath"
    }
    if ([string]::IsNullOrWhiteSpace($TestDirectory)) {
        $json = Get-Content $configPath -Raw | ConvertFrom-Json
        $cfg = if ($json.PSObject.Properties['stryker-config']) { $json.'stryker-config' } else { $json }
        $testProjName = $cfg.'test-projects'[0]
        $foundTestProj = Get-ChildItem -Path (Join-Path $repoRoot "tests") -Filter $testProjName -Recurse -File -ErrorAction Stop | Select-Object -First 1
        if (-not $foundTestProj) {
            throw "Could not locate test project '$testProjName' declared in '$Config'."
        }
        $TestDirectory = $foundTestProj.DirectoryName
    }
    $outputDir = Join-Path $repoRoot "StrykerOutput\local"
    Push-Location $TestDirectory
    try {
        dotnet stryker `
            --config-file "$configPath" `
            --test-runner mtp `
            --mutation-level "$MutationLevel" `
            --reporter html `
            --reporter json `
            --reporter progress `
            --output "$outputDir"
        exit $LASTEXITCODE
    }
    finally {
        Pop-Location
    }
}

$targets = @()
if ($Package -eq "All") {
    $targets = $packages.Keys
} elseif ($packages.Contains($Package)) {
    $targets = @($Package)
} else {
    Write-Error "Unknown package '$Package'. Available options: $($packages.Keys -join ', '), All"
    exit 1
}

Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "  STRYKER.NET LOCAL MUTATION TESTING RUNNER       " -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "Target Packages: $($targets -join ', ')"
Write-Host "Mutation Level : $MutationLevel`n"

$failed = $false

foreach ($t in $targets) {
    $entry = $packages[$t]
    $configPath = Join-Path $repoRoot $entry.config
    $outputDir = Join-Path $repoRoot $entry.output
    $workDir = Join-Path $repoRoot $entry.testDir

    if (-not (Test-Path $configPath)) {
        Write-Warning "Configuration file '$($entry.config)' not found. Skipping $t."
        continue
    }

    Write-Host "Running Stryker for $t ($($entry.config))..." -ForegroundColor Yellow
    Push-Location $workDir
    try {
        dotnet stryker `
            --config-file "$configPath" `
            --test-runner mtp `
            --mutation-level "$MutationLevel" `
            --reporter html `
            --reporter json `
            --reporter progress `
            --output "$outputDir"
        if ($LASTEXITCODE -ne 0) {
            Write-Host "[FAIL] Stryker failed or fell below break threshold for $t" -ForegroundColor Red
            $failed = $true
        } else {
            Write-Host "[OK] $t passed Stryker mutation testing." -ForegroundColor Green
        }
    }
    finally {
        Pop-Location
    }
}

if ($failed) {
    Write-Host "`nOne or more packages failed the mutation quality gate." -ForegroundColor Red
    exit 1
}

Write-Host "`nAll tested packages passed the Stryker mutation quality gate!" -ForegroundColor Green
exit 0
