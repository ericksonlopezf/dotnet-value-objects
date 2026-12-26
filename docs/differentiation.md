# Architectural Differentiation Strategy

> **Core Differentiators of `EricksonLopez.ValueObjects`**

---

## 1. Zero-Allocation Stack Foundations
Unlike libraries relying on class records or boxed structs, scalar Value Objects are pure `readonly record struct` value types. They incur **0 bytes of managed heap allocation** on hot paths.

## 2. Integrated Fowler Lossless Allocation
Built-in mathematical support for Martin Fowler's proportional allocation algorithm distributes remainder pennies without loss, solving a common financial calculation defect in e-commerce and billing systems.

## 3. Dedicated Multi-Country Fiscal Satellites
Pre-packaged, zero-dependency statutory libraries validate official tax IDs and electronic invoice structures for 6 Latin American nations (Dominican Republic, Chile, Colombia, Mexico, Peru, Argentina).

## 4. Live IDE Roslyn Diagnostic Analyzers
Four specialized Roslyn analyzers (`ELVO001`, `ELVO002`, `ELVO003`, `ELVO004`) enforce Domain-Driven Design invariants directly inside the developer's IDE with automated compile-time diagnostics.

## 5. NativeAOT & Trimming First
Core, Fiscal satellites, `Serialization.Json`, and `DomainPrimitives` eliminate dynamic runtime reflection and un-trimmable BCL converters (`Full` NativeAOT & trimming), while `EntityFrameworkCore` and `Dapper` use reflection-free value object factories with explicit `EX-AOT-PARTIAL` notes for upstream ORM registration.
