# ColumnWeaver.NET — Discoverability & Documentation Enhancement Plan

**Document Version:** 1.0.0  
**Target Audience:** .NET Developers, Financial Engineers, Integration Specialists  
**Execution Stage:** Stage 3 / Preparation for Stage 4 Implementation  

---

## 1. High-Value Developer Search Queries

Based on market search patterns for .NET data formatting, text serialization, and enterprise exports, the content architecture targets the following developer intents:

| Target Search Query | Search Intent | Target Content Page |
|---|---|---|
| **Fixed Width File Generator C#** | Generating fixed-width banking, insurance, or clearing records from .NET objects. | `docs/features/fixed-width-formatting.html` & `docs/examples/financial-trade-fixed-width.html` |
| **.NET Object Transformation Engine** | Configurable object-to-string pipelines without hard-coding formatters. | `docs/index.html` & `docs/features/nested-property-mapping.html` |
| **C# Dynamic Object Mapping** | Runtime-configurable schemas, dynamic JSON mapping, and runtime plan recompilation. | `docs/features/dynamic-mapping-and-templates.html` |
| **C# Expression-Based Mapping** | Formulas referencing properties, variables, and previous columns in C#. | `docs/features/formulas-and-expressions.html` |
| **C# Rule-Based Transformation** | Conditional branches, status codes, and multi-tier business classification rules. | `docs/features/conditional-transformations.html` |
| **JSON to CSV Transformation C#** | Converting JSON payloads or DTO hierarchies to delimited records at runtime. | `docs/examples/nested-object-to-csv.html` |
| **Runtime Configurable Mapping .NET** | Storing schemas in JSON/XML and loading them at runtime. | `docs/features/dynamic-mapping-and-templates.html` |
| **High Throughput Batch Export C#** | Processing 1M+ records/sec without memory allocations or buffering. | `docs/features/batch-and-streaming.html` & `docs/examples/batch-streaming-export.html` |
| **C# Custom Function Data Pipeline** | Invoking custom domain logic inside a transformation pipeline. | `docs/features/custom-functions.html` |
| **Fluent Configuration Builder C#** | Strongly-typed fluent API for building parsing configurations in code. | `docs/features/fluent-builder.html` |

---

## 2. Information Architecture & URL Hierarchy

The website structure will be organized cleanly under the existing static website conventions (`docs/` directory), matching the existing GitHub Pages deployment model:

```
docs/
├── index.html                           # Main product overview & value proposition
├── features.html                        # Central feature hub & configuration reference
├── questions.html                       # FAQ & library comparison (Scriban, CsvHelper, etc.)
├── sitemap.xml                          # Complete XML sitemap for search crawlers
├── robots.txt                           # Search indexing directives
├── llms.txt & llms-full.txt             # AI agent knowledge bases
├── features/                            # Dedicated Technical Feature Guides
│   ├── nested-property-mapping.html     # Deep dot-notation navigation & null safety
│   ├── fixed-width-formatting.html      # Fixed-width records, padding & length caps
│   ├── formulas-and-expressions.html    # Compiled expressions, NCalc math & variables
│   ├── conditional-transformations.html # Multi-tier conditional logic & branch expressions
│   ├── custom-functions.html            # ICustomFunctionRegistry & domain plugins
│   ├── batch-and-streaming.html         # ParseMany single-pass streaming & memory efficiency
│   └── fluent-builder.html              # ParserConfigurationBuilder & ColumnBuilder API
└── examples/                            # Real-World Worked Examples
    ├── nested-object-to-csv.html        # Nested Customer DTO to delimited export
    ├── financial-trade-fixed-width.html # Fixed-width trade ticket with padding & alignment
    ├── batch-streaming-export.html      # Streaming large datasets directly to disk
    └── custom-functions-pipeline.html   # Custom currency & masking functions
```

---

## 3. Standardization Checklist for Every Page

Every new HTML page will adhere strictly to the established styling, layout, and SEO conventions:

1. **Title Tag:** Distinct, search-optimized title ending with `| ColumnWeaver.NET`.
2. **Meta Description:** Compelling, unique summary under 160 characters describing the specific solution.
3. **Canonical URL:** Fully-qualified URL pointing to the authoritative version on GitHub Pages (`https://hiteshbhanushali-techmaster.github.io/ColumnWeaver.NET/...`).
4. **Open Graph & Twitter Metadata:** Complete `og:title`, `og:description`, `og:image`, `og:type`, `og:url`.
5. **Schema.org Structured Data:** JSON-LD `SoftwareSourceCode` and `TechArticle` / `HowTo` markup.
6. **Consistent Navigation & Breadcrumbs:** Links back to Home, Features Hub, Common Questions, GitHub, and NuGet.
7. **Actionable Code Snippets:** Complete, compilable C# examples using actual public APIs (`ColumnWeaverClient`, `ParserConfiguration`, `ParserConfigurationBuilder`).
8. **Sample Input & Expected Output:** Explicit representations showing inputs and the resulting string output.
9. **NuGet & GitHub Callouts:** Accurate package identity (`ColumnWeaver.NET 1.0.3-beta`) and official installation commands (`dotnet add package ColumnWeaver.NET --version 1.0.3-beta`).
10. **Internal Links:** Cross-references connecting features to related examples and benchmarks.

---

## 4. New Runnable Scenarios for `examples/Program.cs`

To ensure 100% parity between documentation and runnable code, `examples/Program.cs` will be enhanced with 5 new runnable examples, expanding the total from 11 to 16:

- **Example 12 — Fixed-Width Banking & Financial Record:** Complete fixed-width record with left/right padding, fixed length caps, uppercase transform, and no delimiter (`GlobalSeparator = ""`).
- **Example 13 — Deep Nested Object Hierarchy & Null Propagation:** Multi-level navigation (`Order.Customer.BillingAddress.City`), demonstrating graceful null fallback strategies.
- **Example 14 — High-Throughput Streaming File Export:** Using `ParseMany` to stream records into a `StreamWriter` with zero-buffering memory efficiency.
- **Example 15 — Runtime Schema Mutation & Dynamic Recompilation:** Dynamically adding columns at runtime to an active client and demonstrating automated plan invalidation.
- **Example 16 — Configuration Template Export & Import (JSON & XML):** Saving a configuration to JSON and XML strings, reloading them, and executing parses.

---

## 5. Verification & Validation Plan

Prior to finalizing changes, the implementation will undergo:
1. `dotnet build ColumnWeaver.NET.sln` — Asserts zero compilation errors and warnings.
2. `dotnet test ColumnWeaver.NET.sln` — Runs all unit and regression tests across both `net48` and `net8.0`.
3. `dotnet run --project examples/ColumnWeaver.NET.Examples.csproj` — Runs all 16 examples and asserts expected string outputs.
4. XML / HTML validation — Validates all HTML documents, sitemap.xml, and internal href links.
