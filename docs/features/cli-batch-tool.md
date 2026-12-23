# ColumnWeaver.NET CLI — Batch Object-to-Record Transformation Tool

The **ColumnWeaver.NET CLI** (`columnweaver` / `ColumnWeaver.NET.CLI.exe`) is an enterprise-grade command-line application that enables developers, data engineers, and automated ETL pipelines to execute schema-driven object-to-record transformations in batch mode without writing or compiling C# code.

---

## 1. Installation & Distribution

### .NET Global Tool (Modern .NET 8.0+)
Install `columnweaver` as a global CLI tool across Windows, Linux, and macOS:

```bash
dotnet tool install -g ColumnWeaver.NET.CLI
```

### Standalone Executable (.NET Framework 4.8)
For legacy Windows Server and CI environments without the .NET SDK, `ColumnWeaver.NET.CLI.exe` runs natively on any Windows host with `.NET Framework 4.8` installed:

```powershell
.\ColumnWeaver.NET.CLI.exe --version
```

---

## 2. Command Reference

### `transform`
Executes batch transformation from JSON input to formatted structured records.

```bash
columnweaver transform -c <config-path> [-i <input-path>] [-o <output-path>] [options]
```

#### Options:
| Flag | Long Form | Description | Default |
| :--- | :--- | :--- | :--- |
| `-c` | `--config <path>` | Path to schema configuration file (`.json` or `.xml`). **[Required]** | None |
| `-i` | `--input <path>` | Path to input JSON file, or `-` for standard input. | `-` (`stdin`) |
| `-o` | `--output <path>` | Path to output record file, or `-` for standard output. | `-` (`stdout`) |
| | `--allow-warnings` | Proceed with transformation even if schema validation emits warnings. | Disabled |
| | `--report-stats` | Output processing metrics and throughput telemetry to `stderr`. | Disabled |
| `-h` | `--help` | Display command usage and option details. | |

---

### `validate`
Validates a parser configuration file against schema rules, missing fields, expression syntax, and collection hierarchy.

```bash
columnweaver validate -c <config-path> [--strict] [--json]
```

#### Options:
| Flag | Long Form | Description | Default |
| :--- | :--- | :--- | :--- |
| `-c` | `--config <path>` | Path to schema configuration file (`.json` or `.xml`). **[Required]** | None |
| `-s` | `--strict` | Treat warnings as validation failures (fails with exit code `1`). | Disabled |
| | `--json` | Emit structured JSON diagnostic report to `stdout`. | Human text |

---

### `version`
Displays application version, target runtime framework, license, and repository metadata.

```bash
columnweaver version
# or: columnweaver --version / -v
```

---

### `help`
Displays command-line usage syntax, available commands, option descriptions, exit codes, and workflow examples.

```bash
columnweaver help
# or: columnweaver --help / -h
```

---

## 3. Supported Input Formats

The CLI supports three JSON input topologies in a **record-wise forward streaming pipeline with memory proportional to the in-flight record (bounded by the largest single record plus 64 KB write buffering, rather than the total dataset size)**:

### 1. JSON Array
Standard JSON list of objects:
```json
[
  { "id": 101, "name": "Widget Alpha", "price": 19.99 },
  { "id": 102, "name": "Gadget Beta",  "price": 45.00 }
]
```

### 2. JSON Lines (NDJSON / JSONL)
Newline-delimited JSON objects — optimal for high-throughput log processing:
```json
{"id": 101, "name": "Widget Alpha", "price": 19.99}
{"id": 102, "name": "Gadget Beta", "price": 45.00}
```

### 3. Single JSON Object
Individual object transformation:
```json
{ "id": 101, "name": "Widget Alpha", "price": 19.99 }
```

---

## 4. Exit Codes & Stream Separation

### Process Exit Codes
The CLI adheres to standard POSIX automation conventions:

| Exit Code | Semantic Meaning | Description |
| :---: | :--- | :--- |
| **`0`** | **Success** | All operations completed successfully with zero unhandled errors. |
| **`1`** | **Configuration Error** | Deserialization failure, invalid schema, or validation rule violations. |
| **`2`** | **File / I/O Error** | Configuration or input file not found, permission denied, or disk failure. |
| **`3`** | **Transformation Error** | Corrupted/malformed JSON, evaluation exception, or collection defect. |
| **`4`** | **Command Line Error** | Missing required parameters, unrecognized command, or invalid option syntax. |

### Strict Stream Separation
- **`stdout`**: Exclusively receives transformed structured record data (and `--json` validation output). Zero banners, logs, or diagnostics are emitted to `stdout`, guaranteeing safe piping into downstream tools (`grep`, `gzip`, `awk`, `curl`, database import CLIs).
- **`stderr`**: Receives all banners, diagnostic messages, schema validation errors, and `--report-stats` telemetry.

---

## 5. Practical Usage Examples

### Example 1: Transform from File to File with Performance Telemetry
```bash
columnweaver transform \
  --config schemas/trading_record.json \
  --input data/trades_20261112.json \
  --output data/trades.csv \
  --report-stats
```

Output on `stderr`:
```
[ColumnWeaver CLI] Transformation completed successfully.
[ColumnWeaver CLI] Records transformed : 50,000
[ColumnWeaver CLI] Elapsed time        : 182 ms
[ColumnWeaver CLI] Throughput          : 274,725 records/sec
```

---

### Example 2: Stream Pipes in CI/CD and Shell Scripts
```bash
# Decompress, transform via ColumnWeaver, and compress output on the fly:
gzip -dc raw_orders.json.gz \
  | columnweaver transform -c order_schema.json \
  | gzip -c > orders_transformed.csv.gz
```

---

### Example 3: 1:N Collection Flattening (Child Items)
When a schema specifies `CollectionExpansion`, the CLI automatically invokes `ParseFlattenedMany()` to expand nested arrays into individual rows:

**Schema (`order_flatten.json`):**
```json
{
  "Name": "OrderFlattenSchema",
  "GlobalSeparator": "|",
  "SchemaVersion": 2,
  "CollectionExpansion": {
    "CollectionPath": "items",
    "ItemAlias": "item",
    "EmptyBehavior": "Skip"
  },
  "Columns": [
    { "columnType": "Property", "Name": "OrderId", "PropertyPath": "orderId", "Order": 0 },
    { "columnType": "Property", "Name": "Sku",     "PropertyPath": "item.sku", "Order": 1 },
    { "columnType": "Property", "Name": "Qty",     "PropertyPath": "item.qty", "Order": 2 }
  ]
}
```

**Input Data:**
```json
[
  {
    "orderId": "ORD-1001",
    "items": [
      { "sku": "A-12", "qty": 5 },
      { "sku": "B-99", "qty": 1 }
    ]
  }
]
```

**Execution:**
```bash
columnweaver transform -c order_flatten.json -i orders.json
```

**Output:**
```
ORD-1001|A-12|5
ORD-1001|B-99|1
```

---

### Example 4: Pre-deployment Schema Validation in CI/CD
```bash
columnweaver validate -c schemas/production_schema.json --strict --json
```

**JSON Output:**
```json
{
  "isValid": true,
  "schemaVersion": 2,
  "configurationName": "ProductionSchema",
  "errorCount": 0,
  "warningCount": 0,
  "infoCount": 1,
  "diagnostics": []
}
```
If errors or strict warnings are encountered, the process exits with `1`, automatically halting the CI/CD pipeline.
