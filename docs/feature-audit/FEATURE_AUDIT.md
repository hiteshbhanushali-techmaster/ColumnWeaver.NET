# ColumnWeaver.NET — Feature Audit & Capability Analysis

**Document Version:** 1.0.0  
**Audit Date:** November 2026  
**Auditor:** Principal .NET Architect & Product Auditor  
**Product Target:** .NET Framework 4.8 & .NET Standard 2.0 (Compatible with .NET 6/8/9+)  
**Current Release:** 1.0.3-beta (NuGet)  

---

## Executive Summary

A comprehensive architectural and functional audit of the **ColumnWeaver.NET** codebase was conducted across all 50 proposed capabilities. Every capability was evaluated against actual classes, methods, execution paths, unit tests, benchmarks, and existing documentation.

### Primary Status Summary

| Primary Status | Count | Percentage | Description |
|---|---|---|---|
| **IMPLEMENTED** | 28 | 56% | Fully functional, compiled, tested, and verifiable in the current codebase. |
| **PARTIALLY IMPLEMENTED** | 8 | 16% | Partial capability or alternative mechanism exists; specific sub-features or dedicated APIs are missing. |
| **PLANNED** | 1 | 2% | Formally documented on the local V3 development roadmap (Web UI / Blazor Configurator). |
| **NOT IMPLEMENTED** | 13 | 26% | Not present in the codebase. Some are intentionally excluded by architectural scope (e.g., Object-to-Object mapping). |
| **NEEDS VERIFICATION** | 0 | 0% | All 50 features have been verified against actual code and test executions. |
| **Total** | **50** | **100%** | Full coverage of all requested features. |

---

## Detailed Audit: All 50 Features

### A. Core Transformation

#### 1. Nested Property Mapping
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Infrastructure`, `ColumnWeaver.NET.Application`, `ColumnWeaver.NET.Core`
- **File Path:** 
  - `ColumnWeaver.NET.Infrastructure/PropertyResolution/ReflectionPropertyResolver.cs`
  - `ColumnWeaver.NET.Application/Execution/PropertyAccessorBuilder.cs`
  - `ColumnWeaver.NET.Core/Columns/PropertyColumn.cs`
- **Class & Method:** `ReflectionPropertyResolver.Resolve()`, `ReflectionPropertyResolver.CompileAccessor()`, `PropertyAccessorBuilder.BuildPropertyChain()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:31` (`PropertyColumn_NestedProperty_ReturnsValue`), `ExpressionRegression_VariableAndPropertyBinding_FlatAndNested` (line 1391)
- **Actual Supported Behavior:** Navigates arbitrary dot-separated property paths on CLR objects (e.g. `Customer.Address.City`). Walks reflection metadata on first call and compiles the chain into a zero-allocation `Func<object, object?>` delegate stored in a `ConcurrentDictionary`. Handles nulls safely along the navigation path.
- **Limitations:** Only resolves public instance properties. Dynamic untyped objects (like JSON) require `JObjectPropertyResolver`.
- **Existing Documentation:** Documented in `README.md`, `docs/features.md`, and XML comments.
- **Existing Example:** Example 11 in `examples/Program.cs` and README Quick Start.
- **Recommended Action:** Create a dedicated documentation page and standalone example highlighting deep nested object graphs and null-propagation.

#### 2. Collection Mapping
- **Status:** PARTIALLY IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Infrastructure`
- **File Path:** `ColumnWeaver.NET.Infrastructure/PropertyResolution/ReflectionPropertyResolver.cs`
- **Class & Method:** `ReflectionPropertyResolver.ParsePathSegments()`, `ReflectionPropertyResolver.ApplyIndex()`
- **Test Reference:** Tested via `ReflectionPropertyResolver.ResolveType` on indexer expressions.
- **Actual Supported Behavior:** Supports constant integer indexers within property paths (e.g. `Orders[0].Amount`, `Items[2].Tags[0]`).
- **Limitations:** Does not support collection projection, iteration, flattening/unwinding collections into multiple output rows (1-to-N row expansion), or joining child collections into delimited strings. Single object produces single output row.
- **Existing Documentation:** Mentioned in `ReflectionPropertyResolver` XML doc comments.
- **Existing Example:** None in `examples/Program.cs`.
- **Recommended Action:** Document indexer syntax and clarify the 1:1 object-to-row architectural boundary.

#### 3. Object-to-Object Mapping
- **Status:** NOT IMPLEMENTED
- **Relevant Project:** N/A (Intentionally Out of Scope)
- **File Path:** N/A
- **Class & Method:** N/A
- **Test Reference:** N/A
- **Actual Supported Behavior:** None. ColumnWeaver.NET is strictly an Object-to-Record / Object-to-String parser library (`Parse(object) -> string`).
- **Limitations:** Cannot map CLR domain models to other CLR models (unlike AutoMapper or Mapster).
- **Existing Documentation:** Explicitly contrasted with object mappers and template engines in `README.md` and `docs/questions.html`.
- **Existing Example:** N/A
- **Recommended Action:** Explicitly clarify in discoverability documentation that ColumnWeaver.NET specializes in configurable string/record generation rather than object-to-object DTO projection.

#### 4. Multiple Output Formats (CSV, TSV, fixed-width, custom-delimited)
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Core`, `ColumnWeaver.NET.Application`
- **File Path:** 
  - `ColumnWeaver.NET.Core/ParserConfiguration/ParserConfiguration.cs`
  - `ColumnWeaver.NET.Core/Columns/ColumnDefinition.cs`
  - `ColumnWeaver.NET.Core/Models/FormattingOptions.cs`
  - `ColumnWeaver.NET.Application/Execution/SpecializedPipelineBuilder.cs`
- **Class & Method:** `ParserConfiguration.GlobalSeparator`, `ColumnDefinition.SeparatorOverride`, `FormattingOptions.PaddedWidth`, `FormattingOptions.PaddingAlignment`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:44` (`PropertyColumn_MultipleColumns_JoinsWithSeparator`), `tests/ColumnWeaver.NETTests.cs:342` (`GlobalSeparator_CustomSeparator_UsesIt`), `ColumnSeparatorOverride_OverridesGlobal`
- **Actual Supported Behavior:** Generates delimited records with arbitrary global separators (`|`, `,`, `\t`, custom strings), per-column separator overrides, and fixed-width formatted outputs using padding alignment, padding characters, and maximum length truncation.
- **Limitations:** Does not implement automated RFC 4180 CSV quote escaping. Host application or replacement rules must escape embedded delimiters.
- **Existing Documentation:** Documented in `README.md`, `docs/features.md`, and `docs/questions.html`.
- **Existing Example:** Examples 1, 2, 3, 5, and 11 in `examples/Program.cs`.
- **Recommended Action:** Add a dedicated fixed-width export example and documentation guide.

#### 5. JSON Serialization Column
- **Status:** NOT IMPLEMENTED
- **Relevant Project:** N/A
- **File Path:** N/A
- **Class & Method:** N/A
- **Test Reference:** N/A
- **Actual Supported Behavior:** No built-in column type serializes an object property to a JSON string fragment. (Note: `JsonConfigurationSerializer` serializes the *configuration*, not data values).
- **Limitations:** Callers must register a custom function (`ToJson`) via `DefaultFunctionRegistry` if JSON stringification is needed in a column.
- **Existing Documentation:** None.
- **Existing Example:** None.
- **Recommended Action:** Document how to register a `ToJson` custom function using `Newtonsoft.Json`.

#### 6. XML Serialization Column
- **Status:** NOT IMPLEMENTED
- **Relevant Project:** N/A
- **File Path:** N/A
- **Class & Method:** N/A
- **Test Reference:** N/A
- **Actual Supported Behavior:** No built-in column type converts complex properties to XML snippets.
- **Limitations:** Only `ParserConfiguration` can be serialized to XML via `XmlConfigurationSerializer`.
- **Existing Documentation:** None.
- **Existing Example:** None.
- **Recommended Action:** Document as not implemented; provide custom function alternative if required.

#### 7. Dynamic Column Mapping
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Core`, `ColumnWeaver.NET`, `ColumnWeaver.NET.Infrastructure`
- **File Path:** 
  - `ColumnWeaver.NET.Core/ParserConfiguration/ParserConfiguration.cs`
  - `ColumnWeaver.NET/ColumnWeaver.NET.cs`
  - `ColumnWeaver.NET.Infrastructure/PropertyResolution/JObjectPropertyResolver.cs`
- **Class & Method:** `ParserConfiguration.Columns.Add()`, `ColumnWeaverClient.Parse()`, `JObjectPropertyResolver.Resolve()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:445` (`StalePlan_ColumnModifiedOnSameConfigInstance_SubsequentParsesReflectUpdate`), `CompiledParserEngine_FastFingerprint_PlanInvalidationOnConfigMutation`
- **Actual Supported Behavior:** Columns can be added, removed, or modified dynamically at runtime. The standard client uses an allocation-free FNV-1a fingerprint to detect configuration changes and automatically recompiles execution plans on the fly. Dynamic JSON dictionaries are supported via `JObjectPropertyResolver`.
- **Limitations:** Dynamic schema creation requires programmatic column configuration; does not infer columns from arbitrary types without definitions.
- **Existing Documentation:** Documented in `README.md` (Dynamic Mutation Detection) and `docs/features.md`.
- **Existing Example:** Covered in unit tests and dynamic sandbox.
- **Recommended Action:** Provide a dedicated runnable example showing runtime column addition and dynamic plan recompilation.

#### 8. Conditional Formatting
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Core`, `ColumnWeaver.NET.Application`
- **File Path:** 
  - `ColumnWeaver.NET.Core/Columns/ConditionalColumn.cs`
  - `ColumnWeaver.NET.Application/Execution/CompiledExpressionBuilder.cs`
  - `ColumnWeaver.NET.Core/Models/FormattingOptions.cs`
- **Class & Method:** `ConditionalColumn`, `CompiledExpressionBuilder.CompileCondition()`, `Formatter.ApplyFormatting()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:148, 167, 186` (`ConditionalColumn_TrueCondition_ReturnsTrueValue`, etc.), `CompiledConditional_LiteralBranches_EvaluatesAccurately`
- **Actual Supported Behavior:** Evaluates boolean expressions at runtime to output branch values (literals, column references `${Col}`, or formula expressions `=...`), followed by column-level formatting (casing, padding, prefixes).
- **Limitations:** `FormattingOptions` structure is static per column; conditional branch selects the output text or formula, not an alternate `FormattingOptions` instance.
- **Existing Documentation:** Documented in `README.md`, `docs/features.md`, and `docs/questions.html`.
- **Existing Example:** Example 3 in `examples/Program.cs`.
- **Recommended Action:** Document `=Expression` branch syntax and combined conditional formatting patterns.

#### 9. Default/Fallback Values
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Core`, `ColumnWeaver.NET.Application`
- **File Path:** 
  - `ColumnWeaver.NET.Core/Models/NullHandlingConfig.cs`
  - `ColumnWeaver.NET.Application/PostProcessing/NullHandler.cs`
- **Class & Method:** `NullHandlingConfig`, `NullHandler.ApplyNullPolicy()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:64` (`PropertyColumn_NullValue_UsesDefault`), `tests/WarningRemediationRegressionTests.cs:193`
- **Actual Supported Behavior:** Five distinct strategies: `EmptyString` (default), `UseDefault` (configured `DefaultValue`), `Skip` (column omitted), `ThrowException` (raises descriptive exception), and `LiteralNull` (outputs literal `"NULL"`).
- **Limitations:** Applies when a resolved value is null (or empty string where configured).
- **Existing Documentation:** Documented in `README.md`, `docs/features.md`, and XML comments.
- **Existing Example:** Example 7 in `examples/Program.cs`.
- **Recommended Action:** Create a dedicated null-handling documentation guide.

#### 10. Multi-Level Conditional Rules
- **Status:** IMPLEMENTED
- **Project:** `ColumnWeaver.NET.Core`, `ColumnWeaver.NET.Application`
- **File Path:** 
  - `ColumnWeaver.NET.Core/Columns/ConditionalColumn.cs`
  - `ColumnWeaver.NET.Application/Pipeline/DependencyResolver.cs`
  - `ColumnWeaver.NET.Application/Execution/CompiledExpressionBuilder.cs`
- **Class & Method:** `ConditionalColumn`, `DependencyResolver.Resolve()`, `CompiledExpressionBuilder.CompileCondition()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:118` (Example 3: `Status` followed by `Tier` referencing `${Status}`), `Dependency-Heavy Formulas` benchmark
- **Actual Supported Behavior:** Supports multi-tier business logic through: (1) chaining conditional columns where subsequent columns branch on prior conditional outputs (`FalseValue = "${Status}"`), (2) compound boolean expressions (`&&`, `||`, parentheses), and (3) ternary expressions or nested `IIf` functions.
- **Limitations:** No visual decision table or switch/case column entity; multi-level rules are composed via chained columns or expressions.
- **Existing Documentation:** Documented in `README.md` and `docs/features.md`.
- **Existing Example:** Example 3 in `examples/Program.cs`.
- **Recommended Action:** Create a dedicated guide illustrating multi-tier customer classification and chained conditional logic.

---

### B. Advanced Transformation Engine

#### 11. Expression Builder
- **Status:** PARTIALLY IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Application`, `ColumnWeaver.NET.Infrastructure`
- **File Path:** 
  - `ColumnWeaver.NET.Application/Execution/CompiledExpressionBuilder.cs`
  - `ColumnWeaver.NET.Infrastructure/ExpressionEngine/CompiledExpressionBuilder.cs`
- **Class & Method:** `CompiledExpressionBuilder.Compile()`, `CompiledExpressionBuilder.CompileCondition()`, `Parser.ParseExpression()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:978` (`CompiledExpression_ComplexFormulasWithDependencies_EvaluatesAccurately`), `ExpressionRegression_BuiltInFunctions_MathAndTernary`
- **Actual Supported Behavior:** Recursive-descent expression parser and LINQ expression tree compiler converts string expressions into strongly-typed compiled delegates.
- **Limitations:** No public fluent AST Expression Builder API (e.g. `Expr.Add(...)`); expressions are authored as strings.
- **Existing Documentation:** Documented in architecture notes and XML comments.
- **Existing Example:** Formula and conditional column examples.
- **Recommended Action:** Document expression syntax grammar and supported operators.

#### 12. Expression Composition
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Application`
- **File Path:** 
  - `ColumnWeaver.NET.Application/Pipeline/ColumnReferenceParser.cs`
  - `ColumnWeaver.NET.Application/Pipeline/DependencyResolver.cs`
  - `ColumnWeaver.NET.Application/Execution/ExecutionPlanCompiler.cs`
- **Class & Method:** `ColumnReferenceParser.ExtractColumnReferences()`, `DependencyResolver.Resolve()`, `ExecutionPlanCompiler.Compile()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:108` (`FormulaColumn_DependsOnOtherColumn_EvaluatesInOrder`), `CompiledExpression_ComplexFormulasWithDependencies_EvaluatesAccurately`
- **Actual Supported Behavior:** Formulas and conditions can compose expressions referencing earlier column outputs (`${Col}`) and typed variables (`${Var}`). Automatically resolves dependency order and detects cycles.
- **Limitations:** Forward references without declared order must be resolvable via topological sort; circular references cause validation errors.
- **Existing Documentation:** Documented in `README.md`, `docs/features.md`.
- **Existing Example:** Example 2 in `examples/Program.cs`.
- **Recommended Action:** Document dependency chaining and execution plan compilation.

#### 13. String Manipulation Engine
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Core`, `ColumnWeaver.NET.Application`, `ColumnWeaver.NET.Infrastructure`
- **File Path:** 
  - `ColumnWeaver.NET.Core/Models/FormattingOptions.cs`
  - `ColumnWeaver.NET.Application/PostProcessing/Formatter.cs`
  - `ColumnWeaver.NET.Application/PostProcessing/ReplacementApplicator.cs`
  - `ColumnWeaver.NET.Infrastructure/DefaultFunctionRegistry.cs`
- **Class & Method:** `Formatter.ApplyFormatting()`, `ReplacementApplicator.Apply()`, `DefaultFunctionRegistry.RegisterDefaultFunctions()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:271` (`Formatting_CasingTransform_AppliesCorrectly`), `tests/ColumnWeaver.NETTests.cs:296` (`Formatting_PrefixAndSuffix_Appended`), `WarningRemediationRegressionTests.cs:299`
- **Actual Supported Behavior:** Comprehensive string transformations: Casing (`UpperCase`, `LowerCase`, `TitleCase`, `SentenceCase`), Trimming (`TrimStart`, `TrimEnd`, `TrimBoth`), Padding (`PaddedWidth`, `PaddingAlignment`, `PaddingChar`), Length cap (`MaxLength`), Prefix/Suffix, Regex/Literal substitutions (`ReplacementRule`), and built-in string functions (`Upper`, `Lower`, `Trim`, `Concat`, `Format`, `Substring`, `Replace`).
- **Limitations:** None within string-to-string transformation scope.
- **Existing Documentation:** Documented in `README.md` and `docs/features.md`.
- **Existing Example:** Examples 5 and 8 in `examples/Program.cs`.
- **Recommended Action:** Create an exhaustive string manipulation reference guide.

#### 14. Mathematical Functions
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Application`, `ColumnWeaver.NET.Infrastructure`
- **File Path:** 
  - `ColumnWeaver.NET.Application/Execution/CompiledExpressionBuilder.cs`
  - `ColumnWeaver.NET.Infrastructure/ExpressionEngine/NCalcExpressionEngine.cs`
- **Class & Method:** `CompiledExpressionBuilder`, `NCalcExpressionEngine.Evaluate()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:1336` (`ExpressionRegression_Arithmetic_AllOperatorsAndPrecedence`), `ExpressionRegression_BuiltInFunctions_MathAndTernary`
- **Actual Supported Behavior:** Arithmetic operators (`+`, `-`, `*`, `/`, `%`) compile to high-speed LINQ delegates. Complex mathematical functions (`Abs`, `Round`, `Floor`, `Ceiling`, `Pow`, `Sqrt`, `Min`, `Max`, `Log`, `Sin`, `Cos`, etc.) evaluate via the NCalc 7.2.0 fallback runtime.
- **Limitations:** Advanced transcendental math executes via the NCalc runtime path rather than the compiled delegate path.
- **Existing Documentation:** Documented in `README.md` and `docs/questions.html`.
- **Existing Example:** Examples 2, 6, 9, and 11 in `examples/Program.cs`.
- **Recommended Action:** Document math operator support and NCalc function availability.

#### 15. Date/Time Functions
- **Status:** PARTIALLY IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Core`, `ColumnWeaver.NET.Infrastructure`
- **File Path:** 
  - `ColumnWeaver.NET.Core/Models/FormattingOptions.cs`
  - `ColumnWeaver.NET.Infrastructure/ExpressionEngine/NCalcExpressionEngine.cs`
- **Class & Method:** `FormattingOptions.FormatString`, `NCalcExpressionEngine`
- **Test Reference:** `Example5_FormattingOptions` in `examples/Program.cs`.
- **Actual Supported Behavior:** DateTime properties format using standard and custom .NET format strings (`yyyy-MM-dd`, `HH:mm:ss`, `dd/MM/yyyy`). NCalc supports date literals (`#2026-01-01#`) and date comparisons.
- **Limitations:** No built-in library of date manipulation functions in `DefaultFunctionRegistry` (e.g., `AddDays`, `DateDiff`, `Now`). Date calculations require user-registered custom functions.
- **Existing Documentation:** Mentioned in `docs/features.md`.
- **Existing Example:** Example 5 in `examples/Program.cs`.
- **Recommended Action:** Document date formatting strings and provide a custom function recipe for date arithmetic.

#### 16. Lookup/Reference Mapping
- **Status:** PARTIALLY IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Core`, `ColumnWeaver.NET.Application`
- **File Path:** 
  - `ColumnWeaver.NET.Core/Models/ReplacementRule.cs`
  - `ColumnWeaver.NET.Application/PostProcessing/ReplacementApplicator.cs`
  - `ColumnWeaver.NET.Core/ParserConfiguration/ParserConfiguration.cs`
- **Class & Method:** `ReplacementApplicator.Apply()`, `ParserConfiguration.Variables`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:390`, `WarningRemediationRegressionTests.cs:299-339`
- **Actual Supported Behavior:** Mapping tokens/codes to target strings can be performed using `ReplacementRules` (ordered literal or regex substitution), `Variables` dictionary lookup in expressions, or custom functions.
- **Limitations:** No dedicated `LookupColumn` or external database/dictionary reference table entity.
- **Existing Documentation:** Replacement rules documented in `features.md`.
- **Existing Example:** Example 8 in `examples/Program.cs`.
- **Recommended Action:** Document how to configure code-to-label lookups using replacement rules and custom functions.

#### 17. Enum Mapping
- **Status:** PARTIALLY IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Infrastructure`, `ColumnWeaver.NET.Core`
- **File Path:** 
  - `ColumnWeaver.NET.Infrastructure/PropertyResolution/ReflectionPropertyResolver.cs`
  - `ColumnWeaver.NET.Core/Models/FormattingOptions.cs`
  - `ColumnWeaver.NET.Core/Models/ReplacementRule.cs`
- **Class & Method:** `ReflectionPropertyResolver.Resolve()`, `Formatter.ApplyFormatting()`
- **Test Reference:** Enum properties verified in benchmark models (`OrderStatus`, etc.).
- **Actual Supported Behavior:** Resolves enum properties via reflection and outputs enum string name or integer value using format strings (`D`). `ReplacementRules` can translate enum names into custom target codes.
- **Limitations:** No dedicated `EnumMappingColumn` or attribute-based enum translation dictionary.
- **Existing Documentation:** Mentioned in `features.md`.
- **Existing Example:** None dedicated in `examples/Program.cs`.
- **Recommended Action:** Add a dedicated Enum mapping example illustrating name, integer, and replacement rule translation.

#### 18. Custom Function Registry
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Application.Abstractions`, `ColumnWeaver.NET.Infrastructure`, `ColumnWeaver.NET.Core`
- **File Path:** 
  - `ColumnWeaver.NET.Application/Abstractions/ICustomFunctionRegistry.cs`
  - `ColumnWeaver.NET.Infrastructure/DefaultFunctionRegistry.cs`
  - `ColumnWeaver.NET.Core/Columns/CustomFunctionColumn.cs`
- **Class & Method:** `DefaultFunctionRegistry.Register()`, `DefaultFunctionRegistry.Invoke()`, `DefaultFunctionRegistry.IsRegistered()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:1430` (`ExpressionRegression_CustomFunctions_PropAndFunctionRegistry`), `Example10_CustomFunctionRegister`
- **Actual Supported Behavior:** Clean Architecture registry allowing consumers to register custom domain functions with typed parameters and return types, invoked via `CustomFunctionColumn` or formulas.
- **Limitations:** Parameters are passed as resolved strings; complex object parameters require custom deserialization inside the handler.
- **Existing Documentation:** Documented in `README.md`, `docs/features.md`, and `docs/questions.html`.
- **Existing Example:** Examples 8 and 10 in `examples/Program.cs`.
- **Recommended Action:** Create a dedicated feature documentation page for custom functions.

#### 19. Dependency-Based Columns
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Application`
- **File Path:** 
  - `ColumnWeaver.NET.Application/Pipeline/ColumnReferenceParser.cs`
  - `ColumnWeaver.NET.Application/Pipeline/DependencyResolver.cs`
  - `ColumnWeaver.NET.Application/Validation/ConfigurationValidator.cs`
- **Class & Method:** `DependencyResolver.Resolve()`, `ConfigurationValidator.ValidateDependencies()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:108` (`FormulaColumn_DependsOnOtherColumn_EvaluatesInOrder`), `Dependency-Heavy Formulas` benchmark
- **Actual Supported Behavior:** Builds a dependency directed acyclic graph (DAG) across columns referencing `${ColumnName}` and topologically sorts columns using DFS post-order traversal. Cycles are caught and reported as validation errors.
- **Limitations:** References must match valid column names or aliases.
- **Existing Documentation:** Documented in `README.md`, `docs/features.md`.
- **Existing Example:** Examples 2 and 11 in `examples/Program.cs`.
- **Recommended Action:** Document dependency graph resolution and best practices for chained calculations.

#### 20. Reusable Transformation Templates
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Core`, `ColumnWeaver.NET.Infrastructure`, `ColumnWeaver.NET`
- **File Path:** 
  - `ColumnWeaver.NET.Core/ParserConfiguration/ParserConfiguration.cs`
  - `ColumnWeaver.NET.Infrastructure/Serialization/JsonConfigurationSerializer.cs`
  - `ColumnWeaver.NET.Infrastructure/Serialization/XmlConfigurationSerializer.cs`
  - `ColumnWeaver.NET/ColumnWeaver.NET.cs`
- **Class & Method:** `ParserConfiguration.Snapshot()`, `JsonConfigurationSerializer.Serialize()`, `XmlConfigurationSerializer.Serialize()`, `ColumnWeaverClient.CreatePrecompiled()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:1201` (`ParserConfiguration_Snapshot_CreatesIndependentDeepCopy`)
- **Actual Supported Behavior:** Configurations are serializable to/from JSON and XML files, can be cloned via `Snapshot()`, and precompiled into reusable client engines.
- **Limitations:** WinForms UI only exposes JSON file open/save in toolbar; XML serialization is accessible via code API.
- **Existing Documentation:** Documented in `README.md` and `docs/features.md`.
- **Existing Example:** Demonstrated in unit tests and UI.
- **Recommended Action:** Add a runnable example demonstrating saving, loading, and cloning configuration templates.

---

### C. Enterprise and Production

#### 21. Configuration Versioning
- **Status:** NOT IMPLEMENTED
- **Relevant Project:** N/A
- **File Path:** `ColumnWeaver.NET.Core/ParserConfiguration/ParserConfiguration.cs`
- **Class & Method:** N/A (no `Version` or `SchemaVersion` property)
- **Test Reference:** N/A
- **Actual Supported Behavior:** No schema versioning or migration framework exists on `ParserConfiguration`.
- **Limitations:** Callers must manage schema versioning externally or encode versions in `Name` or `Variables["Version"]`.
- **Existing Documentation:** None.
- **Existing Example:** None.
- **Recommended Action:** Document as not implemented; suggest `SchemaVersion` property for future roadmap.

#### 22. Configuration Import/Export
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Infrastructure`, `ColumnWeaver.NET.UI`
- **File Path:** 
  - `ColumnWeaver.NET.Infrastructure/Serialization/JsonConfigurationSerializer.cs`
  - `ColumnWeaver.NET.Infrastructure/Serialization/XmlConfigurationSerializer.cs`
  - `ColumnWeaver.NET.UI/Forms/MainForm.cs`
- **Class & Method:** `JsonConfigurationSerializer.SerializeToFile()`, `XmlConfigurationSerializer.SerializeToFile()`, `MainForm.OpenConfigurationToolStripMenuItem_Click()`
- **Test Reference:** Serialization tests in test suite.
- **Actual Supported Behavior:** Full serialization and deserialization of configurations to/from JSON and XML disk files or strings. WinForms UI provides file open/save dialogs for JSON.
- **Limitations:** UI toolbar does not expose XML open/save dialogs.
- **Existing Documentation:** Documented in `README.md` and `docs/features.md`.
- **Existing Example:** In `docs/features.md` configuration listings.
- **Recommended Action:** Add a dedicated example demonstrating JSON and XML configuration export and import.

#### 23. Schema Validation
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Application.Validation`, `ColumnWeaver.NET`
- **File Path:** 
  - `ColumnWeaver.NET.Application/Validation/ConfigurationValidator.cs`
  - `ColumnWeaver.NET/ColumnWeaver.NET.cs`
- **Class & Method:** `ConfigurationValidator.Validate()`, `ColumnWeaverClient.Validate()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:326` (`Validate_ValidConfig_ReturnsNoErrors`), `tests/ColumnWeaver.NETTests.cs:526` (`Validation_VariableCollisionWithColumnNameOrAlias_IsRejected`), `tests/WarningRemediationRegressionTests.cs:196-236`
- **Actual Supported Behavior:** Validates configurations prior to execution: checks duplicate column names/aliases, invalid expressions, circular dependencies, variable name collisions, and empty expressions. Returns structured `ValidationResult` with errors and warnings.
- **Limitations:** Requires sample source type to validate property paths against reflection metadata.
- **Existing Documentation:** Documented in `README.md` and `docs/features.md`.
- **Existing Example:** Programmatic validation in `ColumnWeaverClient.Validate()`.
- **Recommended Action:** Document validation API and error codes.

#### 24. Dry Run / Preview
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.UI`, `ColumnWeaver.NET`
- **File Path:** 
  - `ColumnWeaver.NET/ColumnWeaver.NET.cs`
  - `ColumnWeaver.NET.UI/Services/UIParserService.cs`
  - `ColumnWeaver.NET.UI/Controls/LivePreviewControl.cs`
  - `ColumnWeaver.NET.UI/Controls/TestInputControl.cs`
- **Class & Method:** `ColumnWeaverClient.Validate()`, `UIParserService.TryPreviewParse()`, `UIParserService.TryTestParse()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:575` (`WinFormsPreview_MatchesPublicClient_AndSandboxParsesEquivalently`)
- **Actual Supported Behavior:** Dry-run schema validation via API (`Validate()`); real-time live preview of sample CLR objects using `CompiledParserEngine`; and interactive JSON sandbox testing using dynamic `ParserEngine`.
- **Limitations:** No standalone CLI dry-run command.
- **Existing Documentation:** Documented in `README.md` and `docs/features.md`.
- **Existing Example:** WinForms Configurator demo.
- **Recommended Action:** Highlight dry-run validation in developer documentation and showcase the UI preview.

#### 25. Detailed Execution Errors
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Core`, `ColumnWeaver.NET.Application`
- **File Path:** 
  - `ColumnWeaver.NET.Core/Exceptions/ColumnEvaluationException.cs`
  - `ColumnWeaver.NET.Application/Validation/AggregateValidationException.cs`
  - `ColumnWeaver.NET.Application/Engine/CompiledParserEngine.cs`
- **Class & Method:** `ColumnEvaluationException`, `AggregateValidationException`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:1461` (`ExpressionRegression_ErrorHandling_SyntaxAndUndefined`), `ConditionalColumn_BlankExpressionBranch_Throws_ColumnEvaluationException`
- **Actual Supported Behavior:** Exceptions capture the failing column name, order, and inner exception. Validation produces structured error lists with column names and error descriptions.
- **Limitations:** In frozen fast-path mode, exceptions propagate directly.
- **Existing Documentation:** Mentioned in `docs/features.md`.
- **Existing Example:** Covered in test suite.
- **Recommended Action:** Document exception hierarchy and troubleshooting advice.

#### 26. Execution Diagnostics
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET`, `ColumnWeaver.NET.Application`
- **File Path:** 
  - `ColumnWeaver.NET/ParserOptions.cs`
  - `ColumnWeaver.NET.Application/Execution/ExecutionOptions.cs`
  - `ColumnWeaver.NET.Application/Execution/ExecutionTrace.cs`
  - `ColumnWeaver.NET.Application/Engine/CompiledParserEngine.cs`
- **Class & Method:** `ParserOptions.EnableDiagnostics`, `ExecutionTrace`, `ExecutionOptions.DebugMode`
- **Test Reference:** Diagnostic execution tests in test suite.
- **Actual Supported Behavior:** Captures per-node execution timings, intermediate step values, and warning details when `EnableDiagnostics` is true. Zero overhead when disabled.
- **Limitations:** Has minor performance cost when enabled; recommended for debugging, not production hot path.
- **Existing Documentation:** Documented in XML doc comments of `ParserOptions.cs` and `README.md`.
- **Existing Example:** Code examples in `ParserOptions.cs`.
- **Recommended Action:** Create a dedicated example for running with `ParserOptions.EnableDiagnostics`.

#### 27. Async Execution
- **Status:** NOT IMPLEMENTED
- **Relevant Project:** N/A
- **File Path:** N/A
- **Class & Method:** N/A
- **Test Reference:** N/A
- **Actual Supported Behavior:** None. All parsing operations are synchronous in-memory CPU-bound transformations.
- **Limitations:** No `ParseAsync` or `ParseManyAsync` or `IAsyncEnumerable` methods. Callers wrap calls in `Task.Run` if offloading CPU work is desired.
- **Existing Documentation:** None.
- **Existing Example:** None.
- **Recommended Action:** Document synchronous design rationale (in-memory CPU-bound string formatting) and async consumption patterns via worker loops or `Task.Run`.

#### 28. Batch Processing
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET`, `ColumnWeaver.NET.Application`
- **File Path:** 
  - `ColumnWeaver.NET/ColumnWeaver.NET.cs`
  - `ColumnWeaver.NET.Application/Engine/CompiledParserEngine.cs`
- **Class & Method:** `ColumnWeaverClient.ParseMany()`, `CompiledParserEngine.ParseMany()`, `CompiledParserEngine.ParseManyWithPlan()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:227` (`ParseMany_ProcessesMultipleObjects`), `tests/ColumnWeaver.NETTests.cs:250` (`ParseMany_LargeBatch_Completes`), `BenchmarkScenario_BatchProducesEquivalentOutputs`
- **Actual Supported Behavior:** Batch processing of collections (`IEnumerable<object>`) achieves over 1,177,000 records/sec per core. Allocates 57% less memory than hard-coded C# by streaming output rows through reusable thread-static buffers.
- **Limitations:** Consumed synchronously via forward-only enumerable.
- **Existing Documentation:** Documented in `README.md` (Batch 10k Items benchmark section).
- **Existing Example:** Example 4 in `examples/Program.cs`.
- **Recommended Action:** Highlight batch throughput and memory efficiency in documentation.

#### 29. Streaming Processing
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET`, `ColumnWeaver.NET.Application`
- **File Path:** 
  - `ColumnWeaver.NET/ColumnWeaver.NET.cs`
  - `ColumnWeaver.NET.Application/Engine/CompiledParserEngine.cs`
- **Class & Method:** `ColumnWeaverClient.ParseMany()`, `CompiledParserEngine.ParseMany()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:1030` (`ParseMany_SingleUseEnumerable_EnumeratesExactlyOnce`), `ParseMany_CountingEnumerable_EvaluatesEachItemOnce`
- **Actual Supported Behavior:** Consumes `IEnumerable<object>` lazily via `yield return` with a single forward-only pass. Never buffers the input sequence or previous strings, guaranteeing safe streaming from database readers or network sockets directly to disk.
- **Limitations:** Direct `StreamWriter` pipeline adapter is not a dedicated class; consumers stream via `foreach (var row in client.ParseMany(...)) writer.WriteLine(row)`.
- **Existing Documentation:** Documented in `README.md` (Safe, Single-Pass Streaming).
- **Existing Example:** Example 4 in `examples/Program.cs`.
- **Recommended Action:** Create an explicit streaming file export example.

#### 30. Thread-Safe Execution
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET`, `ColumnWeaver.NET.Application`, `ColumnWeaver.NET.Infrastructure`
- **File Path:** 
  - `ColumnWeaver.NET/ColumnWeaver.NET.cs`
  - `ColumnWeaver.NET.Application/Engine/CompiledParserEngine.cs`
  - `ColumnWeaver.NET.Application/Execution/ExecutionPlanCache.cs`
  - `ColumnWeaver.NET.Infrastructure/PropertyResolution/ReflectionPropertyResolver.cs`
- **Class & Method:** `ColumnWeaverClient.Parse()`, `CompiledParserEngine.Parse()`, `ExecutionPlanCache`, `ReflectionPropertyResolver`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:910` (`CompiledParserEngine_ThreadSafety_MultipleThreadsExecuteConcurrently`), `CompiledParserEngine_ConcurrentParses_DifferentConfigurations_NeverInterferes`
- **Actual Supported Behavior:** Cached execution plans are immutable. The client uses thread-static string builders and context instances, allowing concurrent calls to `Parse()` across threads without locks or data corruption.
- **Limitations:** Individual `ParseMany` enumerators are stateful forward-only iterators and should be consumed by one thread per enumerable.
- **Existing Documentation:** Documented in `README.md` and class remarks.
- **Existing Example:** Multithreading tests in test suite.
- **Recommended Action:** Document concurrency patterns and thread-safety guarantees.

---

### D. Developer Experience

#### 31. Fluent API
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET`
- **File Path:** `ColumnWeaver.NET/ParserConfigurationBuilder.cs`
- **Class & Method:** `ParserConfigurationBuilder.Create()`, `ColumnBuilder`
- **Test Reference:** `Example6_FluentBuilder` in `examples/Program.cs`.
- **Actual Supported Behavior:** Fluent API for constructing configurations: `WithGlobalSeparator`, `WithName`, `AddProperty`, `AddFormula`, `AddConditional`, `AddFixedText`, and `ColumnBuilder` methods (`WithFormat`, `WithCasing`, `WithMaxLength`, `WithPadding`, `WithPrefix`, `WithSuffix`, `WhenNull`, `Disabled`).
- **Limitations:** Custom function columns currently do not have a dedicated fluent method on `ParserConfigurationBuilder`.
- **Existing Documentation:** Documented in `README.md` and `docs/features.md`.
- **Existing Example:** Example 6 in `examples/Program.cs`.
- **Recommended Action:** Create a dedicated Fluent API documentation page and consider adding an `AddCustomFunction` builder method.

#### 32. Attribute-Based Mapping
- **Status:** NOT IMPLEMENTED
- **Relevant Project:** N/A (Intentionally Out of Scope)
- **File Path:** N/A
- **Class & Method:** N/A
- **Test Reference:** N/A
- **Actual Supported Behavior:** None. Columns are defined via schemas, not attributes on domain model classes.
- **Limitations:** Cannot annotate class properties with `[Column]` or `[Format]` attributes.
- **Existing Documentation:** Contrasted with hard-coded schemas in `README.md`.
- **Existing Example:** N/A
- **Recommended Action:** Document architectural rationale: decoupling output schemas from domain models allows multiple clients to map the same model to different layouts.

#### 33. Dependency Injection
- **Status:** NOT IMPLEMENTED
- **Relevant Project:** N/A
- **File Path:** N/A
- **Class & Method:** N/A
- **Test Reference:** N/A
- **Actual Supported Behavior:** No `Microsoft.Extensions.DependencyInjection` integration package or `services.AddColumnWeaver()` extension method.
- **Limitations:** Consumers instantiate clients via `ColumnWeaverClient.Create(config)` or manual DI factory registration.
- **Existing Documentation:** None.
- **Existing Example:** None.
- **Recommended Action:** Document standard DI registration recipes for `IServiceCollection` in ASP.NET Core applications.

#### 34. Plugin Architecture
- **Status:** PARTIALLY IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Application.Abstractions`, `ColumnWeaver.NET.Core.Interfaces`
- **File Path:** 
  - `ColumnWeaver.NET.Application/Abstractions/ICustomFunctionRegistry.cs`
  - `ColumnWeaver.NET.Core/Interfaces/IPropertyResolver.cs`
  - `ColumnWeaver.NET.Core/Interfaces/IExpressionEngine.cs`
- **Class & Method:** `ICustomFunctionRegistry`, `IPropertyResolver`, `IExpressionEngine`
- **Test Reference:** `Example10_CustomFunctionRegister`, `JObjectPropertyResolver` tests.
- **Actual Supported Behavior:** Clean Architecture interfaces allow consumers to plug in custom functions, property resolvers, and expression engines.
- **Limitations:** No runtime dynamic assembly scanning or MEF plugin discovery.
- **Existing Documentation:** Documented in architecture notes.
- **Existing Example:** Example 10 in `examples/Program.cs`.
- **Recommended Action:** Document the Clean Architecture interfaces as extensibility points.

#### 35. Custom Type Converters
- **Status:** PARTIALLY IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Infrastructure.Serialization.Converters`, `ColumnWeaver.NET.Core.Models`
- **File Path:** 
  - `ColumnWeaver.NET.Infrastructure/Serialization/Converters/ColumnDefinitionJsonConverter.cs`
  - `ColumnWeaver.NET.Application/PostProcessing/Formatter.cs`
- **Class & Method:** `ColumnDefinitionJsonConverter`, `Formatter.ApplyFormatting()`
- **Test Reference:** Serialization tests.
- **Actual Supported Behavior:** Polymorphic converter for schema definitions; custom data conversions achieved via format strings, replacement rules, and custom functions.
- **Limitations:** No dedicated `ITypeConverter` interface for value-level conversion in the pipeline.
- **Existing Documentation:** None.
- **Existing Example:** None.
- **Recommended Action:** Document how to write custom conversion functions.

#### 36. Expression Caching
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Application.Execution`, `ColumnWeaver.NET`
- **File Path:** 
  - `ColumnWeaver.NET.Application/Execution/ExecutionPlanCache.cs`
  - `ColumnWeaver.NET/ColumnWeaver.NET.cs`
  - `ColumnWeaver.NET.Infrastructure/PropertyResolution/ReflectionPropertyResolver.cs`
- **Class & Method:** `ExecutionPlanCache.GetOrAdd()`, `ColumnWeaverClient.CreatePrecompiled()`, `ReflectionPropertyResolver._accessorCache`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:1149` (`ColumnWeaverClient_CreatePrecompiled_ReusesPlanWithoutScanningConfig`), `CompiledParserEngine_FastFingerprint_PlanInvalidationOnConfigMutation`
- **Actual Supported Behavior:** Plans are compiled once and cached; frozen clients bypass cache lookups for sub-110 ns execution. Property accessors are cached in `ConcurrentDictionary`.
- **Limitations:** FNV-1a fingerprint is non-cryptographic.
- **Existing Documentation:** Documented in `README.md` and `docs/features.md`.
- **Existing Example:** Precompiled client examples in README and Example 11.
- **Recommended Action:** Document the two-tier caching architecture (dynamic fingerprinting vs. frozen client).

#### 37. Reflection Optimization
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Infrastructure.PropertyResolution`, `ColumnWeaver.NET.Application.Execution`
- **File Path:** 
  - `ColumnWeaver.NET.Infrastructure/PropertyResolution/ReflectionPropertyResolver.cs`
  - `ColumnWeaver.NET.Application/Execution/SpecializedPipelineBuilder.cs`
  - `ColumnWeaver.NET.Application/Execution/PropertyAccessorBuilder.cs`
- **Class & Method:** `ReflectionPropertyResolver.CompileAccessor()`, `SpecializedPipelineBuilder.BuildFastRowDelegate()`
- **Test Reference:** Benchmarks 1 through 14; `tests/ColumnWeaver.NETTests.cs:625` (`BenchmarkScenarios_AllProduceEquivalentOutputs`)
- **Actual Supported Behavior:** Initial reflection cost paid once during compilation; steady-state execution uses compiled LINQ expression delegates and thread-static buffers.
- **Limitations:** Cold-start compilation takes ~560 µs on first pass.
- **Existing Documentation:** Thoroughly detailed in `README.md` benchmark section.
- **Existing Example:** Demonstrated in benchmark suite.
- **Recommended Action:** Highlight reflection optimization in architectural documentation.

#### 38. Source Generator Support
- **Status:** NOT IMPLEMENTED
- **Relevant Project:** N/A
- **File Path:** N/A
- **Class & Method:** N/A
- **Test Reference:** N/A
- **Actual Supported Behavior:** None. No Roslyn source generators are included. Compilation is runtime LINQ Expression Trees.
- **Limitations:** Requires JIT expression compilation, not compile-time source generation.
- **Existing Documentation:** None.
- **Existing Example:** None.
- **Recommended Action:** Record in audit matrix and note on future roadmap for NativeAOT compilation.

#### 39. Debugging Support
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.Application`, `ColumnWeaver.NET.UI`
- **File Path:** 
  - `ColumnWeaver.NET/ParserOptions.cs`
  - `ColumnWeaver.NET.Application/Execution/ExecutionTrace.cs`
  - `ColumnWeaver.NET.UI/Services/UIParserService.cs`
  - `ColumnWeaver.NET.UI/Controls/LivePreviewControl.cs`
  - `ColumnWeaver.NET.UI/Controls/TestInputControl.cs`
- **Class & Method:** `ParserOptions.EnableDiagnostics`, `ExecutionTrace`, `LivePreviewControl`, `TestInputControl`
- **Test Reference:** Diagnostic execution tests in test suite.
- **Actual Supported Behavior:** Full execution tracing in code via `ParserOptions.EnableDiagnostics`; interactive visual debugging in the WinForms configurator with real-time error display.
- **Limitations:** Debug diagnostics are in-memory; no external GUI debugger plugin for IDEs.
- **Existing Documentation:** Documented in `README.md` and `docs/features.md`.
- **Existing Example:** Visual configurator demo.
- **Recommended Action:** Document how to use `ParserOptions.WithDiagnostics()` to inspect row evaluation step-by-step.

#### 40. Unit Testing Helpers
- **Status:** NOT IMPLEMENTED
- **Relevant Project:** N/A
- **File Path:** N/A
- **Class & Method:** N/A
- **Test Reference:** N/A
- **Actual Supported Behavior:** No separate `ColumnWeaver.Testing` package or custom assertion extensions.
- **Limitations:** Consumers write standard unit tests by calling `ColumnWeaverClient.Create(config).Parse(item)` and asserting with xUnit / NUnit / MSTest.
- **Existing Documentation:** None.
- **Existing Example:** Internal tests in `ColumnWeaver.NETTests.cs`.
- **Recommended Action:** Document unit testing best practices and provide test examples for consumer test suites.

---

### E. Ecosystem and Discoverability

#### 41. Web-Based Playground
- **Status:** PLANNED
- **Relevant Project:** Formally documented on V3 roadmap
- **File Path:** `README.md` (line 322), `implementation_plan.md` (line 83)
- **Class & Method:** N/A
- **Test Reference:** N/A
- **Actual Supported Behavior:** Planned for V3 as a Blazor WebAssembly / web-based configurator.
- **Limitations:** Currently only Windows Forms configurator is implemented for visual editing.
- **Existing Documentation:** Listed in Roadmap section of `README.md` and `implementation_plan.md`.
- **Existing Example:** None.
- **Recommended Action:** Explicitly track as PLANNED on roadmap; link to existing WinForms tool as current visual editor.

#### 42. Visual Mapping Designer
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.UI`
- **File Path:** 
  - `ColumnWeaver.NET.UI/Forms/MainForm.cs`
  - `ColumnWeaver.NET.UI/Controls/ColumnGridControl.cs`
  - `ColumnWeaver.NET.UI/Controls/Editors/BaseColumnEditorControl.cs`
- **Class & Method:** `MainForm`, `ColumnGridControl`, `PropertyColumnEditorControl`, `FormulaColumnEditorControl`, `ConditionalColumnEditorControl`, `CustomFunctionColumnEditorControl`, `FixedTextColumnEditorControl`, `VariablesConfigControl`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:575`, `dotnet build ColumnWeaver.NET.Win.UI.sln`
- **Actual Supported Behavior:** Full-featured Windows desktop GUI for visual configuration, reordering columns, configuring null handling, formatting, replacement rules, editing variables, and live preview.
- **Limitations:** Windows-only (.NET Framework 4.8 WinForms).
- **Existing Documentation:** Documented in `README.md`, `docs/features.md`, and visual assets.
- **Existing Example:** WinForms Configurator app with sample order demo.
- **Recommended Action:** Showcase configurator screenshots and capabilities prominently in documentation and website.

#### 43. Live Preview Editor
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.UI`
- **File Path:** 
  - `ColumnWeaver.NET.UI/Controls/LivePreviewControl.cs`
  - `ColumnWeaver.NET.UI/Controls/TestInputControl.cs`
- **Class & Method:** `LivePreviewControl`, `TestInputControl`, `UIParserService.TryPreviewParse()`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:575` (`WinFormsPreview_MatchesPublicClient_AndSandboxParsesEquivalently`)
- **Actual Supported Behavior:** Immediate visual feedback in the UI showing the formatted output as columns, formulas, and variables are modified.
- **Limitations:** Built into WinForms desktop application.
- **Existing Documentation:** Documented in `README.md` and `docs/features.md`.
- **Existing Example:** Animated GIF in `docs/assets/configurator-demo.gif`.
- **Recommended Action:** Promote live preview feature in documentation.

#### 44. Prebuilt Template Gallery
- **Status:** PARTIALLY IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.UI.Demo`, `ColumnWeaver.NET.Examples`, `docs/use-cases`
- **File Path:** 
  - `ColumnWeaver.NET.UI/Demo/DemoConfigurationFactory.cs`
  - `examples/Program.cs`
  - `docs/use-cases/client-specific-trading-records.md`
- **Class & Method:** `DemoConfigurationFactory.CreateOrderDemoConfiguration()`, `Program.Main()`
- **Test Reference:** Example execution tests.
- **Actual Supported Behavior:** Prebuilt configurations for representative domain scenarios exist in demo code and documentation.
- **Limitations:** No centralized web or downloadable gallery of standard industry schemas (e.g. NACHA ACH, FIX 4.4, EDI 850).
- **Existing Documentation:** In examples and trading use-case guide.
- **Existing Example:** 11 examples in `examples/Program.cs`.
- **Recommended Action:** Expand documentation with a "Template Recipes" catalog covering common industry layouts (CSV export, Fixed-Width bank file, Trading ticket).

#### 45. CLI Tool
- **Status:** NOT IMPLEMENTED
- **Relevant Project:** N/A
- **File Path:** N/A
- **Class & Method:** N/A
- **Test Reference:** N/A
- **Actual Supported Behavior:** None. No `dotnet tool` or standalone command-line executable exists.
- **Limitations:** Cannot run ColumnWeaver transformations or validations from the shell directly without writing C# code.
- **Existing Documentation:** None.
- **Existing Example:** None.
- **Recommended Action:** Record in audit matrix and add to roadmap.

#### 46. ASP.NET Core Integration
- **Status:** NOT IMPLEMENTED
- **Relevant Project:** N/A
- **File Path:** N/A
- **Class & Method:** N/A
- **Test Reference:** N/A
- **Actual Supported Behavior:** None. No dedicated ASP.NET Core output formatters, middleware, or dependency injection packages.
- **Limitations:** Can be used inside ASP.NET Core controllers/endpoints manually by invoking `ColumnWeaverClient`, but no native framework package.
- **Existing Documentation:** None.
- **Existing Example:** None.
- **Recommended Action:** Provide documentation guide on how to integrate ColumnWeaver in an ASP.NET Core Minimal API or controller.

#### 47. EF Core Integration
- **Status:** NOT IMPLEMENTED
- **Relevant Project:** N/A
- **File Path:** N/A
- **Class & Method:** N/A
- **Test Reference:** N/A
- **Actual Supported Behavior:** None. (Can consume EF Core queries via `ParseMany(dbContext.Orders.AsNoTracking())`, but no EF Core-specific package exists).
- **Limitations:** No native EF Core query interception or custom SQL translation.
- **Existing Documentation:** None.
- **Existing Example:** None.
- **Recommended Action:** Document the streaming pattern with `IQueryable` / `AsAsyncEnumerable()` / `IEnumerable` in documentation.

#### 48. Excel Integration
- **Status:** NOT IMPLEMENTED
- **Relevant Project:** N/A
- **File Path:** N/A
- **Class & Method:** N/A
- **Test Reference:** N/A
- **Actual Supported Behavior:** None. (Can emit CSV/TSV which Excel opens, but cannot generate or parse native `.xlsx` files).
- **Limitations:** No OpenXML, ClosedXML, or EPPlus integrations.
- **Existing Documentation:** None.
- **Existing Example:** None.
- **Recommended Action:** Record status as NOT IMPLEMENTED.

#### 49. Benchmark Suite
- **Status:** IMPLEMENTED
- **Relevant Project:** `benchmarks/ColumnWeaver.NET.Benchmarks`, `benchmarks/ColumnWeaver.NET.ComparativeBenchmarks`
- **File Path:** 
  - `benchmarks/ColumnWeaver.NET.Benchmarks/ParserBenchmarks.cs`
  - `benchmarks/ColumnWeaver.NET.ComparativeBenchmarks/FormattingBenchmarks.cs`
  - `BenchmarkDotNet.Artifacts/results/`
- **Class & Method:** `ParserBenchmarks`, `FormattingBenchmarks`
- **Test Reference:** `tests/ColumnWeaver.NETTests.cs:625` (`BenchmarkScenarios_AllProduceEquivalentOutputs`), `BenchmarkScenario_BatchProducesEquivalentOutputs`
- **Actual Supported Behavior:** Comprehensive BenchmarkDotNet suite with `MemoryDiagnoser` covering 14 scenarios and comparative benchmarks against Scriban, SmartFormat, Handlebars.Net, Fluid, StringTokenFormatter, and TinyString.
- **Limitations:** Hardware-specific measurements; requires controlled host for exact reproducibility.
- **Existing Documentation:** Extensively documented in `README.md` and benchmark reports.
- **Existing Example:** Runnable via `dotnet run -c Release -- --bdn`.
- **Recommended Action:** Feature benchmark results prominently in website and feature pages.

#### 50. NuGet Documentation and Samples
- **Status:** IMPLEMENTED
- **Relevant Project:** `ColumnWeaver.NET.csproj`, `README.md`, `examples/`
- **File Path:** 
  - `ColumnWeaver.NET/ColumnWeaver.NET.csproj`
  - `README.md`
  - `examples/Program.cs`
- **Class & Method:** Package metadata, XML docs, 11 runnable examples
- **Test Reference:** `dotnet run --project examples/ColumnWeaver.NET.Examples.csproj`
- **Actual Supported Behavior:** Published package `ColumnWeaver.NET` (1.0.3-beta) with comprehensive README, XML documentation, licensing, and 11 complete runnable examples in `examples/Program.cs`.
- **Limitations:** Prerelease beta status on NuGet; WinForms UI is not in the NuGet package (WinForms is in repo).
- **Existing Documentation:** Complete package documentation and GitHub README.
- **Existing Example:** 11 runnable examples in `examples/Program.cs`.
- **Recommended Action:** Expand example coverage for newly highlighted use cases (e.g. Fixed-width file generation, streaming to file, nested properties).
