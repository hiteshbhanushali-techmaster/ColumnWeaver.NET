# ColumnWeaver.NET — Future Product Roadmap & Architectural Specifications

**Document Version:** 1.0  
**Date:** November 3, 2026  
**Author:** Principal .NET Architect & Product Strategist  
**Status:** Approved for Implementation Planning  
**Target Solution:** `ColumnWeaver.NET.sln`  
**Current Production Baseline:** v`1.0.3-beta` (.NET Framework 4.8 & .NET Standard 2.0)  

---

## Executive Summary & Strategic Direction

ColumnWeaver.NET has established a sound, high-throughput core engine capable of transforming .NET objects into client-specific structured records (delimited and fixed-width) at over **1.17 million records/sec per core** with sub-110 ns single-record latency.

The strategic mission of future development is **not** to morph ColumnWeaver.NET into an in-memory object-to-object mapper (e.g. AutoMapper), nor to clutter domain models with formatting attributes. The architectural vision remains sharply focused:

> **To be the most efficient, configurable, and client-adaptable object-to-structured-record transformation engine in the .NET ecosystem.**

To realize this vision while protecting the core engine's zero-dependency, high-throughput nature, future evolution is structured across three distinct releases:
1. **Milestone V3.0 — Core Transformation & Developer Experience:** Elevates the foundational library with collection flattening (1:N cardinality), first-class enum and lookup columns, built-in financial and date/time functions, configuration versioning, and first-party dependency injection.
2. **Milestone V3.1 — Integration, Tooling & Ecosystem:** Delivers developer ecosystem packages including a global CLI tool for CI/CD batch operations, ASP.NET Core output formatters, a fluent testing assertions package, and an industry template gallery.
3. **Milestone V4.0 — Cross-Platform Visual Experience & Native AOT:** Introduces a modern WebAssembly/Blazor visual designer and evaluates Roslyn incremental source generators for ahead-of-time (AOT) trimmed environments.

---

## Roadmap Dependency Matrix

The following matrix identifies architectural dependencies between roadmap features to establish the correct delivery order:

```mermaid
flowchart TD
    Core["Current Baseline: v1.0.3-beta (Core, App, Infra, WinForms UI)"]

    subgraph V3.0 ["Milestone V3.0: Core Transformation & DevEx"]
        F5["Feature 5: Config Versioning & Migration"]
        F3["Feature 3: Built-in Date/Time & Math Library"]
        F4["Feature 4: Enum & Lookup Columns"]
        F2["Feature 2: Collection Flattening (1:N Transformation)"]
        F1["Feature 1: Dependency Injection Support"]
    end

    subgraph V3.1 ["Milestone V3.1: Integration & Tooling"]
        F6["Feature 6: CLI Batch Processing Tool"]
        F7["Feature 7: ASP.NET Core Output Formatter"]
        F8["Feature 8: Testing Assertions Package"]
        F9["Feature 9: Prebuilt Industry Template Gallery"]
    end

    subgraph V4.0 ["Milestone V4.0: Visual Experience & Advanced Execution"]
        F10["Feature 10: Blazor / WebAssembly Visual Playground"]
        AdvA["Advanced Feature A: Roslyn Incremental Source Generator"]
    end

    Core --> F5
    Core --> F3
    Core --> F4
    Core --> F2
    Core --> F1

    F5 --> F6
    F1 --> F6
    F2 --> F6

    F1 --> F7
    F2 --> F7

    F5 --> F8
    F4 --> F8

    F4 --> F9
    F5 --> F9
    F2 --> F9

    F5 --> F10
    F10 -.-> F9
    Core --> AdvA
```

---

## Detailed Specifications: Consolidated Top 10 Features

---

### Feature 1: Dependency Injection Support (`ColumnWeaver.Extensions.DependencyInjection`)

#### 1. Business and Developer Value
Modern .NET applications (ASP.NET Core, Worker Services, Azure Functions) require idiomatic `IServiceCollection` integration. Currently, developers must manually construct `ColumnWeaverClient` instances or implement their own caching wrappers. Providing first-party DI support enables standardized lifecycle management, named client configuration, and automatic singleton execution plan reuse.

#### 2. Current Implementation Status
**NOT IMPLEMENTED** (0% in codebase). Currently, clients are created via static factory methods on `ColumnWeaverClient`.

#### 3. Reusable Classes and Interfaces
- [`ColumnWeaverClient`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET/ColumnWeaverClient.cs)
- [`ParserConfiguration`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Core/ParserConfiguration/ParserConfiguration.cs)
- [`ExecutionPlanCache`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Application/Execution/ExecutionPlanCache.cs)

#### 4. Architectural Impact
The core library (`ColumnWeaver.NET`) must remain completely free of DI dependencies. A dedicated satellite package will encapsulate DI abstractions.

#### 5. Proposed Package and Boundaries
- **New Package:** `ColumnWeaver.Extensions.DependencyInjection`
- **Dependencies:** `ColumnWeaver.NET (>= 1.0.3)`, `Microsoft.Extensions.DependencyInjection.Abstractions (>= 2.1.0)`

#### 6. Proposed Public API & C# Example
```csharp
namespace ColumnWeaver.Extensions.DependencyInjection
{
    public interface IColumnWeaverFactory
    {
        ColumnWeaverClient GetClient(string configurationName);
        ColumnWeaverClient GetClient<TSource>(string configurationName);
    }

    public static class ColumnWeaverServiceCollectionExtensions
    {
        public static IServiceCollection AddColumnWeaver(
            this IServiceCollection services,
            Action<ColumnWeaverOptionsBuilder> configure);
    }
}

// Usage in Program.cs:
builder.Services.AddColumnWeaver(options =>
{
    options.AddConfiguration("TradingExport", tradingConfig, precompileFor: typeof(TradeRecord));
    options.AddConfigurationFromJsonFile("BankingExport", "Configurations/banking.json");
});

// Consumption in a service:
public class TradeExportService
{
    private readonly ColumnWeaverClient _client;

    public TradeExportService(IColumnWeaverFactory factory)
    {
        _client = factory.GetClient<TradeRecord>("TradingExport");
    }

    public string Export(TradeRecord trade) => _client.Parse(trade);
}
```

#### 7. Compatibility Impact
- .NET Standard 2.0 compatible.
- Supports .NET Framework 4.8 via `Microsoft.Extensions.DependencyInjection` 2.1+.
- Fully compatible with .NET 6/8/9+.

#### 8. Target Framework Requirements
`netstandard2.0` and `net8.0`.

#### 9. Testing Requirements
- Unit tests verifying service registration lifetimes (Singleton for precompiled clients, Transient/Scoped for factory).
- Multi-threaded concurrency tests verifying that multiple threads obtain identical cached instances without race conditions.
- Error tests verifying descriptive exceptions when requesting an unregistered configuration name.

#### 10. Performance Requirements
Factory lookup (`GetClient`) must complete in $\le 25\text{ ns}$ via cached `ConcurrentDictionary<string, ColumnWeaverClient>` lookups without heap allocations.

#### 11. Risks and Open Questions
- *Question:* Should configuration changes on disk (JSON reload on change) invalidate the DI factory's precompiled client automatically?
- *Decision:* Yes, via `IOptionsMonitor<T>` or a file watcher trigger that calls `client.Recompile()`.

#### 12. Acceptance Criteria
- `services.AddColumnWeaver()` successfully registers options, factory, and precompiled clients.
- Resolving `IColumnWeaverFactory` and calling `GetClient()` returns thread-safe precompiled clients.
- Zero references to `Microsoft.Extensions.DependencyInjection` in `ColumnWeaver.NET.Core` or `ColumnWeaver.NET`.

#### 13. Dependencies
None. Can be built immediately.

#### 14. Suggested Release Milestone
**Milestone V3.0**

---

### Feature 2: Collection Flattening and Mapping (1:N Transformation)

#### 1. Business and Developer Value
Currently, ColumnWeaver transforms one input object into exactly one output row ($1:1$). If a customer order contains 5 line items, developers must manually flatten the collection prior to calling `Parse`. Adding native collection flattening enables ColumnWeaver to emit multiple structured rows from a single parent object ($1:N$).

#### 2. Current Implementation Status
**PARTIALLY IMPLEMENTED**. Index-based collection access is supported (`Items[0].Price`), but dynamic expansion across an unknown number of items is not.

#### 3. Reusable Classes and Interfaces
- [`ReflectionPropertyResolver`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Infrastructure/Reflection/ReflectionPropertyResolver.cs)
- [`ColumnWeaverClient.ParseMany`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET/ColumnWeaverClient.cs)
- [`CompiledParserEngine`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Application/Engines/CompiledParserEngine.cs)

#### 4. Architectural Impact
Requires introducing a `CollectionExpansionConfig` in `ParserConfiguration` and an overload `ParseFlattened(object source)` returning `IEnumerable<string>`. The single-record `Parse(object)` remains unchanged to maintain $1:1$ backward compatibility.

#### 5. Proposed Package and Boundaries
Core library (`ColumnWeaver.NET.Core` and `ColumnWeaver.NET.Application`).

#### 6. Proposed Public API & C# Example
```csharp
namespace ColumnWeaver.NET.Core.ParserConfiguration
{
    public class CollectionExpansionConfig
    {
        public string CollectionPath { get; set; } = string.Empty;
        public string ItemAlias { get; set; } = "Item";
        public EmptyCollectionBehavior EmptyBehavior { get; set; } = EmptyCollectionBehavior.EmitRowWithNulls;
    }

    public enum EmptyCollectionBehavior
    {
        EmitRowWithNulls,
        SkipRow,
        ThrowException
    }
}

// In ColumnWeaverClient:
public IEnumerable<string> ParseFlattened(object? source);
public IEnumerable<string> ParseFlattenedMany(IEnumerable<object?> sources);

// Usage:
var config = new ParserConfiguration
{
    CollectionExpansion = new CollectionExpansionConfig
    {
        CollectionPath = "Order.LineItems",
        ItemAlias = "Item"
    },
    Columns =
    {
        new PropertyColumn { Name = "OrderId", PropertyPath = "Order.Id" },
        new PropertyColumn { Name = "Sku",     PropertyPath = "${Item}.Sku" },
        new PropertyColumn { Name = "Price",   PropertyPath = "${Item}.Price" }
    }
};

// Emits one row per LineItem in the Order:
foreach (var row in client.ParseFlattened(order))
{
    Console.WriteLine(row);
}
```

#### 7. Compatibility Impact
Non-breaking. The default `Parse(object)` retains its exact $1:1$ signature and execution path.

#### 8. Target Framework Requirements
Multi-targeted across `net48` and `netstandard2.0`.

#### 9. Testing Requirements
- Test orders with 0, 1, and 50 line items.
- Test nested null collections.
- Verify `EmptyCollectionBehavior.EmitRowWithNulls` vs `SkipRow`.
- Test combination with formulas combining parent fields (`Order.Discount`) and child fields (`Item.Price`).

#### 10. Performance Requirements
Streaming through `ParseFlattened` must not allocate intermediate collections (`List<string>`), yielding rows lazily with $\le 150\text{ ns}$ per child record.

#### 11. Risks and Architectural Evaluation: Multiple & Nested Collections
Handling collections that exceed simple single-level arrays introduces complex cardinality and memory choices:
- **Multiple Collections at Same Depth (e.g. `Order.LineItems` and `Order.TaxEntries`):**
  - *Option A — Cartesian Product ($N \times M$ rows):* Emits every combination of line items and tax entries. While mathematically complete, this causes exponential row inflation and misleading duplicated data if collections are independent.
  - *Option B — Positional Pairing / Zip ($ \max(N, M) $ rows):* Matches item $i$ with tax entry $i$, emitting nulls when one collection ends. However, this implicitly assumes positional correlation, which rarely exists in normalized domain models.
  - *Option C — Explicit Primary Collection (Recommended for V3.0):* The schema designates exactly one driving collection path (`CollectionPath = "Order.LineItems"`). Secondary sibling collections cannot be expanded into rows concurrently; they must be accessed via fixed indexing (`TaxEntries[0].Amount`) or aggregated functions.
- **Hierarchical / Deep Nested Collections (1:N:M, e.g. `Order` $\to$ `LineItems` $\to$ `SerialNumbers`):**
  - Requires depth-first recursive traversal where leaf elements drive row emission while parent and grandparent properties are repeated down the branch. This is planned as a follow-up enhancement after single-tier flattening is validated.

#### 12. Acceptance Criteria
- `ParseFlattened` emits $N$ rows for a collection of $N$ items.
- Parent properties are repeated across all child rows correctly.
- Empty and null collections obey `EmptyCollectionBehavior`.
- Clear exception thrown if multiple concurrent collection paths are configured without an explicit primary driving collection.

#### 13. Dependencies
None.

#### 14. Suggested Release Milestone
**Milestone V3.0**

---

### Feature 3: Built-in Date/Time and Math Function Library

#### 1. Business and Developer Value
Currently, custom functions must be registered manually via `CustomFunctionRegistry.Register()`. Common financial formatting operations (e.g. `DateAdd`, `FormatDate`, `Round`, `Ceiling`) require every host project to write boilerplate delegates. Shipping an out-of-the-box standard library of deterministic, culture-aware functions dramatically increases developer productivity.

#### 2. Current Implementation Status
**PARTIALLY IMPLEMENTED**. Custom function infrastructure exists ([`ICustomFunctionRegistry`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Core/Interfaces/ICustomFunctionRegistry.cs), [`CustomFunctionRegistry`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Application/Registries/CustomFunctionRegistry.cs)), but only user-registered delegates are executed.

#### 3. Reusable Classes and Interfaces
- [`ICustomFunctionRegistry`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Core/Interfaces/ICustomFunctionRegistry.cs)
- [`CustomFunctionRegistry`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Application/Registries/CustomFunctionRegistry.cs)
- [`CustomFunctionColumn`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Core/Columns/CustomFunctionColumn.cs)

#### 4. Architectural Impact
Create a static `StandardFunctionLibrary` class that registers default deterministic functions into `CustomFunctionRegistry.Default` during initialization. User-registered functions retain precedence to prevent breaking changes.

#### 5. Proposed Package and Boundaries
`ColumnWeaver.NET.Application` (internal library) and `ColumnWeaver.NET.Core` (enums/options).

#### 6. Proposed Public API & Built-in Functions
The initial standard library consists of exactly 8 built-in deterministic functions:
1. `FormatDate(date, format)`: Formats `DateTime` or `DateTimeOffset` with standard format strings.
2. `DateAdd(date, interval, number)`: Adds days, months, or years to a date.
3. `DateDiff(interval, start, end)`: Calculates the difference between two dates in integer units.
4. `Round(val, decimals)`: MidpointRounding-aware decimal and double rounding.
5. `Ceiling(val)`: Smallest integral value greater than or equal to the specified number.
6. `Floor(val)`: Largest integral value less than or equal to the specified number.
7. `Coalesce(val1, val2, ...)`: Returns the first non-null argument from a parameter list.
8. `Substring(str, startIndex, length)`: Safe substring extraction with bounds clamping.

```csharp
// Configuration usage:
new CustomFunctionColumn
{
    Name = "SettlementDate",
    FunctionName = "DateAdd",
    Parameters = { "${TradeDate}", "Days", "2" },
    Formatting = new FormattingOptions { FormatString = "yyyyMMdd" }
}
```

#### 7. Compatibility Impact
100% backward compatible. Existing custom functions override standard functions if registered under the same name.

#### 8. Target Framework Requirements
`net48` and `netstandard2.0`.

#### 9. Testing Requirements
- Culture test suite (invariance across US, UK, German, Japanese culture settings).
- Leap year, daylight saving, and timezone boundary tests for `DateAdd`/`DateDiff`.
- Null propagation tests (null inputs yield null without throwing).

#### 10. Performance Requirements
Standard function delegates must be compiled delegates executing in $\le 80\text{ ns}$ per invocation with zero allocations for numeric/math functions.

#### 11. Risks and Open Questions
- *Question:* Should time-dependent functions like `Now()` or `UtcNow()` be included?
- *Decision:* No. Functions should be deterministic given their inputs. Pass runtime timestamps via `config.Variables["RunTime"]` to preserve reproducible benchmark results and test determinism.

#### 12. Acceptance Criteria
- 8 standard functions available out of the box without manual registration.
- Custom user registrations override standard functions cleanly.
- Full parity across .NET Framework 4.8 and modern .NET.

#### 13. Dependencies
None.

#### 14. Suggested Release Milestone
**Milestone V3.0**

---

### Feature 4: Dedicated Enum and Lookup Columns (`EnumColumn`, `LookupColumn`)

#### 1. Business and Developer Value
Financial feeds, EDI systems, and banking flat files constantly translate internal domain values to partner-specific codes (e.g. `OrderStatus.Filled` $\to$ `"F"`, `CurrencyCode` $\to$ Numeric ISO 4217 `"840"`). Currently, this requires complex chained `ReplacementRules` or nested ternary expressions. Dedicated `EnumColumn` and `LookupColumn` classes make value translation declarative, self-documenting, and fast.

#### 2. Current Implementation Status
**PARTIALLY IMPLEMENTED**. Value replacement rules exist ([`ReplacementRule`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Core/Models/ReplacementRule.cs)), but require per-column regex/string arrays without typed enum reflection or external dictionary binding.

#### 3. Reusable Classes and Interfaces
- [`ColumnDefinition`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Core/Columns/ColumnDefinition.cs)
- [`IColumnNode`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Application/Execution/IColumnNode.cs)
- [`SpecializedPipelineBuilder`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Application/Compilers/SpecializedPipelineBuilder.cs)

#### 4. Architectural Impact
Add two new column classes inheriting from `ColumnDefinition` in `Core`. Add corresponding compiled nodes in `Application`.

#### 5. Proposed Package and Boundaries
`ColumnWeaver.NET.Core` and `ColumnWeaver.NET.Application`.

#### 6. Proposed Public API & C# Example
```csharp
namespace ColumnWeaver.NET.Core.Columns
{
    public class EnumColumn : ColumnDefinition
    {
        public string PropertyPath { get; set; } = string.Empty;
        public EnumFormat Format { get; set; } = EnumFormat.Name;
        public Dictionary<string, string> ValueMap { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public string? DefaultValue { get; set; }
    }

    public enum EnumFormat { Name, Value, CustomMap }

    public class LookupColumn : ColumnDefinition
    {
        public string SourcePath { get; set; } = string.Empty;
        public string LookupDictionaryName { get; set; } = string.Empty;
        public string? MissingKeyFallback { get; set; }
    }
}

// In ParserConfiguration:
config.LookupDictionaries["IsoCurrencies"] = new Dictionary<string, string>
{
    ["USD"] = "840",
    ["EUR"] = "978",
    ["GBP"] = "826"
};

config.Columns.Add(new LookupColumn
{
    Name = "CurrencyIso",
    SourcePath = "Currency",
    LookupDictionaryName = "IsoCurrencies",
    MissingKeyFallback = "000"
});
```

#### 7. Compatibility Impact
100% backward compatible. Adds new column types to the existing polymorphic serialization hierarchy.

#### 8. Target Framework Requirements
`net48` and `netstandard2.0`.

#### 9. Testing Requirements
- Serialization round-trip tests (JSON and XML).
- Valid enum mapping, undefined enum integer values, and flags enums.
- Lookup dictionary missing keys, null keys, case-sensitivity rules.

#### 10. Performance Requirements
Lookup resolution should execute via direct `Dictionary<string, string>.TryGetValue` in $\le 30\text{ ns}$ per record.

#### 11. Risks and Open Questions
- *Question:* Should `LookupColumn` support asynchronous database calls?
- *Decision:* Absolutely not. Database lookups must be resolved prior to transformation or cached in memory. The core transformation engine remains strictly synchronous and in-memory.

#### 12. Acceptance Criteria
- `EnumColumn` supports integer, name, and custom dictionary mappings.
- `LookupColumn` resolves values against named dictionaries in `ParserConfiguration`.
- Full serialization support in `JsonConfigurationSerializer` and `XmlConfigurationSerializer`.

#### 13. Dependencies
None.

#### 14. Suggested Release Milestone
**Milestone V3.0**

---

### Feature 5: Configuration Versioning and Migration Pipeline

#### 1. Business and Developer Value
Enterprises store transformation configurations in databases or Git repositories over years. As schemas evolve (e.g. adding columns, deprecating fields, changing delimiters), loading an older configuration into a newer engine version must be safe and automated. Configuration versioning provides auditability and backward compatibility guarantees.

#### 2. Current Implementation Status
**NOT IMPLEMENTED** (0% in codebase). Configurations currently have no `SchemaVersion` property.

#### 3. Reusable Classes and Interfaces
- [`ParserConfiguration`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Core/ParserConfiguration/ParserConfiguration.cs)
- [`JsonConfigurationSerializer`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Application/Serialization/JsonConfigurationSerializer.cs)
- [`XmlConfigurationSerializer`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Application/Serialization/XmlConfigurationSerializer.cs)
- [`ConfigurationValidator`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Application/Validation/ConfigurationValidator.cs)

#### 4. Architectural Impact
- Add `int SchemaVersion { get; set; } = 1;` to `ParserConfiguration`.
- Introduce `IConfigurationMigrator` pipeline in `Application`.
- Serializers automatically detect schema version and execute migrations sequentially.

#### 5. Proposed Package and Boundaries
`ColumnWeaver.NET.Core` and `ColumnWeaver.NET.Application`.

#### 6. Proposed Public API & C# Example
```csharp
namespace ColumnWeaver.NET.Core.Interfaces
{
    public interface IConfigurationMigration
    {
        int SourceVersion { get; }
        int TargetVersion { get; }
        void Migrate(ParserConfiguration configuration);
    }
}

// In Application:
public class ConfigurationMigrationManager
{
    public static readonly int CurrentSchemaVersion = 2;
    public void RegisterMigration(IConfigurationMigration migration);
    public ParserConfiguration MigrateToLatest(ParserConfiguration config);
}
```

#### 7. Compatibility Impact & Migration Mechanics for Legacy Schemas
Legacy configurations authored in V1/V2 without a version header remain 100% loadable:
- **JSON Serialization Backward Compatibility:** In `JsonConfigurationSerializer`, the `SchemaVersion` property on `ParserConfiguration` defaults to `1` in its C# constructor. If an existing JSON payload lacks the `"SchemaVersion"` property, Newtonsoft.Json ignores the missing field and leaves `config.SchemaVersion = 1`.
- **XML Serialization Backward Compatibility:** In `XmlConfigurationSerializer`, the property is decorated with `[XmlElement(ElementName = "SchemaVersion", IsNullable = true)]`. When reading legacy XML documents where `<SchemaVersion>` is absent, the XML reader sets the value to `null`, which the property getter coalesces to `1`.
- **Automated Sequential Migration:** Upon deserialization, `ConfigurationMigrationManager` inspects `config.SchemaVersion`. If `loadedVersion < CurrentSchemaVersion`, it executes registered migration handlers sequentially (e.g. `V1ToV2`, then `V2ToV3`). If `loadedVersion == CurrentSchemaVersion`, migration is bypassed entirely with zero performance cost.

#### 8. Target Framework Requirements
`net48` and `netstandard2.0`.

#### 9. Testing Requirements
- Multi-step migration tests (V1 $\to$ V2 $\to$ V3).
- Regression tests asserting that legacy V1 JSON and XML files lacking `SchemaVersion` load identically to their current behavior.
- Verification that migrated configurations pass validation via `ConfigurationValidator`.

#### 10. Performance Requirements
Migration is executed once at schema load time. Zero overhead on subsequent `Parse()` calls.

#### 11. Risks and Open Questions
- *Risk:* In-place schema mutation during migration could invalidate pre-existing cached execution plans if not handled through `Snapshot()`.
- *Mitigation:* `ConfigurationMigrationManager.MigrateToLatest()` returns a validated cloned configuration snapshot, preserving the original deserialized tree for auditability.

#### 12. Acceptance Criteria
- `SchemaVersion` serialized in JSON and XML.
- Automatic migration execution when loading legacy configurations.
- Unversioned configurations smoothly upgraded.

#### 13. Dependencies
None.

#### 14. Suggested Release Milestone
**Milestone V3.0**

---

### Feature 6: CLI Batch Processing Tool (`ColumnWeaver.CLI`)

#### 1. Business and Developer Value
DevOps engineers, data analysts, and automated ETL pipelines frequently need to transform bulk data files (CSV, TSV, JSON) without writing C# code. A cross-platform global CLI tool allows ColumnWeaver to be invoked directly in shell scripts, Docker containers, and CI/CD pipelines.

#### 2. Current Implementation Status
**NOT IMPLEMENTED** (0% in codebase).

#### 3. Reusable Classes and Interfaces
- [`ColumnWeaverClient`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET/ColumnWeaverClient.cs)
- [`JsonConfigurationSerializer`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Application/Serialization/JsonConfigurationSerializer.cs)
- [`JObjectPropertyResolver`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Application/Resolvers/JObjectPropertyResolver.cs) (for schema validation and dynamic JSON file parsing)

#### 4. Architectural Impact
Independent console executable project. No changes to the core library.

#### 5. Proposed Package and Boundaries
- **Project:** `tools/ColumnWeaver.CLI`
- **Package:** `ColumnWeaver.CLI` (Packaged as a .NET Tool)
- **Dependencies:** `ColumnWeaver.NET`, `System.CommandLine (>= 2.0.0-beta4)`

#### 6. Proposed Command Line Interface
```bash
# Install as a global tool:
dotnet tool install -g ColumnWeaver.CLI

# Validate a schema:
columnweaver validate --config schema.json

# Transform a JSON records file into fixed-width records:
columnweaver transform \
  --config schema.json \
  --input data/trades.json \
  --output data/trades.txt \
  --threads 4 \
  --report-stats
```

#### 7. Compatibility Impact
None. Standalone CLI tool.

#### 8. Target Framework Requirements
`net8.0` (Cross-platform Windows, Linux, macOS).

#### 9. Testing Requirements
- End-to-end CLI command execution tests with exit codes:
  - 0: Success.
  - 1: Configuration validation failure.
  - 2: Input file not found or invalid format.
  - 3: Unhandled transformation error.
- Large file benchmark test (1,000,000 records transformed in $\le 3\text{ seconds}$).

#### 10. Performance Requirements
Streaming batch transformation must process $\ge 500,000\text{ records/sec}$ on modern multi-core CPUs.

#### 11. Risks and Open Questions
- *Question:* Should the CLI support reading from `stdin` and writing to `stdout`?
- *Decision:* Yes! Supporting `cat input.json | columnweaver transform --config schema.json > output.csv` enables seamless Unix pipe composition.

#### 12. Acceptance Criteria
- Packaged as a standard .NET tool (`dotnet tool`).
- Validates schemas, outputs clear diagnostic errors.
- Streams input files line-by-line with minimal memory usage.

#### 13. Dependencies
Features 1, 4, 5.

#### 14. Suggested Release Milestone
**Milestone V3.1**

---

### Feature 7: ASP.NET Core Integration and Output Formatter

#### 1. Business and Developer Value
APIs often need to provide CSV or fixed-width exports directly from controller endpoints. Currently, developers must manually loop over query results and format strings. A custom `TextOutputFormatter` enables controller actions to return `IEnumerable<T>` and have ASP.NET Core stream the client-specific format automatically based on HTTP `Accept` headers or query parameters.

#### 2. Current Implementation Status
**NOT IMPLEMENTED** (0% in codebase).

#### 3. Reusable Classes and Interfaces
- [`ColumnWeaverClient.ParseMany`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET/ColumnWeaverClient.cs)
- Feature 1 (`IColumnWeaverFactory`)

#### 4. Architectural Impact
Dedicated integration package. Core remains completely independent of ASP.NET Core.

#### 5. Proposed Package and Boundaries
- **Package:** `ColumnWeaver.AspNetCore`
- **Dependencies:** `ColumnWeaver.NET`, `Microsoft.AspNetCore.Mvc.Core`

#### 6. Proposed Public API & C# Example
```csharp
namespace ColumnWeaver.AspNetCore
{
    public static class MvcOptionsExtensions
    {
        public static MvcOptions AddColumnWeaverFormatters(this MvcOptions options);
    }
}

// Controller usage:
[HttpGet("export")]
[Produces("text/csv", "text/plain")]
public ActionResult<IEnumerable<TradeRecord>> ExportTrades([FromQuery] string format = "ClientA")
{
    var trades = _tradeRepository.GetDailyTrades(); // IQueryable / IEnumerable
    return Ok(new ColumnWeaverResult<TradeRecord>(trades, format));
}
```

#### 7. Compatibility Impact
None on core library.

#### 8. Target Framework Requirements
`net8.0` / `net9.0`.

#### 9. Testing Requirements
- Integration tests using `Microsoft.AspNetCore.Mvc.Testing`.
- Header negotiation tests (`Accept: text/csv`).
- Cancellation token propagation (client disconnection cancels streaming response cleanly).

#### 10. Performance Requirements
HTTP response body writing must be asynchronous and unbuffered, streaming directly to `HttpResponse.BodyWriter`.

#### 11. Risks and Open Questions
- *Question:* How should HTTP cancellation be handled?
- *Decision:* Check `HttpContext.RequestAborted` between stream flushes.

#### 12. Acceptance Criteria
- Endpoints return streaming records with accurate MIME types (`text/csv`, `text/tab-separated-values`).
- Respects client aborts without resource leakage.

#### 13. Dependencies
Feature 1 (`ColumnWeaver.Extensions.DependencyInjection`).

#### 14. Suggested Release Milestone
**Milestone V3.1**

---

### Feature 8: Unit Testing Assertions Package (`ColumnWeaver.Testing`)

#### 1. Business and Developer Value
Developers authoring complex schemas with 50+ columns, formulas, and conditionals need to write automated unit tests for their configurations. Currently, testing requires writing manual assertion loops. A dedicated assertions package provides readable, fluent test assertions for schema validation, column presence, formula correctness, and null handling.

#### 2. Current Implementation Status
**NOT IMPLEMENTED** (0% in codebase).

#### 3. Reusable Classes and Interfaces
- [`ConfigurationValidator`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Application/Validation/ConfigurationValidator.cs)
- [`ColumnWeaverClient`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET/ColumnWeaverClient.cs)

#### 4. Architectural Impact
Separate package targeting testing frameworks.

#### 5. Proposed Package and Boundaries
- **Package:** `ColumnWeaver.Testing`
- **Dependencies:** `ColumnWeaver.NET`

#### 6. Proposed Public API & C# Example
```csharp
namespace ColumnWeaver.Testing
{
    public static class AssertColumnWeaver
    {
        public static ConfigurationAssertion Configuration(ParserConfiguration config);
        public static ExecutionAssertion Client(ColumnWeaverClient client);
    }
}

// Usage in xUnit / NUnit / MSTest:
[Fact]
public void TradingSchema_ShouldBeValidAndFormatCorrectly()
{
    // Assert schema validity:
    AssertColumnWeaver.Configuration(config)
        .IsValid()
        .HasColumnCount(5)
        .HasColumn("Notional")
        .HasFormula("Notional", "UnitPrice * Quantity");

    // Assert output execution:
    AssertColumnWeaver.Client(client)
        .ForInput(sampleTrade)
        .Produces("EXEC|C-1042|ABC|B|100|25.50|2550.00")
        .Column("Notional").Produces("2550.00");
}
```

#### 7. Compatibility Impact
None on core library.

#### 8. Target Framework Requirements
`netstandard2.0` and `net8.0`.

#### 9. Testing Requirements
- Verify that failed assertions produce crystal-clear diagnostic diffs highlighting the exact column index and mismatched character position.

#### 10. Performance Requirements
Test execution speed is secondary to clear failure diagnostics.

#### 11. Risks and Open Questions
- Framework agnostic: Throw custom `ColumnWeaverAssertionException` that integrates cleanly with xUnit, NUnit, and MSTest.

#### 12. Acceptance Criteria
- Fluent assertions for configuration validation and record output matching.
- Precise character-level diffs on assertion failures.

#### 13. Dependencies
Features 4, 5.

#### 14. Suggested Release Milestone
**Milestone V3.1**

---

### Feature 9: Prebuilt Industry Template Gallery

#### 1. Business and Developer Value
Developers in banking, trading, and logistics spend days researching file layout specifications for clearinghouses and standards bodies. Providing verified, out-of-the-box configuration templates for standard formats drastically shortens time-to-market.

#### 2. Current Implementation Status
**PARTIALLY IMPLEMENTED**. Example 11 (Trading) and Example 12 (Positional Banking flat file) exist, but there is no centralized, categorized template gallery.

#### 3. Reusable Classes and Interfaces
- `ParserConfiguration` JSON and XML templates.
- [`JsonConfigurationSerializer`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/ColumnWeaver.NET.Application/Serialization/JsonConfigurationSerializer.cs)

#### 4. Architectural Impact
Documentation and downloadable template assets. No code changes to the core engine.

#### 5. Proposed Package and Boundaries
- **Repository / Directory:** `templates/` in GitHub repository and downloadable `.zip` / NuGet content package `ColumnWeaver.Templates`.

#### 6. Proposed Template Formats & Standards
1. **NACHA ACH File:** 94-character fixed-width batch detail records.
2. **FIX Protocol 4.4 / 5.0 Record:** Delimited Tag=Value and positional execution reports.
3. **SWIFT MT940:** Customer Statement Message structured fields.
4. **EDI 850 (Purchase Order) Segment:** Asterisk-delimited standard segment lines.
5. **Standard Banking Clearinghouse Flat File:** 80-column and 120-column fixed-width positional files.

#### 7. Compatibility Impact
None. Pure configuration assets.

#### 8. Target Framework Requirements
Platform-agnostic JSON/XML files.

#### 9. Testing Requirements
- Automated test suite validating every template against its official schema specification using representative test fixtures.

#### 10. Performance Requirements
N/A.

#### 11. Risks and Open Questions
- *Legal & Compliance Caution:* Templates must explicitly document whether they are illustrative generic representations or certified against official standards specifications.

#### 12. Acceptance Criteria
- At least 5 verified industry templates provided with comprehensive documentation and sample input POCOs.

#### 13. Dependencies
Features 2, 4, 5.

#### 14. Suggested Release Milestone
**Milestone V3.1**

---

### Feature 10: Blazor / WebAssembly Visual Playground

#### 1. Business and Developer Value
Currently, the visual configurator is a WinForms desktop application limited to Windows/.NET 4.8. Business analysts on Mac or Linux cannot run it without a Windows VM. A cross-platform browser-based Blazor WebAssembly designer allows anyone to create, test, and export schemas interactively from any browser without installing software.

#### 2. Current Implementation Status
**PLANNED (V3 Roadmap)**. Formally documented in `README.md` and `ColumnWeaver.NET/docs/implementation_plan.md`.

#### 3. Reusable Classes and Interfaces
- `ColumnWeaver.NET.Core` (.NET Standard 2.0 runs natively in browser WebAssembly).
- `ColumnWeaver.NET.Application` (Runs in browser via Wasm).
- `JsonConfigurationSerializer` and `XmlConfigurationSerializer`.

#### 4. Architectural Impact
New client-side Blazor project (`src/ColumnWeaver.Playground.Web`). Can be hosted as static files on GitHub Pages!

#### 5. Proposed Package and Boundaries
Standalone client-side Blazor WebAssembly app in `src/`.

#### 6. Key Capabilities
- Drag-and-drop column ordering.
- Live reactive transformation preview as columns, expressions, or sample JSON data are modified.
- Configuration import and export (JSON/XML).
- Expression syntax checking and error highlighting.

#### 7. Compatibility Impact
None on existing desktop UI or core engine.

#### 8. Target Framework Requirements
`net8.0` Blazor WebAssembly.

#### 9. Testing & Technical Validation Requirements
- Browser automated testing via Playwright across Chromium, Firefox, and WebKit engines.
- **NCalc WebAssembly Compatibility Validation:** Technical validation and automated test harness verifying that NCalc 7.2.0 runtime fallback executes within browser WebAssembly sandbox constraints without triggering `PlatformNotSupportedException` (or replacing it with a pure AST interpreter).
- Verify schema export from web designer matches WinForms designer output byte-for-byte.

#### 10. Performance Requirements
Actual browser runtime performance must be empirically benchmarked across standard browsers before setting definitive latency and throughput targets. The interactive preview should remain responsive for typical single-record and small batch editing scenarios.

#### 11. Risks and Architectural Evaluation: WebAssembly Runtime & Dependencies
Running ColumnWeaver in browser WebAssembly introduces distinct platform constraints that must be planned for:
- **LINQ Expression Tree Compilation on Wasm:** On .NET 8/9 Blazor WebAssembly, JIT compilation is unavailable unless full AOT compilation is enabled. When `Expression.Compile()` is invoked, the WebAssembly runtime falls back to the expression tree interpreter (`System.Linq.Expressions.Interpreter`). Because browser interpreter execution characteristics differ significantly from desktop RyuJIT machine code, actual browser runtime latency must be measured on real devices rather than extrapolated from desktop microbenchmarks before formal performance targets are defined.
- **Reflection.Emit & NCalc Fallback Risks:** Browser WebAssembly prohibits dynamic IL generation (`Reflection.Emit` throws `PlatformNotSupportedException`). ColumnWeaver's core `LambdaExpressionEngine` uses standard LINQ expressions without `Reflection.Emit`. However, NCalc WebAssembly compatibility remains a critical technical validation requirement; if NCalc requires dynamic IL generation or reflection APIs unsupported in browser Wasm, it must be adapted or replaced with a pure AST expression evaluator.
- **Dynamic JSON Sandbox Mode:** In a browser playground, users test schemas by pasting raw JSON strings rather than compiling C# classes. The WebAssembly UI will exclusively utilize `JObjectPropertyResolver` (identical to the WinForms JSON Sandbox test tab), decoupling preview execution from CLR type compilation.
- **Assembly Trimming & Payload Size:** To maintain fast initial page load on GitHub Pages (< 6 MB compressed download), the Blazor app must enable IL trimming (`PublishTrimmed=true`). `LinkerConfig.xml` rules must be established to preserve ColumnWeaver's polymorphic column serialization types (`PropertyColumn`, `FormulaColumn`, `ConditionalColumn`, `CustomFunctionColumn`, `FixedTextColumn`) from being stripped by the trimmer.

#### 12. Acceptance Criteria
- Deployable to GitHub Pages as a static zero-server playground.
- Full parity with WinForms configuration schema editing.
- NCalc runtime fallback verified to function in browser WebAssembly without platform exceptions.
- Empirically measured browser performance benchmarks documented before final GA release.

#### 13. Dependencies
Features 3, 4, 5.

#### 14. Suggested Release Milestone
**Milestone V4.0**

---

## Additional Advanced Features Evaluated Separately

### Advanced Feature A: Roslyn Incremental Source Generator (.NET 8/9 Native AOT)

#### Evaluation & Strategic Verdict
- **Concept:** Generate C# row formatting delegates ahead of time at compile time via Roslyn, eliminating all runtime reflection and expression tree compilation.
- **Evaluation:**
  - *Benefits:* 100% trim-compatible and Native AOT-compatible for high-security container deployments. Eliminates the runtime expression compilation phase (~564 µs per schema), reducing cold-start latency strictly to standard CLR type loading and JIT/AOT execution.
  - *Drawbacks & Complexity:* High technical complexity. Requires schemas to be declared as C# attributes or compile-time constants. This directly conflicts with ColumnWeaver's primary value proposition: **runtime-configurable, data-driven schemas loaded from JSON/XML without recompiling the application**.
- **Recommendation:** **DEFERRED TO MILESTONE V4.0 (ADVANCED OPT-IN)**.
  - Implement only as an optional companion package (`ColumnWeaver.SourceGenerators`) for specialized Native AOT microservices. Do not alter the core dynamic engine.

### Advanced Feature B: Fluent Custom Function Builder (`AddCustomFunction`)

#### Evaluation & Strategic Verdict
- **Concept:** Enhance `ParserConfigurationBuilder` with an explicit `.AddCustomFunction(...)` method chaining syntax.
- **Evaluation:**
  - *Analysis:* `ParserConfigurationBuilder` already has fluent methods for `AddProperty`, `AddFormula`, and `AddConditional`. Adding `.AddCustomFunction(string name, string functionName, Action<CustomFunctionColumnBuilder> configure)` completes API symmetry.
  - *Complexity:* Very low ($\approx 2\text{ hours}$ of work).
- **Recommendation:** **APPROVED FOR IMMEDIATE INCLUSION IN MILESTONE V3.0**.

---

## Release Milestones & Implementation Roadmap

```text
========================================================================================
MILESTONE V3.0: Core Transformation & Developer Experience
Focus: Language parity, enterprise schemas, and foundational abstractions.
----------------------------------------------------------------------------------------
- Feature 1: Dependency Injection Support (ColumnWeaver.Extensions.DependencyInjection)
- Feature 2: Collection Flattening & Mapping (1:N Transformation via ParseFlattened)
- Feature 3: Built-in Date/Time & Math Function Library (8 standard deterministic functions)
- Feature 4: Dedicated Enum & Lookup Columns (EnumColumn, LookupColumn)
- Feature 5: Configuration Versioning & Migration (SchemaVersion, IConfigurationMigration)
- Advanced B: Fluent Custom Function Builder (AddCustomFunction in ParserConfigurationBuilder)
========================================================================================

========================================================================================
MILESTONE V3.1: Integration, Tooling & Ecosystem
Focus: CLI tooling, web frameworks, automated testing, and verified industry templates.
----------------------------------------------------------------------------------------
- Feature 6: CLI Batch Processing Tool (ColumnWeaver.CLI global .NET tool)
- Feature 7: ASP.NET Core Output Formatter (ColumnWeaver.AspNetCore)
- Feature 8: Testing Assertions Package (ColumnWeaver.Testing)
- Feature 9: Prebuilt Industry Template Gallery (NACHA, FIX, SWIFT, EDI, Delimited)
========================================================================================

========================================================================================
MILESTONE V4.0: Cross-Platform Visual Experience & Native AOT
Focus: Zero-install web configurator and cutting-edge AOT runtime optimizations.
----------------------------------------------------------------------------------------
- Feature 10: Blazor / WebAssembly Visual Playground (Static browser designer on GitHub Pages)
- Advanced A: Roslyn Incremental Source Generator (AOT/Trimmed .NET 8/9 environments)
========================================================================================
```

---

## Architectural Principles to Preserve

Across all future milestones, the following architectural invariants are non-negotiable:

1. **Clean Architecture Integrity:** `Core` must never depend on `Application`, `Infrastructure`, `UI`, DI containers, or Web frameworks.
2. **Synchronous High-Throughput Core:** The core transformation engine is strictly in-memory and synchronous. Asynchronous I/O occurs only at system boundaries (e.g. streaming to disk or HTTP response body).
3. **Multi-Targeting Stability:** The core engine must maintain multi-targeting for `.NET Framework 4.8` and `.NET Standard 2.0` to support both legacy enterprise systems and modern .NET.
4. **No POCO Decoration:** Do not force developers to decorate their domain models with ColumnWeaver attributes. Schemas remain decoupled, external, and client-specific.
5. **Deterministic Performance:** Maintain steady-state parse latency $\le 150\text{ ns}$ and forward-only single-pass streaming without intermediate collection buffering.
