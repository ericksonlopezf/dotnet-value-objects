# Security Policy & Threat Model

> **Enterprise Security Invariants, PII Protection, and Supply Chain Integrity**

---

## 1. Threat Model & Invariants

### 1.1 Personally Identifiable Information (PII) & Credential Protection (`ADR-013`)
- **Vulnerability:** Sensitive credentials (`PasswordHash`, `LicenseKey`, `NationalId`, `PassportNumber`) and customer PII (`Email`, `PhoneNumber`, `Cedula`, `Rfc`, `Curp`) leaking into plain-text application logs, telemetry, and IDE debugger watch windows.
- **Two-Tier Mitigation (`ADR-013`):**
  1. **Tier 1 — Non-Parsable Secrets & Credentials (`IsSensitive => true`):** Types such as `PasswordHash` (`"***HASHED***"`), `HmacSha256Hash` (`"***..."`), `LicenseKey` (`"XXXX-XXXX-..."`), `NationalId` (`"***"`), `PassportNumber` (`"XXXXXXXXX"`), and `ContactInfo` automatically redact both `ToString()` and `[DebuggerDisplay]`. Raw plaintext is accessible only via explicit `.Value` property access, which persistence adapters read directly to avoid storing `"***"`.
  2. **Tier 2 — Round-Trip Parsable PII (`IParsable<TSelf>`):** Types such as `Email`, `PhoneNumber`, `Cedula`, `TaxpayerId`, `RncStruct`, `Rfc`, and `Curp` return their canonical normalized value in `ToString()` to preserve `T.Parse(x.ToString(), InvariantCulture) == x` (`BC-017`). They automatically redact IDE debugger views via `[DebuggerDisplay("{ToMaskedString(),nq}")]` and provide explicit log redaction via `.ToMaskedString()` and (on `IFormattable` types like `Email`, `PhoneNumber`, `Cedula`, and `RncStruct`) the `:M` format specifier (`$"{email:M}"` -> `"e***@enterprise.com"`, `$"{phone:M}"` -> `"+***1234"`).

### 1.2 Arithmetic Overflow & Inexact Currency Precision
- **Vulnerability:** Fractional cent truncation causing financial loss and reconciliation discrepancies across distributed ledgers.
- **Mitigation:** `Money` operations use high-precision 128-bit `decimal` representations (28–29 significant digits). Fractional distribution uses Martin Fowler's proportional allocation algorithm to ensure exact penny conservation.

---

## 2. Supply Chain Security

1. **Strong Name Key Signing (`.snk`)**: All assemblies are cryptographically signed with an official strong name key.
2. **Sigstore Keyless Provenance Attestation**: Every `.nupkg` published via GitHub Actions receives a cryptographically signed build provenance attestation via OpenID Connect (OIDC).
3. **NuGet Trusted Publishing**: Publishing to NuGet.org is authorized strictly through short-lived GitHub OIDC tokens without long-lived static API secrets.
4. **Deterministic Builds**: Enabled across all projects (`<Deterministic>true</Deterministic>`) to guarantee reproducible binary output from source.
