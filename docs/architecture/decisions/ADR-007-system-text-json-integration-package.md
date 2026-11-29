# ADR-007 — System.Text.Json Integration Package

| Field | Value |
| --- | --- |
| Status | **Accepted** |
| Date | 2026-11-29 |
| Deciders | SmartEnum Product Owner / maintainers |
| Scope | Optional System.Text.Json integration package |
| Related | [ADR-002](ADR-002-instance-discovery.md), [ADR-005](ADR-005-lookup-and-equality.md), [ADR-006](ADR-006-single-nuget-package-distribution.md) |
| Turkish | [ADR-007-system-text-json-integration-package.tr.md](ADR-007-system-text-json-integration-package.tr.md) |

This record accepts the M2.13 design for a dedicated System.Text.Json integration package. It does not change Core discovery, registry validation, lookup, equality, or the single-package Core+generator distribution accepted in ADR-002 through ADR-006.

## Context

SmartEnum Core exposes closed domain types with `Name` / `Value`, registry validation, and lookup APIs (`From*` / `TryFrom*` / `Contains*`) accepted in ADR-005. The Core assembly has **zero** runtime package dependencies (ADR-006). JSON serialization and deserialization are not implemented in Core.

Consumers need a supported way to serialize SmartEnum instances with System.Text.Json without pulling System.Text.Json into Core. Repository planning text previously described `SmartEnum.SystemTextJson` as planned and “not in this repository”; Product Owner accepted placing the integration package **in this repository** as a separate NuGet package.

## Decision

### Architecture

**Accepted:**

- Ship a separate NuGet package `SmartEnum.SystemTextJson`.
- Host the package project in the existing SmartEnum repository.
- Keep Core free of System.Text.Json dependencies.
- Target `net10.0` initially.
- Align the initial preview version number with Core.

### Converter API

**Accepted:**

- Provide `SmartEnumJsonConverter<TEnum, TValue> : JsonConverter<TEnum>`.
- Provide `SmartEnumJsonConverterMode` with **Name** (default) and **Value**.
- Register converters explicitly via `AddSmartEnumConverter<TEnum, TValue>()`.
- The extension returns `JsonSerializerOptions` for fluent configuration.
- Instantiate and register closed generic converters without reflection-heavy type discovery.
- Do **not** include `JsonConverterFactory` in the MVP.
- Do **not** include attribute-based `[JsonConverter]` registration in the MVP.

### Serialization contract

**Accepted:**

- Name matching uses `StringComparer.Ordinal` (aligned with ADR-005).
- Unknown names and values produce `JsonException`.
- JSON `null` and null instances follow System.Text.Json **reference-type** default behavior (`HandleNull` remains false).
- Nullable reference annotations (`TEnum` vs `TEnum?`) do **not** create different runtime converter behavior; both share the same CLR type.
- Initial Value-mode `TValue` support is limited to `int` and `string`.
- Universal `TValue` compatibility is **not** claimed.
- Core validation failures (`SmartEnumValidationException`) must **not** be swallowed.

### Registration contract

**Accepted:**

- `AddSmartEnumConverter` throws `ArgumentNullException` when `options` is null.
- Throws `InvalidOperationException` when `options` is read-only.
- Throws `InvalidOperationException` when any existing converter returns `true` for `CanConvert(typeof(TEnum))` (same converter twice, or another converter for the same SmartEnum type).
- Duplicate detection iterates `options.Converters` and calls `CanConvert`; it must **not** use assembly scanning or reflection-heavy discovery.

### Source-generated JSON (`JsonSerializerContext`)

**Accepted:**

- `JsonSerializerContext` support is mandatory for MVP.
- Register SmartEnum converters on a **mutable** `JsonSerializerOptions` instance **before** constructing the context.
- Construct a **new** context instance with those same options (do not use cloning `Context.Default.Options` and rebinding `Default` as the primary pattern).
- Serialize and deserialize using the context-generated `JsonTypeInfo`.
- Metadata generation mode is mandatory.
- Metadata + serialization optimization receives a smoke test.
- Custom converters are not on the System.Text.Json fast path; metadata fallback must remain available.
- Optimization-only mode is **not** claimed as supported.
- Root SmartEnum serialization is optional in MVP; DTO properties and collections are mandatory.

### Future validation

**Accepted:**

- Native AOT and trimming validation for this integration package are **separate** work packages.
- Existing Core AOT/trimming evidence (M2.11) must **not** be presented as evidence for `SmartEnum.SystemTextJson`.

## Options considered

| Alternative | Outcome |
| --- | --- |
| Embed converters in Core | Rejected — would add System.Text.Json coupling and break the zero runtime-dependency boundary |
| Separate repository for the integration package | Rejected for MVP — thin converter layer benefits from shared ADRs, CI, and versioning in this repo |
| `JsonConverterFactory` with base-type discovery | Rejected for MVP — reflection/AOT and source-gen tension |
| Attribute-based registration only | Rejected for MVP — requires parameterless constructor constraints; explicit options registration is primary |
| Distinguish null for `TEnum` vs `TEnum?` inside one converter | Rejected — not reliably possible for reference types at runtime |
| Claim universal `TValue` / AOT compatibility in MVP | Rejected — evidence-bound scope only |

## Consequences

### Positive

- Core remains lightweight and dependency-free.
- Serialization reuses accepted public lookup APIs.
- Explicit registration is AOT-friendly relative to type-scanning factories.
- Source-generated JSON has a documented, valid options→context construction path.

### Trade-offs

- Consumers must register each SmartEnum domain type explicitly.
- Value mode is limited to the documented `TValue` matrix.
- Nullability annotations are not enforced by the converter.
- Attribute-based registration is deferred.
- AOT/trim for the integration package requires separate evidence.

## Testing and verification expectations

MVP verification should cover:

- Name and Value round-trips for supported domains.
- Unknown name/value → `JsonException`.
- JSON null → null under reference-type defaults.
- Ordinal case sensitivity.
- DTO properties and collections.
- Registration duplicate and read-only guards.
- `JsonSerializerContext` with converters registered before context construction, Metadata mode mandatory, Metadata + Serialization smoke.

Packaging, README/MANIFEST/ROADMAP wording alignment, and release validation are implementation/milestone concerns governed by M2.13 work packages; they do not alter Core ADR-002–ADR-006 decisions.

## References

- Final M2.13 Design Proposal (Product Owner accepted)
- [ADR-005](ADR-005-lookup-and-equality.md) — Lookup and Equality API
- [ADR-006](ADR-006-single-nuget-package-distribution.md) — Single NuGet package distribution
- Microsoft documentation: System.Text.Json custom converters (`HandleNull`, converter registration)
- Microsoft documentation: `JsonSerializerContext` options association
- `ADR-007-system-text-json-integration-package.tr.md`
