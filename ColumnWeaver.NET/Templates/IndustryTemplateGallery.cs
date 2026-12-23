using System;
using System.Collections.Generic;
using System.Linq;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Enums;
using ColumnWeaver.NET.Core.Models;
using ColumnWeaver.NET.Core.ParserConfiguration;

namespace ColumnWeaver.NET.Templates
{
    /// <summary>
    /// Categorises the industry domains supported by the template gallery.
    /// </summary>
    public enum TemplateCategory
    {
        /// <summary>Capital markets, trade executions, order audits, and market quotes.</summary>
        FinancialMarkets,

        /// <summary>Retail and corporate banking, account statements, and journal ledgers.</summary>
        Banking,

        /// <summary>Payment processing feeds, including NACHA-inspired ACH direct deposit records.</summary>
        Payments,

        /// <summary>Financial messaging protocols, including FIX Tag=Value and SWIFT MT940 statement lines.</summary>
        FinancialMessaging,

        /// <summary>Enterprise ERP/CRM integrations using CSV, TSV, and fixed-width payroll formats.</summary>
        Enterprise,

        /// <summary>B2B electronic data interchange formats, including EDI X12 purchase order segments.</summary>
        DataExchange
    }

    /// <summary>
    /// Represents a curated, executable industry template with verified schema, input, and expected output.
    /// </summary>
    public sealed class IndustryTemplate
    {
        /// <summary>Gets the unique machine identifier of this template (e.g. "fm-trade-record").</summary>
        public string Id { get; }

        /// <summary>Gets the human-readable display name of the template.</summary>
        public string Name { get; }

        /// <summary>Gets the industry domain category.</summary>
        public TemplateCategory Category { get; }

        /// <summary>Gets the technical output format (e.g. "Delimited Pipe", "Fixed-Width (70 chars)").</summary>
        public string OutputFormat { get; }

        /// <summary>Gets the business use-case explanation.</summary>
        public string Description { get; }

        /// <summary>Gets the compliance disclaimer for standards-inspired templates, or null if standard.</summary>
        public string? ComplianceDisclaimer { get; }

        /// <summary>Gets the ColumnWeaver parser configuration.</summary>
        public ParserConfiguration Configuration { get; }

        /// <summary>Gets the representative sample input object for verification.</summary>
        public object SampleInput { get; }

        /// <summary>Gets the exact expected output string or formatted rows.</summary>
        public object ExpectedOutput { get; }

        /// <summary>Initializes a new instance of <see cref="IndustryTemplate"/>.</summary>
        public IndustryTemplate(
            string id,
            string name,
            TemplateCategory category,
            string outputFormat,
            string description,
            string? complianceDisclaimer,
            ParserConfiguration configuration,
            object sampleInput,
            object expectedOutput)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Category = category;
            OutputFormat = outputFormat ?? throw new ArgumentNullException(nameof(outputFormat));
            Description = description ?? throw new ArgumentNullException(nameof(description));
            ComplianceDisclaimer = complianceDisclaimer;
            Configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            SampleInput = sampleInput ?? throw new ArgumentNullException(nameof(sampleInput));
            ExpectedOutput = expectedOutput ?? throw new ArgumentNullException(nameof(expectedOutput));
        }
    }

    /// <summary>
    /// Provides access to the curated ColumnWeaver.NET Industry Template Gallery.
    /// Contains 13 verified, executable industry templates across financial markets, banking, payments,
    /// messaging, enterprise data, and EDI.
    /// </summary>
    public static class IndustryTemplateGallery
    {
        private static readonly Lazy<IReadOnlyList<IndustryTemplate>> _templates =
            new Lazy<IReadOnlyList<IndustryTemplate>>(BuildTemplates);

        /// <summary>
        /// Retrieves all 13 curated industry templates in the gallery.
        /// </summary>
        public static IReadOnlyList<IndustryTemplate> GetAllTemplates() => _templates.Value;

        /// <summary>
        /// Retrieves a specific template by its unique identifier (e.g. "fm-trade-record").
        /// </summary>
        /// <exception cref="KeyNotFoundException">Thrown if the template ID is not recognized.</exception>
        public static IndustryTemplate GetTemplate(string id)
        {
            if (id == null) throw new ArgumentNullException(nameof(id));
            var template = _templates.Value.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.OrdinalIgnoreCase));
            if (template == null)
            {
                throw new KeyNotFoundException($"Template with ID '{id}' was not found in the Industry Template Gallery.");
            }
            return template;
        }

        /// <summary>
        /// Retrieves all templates belonging to the specified industry domain category.
        /// </summary>
        public static IReadOnlyList<IndustryTemplate> GetByCategory(TemplateCategory category)
        {
            return _templates.Value.Where(t => t.Category == category).ToList();
        }

        private static IReadOnlyList<IndustryTemplate> BuildTemplates()
        {
            var list = new List<IndustryTemplate>
            {
                // ── 1. Financial Markets ───────────────────────────────────────
                CreateTradeRecordTemplate(),
                CreateOrderReportTemplate(),
                CreatePositionRecordTemplate(),
                CreateMarketDataSnapshotTemplate(),

                // ── 2. Banking ────────────────────────────────────────────────
                CreateBankStatementTemplate(),
                CreateBankAccountTransactionTemplate(),

                // ── 3. Payments ───────────────────────────────────────────────
                CreateNachaAchEntryDetailTemplate(),

                // ── 4. Financial Messaging ────────────────────────────────────
                CreateFixOrderSingleTemplate(),
                CreateSwiftMt940StatementLineTemplate(),

                // ── 5. Enterprise ─────────────────────────────────────────────
                CreateEnterpriseCustomerCsvTemplate(),
                CreateEnterpriseProductTsvTemplate(),
                CreateEnterprisePayrollFixedTemplate(),

                // ── 6. Data Exchange (EDI) ────────────────────────────────────
                CreateEdiX12Po1SegmentTemplate()
            };

            return list.AsReadOnly();
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 1: Financial Markets
        // ══════════════════════════════════════════════════════════════════════

        private static IndustryTemplate CreateTradeRecordTemplate()
        {
            var config = new ParserConfiguration
            {
                Name = "FinancialTradeRecord",
                GlobalSeparator = "|",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "TradeId", PropertyPath = "TradeId", Order = 1 },
                    new PropertyColumn { Name = "Timestamp", PropertyPath = "Timestamp", Order = 2, Formatting = { FormatString = "yyyy-MM-dd HH:mm:ss" } },
                    new PropertyColumn { Name = "Symbol", PropertyPath = "Symbol", Order = 3, Formatting = { CasingTransform = CasingTransform.UpperCase } },
                    new PropertyColumn { Name = "Side", PropertyPath = "Side", Order = 4, Formatting = { CasingTransform = CasingTransform.UpperCase } },
                    new PropertyColumn { Name = "Quantity", PropertyPath = "Quantity", Order = 5 },
                    new PropertyColumn { Name = "Price", PropertyPath = "Price", Order = 6, Formatting = { FormatString = "F2" } },
                    new FormulaColumn  { Name = "GrossAmount", Expression = "${Quantity} * ${Price}", Order = 7, Formatting = { FormatString = "F2" } },
                    new PropertyColumn { Name = "SettlementDate", PropertyPath = "SettlementDate", Order = 8, Formatting = { FormatString = "yyyy-MM-dd" } },
                    new PropertyColumn { Name = "Counterparty", PropertyPath = "Counterparty", Order = 9 }
                }
            };

            var sample = new
            {
                TradeId = "TRD-88219",
                Timestamp = new DateTime(2026, 11, 15, 14, 30, 0),
                Symbol = "aapl",
                Side = "buy",
                Quantity = 500,
                Price = 185.50m,
                SettlementDate = new DateTime(2026, 11, 17),
                Counterparty = "GOLDMAN_SACHS"
            };

            string expected = "TRD-88219|2026-11-15 14:30:00|AAPL|BUY|500|185.50|92750.00|2026-11-17|GOLDMAN_SACHS";

            return new IndustryTemplate(
                "fm-trade-record",
                "Financial Trade Execution Record",
                TemplateCategory.FinancialMarkets,
                "Delimited Pipe (|)",
                "Standard post-trade equity execution drop copy record used in trade booking, reconciliation, and settlement pipelines.",
                null,
                config,
                sample,
                expected);
        }

        private static IndustryTemplate CreateOrderReportTemplate()
        {
            var config = new ParserConfiguration
            {
                Name = "OrderLifecycleReport",
                GlobalSeparator = ",",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId", Order = 1 },
                    new PropertyColumn { Name = "ClientOrderId", PropertyPath = "ClOrdId", Order = 2 },
                    new PropertyColumn { Name = "Status", PropertyPath = "Status", Order = 3 },
                    new PropertyColumn { Name = "OrderType", PropertyPath = "OrderType", Order = 4 },
                    new PropertyColumn { Name = "LimitPrice", PropertyPath = "LimitPrice", Order = 5, Formatting = { FormatString = "F2" }, NullHandling = { Strategy = NullHandlingStrategy.UseDefault, DefaultValue = "MARKET" } },
                    new PropertyColumn { Name = "OrderQty", PropertyPath = "OrderQty", Order = 6 },
                    new PropertyColumn { Name = "CumQty", PropertyPath = "CumQty", Order = 7 },
                    new FormulaColumn  { Name = "LeavesQty", Expression = "${OrderQty} - ${CumQty}", Order = 8 }
                }
            };

            var sample = new
            {
                OrderId = "ORD-4401",
                ClOrdId = "CL-90812",
                Status = "PARTIALLY_FILLED",
                OrderType = "LIMIT",
                LimitPrice = 142.75m,
                OrderQty = 1000,
                CumQty = 400
            };

            string expected = "ORD-4401,CL-90812,PARTIALLY_FILLED,LIMIT,142.75,1000,400,600";

            return new IndustryTemplate(
                "fm-order-report",
                "Order Lifecycle & Execution Audit Report",
                TemplateCategory.FinancialMarkets,
                "Comma-Delimited (Raw CSV, no RFC 4180 auto-escaping)",
                "Order status and execution lifecycle report tracking order fills, cumulative quantity, and remaining leaves quantity.",
                null,
                config,
                sample,
                expected);
        }

        private static IndustryTemplate CreatePositionRecordTemplate()
        {
            var config = new ParserConfiguration
            {
                Name = "PortfolioPositionSnapshot",
                GlobalSeparator = "",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Account", PropertyPath = "Account", Order = 1, Formatting = { PaddedWidth = 10, PaddingAlignment = PaddingAlignment.Right } },
                    new PropertyColumn { Name = "Symbol", PropertyPath = "Symbol", Order = 2, Formatting = { PaddedWidth = 8, PaddingAlignment = PaddingAlignment.Right } },
                    new PropertyColumn { Name = "Position", PropertyPath = "Position", Order = 3, Formatting = { PaddedWidth = 8, PaddingAlignment = PaddingAlignment.Left } },
                    new PropertyColumn { Name = "AvgCost", PropertyPath = "AvgCost", Order = 4, Formatting = { PaddedWidth = 10, PaddingAlignment = PaddingAlignment.Left, FormatString = "F2" } },
                    new PropertyColumn { Name = "MarketPrice", PropertyPath = "MarketPrice", Order = 5, Formatting = { PaddedWidth = 10, PaddingAlignment = PaddingAlignment.Left, FormatString = "F2" } },
                    new FormulaColumn  { Name = "MarketValue", Expression = "${Position} * ${MarketPrice}", Order = 6, Formatting = { PaddedWidth = 12, PaddingAlignment = PaddingAlignment.Left, FormatString = "F2" } },
                    new FormulaColumn  { Name = "UnrealizedPnL", Expression = "(${MarketPrice} - ${AvgCost}) * ${Position}", Order = 7, Formatting = { PaddedWidth = 12, PaddingAlignment = PaddingAlignment.Left, FormatString = "F2" } }
                }
            };

            var sample = new
            {
                Account = "ACC-901",
                Symbol = "MSFT",
                Position = 200,
                AvgCost = 310.00m,
                MarketPrice = 330.50m
            };

            string expected = "ACC-901   MSFT         200    310.00    330.50    66100.00     4100.00";

            return new IndustryTemplate(
                "fm-position-record",
                "Portfolio Position & P&L Snapshot",
                TemplateCategory.FinancialMarkets,
                "Fixed-Width (70 chars)",
                "Risk and accounting portfolio position snapshot with automated market value and unrealized profit-and-loss calculation.",
                null,
                config,
                sample,
                expected);
        }

        private static IndustryTemplate CreateMarketDataSnapshotTemplate()
        {
            var config = new ParserConfiguration
            {
                Name = "MarketDataQuoteSnapshot",
                GlobalSeparator = "\t",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Symbol", PropertyPath = "Symbol", Order = 1 },
                    new PropertyColumn { Name = "BidPrice", PropertyPath = "BidPrice", Order = 2, Formatting = { FormatString = "F4" } },
                    new PropertyColumn { Name = "BidSize", PropertyPath = "BidSize", Order = 3 },
                    new PropertyColumn { Name = "AskPrice", PropertyPath = "AskPrice", Order = 4, Formatting = { FormatString = "F4" } },
                    new PropertyColumn { Name = "AskSize", PropertyPath = "AskSize", Order = 5 },
                    new FormulaColumn  { Name = "Spread", Expression = "${AskPrice} - ${BidPrice}", Order = 6, Formatting = { FormatString = "F4" } },
                    new FormulaColumn  { Name = "MidPrice", Expression = "(${BidPrice} + ${AskPrice}) / 2.0", Order = 7, Formatting = { FormatString = "F4" } }
                }
            };

            var sample = new
            {
                Symbol = "NVDA",
                BidPrice = 124.5000m,
                BidSize = 1500,
                AskPrice = 124.5500m,
                AskSize = 800
            };

            string expected = "NVDA\t124.5000\t1500\t124.5500\t800\t0.0500\t124.5250";

            return new IndustryTemplate(
                "fm-market-data-snapshot",
                "Market Data Level 1 Quote Snapshot",
                TemplateCategory.FinancialMarkets,
                "Delimited Tab (TSV)",
                "Top-of-book market quote feed capturing bids, asks, and calculated spread and mid-point prices.",
                null,
                config,
                sample,
                expected);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 2: Banking
        // ══════════════════════════════════════════════════════════════════════

        private static IndustryTemplate CreateBankStatementTemplate()
        {
            var config = new ParserConfiguration
            {
                Name = "BankStatementFlattened",
                GlobalSeparator = "|",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "Transactions",
                    ItemAlias = "Txn",
                    EmptyBehavior = EmptyCollectionBehavior.EmitRowWithNulls
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "AccountNumber", PropertyPath = "AccountNo", Order = 1 },
                    new PropertyColumn { Name = "HolderName", PropertyPath = "AccountHolder", Order = 2 },
                    new PropertyColumn { Name = "TxnDate", PropertyPath = "Txn.Date", Order = 3, Formatting = { FormatString = "yyyy-MM-dd" } },
                    new PropertyColumn { Name = "TxnId", PropertyPath = "Txn.Id", Order = 4 },
                    new PropertyColumn { Name = "Description", PropertyPath = "Txn.Description", Order = 5 },
                    new PropertyColumn { Name = "Amount", PropertyPath = "Txn.Amount", Order = 6, Formatting = { FormatString = "F2" } },
                    new PropertyColumn { Name = "RunningBalance", PropertyPath = "Txn.Balance", Order = 7, Formatting = { FormatString = "F2" } }
                }
            };

            var sample = new
            {
                AccountNo = "ACCT-770019",
                AccountHolder = "Apex Capital LLC",
                Transactions = new[]
                {
                    new { Id = "TX-01", Date = new DateTime(2026, 11, 1), Description = "Incoming Wire", Amount = 50000.00m, Balance = 150000.00m },
                    new { Id = "TX-02", Date = new DateTime(2026, 11, 3), Description = "Vendor Payout", Amount = -12500.00m, Balance = 137500.00m }
                }
            };

            var expected = new List<string>
            {
                "ACCT-770019|Apex Capital LLC|2026-11-01|TX-01|Incoming Wire|50000.00|150000.00",
                "ACCT-770019|Apex Capital LLC|2026-11-03|TX-02|Vendor Payout|-12500.00|137500.00"
            };

            return new IndustryTemplate(
                "bank-statement-flattened",
                "Bank Statement Line Item Flattening (1:N)",
                TemplateCategory.Banking,
                "Delimited Pipe (|) with 1:N Collection Flattening",
                "Multi-row monthly account statement expanding transaction lists with preserved parent account details.",
                null,
                config,
                sample,
                expected);
        }

        private static IndustryTemplate CreateBankAccountTransactionTemplate()
        {
            var config = new ParserConfiguration
            {
                Name = "BankDailyJournalEntry",
                GlobalSeparator = "",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "TxnDate", PropertyPath = "Date", Order = 1, Formatting = { PaddedWidth = 8, FormatString = "yyyyMMdd" } },
                    new PropertyColumn { Name = "Account", PropertyPath = "AccountId", Order = 2, Formatting = { PaddedWidth = 12, PaddingAlignment = PaddingAlignment.Right } },
                    new PropertyColumn { Name = "Type", PropertyPath = "Type", Order = 3, Formatting = { PaddedWidth = 4, PaddingAlignment = PaddingAlignment.Right, CasingTransform = CasingTransform.UpperCase } },
                    new PropertyColumn { Name = "Amount", PropertyPath = "Amount", Order = 4, Formatting = { PaddedWidth = 14, PaddingAlignment = PaddingAlignment.Left, PaddingChar = '0', FormatString = "F2" } },
                    new PropertyColumn { Name = "Fee", PropertyPath = "Fee", Order = 5, Formatting = { PaddedWidth = 10, PaddingAlignment = PaddingAlignment.Left, PaddingChar = '0', FormatString = "F2" } },
                    new FormulaColumn  { Name = "NetImpact", Expression = "${Amount} + ${Fee}", Order = 6, Formatting = { PaddedWidth = 16, PaddingAlignment = PaddingAlignment.Left, PaddingChar = '0', FormatString = "F2" } }
                }
            };

            var sample = new
            {
                Date = new DateTime(2026, 11, 12),
                AccountId = "CH-8801923",
                Type = "debt",
                Amount = 1450.25m,
                Fee = 15.00m
            };

            string expected = "20261112CH-8801923  DEBT00000001450.250000015.000000000001465.25";

            return new IndustryTemplate(
                "bank-account-transaction",
                "Core Banking Daily Ledger Entry",
                TemplateCategory.Banking,
                "Fixed-Width (64 chars)",
                "Fixed-width daily ledger posting entry with zero-padded decimal balances and automated net debit/credit calculation.",
                null,
                config,
                sample,
                expected);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 3: Payments
        // ══════════════════════════════════════════════════════════════════════

        private static IndustryTemplate CreateNachaAchEntryDetailTemplate()
        {
            var config = new ParserConfiguration
            {
                Name = "NachaAchEntryDetail",
                GlobalSeparator = "",
                Columns = new List<ColumnDefinition>
                {
                    new FixedTextColumn { Name = "RecordTypeCode", Text = "6", Order = 1, Formatting = { PaddedWidth = 1 } },
                    new PropertyColumn  { Name = "TransactionCode", PropertyPath = "TxnCode", Order = 2, Formatting = { PaddedWidth = 2 } },
                    new PropertyColumn  { Name = "ReceivingDFI", PropertyPath = "RoutingNumber", Order = 3, Formatting = { PaddedWidth = 8 } },
                    new PropertyColumn  { Name = "CheckDigit", PropertyPath = "CheckDigit", Order = 4, Formatting = { PaddedWidth = 1 } },
                    new PropertyColumn  { Name = "DFIAccountNumber", PropertyPath = "AccountNumber", Order = 5, Formatting = { PaddedWidth = 17, PaddingAlignment = PaddingAlignment.Right } },
                    new PropertyColumn  { Name = "Amount", PropertyPath = "AmountInCents", Order = 6, Formatting = { PaddedWidth = 10, PaddingAlignment = PaddingAlignment.Left, PaddingChar = '0' } },
                    new PropertyColumn  { Name = "IndividualId", PropertyPath = "IndividualId", Order = 7, Formatting = { PaddedWidth = 15, PaddingAlignment = PaddingAlignment.Right } },
                    new PropertyColumn  { Name = "IndividualName", PropertyPath = "IndividualName", Order = 8, Formatting = { PaddedWidth = 22, PaddingAlignment = PaddingAlignment.Right } },
                    new FixedTextColumn { Name = "DiscretionaryData", Text = "  ", Order = 9, Formatting = { PaddedWidth = 2 } },
                    new FixedTextColumn { Name = "AddendaIndicator", Text = "0", Order = 10, Formatting = { PaddedWidth = 1 } },
                    new PropertyColumn  { Name = "TraceNumber", PropertyPath = "TraceNumber", Order = 11, Formatting = { PaddedWidth = 15, PaddingAlignment = PaddingAlignment.Left, PaddingChar = '0' } }
                }
            };

            var sample = new
            {
                TxnCode = "22",
                RoutingNumber = "12100024",
                CheckDigit = "8",
                AccountNumber = "9988776655",
                AmountInCents = 150000,
                IndividualId = "EMP-00412",
                IndividualName = "Jane Doe",
                TraceNumber = 10293847
            };

            string expected = "6221210002489988776655       0000150000EMP-00412      Jane Doe                0000000010293847";

            return new IndustryTemplate(
                "nacha-ach-entry-detail",
                "NACHA ACH Entry Detail Record (Record 6)",
                TemplateCategory.Payments,
                "Fixed-Width (94 chars)",
                "NACHA-inspired Record Type 6 entry detail line for automated clearing house direct deposits and vendor debits.",
                "NACHA-inspired fixed-width format (demonstrates fixed-width column alignment, not full Nacha compliance).",
                config,
                sample,
                expected);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 4: Financial Messaging
        // ══════════════════════════════════════════════════════════════════════

        private static IndustryTemplate CreateFixOrderSingleTemplate()
        {
            var config = new ParserConfiguration
            {
                Name = "FixNewOrderSingle",
                GlobalSeparator = "|",
                Columns = new List<ColumnDefinition>
                {
                    new FixedTextColumn { Name = "BeginString", Text = "8=FIX.4.4", Order = 1 },
                    new FixedTextColumn { Name = "MsgType", Text = "35=D", Order = 2 },
                    new PropertyColumn  { Name = "SenderCompID", PropertyPath = "SenderId", Order = 3, Formatting = { Prefix = "49=" } },
                    new PropertyColumn  { Name = "TargetCompID", PropertyPath = "TargetId", Order = 4, Formatting = { Prefix = "56=" } },
                    new PropertyColumn  { Name = "MsgSeqNum", PropertyPath = "SeqNum", Order = 5, Formatting = { Prefix = "34=" } },
                    new PropertyColumn  { Name = "ClOrdID", PropertyPath = "ClOrdId", Order = 6, Formatting = { Prefix = "11=" } },
                    new PropertyColumn  { Name = "Symbol", PropertyPath = "Symbol", Order = 7, Formatting = { Prefix = "55=" } },
                    new PropertyColumn  { Name = "Side", PropertyPath = "Side", Order = 8, Formatting = { Prefix = "54=" } },
                    new PropertyColumn  { Name = "OrderQty", PropertyPath = "Quantity", Order = 9, Formatting = { Prefix = "38=" } },
                    new PropertyColumn  { Name = "OrdType", PropertyPath = "OrderType", Order = 10, Formatting = { Prefix = "40=" } },
                    new PropertyColumn  { Name = "Price", PropertyPath = "Price", Order = 11, Formatting = { Prefix = "44=", FormatString = "F2" } }
                }
            };

            var sample = new
            {
                SenderId = "BROKER_A",
                TargetId = "EXCHANGE_B",
                SeqNum = 101,
                ClOrdId = "CL-998877",
                Symbol = "GOOGL",
                Side = "1",
                Quantity = 250,
                OrderType = "2",
                Price = 175.50m
            };

            string expected = "8=FIX.4.4|35=D|49=BROKER_A|56=EXCHANGE_B|34=101|11=CL-998877|55=GOOGL|54=1|38=250|40=2|44=175.50";

            return new IndustryTemplate(
                "fix-order-single",
                "FIX 4.4 New Order Single (Tag=Value)",
                TemplateCategory.FinancialMessaging,
                "Delimited Pipe (|) with Tag=Value Prefixes",
                "Financial Information eXchange (FIX) Tag=Value message representation for institutional order routing.",
                "FIX-inspired Tag=Value representation (demonstrates custom field prefixing and pipe delimiters, not a full FIX engine).",
                config,
                sample,
                expected);
        }

        private static IndustryTemplate CreateSwiftMt940StatementLineTemplate()
        {
            var config = new ParserConfiguration
            {
                Name = "SwiftMt940Tag61StatementLine",
                GlobalSeparator = "",
                Columns = new List<ColumnDefinition>
                {
                    new FixedTextColumn { Name = "Tag", Text = ":61:", Order = 1 },
                    new PropertyColumn  { Name = "ValueDate", PropertyPath = "ValueDate", Order = 2, Formatting = { FormatString = "yyMMdd" } },
                    new PropertyColumn  { Name = "EntryDate", PropertyPath = "EntryDate", Order = 3, Formatting = { FormatString = "MMdd" } },
                    new PropertyColumn  { Name = "DebitCredit", PropertyPath = "DebitCredit", Order = 4, Formatting = { CasingTransform = CasingTransform.UpperCase } },
                    new PropertyColumn  { Name = "Amount", PropertyPath = "Amount", Order = 5, Formatting = { FormatString = "F2" }, ReplacementRules = { new ReplacementRule { SourceValue = ".", TargetValue = "," } } },
                    new FixedTextColumn { Name = "TxnType", Text = "NTRF", Order = 6 },
                    new PropertyColumn  { Name = "Reference", PropertyPath = "Reference", Order = 7, Formatting = { Prefix = "//" } }
                }
            };

            var sample = new
            {
                ValueDate = new DateTime(2026, 11, 15),
                EntryDate = new DateTime(2026, 11, 15),
                DebitCredit = "c",
                Amount = 18450.75m,
                Reference = "REF987654321"
            };

            string expected = ":61:2611151115C18450,75NTRF//REF987654321";

            return new IndustryTemplate(
                "swift-mt940-statement-line",
                "SWIFT MT940 Tag :61: Statement Line",
                TemplateCategory.FinancialMessaging,
                "Composite Structured Record",
                "SWIFT MT940 Customer Statement message line item formatting with European comma decimals and tag prefixing.",
                "SWIFT MT940-inspired Tag :61: statement line (demonstrates structured subfield formatting and replacement rules, not a full SWIFT translator).",
                config,
                sample,
                expected);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 5: Enterprise
        // ══════════════════════════════════════════════════════════════════════

        private static IndustryTemplate CreateEnterpriseCustomerCsvTemplate()
        {
            var config = new ParserConfiguration
            {
                Name = "EnterpriseCustomerCsv",
                GlobalSeparator = ",",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "CustomerId", PropertyPath = "Id", Order = 1 },
                    new PropertyColumn { Name = "CompanyName", PropertyPath = "Name", Order = 2 },
                    new PropertyColumn { Name = "Country", PropertyPath = "Country", Order = 3, Formatting = { CasingTransform = CasingTransform.UpperCase } },
                    new PropertyColumn { Name = "AnnualSpend", PropertyPath = "AnnualSpend", Order = 4, Formatting = { FormatString = "F2" } },
                    new ConditionalColumn { Name = "Tier", ConditionExpression = "${AnnualSpend} >= 100000", TrueValue = "PLATINUM", FalseValue = "STANDARD", Order = 5 },
                    new PropertyColumn { Name = "ContactEmail", PropertyPath = "Email", Order = 6, Formatting = { CasingTransform = CasingTransform.LowerCase } }
                }
            };

            var sample = new
            {
                Id = "CUST-104",
                Name = "Global Logistics Corp",
                Country = "usa",
                AnnualSpend = 245000.00m,
                Email = "Operations@GlobalLogistics.com"
            };

            string expected = "CUST-104,Global Logistics Corp,USA,245000.00,PLATINUM,operations@globallogistics.com";

            return new IndustryTemplate(
                "enterprise-customer-csv",
                "Enterprise Customer CRM Export",
                TemplateCategory.Enterprise,
                "Comma-Delimited (Raw CSV, no RFC 4180 auto-escaping)",
                "Standard CRM customer master data export with dynamic tier classification based on annual spend.",
                null,
                config,
                sample,
                expected);
        }

        private static IndustryTemplate CreateEnterpriseProductTsvTemplate()
        {
            var config = new ParserConfiguration
            {
                Name = "EnterpriseProductTsv",
                GlobalSeparator = "\t",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "SKU", PropertyPath = "Sku", Order = 1 },
                    new PropertyColumn { Name = "Title", PropertyPath = "Title", Order = 2 },
                    new PropertyColumn { Name = "InventoryCount", PropertyPath = "Inventory", Order = 3 },
                    new PropertyColumn { Name = "UnitPrice", PropertyPath = "Price", Order = 4, Formatting = { FormatString = "F2" } },
                    new ConditionalColumn { Name = "Status", ConditionExpression = "${InventoryCount} <= 0", TrueValue = "OUT_OF_STOCK", FalseValue = "IN_STOCK", Order = 5 },
                    new ConditionalColumn { Name = "DiscountEligible", ConditionExpression = "${UnitPrice} > 50", TrueValue = "YES", FalseValue = "NO", Order = 6 }
                }
            };

            var sample = new
            {
                Sku = "PROD-WIDGET-01",
                Title = "Industrial Torque Wrench",
                Inventory = 15,
                Price = 79.99m
            };

            string expected = "PROD-WIDGET-01\tIndustrial Torque Wrench\t15\t79.99\tIN_STOCK\tYES";

            return new IndustryTemplate(
                "enterprise-product-tsv",
                "Enterprise Product Catalog Feed",
                TemplateCategory.Enterprise,
                "Delimited Tab (TSV)",
                "Warehouse inventory and catalog synchronization feed with stock status conditions.",
                null,
                config,
                sample,
                expected);
        }

        private static IndustryTemplate CreateEnterprisePayrollFixedTemplate()
        {
            var config = new ParserConfiguration
            {
                Name = "EnterprisePayrollFixed",
                GlobalSeparator = "",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "EmployeeId", PropertyPath = "EmpId", Order = 1, Formatting = { PaddedWidth = 8, PaddingAlignment = PaddingAlignment.Right } },
                    new PropertyColumn { Name = "FullName", PropertyPath = "Name", Order = 2, Formatting = { PaddedWidth = 22, PaddingAlignment = PaddingAlignment.Right, TrimBehavior = TrimBehavior.TrimBoth } },
                    new PropertyColumn { Name = "DeptCode", PropertyPath = "Dept", Order = 3, Formatting = { PaddedWidth = 6, PaddingAlignment = PaddingAlignment.Right } },
                    new PropertyColumn { Name = "BaseSalary", PropertyPath = "BaseSalary", Order = 4, Formatting = { PaddedWidth = 12, PaddingAlignment = PaddingAlignment.Left, PaddingChar = '0', FormatString = "F2" } },
                    new PropertyColumn { Name = "Bonus", PropertyPath = "Bonus", Order = 5, Formatting = { PaddedWidth = 12, PaddingAlignment = PaddingAlignment.Left, PaddingChar = '0', FormatString = "F2" } }
                }
            };

            var sample = new
            {
                EmpId = "EMP-092",
                Name = "Sarah Connor",
                Dept = "ENG",
                BaseSalary = 125000.00m,
                Bonus = 15000.50m
            };

            string expected = "EMP-092 Sarah Connor          ENG   000125000.00000015000.50";

            return new IndustryTemplate(
                "enterprise-payroll-fixedwidth",
                "Mainframe HR Payroll Export",
                TemplateCategory.Enterprise,
                "Fixed-Width (60 chars)",
                "Legacy mainframe payroll export record with strict character offsets, space trimming, and zero-padded compensation.",
                null,
                config,
                sample,
                expected);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 6: Data Exchange (EDI-Inspired)
        // ══════════════════════════════════════════════════════════════════════

        private static IndustryTemplate CreateEdiX12Po1SegmentTemplate()
        {
            var config = new ParserConfiguration
            {
                Name = "EdiX12Po1Segment",
                GlobalSeparator = "*",
                Columns = new List<ColumnDefinition>
                {
                    new FixedTextColumn { Name = "SegmentTag", Text = "PO1", Order = 1 },
                    new PropertyColumn  { Name = "LineNumber", PropertyPath = "LineNumber", Order = 2 },
                    new PropertyColumn  { Name = "Quantity", PropertyPath = "Quantity", Order = 3 },
                    new PropertyColumn  { Name = "UOM", PropertyPath = "UOM", Order = 4, Formatting = { CasingTransform = CasingTransform.UpperCase } },
                    new PropertyColumn  { Name = "UnitPrice", PropertyPath = "UnitPrice", Order = 5, Formatting = { FormatString = "F2" } },
                    new FixedTextColumn { Name = "PriceBasis", Text = "PE", Order = 6 },
                    new FixedTextColumn { Name = "ProductQualifier", Text = "VP", Order = 7 },
                    new PropertyColumn  { Name = "VendorPartNumber", PropertyPath = "PartNumber", Order = 8, Formatting = { Suffix = "~" } }
                }
            };

            var sample = new
            {
                LineNumber = 1,
                Quantity = 100,
                UOM = "ea",
                UnitPrice = 12.50m,
                PartNumber = "PART-9988"
            };

            string expected = "PO1*1*100*EA*12.50*PE*VP*PART-9988~";

            return new IndustryTemplate(
                "edi-segment-x12-850-po",
                "EDI X12 850 PO1 Purchase Order Segment",
                TemplateCategory.DataExchange,
                "Delimited Asterisk (*) with Tilde (~) Terminator",
                "EDI X12-inspired Purchase Order Line Item Segment (PO1) demonstrating asterisk element delimiters and custom tilde segment terminator via column suffix.",
                "EDI X12-inspired PO1 segment (demonstrates custom segment terminator and asterisk delimiters, not a full EDI translation engine).",
                config,
                sample,
                expected);
        }
    }
}
