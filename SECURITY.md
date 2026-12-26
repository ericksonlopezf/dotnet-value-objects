# Security Policy

## Supported Versions

Security updates and patches are provided for the following versions:

| Version | Supported | Target Runtime | Notes |
|:---|:---:|:---|:---|
| **3.0.x** | :white_check_mark: | .NET 10.0 LTS (Roslyn tooling: .NET Standard 2.0) | Next major release line (unreleased candidate) |
| **2.0.x** | :white_check_mark: | .NET 8.0, 9.0, 10.0 | Current stable NuGet.org release — upgrade to v3.0.x when released |
| **1.0.x** | :x: | .NET 8.0, 9.0, 10.0 | Deprecated release — upgrade to v2.0.x / v3.0.x |
| **< 1.0.0** | :x: | — | Pre-release versions not supported |

---

## Reporting a Vulnerability

We take the security of `EricksonLopez.ValueObjects` seriously. If you discover a security vulnerability, please do **NOT** open a public GitHub issue.

### Disclosure Process

1. **Email Notification**: Send a detailed description of the vulnerability to [ericksonlopezf@gmail.com](mailto:ericksonlopezf@gmail.com).
2. **Details to Include**:
   - Component / package name and version affected.
   - Proof of Concept (PoC) or reproducible test case.
   - Potential impact and threat vector.
3. **Response Timeline**:
   - **Initial Response**: Within 48 hours acknowledging receipt.
   - **Assessment & Fix**: Security patches are prioritized and developed privately.
   - **Public Advisory**: A CVE or GitHub Security Advisory will be published once the patch is released.

---

## Supply Chain Security & Build Integrity

To ensure maximum supply chain integrity:

1. **Deterministic Builds**: Enabled via `<ContinuousIntegrationBuild>true</ContinuousIntegrationBuild>` in CI/CD.
2. **Source Link & Debug Symbols**: All runtime packages embed untracked sources and include portable symbol packages (`.snupkg`) via SourceLink.
3. **Central Package Management (CPM) & Active NuGetAudit**: Dependencies are strictly pinned in `Directory.Packages.props` with `<CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>` and `<NuGetAudit>true</NuGetAudit>` (`NuGetAuditMode=all`, `NuGetAuditLevel=low`, zero `NU1901`–`NU1904` suppressions).
4. **Zero Warnings & Strong Naming Enforcement**: Compiled with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, `.NET Analyzers (AnalysisLevel=10.0-recommended)`, and fail-closed Strong Name verification during release packaging.

---

## Known Security Boundaries & Invariants

1. **Two-Tier Sensitive Data Protection (PII & Secret Defense — ADR-013)**:
   - **Non-Parsable Secrets & Identity Credentials** (`PasswordHash`, `HmacSha256Hash`, `LicenseKey`, `NationalId`, `PassportNumber`, `EcfAuthSeed`): `ToString()` and `[DebuggerDisplay]` always emit a constant redaction mask (e.g., `***HASHED***`, `***HMAC***`, `***`) and cryptographic hash/key types enforce constant-time `Equals` and `CompareTo`.
   - **Parsable Contact, Fiscal & Banking Identifiers** (`Email`, `PhoneNumber`, `Rnc`, `RncStruct`, `Cedula`, `TaxpayerId`, `Nss`, `Cuit`, `Cuil`, `Cdi`, `Cbu`, `Cvu`, `Rut`, `Nit`, `Rfc`, `Curp`, `Ruc`, `DetractionAccount`): Decorated with `[SensitiveData]` and `[DebuggerDisplay("{ToMaskedString(),nq}")]` so IDE debuggers redact by default, while `ToString()` returns the canonical normalized representation required for `IParsable<T>` round-trip fidelity. Use `vo.ToMaskedString()` or `$"{vo:M}"` whenever writing to application logs or telemetry, and note that validation failure messages (`Error.Description` / `FormatException`) never echo raw rejected inputs.
2. **Fail-Closed Domain Validation & Input Bounds**:
   - Value Objects enforce private constructors, static `Create` factories returning `Result<T>`, pre-allocation span length caps against Large Object Heap (LOH) exhaustion, malformed UTF-16 surrogate rejection prior to Unicode `FormC` normalization, strict ASCII digit enforcement in checksums, and explicit `<= 250 ms` regex timeouts.
3. **Contextual Output Encoding Boundary**:
   - Domain validity guarantees structural and business invariant compliance; it is **not** a substitute for parameterized SQL queries, contextual HTML/JavaScript output encoding, or authorization checks at trust boundaries.
