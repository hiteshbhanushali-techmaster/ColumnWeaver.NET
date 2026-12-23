# ColumnWeaver.NET — Industry Template Gallery

The **ColumnWeaver.NET Industry Template Gallery** provides a versioned suite of 13 curated, executable industry templates across critical domains: **Financial Markets**, **Banking**, **Payments**, **Financial Messaging**, **Enterprise ERP/CRM**, and **Electronic Data Interchange (EDI)**.

Every template in the gallery is defined using the standard `ParserConfiguration` schema, validated using `ColumnWeaverAssert.IsValid()`, and verified against representative sample data using `ColumnWeaverClient`.

---

## 1. Gallery Catalog Overview

| ID | Template Name | Domain Category | Output Format | Disclaimer / Notice | Schema JSON |
|:---|:---|:---|:---|:---|:---|
| `fm-trade-record` | Financial Trade Execution Record | Financial Markets | Delimited Pipe (`\|`) | Standard | [`fm-trade-record.json`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates/financial-markets/fm-trade-record.json) |
| `fm-order-report` | Order Lifecycle & Execution Audit | Financial Markets | Comma-Delimited (Raw CSV) | No RFC 4180 auto-escaping | [`fm-order-report.json`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates/financial-markets/fm-order-report.json) |
| `fm-position-record` | Portfolio Position & P&L Snapshot | Financial Markets | Fixed-Width (70 chars) | Standard | [`fm-position-record.json`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates/financial-markets/fm-position-record.json) |
| `fm-market-data-snapshot` | Market Data Level 1 Quote Snapshot | Financial Markets | Delimited Tab (TSV) | Standard | [`fm-market-data-snapshot.json`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates/financial-markets/fm-market-data-snapshot.json) |
| `bank-statement-flattened` | Bank Statement Line Item Flattening | Banking | Delimited Pipe (`\|`) 1:N | Standard | [`bank-statement-flattened.json`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates/banking/bank-statement-flattened.json) |
| `bank-account-transaction` | Core Banking Daily Ledger Entry | Banking | Fixed-Width (64 chars) | Standard | [`bank-account-transaction.json`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates/banking/bank-account-transaction.json) |
| `nacha-ach-entry-detail` | NACHA ACH Entry Detail Record (Record 6) | Payments | Fixed-Width (94 chars) | Standards-Inspired | [`nacha-ach-entry-detail.json`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates/payments/nacha-ach-entry-detail.json) |
| `fix-order-single` | FIX 4.4 New Order Single (Tag=Value) | Financial Messaging | Delimited Pipe (`\|`) with Tag Prefixes | Standards-Inspired | [`fix-order-single.json`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates/financial-messaging/fix-order-single.json) |
| `swift-mt940-statement-line` | SWIFT MT940 Tag :61: Statement Line | Financial Messaging | Composite Structured Record | Standards-Inspired | [`swift-mt940-statement-line.json`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates/financial-messaging/swift-mt940-statement-line.json) |
| `enterprise-customer-csv` | Enterprise Customer CRM Master Export | Enterprise | Comma-Delimited (Raw CSV) | No RFC 4180 auto-escaping | [`enterprise-customer-csv.json`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates/enterprise/enterprise-customer-csv.json) |
| `enterprise-product-tsv` | Enterprise Product Catalog Feed | Enterprise | Delimited Tab (TSV) | Standard | [`enterprise-product-tsv.json`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates/enterprise/enterprise-product-tsv.json) |
| `enterprise-payroll-fixedwidth` | Mainframe HR Payroll Export | Enterprise | Fixed-Width (60 chars) | Standard | [`enterprise-payroll-fixedwidth.json`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates/enterprise/enterprise-payroll-fixedwidth.json) |
| `edi-segment-x12-850-po` | EDI X12 850 PO1 Purchase Order Segment | Data Exchange | Asterisk (`*`) with Tilde (`~`) Suffix | Standards-Inspired | [`edi-segment-x12-850-po.json`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates/data-exchange/edi-segment-x12-850-po.json) |

---

## 2. Standards & Delimiter Compliance Notices

### 2.1 Standards-Inspired Formats (NACHA, FIX, SWIFT, EDI)

> [!NOTE]
> Templates designated as **Standards-Inspired** (`nacha-ach-entry-detail`, `fix-order-single`, `swift-mt940-statement-line`, and `edi-segment-x12-850-po`) demonstrate ColumnWeaver's structural capabilities: exact positional column width padding, tag prefixing, character replacement rules, and custom element terminators.
>
> They are **not** certified as full or standalone protocol engines for Nacha Operating Rules, FIX Protocol Ltd standards, SWIFT FIN ISO 15022 / ISO 20022 networks, or ANSI ASC X12 standards. Production deployments communicating directly with bank clearers, FIX gateways, or EDI value-added networks (VANs) should combine ColumnWeaver schemas with protocol envelope framing and transport checksum layers as required by the counterparties.

### 2.2 Delimited Output & CSV / RFC 4180 Scope

> [!IMPORTANT]
> **Comma-Delimited Behavior (No RFC 4180 Auto-Escaping):**
> ColumnWeaver.NET is a high-throughput string assembly engine that joins evaluated column outputs using the configured `GlobalSeparator` (such as `","` or `"\t"`).
>
> It does **not** automatically wrap fields in double quotes or perform RFC 4180 quote escaping for values containing embedded commas, double quotes, or newline characters. If your input values may contain raw delimiter characters requiring RFC 4180 quoting, configure explicit `ReplacementRules` to sanitize fields or delegate CSV quoting to a dedicated RFC 4180 CSV serializer at the transport layer.

---

## 3. Template Details by Domain Category

### Category 1: Financial Markets

#### 1. `fm-trade-record` — Financial Trade Execution Record
- **Category:** `FinancialMarkets`
- **Output Format:** Delimited Pipe (`|`)
- **Business Use Case:** Post-trade equity execution drop copy record used in trade booking, middle-office reconciliation, and clearing settlement pipelines.
- **Key Columns & Rules:**
  - `TradeId` (Property): Execution identifier.
  - `Timestamp` (Property): Timestamp formatted as `yyyy-MM-dd HH:mm:ss`.
  - `Symbol` (Property): Ticker with `CasingTransform.UpperCase`.
  - `Side` (Property): Order side (`BUY`/`SELL`) normalized to uppercase.
  - `Quantity` (Property): Integral share count.
  - `Price` (Property): Formatted with `F2`.
  - `GrossAmount` (Formula): Computed as `${Quantity} * ${Price}` formatted with `F2`.
  - `SettlementDate` (Property): Formatted as `yyyy-MM-dd`.
  - `Counterparty` (Property): Executing broker or counterparty code.
- **Sample Input:**
  ```csharp
  new {
      TradeId = "TRD-88219",
      Timestamp = new DateTime(2026, 11, 15, 14, 30, 0),
      Symbol = "aapl",
      Side = "buy",
      Quantity = 500,
      Price = 185.50m,
      SettlementDate = new DateTime(2026, 11, 17),
      Counterparty = "GOLDMAN_SACHS"
  }
  ```
- **Verified Output:**
  ```text
  TRD-88219|2026-11-15 14:30:00|AAPL|BUY|500|185.50|92750.00|2026-11-17|GOLDMAN_SACHS
  ```

---

#### 2. `fm-order-report` — Order Lifecycle & Execution Audit Report
- **Category:** `FinancialMarkets`
- **Output Format:** Comma-Delimited (Raw CSV, no RFC 4180 auto-escaping)
- **Delimiter Note:** Joins columns with `GlobalSeparator = ","`. Values are emitted raw without automatic double-quote wrapping or RFC 4180 escaping.
- **Business Use Case:** Audit record tracking order status transitions, cumulative execution quantity, and remaining unfilled leaves quantity.
- **Key Columns & Rules:**
  - `OrderId` & `ClientOrderId` (Property): Identifiers.
  - `Status` (Property): Status (`NEW`, `PARTIALLY_FILLED`, `FILLED`, `CANCELLED`).
  - `OrderType` (Property): Execution type (`LIMIT`, `MARKET`).
  - `LimitPrice` (Property): Formatted `F2` with `NullHandling.UseDefault = "MARKET"`.
  - `OrderQty` & `CumQty` (Property): Quantity numbers.
  - `LeavesQty` (Formula): Computed as `${OrderQty} - ${CumQty}`.
- **Sample Input:**
  ```csharp
  new {
      OrderId = "ORD-4401",
      ClOrdId = "CL-90812",
      Status = "PARTIALLY_FILLED",
      OrderType = "LIMIT",
      LimitPrice = 142.75m,
      OrderQty = 1000,
      CumQty = 400
  }
  ```
- **Verified Output:**
  ```text
  ORD-4401,CL-90812,PARTIALLY_FILLED,LIMIT,142.75,1000,400,600
  ```

---

#### 3. `fm-position-record` — Portfolio Position & P&L Snapshot
- **Category:** `FinancialMarkets`
- **Output Format:** Fixed-Width (Exactly 70 characters)
- **Business Use Case:** Risk management and fund accounting position snapshot with automated market valuation and unrealized profit-and-loss calculation.
- **Character Layout:**
  - `Account` (Pos 1–10, Width 10): Right-padded spaces.
  - `Symbol` (Pos 11–18, Width 8): Right-padded spaces.
  - `Position` (Pos 19–26, Width 8): Left-padded spaces.
  - `AvgCost` (Pos 27–36, Width 10): Left-padded spaces, `F2`.
  - `MarketPrice` (Pos 37–46, Width 10): Left-padded spaces, `F2`.
  - `MarketValue` (Formula, Pos 47–58, Width 12): `${Position} * ${MarketPrice}`, `F2`.
  - `UnrealizedPnL` (Formula, Pos 59–70, Width 12): `(${MarketPrice} - ${AvgCost}) * ${Position}`, `F2`.
- **Sample Input:**
  ```csharp
  new {
      Account = "ACC-901",
      Symbol = "MSFT",
      Position = 200,
      AvgCost = 310.00m,
      MarketPrice = 330.50m
  }
  ```
- **Verified Output (70 chars):**
  ```text
  ACC-901   MSFT         200    310.00    330.50    66100.00     4100.00
  ```

---

#### 4. `fm-market-data-snapshot` — Market Data Level 1 Quote Snapshot
- **Category:** `FinancialMarkets`
- **Output Format:** Delimited Tab (TSV)
- **Business Use Case:** High-frequency Level 1 top-of-book market feed calculating bid/ask spreads and mid-point prices.
- **Key Columns & Rules:**
  - `Symbol` (Property)
  - `BidPrice` (Property): Formatted with `F4`.
  - `BidSize` (Property)
  - `AskPrice` (Property): Formatted with `F4`.
  - `AskSize` (Property)
  - `Spread` (Formula): `${AskPrice} - ${BidPrice}` formatted with `F4`.
  - `MidPrice` (Formula): `(${BidPrice} + ${AskPrice}) / 2.0` formatted with `F4`.
- **Sample Input:**
  ```csharp
  new {
      Symbol = "NVDA",
      BidPrice = 124.5000m,
      BidSize = 1500,
      AskPrice = 124.5500m,
      AskSize = 800
  }
  ```
- **Verified Output:**
  ```text
  NVDA	124.5000	1500	124.5500	800	0.0500	124.5250
  ```

---

### Category 2: Banking

#### 5. `bank-statement-flattened` — Bank Statement Line Item Flattening (1:N)
- **Category:** `Banking`
- **Output Format:** Delimited Pipe (`|`) with 1:N Collection Expansion
- **Business Use Case:** Commercial monthly bank account statement exporting parent account identity alongside repeating transaction line items.
- **Collection Expansion Config:**
  - `CollectionPath`: `"Transactions"`
  - `ItemAlias`: `"Txn"`
  - `EmptyBehavior`: `EmitRowWithNulls`
- **Key Columns & Invariance:**
  - `AccountNumber` & `HolderName` (Parent Properties): Maintained invariant across all child records.
  - `TxnDate`, `TxnId`, `Description`, `Amount`, `RunningBalance` (Child Properties via `Txn.*`).
- **Sample Input:**
  ```csharp
  new {
      AccountNo = "ACCT-770019",
      AccountHolder = "Apex Capital LLC",
      Transactions = new[] {
          new { Id = "TX-01", Date = new DateTime(2026, 11, 1), Description = "Incoming Wire", Amount = 50000.00m, Balance = 150000.00m },
          new { Id = "TX-02", Date = new DateTime(2026, 11, 3), Description = "Vendor Payout", Amount = -12500.00m, Balance = 137500.00m }
      }
  }
  ```
- **Verified Output (2 rows):**
  ```text
  ACCT-770019|Apex Capital LLC|2026-11-01|TX-01|Incoming Wire|50000.00|150000.00
  ACCT-770019|Apex Capital LLC|2026-11-03|TX-02|Vendor Payout|-12500.00|137500.00
  ```

---

#### 6. `bank-account-transaction` — Core Banking Daily Ledger Entry
- **Category:** `Banking`
- **Output Format:** Fixed-Width (Exactly 64 characters)
- **Business Use Case:** Daily batch journal posting for core banking general ledger with zero-padded decimal balances and automated net calculation.
- **Character Layout:**
  - `TxnDate` (Pos 1–8, Width 8): `yyyyMMdd`.
  - `Account` (Pos 9–20, Width 12): Right-padded spaces.
  - `Type` (Pos 21–24, Width 4): Uppercase code (`DEBT`/`CRDT`).
  - `Amount` (Pos 25–38, Width 14): Zero-padded (`PaddingChar = '0'`, `F2`).
  - `Fee` (Pos 39–48, Width 10): Zero-padded (`PaddingChar = '0'`, `F2`).
  - `NetImpact` (Formula, Pos 49–64, Width 16): `${Amount} + ${Fee}`, zero-padded `F2`.
- **Sample Input:**
  ```csharp
  new {
      Date = new DateTime(2026, 11, 12),
      AccountId = "CH-8801923",
      Type = "debt",
      Amount = 1450.25m,
      Fee = 15.00m
  }
  ```
- **Verified Output (64 chars):**
  ```text
  20261112CH-8801923  DEBT00000001450.250000015.000000000001465.25
  ```

---

### Category 3: Payments

#### 7. `nacha-ach-entry-detail` — NACHA ACH Entry Detail Record (Record 6)
- **Category:** `Payments`
- **Output Format:** Fixed-Width (Exactly 94 characters)
- **Compliance Notice:** NACHA-inspired fixed-width format (demonstrates fixed-width column alignment, not full Nacha compliance).
- **Business Use Case:** Automated Clearing House (ACH) direct deposit and preauthorized debit entry detail line.
- **NACHA Record 6 Positional Layout:**
  - Pos 1 (1): Record Type Code (`6`)
  - Pos 2–3 (2): Transaction Code (`TxnCode`, e.g. `22` for checking credit)
  - Pos 4–11 (8): Receiving DFI Identification (`RoutingNumber`)
  - Pos 12 (1): Check Digit (`CheckDigit`)
  - Pos 13–29 (17): DFI Account Number (right-padded spaces)
  - Pos 30–39 (10): Amount in Cents (zero-padded 10 digits)
  - Pos 40–54 (15): Individual Identification Number (right-padded spaces)
  - Pos 55–76 (22): Individual Name (right-padded spaces)
  - Pos 77–78 (2): Discretionary Data (spaces)
  - Pos 79 (1): Addenda Record Indicator (`0`)
  - Pos 80–94 (15): Trace Number (zero-padded 15 digits)
- **Sample Input:**
  ```csharp
  new {
      TxnCode = "22",
      RoutingNumber = "12100024",
      CheckDigit = "8",
      AccountNumber = "9988776655",
      AmountInCents = 150000,
      IndividualId = "EMP-00412",
      IndividualName = "Jane Doe",
      TraceNumber = 10293847
  }
  ```
- **Verified Output (94 chars):**
  ```text
  6221210002489988776655       0000150000EMP-00412      Jane Doe                0000000010293847
  ```

---

### Category 4: Financial Messaging

#### 8. `fix-order-single` — FIX 4.4 New Order Single (Tag=Value)
- **Category:** `FinancialMessaging`
- **Output Format:** Delimited Pipe (`|`) with `Tag=` Prefixes
- **Compliance Notice:** FIX-inspired Tag=Value representation (demonstrates custom field prefixing and pipe delimiters, not a full FIX engine).
- **Business Use Case:** FIX protocol message body serialization using Tag=Value formatting for outbound client order entry.
- **Configured Tags via `Formatting.Prefix`:**
  - `8=FIX.4.4` (FixedText)
  - `35=D` (FixedText, MsgType)
  - `49=` (SenderCompID)
  - `56=` (TargetCompID)
  - `34=` (MsgSeqNum)
  - `11=` (ClOrdID)
  - `55=` (Symbol)
  - `54=` (Side)
  - `38=` (OrderQty)
  - `40=` (OrdType)
  - `44=` (Price, `F2`)
- **Sample Input:**
  ```csharp
  new {
      SenderId = "BROKER_A",
      TargetId = "EXCHANGE_B",
      SeqNum = 101,
      ClOrdId = "CL-998877",
      Symbol = "GOOGL",
      Side = "1",
      Quantity = 250,
      OrderType = "2",
      Price = 175.50m
  }
  ```
- **Verified Output:**
  ```text
  8=FIX.4.4|35=D|49=BROKER_A|56=EXCHANGE_B|34=101|11=CL-998877|55=GOOGL|54=1|38=250|40=2|44=175.50
  ```

---

#### 9. `swift-mt940-statement-line` — SWIFT MT940 Tag :61: Statement Line
- **Category:** `FinancialMessaging`
- **Output Format:** Composite Structured Record
- **Compliance Notice:** SWIFT MT940-inspired Tag :61: statement line (demonstrates structured subfield formatting and replacement rules, not a full SWIFT translator).
- **Business Use Case:** Customer bank statement message line item format using European decimal separators (comma replacement) and prefix delimiters.
- **Key Columns & Rules:**
  - `Tag` (FixedText): `:61:`
  - `ValueDate` (Property): `yyMMdd`
  - `EntryDate` (Property): `MMdd`
  - `DebitCredit` (Property): Uppercase `C` or `D`
  - `Amount` (Property): `F2` with `ReplacementRule`: `SourceValue = "."`, `TargetValue = ","`
  - `TxnType` (FixedText): `NTRF`
  - `Reference` (Property): Prefixed with `//`
- **Sample Input:**
  ```csharp
  new {
      ValueDate = new DateTime(2026, 11, 15),
      EntryDate = new DateTime(2026, 11, 15),
      DebitCredit = "c",
      Amount = 18450.75m,
      Reference = "REF987654321"
  }
  ```
- **Verified Output:**
  ```text
  :61:2611151115C18450,75NTRF//REF987654321
  ```

---

### Category 5: Enterprise

#### 10. `enterprise-customer-csv` — Enterprise Customer CRM Master Export
- **Category:** `Enterprise`
- **Output Format:** Comma-Delimited (Raw CSV, no RFC 4180 auto-escaping)
- **Delimiter Note:** Joins columns with `GlobalSeparator = ","`. Values are emitted raw without automatic double-quote wrapping or RFC 4180 escaping.
- **Business Use Case:** Master customer CRM export with conditional tier assignment based on enterprise spending thresholds.
- **Key Columns & Rules:**
  - `CustomerId` & `CompanyName` (Property)
  - `Country` (Property): Uppercase ISO code
  - `AnnualSpend` (Property): Formatted `F2`
  - `Tier` (Conditional): `${AnnualSpend} >= 100000` evaluates to `"PLATINUM"`, otherwise `"STANDARD"`
  - `ContactEmail` (Property): Lowercase casing transform
- **Sample Input:**
  ```csharp
  new {
      Id = "CUST-104",
      Name = "Global Logistics Corp",
      Country = "usa",
      AnnualSpend = 245000.00m,
      Email = "Operations@GlobalLogistics.com"
  }
  ```
- **Verified Output:**
  ```text
  CUST-104,Global Logistics Corp,USA,245000.00,PLATINUM,operations@globallogistics.com
  ```

---

#### 11. `enterprise-product-tsv` — Enterprise Product Catalog Feed
- **Category:** `Enterprise`
- **Output Format:** Delimited Tab (TSV)
- **Business Use Case:** Warehouse catalog synchronization feed with dynamic stock availability and promotional discount flags.
- **Key Columns & Rules:**
  - `SKU` & `Title` (Property)
  - `InventoryCount` (Property): Integer count
  - `UnitPrice` (Property): Formatted `F2`
  - `Status` (Conditional): `${InventoryCount} <= 0` evaluates to `"OUT_OF_STOCK"`, otherwise `"IN_STOCK"`
  - `DiscountEligible` (Conditional): `${UnitPrice} > 50` evaluates to `"YES"`, otherwise `"NO"`
- **Sample Input:**
  ```csharp
  new {
      Sku = "PROD-WIDGET-01",
      Title = "Industrial Torque Wrench",
      Inventory = 15,
      Price = 79.99m
  }
  ```
- **Verified Output:**
  ```text
  PROD-WIDGET-01	Industrial Torque Wrench	15	79.99	IN_STOCK	YES
  ```

---

#### 12. `enterprise-payroll-fixedwidth` — Mainframe HR Payroll Export
- **Category:** `Enterprise`
- **Output Format:** Fixed-Width (Exactly 60 characters)
- **Business Use Case:** Legacy mainframe HR payroll export record with strict character boundaries, two-sided space trimming, and zero-padded compensation.
- **Character Layout:**
  - `EmployeeId` (Pos 1–8, Width 8): Right-padded spaces
  - `FullName` (Pos 9–30, Width 22): Trimmed both sides, right-padded spaces
  - `DeptCode` (Pos 31–36, Width 6): Right-padded spaces
  - `BaseSalary` (Pos 37–48, Width 12): Zero-padded (`PaddingChar = '0'`, `F2`)
  - `Bonus` (Pos 49–60, Width 12): Zero-padded (`PaddingChar = '0'`, `F2`)
- **Sample Input:**
  ```csharp
  new {
      EmpId = "EMP-092",
      Name = "Sarah Connor",
      Dept = "ENG",
      BaseSalary = 125000.00m,
      Bonus = 15000.50m
  }
  ```
- **Verified Output (60 chars):**
  ```text
  EMP-092 Sarah Connor          ENG   000125000.00000015000.50
  ```

---

### Category 6: Data Exchange (EDI)

#### 13. `edi-segment-x12-850-po` — EDI X12 850 PO1 Purchase Order Segment
- **Category:** `DataExchange`
- **Output Format:** Delimited Asterisk (`*`) with Tilde (`~`) Segment Terminator Suffix
- **Compliance Notice:** EDI X12-inspired PO1 segment (demonstrates custom segment terminator and asterisk delimiters, not a full EDI translation engine).
- **Business Use Case:** Electronic purchase order line item segment representing line item number, quantity, unit of measure, price, and part number.
- **Key Columns & Rules:**
  - `SegmentTag` (FixedText): `PO1`
  - `LineNumber` (Property): Numeric line
  - `Quantity` (Property): Quantity ordered
  - `UOM` (Property): Uppercase Unit of Measure (`EA`)
  - `UnitPrice` (Property): Formatted `F2`
  - `PriceBasis` (FixedText): `PE`
  - `ProductQualifier` (FixedText): `VP`
  - `VendorPartNumber` (Property): Product code with `Formatting.Suffix = "~"` as the EDI segment terminator
- **Sample Input:**
  ```csharp
  new {
      LineNumber = 1,
      Quantity = 100,
      UOM = "ea",
      UnitPrice = 12.50m,
      PartNumber = "PART-9988"
  }
  ```
- **Verified Output:**
  ```text
  PO1*1*100*EA*12.50*PE*VP*PART-9988~
  ```

---

## 4. Usage Instructions

### 1. In C# Applications (Programmatic API)

```csharp
using ColumnWeaver.NET;
using ColumnWeaver.NET.Templates;

// Retrieve any template from the gallery by ID
var template = IndustryTemplateGallery.GetTemplate("fm-trade-record");

// Create client directly from template configuration
var client = ColumnWeaverClient.Create(template.Configuration);

// Format input data
string record = client.Parse(myTradeObject);
```

### 2. In CLI Batch Workflows

Every template is available as a standalone JSON file in the `templates/` folder and can be executed with the `columnweaver` CLI:

```bash
# Execute trade record template with JSON input
columnweaver parse --config templates/financial-markets/fm-trade-record.json --input input/trades.json --output trades.pipe

# Execute NACHA fixed-width entry detail
columnweaver parse --config templates/payments/nacha-ach-entry-detail.json --input input/ach.json --output nacha.txt
```

### 3. In ASP.NET Core Controllers

Register templates or use configurations directly with `ColumnWeaverResult`:

```csharp
[HttpGet("export/trades")]
public IActionResult GetTrades()
{
    var template = IndustryTemplateGallery.GetTemplate("fm-trade-record");
    return new ColumnWeaverResult(tradesList, template.Configuration);
}
```

### 4. In Unit Tests with `ColumnWeaverAssert`

```csharp
[Fact]
public void VerifyTradeRecordMatchesIndustryTemplate()
{
    var template = IndustryTemplateGallery.GetTemplate("fm-trade-record");
    var client = ColumnWeaverClient.Create(template.Configuration);

    string actual = client.Parse(sampleTrade);
    ColumnWeaverAssert.OutputEquals((string)template.ExpectedOutput, actual);
}
```
