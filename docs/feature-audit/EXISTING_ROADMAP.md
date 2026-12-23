# ColumnWeaver.NET — Existing Roadmap Reconciliation & Audit Analysis

**Document Version:** 1.0.0  
**Audit Date:** November 2026  
**Product Target:** .NET Framework 4.8 & .NET Standard 2.0 (Compatible with .NET 6/8/9+)  
**Current Milestone:** V2.5 / 1.0.3-beta (NuGet Prerelease)  

---

## 1. Verified Local Planning Materials & Historical Milestones

An exhaustive inspection of local planning documents, design notes, git commit history, and code artifacts was conducted. The sources of truth include:

1. `README.md` (Updated October 2026) — Documents verified engine architecture, benchmark harness, and official V3 roadmap.
2. `implementation_plan.md` & `project_achievements.md` (Dated October 2026) — Architectural design history spanning V1, V2, and V2.5 milestones.
3. `walkthrough_variable_store.md` (Dated April 2026) — Variable Store design specification and typed binding contracts.
4. Git commit history (`git log -n 50 --oneline`) — Verified implementation progression from initial V1 engine through multi-targeting, NCalc upgrades, comparative benchmarks, and documentation enhancements.
5. `docs/` static website and use-case guides.

### Historical Progression & Completed Milestones

| Version / Milestone | Scope & Core Deliverables | Verified Local Status |
|---|---|---|
| **Milestone V1** | 5 core column definitions (`PropertyColumn`, `FormulaColumn`, `ConditionalColumn`, `CustomFunctionColumn`, `FixedTextColumn`), `ParserEngine` dynamic pipeline, `NCalcExpressionEngine` fallback, JSON/XML serializers. | **COMPLETED** |
| **Milestone V2** | `CompiledParserEngine`, LINQ expression trees in `LambdaExpressionEngine`, `ExecutionPlanCompiler`, `ConfigurationValidator` pre-execution diagnostics, topological `DependencyResolver`. | **COMPLETED** |
| **Milestone V2.5** | Deterministic `ExecutionPlanCache` with 64-bit FNV-1a fingerprint, typed variable binding (`${Var}` to `[Var]`), WinForms Live Preview parity with `CompiledParserEngine`, JSON sandbox with `JObjectPropertyResolver`, BenchmarkDotNet suite with `MemoryDiagnoser`. | **COMPLETED** |
| **Post-V2.5 Enhancements** | Multi-targeting `.NET Standard 2.0` and `.NET Framework 4.8`, `ParserConfigurationBuilder` fluent API, cooperative timeout and cancellation deadlines, comparative benchmarks against 6 template engines (Scriban, SmartFormat, Handlebars.Net, Fluid, StringTokenFormatter, TinyString). | **COMPLETED** |

> [!NOTE]
> **Verified Local Plans vs. Unverified External Plans**:
> Local git and documentation records are 100% verified. External GitHub issues or project board data are not bundled locally; all roadmap evaluations in this document are based strictly on verified local repository assets.

---

## 2. Verified V3 Roadmap (Official Future Work)

The official future roadmap documented across `README.md` (lines 322–324), `implementation_plan.md` (lines 80–85), and `project_achievements.md` (lines 90–97) defines the following targeted deliverables:

1. **Web UI / Blazor Configurator (V3):**
   - *Description:* Browser-based visual pipeline designer (Blazor WebAssembly or modern web UI) providing cross-platform parity with the Windows-only WinForms configurator.
   - *Mapping to 50 Features:* Directly addresses **Feature 41: Web-Based Playground**.

2. **REST API & AI-Agent Integration (V3):**
   - *Description:* Cloud-hosted remote pipeline execution microservice with OpenAPI specifications and LLM tool calling interfaces for autonomous data transformation.
   - *Mapping to 50 Features:* Synergizes with **Feature 46: ASP.NET Core Integration** and expands pipeline consumption.

---

## 3. Reconciliation Matrix: All 50 Proposed Features vs. Existing Roadmap

Below is the mapping between the 50 proposed features, their actual code status, and their status in the existing project roadmap:

| ID | Feature | Code Status | Existing Roadmap Status | Roadmap Notes & Intentional Scope |
|---|---|---|---|---|
| 1 | Nested Property Mapping | IMPLEMENTED | Core V1 / V2 | Fully supported via dot-notation in `ReflectionPropertyResolver`. |
| 2 | Collection Mapping | PARTIALLY IMPLEMENTED | Core V1 (Indexed only) | Indexer access `Items[0]` supported. Collection flattening/unwinding (1:N) is not on current roadmap. |
| 3 | Object-to-Object Mapping | NOT IMPLEMENTED | **Intentionally Excluded** | ColumnWeaver is an Object-to-Record/String engine. DTO-to-DTO mapping is explicitly outside project mission. |
| 4 | Multiple Output Formats | IMPLEMENTED | Core V1 | Delimited and fixed-width supported. Standard RFC CSV escaping is left to transport layer by design. |
| 5 | JSON Serialization Column | NOT IMPLEMENTED | Unplanned | Achievable via custom function; no built-in column planned in V3. |
| 6 | XML Serialization Column | NOT IMPLEMENTED | Unplanned | XML configuration serialization supported; XML column data formatting is unplanned. |
| 7 | Dynamic Column Mapping | IMPLEMENTED | Core V1 / V2.5 | Dynamic schema mutation detection with FNV-1a fingerprint invalidation. |
| 8 | Conditional Formatting | IMPLEMENTED | Core V1 / V2 | ConditionalColumn with expression branches and column formatting options. |
| 9 | Default/Fallback Values | IMPLEMENTED | Core V1 / V2.5 | 5 null handling strategies in `NullHandlingConfig`. |
| 10 | Multi-Level Conditional Rules | IMPLEMENTED | Core V1 / V2.5 | Composed via chained conditional columns and logical expressions. |
| 11 | Expression Builder | PARTIALLY IMPLEMENTED | Core V2 (Internal) | Internal recursive-descent compiler exists; public fluent AST builder is not on current roadmap. |
| 12 | Expression Composition | IMPLEMENTED | Core V2 | Topological dependency sorting across columns. |
| 13 | String Manipulation Engine | IMPLEMENTED | Core V1 / V2.5 | Comprehensive casing, padding, trimming, regex rules, and string functions. |
| 14 | Mathematical Functions | IMPLEMENTED | Core V1 / V2.5 | Compiled arithmetic operators + full NCalc function fallback. |
| 15 | Date/Time Functions | PARTIALLY IMPLEMENTED | Core V1 (.NET formats) | .NET format strings and NCalc literals supported; custom math functions can be user-registered. |
| 16 | Lookup/Reference Mapping | PARTIALLY IMPLEMENTED | Core V1 / V2.5 | Achieved via `ReplacementRules` and `Variables`; dedicated lookup table entity unplanned. |
| 17 | Enum Mapping | PARTIALLY IMPLEMENTED | Core V1 | Reflected enum formatting and replacement rules supported; dedicated column unplanned. |
| 18 | Custom Function Registry | IMPLEMENTED | Core V1 | `ICustomFunctionRegistry` and `DefaultFunctionRegistry`. |
| 19 | Dependency-Based Columns | IMPLEMENTED | Core V2 | Automated dependency resolution and cycle rejection. |
| 20 | Reusable Transformation Templates | IMPLEMENTED | Core V1 / V2.5 | JSON/XML serialization, `Snapshot()`, and precompiled clients. |
| 21 | Configuration Versioning | NOT IMPLEMENTED | Backlog Candidate | Useful enhancement; not currently on formal V3 roadmap. |
| 22 | Configuration Import/Export | IMPLEMENTED | Core V1 | JSON and XML serialization in infrastructure; JSON UI open/save. |
| 23 | Schema Validation | IMPLEMENTED | Core V2 / V2.5 | Pre-flight validation of names, expressions, dependencies, and variables. |
| 24 | Dry Run / Preview | IMPLEMENTED | Core V2.5 / UI | UI Live Preview and API `Validate()`. |
| 25 | Detailed Execution Errors | IMPLEMENTED | Core V2 / V2.5 | `ColumnEvaluationException` and `AggregateValidationException`. |
| 26 | Execution Diagnostics | IMPLEMENTED | Core V2.5 | `ParserOptions.EnableDiagnostics` and `ExecutionTrace`. |
| 27 | Async Execution | NOT IMPLEMENTED | **Design Choice** | Parsing is synchronous CPU-bound in-memory transformation. Consumers offload via `Task.Run` if needed. |
| 28 | Batch Processing | IMPLEMENTED | Core V2.5 | `ParseMany` processing >1.17M recs/sec with 57% lower memory. |
| 29 | Streaming Processing | IMPLEMENTED | Core V2.5 | Forward-only single-pass `IEnumerable<string>` streaming. |
| 30 | Thread-Safe Execution | IMPLEMENTED | Core V2.5 | Thread-static buffers, immutable plans, and thread-safe caches. |
| 31 | Fluent API | IMPLEMENTED | Completed Post-V2.5 | `ParserConfigurationBuilder` and `ColumnBuilder` implemented in recent release. |
| 32 | Attribute-Based Mapping | NOT IMPLEMENTED | **Design Choice** | Decoupling schemas from domain models allows multiple client formats per model. |
| 33 | Dependency Injection | NOT IMPLEMENTED | Backlog Candidate | No `IServiceCollection` package yet; consumers use factory registration. |
| 34 | Plugin Architecture | PARTIALLY IMPLEMENTED | Core Architecture | Clean Architecture interfaces provide extensibility; dynamic assembly loading is unplanned. |
| 35 | Custom Type Converters | PARTIALLY IMPLEMENTED | Core V1 | Serializer converter exists; value conversion uses formatters and custom functions. |
| 36 | Expression Caching | IMPLEMENTED | Core V2.5 | Two-tier caching (FNV-1a fingerprint + frozen client). |
| 37 | Reflection Optimization | IMPLEMENTED | Core V2 / V2.5 | Compiled getter delegates and specialized row delegates (`FastRowExecutor`). |
| 38 | Source Generator Support | NOT IMPLEMENTED | Backlog Candidate | Roslyn AOT source generator would benefit NativeAOT environments. |
| 39 | Debugging Support | IMPLEMENTED | Core V2.5 / UI | Tracing diagnostics in code and interactive JSON sandbox in WinForms. |
| 40 | Unit Testing Helpers | NOT IMPLEMENTED | Backlog Candidate | Consumer testing helpers/assertions not yet packaged. |
| 41 | Web-Based Playground | PLANNED | **Formally Planned (V3)** | Blazor WebAssembly / browser configurator documented on V3 roadmap. |
| 42 | Visual Mapping Designer | IMPLEMENTED | UI V1 / V2.5 | Full WinForms desktop configurator for Windows/.NET 4.8. |
| 43 | Live Preview Editor | IMPLEMENTED | UI V2.5 | Real-time preview with CLR objects in WinForms. |
| 44 | Prebuilt Template Gallery | PARTIALLY IMPLEMENTED | Examples / UI | Demo configuration and 11 worked examples exist; no standalone downloadable repository. |
| 45 | CLI Tool | NOT IMPLEMENTED | Backlog Candidate | Command-line tool for headless file parsing/validation. |
| 46 | ASP.NET Core Integration | NOT IMPLEMENTED | Synergistic with V3 | Part of V3 REST API & remote service vision. |
| 47 | EF Core Integration | NOT IMPLEMENTED | Unplanned | Consumes EF queries via `ParseMany(IQueryable.AsNoTracking())`; no native EF package planned. |
| 48 | Excel Integration | NOT IMPLEMENTED | **Out of Scope** | Native `.xlsx` parsing is outside core mission; CSV/TSV outputs are supported. |
| 49 | Benchmark Suite | IMPLEMENTED | Core V2.5 | BenchmarkDotNet suite (14 scenarios) + 6-library comparative suite. |
| 50 | NuGet Documentation and Samples | IMPLEMENTED | Package 1.0.3-beta | Complete NuGet package, XML docs, and 11 runnable examples in `examples/`. |

---

## 4. Architectural Boundaries and Intentional Exclusions

The audit confirms three intentional architectural boundaries that should **not** be treated as missing defects:

1. **Object-to-Object Mapping (Feature 3):** ColumnWeaver.NET is purposefully built for transforming domain objects into structured textual records (delimited rows, fixed-width blocks, logs, financial tickets). It is not an object-to-object mapper (like AutoMapper).
2. **Attribute-Based Model Decoration (Feature 32):** In enterprise environments (such as multi-broker trading), a single internal object must be rendered into dozens of distinct external client formats. Annotating the source class with attributes couples the model to one format and violates separation of concerns. Decoupling the schema into an external `ParserConfiguration` allows multiple independent client schemas to target the same CLR type.
3. **Async Core Execution (Feature 27):** Transforming an in-memory object into a formatted string is a purely CPU-bound operation. Introducing `async`/`await` state machines into the per-column or per-row loop would impose significant allocation and latency penalties. High-throughput batch streaming is already solved via forward-only lazy enumeration (`ParseMany`).

---

## 5. Roadmap Prioritization for Unimplemented Capabilities

Based on customer adoption impact, developer search volume, and codebase synergy, the recommended top 10 development priorities are:

1. **Web UI / Blazor Configurator (Feature 41 — Already V3 Planned):** Cross-platform visual designer running in modern browsers.
2. **Dependency Injection Extensions (Feature 33):** `ColumnWeaver.Extensions.DependencyInjection` with `services.AddColumnWeaver()`.
3. **ASP.NET Core Integration & Output Formatters (Feature 46 — Synergizes with V3 REST service):** Custom `IOutputFormatter` for streaming CSV/fixed-width responses.
4. **CLI Tool (`dotnet-columnweaver`) (Feature 45):** Command-line tool for validating schemas and batch-transforming files in CI/CD.
5. **Configuration Versioning & Migration (Feature 21):** Formal `SchemaVersion` property on `ParserConfiguration` with automated upgrade hooks.
6. **Built-in Date/Time Function Library (Feature 15):** Pre-registering common date operations (`AddDays`, `DateDiff`, `Now`, `FormatDate`) in `DefaultFunctionRegistry`.
7. **Unit Testing Assertions Package (Feature 40):** `ColumnWeaver.Testing` providing fluent assertions (e.g. `AssertColumnWeaver.Configuration(config).IsValid()`).
8. **Prebuilt Industry Template Gallery (Feature 44):** Packaged templates for common financial and data interchange standards (NACHA ACH, FIX 4.4 tag-value/execution, EDI 850 flat-file).
9. **Source Generator for Static Schemas (Feature 38):** Roslyn compile-time source generator for AOT and NativeAOT environments where reflection and dynamic compilation are constrained.
10. **Fluent Custom Function Builder Method (Feature 31 Enhancement):** Add `AddCustomFunction()` to `ParserConfigurationBuilder` for 100% fluent configuration parity.
