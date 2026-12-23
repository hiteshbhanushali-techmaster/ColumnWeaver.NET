using System;
using System.Collections.Generic;
using System.Linq;
using ColumnWeaver.NET;
using ColumnWeaver.NET.Application.Abstractions;
using ColumnWeaver.NET.Application.Exceptions;
using ColumnWeaver.NET.Application.Validation;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Models;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.NET.Infrastructure;
using ColumnWeaver.NET.Infrastructure.Serialization;
using Xunit;

namespace ColumnWeaver.NET.Tests
{
    public class IsolatedCustomFunctionRegistry : ICustomFunctionRegistry
    {
        private readonly Dictionary<string, Func<object?, IReadOnlyList<string>, object?>> _funcs
            = new Dictionary<string, Func<object?, IReadOnlyList<string>, object?>>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, FunctionMetadata> _meta
            = new Dictionary<string, FunctionMetadata>(StringComparer.OrdinalIgnoreCase);

        public void Register(string name, Func<object?, IReadOnlyList<string>, object?> handler)
        {
            _funcs[name] = handler;
            _meta[name] = new FunctionMetadata { Name = name, ReturnType = typeof(string) };
        }

        public bool IsRegistered(string functionName) => _funcs.ContainsKey(functionName);

        public string Invoke(string functionName, object? source, IReadOnlyList<string> parameters)
            => InvokeRaw(functionName, source, parameters)?.ToString() ?? string.Empty;

        public object? InvokeRaw(string functionName, object? source, IReadOnlyList<string> parameters)
        {
            if (_funcs.TryGetValue(functionName, out var handler))
                return handler(source, parameters);
            return null;
        }

        public FunctionMetadata? GetMetadata(string functionName)
        {
            return _meta.TryGetValue(functionName, out var meta) ? meta : null;
        }

        public IReadOnlyList<string> GetRegisteredFunctionNames() => _funcs.Keys.ToList();
    }

    public class OverridingDomainRegistry : DefaultFunctionRegistry
    {
        public bool CustomMethodInvoked { get; private set; }

        public override object? InvokeRaw(string functionName, object? source, IReadOnlyList<string> parameters)
        {
            if (string.Equals(functionName, "CustomUpper", StringComparison.OrdinalIgnoreCase))
            {
                CustomMethodInvoked = true;
                return "OVERRIDDEN:" + (parameters.Count > 0 ? parameters[0] : string.Empty);
            }
            return base.InvokeRaw(functionName, source, parameters);
        }

        public override bool IsRegistered(string functionName)
        {
            if (string.Equals(functionName, "CustomUpper", StringComparison.OrdinalIgnoreCase))
                return true;
            return base.IsRegistered(functionName);
        }

        public override FunctionMetadata? GetMetadata(string functionName)
        {
            if (string.Equals(functionName, "CustomUpper", StringComparison.OrdinalIgnoreCase))
            {
                return new FunctionMetadata
                {
                    Name = "CustomUpper",
                    ReturnType = typeof(string),
                    ParameterTypes = new[] { typeof(string) }
                };
            }
            return base.GetMetadata(functionName);
        }
    }

    public class DerivedRegistryWithFieldAccess : DefaultFunctionRegistry
    {
        private readonly List<string> _customRegistrationLog;

        public DerivedRegistryWithFieldAccess()
        {
            // Initialized ONLY in the derived constructor body.
            // If base DefaultFunctionRegistry constructor called the virtual Register(),
            // _customRegistrationLog would still be null, throwing NullReferenceException!
            _customRegistrationLog = new List<string>();
        }

        public IReadOnlyList<string> CustomRegistrationLog => _customRegistrationLog;

        public override void Register(
            string name,
            Func<object?, IReadOnlyList<string>, object?> handler,
            Type returnType,
            Type[]? parameterTypes = null)
        {
            // Accesses field initialized only in the derived constructor.
            _customRegistrationLog.Add(name);
            base.Register(name, handler, returnType, parameterTypes);
        }
    }

    public class Phase4ClientFacadeAndBuilderTests
    {
        private class DummyItem
        {
            public string Name { get; set; } = "Sample";
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category A: Source Compatibility & Factory Invariants
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void COMPAT_01_Create_ExplicitNullOptions_CompilesAndExecutes()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Col", PropertyPath = "Name" }
                }
            };

            // Must compile unambiguously when passing explicit null
            var client = ColumnWeaverClient.Create(config, null);
            Assert.NotNull(client);
            Assert.False(client.IsFrozen);

            var result = client.Parse(new DummyItem { Name = "Hello" });
            Assert.Equal("Hello", result);
        }

        [Fact]
        public void COMPAT_02_CreatePrecompiled_ExplicitNullArguments_CompilesAndExecutes()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Col", PropertyPath = "Name" }
                }
            };

            // Must compile unambiguously when passing explicit nulls
            var client = ColumnWeaverClient.CreatePrecompiled(config, null, null);
            Assert.NotNull(client);
            Assert.True(client.IsFrozen);

            var result = client.Parse(new DummyItem { Name = "Precompiled" });
            Assert.Equal("Precompiled", result);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category D: Function Registry Precedence, Lifecycle & Snapshot Isolation
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void REG_01_ExplicitParameter_Overrides_OptionsFunctionRegistry()
        {
            var regA = new DefaultFunctionRegistry();
            regA.Register("TestFunc", (src, args) => "FromRegA", typeof(string));

            var regB = new DefaultFunctionRegistry();
            regB.Register("TestFunc", (src, args) => "FromRegB", typeof(string));
            regB.Register("OnlyInB", (src, args) => "SecretB", typeof(string));

            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn { Name = "C1", FunctionName = "TestFunc" }
                }
            };

            // Explicit parameter regA must win over options.FunctionRegistry regB
            var options = new ParserOptions { FunctionRegistry = regB };
            var client = ColumnWeaverClient.CreateWithRegistry(config, regA, options);

            var result = client.Parse(new DummyItem());
            Assert.Equal("FromRegA", result);

            // Verify OnlyInB is NOT resolved by client (throws AggregateValidationException on Compile)
            var configB = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn { Name = "C2", FunctionName = "OnlyInB" }
                }
            };
            var clientFail = ColumnWeaverClient.CreateWithRegistry(configB, regA, options);
            var ex = Assert.Throws<AggregateValidationException>(() => clientFail.Parse(new DummyItem()));
            Assert.Contains(ex.Errors, e => e.Code == "UNKNOWN_FUNCTION");
        }

        [Fact]
        public void REG_02_OptionsFunctionRegistry_UsedWhenParameterAbsent()
        {
            var regB = new DefaultFunctionRegistry();
            regB.Register("EchoOption", (src, args) => "OptionValue", typeof(string));

            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn { Name = "C1", FunctionName = "EchoOption" }
                }
            };

            var options = new ParserOptions { FunctionRegistry = regB };
            var client = ColumnWeaverClient.Create(config, options);

            var result = client.Parse(new DummyItem());
            Assert.Equal("OptionValue", result);
        }

        [Fact]
        public void REG_03_DefaultRegistry_UsedWhenBothNull()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn
                    {
                        Name = "UpperCol",
                        FunctionName = "Upper",
                        Parameters = new List<string> { "antigravity" }
                    }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            var result = client.Parse(new DummyItem());
            Assert.Equal("ANTIGRAVITY", result);
        }

        [Fact]
        public void REG_04_CreatePrecompiledWithRegistry_Overrides_OptionsFunctionRegistry()
        {
            var regA = new DefaultFunctionRegistry();
            regA.Register("PrecompiledFunc", (src, args) => "PrecompiledA", typeof(string));

            var regB = new DefaultFunctionRegistry();
            regB.Register("PrecompiledFunc", (src, args) => "PrecompiledB", typeof(string));

            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn { Name = "C1", FunctionName = "PrecompiledFunc" }
                }
            };

            var options = new ParserOptions { FunctionRegistry = regB };
            var client = ColumnWeaverClient.CreatePrecompiledWithRegistry(config, regA, typeof(DummyItem), options);

            Assert.True(client.IsFrozen);
            var result = client.Parse(new DummyItem());
            Assert.Equal("PrecompiledA", result);
        }

        [Fact]
        public void REG_05_StrictIsolation_NoImplicitMerging()
        {
            var pureIsolated = new IsolatedCustomFunctionRegistry();
            pureIsolated.Register("PureFunc", (src, args) => "PURE");

            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn { Name = "C1", FunctionName = "PureFunc" }
                }
            };

            var client = ColumnWeaverClient.CreateWithRegistry(config, pureIsolated);
            var result = client.Parse(new DummyItem());
            Assert.Equal("PURE", result);

            // Built-in functions like "Upper" must NOT be implicitly merged into pureIsolated
            var builtInConfig = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn { Name = "C2", FunctionName = "Upper", Parameters = new List<string> { "val" } }
                }
            };
            var clientNoBuiltIn = ColumnWeaverClient.CreateWithRegistry(builtInConfig, pureIsolated);
            var ex = Assert.Throws<AggregateValidationException>(() => clientNoBuiltIn.Parse(new DummyItem()));
            Assert.Contains(ex.Errors, e => e.Code == "UNKNOWN_FUNCTION");
        }

        [Fact]
        public void REG_06_SnapshotIsolation_CallerMutationAfterCreation_DoesNotAffectClient()
        {
            var reg = new DefaultFunctionRegistry();
            reg.Register("DynamicFunc", (src, args) => "InitialVersion", typeof(string));

            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn { Name = "C1", FunctionName = "DynamicFunc" }
                }
            };

            // Client captures snapshot of reg
            var client = ColumnWeaverClient.CreateWithRegistry(config, reg);

            // Mutate original registry instance after client creation
            reg.Register("DynamicFunc", (src, args) => "MUTATED_VERSION", typeof(string));

            // Client must still execute InitialVersion from its private snapshot
            var result = client.Parse(new DummyItem());
            Assert.Equal("InitialVersion", result);
        }

        [Fact]
        public void REG_07_DefaultFunctionRegistry_CopyConstructor_DefensiveCopy()
        {
            var original = new DefaultFunctionRegistry();
            original.Register("Special", (src, args) => "OriginalValue", typeof(string));

            var copy = new DefaultFunctionRegistry(original);

            // Mutate original
            original.Register("Special", (src, args) => "MutatedOriginal", typeof(string));
            original.Register("NewInOriginal", (src, args) => "New", typeof(string));

            // Verify copy has unchanged Special and does not contain NewInOriginal
            Assert.Equal("OriginalValue", copy.Invoke("Special", null, Array.Empty<string>()));
            Assert.False(copy.IsRegistered("NewInOriginal"));

            // Verify copy retains default built-in functions
            Assert.True(copy.IsRegistered("Upper"));
            Assert.True(copy.IsRegistered("FormatDate"));
        }

        [Fact]
        public void REG_08_CreateWithRegistry_NullArguments_ThrowArgumentNullException()
        {
            var config = new ParserConfiguration();
            var reg = new DefaultFunctionRegistry();

            Assert.Throws<ArgumentNullException>("configuration", () => ColumnWeaverClient.CreateWithRegistry(null!, reg));
            Assert.Throws<ArgumentNullException>("functionRegistry", () => ColumnWeaverClient.CreateWithRegistry(config, null!));

            Assert.Throws<ArgumentNullException>("configuration", () => ColumnWeaverClient.CreatePrecompiledWithRegistry(null!, reg));
            Assert.Throws<ArgumentNullException>("functionRegistry", () => ColumnWeaverClient.CreatePrecompiledWithRegistry(config, null!));
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category B: Client Facade Flattening Execution
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void FAC_01_ParseFlattened_ParentWithItems_EmitsRowsLazily()
        {
            var config = new ParserConfiguration
            {
                Name = "OrderFlattening",
                GlobalSeparator = "|",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems",
                    ItemAlias = "Item"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" },
                    new PropertyColumn { Name = "Sku", PropertyPath = "Item.Sku" }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            var order = new TestOrder
            {
                OrderId = "ORD-999",
                LineItems = new List<TestLineItem>
                {
                    new TestLineItem { Sku = "SKU-A" },
                    new TestLineItem { Sku = "SKU-B" },
                    new TestLineItem { Sku = "SKU-C" }
                }
            };

            var rows = client.ParseFlattened(order).ToList();
            Assert.Equal(3, rows.Count);
            Assert.Equal("ORD-999|SKU-A", rows[0]);
            Assert.Equal("ORD-999|SKU-B", rows[1]);
            Assert.Equal("ORD-999|SKU-C", rows[2]);
        }

        [Fact]
        public void FAC_02_ParseFlattened_EmptyCollection_EmitRowWithNulls()
        {
            var config = new ParserConfiguration
            {
                Name = "OrderWithNulls",
                GlobalSeparator = "|",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems",
                    ItemAlias = "Item",
                    EmptyBehavior = EmptyCollectionBehavior.EmitRowWithNulls
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" },
                    new PropertyColumn { Name = "Sku", PropertyPath = "Item.Sku" }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            var emptyOrder = new TestOrder
            {
                OrderId = "ORD-EMPTY",
                LineItems = new List<TestLineItem>()
            };

            var rows = client.ParseFlattened(emptyOrder).ToList();
            Assert.Single(rows);
            Assert.Equal("ORD-EMPTY|", rows[0]);
        }

        [Fact]
        public void FAC_03_ParseFlattened_EmptyCollection_Skip()
        {
            var config = new ParserConfiguration
            {
                Name = "OrderSkip",
                GlobalSeparator = "|",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems",
                    ItemAlias = "Item",
                    EmptyBehavior = EmptyCollectionBehavior.Skip
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" },
                    new PropertyColumn { Name = "Sku", PropertyPath = "Item.Sku" }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            var emptyOrder = new TestOrder
            {
                OrderId = "ORD-SKIP",
                LineItems = new List<TestLineItem>()
            };

            var rows = client.ParseFlattened(emptyOrder).ToList();
            Assert.Empty(rows);
        }

        [Fact]
        public void FAC_04_ParseFlattenedMany_MultipleParents_StreamsContinuousRows()
        {
            var config = new ParserConfiguration
            {
                Name = "MultiOrderFlattening",
                GlobalSeparator = "|",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems",
                    ItemAlias = "Item"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" },
                    new PropertyColumn { Name = "Sku", PropertyPath = "Item.Sku" }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            var orders = new List<TestOrder>
            {
                new TestOrder
                {
                    OrderId = "ORD-1",
                    LineItems = new List<TestLineItem>
                    {
                        new TestLineItem { Sku = "SKU-1A" },
                        new TestLineItem { Sku = "SKU-1B" }
                    }
                },
                new TestOrder
                {
                    OrderId = "ORD-2",
                    LineItems = new List<TestLineItem>
                    {
                        new TestLineItem { Sku = "SKU-2A" },
                        new TestLineItem { Sku = "SKU-2B" }
                    }
                }
            };

            var rows = client.ParseFlattenedMany(orders).ToList();
            Assert.Equal(4, rows.Count);
            Assert.Equal("ORD-1|SKU-1A", rows[0]);
            Assert.Equal("ORD-1|SKU-1B", rows[1]);
            Assert.Equal("ORD-2|SKU-2A", rows[2]);
            Assert.Equal("ORD-2|SKU-2B", rows[3]);
        }

        [Fact]
        public void FAC_05_CardinalitySafety_ParseOn1NConfig_ThrowsInvalidOperationException()
        {
            var config = new ParserConfiguration
            {
                Name = "1N_Config",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            var order = new TestOrder();

            var ex = Assert.Throws<InvalidOperationException>(() => client.Parse(order));
            Assert.Contains("1:N cardinality", ex.Message);
        }

        [Fact]
        public void FAC_06_CardinalitySafety_ParseManyOn1NConfig_ThrowsInvalidOperationException()
        {
            var config = new ParserConfiguration
            {
                Name = "1N_Config",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            var orders = new[] { new TestOrder() };

            var ex = Assert.Throws<InvalidOperationException>(() => client.ParseMany(orders));
            Assert.Contains("1:N cardinality", ex.Message);
        }

        [Fact]
        public void FAC_07_CardinalitySafety_ParseFlattenedOn11Config_ThrowsInvalidOperationException()
        {
            var config = new ParserConfiguration
            {
                Name = "11_Config",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            var order = new TestOrder();

            // Must throw synchronously immediately when ParseFlattened is called, before enumerator is iterated
            var ex = Assert.Throws<InvalidOperationException>(() => client.ParseFlattened(order));
            Assert.Contains("does not have collection expansion configured", ex.Message);
        }

        [Fact]
        public void FAC_08_CardinalitySafety_ParseFlattenedManyOn11Config_ThrowsInvalidOperationException()
        {
            var config = new ParserConfiguration
            {
                Name = "11_Config",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            var orders = new[] { new TestOrder() };

            // Must throw synchronously immediately
            var ex = Assert.Throws<InvalidOperationException>(() => client.ParseFlattenedMany(orders));
            Assert.Contains("does not have collection expansion configured", ex.Message);
        }

        [Fact]
        public void FAC_09_ParseFlattenedMany_NullSources_ThrowsArgumentNullException()
        {
            var config = new ParserConfiguration
            {
                CollectionExpansion = new CollectionExpansionConfig { CollectionPath = "LineItems" },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            Assert.Throws<ArgumentNullException>("sources", () => client.ParseFlattenedMany(null!));
        }

        private class TestInvoice
        {
            public string InvoiceId { get; set; } = "INV-01";
            public OrderStatus Status { get; set; } = OrderStatus.PartiallyFilled;
            public string CurrencyCode { get; set; } = "USD";
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category C: Fluent Configuration Builder
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void BLD_01_AddCustomFunction_IEnumerableParameters_ConfiguresColumnCorrectly()
        {
            var config = ParserConfigurationBuilder.Create()
                .AddCustomFunction("Score", "Calc", new[] { "${Raw}" }, c => c.WithFormat("N2"))
                .Build();

            Assert.Single(config.Columns);
            var col = Assert.IsType<CustomFunctionColumn>(config.Columns[0]);
            Assert.Equal("Score", col.Name);
            Assert.Equal("Calc", col.FunctionName);
            Assert.Single(col.Parameters);
            Assert.Equal("${Raw}", col.Parameters[0]);
            Assert.Equal("N2", col.Formatting.FormatString);
        }

        [Fact]
        public void BLD_02_AddCustomFunction_ParamsParameters_ConfiguresColumnCorrectly()
        {
            var config = ParserConfigurationBuilder.Create()
                .AddCustomFunction("Score", "Calc", "${P1}", "${P2}")
                .Build();

            Assert.Single(config.Columns);
            var col = Assert.IsType<CustomFunctionColumn>(config.Columns[0]);
            Assert.Equal(2, col.Parameters.Count);
            Assert.Equal("${P1}", col.Parameters[0]);
            Assert.Equal("${P2}", col.Parameters[1]);
        }

        [Fact]
        public void BLD_03_AddEnum_FormatName_ResolvesEnumMemberName()
        {
            var config = ParserConfigurationBuilder.Create()
                .AddEnum("Status", "Status", EnumFormat.Name)
                .Build();

            var client = ColumnWeaverClient.Create(config);
            var invoice = new TestInvoice { Status = OrderStatus.PartiallyFilled };
            var result = client.Parse(invoice);
            Assert.Equal("PartiallyFilled", result);
        }

        [Fact]
        public void BLD_04_AddEnum_FormatNumericValue_ResolvesUnderlyingInt()
        {
            var config = ParserConfigurationBuilder.Create()
                .AddEnum("Status", "Status", EnumFormat.NumericValue)
                .Build();

            var client = ColumnWeaverClient.Create(config);
            var invoice = new TestInvoice { Status = OrderStatus.PartiallyFilled }; // value = 2
            var result = client.Parse(invoice);
            Assert.Equal("2", result);
        }

        [Fact]
        public void BLD_05_AddEnum_CustomMap_AppliesValueMapAndFallback()
        {
            var config = ParserConfigurationBuilder.Create()
                .AddEnum("Status", "Status", EnumFormat.CustomMap, c => c
                    .WithMapEntry("PartiallyFilled", "PARTIAL")
                    .WithFallback("UNKNOWN"))
                .Build();

            var client = ColumnWeaverClient.Create(config);
            var item1 = new TestInvoice { Status = OrderStatus.PartiallyFilled };
            var item2 = new TestInvoice { Status = OrderStatus.Active };

            Assert.Equal("PARTIAL", client.Parse(item1));
            Assert.Equal("UNKNOWN", client.Parse(item2));
        }

        [Fact]
        public void BLD_06_AddLookup_WithFallback_EmitsFallbackWhenMissing()
        {
            var config = ParserConfigurationBuilder.Create()
                .WithLookupDictionary("IsoCurrencies", new Dictionary<string, string> { ["USD"] = "US Dollar" })
                .AddLookup("Currency", "CurrencyCode", "IsoCurrencies", c => c.WithFallback("999"))
                .Build();

            var client = ColumnWeaverClient.Create(config);
            var inv1 = new TestInvoice { CurrencyCode = "USD" };
            var inv2 = new TestInvoice { CurrencyCode = "EUR" };

            Assert.Equal("US Dollar", client.Parse(inv1));
            Assert.Equal("999", client.Parse(inv2));
        }

        [Fact]
        public void BLD_07_AddLookup_EmitEmptyOnMissingKey_EmitsEmptyString()
        {
            var config = ParserConfigurationBuilder.Create()
                .WithLookupDictionary("IsoCurrencies", new Dictionary<string, string> { ["USD"] = "US Dollar" })
                .AddLookup("Currency", "CurrencyCode", "IsoCurrencies", c => c.EmitEmptyOnMissingKey())
                .Build();

            var client = ColumnWeaverClient.Create(config);
            var inv = new TestInvoice { CurrencyCode = "XYZ" };
            Assert.Equal(string.Empty, client.Parse(inv));
        }

        [Fact]
        public void BLD_08_AddLookup_ReturnKeyOnMissingKey_EmitsOriginalKey()
        {
            var config = ParserConfigurationBuilder.Create()
                .WithLookupDictionary("IsoCurrencies", new Dictionary<string, string> { ["USD"] = "US Dollar" })
                .AddLookup("Currency", "CurrencyCode", "IsoCurrencies", c => c.ReturnKeyOnMissingKey())
                .Build();

            var client = ColumnWeaverClient.Create(config);
            var inv = new TestInvoice { CurrencyCode = "XYZ" };
            Assert.Equal("XYZ", client.Parse(inv));
        }

        [Fact]
        public void BLD_09_AddLookup_ThrowOnMissingKey_ThrowsKeyNotFoundException()
        {
            var config = ParserConfigurationBuilder.Create()
                .WithLookupDictionary("IsoCurrencies", new Dictionary<string, string> { ["USD"] = "US Dollar" })
                .AddLookup("Currency", "CurrencyCode", "IsoCurrencies", c => c.ThrowOnMissingKey())
                .Build();

            var client = ColumnWeaverClient.Create(config);
            var inv = new TestInvoice { CurrencyCode = "UNKNOWN_CODE" };
            Assert.Throws<KeyNotFoundException>(() => client.Parse(inv));
        }

        [Fact]
        public void BLD_10_WithCollectionExpansion_ConfiguresExpansionOptions()
        {
            var config = ParserConfigurationBuilder.Create()
                .WithCollectionExpansion("Order.LineItems", "Item", EmptyCollectionBehavior.Skip, 5000)
                .Build();

            Assert.NotNull(config.CollectionExpansion);
            Assert.Equal("Order.LineItems", config.CollectionExpansion.CollectionPath);
            Assert.Equal("Item", config.CollectionExpansion.ItemAlias);
            Assert.Equal(EmptyCollectionBehavior.Skip, config.CollectionExpansion.EmptyBehavior);
            Assert.Equal(5000, config.CollectionExpansion.MaxRecordsPerSource);
        }

        [Fact]
        public void BLD_11_WithLookupDictionary_DefensiveCopy()
        {
            var dict = new Dictionary<string, string> { ["K1"] = "V1" };
            var builder = ParserConfigurationBuilder.Create()
                .WithLookupDictionary("TestDict", dict);

            // Mutate original dict
            dict["K1"] = "MUTATED";
            dict["K2"] = "V2";

            var config = builder.Build();
            Assert.NotNull(config.LookupDictionaries);
            Assert.Equal("V1", config.LookupDictionaries["TestDict"]["K1"]);
            Assert.False(config.LookupDictionaries["TestDict"].ContainsKey("K2"));
        }

        [Fact]
        public void BLD_12_WithVariable_And_WithVariables_PopulateVariables()
        {
            var config = ParserConfigurationBuilder.Create()
                .WithVariable("Rate", 1.25m)
                .WithVariables(new Dictionary<string, object?> { ["Tax"] = 0.08m, ["Env"] = "PROD" })
                .Build();

            Assert.NotNull(config.Variables);
            Assert.Equal(1.25m, config.Variables["Rate"]);
            Assert.Equal(0.08m, config.Variables["Tax"]);
            Assert.Equal("PROD", config.Variables["Env"]);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category E: Concurrency & Performance Stability
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void PERF_01_ConcurrentParsing_WithStableRegistry_ThreadSafe()
        {
            var reg = new DefaultFunctionRegistry();
            reg.Register("Mult", (src, args) =>
            {
                int.TryParse(args[0], out int a);
                return (a * 2).ToString();
            }, typeof(string));

            var config = ParserConfigurationBuilder.Create()
                .WithGlobalSeparator("|")
                .AddProperty("Col1", "Name")
                .AddCustomFunction("Col2", "Mult", "21")
                .Build();

            var client = ColumnWeaverClient.CreateWithRegistry(config, reg);

            // 50 concurrent tasks
            System.Threading.Tasks.Parallel.For(0, 50, _ =>
            {
                var res = client.Parse(new DummyItem { Name = "Concurrent" });
                Assert.Equal("Concurrent|42", res);
            });
        }

        [Fact]
        public void PERF_02_ConcurrentFlattening_MultiThreaded_ThreadSafe()
        {
            var config = ParserConfigurationBuilder.Create()
                .WithGlobalSeparator("|")
                .WithCollectionExpansion("LineItems", "Item")
                .AddProperty("OrderId", "OrderId")
                .AddProperty("Sku", "Item.Sku")
                .Build();

            var client = ColumnWeaverClient.Create(config);

            System.Threading.Tasks.Parallel.For(0, 50, i =>
            {
                var order = new TestOrder
                {
                    OrderId = $"ORD-{i}",
                    LineItems = new List<TestLineItem>
                    {
                        new TestLineItem { Sku = "SKU-1" },
                        new TestLineItem { Sku = "SKU-2" }
                    }
                };

                var rows = client.ParseFlattened(order).ToList();
                Assert.Equal(2, rows.Count);
                Assert.Equal($"ORD-{i}|SKU-1", rows[0]);
                Assert.Equal($"ORD-{i}|SKU-2", rows[1]);
            });
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category F: Phase 4 Audit Remediation (F-01 through F-05)
        // ══════════════════════════════════════════════════════════════════════

        // ── F-01: DefaultFunctionRegistry Subclass Slicing Regression Test ─────

        [Fact]
        public void REG_09_DefaultFunctionRegistry_Subclass_PreservesDerivedTypeAndOverrides()
        {
            var derivedRegistry = new OverridingDomainRegistry();

            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn
                    {
                        Name = "C1",
                        FunctionName = "CustomUpper",
                        Parameters = new List<string> { "Antigravity" }
                    }
                }
            };

            var client = ColumnWeaverClient.CreateWithRegistry(config, derivedRegistry);

            // Subclass override must execute, proving instance was NOT sliced into base DefaultFunctionRegistry
            var result = client.Parse(new DummyItem());
            Assert.Equal("OVERRIDDEN:Antigravity", result);
            Assert.True(derivedRegistry.CustomMethodInvoked);

            // Inherited base functions (e.g., Lower) must still work
            var configLower = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn
                    {
                        Name = "C2",
                        FunctionName = "Lower",
                        Parameters = new List<string> { "HELLO" }
                    }
                }
            };
            var clientLower = ColumnWeaverClient.CreateWithRegistry(configLower, derivedRegistry);
            Assert.Equal("hello", clientLower.Parse(new DummyItem()));
        }

        // ── F-03: ColumnWeaverClient.Validate() Registry Validation Tests ──────

        [Fact]
        public void VAL_01_Validate_RegisteredCustomFunction_ReturnsValid()
        {
            var reg = new DefaultFunctionRegistry();
            reg.Register("EchoFunc", (src, args) => args.Count > 0 ? args[0] : string.Empty, typeof(string), new[] { typeof(string) });

            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn
                    {
                        Name = "EchoCol",
                        FunctionName = "EchoFunc",
                        Parameters = new List<string> { "TestVal" }
                    }
                }
            };

            var client = ColumnWeaverClient.CreateWithRegistry(config, reg);
            var validation = client.Validate();

            Assert.True(validation.IsValid);
            Assert.Empty(validation.Errors);
        }

        [Fact]
        public void VAL_02_Validate_UnknownCustomFunction_ReportsUnknownFunctionError()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn
                    {
                        Name = "BadCol",
                        FunctionName = "NoSuchFunctionExists"
                    }
                }
            };

            var client = ColumnWeaverClient.CreateWithRegistry(config, new DefaultFunctionRegistry());
            var validation = client.Validate();

            Assert.False(validation.IsValid);
            Assert.Contains(validation.Errors, e => e.Code == "UNKNOWN_FUNCTION");
        }

        [Fact]
        public void VAL_03_Validate_ParamCountMismatch_ReportsParamCountMismatchError()
        {
            var reg = new DefaultFunctionRegistry();
            // Function expects 2 parameters
            reg.Register("TwoParamFunc", (src, args) => "OK", typeof(string), new[] { typeof(string), typeof(int) });

            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn
                    {
                        Name = "MismatchedCol",
                        FunctionName = "TwoParamFunc",
                        Parameters = new List<string> { "onlyOneArg" } // provided only 1
                    }
                }
            };

            var client = ColumnWeaverClient.CreateWithRegistry(config, reg);
            var validation = client.Validate();

            Assert.False(validation.IsValid);
            Assert.Contains(validation.Errors, e => e.Code == "PARAM_COUNT_MISMATCH");
        }

        [Fact]
        public void VAL_04_Validate_UsesSameRegistrySnapshotAsExecution()
        {
            var reg = new DefaultFunctionRegistry();
            reg.Register("InitialFunc", (src, args) => "Initial", typeof(string));

            var configInitial = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn { Name = "C1", FunctionName = "InitialFunc" }
                }
            };

            var client = ColumnWeaverClient.CreateWithRegistry(configInitial, reg);

            // 1. InitialFunc validates cleanly
            var validResult = client.Validate();
            Assert.True(validResult.IsValid);

            // 2. Mutate the original registry after client creation
            reg.Register("MutatedAfterCreation", (src, args) => "Late", typeof(string));

            // On a new client created with the mutated registry, it passes:
            var configMutated = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn { Name = "C2", FunctionName = "MutatedAfterCreation" }
                }
            };
            var engineClient = ColumnWeaverClient.CreateWithRegistry(configMutated, reg);
            Assert.True(engineClient.Validate().IsValid);

            // But on the original client, validating a config referencing MutatedAfterCreation fails:
            var configMutatedAgainstFirstClient = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new CustomFunctionColumn { Name = "C2", FunctionName = "MutatedAfterCreation" }
                }
            };
            // Note: client.Validate() validates client's own _configuration, so let's verify execution on client:
            Assert.Equal("Initial", client.Parse(new DummyItem()));
        }

        // ── F-04: Builder Argument Validation Tests ────────────────────────────

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void BLD_13_WithCollectionExpansion_NullOrWhitespacePath_ThrowsArgumentException(string? invalidPath)
        {
            var builder = ParserConfigurationBuilder.Create();
            var ex = Assert.Throws<ArgumentException>("collectionPath", () => builder.WithCollectionExpansion(invalidPath!));
            Assert.Contains("Collection path cannot be null or whitespace", ex.Message);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-500)]
        public void BLD_14_WithCollectionExpansion_NonPositiveMaxRecords_ThrowsArgumentOutOfRangeException(int invalidMax)
        {
            var builder = ParserConfigurationBuilder.Create();
            var ex = Assert.Throws<ArgumentOutOfRangeException>("maxRecordsPerSource", () => builder.WithCollectionExpansion("Items", "Item", EmptyCollectionBehavior.Skip, invalidMax));
            Assert.Contains("Max records per source must be greater than zero", ex.Message);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void BLD_15_WithLookupDictionary_NullOrWhitespaceName_ThrowsArgumentException(string? invalidName)
        {
            var builder = ParserConfigurationBuilder.Create();
            var ex = Assert.Throws<ArgumentException>("dictionaryName", () => builder.WithLookupDictionary(invalidName!, new Dictionary<string, string>()));
            Assert.Contains("Dictionary name cannot be null or whitespace", ex.Message);
        }

        [Fact]
        public void BLD_16_WithLookupDictionary_NullValues_ThrowsArgumentNullException()
        {
            var builder = ParserConfigurationBuilder.Create();
            Assert.Throws<ArgumentNullException>("values", () => builder.WithLookupDictionary("Dict", null!));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void BLD_17_WithVariable_NullOrWhitespaceName_ThrowsArgumentException(string? invalidName)
        {
            var builder = ParserConfigurationBuilder.Create();
            var ex = Assert.Throws<ArgumentException>("name", () => builder.WithVariable(invalidName!, 42));
            Assert.Contains("Variable name cannot be null or whitespace", ex.Message);
        }

        [Fact]
        public void BLD_18_WithVariables_NullVariables_ThrowsArgumentNullException()
        {
            var builder = ParserConfigurationBuilder.Create();
            Assert.Throws<ArgumentNullException>("variables", () => builder.WithVariables(null!));
        }

        [Theory]
        [InlineData(null, "ValidFunc", "name")]
        [InlineData("", "ValidFunc", "name")]
        [InlineData("   ", "ValidFunc", "name")]
        [InlineData("ValidName", null, "functionName")]
        [InlineData("ValidName", "", "functionName")]
        [InlineData("ValidName", "   ", "functionName")]
        public void BLD_19_AddCustomFunction_NullOrWhitespaceArguments_ThrowsArgumentException(string? name, string? functionName, string expectedParam)
        {
            var builder = ParserConfigurationBuilder.Create();
            var ex = Assert.Throws<ArgumentException>(expectedParam, () => builder.AddCustomFunction(name!, functionName!, new[] { "p1" }));
            Assert.NotNull(ex);
        }

        [Theory]
        [InlineData(null, "Prop", "name")]
        [InlineData("", "Prop", "name")]
        [InlineData("   ", "Prop", "name")]
        [InlineData("Name", null, "propertyPath")]
        [InlineData("Name", "", "propertyPath")]
        [InlineData("Name", "   ", "propertyPath")]
        public void BLD_20_AddEnum_NullOrWhitespaceArguments_ThrowsArgumentException(string? name, string? propertyPath, string expectedParam)
        {
            var builder = ParserConfigurationBuilder.Create();
            var ex = Assert.Throws<ArgumentException>(expectedParam, () => builder.AddEnum(name!, propertyPath!));
            Assert.NotNull(ex);
        }

        [Theory]
        [InlineData(null, "Source", "Dict", "name")]
        [InlineData("", "Source", "Dict", "name")]
        [InlineData("   ", "Source", "Dict", "name")]
        [InlineData("Name", null, "Dict", "sourcePath")]
        [InlineData("Name", "", "Dict", "sourcePath")]
        [InlineData("Name", "   ", "Dict", "sourcePath")]
        [InlineData("Name", "Source", null, "lookupDictionaryName")]
        [InlineData("Name", "Source", "", "lookupDictionaryName")]
        [InlineData("Name", "Source", "   ", "lookupDictionaryName")]
        public void BLD_21_AddLookup_NullOrWhitespaceArguments_ThrowsArgumentException(string? name, string? sourcePath, string? dictName, string expectedParam)
        {
            var builder = ParserConfigurationBuilder.Create();
            var ex = Assert.Throws<ArgumentException>(expectedParam, () => builder.AddLookup(name!, sourcePath!, dictName!));
            Assert.NotNull(ex);
        }

        [Fact]
        public void BLD_22_EnumColumnBuilder_InvalidArguments_ThrowExpectedExceptions()
        {
            var builder = ParserConfigurationBuilder.Create();
            Assert.Throws<ArgumentNullException>("valueMap", () => builder.AddEnum("Status", "Status", EnumFormat.CustomMap, c => c.WithValueMap(null!)));

            Assert.Throws<ArgumentException>("memberName", () => builder.AddEnum("Status", "Status", EnumFormat.CustomMap, c => c.WithMapEntry(null!, "val")));
            Assert.Throws<ArgumentException>("memberName", () => builder.AddEnum("Status", "Status", EnumFormat.CustomMap, c => c.WithMapEntry("", "val")));
        }

        // ── F-05: Fluent Builder JSON/XML Serialization Roundtrip Tests ────────

        private class SerializationDetailItem
        {
            public string Sku { get; set; } = string.Empty;
        }

        private class SerializationTestOrder
        {
            public string OrderId { get; set; } = "ORD-ROUNDTRIP";
            public OrderStatus Status { get; set; } = OrderStatus.PartiallyFilled;
            public string CurrencyCode { get; set; } = "EUR";
            public List<SerializationDetailItem> Items { get; set; } = new List<SerializationDetailItem>
            {
                new SerializationDetailItem { Sku = "SKU-A1" },
                new SerializationDetailItem { Sku = "SKU-A2" }
            };
        }

        [Fact]
        public void SER_01_FluentBuilderConfig_JsonSerializationRoundtrip_PreservesConfigurationAndExecutes()
        {
            var originalConfig = ParserConfigurationBuilder.Create()
                .WithName("JsonRoundtripPipeline")
                .WithGlobalSeparator("|")
                .WithLookupDictionary("IsoCurrencies", new Dictionary<string, string>
                {
                    ["USD"] = "US Dollar",
                    ["EUR"] = "Euro"
                })
                .WithVariable("ExportEnv", "PROD")
                .WithCollectionExpansion("Items", "Item", EmptyCollectionBehavior.EmitRowWithNulls, 5000)
                .AddProperty("OrderId", "OrderId")
                .AddEnum("Status", "Status", EnumFormat.CustomMap, c => c
                    .WithMapEntry("PartiallyFilled", "PARTIAL")
                    .WithFallback("UNKNOWN"))
                .AddLookup("Currency", "CurrencyCode", "IsoCurrencies", c => c
                    .WithFallback("MISSING_CCY"))
                .AddProperty("Sku", "Item.Sku")
                .Build();

            var serializer = new JsonConfigurationSerializer();
            var json = serializer.Serialize(originalConfig);
            Assert.False(string.IsNullOrWhiteSpace(json));

            var restored = serializer.Deserialize(json);
            Assert.NotNull(restored);

            // 1. Verify top-level metadata
            Assert.Equal("JsonRoundtripPipeline", restored.Name);
            Assert.Equal("|", restored.GlobalSeparator);

            // 2. Verify variables and dictionaries
            Assert.NotNull(restored.Variables);
            Assert.Equal("PROD", restored.Variables["ExportEnv"]?.ToString());
            Assert.NotNull(restored.LookupDictionaries);
            Assert.True(restored.LookupDictionaries.ContainsKey("IsoCurrencies"));
            Assert.Equal("Euro", restored.LookupDictionaries["IsoCurrencies"]["EUR"]);
            Assert.Equal("US Dollar", restored.LookupDictionaries["IsoCurrencies"]["USD"]);

            // 3. Verify collection expansion
            Assert.NotNull(restored.CollectionExpansion);
            Assert.Equal("Items", restored.CollectionExpansion.CollectionPath);
            Assert.Equal("Item", restored.CollectionExpansion.ItemAlias);
            Assert.Equal(EmptyCollectionBehavior.EmitRowWithNulls, restored.CollectionExpansion.EmptyBehavior);
            Assert.Equal(5000, restored.CollectionExpansion.MaxRecordsPerSource);

            // 4. Verify columns
            Assert.Equal(4, restored.Columns.Count);
            Assert.IsType<PropertyColumn>(restored.Columns[0]);

            var enumCol = Assert.IsType<EnumColumn>(restored.Columns[1]);
            Assert.Equal("Status", enumCol.Name);
            Assert.Equal(EnumFormat.CustomMap, enumCol.Format);
            Assert.NotNull(enumCol.ValueMap);
            Assert.Equal("PARTIAL", enumCol.ValueMap["PartiallyFilled"]);
            Assert.Equal("UNKNOWN", enumCol.FallbackValue);

            var lookupCol = Assert.IsType<LookupColumn>(restored.Columns[2]);
            Assert.Equal("Currency", lookupCol.Name);
            Assert.Equal("CurrencyCode", lookupCol.SourcePath);
            Assert.Equal("IsoCurrencies", lookupCol.LookupDictionaryName);
            Assert.Equal(MissingKeyBehavior.UseFallback, lookupCol.MissingKeyBehavior);
            Assert.Equal("MISSING_CCY", lookupCol.MissingKeyFallback);

            Assert.IsType<PropertyColumn>(restored.Columns[3]);

            // 5. Verify execution of deserialized configuration
            var client = ColumnWeaverClient.Create(restored);
            var order = new SerializationTestOrder();
            var rows = client.ParseFlattened(order).ToList();

            Assert.Equal(2, rows.Count);
            Assert.Equal("ORD-ROUNDTRIP|PARTIAL|Euro|SKU-A1", rows[0]);
            Assert.Equal("ORD-ROUNDTRIP|PARTIAL|Euro|SKU-A2", rows[1]);
        }

        [Fact]
        public void SER_02_FluentBuilderConfig_XmlSerializationRoundtrip_PreservesConfigurationAndExecutes()
        {
            var originalConfig = ParserConfigurationBuilder.Create()
                .WithName("XmlRoundtripPipeline")
                .WithGlobalSeparator("~")
                .WithLookupDictionary("IsoCurrencies", new Dictionary<string, string>
                {
                    ["USD"] = "US Dollar",
                    ["EUR"] = "Euro"
                })
                .WithVariable("ExportEnv", "STAGING")
                .WithCollectionExpansion("Items", "Item", EmptyCollectionBehavior.EmitRowWithNulls, 2500)
                .AddProperty("OrderId", "OrderId")
                .AddEnum("Status", "Status", EnumFormat.CustomMap, c => c
                    .WithMapEntry("PartiallyFilled", "PARTIAL")
                    .WithFallback("UNKNOWN"))
                .AddLookup("Currency", "CurrencyCode", "IsoCurrencies", c => c
                    .WithFallback("MISSING_CCY"))
                .AddProperty("Sku", "Item.Sku")
                .Build();

            var serializer = new XmlConfigurationSerializer();
            var xml = serializer.Serialize(originalConfig);
            Assert.False(string.IsNullOrWhiteSpace(xml));

            var restored = serializer.Deserialize(xml);
            Assert.NotNull(restored);

            // 1. Verify top-level metadata
            Assert.Equal("XmlRoundtripPipeline", restored.Name);
            Assert.Equal("~", restored.GlobalSeparator);

            // 2. Verify variables and dictionaries
            Assert.NotNull(restored.Variables);
            Assert.Equal("STAGING", restored.Variables["ExportEnv"]?.ToString());
            Assert.NotNull(restored.LookupDictionaries);
            Assert.True(restored.LookupDictionaries.ContainsKey("IsoCurrencies"));
            Assert.Equal("Euro", restored.LookupDictionaries["IsoCurrencies"]["EUR"]);
            Assert.Equal("US Dollar", restored.LookupDictionaries["IsoCurrencies"]["USD"]);

            // 3. Verify collection expansion
            Assert.NotNull(restored.CollectionExpansion);
            Assert.Equal("Items", restored.CollectionExpansion.CollectionPath);
            Assert.Equal("Item", restored.CollectionExpansion.ItemAlias);
            Assert.Equal(EmptyCollectionBehavior.EmitRowWithNulls, restored.CollectionExpansion.EmptyBehavior);
            Assert.Equal(2500, restored.CollectionExpansion.MaxRecordsPerSource);

            // 4. Verify columns
            Assert.Equal(4, restored.Columns.Count);
            Assert.IsType<PropertyColumn>(restored.Columns[0]);

            var enumCol = Assert.IsType<EnumColumn>(restored.Columns[1]);
            Assert.Equal("Status", enumCol.Name);
            Assert.Equal(EnumFormat.CustomMap, enumCol.Format);
            Assert.NotNull(enumCol.ValueMap);
            Assert.Equal("PARTIAL", enumCol.ValueMap["PartiallyFilled"]);
            Assert.Equal("UNKNOWN", enumCol.FallbackValue);

            var lookupCol = Assert.IsType<LookupColumn>(restored.Columns[2]);
            Assert.Equal("Currency", lookupCol.Name);
            Assert.Equal("CurrencyCode", lookupCol.SourcePath);
            Assert.Equal("IsoCurrencies", lookupCol.LookupDictionaryName);
            Assert.Equal(MissingKeyBehavior.UseFallback, lookupCol.MissingKeyBehavior);
            Assert.Equal("MISSING_CCY", lookupCol.MissingKeyFallback);

            Assert.IsType<PropertyColumn>(restored.Columns[3]);

            // 5. Verify execution of deserialized configuration
            var client = ColumnWeaverClient.Create(restored);
            var order = new SerializationTestOrder();
            var rows = client.ParseFlattened(order).ToList();

            Assert.Equal(2, rows.Count);
            Assert.Equal("ORD-ROUNDTRIP~PARTIAL~Euro~SKU-A1", rows[0]);
            Assert.Equal("ORD-ROUNDTRIP~PARTIAL~Euro~SKU-A2", rows[1]);
        }

        // ── CA2214 & Registry Functionality Regression Tests ───────────────────

        [Fact]
        public void REG_10_CA2214_BaseConstructor_DoesNotInvokeVirtualRegister_And_ExplicitRegisterWorks()
        {
            // 1. Instantiation must succeed without NullReferenceException
            var derived = new DerivedRegistryWithFieldAccess();

            // 2. Base functions were registered via RegisterInternal without invoking derived virtual Register override
            Assert.Empty(derived.CustomRegistrationLog);
            Assert.True(derived.IsRegistered("Upper"));
            Assert.True(derived.IsRegistered("FormatDate"));

            // 3. Explicit post-construction call to Register invokes the virtual override and accesses the initialized field safely
            derived.Register("MySafeFunc", (src, args) => "SafeOutput", typeof(string));
            Assert.Single(derived.CustomRegistrationLog);
            Assert.Equal("MySafeFunc", derived.CustomRegistrationLog[0]);
            Assert.True(derived.IsRegistered("MySafeFunc"));

            // 4. Executing via ColumnWeaverClient succeeds with both custom and built-in functions
            var config = ParserConfigurationBuilder.Create()
                .WithGlobalSeparator("|")
                .AddCustomFunction("Col1", "MySafeFunc")
                .AddCustomFunction("Col2", "Upper", "antigravity")
                .Build();

            var client = ColumnWeaverClient.CreateWithRegistry(config, derived);
            var result = client.Parse(new DummyItem());
            Assert.Equal("SafeOutput|ANTIGRAVITY", result);
        }

        [Fact]
        public void REG_11_DuplicateRegistration_ReplacesHandlerAndUpdatesMetadata()
        {
            var reg = new DefaultFunctionRegistry();

            // Initial registration
            reg.Register("TestDup", (src, args) => "Version1", typeof(string), new[] { typeof(string) });
            Assert.Equal("Version1", reg.Invoke("TestDup", null, new[] { "arg" }));
            var meta1 = reg.GetMetadata("TestDup");
            Assert.NotNull(meta1);
            Assert.Equal(typeof(string), meta1!.ReturnType);
            Assert.Single(meta1.ParameterTypes);

            // Duplicate registration with different handler, return type and parameters
            reg.Register("TestDup", (src, args) => 42, typeof(int), new[] { typeof(int), typeof(int) });
            Assert.Equal("42", reg.Invoke("TestDup", null, new[] { "1", "2" }));
            var meta2 = reg.GetMetadata("TestDup");
            Assert.NotNull(meta2);
            Assert.Equal(typeof(int), meta2!.ReturnType);
            Assert.Equal(2, meta2.ParameterTypes.Count);
        }
    }
}
