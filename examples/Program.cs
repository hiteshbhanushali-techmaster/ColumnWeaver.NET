using System;
using System.Collections.Generic;
using System.IO;
using ColumnWeaver.NET;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Enums;
using ColumnWeaver.NET.Core.Models;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.NET.Infrastructure.Serialization;
using ColumnWeaver.NET.Templates;

namespace ColumnWeaver.NET.Examples
{
    public class Program
    {
        public static void Main(string[] args)
        {
            Console.WriteLine("=== ColumnWeaver.NET Examples ===\n");

            Example1_BasicUsage();
            Example2_FormulaWithDependencies();
            Example3_ConditionalColumns();
            Example4_BatchProcessing();
            Example5_FormattingOptions();
            Example6_FluentBuilder();
            Example7_NullHandling();
            Example8_ReplaceValueHelper();
            Example9_VariableStore();
            Example10_CustomFunctionRegister();
            Example11_ClientSpecificTradingRecords();
            Example12_FixedWidthBankingRecord();
            Example13_NestedObjectHierarchy();
            Example14_StreamingFileExport();
            Example15_DynamicSchemaMutation();
            Example16_ConfigurationSerialization();
            Example17_IndustryTemplateGallery();
        }

        private static void Example1_BasicUsage()
        {
            Console.WriteLine("1. Basic Usage");
            Console.WriteLine("---------------");

            var config = new ParserConfiguration
            {
                GlobalSeparator = "|",
                Columns =
                {
                    new PropertyColumn { Name = "Id",   PropertyPath = "Id",   Order = 1 },
                    new PropertyColumn { Name = "Name", PropertyPath = "Name", Order = 2 },
                    new PropertyColumn { Name = "Email", PropertyPath = "Email", Order = 3 }
                }
            };

            var parser = ColumnWeaverClient.Create(config);

            var person = new { Id = 1, Name = "John Doe", Email = "john@example.com" };
            var result = parser.Parse(person);

            Console.WriteLine($"Input: {person}");
            Console.WriteLine($"Output: {result}\n");
        }

        private static void Example2_FormulaWithDependencies()
        {
            Console.WriteLine("2. Formula with Dependencies");
            Console.WriteLine("----------------------------");

            var config = new ParserConfiguration
            {
                GlobalSeparator = " | ",
                Columns =
                {
                    new PropertyColumn { Name = "Product", PropertyPath = "Product", Order = 1 },
                    new PropertyColumn { Name = "Price",    PropertyPath = "Price",    Order = 2 },
                    new PropertyColumn { Name = "Quantity",PropertyPath = "Qty",      Order = 3 },
                    new FormulaColumn
                    {
                        Name       = "Subtotal",
                        Expression = "${Price} * ${Quantity}",
                        Order      = 4
                    },
                    new FormulaColumn
                    {
                        Name       = "Tax",
                        Expression = "${Subtotal} * 0.1",
                        Order      = 5
                    },
                    new FormulaColumn
                    {
                        Name       = "Total",
                        Expression = "${Subtotal} + ${Tax}",
                        Order      = 6
                    }
                }
            };

            var parser = ColumnWeaverClient.Create(config);

            var order = new { Product = "Widget", Price = 29.99, Qty = 3 };
            var result = parser.Parse(order);

            Console.WriteLine($"Input: {order}");
            Console.WriteLine($"Output: {result}\n");
        }

        private static void Example3_ConditionalColumns()
        {
            Console.WriteLine("3. Conditional Columns");
            Console.WriteLine("-----------------------");

            var config = new ParserConfiguration
            {
                GlobalSeparator = ", ",
                Columns =
                {
                    new PropertyColumn { Name = "Name",     PropertyPath = "Name",     Order = 1 },
                    new PropertyColumn { Name = "Balance", PropertyPath = "Balance", Order = 2 },
                    new ConditionalColumn
                    {
                        Name                = "Status",
                        ConditionExpression = "${Balance} >= 1000",
                        TrueValue           = "VIP",
                        FalseValue          = "Regular",
                        Order               = 3
                    },
                    new ConditionalColumn
                    {
                        Name                = "Tier",
                        ConditionExpression = "${Balance} > 5000",
                        TrueValue           = "Gold",
                        FalseValue          = "${Status}",
                        Order               = 4
                    }
                }
            };

            var parser = ColumnWeaverClient.Create(config);

            var customer1 = new { Name = "Alice",   Balance = 2500 };
            var customer2 = new { Name = "Bob",     Balance = 500  };
            var customer3 = new { Name = "Charlie", Balance = 10000 };

            Console.WriteLine($"Alice:   {parser.Parse(customer1)}");
            Console.WriteLine($"Bob:     {parser.Parse(customer2)}");
            Console.WriteLine($"Charlie: {parser.Parse(customer3)}\n");
        }

        private static void Example4_BatchProcessing()
        {
            Console.WriteLine("4. Batch Processing");
            Console.WriteLine("---------------------");

            var config = new ParserConfiguration
            {
                GlobalSeparator = "|",
                Columns =
                {
                    new PropertyColumn { Name = "Id",    PropertyPath = "Id",    Order = 1 },
                    new PropertyColumn { Name = "Value", PropertyPath = "Value", Order = 2 },
                    new FormulaColumn { Name = "Doubled", Expression = "${Value} * 2", Order = 3 }
                }
            };

            var parser = ColumnWeaverClient.Create(config);

            var items = new[]
            {
                new { Id = 1, Value = 100 },
                new { Id = 2, Value = 200 },
                new { Id = 3, Value = 300 }
            };

            Console.WriteLine("Processing batch:");
            foreach (var line in parser.ParseMany(items))
                Console.WriteLine($"  {line}");

            Console.WriteLine();
        }

        private static void Example5_FormattingOptions()
        {
            Console.WriteLine("5. Formatting Options");
            Console.WriteLine("-----------------------");

            var config = new ParserConfiguration
            {
                GlobalSeparator = " | ",
                Columns =
                {
                    new PropertyColumn
                    {
                        Name        = "Name",
                        PropertyPath = "Name",
                        Formatting  = new FormattingOptions
                        {
                            CasingTransform = CasingTransform.TitleCase,
                            Prefix          = "[",
                            Suffix          = "]"
                        }
                    },
                    new PropertyColumn
                    {
                        Name        = "Amount",
                        PropertyPath = "Amount",
                        Formatting  = new FormattingOptions
                        {
                            FormatString      = "C2",
                            PaddedWidth       = 15,
                            PaddingAlignment  = PaddingAlignment.Right,
                            PaddingChar       = ' '
                        }
                    },
                    new PropertyColumn
                    {
                        Name        = "Date",
                        PropertyPath = "Date",
                        Formatting  = new FormattingOptions
                        {
                            FormatString = "yyyy-MM-dd"
                        }
                    }
                }
            };

            var parser = ColumnWeaverClient.Create(config);

            var record = new
            {
                Name   = "john doe",
                Amount = 1234.56,
                Date   = DateTime.Now
            };

            var result = parser.Parse(record);
            Console.WriteLine($"Output: {result}\n");
        }

        private static void Example6_FluentBuilder()
        {
            Console.WriteLine("6. Fluent Builder API");
            Console.WriteLine("----------------------");

            var config = ParserConfigurationBuilder.Create()
                .WithGlobalSeparator(" | ")
                .WithName("Order Report")
                .AddProperty("Order ID", "Id")
                .AddProperty("Product",  "Product")
                .AddProperty("Price",    "Price")
                .AddProperty("Quantity", "Qty")
                .AddFormula("Subtotal",  "${Price} * ${Quantity}",  f => f.WithFormat("N2"))
                .AddFormula("Tax",       "${Subtotal} * 0.1", f => f.WithFormat("N2"))
                .AddFormula("Total",     "${Subtotal} + ${Tax}", f => f.WithFormat("N2"))
                .AddConditional("Label", "${Quantity} >= 10", "Bulk", "Standard", l => l.WithSeparator(""))
                .Build();

            var parser = ColumnWeaverClient.Create(config);

            var order = new { Id = 42, Product = "Widget", Price = 19.99, Qty = 15 };
            Console.WriteLine($"Output: {parser.Parse(order)}\n");
        }

        private static void Example7_NullHandling()
        {
            Console.WriteLine("7. Null Handling");
            Console.WriteLine("-----------------");

            var config = new ParserConfiguration
            {
                GlobalSeparator = " | ",
                Columns =
                {
                    new PropertyColumn
                    {
                        Name         = "Name",
                        PropertyPath = "Name",
                        NullHandling = new NullHandlingConfig
                        {
                            Strategy    = NullHandlingStrategy.UseDefault,
                            DefaultValue = "(anonymous)"
                        }
                    },
                    new PropertyColumn
                    {
                        Name         = "Nickname",
                        PropertyPath = "Nickname",
                        NullHandling = new NullHandlingConfig
                        {
                            Strategy = NullHandlingStrategy.Skip
                        }
                    },
                    new PropertyColumn
                    {
                        Name         = "Code",
                        PropertyPath = "Code",
                        NullHandling = new NullHandlingConfig
                        {
                            Strategy = NullHandlingStrategy.LiteralNull
                        }
                    }
                }
            };

            var parser = ColumnWeaverClient.Create(config);

            var person = new { Name = "John", Nickname = (string)null, Code = (string)null };
            Console.WriteLine($"With nulls: {parser.Parse(person)}\n");
        }

        // ----------------------------------------------------------------
        //  Example 8 — Replace Value Helper (ColumnWeaver built-in)
        // ----------------------------------------------------------------

        /// <summary>
        /// Demonstrates the Replace function that is pre-registered in the
        /// ColumnWeaver.NET DefaultFunctionRegistry.
        /// This is NOT a generic C# string.Replace — it is invoked through the
        /// CustomFunctionColumn pipeline so the engine resolves it from the
        /// function registry at evaluation time.
        /// </summary>
        private static void Example8_ReplaceValueHelper()
        {
            Console.WriteLine("8. Replace Value Helper (ColumnWeaver built-in)");
            Console.WriteLine("------------------------------------------------");

            // The Replace function is pre-registered in DefaultFunctionRegistry.
            // It receives parameters as STRINGS. To pass a source-object value, first
            // expose it as a PropertyColumn then reference it via ${ColumnName}.
            var config = new ParserConfiguration
            {
                GlobalSeparator = " | ",
                Columns =
                {
                    // Column 1 — expose the raw code as a named column
                    new PropertyColumn { Name = "Code", PropertyPath = "Code", Order = 1 },

                    // Column 2 — Replace spaces with underscores.
                    // ${Code} resolves to the output of the "Code" column above (not a literal).
                    new CustomFunctionColumn
                    {
                        Name         = "Safe Code",
                        FunctionName = "Replace",
                        Parameters   = { "${Code}", " ", "_" },
                        Order        = 2
                    },

                    // Column 3 — Strip the "PROD " prefix using Replace.
                    new CustomFunctionColumn
                    {
                        Name         = "No Prefix",
                        FunctionName = "Replace",
                        Parameters   = { "${Code}", "PROD ", "" },
                        Order        = 3
                    }
                }
            };

            var parser  = ColumnWeaverClient.Create(config);
            var product = new { Code = "PROD Widget Alpha" };
            var result  = parser.Parse(product);

            Console.WriteLine($"Input:  Code = \"{product.Code}\"");
            Console.WriteLine($"Output: {result}");
            Console.WriteLine($"  ↳ Safe Code  : spaces → underscores");
            Console.WriteLine($"  ↳ No Prefix  : 'PROD ' stripped\n");
        }

        // ----------------------------------------------------------------
        //  Example 9 — Variable Store
        // ----------------------------------------------------------------

        /// <summary>
        /// Demonstrates the Variable Store feature.
        /// Variables defined in <see cref="ParserConfiguration.Variables"/> are
        /// injected into the expression context at parse time.  Any FormulaColumn
        /// or ConditionalColumn can reference them by name using ${VariableName}.
        /// Variables are ideal for environment-specific constants (tax rates,
        /// currency codes, thresholds) that should not be hard-coded in expressions.
        /// </summary>
        private static void Example9_VariableStore()
        {
            Console.WriteLine("9. Variable Store");
            Console.WriteLine("-----------------");

            // Variables are defined once at configuration time and injected into
            // every expression context at parse time.
            //
            // IMPORTANT: source-object PROPERTIES  →  referenced by their plain NCalc name
            //             e.g.  UnitPrice, Quantity
            //
            //            COLUMN outputs               →  referenced with ${ColumnName}
            //            VARIABLES in the store      →  also referenced with ${VariableName}
            var config = new ParserConfiguration
            {
                GlobalSeparator = " | ",
                Variables =
                {
                    ["TaxRate"]  = 0.18,   // 18 % GST  — used in Tax Amount formula
                    ["Discount"] = 50.0    // ₹50 flat  — used in Net Total formula
                },
                Columns =
                {
                    new PropertyColumn { Name = "Product", PropertyPath = "Product", Order = 1 },

                    // UnitPrice and Quantity → source object properties (plain NCalc names)
                    // ${TaxRate}            → variable from Variables store
                    new FormulaColumn
                    {
                        Name       = "Tax Amount",
                        Expression = "UnitPrice * Quantity * ${TaxRate}",
                        Formatting = new ColumnWeaver.NET.Core.Models.FormattingOptions { FormatString = "F2" },
                        Order      = 2
                    },

                    // ${Discount} → variable from Variables store
                    new FormulaColumn
                    {
                        Name       = "Net Total",
                        Expression = "(UnitPrice * Quantity) - ${Discount}",
                        Formatting = new ColumnWeaver.NET.Core.Models.FormattingOptions { FormatString = "F2" },
                        Order      = 3
                    },

                    // Plain fixed text for the currency label (separate from variables)
                    new FixedTextColumn { Name = "Ccy", Text = "INR", Order = 4 }
                }
            };

            var parser = ColumnWeaverClient.Create(config);
            var order  = new { Product = "Widget", UnitPrice = 200.0, Quantity = 3 };
            var result = parser.Parse(order);

            Console.WriteLine($"Variables: TaxRate=0.18, Discount=50.0");
            Console.WriteLine($"Input:     Product=Widget, UnitPrice=200, Quantity=3");
            Console.WriteLine($"Output:    {result}");
            Console.WriteLine($"  ↳ Tax Amount = 200 × 3 × 0.18 = 108.00");
            Console.WriteLine($"  ↳ Net Total  = (200 × 3) − 50  = 550.00\n");
        }

        // ----------------------------------------------------------------
        //  Example 10 — Custom Function: Register and Use
        // ----------------------------------------------------------------

        /// <summary>
        /// Demonstrates how to register a custom domain function in the
        /// ColumnWeaver.NET <see cref="Infrastructure.DefaultFunctionRegistry"/>
        /// and invoke it through a <see cref="CustomFunctionColumn"/>.
        ///
        /// The registry is constructed manually here so the registration call is
        /// explicit.  In production the registry is usually composed at the
        /// application root (e.g., <c>Program.cs</c>) and injected.
        /// </summary>
        private static void Example10_CustomFunctionRegister()
        {
            Console.WriteLine("10. Custom Function — Register & Use");
            Console.WriteLine("-------------------------------------");

            // ── Step 1: Build the registry and Register a custom function ──
            var registry = new ColumnWeaver.NET.Infrastructure.DefaultFunctionRegistry();

            //  Register "PadLeft10": pads any string to 10 chars, left-aligned.
            //  Signature: PadLeft10(propertyValue)  →  string (width 10, space-padded)
            registry.Register(
                name:           "PadLeft10",
                handler:        (source, args) =>
                {
                    var value = args.Count > 0 ? args[0] : string.Empty;
                    return value.PadRight(10);   // right-pad → left-aligned 10-char field
                },
                returnType:     typeof(string),
                parameterTypes: new[] { typeof(string) });

            // Register "Classify": returns a rating label based on a numeric score.
            //  Signature: Classify(Score)  →  "High" | "Medium" | "Low"
            //  No parameterTypes → the validator skips strict type-checking for this
            //  function, which is correct when the input column can be any numeric type.
            registry.Register(
                name:    "Classify",
                handler: (source, args) =>
                {
                    if (args.Count == 0) return "Unknown";
                    return double.TryParse(args[0], out double score)
                        ? score >= 80 ? "High" : score >= 50 ? "Medium" : "Low"
                        : "Unknown";
                },
                returnType:     typeof(string),
                parameterTypes: null);   // accepts any scalar — type-checked at runtime

            // ── Step 2: Wire registry into the engine (infrastructure layer) ──
            var resolver       = new ColumnWeaver.NET.Infrastructure.PropertyResolution.ReflectionPropertyResolver();
            var expressionEng  = new ColumnWeaver.NET.Infrastructure.ExpressionEngine.NCalcExpressionEngine(resolver);
            var lambdaEngine   = new ColumnWeaver.NET.Infrastructure.ExpressionEngine.LambdaExpressionEngine(expressionEng);
            var compiledEngine = new ColumnWeaver.NET.Application.Engine.CompiledParserEngine(resolver, lambdaEngine, registry);

            // ── Step 3: Build a configuration that uses the custom functions ──
            // Custom function parameters are resolved strings. Use ${ColumnName} so the
            // engine substitutes the column's output value before invoking the function.
            var config = new ParserConfiguration
            {
                GlobalSeparator = " | ",
                Columns =
                {
                    // Expose source properties as named columns so we can reference them
                    new PropertyColumn { Name = "Candidate", PropertyPath = "Name",  Order = 1 },
                    new PropertyColumn { Name = "ScoreVal",  PropertyPath = "Score", Order = 2 },

                    // ${Candidate} resolves to the output of the "Candidate" column
                    new CustomFunctionColumn
                    {
                        Name         = "Padded Name",
                        FunctionName = "PadLeft10",
                        Parameters   = { "${Candidate}" },
                        Order        = 3
                    },

                    // ${ScoreVal} resolves to the output of the "ScoreVal" column
                    new CustomFunctionColumn
                    {
                        Name         = "Rating",
                        FunctionName = "Classify",
                        Parameters   = { "${ScoreVal}" },
                        Order        = 4
                    }
                }
            };

            // ── Step 4: Parse using the compiled engine directly ───────────
            var candidates = new[]
            {
                new { Name = "Alice", Score = 92.0 },
                new { Name = "Bob",   Score = 63.0 },
                new { Name = "Carol", Score = 41.0 }
            };

            Console.WriteLine("Results:");
            foreach (var c in candidates)
            {
                var result = compiledEngine.Parse(config, c, c.GetType());
                Console.WriteLine($"  {result}");
            }
            Console.WriteLine();
        }

        // ----------------------------------------------------------------
        //  Example 11 — Client-specific trading record layouts
        // ----------------------------------------------------------------

        /// <summary>
        /// Applies two output schemas to the same trade execution object.
        /// This demonstrates configurable string shaping only; transport and
        /// broker/exchange protocol compliance remain the host application's job.
        /// </summary>
        private static void Example11_ClientSpecificTradingRecords()
        {
            Console.WriteLine("11. Client-specific trading record layouts");
            Console.WriteLine("--------------------------------------------");

            var compactFormat = new ParserConfiguration
            {
                Name = "CompactExecution",
                GlobalSeparator = "|",
                Columns =
                {
                    new FixedTextColumn { Name = "RecordType", Text = "EXEC", Order = 1 },
                    new PropertyColumn { Name = "Reference", PropertyPath = "ClientReference", Order = 2 },
                    new PropertyColumn { Name = "Symbol", PropertyPath = "Symbol", Order = 3 },
                    new ConditionalColumn
                    {
                        Name = "SideCode",
                        ConditionExpression = "IsBuy == true",
                        TrueValue = "B",
                        FalseValue = "S",
                        Order = 4
                    },
                    new PropertyColumn { Name = "Quantity", PropertyPath = "Quantity", Order = 5 },
                    new PropertyColumn { Name = "Price", PropertyPath = "Price", Order = 6 },
                    new FormulaColumn { Name = "Notional", Expression = "Price * Quantity", Order = 7 }
                }
            };

            var operationsFormat = new ParserConfiguration
            {
                Name = "OperationsExecution",
                GlobalSeparator = "|",
                Columns =
                {
                    new FixedTextColumn { Name = "RecordType", Text = "TRADE", Order = 1 },
                    new PropertyColumn { Name = "Account", PropertyPath = "Account", Order = 2 },
                    new PropertyColumn { Name = "Reference", PropertyPath = "ClientReference", Order = 3 },
                    new PropertyColumn { Name = "Symbol", PropertyPath = "Symbol", Order = 4 },
                    new PropertyColumn { Name = "Quantity", PropertyPath = "Quantity", Order = 5 },
                    new PropertyColumn { Name = "Price", PropertyPath = "Price", Order = 6 }
                }
            };

            // Build reusable clients when loading the schemas, then select the
            // destination's parser for each record in the host application.
            var compactParser = ColumnWeaverClient.CreatePrecompiled(
                compactFormat, typeof(TradeExecution));
            var operationsParser = ColumnWeaverClient.CreatePrecompiled(
                operationsFormat, typeof(TradeExecution));

            var execution = new TradeExecution
            {
                ClientReference = "C-1042",
                Account = "AC-77",
                Symbol = "ABC",
                IsBuy = true,
                Quantity = 100,
                Price = 25.50m
            };

            Console.WriteLine("Compact client:");
            Console.WriteLine($"  {compactParser.Parse(execution)}");
            Console.WriteLine("Operations client:");
            Console.WriteLine($"  {operationsParser.Parse(execution)}");
            Console.WriteLine("The schemas change the output layout; the source object is shared.\n");
        }

        // ----------------------------------------------------------------
        //  Example 12 — Fixed-Width Banking & Financial Record
        // ----------------------------------------------------------------

        /// <summary>
        /// Demonstrates how ColumnWeaver.NET generates fixed-width records without delimiters.
        /// Fixed-width files are standard in banking, clearing, ACH (NACHA), and insurance
        /// interchange. Each field specifies PaddedWidth, PaddingAlignment, and PaddingChar.
        /// </summary>
        private static void Example12_FixedWidthBankingRecord()
        {
            Console.WriteLine("12. Fixed-Width Banking & Financial Record");
            Console.WriteLine("-------------------------------------------");

            var config = new ParserConfiguration
            {
                Name            = "ACH_Transaction_Record",
                GlobalSeparator = "", // Fixed-width files have no column delimiters
                Columns =
                {
                    // Field 1: Record type code (3 chars, constant)
                    new FixedTextColumn
                    {
                        Name  = "RecordType",
                        Text  = "TXN",
                        Order = 1
                    },

                    // Field 2: Account Number (10 chars, left-aligned, space padded)
                    new PropertyColumn
                    {
                        Name         = "Account",
                        PropertyPath = "Account",
                        Formatting   = new FormattingOptions
                        {
                            PaddedWidth      = 10,
                            PaddingAlignment = PaddingAlignment.Right, // Pad on right -> text aligns left
                            PaddingChar      = ' ',
                            MaxLength        = 10
                        },
                        Order = 2
                    },

                    // Field 3: Routing Transit Number (9 chars, exact)
                    new PropertyColumn
                    {
                        Name         = "Routing",
                        PropertyPath = "Routing",
                        Formatting   = new FormattingOptions
                        {
                            PaddedWidth      = 9,
                            PaddingAlignment = PaddingAlignment.Right,
                            PaddingChar      = ' ',
                            MaxLength        = 9
                        },
                        Order = 3
                    },

                    // Field 4: Amount in cents (10 chars, right-aligned, zero-padded)
                    new FormulaColumn
                    {
                        Name       = "AmountCents",
                        Expression = "Amount * 100",
                        Formatting = new FormattingOptions
                        {
                            FormatString     = "0",
                            PaddedWidth      = 10,
                            PaddingAlignment = PaddingAlignment.Left, // Pad on left -> digits align right
                            PaddingChar      = '0'
                        },
                        Order = 4
                    },

                    // Field 5: Settlement status (8 chars, uppercase)
                    new ConditionalColumn
                    {
                        Name                = "Status",
                        ConditionExpression = "IsSettled == true",
                        TrueValue           = "SETTLED",
                        FalseValue          = "PENDING",
                        Formatting          = new FormattingOptions
                        {
                            PaddedWidth      = 8,
                            PaddingAlignment = PaddingAlignment.Right,
                            PaddingChar      = ' '
                        },
                        Order = 5
                    },

                    // Field 6: Value Date (8 chars: YYYYMMDD)
                    new PropertyColumn
                    {
                        Name         = "ValueDate",
                        PropertyPath = "ValueDate",
                        Formatting   = new FormattingOptions
                        {
                            FormatString = "yyyyMMdd",
                            PaddedWidth  = 8
                        },
                        Order = 6
                    }
                }
            };

            var parser = ColumnWeaverClient.Create(config);

            var txn1 = new
            {
                Account   = "987654321",
                Routing   = "122000496",
                Amount    = 1450.75m,
                IsSettled = true,
                ValueDate = new DateTime(2026, 11, 3)
            };

            var txn2 = new
            {
                Account   = "12345",
                Routing   = "021000021",
                Amount    = 85.00m,
                IsSettled = false,
                ValueDate = new DateTime(2026, 11, 4)
            };

            string line1 = parser.Parse(txn1);
            string line2 = parser.Parse(txn2);

            Console.WriteLine($"Line 1 [{line1.Length} chars]: \"{line1}\"");
            Console.WriteLine($"Line 2 [{line2.Length} chars]: \"{line2}\"");
            Console.WriteLine("Both rows align to exact column positions with zero delimiters.\n");
        }

        // ----------------------------------------------------------------
        //  Example 13 — Deep Nested Object Hierarchy & Null Propagation
        // ----------------------------------------------------------------

        /// <summary>
        /// Demonstrates dot-separated nested property paths navigating complex CLR object graphs.
        /// Also demonstrates how null propagation safely falls back to configured defaults.
        /// </summary>
        private static void Example13_NestedObjectHierarchy()
        {
            Console.WriteLine("13. Deep Nested Object Hierarchy & Null Propagation");
            Console.WriteLine("---------------------------------------------------");

            var config = new ParserConfiguration
            {
                GlobalSeparator = " | ",
                Columns =
                {
                    new PropertyColumn { Name = "OrderId",  PropertyPath = "Id", Order = 1 },
                    new PropertyColumn { Name = "Customer", PropertyPath = "Customer.FullName", Order = 2 },
                    new PropertyColumn
                    {
                        Name         = "City",
                        PropertyPath = "Customer.Address.City",
                        NullHandling = new NullHandlingConfig
                        {
                            Strategy     = NullHandlingStrategy.UseDefault,
                            DefaultValue = "(Unspecified City)"
                        },
                        Order = 3
                    },
                    new PropertyColumn
                    {
                        Name         = "Country",
                        PropertyPath = "Customer.Address.Country",
                        NullHandling = new NullHandlingConfig
                        {
                            Strategy     = NullHandlingStrategy.UseDefault,
                            DefaultValue = "GLOBAL"
                        },
                        Order = 4
                    }
                }
            };

            var parser = ColumnWeaverClient.Create(config);

            // Case A: Complete nested object graph
            var fullOrder = new CustomerOrder
            {
                Id       = "ORD-901",
                Customer = new CustomerDetails
                {
                    FullName = "Dr. Jane Smith",
                    Address  = new AddressDetails { City = "Zurich", Country = "CH" }
                }
            };

            // Case B: Partial graph where Address is null
            var partialOrder = new CustomerOrder
            {
                Id       = "ORD-902",
                Customer = new CustomerDetails
                {
                    FullName = "Marcus Vance",
                    Address  = null // Null nested property
                }
            };

            Console.WriteLine($"Full graph   : {parser.Parse(fullOrder)}");
            Console.WriteLine($"Partial graph: {parser.Parse(partialOrder)}");
            Console.WriteLine("Null along the path is short-circuited and replaced by NullHandlingStrategy.\n");
        }

        // ----------------------------------------------------------------
        //  Example 14 — High-Throughput Streaming File Export
        // ----------------------------------------------------------------

        /// <summary>
        /// Demonstrates streaming batch transformation directly to a TextWriter.
        /// Consumes items lazily using single-pass forward-only enumeration (ParseMany),
        /// maintaining constant, low memory overhead across arbitrary sequence sizes.
        /// </summary>
        private static void Example14_StreamingFileExport()
        {
            Console.WriteLine("14. High-Throughput Streaming File Export");
            Console.WriteLine("-----------------------------------------");

            var config = new ParserConfiguration
            {
                GlobalSeparator = "\t", // TSV export
                Columns =
                {
                    new PropertyColumn { Name = "Index", PropertyPath = "Index", Order = 1 },
                    new PropertyColumn { Name = "Code",  PropertyPath = "Code",  Order = 2 },
                    new FormulaColumn  { Name = "Val",   Expression   = "Index * 1.5", Order = 3 }
                }
            };

            var parser = ColumnWeaverClient.Create(config);

            // Stream directly into a TextWriter (StringWriter here, StreamWriter in production)
            using (var writer = new StringWriter())
            {
                int rowCount = 0;
                foreach (var formattedRow in parser.ParseMany(GenerateStreamingRecords(5)))
                {
                    writer.WriteLine(formattedRow);
                    rowCount++;
                }

                Console.WriteLine($"Streamed {rowCount} records directly through TextWriter:");
                Console.Write(writer.ToString());
                Console.WriteLine();
            }
        }

        private static IEnumerable<object> GenerateStreamingRecords(int count)
        {
            for (int i = 1; i <= count; i++)
            {
                yield return new { Index = i, Code = $"ITEM-{i:D4}" };
            }
        }

        // ----------------------------------------------------------------
        //  Example 15 — Runtime Schema Mutation & Dynamic Recompilation
        // ----------------------------------------------------------------

        /// <summary>
        /// Demonstrates dynamic runtime schema modification on the standard client.
        /// The client automatically detects configuration mutations via FNV-1a fingerprint
        /// and compiles a fresh execution plan on the subsequent parse without restarting.
        /// </summary>
        private static void Example15_DynamicSchemaMutation()
        {
            Console.WriteLine("15. Runtime Schema Mutation & Dynamic Recompilation");
            Console.WriteLine("--------------------------------------------------");

            var config = new ParserConfiguration
            {
                GlobalSeparator = "|",
                Columns =
                {
                    new PropertyColumn { Name = "Id",    PropertyPath = "Id",    Order = 1 },
                    new PropertyColumn { Name = "Title", PropertyPath = "Title", Order = 2 }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            var sample = new { Id = 101, Title = "Standard Plan" };

            // Parse with initial 2-column configuration
            string beforeMutation = client.Parse(sample);
            Console.WriteLine($"Before mutation: {beforeMutation}");

            // Dynamically mutate configuration: add a 3rd column at runtime
            config.Columns.Add(new FixedTextColumn
            {
                Name  = "Classification",
                Text  = "INTERNAL_USE",
                Order = 3
            });

            // Parse with mutated configuration — client invalidates plan and recompiles automatically
            string afterMutation = client.Parse(sample);
            Console.WriteLine($"After mutation : {afterMutation}");
            Console.WriteLine("Dynamic mutation was automatically detected and plan recompiled.\n");
        }

        // ----------------------------------------------------------------
        //  Example 16 — Configuration Template Export & Import (JSON & XML)
        // ----------------------------------------------------------------

        /// <summary>
        /// Demonstrates saving and loading ParserConfiguration instances using the
        /// built-in JsonConfigurationSerializer and XmlConfigurationSerializer.
        /// Enables business analysts and operators to maintain schemas as text files.
        /// </summary>
        private static void Example16_ConfigurationSerialization()
        {
            Console.WriteLine("16. Configuration Export & Import (JSON & XML)");
            Console.WriteLine("-----------------------------------------------");

            var originalConfig = new ParserConfiguration
            {
                Name            = "ClientExportConfig",
                GlobalSeparator = " ~ ",
                Variables       = { ["FeeRate"] = 0.025 },
                Columns =
                {
                    new PropertyColumn { Name = "Symbol", PropertyPath = "Symbol", Order = 1 },
                    new PropertyColumn { Name = "Shares", PropertyPath = "Shares", Order = 2 },
                    new FormulaColumn  { Name = "Fee",    Expression   = "Shares * 10 * ${FeeRate}", Order = 3 }
                }
            };

            var jsonSerializer = new JsonConfigurationSerializer();
            var xmlSerializer  = new XmlConfigurationSerializer();

            // 1. Export configuration to JSON string
            string json = jsonSerializer.Serialize(originalConfig);
            Console.WriteLine($"Exported JSON length: {json.Length} chars");

            // 2. Import configuration from JSON string
            var restoredFromJson = jsonSerializer.Deserialize(json);
            var jsonClient = ColumnWeaverClient.Create(restoredFromJson);

            var trade = new { Symbol = "MSFT", Shares = 500 };
            string result = jsonClient.Parse(trade);

            Console.WriteLine($"Parsed with restored JSON config: {result}");

            // 3. Export configuration to XML string
            string xml = xmlSerializer.Serialize(originalConfig);
            var restoredFromXml = xmlSerializer.Deserialize(xml);
            var xmlClient = ColumnWeaverClient.Create(restoredFromXml);

            Console.WriteLine($"Parsed with restored XML config : {xmlClient.Parse(trade)}\n");
        }

        private static void Example17_IndustryTemplateGallery()
        {
            Console.WriteLine("17. Industry Template Gallery");
            Console.WriteLine("-----------------------------");

            var templates = IndustryTemplateGallery.GetAllTemplates();
            Console.WriteLine($"Loaded {templates.Count} curated templates across 6 domains.");

            // 1. Financial Markets - Trade Record
            var tradeTemplate = IndustryTemplateGallery.GetTemplate("fm-trade-record");
            var tradeClient = ColumnWeaverClient.Create(tradeTemplate.Configuration);
            Console.WriteLine($"\n[Financial Markets] {tradeTemplate.Name}:");
            Console.WriteLine($"Output: {tradeClient.Parse(tradeTemplate.SampleInput)}");

            // 2. Payments - NACHA Record 6
            var nachaTemplate = IndustryTemplateGallery.GetTemplate("nacha-ach-entry-detail");
            var nachaClient = ColumnWeaverClient.Create(nachaTemplate.Configuration);
            Console.WriteLine($"\n[Payments] {nachaTemplate.Name} ({nachaTemplate.OutputFormat}):");
            Console.WriteLine($"Output: {nachaClient.Parse(nachaTemplate.SampleInput)}");

            // 3. Financial Messaging - SWIFT MT940 Tag :61:
            var swiftTemplate = IndustryTemplateGallery.GetTemplate("swift-mt940-statement-line");
            var swiftClient = ColumnWeaverClient.Create(swiftTemplate.Configuration);
            Console.WriteLine($"\n[Messaging] {swiftTemplate.Name}:");
            Console.WriteLine($"Output: {swiftClient.Parse(swiftTemplate.SampleInput)}");

            // 4. Data Exchange - EDI PO1 Segment
            var ediTemplate = IndustryTemplateGallery.GetTemplate("edi-segment-x12-850-po");
            var ediClient = ColumnWeaverClient.Create(ediTemplate.Configuration);
            Console.WriteLine($"\n[Data Exchange] {ediTemplate.Name}:");
            Console.WriteLine($"Output: {ediClient.Parse(ediTemplate.SampleInput)}\n");
        }

        private sealed class TradeExecution
        {
            public string ClientReference { get; set; }
            public string Account { get; set; }
            public string Symbol { get; set; }
            public bool IsBuy { get; set; }
            public int Quantity { get; set; }
            public decimal Price { get; set; }
        }

        private sealed class CustomerOrder
        {
            public string Id { get; set; }
            public CustomerDetails Customer { get; set; }
        }

        private sealed class CustomerDetails
        {
            public string FullName { get; set; }
            public AddressDetails Address { get; set; }
        }

        private sealed class AddressDetails
        {
            public string City { get; set; }
            public string Country { get; set; }
        }
    }
}
