# CI/CD Workflows Summary

> **Summary Index of Continuous Integration & Deployment Workflows**

---

## 1. Workflows Summary

- [`ci.yml`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/.github/workflows/ci.yml): Main CI pipeline.
- [`dotnet-build-test.yml`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/.github/workflows/dotnet-build-test.yml): Build, test, coverage & Sonar scanner.
- [`aot-smoke-test.yml`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/.github/workflows/aot-smoke-test.yml): NativeAOT validation (`EricksonLopez.ValueObjects.AotSmokeTest`).
- [`repo-compliance.yml`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/.github/workflows/repo-compliance.yml): Architecture, `Count == 1`, `verify-compliance.ps1`, and `dotnet pack` gate.
- [`stryker-pr.yml`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/.github/workflows/stryker-pr.yml): Targeted PR Stryker differential mutation testing (`>= 95%`).
- [`mutation-testing.yml`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/.github/workflows/mutation-testing.yml): Weekly/scheduled 14-package Stryker mutation matrix.
- [`benchmark-regression-gate.yml`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/.github/workflows/benchmark-regression-gate.yml): PR BenchmarkDotNet latency and zero-allocation regression gate.
- [`benchmarks.yml`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/.github/workflows/benchmarks.yml): Benchmark baseline capture.
- [`weekly-benchmarks.yml`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/.github/workflows/weekly-benchmarks.yml): Deep weekly performance review.
- [`release-please.yml`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/.github/workflows/release-please.yml): Conventional commit automation.
- [`publish.yml`](https://github.com/ericksonlopezf/dotnet-value-objects/blob/main/.github/workflows/publish.yml): Mutation gate check, Sigstore provenance, and NuGet OIDC publishing.

See [`docs/ci-cd.md`](ci-cd.md) for the full 11-workflow specification, GitHub secrets inventory, and supply-chain security details.
