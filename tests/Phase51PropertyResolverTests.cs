using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using ColumnWeaver.NET;
using ColumnWeaver.NET.Application.Abstractions;
using ColumnWeaver.NET.Application.Validation;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Interfaces;
using ColumnWeaver.NET.Core.Models;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.NET.Infrastructure;
using ColumnWeaver.NET.Infrastructure.PropertyResolution;
using ColumnWeaver.NET.Infrastructure.ExpressionEngine;
using Xunit;

namespace ColumnWeaver.NET.Tests
{
    public class Phase51PropertyResolverTests
    {
        #region Test Domain Classes & Spy Resolver

        public class SamplePoco
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public double Price { get; set; }
            public int Qty { get; set; }
            public SampleCustomerInfo? Customer { get; set; }
            public List<SamplePocoItem> Items { get; set; } = new List<SamplePocoItem>();
        }

        public class SampleCustomerInfo
        {
            public string City { get; set; } = string.Empty;
            public SampleAddressInfo? Address { get; set; }
        }

        public class SampleAddressInfo
        {
            public string PostalCode { get; set; } = string.Empty;
            public string? City { get; set; }
            public bool IsVerified { get; set; }
        }

        public class SampleAddressWithoutCity
        {
            public string PostalCode { get; set; } = string.Empty;
        }

        public class SampleCustomerWithAddressWithoutCity
        {
            public SampleAddressWithoutCity? Address { get; set; }
        }

        public class SamplePocoWithoutCityOnAddress
        {
            public SampleCustomerWithAddressWithoutCity? Customer { get; set; }
        }

        public enum SampleStatusEnum
        {
            Inactive = 0,
            Active = 1
        }

        public class SamplePocoWithEnumAndLookup
        {
            public int Id { get; set; }
            public string Code { get; set; } = string.Empty;
            public SampleStatusEnum Status { get; set; }
        }

        public class SamplePocoWithFlags
        {
            public bool IsActive { get; set; }
            public bool? NullableFlag { get; set; }
            public string? Status { get; set; }
        }

        public class SamplePocoItem
        {
            public string Sku { get; set; } = string.Empty;
            public decimal Amount { get; set; }
        }

        public class SpyPropertyResolver : IPropertyResolver
        {
            private readonly IPropertyResolver _inner;
            public int ResolveCallCount { get; private set; }
            public int CanResolveCallCount { get; private set; }
            public int ResolveTypeCallCount { get; private set; }
            public List<string> ResolvedPaths { get; } = new List<string>();

            public SpyPropertyResolver(IPropertyResolver? inner = null)
            {
                _inner = inner ?? new ReflectionPropertyResolver();
            }

            public object? Resolve(object source, string propertyPath)
            {
                ResolveCallCount++;
                ResolvedPaths.Add(propertyPath);
                return _inner.Resolve(source, propertyPath);
            }

            public bool CanResolve(Type sourceType, string propertyPath)
            {
                CanResolveCallCount++;
                return _inner.CanResolve(sourceType, propertyPath);
            }

            public Type? ResolveType(Type sourceType, string propertyPath)
            {
                ResolveTypeCallCount++;
                return _inner.ResolveType(sourceType, propertyPath);
            }
        }

        public class SpyExpressionEngine : IExpressionEngine
        {
            private readonly IExpressionEngine _inner;
            public int EvaluateRawCount { get; private set; }
            public int EvaluateConditionCount { get; private set; }
            public int EvaluateCount { get; private set; }
            public List<string> EvaluatedRawExpressions { get; } = new List<string>();

            public SpyExpressionEngine(IExpressionEngine inner)
            {
                _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            }

            public EngineCapabilities Capabilities => _inner.Capabilities;

            public string Evaluate(string expression, IExecutionContext context)
            {
                EvaluateCount++;
                return _inner.Evaluate(expression, context);
            }

            public object? EvaluateRaw(string expression, IExecutionContext context)
            {
                EvaluateRawCount++;
                EvaluatedRawExpressions.Add(expression);
                return _inner.EvaluateRaw(expression, context);
            }

            public bool EvaluateCondition(string conditionExpression, IExecutionContext context)
            {
                EvaluateConditionCount++;
                return _inner.EvaluateCondition(conditionExpression, context);
            }

            public bool ValidateExpression(string expression) => _inner.ValidateExpression(expression);

            public Func<IExecutionContext, object?>? CompileExpression(
                string expression, Type? sourceType, IReadOnlyList<int> dependencyIndexes,
                IReadOnlyDictionary<string, int>? variableIndexes = null,
                IReadOnlyDictionary<string, int>? columnIndexes = null,
                IReadOnlyList<object?>? variableValues = null)
                => _inner.CompileExpression(expression, sourceType, dependencyIndexes, variableIndexes, columnIndexes, variableValues);

            public Func<IExecutionContext, bool>? CompileCondition(
                string conditionExpression, Type? sourceType, IReadOnlyList<int> dependencyIndexes,
                IReadOnlyDictionary<string, int>? variableIndexes = null,
                IReadOnlyDictionary<string, int>? columnIndexes = null,
                IReadOnlyList<object?>? variableValues = null)
                => _inner.CompileCondition(conditionExpression, sourceType, dependencyIndexes, variableIndexes, columnIndexes, variableValues);
        }

        public class SimpleExecutionContext : IExecutionContext
        {
            public object? Source { get; set; }
            public object?[] Variables { get; set; } = Array.Empty<object?>();
            public object? GetResult(int index) => null;
            public string GetFormatted(int index) => string.Empty;
            public bool TryGetVariable(string name, out object? value)
            {
                value = null;
                return false;
            }
        }

        private static ParserConfiguration CreateSimpleConfig()
        {
            return new ParserConfiguration
            {
                Name = "SimpleConfig",
                GlobalSeparator = " | ",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "ID", Order = 0, PropertyPath = "Id" },
                    new PropertyColumn { Name = "Name", Order = 1, PropertyPath = "Name" }
                }
            };
        }

        #endregion

        #region Group 1: Default Compatibility & Public Factory Overloads

        [Fact]
        public void DefaultOptions_UsesReflectionPropertyResolver_AndParsesPocoEquivalently()
        {
            var config = CreateSimpleConfig();
            var sample = new SamplePoco { Id = 42, Name = "Alpha" };

            // Client created with default options
            var clientDefault = ColumnWeaverClient.Create(config);
            var resultDefault = clientDefault.Parse(sample);

            Assert.Equal("42 | Alpha", resultDefault);

            // Precompiled client
            var clientPrecompiled = ColumnWeaverClient.CreatePrecompiled(config, typeof(SamplePoco));
            var resultPrecompiled = clientPrecompiled.Parse(sample);

            Assert.Equal("42 | Alpha", resultPrecompiled);
        }

        [Fact]
        public void PublicFactoryOverloads_AllVariantsAcceptNullOrCustomOptionsWithoutAmbiguity()
        {
            var config = CreateSimpleConfig();
            var sample = new SamplePoco { Id = 10, Name = "Beta" };
            var registry = new DefaultFunctionRegistry();

            // 1. Create(config)
            var c1 = ColumnWeaverClient.Create(config);
            Assert.Equal("10 | Beta", c1.Parse(sample));

            // 2. Create(config, options: null)
            var c2 = ColumnWeaverClient.Create(config, (ParserOptions?)null);
            Assert.Equal("10 | Beta", c2.Parse(sample));

            // 3. Create(config, options)
            var c3 = ColumnWeaverClient.Create(config, new ParserOptions());
            Assert.Equal("10 | Beta", c3.Parse(sample));

            // 4. CreatePrecompiled(config, type)
            var c4 = ColumnWeaverClient.CreatePrecompiled(config, typeof(SamplePoco));
            Assert.Equal("10 | Beta", c4.Parse(sample));

            // 5. CreatePrecompiled(config, type, options: null)
            var c5 = ColumnWeaverClient.CreatePrecompiled(config, typeof(SamplePoco), (ParserOptions?)null);
            Assert.Equal("10 | Beta", c5.Parse(sample));

            // 6. CreatePrecompiled(config, type, options)
            var c6 = ColumnWeaverClient.CreatePrecompiled(config, typeof(SamplePoco), new ParserOptions());
            Assert.Equal("10 | Beta", c6.Parse(sample));

            // 7. CreateWithRegistry(config, registry)
            var c7 = ColumnWeaverClient.CreateWithRegistry(config, registry);
            Assert.Equal("10 | Beta", c7.Parse(sample));

            // 8. CreateWithRegistry(config, registry, options: null)
            var c8 = ColumnWeaverClient.CreateWithRegistry(config, registry, (ParserOptions?)null);
            Assert.Equal("10 | Beta", c8.Parse(sample));

            // 9. CreateWithRegistry(config, registry, options)
            var c9 = ColumnWeaverClient.CreateWithRegistry(config, registry, new ParserOptions());
            Assert.Equal("10 | Beta", c9.Parse(sample));

            // 10. CreatePrecompiledWithRegistry(config, registry, type)
            var c10 = ColumnWeaverClient.CreatePrecompiledWithRegistry(config, registry, typeof(SamplePoco));
            Assert.Equal("10 | Beta", c10.Parse(sample));

            // 11. CreatePrecompiledWithRegistry(config, registry, type, options: null)
            var c11 = ColumnWeaverClient.CreatePrecompiledWithRegistry(config, registry, typeof(SamplePoco), (ParserOptions?)null);
            Assert.Equal("10 | Beta", c11.Parse(sample));

            // 12. CreatePrecompiledWithRegistry(config, registry, type, options)
            var c12 = ColumnWeaverClient.CreatePrecompiledWithRegistry(config, registry, typeof(SamplePoco), new ParserOptions());
            Assert.Equal("10 | Beta", c12.Parse(sample));
        }

        #endregion

        #region Group 2: Custom Resolver Wiring & Lifecycle

        [Fact]
        public void CustomResolver_WiredViaParserOptions_IsInvokedDuringParsing()
        {
            var config = CreateSimpleConfig();
            var spy = new SpyPropertyResolver(new ReflectionPropertyResolver());
            var options = new ParserOptions { PropertyResolver = spy };

            var client = ColumnWeaverClient.Create(config, options);
            var sample = new SamplePoco { Id = 101, Name = "Gamma" };

            var result = client.Parse(sample);

            Assert.Equal("101 | Gamma", result);
            Assert.True(spy.ResolveCallCount >= 2, $"Expected at least 2 Resolve calls, actual: {spy.ResolveCallCount}");
            Assert.Contains("Id", spy.ResolvedPaths);
            Assert.Contains("Name", spy.ResolvedPaths);
        }

        [Fact]
        public void CustomResolver_WiredViaPrecompiledClient_IsInvokedDuringParsing()
        {
            var config = CreateSimpleConfig();
            var spy = new SpyPropertyResolver(new ReflectionPropertyResolver());
            var options = new ParserOptions { PropertyResolver = spy };

            var client = ColumnWeaverClient.CreatePrecompiled(config, typeof(SamplePoco), options);
            var sample = new SamplePoco { Id = 102, Name = "Delta" };

            var result = client.Parse(sample);

            Assert.Equal("102 | Delta", result);
            // Precompiled with non-default resolver compiles node-based pipeline using the resolver
            Assert.True(spy.ResolveCallCount >= 2);
        }

        [Fact]
        public void CustomResolver_PreservedAcrossCreateWithRegistryAndPrecompiled()
        {
            var config = CreateSimpleConfig();
            var spy1 = new SpyPropertyResolver(new ReflectionPropertyResolver());
            var spy2 = new SpyPropertyResolver(new ReflectionPropertyResolver());
            var registry = new DefaultFunctionRegistry();

            var clientInterpreted = ColumnWeaverClient.CreateWithRegistry(config, registry, new ParserOptions { PropertyResolver = spy1 });
            var clientPrecompiled = ColumnWeaverClient.CreatePrecompiledWithRegistry(config, registry, typeof(SamplePoco), new ParserOptions { PropertyResolver = spy2 });

            var sample = new SamplePoco { Id = 200, Name = "Epsilon" };

            Assert.Equal("200 | Epsilon", clientInterpreted.Parse(sample));
            Assert.True(spy1.ResolveCallCount >= 2);

            Assert.Equal("200 | Epsilon", clientPrecompiled.Parse(sample));
            Assert.True(spy2.ResolveCallCount >= 2);
        }

        [Fact]
        public void ParserOptionsClone_PreservesPropertyResolverReference()
        {
            var spy = new SpyPropertyResolver();
            var original = new ParserOptions
            {
                EnableDiagnostics = true,
                AllowWarnings = true,
                PropertyResolver = spy
            };

            var cloned = original.Clone();

            Assert.Same(spy, cloned.PropertyResolver);
            Assert.True(cloned.EnableDiagnostics);
            Assert.True(cloned.AllowWarnings);
        }

        [Fact]
        public void ClientValidate_ParticipatesWithConfiguredPropertyResolver()
        {
            var config = CreateSimpleConfig();
            var spy = new SpyPropertyResolver(new ReflectionPropertyResolver());
            var options = new ParserOptions { PropertyResolver = spy };

            var client = ColumnWeaverClient.CreatePrecompiled(config, typeof(SamplePoco), options);
            var validation = client.Validate();

            Assert.True(validation.IsValid);
            Assert.True(spy.CanResolveCallCount > 0, "Validation should have queried the resolver's CanResolve.");
        }

        #endregion

        #region Group 3: JObject Capabilities & Edge Cases

        [Fact]
        public void JObject_SimpleProperties_NestedDotPaths_AndIndexers()
        {
            var config = new ParserConfiguration
            {
                Name = "JObjectNavigation",
                GlobalSeparator = " | ",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "ID", Order = 0, PropertyPath = "id" },
                    new PropertyColumn { Name = "Title", Order = 1, PropertyPath = "title" },
                    new PropertyColumn { Name = "City", Order = 2, PropertyPath = "customer.address.city" },
                    new PropertyColumn { Name = "FirstItem", Order = 3, PropertyPath = "items[0].name" },
                    new PropertyColumn { Name = "SecondItem", Order = 4, PropertyPath = "items[1].name" }
                }
            };

            var json = JObject.Parse(@"{
                ""id"": 501,
                ""title"": ""Widget Order"",
                ""customer"": {
                    ""address"": {
                        ""city"": ""Seattle""
                    }
                },
                ""items"": [
                    { ""name"": ""Gear A"" },
                    { ""name"": ""Gear B"" }
                ]
            }");

            var options = new ParserOptions { PropertyResolver = new JObjectPropertyResolver() };
            var client = ColumnWeaverClient.Create(config, options);

            var result = client.Parse(json);
            Assert.Equal("501 | Widget Order | Seattle | Gear A | Gear B", result);
        }

        [Fact]
        public void JObject_MissingProperty_ExplicitNull_AndNullNestedObject_ReturnNullSafely()
        {
            var config = new ParserConfiguration
            {
                Name = "MissingAndNullTests",
                GlobalSeparator = " | ",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Missing", Order = 0, PropertyPath = "NonExistentField" },
                    new PropertyColumn { Name = "ExplicitNull", Order = 1, PropertyPath = "NullableField" },
                    new PropertyColumn { Name = "NestedUnderNull", Order = 2, PropertyPath = "NullCustomer.Address.City" }
                }
            };

            var json = JObject.Parse(@"{
                ""NullableField"": null,
                ""NullCustomer"": null
            }");

            var options = new ParserOptions { PropertyResolver = new JObjectPropertyResolver() };
            var client = ColumnWeaverClient.Create(config, options);

            // Parsing should succeed without throwing exceptions, emitting empty strings for nulls
            var result = client.Parse(json);
            Assert.Equal(" |  | ", result);

            // Directly verify resolver behavior
            var resolver = new JObjectPropertyResolver();
            Assert.Null(resolver.Resolve(json, "NonExistentField"));
            Assert.Null(resolver.Resolve(json, "NullableField"));
            Assert.Null(resolver.Resolve(json, "NullCustomer.Address.City"));
            Assert.Null(resolver.Resolve(json, ""));
            Assert.Null(resolver.Resolve(new object(), "id")); // Non-JToken source
        }

        [Fact]
        public void JObject_PrimitivesAndFormatStrings()
        {
            var config = new ParserConfiguration
            {
                Name = "PrimitivesAndFormats",
                GlobalSeparator = " | ",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "IntVal", Order = 0, PropertyPath = "intVal" },
                    new PropertyColumn
                    {
                        Name = "DblVal",
                        Order = 1,
                        PropertyPath = "dblVal",
                        Formatting = new FormattingOptions { FormatString = "F2" }
                    },
                    new PropertyColumn { Name = "BoolVal", Order = 2, PropertyPath = "boolVal" },
                    new PropertyColumn
                    {
                        Name = "DateVal",
                        Order = 3,
                        PropertyPath = "dateVal",
                        Formatting = new FormattingOptions { FormatString = "yyyy-MM-dd" }
                    }
                }
            };

            var json = JObject.Parse(@"{
                ""intVal"": 12345,
                ""dblVal"": 98.7654,
                ""boolVal"": true,
                ""dateVal"": ""2026-11-06T15:30:00Z""
            }");

            var options = new ParserOptions { PropertyResolver = new JObjectPropertyResolver() };
            var client = ColumnWeaverClient.Create(config, options);

            var result = client.Parse(json);
            Assert.Equal("12345 | 98.77 | True | 2026-11-06", result);
        }

        [Fact]
        public void JObject_EnumColumn_Name_Numeric_AndCustomMap()
        {
            var config = new ParserConfiguration
            {
                Name = "EnumTests",
                GlobalSeparator = " | ",
                Columns = new List<ColumnDefinition>
                {
                    new EnumColumn
                    {
                        Name = "EnumByName",
                        Order = 0,
                        PropertyPath = "status",
                        Format = EnumFormat.Name
                    },
                    new EnumColumn
                    {
                        Name = "EnumByNumber",
                        Order = 1,
                        PropertyPath = "statusCode",
                        Format = EnumFormat.NumericValue
                    },
                    new EnumColumn
                    {
                        Name = "EnumCustomMapped",
                        Order = 2,
                        PropertyPath = "status",
                        Format = EnumFormat.CustomMap,
                        ValueMap = new Dictionary<string, string>
                        {
                            ["Shipped"] = "Dispatched",
                            ["Pending"] = "Awaiting"
                        },
                        FallbackValue = "UnknownStatus"
                    }
                }
            };

            var json = JObject.Parse(@"{
                ""status"": ""Shipped"",
                ""statusCode"": 2
            }");

            var options = new ParserOptions { PropertyResolver = new JObjectPropertyResolver() };
            var client = ColumnWeaverClient.Create(config, options);

            var result = client.Parse(json);
            Assert.Equal("Shipped | 2 | Dispatched", result);
        }

        [Fact]
        public void JObject_LookupColumn_ResolvesKeyAndHandlesMissingBehaviors()
        {
            var config = new ParserConfiguration
            {
                Name = "LookupTests",
                GlobalSeparator = " | ",
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>
                {
                    ["CountryCodes"] = new Dictionary<string, string>
                    {
                        ["US"] = "United States",
                        ["IN"] = "India",
                        ["GB"] = "United Kingdom"
                    }
                },
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "CountryFound",
                        Order = 0,
                        SourcePath = "code",
                        LookupDictionaryName = "CountryCodes"
                    },
                    new LookupColumn
                    {
                        Name = "CountryFallback",
                        Order = 1,
                        SourcePath = "missingCode",
                        LookupDictionaryName = "CountryCodes",
                        MissingKeyBehavior = MissingKeyBehavior.UseFallback,
                        MissingKeyFallback = "UnknownCountry"
                    },
                    new LookupColumn
                    {
                        Name = "CountryReturnKey",
                        Order = 2,
                        SourcePath = "missingCode",
                        LookupDictionaryName = "CountryCodes",
                        MissingKeyBehavior = MissingKeyBehavior.ReturnKey
                    },
                    new LookupColumn
                    {
                        Name = "CountryEmitEmpty",
                        Order = 3,
                        SourcePath = "missingCode",
                        LookupDictionaryName = "CountryCodes",
                        MissingKeyBehavior = MissingKeyBehavior.EmitEmpty
                    }
                }
            };

            var json = JObject.Parse(@"{
                ""code"": ""IN"",
                ""missingCode"": ""ZZ""
            }");

            var options = new ParserOptions { PropertyResolver = new JObjectPropertyResolver() };
            var client = ColumnWeaverClient.Create(config, options);

            var result = client.Parse(json);
            Assert.Equal("India | UnknownCountry | ZZ | ", result);
        }

        [Fact]
        public void JObject_FormulaColumn_AndConditionalColumn()
        {
            var config = new ParserConfiguration
            {
                Name = "FormulasAndConditionals",
                GlobalSeparator = " | ",
                Variables = new Dictionary<string, object?>
                {
                    ["TaxRate"] = 0.10,
                    ["Discount"] = 5.0
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Price", Order = 0, PropertyPath = "price" },
                    new PropertyColumn { Name = "Qty", Order = 1, PropertyPath = "qty" },
                    new FormulaColumn
                    {
                        Name = "Gross",
                        Order = 2,
                        Expression = "price * qty",
                        Formatting = new FormattingOptions { FormatString = "F2" }
                    },
                    new FormulaColumn
                    {
                        Name = "WithVariable",
                        Order = 3,
                        Expression = "(price * qty * (1 + ${TaxRate})) - ${Discount}",
                        Formatting = new FormattingOptions { FormatString = "F2" }
                    },
                    new ConditionalColumn
                    {
                        Name = "Flag",
                        Order = 4,
                        ConditionExpression = "isActive",
                        TrueValue = "ACTIVE",
                        FalseValue = "INACTIVE"
                    }
                }
            };

            var json = JObject.Parse(@"{
                ""price"": 20.0,
                ""qty"": 3,
                ""isActive"": true
            }");

            var options = new ParserOptions { PropertyResolver = new JObjectPropertyResolver() };
            var client = ColumnWeaverClient.Create(config, options);

            var result = client.Parse(json);
            // Gross: 20.0 * 3 = 60.00
            // WithVariable: (60 * 1.10) - 5 = 66 - 5 = 61.00
            // Flag: isActive ? ACTIVE : INACTIVE = ACTIVE
            Assert.Equal("20 | 3 | 60.00 | 61.00 | ACTIVE", result);
        }

        [Fact]
        public void JObject_CollectionExpansion_1ToN_Flattening()
        {
            var config = new ParserConfiguration
            {
                Name = "CollectionExpansion",
                GlobalSeparator = " | ",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "lineItems",
                    EmptyBehavior = EmptyCollectionBehavior.EmitRowWithNulls
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", Order = 0, PropertyPath = "orderId" },
                    new PropertyColumn { Name = "CustomerName", Order = 1, PropertyPath = "customer.name" },
                    new PropertyColumn { Name = "ItemSku", Order = 2, PropertyPath = "Item.sku" },
                    new PropertyColumn { Name = "ItemQty", Order = 3, PropertyPath = "Item.qty" }
                }
            };

            var json = JObject.Parse(@"{
                ""orderId"": 9001,
                ""customer"": { ""name"": ""Globex Corp"" },
                ""lineItems"": [
                    { ""sku"": ""SKU-AAA"", ""qty"": 5 },
                    { ""sku"": ""SKU-BBB"", ""qty"": 2 }
                ]
            }");

            var options = new ParserOptions { PropertyResolver = new JObjectPropertyResolver() };
            var client = ColumnWeaverClient.Create(config, options);

            var flattened = client.ParseFlattened(json).ToList();

            Assert.Equal(2, flattened.Count);
            Assert.Equal("9001 | Globex Corp | SKU-AAA | 5", flattened[0]);
            Assert.Equal("9001 | Globex Corp | SKU-BBB | 2", flattened[1]);
        }

        [Fact]
        public void JObject_CollectionExpansion_EmptyAndNullCollections()
        {
            var configOmit = new ParserConfiguration
            {
                Name = "CollectionOmit",
                GlobalSeparator = " | ",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "lineItems",
                    EmptyBehavior = EmptyCollectionBehavior.Skip
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", Order = 0, PropertyPath = "orderId" },
                    new PropertyColumn { Name = "ItemSku", Order = 1, PropertyPath = "Item.sku" }
                }
            };

            var configEmit = new ParserConfiguration
            {
                Name = "CollectionEmit",
                GlobalSeparator = " | ",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "lineItems",
                    EmptyBehavior = EmptyCollectionBehavior.EmitRowWithNulls
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", Order = 0, PropertyPath = "orderId" },
                    new PropertyColumn { Name = "ItemSku", Order = 1, PropertyPath = "Item.sku" }
                }
            };

            var emptyJson = JObject.Parse(@"{ ""orderId"": 10, ""lineItems"": [] }");
            var nullJson = JObject.Parse(@"{ ""orderId"": 20, ""lineItems"": null }");

            var options = new ParserOptions { PropertyResolver = new JObjectPropertyResolver() };

            // OmitRow produces 0 rows
            var clientOmit = ColumnWeaverClient.Create(configOmit, options);
            Assert.Empty(clientOmit.ParseFlattened(emptyJson));
            Assert.Empty(clientOmit.ParseFlattened(nullJson));

            // EmitEmptyLine produces 1 row with root properties populated and child fields blank
            var clientEmit = ColumnWeaverClient.Create(configEmit, options);
            var emptyRows = clientEmit.ParseFlattened(emptyJson).ToList();
            Assert.Single(emptyRows);
            Assert.Equal("10 | ", emptyRows[0]);

            var nullRows = clientEmit.ParseFlattened(nullJson).ToList();
            Assert.Single(nullRows);
            Assert.Equal("20 | ", nullRows[0]);
        }

        [Fact]
        public void JObject_BatchParsing_ParseMany()
        {
            var config = CreateSimpleConfig();
            var j1 = JObject.Parse(@"{ ""Id"": 1, ""Name"": ""First"" }");
            var j2 = JObject.Parse(@"{ ""Id"": 2, ""Name"": ""Second"" }");
            var j3 = JObject.Parse(@"{ ""Id"": 3, ""Name"": ""Third"" }");

            var options = new ParserOptions { PropertyResolver = new JObjectPropertyResolver() };
            var client = ColumnWeaverClient.Create(config, options);

            var batch = new[] { j1, j2, j3 };
            var results = client.ParseMany(batch).ToList();

            Assert.Equal(3, results.Count);
            Assert.Equal("1 | First", results[0]);
            Assert.Equal("2 | Second", results[1]);
            Assert.Equal("3 | Third", results[2]);
        }

        #endregion

        #region Group 4: Performance Verification

        private readonly Xunit.Abstractions.ITestOutputHelper _output;

        public Phase51PropertyResolverTests(Xunit.Abstractions.ITestOutputHelper output)
        {
            _output = output;
        }

        public class ThrowingMissingPropertyResolver : IPropertyResolver
        {
            private readonly JObjectPropertyResolver _inner = new JObjectPropertyResolver();

            public object? Resolve(object source, string propertyPath)
            {
                if (source is JToken jToken)
                {
                    var token = jToken.SelectToken(propertyPath);
                    if (token == null)
                        throw new ArgumentException($"Missing property '{propertyPath}'");
                    return token is JValue jv ? jv.Value : token;
                }
                return null;
            }

            public bool CanResolve(Type sourceType, string propertyPath) => typeof(JToken).IsAssignableFrom(sourceType);
            public Type? ResolveType(Type sourceType, string propertyPath) => typeof(object);
        }

        [Fact]
        public void PerformanceVerification_POCO_vs_JObject_vs_MissingProperties()
        {
            const int Iterations = 50000;

            var config = new ParserConfiguration
            {
                Name = "PerfConfig",
                GlobalSeparator = " | ",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Id", Order = 0, PropertyPath = "Id" },
                    new PropertyColumn { Name = "Name", Order = 1, PropertyPath = "Name" },
                    new PropertyColumn { Name = "Price", Order = 2, PropertyPath = "Price", Formatting = new FormattingOptions { FormatString = "F2" } },
                    new PropertyColumn { Name = "City", Order = 3, PropertyPath = "Customer.City" }
                }
            };

            var samplePoco = new SamplePoco
            {
                Id = 101,
                Name = "Widget Pro",
                Price = 49.99,
                Customer = new SampleCustomerInfo { City = "Seattle" }
            };

            var sampleJson = JObject.Parse(@"{
                ""Id"": 101,
                ""Name"": ""Widget Pro"",
                ""Price"": 49.99,
                ""Customer"": { ""City"": ""Seattle"" }
            }");

            var missingJson = JObject.Parse(@"{
                ""Id"": 101
            }");

            var configWithMissing = new ParserConfiguration
            {
                Name = "PerfConfigMissing",
                GlobalSeparator = " | ",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Id", Order = 0, PropertyPath = "Id" },
                    new PropertyColumn { Name = "Missing1", Order = 1, PropertyPath = "NonExistent1" },
                    new PropertyColumn { Name = "Missing2", Order = 2, PropertyPath = "NonExistent2" },
                    new PropertyColumn { Name = "Missing3", Order = 3, PropertyPath = "NonExistent3" },
                    new PropertyColumn { Name = "Missing4", Order = 4, PropertyPath = "NonExistent4" },
                    new PropertyColumn { Name = "Missing5", Order = 5, PropertyPath = "NonExistent5" }
                }
            };

            // 1. POCO with FastRowExecutor
            var clientPoco = ColumnWeaverClient.CreatePrecompiled(config, typeof(SamplePoco));
            // Warmup
            for (int i = 0; i < 500; i++) clientPoco.Parse(samplePoco);

            var swPoco = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < Iterations; i++)
            {
                clientPoco.Parse(samplePoco);
            }
            swPoco.Stop();
            double pocoMs = swPoco.Elapsed.TotalMilliseconds;
            double pocoOpsPerSec = Iterations / swPoco.Elapsed.TotalSeconds;

            // 2. JObject with JObjectPropertyResolver
            var jOpt = new ParserOptions { PropertyResolver = new JObjectPropertyResolver() };
            var clientJObject = ColumnWeaverClient.Create(config, jOpt);
            // Warmup
            for (int i = 0; i < 500; i++) clientJObject.Parse(sampleJson);

            var swJObject = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < Iterations; i++)
            {
                clientJObject.Parse(sampleJson);
            }
            swJObject.Stop();
            double jObjectMs = swJObject.Elapsed.TotalMilliseconds;
            double jObjectOpsPerSec = Iterations / swJObject.Elapsed.TotalSeconds;

            // 3. JObject with missing properties (Safe null return)
            var clientMissingSafe = ColumnWeaverClient.Create(configWithMissing, jOpt);
            // Warmup
            for (int i = 0; i < 500; i++) clientMissingSafe.Parse(missingJson);

            var swMissingSafe = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < Iterations; i++)
            {
                clientMissingSafe.Parse(missingJson);
            }
            swMissingSafe.Stop();
            double missingSafeMs = swMissingSafe.Elapsed.TotalMilliseconds;
            double missingSafeOpsPerSec = Iterations / swMissingSafe.Elapsed.TotalSeconds;

            // 4. JObject with throwing resolver (1,000 iterations to measure exception cost)
            const int ThrowIterations = 1000;
            var clientThrowing = ColumnWeaverClient.Create(configWithMissing, new ParserOptions { PropertyResolver = new ThrowingMissingPropertyResolver() });
            var swThrowing = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < ThrowIterations; i++)
            {
                clientThrowing.Parse(missingJson);
            }
            swThrowing.Stop();
            double throwingMs = swThrowing.Elapsed.TotalMilliseconds;
            double throwingOpsPerSec = ThrowIterations / swThrowing.Elapsed.TotalSeconds;

            _output.WriteLine("==========================================================================");
            _output.WriteLine("COLUMNWEAVER.NET V3.0 PHASE 5.1 EMPIRICAL BENCHMARK RESULTS (50k iterations)");
            _output.WriteLine("==========================================================================");
            _output.WriteLine($"1. POCO (FastRowExecutor):        {pocoMs:F2} ms | {pocoOpsPerSec:N0} ops/sec");
            _output.WriteLine($"2. JObject (Node-based pipeline): {jObjectMs:F2} ms | {jObjectOpsPerSec:N0} ops/sec");
            _output.WriteLine($"3. JObject Missing Props (Safe):  {missingSafeMs:F2} ms | {missingSafeOpsPerSec:N0} ops/sec");
            _output.WriteLine($"4. JObject Missing (Throwing):    {throwingMs:F2} ms | {throwingOpsPerSec:N0} ops/sec ({ThrowIterations} iters)");
            _output.WriteLine($"   Exception overhead factor:     {missingSafeOpsPerSec / throwingOpsPerSec:F1}x speedup by eliminating exceptions");
            _output.WriteLine("==========================================================================");

            Assert.True(pocoOpsPerSec > 0);
            Assert.True(jObjectOpsPerSec > 0);
            Assert.True(missingSafeOpsPerSec > throwingOpsPerSec);
        }

        #endregion

        #region Group 5: F-01 LambdaExpressionEngine Fallback Avoidance Regression Tests

        [Fact]
        public void LambdaEngine_ExistingNonNullClrProperty_DoesNotInvokeFallbackNCalc()
        {
            var resolver = new ColumnWeaver.NET.Infrastructure.PropertyResolution.ReflectionPropertyResolver();
            var ncalc = new NCalcExpressionEngine(resolver);
            var spy = new SpyExpressionEngine(ncalc);
            var engine = new LambdaExpressionEngine(spy);

            var poco = new SamplePoco { Id = 1, Name = "Alpha" };
            var ctx = new SimpleExecutionContext { Source = poco };

            var val = engine.EvaluateRaw("Name", ctx);

            Assert.Equal("Alpha", val);
            Assert.Equal(0, spy.EvaluateRawCount);
        }

        [Fact]
        public void LambdaEngine_ExistingNullValuedClrProperty_DoesNotInvokeFallbackNCalc()
        {
            var resolver = new ColumnWeaver.NET.Infrastructure.PropertyResolution.ReflectionPropertyResolver();
            var ncalc = new NCalcExpressionEngine(resolver);
            var spy = new SpyExpressionEngine(ncalc);
            var engine = new LambdaExpressionEngine(spy);

            var poco = new SamplePoco { Id = 2, Customer = null };
            var ctx = new SimpleExecutionContext { Source = poco };

            var val = engine.EvaluateRaw("Customer", ctx);

            Assert.Null(val);
            Assert.Equal(0, spy.EvaluateRawCount);
        }

        [Fact]
        public void LambdaEngine_MissingClrProperty_InvokesFallbackNCalc()
        {
            var resolver = new ColumnWeaver.NET.Infrastructure.PropertyResolution.ReflectionPropertyResolver();
            var ncalc = new NCalcExpressionEngine(resolver);
            var spy = new SpyExpressionEngine(ncalc);
            var engine = new LambdaExpressionEngine(spy);

            var poco = new SamplePoco { Id = 3 };
            var ctx = new SimpleExecutionContext { Source = poco };

            int beforeCount = spy.EvaluateRawCount;
            Assert.ThrowsAny<Exception>(() => engine.EvaluateRaw("NonExistentProperty", ctx));
            Assert.True(spy.EvaluateRawCount > beforeCount);
        }

        [Fact]
        public void LambdaEngine_NestedClrProperty_CustomerAddressCity_AllFiveScenarios()
        {
            var resolver = new ColumnWeaver.NET.Infrastructure.PropertyResolution.ReflectionPropertyResolver();
            var ncalc = new NCalcExpressionEngine(resolver);
            var spy = new SpyExpressionEngine(ncalc);
            var engine = new LambdaExpressionEngine(spy);

            // Scenario 1: Customer.Address.City where Customer is null
            var poco1 = new SamplePoco { Id = 1, Customer = null };
            var ctx1 = new SimpleExecutionContext { Source = poco1 };

            var val1 = engine.EvaluateRaw("Customer.Address.City", ctx1);
            Assert.Null(val1);
            Assert.Equal(0, spy.EvaluateRawCount);

            var cond1 = engine.EvaluateCondition("Customer.Address.City", ctx1);
            Assert.False(cond1);
            Assert.Equal(0, spy.EvaluateConditionCount);
            Assert.Equal(0, spy.EvaluateRawCount);

            // Scenario 2: Customer.Address.City where Customer exists but Address is null
            var poco2 = new SamplePoco
            {
                Id = 2,
                Customer = new SampleCustomerInfo { Address = null }
            };
            var ctx2 = new SimpleExecutionContext { Source = poco2 };

            var val2 = engine.EvaluateRaw("Customer.Address.City", ctx2);
            Assert.Null(val2);
            Assert.Equal(0, spy.EvaluateRawCount);

            var cond2 = engine.EvaluateCondition("Customer.Address.City", ctx2);
            Assert.False(cond2);
            Assert.Equal(0, spy.EvaluateConditionCount);
            Assert.Equal(0, spy.EvaluateRawCount);

            // Scenario 3: Customer.Address.City where all objects exist and City is null
            var poco3 = new SamplePoco
            {
                Id = 3,
                Customer = new SampleCustomerInfo { Address = new SampleAddressInfo { City = null } }
            };
            var ctx3 = new SimpleExecutionContext { Source = poco3 };

            var val3 = engine.EvaluateRaw("Customer.Address.City", ctx3);
            Assert.Null(val3);
            Assert.Equal(0, spy.EvaluateRawCount);

            var cond3 = engine.EvaluateCondition("Customer.Address.City", ctx3);
            Assert.False(cond3);
            Assert.Equal(0, spy.EvaluateConditionCount);
            Assert.Equal(0, spy.EvaluateRawCount);

            // Scenario 4: Customer.Address.City where the declared Address type does not contain City
            var poco4 = new SamplePocoWithoutCityOnAddress
            {
                Customer = new SampleCustomerWithAddressWithoutCity
                {
                    Address = new SampleAddressWithoutCity { PostalCode = "12345" }
                }
            };
            var ctx4 = new SimpleExecutionContext { Source = poco4 };

            int rawBefore4 = spy.EvaluateRawCount;
            Assert.ThrowsAny<Exception>(() => engine.EvaluateRaw("Customer.Address.City", ctx4));
            Assert.True(spy.EvaluateRawCount > rawBefore4);

            int condBefore4 = spy.EvaluateConditionCount;
            Assert.ThrowsAny<Exception>(() => engine.EvaluateCondition("Customer.Address.City", ctx4));
            Assert.True(spy.EvaluateConditionCount > condBefore4 || spy.EvaluateRawCount > rawBefore4);

            // Scenario 4b: where Customer is null on SamplePocoWithoutCityOnAddress (declared type metadata still inspected!)
            var poco4b = new SamplePocoWithoutCityOnAddress { Customer = null };
            var ctx4b = new SimpleExecutionContext { Source = poco4b };
            int rawBefore4b = spy.EvaluateRawCount;
            Assert.ThrowsAny<Exception>(() => engine.EvaluateRaw("Customer.Address.City", ctx4b));
            Assert.True(spy.EvaluateRawCount > rawBefore4b);

            // Scenario 5: Valid nested property with a non-null value
            var poco5 = new SamplePoco
            {
                Id = 5,
                Customer = new SampleCustomerInfo { Address = new SampleAddressInfo { City = "Zurich", IsVerified = true } }
            };
            var ctx5 = new SimpleExecutionContext { Source = poco5 };

            int rawBefore5 = spy.EvaluateRawCount;
            var val5 = engine.EvaluateRaw("Customer.Address.City", ctx5);
            Assert.Equal("Zurich", val5);
            Assert.Equal(rawBefore5, spy.EvaluateRawCount);

            int condBefore5 = spy.EvaluateConditionCount;
            var cond5Bool = engine.EvaluateCondition("Customer.Address.IsVerified", ctx5);
            Assert.True(cond5Bool);
            Assert.Equal(condBefore5, spy.EvaluateConditionCount);
            Assert.Equal(rawBefore5, spy.EvaluateRawCount);
        }

        [Fact]
        public void LambdaEngine_NestedJObject_EquivalentFiveScenarios()
        {
            var resolver = new JObjectPropertyResolver();
            var ncalc = new NCalcExpressionEngine(resolver);
            var spy = new SpyExpressionEngine(ncalc);
            var engine = new LambdaExpressionEngine(spy);

            // JObject 1: customer is null
            var j1 = JObject.Parse(@"{ ""customer"": null }");
            var ctx1 = new SimpleExecutionContext { Source = j1 };
            int b1 = spy.EvaluateRawCount;
            var val1 = engine.EvaluateRaw("customer.address.city", ctx1);
            Assert.Null(val1);
            Assert.True(spy.EvaluateRawCount > b1);

            int cb1 = spy.EvaluateConditionCount;
            var cond1 = engine.EvaluateCondition("customer.address.city", ctx1);
            Assert.False(cond1);
            Assert.True(spy.EvaluateConditionCount > cb1 || spy.EvaluateRawCount > b1);

            // JObject 2: customer exists but address is null
            var j2 = JObject.Parse(@"{ ""customer"": { ""address"": null } }");
            var ctx2 = new SimpleExecutionContext { Source = j2 };
            int b2 = spy.EvaluateRawCount;
            var val2 = engine.EvaluateRaw("customer.address.city", ctx2);
            Assert.Null(val2);
            Assert.True(spy.EvaluateRawCount > b2);

            var cond2 = engine.EvaluateCondition("customer.address.city", ctx2);
            Assert.False(cond2);

            // JObject 3: customer and address exist, city is explicit null
            var j3 = JObject.Parse(@"{ ""customer"": { ""address"": { ""city"": null } } }");
            var ctx3 = new SimpleExecutionContext { Source = j3 };
            int b3 = spy.EvaluateRawCount;
            var val3 = engine.EvaluateRaw("customer.address.city", ctx3);
            Assert.Null(val3);
            Assert.True(spy.EvaluateRawCount > b3);

            var cond3 = engine.EvaluateCondition("customer.address.city", ctx3);
            Assert.False(cond3);

            // JObject 4: customer and address exist, but city is missing from address object
            var j4 = JObject.Parse(@"{ ""customer"": { ""address"": { ""zip"": ""12345"" } } }");
            var ctx4 = new SimpleExecutionContext { Source = j4 };
            int b4 = spy.EvaluateRawCount;
            var val4 = engine.EvaluateRaw("customer.address.city", ctx4);
            Assert.Null(val4);
            Assert.True(spy.EvaluateRawCount > b4);

            var cond4 = engine.EvaluateCondition("customer.address.city", ctx4);
            Assert.False(cond4);

            // JObject 5: valid nested property with non-null value
            var j5 = JObject.Parse(@"{ ""customer"": { ""address"": { ""city"": ""Zurich"", ""isVerified"": true } } }");
            var ctx5 = new SimpleExecutionContext { Source = j5 };
            int b5 = spy.EvaluateRawCount;
            var val5 = engine.EvaluateRaw("customer.address.city", ctx5);
            Assert.Equal("Zurich", val5);
            Assert.True(spy.EvaluateRawCount > b5);

            var cond5 = engine.EvaluateCondition("customer.address.isVerified", ctx5);
            Assert.True(cond5);
        }

        [Fact]
        public void LambdaEngine_NestedClrProperty_NullFinalValue_DoesNotInvokeFallbackNCalc()
        {
            var resolver = new ColumnWeaver.NET.Infrastructure.PropertyResolution.ReflectionPropertyResolver();
            var ncalc = new NCalcExpressionEngine(resolver);
            var spy = new SpyExpressionEngine(ncalc);
            var engine = new LambdaExpressionEngine(spy);

            // Case A: Customer is non-null, but Address is null
            var pocoA = new SamplePoco
            {
                Id = 4,
                Customer = new SampleCustomerInfo { City = "Berlin", Address = null }
            };
            var ctxA = new SimpleExecutionContext { Source = pocoA };

            var valA = engine.EvaluateRaw("Customer.Address.PostalCode", ctxA);
            Assert.Null(valA);
            Assert.Equal(0, spy.EvaluateRawCount);

            // Case B: Root Customer is null
            var pocoB = new SamplePoco { Id = 5, Customer = null };
            var ctxB = new SimpleExecutionContext { Source = pocoB };

            var valB = engine.EvaluateRaw("Customer.Address.PostalCode", ctxB);
            Assert.Null(valB);
            Assert.Equal(0, spy.EvaluateRawCount);
        }

        [Fact]
        public void LambdaEngine_NestedClrProperty_MissingIntermediateProperty_InvokesFallbackNCalc()
        {
            var resolver = new ColumnWeaver.NET.Infrastructure.PropertyResolution.ReflectionPropertyResolver();
            var ncalc = new NCalcExpressionEngine(resolver);
            var spy = new SpyExpressionEngine(ncalc);
            var engine = new LambdaExpressionEngine(spy);

            var poco = new SamplePoco { Id = 6, Customer = null };
            var ctx = new SimpleExecutionContext { Source = poco };

            int before = spy.EvaluateRawCount;
            Assert.ThrowsAny<Exception>(() => engine.EvaluateRaw("Customer.BogusMiddle.PostalCode", ctx));
            Assert.True(spy.EvaluateRawCount > before);
        }

        [Fact]
        public void LambdaEngine_JObject_NonNull_ExplicitNull_AndMissing_InvokeFallbackNCalc()
        {
            var resolver = new JObjectPropertyResolver();
            var ncalc = new NCalcExpressionEngine(resolver);
            var spy = new SpyExpressionEngine(ncalc);
            var engine = new LambdaExpressionEngine(spy);

            var jObj = JObject.Parse(@"{ ""title"": ""TestTitle"", ""explicitNull"": null }");
            var ctx = new SimpleExecutionContext { Source = jObj };

            // Non-null JObject property
            var r1 = engine.EvaluateRaw("title", ctx);
            Assert.Equal("TestTitle", r1);
            Assert.Equal(1, spy.EvaluateRawCount);

            // Explicit null JObject property
            var r2 = engine.EvaluateRaw("explicitNull", ctx);
            Assert.Null(r2);
            Assert.Equal(2, spy.EvaluateRawCount);

            // Missing JObject property
            var r3 = engine.EvaluateRaw("missingField", ctx);
            Assert.Null(r3);
            Assert.Equal(3, spy.EvaluateRawCount);
        }

        [Fact]
        public void LambdaEngine_EvaluateCondition_ClrBooleansAndNulls_HandledWithoutNCalc()
        {
            var resolver = new ColumnWeaver.NET.Infrastructure.PropertyResolution.ReflectionPropertyResolver();
            var ncalc = new NCalcExpressionEngine(resolver);
            var spy = new SpyExpressionEngine(ncalc);
            var engine = new LambdaExpressionEngine(spy);

            var pocoActive = new SamplePocoWithFlags { IsActive = true, NullableFlag = true, Status = "True" };
            var ctxActive = new SimpleExecutionContext { Source = pocoActive };

            Assert.True(engine.EvaluateCondition("IsActive", ctxActive));
            Assert.Equal(0, spy.EvaluateConditionCount);
            Assert.Equal(0, spy.EvaluateRawCount);

            var pocoInactive = new SamplePocoWithFlags { IsActive = false, NullableFlag = false, Status = "False" };
            var ctxInactive = new SimpleExecutionContext { Source = pocoInactive };

            Assert.False(engine.EvaluateCondition("IsActive", ctxInactive));
            Assert.Equal(0, spy.EvaluateConditionCount);
            Assert.Equal(0, spy.EvaluateRawCount);

            var pocoNulls = new SamplePocoWithFlags { IsActive = false, NullableFlag = null, Status = null };
            var ctxNulls = new SimpleExecutionContext { Source = pocoNulls };

            // Null boolean property evaluates to false without invoking NCalc
            Assert.False(engine.EvaluateCondition("NullableFlag", ctxNulls));
            Assert.Equal(0, spy.EvaluateConditionCount);
            Assert.Equal(0, spy.EvaluateRawCount);

            // Null string property evaluates to false without invoking NCalc
            Assert.False(engine.EvaluateCondition("Status", ctxNulls));
            Assert.Equal(0, spy.EvaluateConditionCount);
            Assert.Equal(0, spy.EvaluateRawCount);
        }

        #endregion

        #region Group 6: F-03 Edge Cases & Batch Flattening Tests

        [Fact]
        public void JObject_LookupColumn_ThrowsOnMissingKey_WhenConfiguredWithThrowException()
        {
            var config = new ParserConfiguration
            {
                Name = "LookupThrowConfig",
                GlobalSeparator = " | ",
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>
                {
                    ["StatusMap"] = new Dictionary<string, string>
                    {
                        ["ACT"] = "Active",
                        ["INA"] = "Inactive"
                    }
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Id", Order = 0, PropertyPath = "id" },
                    new LookupColumn
                    {
                        Name = "Status",
                        Order = 1,
                        SourcePath = "statusCode",
                        LookupDictionaryName = "StatusMap",
                        MissingKeyBehavior = MissingKeyBehavior.ThrowException
                    }
                }
            };

            var validJson = JObject.Parse(@"{ ""id"": 1, ""statusCode"": ""ACT"" }");
            var missingKeyJson = JObject.Parse(@"{ ""id"": 2, ""statusCode"": ""UNKNOWN_CODE"" }");

            var options = new ParserOptions { PropertyResolver = new JObjectPropertyResolver() };
            var client = ColumnWeaverClient.Create(config, options);

            // Valid key parses successfully
            Assert.Equal("1 | Active", client.Parse(validJson));

            // Missing key throws KeyNotFoundException
            var ex = Assert.Throws<KeyNotFoundException>(() => client.Parse(missingKeyJson));
            Assert.Contains("UNKNOWN_CODE", ex.Message);
        }

        [Fact]
        public void JObject_CollectionExpansion_ThrowsOnEmptyCollection_WhenConfiguredWithThrowException()
        {
            var config = new ParserConfiguration
            {
                Name = "CollectionThrowConfig",
                GlobalSeparator = " | ",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "lineItems",
                    EmptyBehavior = EmptyCollectionBehavior.ThrowException
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", Order = 0, PropertyPath = "orderId" },
                    new PropertyColumn { Name = "Sku", Order = 1, PropertyPath = "Item.sku" }
                }
            };

            var options = new ParserOptions { PropertyResolver = new JObjectPropertyResolver() };
            var client = ColumnWeaverClient.Create(config, options);

            var emptyListJson = JObject.Parse(@"{ ""orderId"": 10, ""lineItems"": [] }");
            var nullListJson = JObject.Parse(@"{ ""orderId"": 20, ""lineItems"": null }");
            var missingListJson = JObject.Parse(@"{ ""orderId"": 30 }");

            // Empty array throws InvalidOperationException
            Assert.Throws<InvalidOperationException>(() => client.ParseFlattened(emptyListJson).ToList());

            // Null array throws InvalidOperationException
            Assert.Throws<InvalidOperationException>(() => client.ParseFlattened(nullListJson).ToList());

            // Missing array property throws InvalidOperationException
            Assert.Throws<InvalidOperationException>(() => client.ParseFlattened(missingListJson).ToList());
        }

        [Fact]
        public void JObject_CollectionExpansion_ParseFlattenedMany_CorrectRecordsAndCounts()
        {
            var config = new ParserConfiguration
            {
                Name = "BatchFlatteningConfig",
                GlobalSeparator = " | ",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "items",
                    EmptyBehavior = EmptyCollectionBehavior.EmitRowWithNulls
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", Order = 0, PropertyPath = "orderId" },
                    new PropertyColumn { Name = "Customer", Order = 1, PropertyPath = "customer" },
                    new PropertyColumn { Name = "Sku", Order = 2, PropertyPath = "Item.sku" },
                    new PropertyColumn { Name = "Qty", Order = 3, PropertyPath = "Item.qty" }
                }
            };

            var order1 = JObject.Parse(@"{
                ""orderId"": ""ORD-01"",
                ""customer"": ""Acme"",
                ""items"": [
                    { ""sku"": ""A1"", ""qty"": 2 },
                    { ""sku"": ""A2"", ""qty"": 4 }
                ]
            }");

            var order2 = JObject.Parse(@"{
                ""orderId"": ""ORD-02"",
                ""customer"": ""BetaCorp"",
                ""items"": [
                    { ""sku"": ""B1"", ""qty"": 10 }
                ]
            }");

            var order3 = JObject.Parse(@"{
                ""orderId"": ""ORD-03"",
                ""customer"": ""Gamma"",
                ""items"": [
                    { ""sku"": ""C1"", ""qty"": 1 },
                    { ""sku"": ""C2"", ""qty"": 3 },
                    { ""sku"": ""C3"", ""qty"": 5 }
                ]
            }");

            var batch = new[] { order1, order2, order3 };
            var options = new ParserOptions { PropertyResolver = new JObjectPropertyResolver() };
            var client = ColumnWeaverClient.Create(config, options);

            var flattened = client.ParseFlattenedMany(batch).ToList();

            // Total rows: 2 + 1 + 3 = 6
            Assert.Equal(6, flattened.Count);
            Assert.Equal("ORD-01 | Acme | A1 | 2", flattened[0]);
            Assert.Equal("ORD-01 | Acme | A2 | 4", flattened[1]);
            Assert.Equal("ORD-02 | BetaCorp | B1 | 10", flattened[2]);
            Assert.Equal("ORD-03 | Gamma | C1 | 1", flattened[3]);
            Assert.Equal("ORD-03 | Gamma | C2 | 3", flattened[4]);
            Assert.Equal("ORD-03 | Gamma | C3 | 5", flattened[5]);
        }

        #endregion

        #region Group 7: F-04 Resolver Optimization Guard Tests

        [Fact]
        public void CustomResolverNamedReflectionPropertyResolver_InDifferentNamespace_IsNotBypassed()
        {
            var config = new ParserConfiguration
            {
                Name = "GuardConfig",
                GlobalSeparator = " | ",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Name", Order = 0, PropertyPath = "Name" }
                }
            };

            var customResolver = new ColumnWeaver.NET.Tests.CustomResolvers.ReflectionPropertyResolver();
            var options = new ParserOptions { PropertyResolver = customResolver };

            // Precompiled client with sourceType: previously, string.Equals(type.Name, "ReflectionPropertyResolver")
            // would match and compile FastRowExecutor / direct property getters, bypassing customResolver.
            // With CanUseCompiledReflectionAccessors checking FullName & Assembly, customResolver is invoked!
            var client = ColumnWeaverClient.CreatePrecompiled(config, typeof(SamplePoco), options);
            var poco = new SamplePoco { Name = "OriginalAlpha" };

            var result = client.Parse(poco);

            Assert.Equal("CUSTOM_RESOLVER_INTERCEPTED", result);
            Assert.True(customResolver.ResolveCount > 0);
        }

        [Fact]
        public void StandardReflectionPropertyResolver_UsesCompiledFastPath()
        {
            var config = new ParserConfiguration
            {
                Name = "DefaultGuardConfig",
                GlobalSeparator = " | ",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Name", Order = 0, PropertyPath = "Name" }
                }
            };

            var standardResolver = new ColumnWeaver.NET.Infrastructure.PropertyResolution.ReflectionPropertyResolver();
            var options = new ParserOptions { PropertyResolver = standardResolver };

            var client = ColumnWeaverClient.CreatePrecompiled(config, typeof(SamplePoco), options);
            var poco = new SamplePoco { Name = "OriginalAlpha" };

            var result = client.Parse(poco);

            Assert.Equal("OriginalAlpha", result);
        }

        [Fact]
        public void CustomResolver_EnumAndLookupColumns_AreNotBypassedByCompiledGetters()
        {
            var config = new ParserConfiguration
            {
                Name = "CustomResolverAllColumns",
                GlobalSeparator = " | ",
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>
                {
                    ["Codes"] = new Dictionary<string, string>
                    {
                        ["CUSTOM_INTERCEPTED_CODE"] = "ResolvedMappedValue"
                    }
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Prop", Order = 0, PropertyPath = "Code" },
                    new EnumColumn { Name = "EnumCol", Order = 1, PropertyPath = "Status", Format = EnumFormat.Name },
                    new LookupColumn
                    {
                        Name = "LookupCol",
                        Order = 2,
                        SourcePath = "Code",
                        LookupDictionaryName = "Codes",
                        MissingKeyBehavior = MissingKeyBehavior.ReturnKey
                    }
                }
            };

            var spyResolver = new SpyPropertyResolver(new ColumnWeaver.NET.Infrastructure.PropertyResolution.ReflectionPropertyResolver());
            var options = new ParserOptions { PropertyResolver = spyResolver };

            // Precompiled client with sourceType: verify that compiled getters do NOT bypass spyResolver!
            var client = ColumnWeaverClient.CreatePrecompiled(config, typeof(SamplePocoWithEnumAndLookup), options);
            var poco = new SamplePocoWithEnumAndLookup
            {
                Id = 1,
                Code = "CUSTOM_INTERCEPTED_CODE",
                Status = SampleStatusEnum.Active
            };

            var result = client.Parse(poco);

            // Spy resolver MUST have been invoked for every column that resolves properties
            Assert.True(spyResolver.ResolveCallCount >= 3);
            Assert.Contains("Code", spyResolver.ResolvedPaths);
            Assert.Contains("Status", spyResolver.ResolvedPaths);
            Assert.Equal("CUSTOM_INTERCEPTED_CODE | Active | ResolvedMappedValue", result);
        }

        [Fact]
        public void CustomResolver_FastRowExecutor_IsNeverUsedForCustomResolvers()
        {
            var config = new ParserConfiguration
            {
                Name = "FastRowGuardConfig",
                GlobalSeparator = " | ",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Col1", Order = 0, PropertyPath = "Code" },
                    new PropertyColumn { Name = "Col2", Order = 1, PropertyPath = "Id" }
                }
            };

            var spyResolver = new SpyPropertyResolver(new ColumnWeaver.NET.Infrastructure.PropertyResolution.ReflectionPropertyResolver());
            var options = new ParserOptions { PropertyResolver = spyResolver };

            var client = ColumnWeaverClient.CreatePrecompiled(config, typeof(SamplePocoWithEnumAndLookup), options);
            var poco = new SamplePocoWithEnumAndLookup { Id = 99, Code = "XYZ" };

            // When FastRowExecutor is enabled, it generates IL / expressions that bypass IPropertyResolver.Resolve.
            // Because CanUseCompiledReflectionAccessors returns false for spyResolver, FastRowExecutor is disabled,
            // and spyResolver.Resolve is called for both columns on every single item.
            client.Parse(poco);
            Assert.Equal(2, spyResolver.ResolveCallCount);

            client.Parse(poco);
            Assert.Equal(4, spyResolver.ResolveCallCount);
        }

        #endregion
    }
}

namespace ColumnWeaver.NET.Tests.CustomResolvers
{
    public class ReflectionPropertyResolver : IPropertyResolver
    {
        public int ResolveCount { get; private set; }

        public object? Resolve(object? source, string propertyPath)
        {
            ResolveCount++;
            return "CUSTOM_RESOLVER_INTERCEPTED";
        }

        public bool CanResolve(Type sourceType, string propertyPath) => true;

        public Type? ResolveType(Type sourceType, string propertyPath) => typeof(string);
    }
}
