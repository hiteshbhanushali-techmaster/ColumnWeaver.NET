# ColumnWeaver.NET — Industry Template Gallery Feature Guide

The **Industry Template Gallery** provides curated, executable industry templates for common financial, banking, enterprise, and data-exchange formatting workflows.

---

## Overview

The gallery includes 13 curated, executable industry templates spanning six core domains:

1. **Financial Markets:** Trade records, comma-delimited order audit reports, position & P&L snapshots, market data quotes.
2. **Banking:** 1:N flattened bank statements and 64-character daily ledger postings.
3. **Payments:** NACHA-inspired Record Type 6 entry detail (94-character fixed-width).
4. **Financial Messaging:** FIX-inspired Tag=Value order and SWIFT MT940-inspired Tag :61: statement line.
5. **Enterprise:** Raw comma-delimited CRM customer export, warehouse catalog TSV, and mainframe payroll fixed-width (60-character).
6. **Data Exchange:** EDI X12-inspired 850 PO1 purchase order segment with custom segment terminator.

> [!NOTE]
> **Standards & CSV Scope:** Standards-inspired templates (NACHA, FIX, SWIFT, EDI) illustrate structural formatting rules rather than full protocol engines. Comma-delimited templates emit raw comma-separated strings via `GlobalSeparator = ","` and do not implement automatic RFC 4180 quote wrapping or escaping.

---

## Full Catalog & Specifications

For full template specifications, column breakdown, sample data, and verified outputs, see:

👉 [**Industry Template Gallery Reference**](../templates/index.md)

---

## Programmatic C# API

The `ColumnWeaver.NET.Templates` namespace provides instant access to the gallery:

```csharp
using ColumnWeaver.NET;
using ColumnWeaver.NET.Templates;

// Retrieve all templates
IReadOnlyList<IndustryTemplate> all = IndustryTemplateGallery.GetAllTemplates();

// Retrieve by domain category
IReadOnlyList<IndustryTemplate> finTemplates = 
    IndustryTemplateGallery.GetByCategory(TemplateCategory.FinancialMarkets);

// Retrieve by unique identifier
IndustryTemplate nachaTemplate = 
    IndustryTemplateGallery.GetTemplate("nacha-ach-entry-detail");

// Create client and parse data
var client = ColumnWeaverClient.Create(nachaTemplate.Configuration);
string record = client.Parse(directDepositData);
```

---

## Standalone JSON Schemas

All 13 templates are exported as JSON configurations in the [`templates/`](file:///d:/Hitesh/Code%20backups/ColumnWeaver.Net/Stable/templates) folder:

- `templates/financial-markets/`
- `templates/banking/`
- `templates/payments/`
- `templates/financial-messaging/`
- `templates/enterprise/`
- `templates/data-exchange/`
