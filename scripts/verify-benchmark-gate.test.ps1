# Copyright (c) Erickson Lopez. MIT License.
# Unit tests for verify-benchmark-gate.ps1

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$scriptPath = Join-Path $PSScriptRoot "verify-benchmark-gate.ps1"
$testTempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("elvo-bench-gate-test-" + [Guid]::NewGuid().ToString("N"))
$shellExe = (Get-Process -Id $PID).MainModule.FileName

New-Item -ItemType Directory -Path (Join-Path $testTempDir "reports") -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $testTempDir "baseline") -Force | Out-Null

$reportsDir = Join-Path $testTempDir "reports"
$baselineDir = Join-Path $testTempDir "baseline"
$baselineFile = Join-Path $baselineDir "baseline.json"

function Run-Gate($repDir, $baseFile, [double]$threshold = 5.0, [switch]$failOnMissing) {
    $extraFlag = if ($failOnMissing) { " -FailOnMissingReports" } else { "" }
    $pinfo = New-Object System.Diagnostics.ProcessStartInfo
    $pinfo.FileName = $shellExe
    $pinfo.Arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$scriptPath`" -ReportDir `"$repDir`" -BaselinePath `"$baseFile`" -MaxLatencyRegressionPercent $threshold$extraFlag"
    $pinfo.RedirectStandardOutput = $true
    $pinfo.RedirectStandardError = $true
    $pinfo.UseShellExecute = $false

    $p = New-Object System.Diagnostics.Process
    $p.StartInfo = $pinfo
    $p.Start() | Out-Null
    $stdout = $p.StandardOutput.ReadToEnd()
    $stderr = $p.StandardError.ReadToEnd()
    $p.WaitForExit()
    return [PSCustomObject]@{
        ExitCode = $p.ExitCode
        Stdout   = $stdout
        Stderr   = $stderr
    }
}

Write-Host "Running tests for verify-benchmark-gate.ps1 (using $shellExe)...`n" -ForegroundColor Cyan

try {
    # Test 1: Missing reports exits 0 by default, and exits 1 with -FailOnMissingReports
    & {
        $emptyDir = Join-Path $testTempDir "empty"
        New-Item -ItemType Directory -Path $emptyDir -Force | Out-Null
        $resWarn = Run-Gate $emptyDir $baselineFile
        if ($resWarn.ExitCode -ne 0 -or $resWarn.Stdout -notmatch "No BenchmarkDotNet JSON reports") {
            throw "Test 1a Failed: Expected exit 0 with warning, got exit $($resWarn.ExitCode)"
        }
        $resStrict = Run-Gate $emptyDir $baselineFile -failOnMissing
        if ($resStrict.ExitCode -ne 1) {
            throw "Test 1b Failed: Expected exit 1 when -FailOnMissingReports is passed, got $($resStrict.ExitCode)"
        }
        Write-Host "[PASS] Test 1 Passed: Missing reports directory handles warning vs -FailOnMissingReports." -ForegroundColor Green
    }

    # Test 2: Clean 0B and within baseline (including ValueObjects hot-path names)
    & {
        $baselineData = @{
            Benchmarks = @{
                "Money_Add"               = @{ MeanNs = 10.0; AllocatedBytes = 0; ZeroAlloc = $true }
                "ParseCurrencyCode_Span"  = @{ MeanNs = 5.0;  AllocatedBytes = 0; ZeroAlloc = $true }
                "Success_NonGeneric"      = @{ MeanNs = 1.0;  AllocatedBytes = 0 }
            }
        } | ConvertTo-Json -Depth 5
        [System.IO.File]::WriteAllText($baselineFile, $baselineData, [System.Text.UTF8Encoding]::new($false))

        $reportData = @{
            Title = "CleanReport"
            Benchmarks = @(
                @{ Method = "Money_Add";              Statistics = @{ Mean = 10.2 }; Memory = @{ BytesAllocatedPerOperation = 0 } },
                @{ Method = "ParseCurrencyCode_Span"; Statistics = @{ Mean = 4.9 };  Memory = @{ BytesAllocatedPerOperation = 0 } },
                @{ Method = "Success_NonGeneric";     Statistics = @{ Mean = 1.03 }; Memory = @{ BytesAllocatedPerOperation = 0 } }
            )
        } | ConvertTo-Json -Depth 5
        [System.IO.File]::WriteAllText((Join-Path $reportsDir "BenchmarkRun-clean-report.json"), $reportData, [System.Text.UTF8Encoding]::new($false))

        $res = Run-Gate $reportsDir $baselineFile
        if ($res.ExitCode -ne 0 -or $res.Stdout -notmatch "BENCHMARK GATE PASSED") {
            throw "Test 2 Failed: Expected pass, got exit $($res.ExitCode). Stdout: $($res.Stdout)"
        }
        Write-Host "[PASS] Test 2 Passed: Clean 0B ValueObjects hot paths and valid latency pass gate." -ForegroundColor Green
    }

    # Test 3: Zero-Allocation violation on ValueObjects hot path (Money_Add > 0 B)
    & {
        $badAllocReport = @{
            Title = "BadAllocReport"
            Benchmarks = @(
                @{ Method = "Money_Add"; Statistics = @{ Mean = 10.0 }; Memory = @{ BytesAllocatedPerOperation = 24 } }
            )
        } | ConvertTo-Json -Depth 5
        [System.IO.File]::WriteAllText((Join-Path $reportsDir "BenchmarkRun-clean-report.json"), $badAllocReport, [System.Text.UTF8Encoding]::new($false))

        $res = Run-Gate $reportsDir $baselineFile
        if ($res.ExitCode -ne 1 -or $res.Stdout -notmatch "Zero-allocation invariant VIOLATED") {
            throw "Test 3 Failed: Expected failure on Money_Add allocation > 0, got exit $($res.ExitCode)"
        }
        Write-Host "[PASS] Test 3 Passed: Hot-path allocation (> 0 B) on Money_Add triggers gate failure." -ForegroundColor Green
    }

    # Test 4: Latency regression violation (> 5% slower than baseline)
    & {
        $badLatencyReport = @{
            Title = "BadLatencyReport"
            Benchmarks = @(
                @{ Method = "Success_NonGeneric"; Statistics = @{ Mean = 1.15 }; Memory = @{ BytesAllocatedPerOperation = 0 } }
            )
        } | ConvertTo-Json -Depth 5
        [System.IO.File]::WriteAllText((Join-Path $reportsDir "BenchmarkRun-clean-report.json"), $badLatencyReport, [System.Text.UTF8Encoding]::new($false))

        $res = Run-Gate $reportsDir $baselineFile -threshold 5.0
        if ($res.ExitCode -ne 1 -or $res.Stdout -notmatch "Latency regressed") {
            throw "Test 4 Failed: Expected failure on latency regression, got exit $($res.ExitCode)"
        }
        Write-Host "[PASS] Test 4 Passed: Latency regression (+15% > +5%) triggers gate failure." -ForegroundColor Green
    }

    # Test 5: Baseline-declared ZeroAlloc method violation
    & {
        $domainBaseline = @{
            Benchmarks = @{
                "CustomCrypto_Hash" = @{ MeanNs = 100.0; AllocatedBytes = 0; ZeroAlloc = $true }
            }
        } | ConvertTo-Json -Depth 5
        [System.IO.File]::WriteAllText($baselineFile, $domainBaseline, [System.Text.UTF8Encoding]::new($false))

        $domainReport = @{
            Title = "DomainReport"
            Benchmarks = @(
                @{ Method = "CustomCrypto_Hash"; Statistics = @{ Mean = 100.0 }; Memory = @{ BytesAllocatedPerOperation = 16 } }
            )
        } | ConvertTo-Json -Depth 5
        [System.IO.File]::WriteAllText((Join-Path $reportsDir "BenchmarkRun-clean-report.json"), $domainReport, [System.Text.UTF8Encoding]::new($false))

        $res = Run-Gate $reportsDir $baselineFile
        if ($res.ExitCode -ne 1 -or $res.Stdout -notmatch "Zero-allocation invariant VIOLATED: Method 'CustomCrypto_Hash'") {
            throw "Test 5 Failed: Expected failure for CustomCrypto_Hash, got exit $($res.ExitCode)"
        }
        Write-Host "[PASS] Test 5 Passed: Baseline-declared zero-alloc method triggers failure when allocating > 0 B." -ForegroundColor Green
    }

    Write-Host "`nAll 5 verify-benchmark-gate executable tests passed successfully!" -ForegroundColor Green
}
finally {
    if (Test-Path $testTempDir) {
        Remove-Item -Path $testTempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
