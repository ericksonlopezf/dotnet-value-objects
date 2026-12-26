# Mutation Score & Stryker.NET Testing Policy

> **Stryker.NET Mutation Testing Gate across all 14 `stryker-*-config.json` Suites**

---

## 1. Mutation Thresholds (`stryker-*-config.json`)

| Threshold | Score Target | Behavior |
|---|---|---|
| **High** | **≥ 100%** | Ideal quality target |
| **Low** | **≥ 98%** | Acceptable target |
| **Break** | **< 95%** | Hard CI quality gate failure (non-zero exit code) |

---

## 2. Empirical v3.0.0 Candidate Verification Snapshot

Measured across all 14 package Stryker configurations (`--test-runner mtp`):

| Package | Killed + Timeout | Total Tested | Mutation Score | Gate (`>= 95%`) |
|---|---:|---:|---:|:---:|
| `EricksonLopez.ValueObjects.DomainPrimitives` | 66 | 66 | 100.00% | PASS |
| `EricksonLopez.ValueObjects.Dapper` | 239 | 242 | 98.76% | PASS |
| `EricksonLopez.ValueObjects.Testing` | 156 | 158 | 98.73% | PASS |
| `EricksonLopez.ValueObjects.Fiscal.DominicanRepublic` | 2,884 | 2,955 | 97.60% | PASS |
| `EricksonLopez.ValueObjects.Analyzers` | 272 | 281 | 96.80% | PASS |
| `EricksonLopez.ValueObjects.Fiscal.Chile` | 512 | 531 | 96.42% | PASS |
| `EricksonLopez.ValueObjects.Fiscal.Colombia` | 666 | 691 | 96.38% | PASS |
| `EricksonLopez.ValueObjects.Generators` | 1,391 | 1,448 | 96.06% | PASS |
| `EricksonLopez.ValueObjects.Fiscal.Peru` | 952 | 994 | 95.77% | PASS |
| `EricksonLopez.ValueObjects.Fiscal.Argentina` | 1,397 | 1,461 | 95.62% | PASS |
| `EricksonLopez.ValueObjects.EntityFrameworkCore` | 192 | 201 | 95.52% | PASS |
| `EricksonLopez.ValueObjects.Fiscal.Mexico` | 1,142 | 1,197 | 95.41% | PASS |
| `EricksonLopez.ValueObjects` | 6,553 | 6,875 | 95.32% | PASS |
| `EricksonLopez.ValueObjects.Serialization.Json` | 1,326 | 1,392 | 95.26% | PASS |

All **14 / 14** packages satisfy the `>= 95.00%` Stryker.NET break threshold (`17,748` killed+timeout / `18,492` valid mutants = `95.98%` aggregate) with `thresholds.break = 95` preserved verbatim and zero `ignore-mutations` suppressions.
