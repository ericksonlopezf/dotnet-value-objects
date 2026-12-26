# Copyright (c) Erickson Lopez. MIT License.
<#
.SYNOPSIS
    Detects which packages are affected by a Git diff (e.g. Pull Request vs main).
.DESCRIPTION
    Analyzes changed files between a base commit and head commit.
    Categorizes changes to determine:
    1. Whether production C# code or tests were modified (skipping Stryker if docs-only).
    2. Which specific package(s) were modified, building a targeted matrix for Stryker.
.PARAMETER BaseRef
    Base git reference (default: "origin/main").
.PARAMETER HeadRef
    Head git reference (default: "HEAD").
.PARAMETER RunAll
    Forces inclusion of all packages regardless of git diff (useful for main push, schedule, or manual release).
.PARAMETER RunAllMode
    String flag ("true"/"false") for workflow integration.
#>

[CmdletBinding()]
param (
    [string]$BaseRef = "origin/main",
    [string]$HeadRef = "HEAD",
    [switch]$RunAll,
    [string]$RunAllMode = "false"
)

$ErrorActionPreference = "Stop"

$shouldRunAll = $RunAll.IsPresent -or ($RunAllMode -eq "true" -or $RunAllMode -eq "True" -or $RunAllMode -eq "1" -or $RunAllMode -eq "all")

$packageMap = [ordered]@{
    "Core" = @{
        patterns = @("src/EricksonLopez.ValueObjects/", "tests/EricksonLopez.ValueObjects.UnitTests/")
        testDir = "tests/EricksonLopez.ValueObjects.UnitTests"
        config = "stryker-config.json"
        outputDir = "StrykerOutput/core"
        artifact = "stryker-report-core"
    }
    "Analyzers" = @{
        patterns = @("src/EricksonLopez.ValueObjects.Analyzers/", "tests/EricksonLopez.ValueObjects.Analyzers.UnitTests/")
        testDir = "tests/EricksonLopez.ValueObjects.Analyzers.UnitTests"
        config = "stryker-analyzers-config.json"
        outputDir = "StrykerOutput/analyzers"
        artifact = "stryker-report-analyzers"
    }
    "Generators" = @{
        patterns = @("src/EricksonLopez.ValueObjects.Generators/", "tests/EricksonLopez.ValueObjects.Generators.UnitTests/")
        testDir = "tests/EricksonLopez.ValueObjects.Generators.UnitTests"
        config = "stryker-generators-config.json"
        outputDir = "StrykerOutput/generators"
        artifact = "stryker-report-generators"
    }
    "Dapper" = @{
        patterns = @("src/EricksonLopez.ValueObjects.Dapper/", "tests/EricksonLopez.ValueObjects.Dapper.IntegrationTests/")
        testDir = "tests/EricksonLopez.ValueObjects.Dapper.IntegrationTests"
        config = "stryker-dapper-config.json"
        outputDir = "StrykerOutput/dapper"
        artifact = "stryker-report-dapper"
    }
    "EFCore" = @{
        patterns = @("src/EricksonLopez.ValueObjects.EntityFrameworkCore/", "tests/EricksonLopez.ValueObjects.EntityFrameworkCore.IntegrationTests/")
        testDir = "tests/EricksonLopez.ValueObjects.EntityFrameworkCore.IntegrationTests"
        config = "stryker-efcore-config.json"
        outputDir = "StrykerOutput/efcore"
        artifact = "stryker-report-efcore"
    }
    "Json" = @{
        patterns = @("src/EricksonLopez.ValueObjects.Serialization.Json/", "tests/EricksonLopez.ValueObjects.Serialization.Json.IntegrationTests/")
        testDir = "tests/EricksonLopez.ValueObjects.Serialization.Json.IntegrationTests"
        config = "stryker-json-config.json"
        outputDir = "StrykerOutput/json"
        artifact = "stryker-report-json"
    }
    "DomainPrimitives" = @{
        patterns = @("src/EricksonLopez.ValueObjects.DomainPrimitives/", "tests/EricksonLopez.ValueObjects.DomainPrimitives.UnitTests/")
        testDir = "tests/EricksonLopez.ValueObjects.DomainPrimitives.UnitTests"
        config = "stryker-domainprimitives-config.json"
        outputDir = "StrykerOutput/domainprimitives"
        artifact = "stryker-report-domainprimitives"
    }
    "FiscalArgentina" = @{
        patterns = @("src/EricksonLopez.ValueObjects.Fiscal.Argentina/", "tests/EricksonLopez.ValueObjects.Fiscal.Argentina.UnitTests/")
        testDir = "tests/EricksonLopez.ValueObjects.Fiscal.Argentina.UnitTests"
        config = "stryker-fiscal-argentina-config.json"
        outputDir = "StrykerOutput/fiscal-argentina"
        artifact = "stryker-report-fiscal-argentina"
    }
    "FiscalChile" = @{
        patterns = @("src/EricksonLopez.ValueObjects.Fiscal.Chile/", "tests/EricksonLopez.ValueObjects.Fiscal.Chile.UnitTests/")
        testDir = "tests/EricksonLopez.ValueObjects.Fiscal.Chile.UnitTests"
        config = "stryker-fiscal-chile-config.json"
        outputDir = "StrykerOutput/fiscal-chile"
        artifact = "stryker-report-fiscal-chile"
    }
    "FiscalColombia" = @{
        patterns = @("src/EricksonLopez.ValueObjects.Fiscal.Colombia/", "tests/EricksonLopez.ValueObjects.Fiscal.Colombia.UnitTests/")
        testDir = "tests/EricksonLopez.ValueObjects.Fiscal.Colombia.UnitTests"
        config = "stryker-fiscal-colombia-config.json"
        outputDir = "StrykerOutput/fiscal-colombia"
        artifact = "stryker-report-fiscal-colombia"
    }
    "FiscalDominicanRepublic" = @{
        patterns = @("src/EricksonLopez.ValueObjects.Fiscal.DominicanRepublic/", "tests/EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests/")
        testDir = "tests/EricksonLopez.ValueObjects.Fiscal.DominicanRepublic.UnitTests"
        config = "stryker-fiscal-dominicanrepublic-config.json"
        outputDir = "StrykerOutput/fiscal-dominicanrepublic"
        artifact = "stryker-report-fiscal-dominicanrepublic"
    }
    "FiscalMexico" = @{
        patterns = @("src/EricksonLopez.ValueObjects.Fiscal.Mexico/", "tests/EricksonLopez.ValueObjects.Fiscal.Mexico.UnitTests/")
        testDir = "tests/EricksonLopez.ValueObjects.Fiscal.Mexico.UnitTests"
        config = "stryker-fiscal-mexico-config.json"
        outputDir = "StrykerOutput/fiscal-mexico"
        artifact = "stryker-report-fiscal-mexico"
    }
    "FiscalPeru" = @{
        patterns = @("src/EricksonLopez.ValueObjects.Fiscal.Peru/", "tests/EricksonLopez.ValueObjects.Fiscal.Peru.UnitTests/")
        testDir = "tests/EricksonLopez.ValueObjects.Fiscal.Peru.UnitTests"
        config = "stryker-fiscal-peru-config.json"
        outputDir = "StrykerOutput/fiscal-peru"
        artifact = "stryker-report-fiscal-peru"
    }
    "Testing" = @{
        patterns = @("src/EricksonLopez.ValueObjects.Testing/", "tests/EricksonLopez.ValueObjects.Testing.UnitTests/")
        testDir = "tests/EricksonLopez.ValueObjects.Testing.UnitTests"
        config = "stryker-testing-config.json"
        outputDir = "StrykerOutput/testing"
        artifact = "stryker-report-testing"
    }
}

$globalTriggers = @(
    "Directory.Build.props",
    "Directory.Build.targets",
    "Directory.Packages.props",
    "EricksonLopez.ValueObjects.slnx",
    ".editorconfig",
    "global.json",
    "tests/Common/ValueObjectContractExtensions.cs"
)

$hasCodeChanges = $false
$allAffected = $false
$affectedPackages = [System.Collections.Generic.HashSet[string]]::new()

if ($shouldRunAll) {
    Write-Host "Forced RunAll mode enabled: running Stryker across all $($packageMap.Count) packages." -ForegroundColor Cyan
    $hasCodeChanges = $true
    $allAffected = $true
    foreach ($pkg in $packageMap.Keys) {
        [void]$affectedPackages.Add($pkg)
    }
} else {
    $changedFiles = @()
    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = "Continue"

    try {
        $rawOutput = git diff --name-only "$BaseRef...$HeadRef" 2>&1
        $changedFiles = @($rawOutput | Where-Object { $_ -is [string] -and $_ -notmatch '^(warning:|fatal:)' -and $_.Trim() -ne "" })

        if ($LASTEXITCODE -ne 0 -or $changedFiles.Count -eq 0) {
            $rawOutput2 = git diff --name-only "$BaseRef" "$HeadRef" 2>&1
            $changedFiles = @($rawOutput2 | Where-Object { $_ -is [string] -and $_ -notmatch '^(warning:|fatal:)' -and $_.Trim() -ne "" })
        }
    } catch {
        $changedFiles = @()
    }

    if ($changedFiles.Count -eq 0) {
        try {
            $rawOutput3 = git diff --name-only HEAD 2>&1
            $changedFiles = @($rawOutput3 | Where-Object { $_ -is [string] -and $_ -notmatch '^(warning:|fatal:)' -and $_.Trim() -ne "" })
        } catch {
            $changedFiles = @()
        }
    }
    $ErrorActionPreference = $prevEap

    Write-Host "Evaluating $(($changedFiles | Measure-Object).Count) changed file(s)..." -ForegroundColor Cyan

    foreach ($file in $changedFiles) {
        $norm = $file.Replace("\", "/")

        foreach ($gt in $globalTriggers) {
            if ($norm -eq $gt) {
                $hasCodeChanges = $true
                $allAffected = $true
                Write-Host "  Trigger: Global file modified -> $norm" -ForegroundColor Yellow
            }
        }

        foreach ($pkg in $packageMap.Keys) {
            $info = $packageMap[$pkg]
            foreach ($pat in $info.patterns) {
                if ($norm.StartsWith($pat)) {
                    $hasCodeChanges = $true
                    [void]$affectedPackages.Add($pkg)
                    Write-Host "  Trigger: $pkg affected by -> $norm" -ForegroundColor Green
                }
            }
            if ($norm -eq $info.config) {
                $hasCodeChanges = $true
                [void]$affectedPackages.Add($pkg)
                Write-Host "  Trigger: $pkg affected by -> $norm" -ForegroundColor Green
            }
        }
    }

    if ($allAffected) {
        foreach ($pkg in $packageMap.Keys) {
            [void]$affectedPackages.Add($pkg)
        }
    }
}

$matrixInclude = @()
foreach ($pkg in $packageMap.Keys) {
    if ($affectedPackages.Contains($pkg)) {
        $info = $packageMap[$pkg]
        $matrixInclude += [ordered]@{
            name = $pkg
            "test-dir" = $info.testDir
            config = $info.config
            "output-dir" = $info.outputDir
            "artifact-name" = $info.artifact
        }
    }
}

if ($matrixInclude.Count -eq 0) {
    $matrixJson = "[]"
} elseif ($matrixInclude.Count -eq 1) {
    $singleJson = $matrixInclude[0] | ConvertTo-Json -Compress
    $matrixJson = "[$singleJson]"
} else {
    $matrixJson = $matrixInclude | ConvertTo-Json -Compress
}

Write-Host "`nSummary:" -ForegroundColor Cyan
Write-Host "  Has code changes        : $hasCodeChanges"
Write-Host "  Affected packages count : $($affectedPackages.Count)"
Write-Host "  Matrix JSON             : $matrixJson"

if ($env:GITHUB_OUTPUT) {
    $hasChangesStr = if ($hasCodeChanges) { "true" } else { "false" }
    $hasPkgsStr = if ($affectedPackages.Count -gt 0) { "true" } else { "false" }

    "has_code_changes=$hasChangesStr" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
    "has_affected_packages=$hasPkgsStr" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
    "affected_count=$($affectedPackages.Count)" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
    "matrix=$matrixJson" | Out-File -FilePath $env:GITHUB_OUTPUT -Append -Encoding utf8
}
