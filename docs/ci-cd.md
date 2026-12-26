# CI/CD Pipeline & Quality Gates Specification

## 1. Overview & Architecture

The `EricksonLopez.ValueObjects` continuous integration, compliance, benchmarking, mutation testing, and release delivery pipelines are automated via **11 specialized GitHub Actions workflows** in `.github/workflows/`. All third-party GitHub Actions are pinned to immutable **40-character commit SHAs** for supply-chain security.

```mermaid
sequenceDiagram
    autonumber
    actor Dev as Developer
    participant Git as GitHub Repository
    participant CI as ci.yml (Build, Test & NativeAOT)
    participant Gates as Compliance, Benchmark & Stryker PR Gates
    participant Release as release-please.yml & publish.yml

    Dev->>Git: Push / Pull Request (main, develop)
    Git->>CI: Trigger reusable dotnet-build-test.yml + aot-smoke-test.yml
    CI->>CI: Setup .NET 10.0 LTS SDK (ubuntu-latest)
    CI->>CI: dotnet build --configuration Release (0 warnings)
    CI->>CI: dotnet test + Coverlet / Codecov / SonarCloud analysis
    CI->>CI: dotnet publish -r linux-x64 tests/EricksonLopez.ValueObjects.AotSmokeTest (ILC NativeAOT)
    Git->>Gates: Run repo-compliance.yml, stryker-pr.yml & benchmark-regression-gate.yml
    Gates-->>Git: Verify architectural rules, targeted mutation score (>= 95%), and latency/allocations
    Git->>Release: Merge release PR / tag v*.*.*
    Release->>Release: Verify mutation freshness gate, pack 14 NuGet packages, Sigstore provenance & OIDC NuGet push
```

---

## 2. GitHub Actions Workflows Inventory

| Workflow File | Triggers | Responsibilities |
|---|---|---|
| `.github/workflows/ci.yml` | `push` & `pull_request` (`main`, `develop`) | Orchestrates `.github/workflows/dotnet-build-test.yml` and `.github/workflows/aot-smoke-test.yml`. |
| `.github/workflows/dotnet-build-test.yml` | `workflow_call` | Restores dependencies, builds the solution in `Release` with warnings-as-errors, executes unit/integration tests across target frameworks, and uploads Codecov + SonarCloud telemetry. |
| `.github/workflows/aot-smoke-test.yml` | `workflow_call`, `push`, `pull_request`, `workflow_dispatch` | Compiles `tests/EricksonLopez.ValueObjects.AotSmokeTest` with the NativeAOT ILC compiler (`PublishAot=true`, `EnableAotAnalyzer=true`, `EnableTrimAnalyzer=true`) across all 11 AOT-compatible packages and executes the native Linux `x64` binary. |
| `.github/workflows/repo-compliance.yml` | `push` & `pull_request` (`main`), `workflow_dispatch` | Runs `pwsh ./scripts/verify-compliance.ps1` (licensing, `kebab-case` docs, one-type-per-file, `NoWarn` governance, test symmetry) and validates `dotnet pack --configuration Release`. |
| `.github/workflows/stryker-pr.yml` | `pull_request` (`main`) | Detects modified packages and runs targeted Stryker.NET differential mutation testing enforcing the minimum break threshold (`>= 95%`). |
| `.github/workflows/mutation-testing.yml` | Weekly `schedule` (`0 4 * * 1`), `workflow_call`, `workflow_dispatch` | Executes the full per-package Stryker.NET mutation matrix, records `summary-*.json` artifacts via `scripts/record-stryker-result.js`, and publishes the commit status gate on `main`. |
| `.github/workflows/benchmark-regression-gate.yml` | `pull_request` (`main`, `develop`), `workflow_dispatch` | Executes BenchmarkDotNet and compares mean latency and zero-allocation invariants against `benchmarks/results/baseline.json` via `scripts/verify-benchmark-gate.ps1`. |
| `.github/workflows/benchmarks.yml` | `push` (`tags: v*`), `workflow_dispatch` | Runs the full BenchmarkDotNet suite on release tags and archives benchmark artifacts. |
| `.github/workflows/weekly-benchmarks.yml` | Weekly `schedule` (`0 2 * * 0`), `workflow_dispatch` | Scheduled longitudinal performance tracking across `ValueObjectBenchmarks`, `ParsingBenchmarks`, `SerializationBenchmarks`, and `ComparisonBenchmarks`. |
| `.github/workflows/release-please.yml` | `push` (`main`) | Automates Semantic Versioning PR generation and GitHub release tagging from Conventional Commits. |
| `.github/workflows/publish.yml` | `push` (`tags: v*.*.*`), `workflow_dispatch` | Verifies mutation gate freshness (`scripts/verify-mutation-gate.js`), signs assemblies with `SNK_KEY`, packs NuGet `.nupkg` + `.snupkg` artifacts, generates Sigstore build provenance attestations, and publishes via NuGet Trusted Publishing (OIDC). |

---

## 3. Quality Gates & Thresholds

| Quality Gate | Tool / Mechanism | Enforcement |
|---|---|---|
| **Compiler & Analyzer Warnings** | Roslyn (`WarningLevel 5`, `AnalysisLevel=10.0-recommended`) | `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` (**0 warnings**) |
| **Code Coverage** | Coverlet + Codecov (`.codecov.yml`) | Project target **99%** (±1%), Patch target **90%** |
| **Mutation Testing** | Stryker.NET (`stryker-*-config.json`) | Break threshold **95%** (`low: 98`, `high: 100`) |
| **NativeAOT & Trimming** | .NET 10 ILC (`PublishAot=true`) | Zero `IL2026` / `IL3050` warnings + native binary smoke execution |
| **Repository Compliance** | `scripts/verify-compliance.ps1` | MIT headers, `kebab-case` docs, SourceLink, strong-name & package parity |

---

## 4. Supply Chain & Release Integrity

| Mechanism | Implementation |
|---|---|
| **40-Char Action SHA Pinning** | Every external `uses:` action in `.github/workflows/*.yml` is pinned to an immutable 40-character commit SHA |
| **Deterministic Builds & SourceLink** | `<Deterministic>true</Deterministic>`, `<ContinuousIntegrationBuild>true</ContinuousIntegrationBuild>`, `<EmbedUntrackedSources>true</EmbedUntrackedSources>` |
| **Dual Strong-Name Signing** | Local/OSS builds default to `<PublicSign>true</PublicSign>` with the public `.snk` blob; `publish.yml` and CI jobs inject `SNK_KEY` (`PublicSign=false`) and fail closed if `SNK_KEY` is missing during release |
| **Central Package Management (CPM) & NuGetAudit** | Versions and transitive dependencies pinned in `Directory.Packages.props` (`CentralPackageTransitivePinningEnabled=true`, `NuGetAudit=true`, `NuGetAuditMode=all`, `NuGetAuditLevel=low`) |
| **Dependabot Supply Chain Monitoring** | `.github/dependabot.yml` monitors `nuget` (grouped for `Microsoft.CodeAnalysis*`, `Microsoft.EntityFrameworkCore*`, and test packages) and `github-actions` weekly on Mondays (`open-pull-requests-limit: 10`) |
| **Compiler Governance (`global.json`)** | SDK pinned to `10.0.100` (`rollForward: latestFeature`), `<LangVersion>14.0</LangVersion>`, `<AnalysisLevel>10.0-recommended</AnalysisLevel>`, and `<ImplicitUsings>disable</ImplicitUsings>` |
| **Sigstore & NuGet OIDC** | Keyless OIDC provenance attestation (`actions/attest-build-provenance`, verifiable via `gh attestation verify`) and short-lived NuGet Trusted Publishing tokens (`NuGet/login`) |

---

## 5. GitHub Secrets Inventory

Only secrets explicitly referenced via `${{ secrets.* }}` in `.github/workflows/*.yml` are used:

| Secret Name | Referenced In Workflows | Purpose |
|---|---|---|
| `SNK_KEY` | `ci.yml`, `dotnet-build-test.yml`, `aot-smoke-test.yml`, `benchmarks.yml`, `benchmark-regression-gate.yml`, `weekly-benchmarks.yml`, `publish.yml` | Base64-encoded Strong-Name RSA private key (`EricksonLopez.snk`) enabling full signing (`PublicSign=false`); mandatory fail-closed in `publish.yml` |
| `CODECOV_TOKEN` | `ci.yml`, `dotnet-build-test.yml`, `publish.yml` | Uploads OpenCover / Cobertura coverage reports to Codecov |
| `SONAR_TOKEN` | `ci.yml`, `dotnet-build-test.yml` | Authenticates `dotnet sonarscanner` analysis against SonarCloud |
| `GITHUB_TOKEN` | `dotnet-build-test.yml` (plus OIDC `id-token: write` in `publish.yml`) | Built-in GitHub Actions token for Sonar PR decoration, Release Please PRs, and Sigstore/NuGet OIDC |
