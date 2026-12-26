# CI/CD Pipelines & Automation Architecture

> **DevSecOps Reference:** GitHub Actions, Quality Gates, and Release Workflows for `EricksonLopez.ValueObjects`

---

## 1. Workflow Architecture & Hierarchy

The continuous integration and continuous deployment infrastructure is organized into 11 coordinated GitHub Actions workflows:

```mermaid
graph TD
    PR["Pull Request / Push"] --> CI["ci.yml Orchestrator"]
    CI --> BuildTest["dotnet-build-test.yml Reusable"]
    CI --> AotSmoke["aot-smoke-test.yml"]

    BuildTest --> Sonar["SonarScanner Cloud"]
    BuildTest --> Coverlet["Code Coverage + Codecov"]

    ReleasePush["Merge to main"] --> ReleasePlease["release-please.yml"]
    ReleasePlease -->|"On Release PR Merged"| Publish["publish.yml"]

    Publish --> StrykerGate["verify-mutation-gate.js"]
    Publish --> Sign["Strong Name Key Restore"]
    Publish --> Sigstore["actions/attest-build-provenance"]
    Publish --> OIDC["NuGet OIDC Publish"]
    Publish --> GHRelease["GitHub Release"]

    Schedule["Weekly / Tag Cron"] --> StrykerRun["mutation-testing.yml"]
    Schedule --> BenchRun["benchmarks.yml / weekly-benchmarks.yml"]
```

---

## 2. Workflows Specification

| Workflow File | Trigger | Responsibility | Quality Gate |
|---|---|---|---|
| `ci.yml` | `push`, `pull_request` on `main`, `develop` | Orchestrates parallel test build and NativeAOT smoke testing | All jobs pass |
| `dotnet-build-test.yml` | Reusable `workflow_call` | Restores SNK, builds in Release, executes tests, collects coverage, scans SonarCloud | WarningsAsErrors, Codecov upload |
| `aot-smoke-test.yml` | `workflow_call`, `push`, `pull_request`, `workflow_dispatch` | Installs clang/lld, compiles `tests/EricksonLopez.ValueObjects.AotSmokeTest` with `PublishAot=true`, executes native binary | Zero IL2026/IL3050 warnings, exit code 0 |
| `benchmark-regression-gate.yml` | `pull_request` (`main`, `develop`), `workflow_dispatch` | Runs BenchmarkDotNet and checks latency/allocation invariants against `benchmarks/results/baseline.json` | <= 5% latency regression, 0 B hot-path allocation |
| `benchmarks.yml` | `workflow_dispatch`, tag `v*` | Runs BenchmarkDotNet with `--job short` on .NET 10, commits baseline | Baseline captured |
| `weekly-benchmarks.yml` | Weekly Sunday `02:00 UTC`, `workflow_dispatch` | Deep .NET 10 benchmark run without `--job short` | Statistical baseline captured |
| `stryker-pr.yml` | `pull_request` (`main`) | Detects modified packages and runs differential Stryker.NET mutation testing | Mutation score >= 95% |
| `mutation-testing.yml` | Weekly Monday `04:00 UTC`, `workflow_call`, `workflow_dispatch` | Runs full 14-package Stryker.NET matrix, sets commit status | Mutation score >= 95% |
| `publish.yml` | Merged Release PR (via Release Please), tag `v*.*.*`, `workflow_dispatch` | Verifies Stryker gate, signs, packs 14 packages, attests Sigstore provenance, publishes via OIDC | Verified release gates |
| `release-please.yml` | Push to `main` | Analyzes Conventional Commits, creates release PRs and tags | Valid SemVer tag |
| `repo-compliance.yml` | Push/PR to `main`, `workflow_dispatch` | Executes `verify-compliance.ps1`, validates kebab-case, headers, and package packing | 0 violations |
