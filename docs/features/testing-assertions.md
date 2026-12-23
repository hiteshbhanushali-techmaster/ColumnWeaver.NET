# ColumnWeaver.NET — Testing Assertions Package Guide

The **ColumnWeaver.Testing** and **ColumnWeaver.Testing.Xunit** packages provide specialized assertion and schema-inspection capabilities for applications built with ColumnWeaver.NET.

---

## 1. Architectural Architecture & Principles

To maintain strict adherence to Clean Architecture, testing capabilities are decoupled into two distinct satellite packages:

```
┌────────────────────────────────────────────────────────┐
│             ColumnWeaver.Testing.Xunit                 │
│   • ColumnWeaverXunitAssert explicit adapter           │
│   • Maps failures to Xunit.Sdk.EqualException          │
│   • Maps failures to Xunit.Sdk.XunitException          │
│   (Target: netstandard2.0)                             │
└───────────────────────────┬────────────────────────────┘
                            │ references
                            ▼
┌────────────────────────────────────────────────────────┐
│                 ColumnWeaver.Testing                   │
│   • ColumnWeaverAssert static assertion engine         │
│   • RecordInspection & ColumnInspection models         │
│   • Paired single-pass lazy sequence verification      │
│   • Actionable visual diff generator with pointer (^)  │
│   • Fixed-width & delimited schema-driven slicing      │
│   • Fluent extension shortcuts (AssertOutput, etc.)    │
│   • ColumnWeaverAssertionException                     │
│   (Target: netstandard2.0)                             │
└───────────────────────────┬────────────────────────────┘
                            │ references
                            ▼
┌────────────────────────────────────────────────────────┐
│                 ColumnWeaver.NET                       │
│   • Core domain & execution engine                     │
│   • Zero testing framework dependencies                │
│   (Target: net48; netstandard2.0)                      │
└────────────────────────────────────────────────────────┘
```

### Key Architectural Safeguards:
- **Zero Testing Dependencies in Core:** The ColumnWeaver.NET runtime engine remains 100% agnostic of test frameworks.
- **Framework Independence:** `ColumnWeaver.Testing` has no dependencies on xUnit, NUnit, or MSTest and can be used in console test runners, ETL verification jobs, or custom test harnesses.
- **No Global Mutable State:** xUnit integration is explicit (`ColumnWeaverXunitAssert`). No module initializers or global static hooks are used.
- **Universal Compatibility:** Targets `netstandard2.0` across all packages, running identically under .NET Framework 4.8, .NET 8, and .NET 10.

---

## 2. Output and Sequence Assertions

### Exact & Relaxed Output Matching
```csharp
using ColumnWeaver.Testing;

// Default comparison normalizes CRLF and LF across operating systems
ColumnWeaverAssert.OutputEquals(expected, actual);

// Strict comparison checks exact byte-for-byte line endings and whitespace
ColumnWeaverAssert.OutputEquals(expected, actual, ComparisonOptions.Exact);

// Relaxed comparison ignores trailing whitespace and is case-insensitive
ColumnWeaverAssert.OutputEquals(expected, actual, ComparisonOptions.Relaxed);
```

### Paired Single-Pass Sequence Verification
```csharp
// Evaluates expected and actual sequences side-by-side in a single forward pass:
// Does NOT call Count(), never materializes the full list, and disposes both enumerators.
ColumnWeaverAssert.RecordsEqual(expectedStream, actualStream);

// Verifies record count in a single pass:
ColumnWeaverAssert.RecordCountEquals(1000, recordStream);
```

### Actionable Failure Output
When an assertion fails, `ColumnWeaverAssert` provides an exact visual snippet:
```text
ColumnWeaver assertion failed: Output mismatch at character index 24 (Line 1, Col 25).

Expected: "101|Widget Alpha|150.00|ACTIVE"
Actual:   "101|Widget Alpha|150.00|INACTIVE"
                                  ^
Difference details:
  Expected character: 'A' (ASCII 65, 0x41)
  Actual character:   'I' (ASCII 73, 0x49)
```

---

## 3. Schema-Aware Record Inspection

`RecordInspection` allows tests to assert column values, presence, and absence without manual substring calculation or regex parsing:

### Distinct Column State Semantics:
- **ColumnAbsent:** No output position exists in the generated record.
- **ColumnEmpty:** An output position exists in the generated record, but its value is empty (`""`).
- **ColumnDisabled:** The schema marks `IsEnabled == false`.
  - When `PreserveSeparatorForDisabledColumns = false` (default): Column is **Absent**.
  - When `PreserveSeparatorForDisabledColumns = true`: Column is **Present** and **Empty**.

### Delimited & Fixed-Width Example:
```csharp
var inspection = ColumnWeaverAssert.InspectRecord(client, record);

// Assert column values
inspection.AssertColumnEquals("OrderId", "ORD-101")
          .AssertColumnEquals("Total", "150.00");

// Assert column states
inspection.AssertColumnEmpty("Notes");
inspection.AssertColumnAbsent("InternalMemo");
inspection.AssertColumnDisabled("AuditLog");
```

---

## 4. Collection Expansion (1:N) Assertions

```csharp
// Fluent collection expansion verification
client.AssertFlattened(order)
      .HasCount(3)
      .ColumnInvariant("OrderId", "ORD-999") // Verifies parent OrderId across all rows!
      .InspectRow(0, r => r.AssertColumnEquals("Sku", "SKU-A"))
      .InspectRow(1, r => r.AssertColumnEquals("Sku", "SKU-B"))
      .InspectRow(2, r => r.AssertColumnEquals("Sku", "SKU-C"));

// Empty collection handling
client.AssertFlattened(emptyOrder).EmitsZeroRows();
client.AssertFlattened(emptyOrder).EmitsSingleRow();
```

---

## 5. Validation Diagnostics & Exception Assertions

All exception assertion methods return the **original exception instance** for property inspection:

```csharp
// Configuration validation assertions
config.AssertValidation()
      .IsNotValid()
      .HasError("MISSING_FIELD");

// Typed circular dependency assertion:
CircularDependencyException cycleEx = ColumnWeaverAssert.ThrowsCircularDependency(
    () => DependencyResolver.Sort(config.Columns),
    "A", "B", "A");

Assert.Equal(3, cycleEx.CyclePath.Count);

// Typed column evaluation exception assertion:
ColumnEvaluationException evalEx = ColumnWeaverAssert.ThrowsColumnEvaluation(
    () => client.Parse(input),
    expectedColumnName: "TaxRate");

Assert.Equal("TaxRate", evalEx.ColumnName);
```

---

## 6. Explicit xUnit Adapter

When using xUnit, the `ColumnWeaver.Testing.Xunit` package maps assertion failures directly to xUnit exception types:

```csharp
using ColumnWeaver.Testing.Xunit;

// Throws Xunit.Sdk.EqualException.ForMismatchedValues with structured expected and actual strings
ColumnWeaverXunitAssert.OutputEquals(expected, actual);

// Throws Xunit.Sdk.XunitException on mismatch
ColumnWeaverXunitAssert.RecordCountEquals(5, records);
ColumnWeaverXunitAssert.RecordsEqual(expectedRecords, actualRecords);
```
