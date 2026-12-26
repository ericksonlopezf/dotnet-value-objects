# Contributing to EricksonLopez.ValueObjects

Thank you for your interest in contributing to `EricksonLopez.ValueObjects`! This document details the guidelines, build commands, testing procedures, and architectural constraints required for all contributions.

---

## 1. Code of Conduct

All contributors are expected to adhere to our [Code of Conduct](CODE_OF_CONDUCT.md). Please read it before participating.

---

## 2. Architectural Principles & Invariants (Non-Negotiable)

1. **Absolute Immutability**: Every Value Object must be immutable (`readonly record struct` for numeric/scalar structs, `sealed record : StringValueObject<TSelf>` / `SingleValueObject<TSelf, TValue>` for classes). Public setters or mutable fields are strictly prohibited (enforced by Roslyn Analyzer `ELVO003`).
2. **Result-over-Exceptions**: Instantiation must occur exclusively through static factory methods `Create(...)` returning `Result<T>`. Throwing exceptions for standard business control flow is forbidden.
3. **Domain Purity**: Core domain assemblies (`EricksonLopez.ValueObjects` and `EricksonLopez.ValueObjects.Fiscal.*`) must remain pure domain libraries with zero dependencies on persistence (Dapper, EF Core), web frameworks (ASP.NET Core), or serialization engines.
4. **Single Top-Level Type per File (`Count == 1`)**: Each `.cs` file in `src/` must declare strictly one top-level type matching the file name, with `<ImplicitUsings>disable</ImplicitUsings>` and explicit imports.
5. **XML Documentation (`CS1591 = 0`)**: All public types, properties, and methods must have comprehensive English XML documentation (`<summary>`, `<param>`, `<returns>`, `<exception>`).
6. **Zero Warnings & Quality Gates**: All builds must compile cleanly with 0 warnings (`TreatWarningsAsErrors=true`, `LangVersion=14.0`, `AnalysisLevel=10.0-recommended`), strict `scripts/verify-compliance.ps1` compliance (ASCII `Erickson Lopez`, zero Spanish in code or docs), and Stryker mutation gate `>= 95%` (`break: 95`, `low: 98`, `high: 100`).

---

## 3. Development Prerequisites

- **.NET 10 SDK** (`global.json` pinned to `10.0.100`, `rollForward: latestFeature`)
- **IDE**: Visual Studio 2026 / Visual Studio 2022 (v17.13+), JetBrains Rider 2024.3+, or Visual Studio Code with the C# Dev Kit extension.
- **PowerShell 7+ (`pwsh`)** / **Node.js 22+** (for `scripts/verify-compliance.ps1` and mutation gate verification scripts)
- **Git**

---

## 4. Local Build & Test Commands

### 4.1 Verify Repository Compliance

```powershell
# Run the 11-check architecture, naming, XML doc, and language compliance auditor
./scripts/verify-compliance.ps1
```

### 4.2 Restore and Build

```bash
# Restore solution dependencies
dotnet restore EricksonLopez.ValueObjects.slnx

# Build Release with zero warnings enforcement
dotnet build EricksonLopez.ValueObjects.slnx --configuration Release --no-restore -warnaserror
```

### 4.3 Running Tests & Executable Showcase

```bash
# Run entire test suite (15 test projects across all 14 src/ packages + NativeAOT smoke tests)
dotnet test EricksonLopez.ValueObjects.slnx --configuration Release --no-build --settings coverlet.runsettings

# Run the 12-level executable Showcase
dotnet run --project samples/EricksonLopez.ValueObjects.Samples/EricksonLopez.ValueObjects.Samples.csproj --configuration Release -- --all
```

### 4.4 NativeAOT Smoke Tests

```bash
dotnet publish tests/EricksonLopez.ValueObjects.AotSmokeTest/EricksonLopez.ValueObjects.AotSmokeTest.csproj --configuration Release --framework net10.0 --runtime linux-x64 --self-contained -p:TreatWarningsAsErrors=true -p:WarningLevel=5 --output ./aot-output
```

### 4.5 Mutation Testing with Stryker

```bash
# Install Stryker tool globally if needed
dotnet tool install -g dotnet-stryker

# Execute Stryker mutation testing (14 per-package configs: stryker-*-config.json)
dotnet stryker --config-file stryker-config.json --test-runner mtp
```

### 4.6 Running Benchmarks

```bash
dotnet run --project benchmarks/EricksonLopez.ValueObjects.Benchmarks/EricksonLopez.ValueObjects.Benchmarks.csproj --configuration Release --framework net10.0
```

---

## 5. Testing Conventions

Test methods must strictly follow the **Osherove Tripartite Pattern** (deliberately permitted via `.editorconfig` rule suppression for `IDE1006` and `CA1707` in `tests/`):

```csharp
[Fact]
public void MethodName_Scenario_ExpectedBehavior()
{
    // Arrange
    var rawInput = "user@example.com";

    // Act
    var result = Email.Create(rawInput);

    // Assert
    result.IsSuccess.Should().BeTrue();
    result.Value.Value.Should().Be("user@example.com");
}
```

---

## 6. Branching Strategy & Git Workflow

- **`main`**: Primary trunk branch governed by [Conventional Commits](https://www.conventionalcommits.org/) and `release-please.yml`.
- **Topic Branches**: Create feature or bugfix branches off `main` using the following naming conventions:
  - `feat/<short-description>`
  - `fix/<short-description>`
  - `refactor/<short-description>`
  - `docs/<short-description>`

---

## 7. Pull Request Checklist

Before submitting a Pull Request, verify the following:

- [ ] Solution compiles with zero warnings (`dotnet build ... -warnaserror`, `CS1591 = 0`).
- [ ] All unit, integration, and `AotSmokeTest` suites pass (`dotnet test`).
- [ ] `./scripts/verify-compliance.ps1` reports `0` violations (`Count == 1` in `src/`, `ImplicitUsings=disable`, ASCII `Erickson Lopez`, zero Spanish).
- [ ] Stryker mutation testing satisfies the `>= 95%` break threshold (`stryker-*-config.json`).
- [ ] All new public types and members have complete English XML documentation.
- [ ] PR follows the structure in `.github/PULL_REQUEST_TEMPLATE.md`.
