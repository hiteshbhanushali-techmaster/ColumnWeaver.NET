using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ColumnWeaver.Extensions.DependencyInjection;
using ColumnWeaver.NET;
using ColumnWeaver.NET.Core.Enums;
using ColumnWeaver.NET.Core.ParserConfiguration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

#if NET10_0_OR_GREATER
using ColumnWeaver.Extensions.AspNetCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
#endif

namespace ColumnWeaver.NET.Tests
{
    public class Phase52AspNetCoreTests
    {
        public class OrderModel
        {
            public int Id { get; set; }
            public string Customer { get; set; } = string.Empty;
            public decimal Amount { get; set; }
            public List<OrderItemModel> Items { get; set; } = new List<OrderItemModel>();
        }

        public class OrderItemModel
        {
            public string Sku { get; set; } = string.Empty;
            public int Quantity { get; set; }
            public decimal Price { get; set; }
        }

        private static ParserConfiguration CreateCsvConfig(string name = "OrdersCsv")
        {
            return ParserConfigurationBuilder.Create()
                .WithName(name)
                .WithGlobalSeparator(",")
                .AddProperty("Id", "Id")
                .AddProperty("Customer", "Customer")
                .AddProperty("Amount", "Amount")
                .Build();
        }

        private static ParserConfiguration CreateFixedWidthConfig(string name = "OrdersFixed")
        {
            return ParserConfigurationBuilder.Create()
                .WithName(name)
                .AddProperty("Id", "Id", c => c.WithPadding(6, PaddingAlignment.Right))
                .AddProperty("Customer", "Customer", c => c.WithPadding(12, PaddingAlignment.Left))
                .AddProperty("Amount", "Amount", c => c.WithPadding(8, PaddingAlignment.Right))
                .Build();
        }

        private static ParserConfiguration CreateExpandedConfig(string name = "OrdersExpanded")
        {
            return ParserConfigurationBuilder.Create()
                .WithName(name)
                .WithGlobalSeparator(",")
                .AddProperty("OrderId", "Id")
                .AddProperty("Customer", "Customer")
                .AddProperty("Sku", "Item.Sku")
                .AddProperty("Qty", "Item.Quantity")
                .WithCollectionExpansion("Items")
                .Build();
        }

        #region Dependency Injection Tests (net48 & net8.0)

        [Fact]
        public void AddColumnWeaver_ResolvesFactoryAndRegistersSchemas()
        {
            var services = new ServiceCollection();
            services.AddColumnWeaver(builder =>
            {
                builder.AddConfiguration("OrdersCsv", CreateCsvConfig());
            });

            var sp = services.BuildServiceProvider();
            var factory = sp.GetRequiredService<IColumnWeaverFactory>();
            Assert.NotNull(factory);

            var client = factory.GetClient("OrdersCsv");
            Assert.NotNull(client);

            var order = new OrderModel { Id = 101, Customer = "Acme Corp", Amount = 250.50m };
            var output = client.Parse(order);
            Assert.Equal("101,Acme Corp,250.50", output);
        }

        [Fact]
        public void AddColumnWeaver_SupportsDefaultConfiguration()
        {
            var services = new ServiceCollection();
            services.AddColumnWeaver(builder =>
            {
                builder.AddConfiguration("OrdersCsv", CreateCsvConfig());
                builder.SetDefaultConfiguration("OrdersCsv");
            });

            var sp = services.BuildServiceProvider();
            var factory = sp.GetRequiredService<IColumnWeaverFactory>();

            // Parameterless GetClient() resolves default
            var client = factory.GetClient();
            Assert.NotNull(client);

            var order = new OrderModel { Id = 102, Customer = "Beta LLC", Amount = 99.00m };
            var output = client.Parse(order);
            Assert.Equal("102,Beta LLC,99.00", output);

            // Typed parameterless GetClient<TSource>()
            var typedClient = factory.GetClient<OrderModel>();
            Assert.NotNull(typedClient);
            Assert.Equal("102,Beta LLC,99.00", typedClient.Parse(order));
        }

        [Fact]
        public void AddColumnWeaver_CachesClientsThreadSafely()
        {
            var services = new ServiceCollection();
            services.AddColumnWeaver(builder =>
            {
                builder.AddConfiguration("OrdersCsv", CreateCsvConfig());
            });

            var sp = services.BuildServiceProvider();
            var factory = sp.GetRequiredService<IColumnWeaverFactory>();

            var client1 = factory.GetClient("OrdersCsv");
            var client2 = factory.GetClient("OrdersCsv");
            Assert.Same(client1, client2);

            var typedClient1 = factory.GetClient<OrderModel>("OrdersCsv");
            var typedClient2 = factory.GetClient<OrderModel>("OrdersCsv");
            Assert.Same(typedClient1, typedClient2);
        }

        [Fact]
        public void AddColumnWeaver_ThrowsKeyNotFoundForUnregisteredSchema()
        {
            var services = new ServiceCollection();
            services.AddColumnWeaver(builder =>
            {
                builder.AddConfiguration("SchemaA", CreateCsvConfig("SchemaA"));
            });

            var sp = services.BuildServiceProvider();
            var factory = sp.GetRequiredService<IColumnWeaverFactory>();

            var ex = Assert.Throws<KeyNotFoundException>(() => factory.GetClient("NonExistent"));
            Assert.Contains("NonExistent", ex.Message);
            Assert.Contains("SchemaA", ex.Message);
        }

        [Fact]
        public void AddColumnWeaver_MissingSchemaAndNoDefault_ThrowsArgumentException()
        {
            var services = new ServiceCollection();
            services.AddColumnWeaver(builder =>
            {
                // Empty - no default configuration set
            });

            var sp = services.BuildServiceProvider();
            var factory = sp.GetRequiredService<IColumnWeaverFactory>();

            Assert.Throws<ArgumentException>(() => factory.GetClient(null));
        }

        [Fact]
        public void AddColumnWeaver_SupportsJsonAndXmlConfigurationStrings()
        {
            var jsonSerializer = new ColumnWeaver.NET.Infrastructure.Serialization.JsonConfigurationSerializer();
            var xmlSerializer = new ColumnWeaver.NET.Infrastructure.Serialization.XmlConfigurationSerializer();

            var sourceConfigJson = CreateCsvConfig("JsonOrders");
            var sourceConfigXml = ParserConfigurationBuilder.Create()
                .WithName("XmlOrders")
                .WithGlobalSeparator("|")
                .AddProperty("Id", "Id")
                .AddProperty("Customer", "Customer")
                .Build();

            var json = jsonSerializer.Serialize(sourceConfigJson);
            var xml = xmlSerializer.Serialize(sourceConfigXml);

            var services = new ServiceCollection();
            services.AddColumnWeaver(builder =>
            {
                builder.AddConfigurationFromJson("JsonOrders", json);
                builder.AddConfigurationFromXml("XmlOrders", xml);
            });

            var sp = services.BuildServiceProvider();
            var factory = sp.GetRequiredService<IColumnWeaverFactory>();

            var jsonClient = factory.GetClient("JsonOrders");
            var xmlClient = factory.GetClient("XmlOrders");

            var order = new OrderModel { Id = 500, Customer = "Universal", Amount = 0m };
            Assert.Equal("500,Universal,0", jsonClient.Parse(order));
            Assert.Equal("500|Universal", xmlClient.Parse(order));
        }

        [Fact]
        public void AddColumnWeaver_ConfigurationSnapshot_PreventsCrossClientMutationHazard()
        {
            var services = new ServiceCollection();
            var config = CreateCsvConfig("OrdersCsv");
            services.AddColumnWeaver(builder =>
            {
                builder.AddConfiguration("OrdersCsv", config);
            });

            // Mutate the original configuration object AFTER registration
            config.GlobalSeparator = "|";

            var sp = services.BuildServiceProvider();
            var factory = sp.GetRequiredService<IColumnWeaverFactory>();
            var client = factory.GetClient<OrderModel>("OrdersCsv");

            // Client must retain the separator that was configured at registration time (",")
            var order = new OrderModel { Id = 101, Customer = "Acme Corp", Amount = 99.50m };
            var output = client.Parse(order);
            Assert.Equal("101,Acme Corp,99.50", output);
        }

        #endregion

        #if NET10_0_OR_GREATER

        #region ASP.NET Core Formatter Tests (net10.0)

        private static OutputFormatterWriteContext CreateContext(
            HttpContext httpContext,
            Type? objectType,
            object? payload)
        {
            return new OutputFormatterWriteContext(
                httpContext,
                (s, e) => new StreamWriter(s, e),
                objectType,
                payload);
        }

        [Fact]
        public void OutputFormatter_CanWriteType_RejectsPrimitivesAndAcceptsComplexModels()
        {
            var formatter = new ColumnWeaverOutputFormatter();

            Assert.False(formatter.CanWriteResult(CreateContext(new DefaultHttpContext(), typeof(int), 42)));
            Assert.False(formatter.CanWriteResult(CreateContext(new DefaultHttpContext(), typeof(string), "hello")));
            Assert.False(formatter.CanWriteResult(CreateContext(new DefaultHttpContext(), typeof(DateTime), DateTime.UtcNow)));
            Assert.False(formatter.CanWriteResult(CreateContext(new DefaultHttpContext(), typeof(Guid), Guid.NewGuid())));

            // ColumnWeaverResult always allowed
            var cwrContext = CreateContext(
                new DefaultHttpContext(),
                typeof(ColumnWeaverResult<OrderModel>),
                new ColumnWeaverResult<OrderModel>(new List<OrderModel>()));

            Assert.True(formatter.CanWriteResult(cwrContext));
        }

        [Fact]
        public void OutputFormatter_CanWriteResult_MatchesBySchemaAttribute()
        {
            var formatter = new ColumnWeaverOutputFormatter();
            var httpContext = new DefaultHttpContext();
            var endpoint = new Endpoint(
                _ => Task.CompletedTask,
                new EndpointMetadataCollection(new ColumnWeaverSchemaAttribute("OrdersCsv")),
                "TestEndpoint");
            httpContext.SetEndpoint(endpoint);

            var context = CreateContext(httpContext, typeof(List<OrderModel>), new List<OrderModel>());

            Assert.True(formatter.CanWriteResult(context));
        }

        [Fact]
        public void OutputFormatter_CanWriteResult_MatchesByQueryString()
        {
            var formatter = new ColumnWeaverOutputFormatter();
            var httpContext = new DefaultHttpContext();
            httpContext.Request.QueryString = new QueryString("?schema=OrdersCsv");

            var context = CreateContext(httpContext, typeof(List<OrderModel>), new List<OrderModel>());

            Assert.True(formatter.CanWriteResult(context));
        }

        [Fact]
        public void OutputFormatter_CanWriteResult_MatchesExplicitAcceptHeader()
        {
            var formatter = new ColumnWeaverOutputFormatter();
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers.Accept = "text/csv";

            var context = CreateContext(httpContext, typeof(List<OrderModel>), new List<OrderModel>());

            Assert.True(formatter.CanWriteResult(context));
        }

        [Fact]
        public void OutputFormatter_CanWriteResult_RejectsWildcardWhenNoSchemaSpecified()
        {
            var formatter = new ColumnWeaverOutputFormatter();
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers.Accept = "*/*";

            var context = CreateContext(httpContext, typeof(List<OrderModel>), new List<OrderModel>());

            // Should not hijack standard JSON formatters for */* requests without schema indicator
            Assert.False(formatter.CanWriteResult(context));
        }

        [Fact]
        public void OutputFormatter_CanWriteResult_MatchesParameterizedContentType()
        {
            var formatter = new ColumnWeaverOutputFormatter();
            var httpContext = new DefaultHttpContext();
            var context = CreateContext(httpContext, typeof(List<OrderModel>), new List<OrderModel>());
            context.ContentType = "text/csv; charset=utf-8";

            Assert.True(formatter.CanWriteResult(context));
        }

        [Fact]
        public void OutputFormatter_CanWriteResult_MatchesExplicitResultInHttpContextItems()
        {
            var formatter = new ColumnWeaverOutputFormatter();
            var httpContext = new DefaultHttpContext();
            httpContext.Items[ColumnWeaverResult.HttpContextItemExplicitResultKey] = true;

            var context = CreateContext(httpContext, typeof(List<OrderModel>), new List<OrderModel>());

            Assert.True(formatter.CanWriteResult(context));
        }

        [Fact]
        public async Task OutputFormatter_WriteResponseBodyAsync_DeduplicatesCharset()
        {
            var services = new ServiceCollection();
            services.AddColumnWeaver(builder =>
            {
                builder.AddConfiguration("OrdersCsv", CreateCsvConfig());
                builder.SetDefaultConfiguration("OrdersCsv");
            });
            var sp = services.BuildServiceProvider();

            var formatter = new ColumnWeaverOutputFormatter();
            var httpContext = new DefaultHttpContext { RequestServices = sp };
            var responseBody = new MemoryStream();
            httpContext.Response.Body = responseBody;

            var context = CreateContext(httpContext, typeof(List<OrderModel>), new List<OrderModel> { new OrderModel { Id = 1, Customer = "Alice", Amount = 10m } });
            context.ContentType = "text/csv; charset=utf-8";

            await formatter.WriteResponseBodyAsync(context, Encoding.UTF8);

            Assert.NotNull(httpContext.Response.ContentType);
            Assert.Equal("text/csv; charset=utf-8", httpContext.Response.ContentType);
            var count = httpContext.Response.ContentType.Split(new[] { "charset=" }, StringSplitOptions.None).Length - 1;
            Assert.Equal(1, count);
        }

        [Fact]
        public async Task WriteResponseBodyAsync_StreamsDelimitedCsv_ForIEnumerable()
        {
            var services = new ServiceCollection();
            services.AddColumnWeaver(builder =>
            {
                builder.AddConfiguration("OrdersCsv", CreateCsvConfig());
                builder.SetDefaultConfiguration("OrdersCsv");
            });
            var sp = services.BuildServiceProvider();

            var formatter = new ColumnWeaverOutputFormatter();

            var httpContext = new DefaultHttpContext();
            httpContext.RequestServices = sp;
            var responseBody = new MemoryStream();
            httpContext.Response.Body = responseBody;

            var orders = new List<OrderModel>
            {
                new OrderModel { Id = 1, Customer = "Alice", Amount = 100m },
                new OrderModel { Id = 2, Customer = "Bob", Amount = 200m },
                new OrderModel { Id = 3, Customer = "Charlie", Amount = 300m }
            };

            var writeContext = CreateContext(httpContext, typeof(List<OrderModel>), orders);

            await formatter.WriteResponseBodyAsync(writeContext, Encoding.UTF8);

            responseBody.Seek(0, SeekOrigin.Begin);
            using var reader = new StreamReader(responseBody, Encoding.UTF8);
            var content = await reader.ReadToEndAsync();

            var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(3, lines.Length);
            Assert.Equal("1,Alice,100", lines[0]);
            Assert.Equal("2,Bob,200", lines[1]);
            Assert.Equal("3,Charlie,300", lines[2]);
            Assert.Contains("text/csv", httpContext.Response.ContentType);
        }

        [Fact]
        public async Task WriteResponseBodyAsync_StreamsFixedWidth()
        {
            var services = new ServiceCollection();
            services.AddColumnWeaver(builder =>
            {
                builder.AddConfiguration("OrdersFixed", CreateFixedWidthConfig());
            });
            var sp = services.BuildServiceProvider();

            var formatter = new ColumnWeaverOutputFormatter();

            var httpContext = new DefaultHttpContext();
            httpContext.RequestServices = sp;
            var responseBody = new MemoryStream();
            httpContext.Response.Body = responseBody;

            var orders = new List<OrderModel>
            {
                new OrderModel { Id = 42, Customer = "Enterprise", Amount = 1234.5m }
            };

            var actionResult = new ColumnWeaverResult(orders, "OrdersFixed");
            var writeContext = CreateContext(httpContext, typeof(ColumnWeaverResult), actionResult);

            await formatter.WriteResponseBodyAsync(writeContext, Encoding.UTF8);

            responseBody.Seek(0, SeekOrigin.Begin);
            using var reader = new StreamReader(responseBody, Encoding.UTF8);
            var content = await reader.ReadToEndAsync();

            var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Single(lines);
            Assert.Equal(26, lines[0].Length); // 6 + 12 + 8
            Assert.Contains("application/x-fixedwidth", httpContext.Response.ContentType);
        }

        [Fact]
        public async Task WriteResponseBodyAsync_StreamsIAsyncEnumerable_Lazily()
        {
            var services = new ServiceCollection();
            services.AddColumnWeaver(builder =>
            {
                builder.AddConfiguration("OrdersCsv", CreateCsvConfig());
                builder.SetDefaultConfiguration("OrdersCsv");
            });
            var sp = services.BuildServiceProvider();

            var formatter = new ColumnWeaverOutputFormatter();

            var httpContext = new DefaultHttpContext();
            httpContext.RequestServices = sp;
            var responseBody = new MemoryStream();
            httpContext.Response.Body = responseBody;

            async IAsyncEnumerable<OrderModel> GenerateOrdersAsync()
            {
                for (int i = 1; i <= 5; i++)
                {
                    await Task.Yield();
                    yield return new OrderModel { Id = i, Customer = $"Customer_{i}", Amount = i * 10m };
                }
            }

            var asyncData = GenerateOrdersAsync();
            var writeContext = CreateContext(httpContext, asyncData.GetType(), asyncData);

            await formatter.WriteResponseBodyAsync(writeContext, Encoding.UTF8);

            responseBody.Seek(0, SeekOrigin.Begin);
            using var reader = new StreamReader(responseBody, Encoding.UTF8);
            var content = await reader.ReadToEndAsync();

            var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(5, lines.Length);
            Assert.Equal("1,Customer_1,10", lines[0]);
            Assert.Equal("5,Customer_5,50", lines[4]);
        }

        [Fact]
        public async Task WriteResponseBodyAsync_HandlesCollectionExpansion_1ToN()
        {
            var services = new ServiceCollection();
            services.AddColumnWeaver(builder =>
            {
                builder.AddConfiguration("OrdersExpanded", CreateExpandedConfig());
            });
            var sp = services.BuildServiceProvider();

            var formatter = new ColumnWeaverOutputFormatter();

            var httpContext = new DefaultHttpContext();
            httpContext.RequestServices = sp;
            var responseBody = new MemoryStream();
            httpContext.Response.Body = responseBody;

            var orders = new List<OrderModel>
            {
                new OrderModel
                {
                    Id = 200,
                    Customer = "GlobalCorp",
                    Items = new List<OrderItemModel>
                    {
                        new OrderItemModel { Sku = "SKU-A", Quantity = 2, Price = 10m },
                        new OrderItemModel { Sku = "SKU-B", Quantity = 5, Price = 25m }
                    }
                }
            };

            var actionResult = new ColumnWeaverResult(orders, "OrdersExpanded");
            var writeContext = CreateContext(httpContext, typeof(ColumnWeaverResult), actionResult);

            await formatter.WriteResponseBodyAsync(writeContext, Encoding.UTF8);

            responseBody.Seek(0, SeekOrigin.Begin);
            using var reader = new StreamReader(responseBody, Encoding.UTF8);
            var content = await reader.ReadToEndAsync();

            var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(2, lines.Length);
            Assert.Equal("200,GlobalCorp,SKU-A,2", lines[0]);
            Assert.Equal("200,GlobalCorp,SKU-B,5", lines[1]);
        }

        [Fact]
        public async Task WriteResponseBodyAsync_PropagatesCancellation()
        {
            var services = new ServiceCollection();
            services.AddColumnWeaver(builder =>
            {
                builder.AddConfiguration("OrdersCsv", CreateCsvConfig());
                builder.SetDefaultConfiguration("OrdersCsv");
            });
            var sp = services.BuildServiceProvider();

            var formatter = new ColumnWeaverOutputFormatter();

            var cts = new CancellationTokenSource();
            cts.Cancel(); // Pre-cancelled

            var httpContext = new DefaultHttpContext();
            httpContext.RequestServices = sp;
            httpContext.RequestAborted = cts.Token;
            httpContext.Response.Body = new MemoryStream();

            var orders = new List<OrderModel>
            {
                new OrderModel { Id = 1, Customer = "Test" }
            };

            var writeContext = CreateContext(httpContext, typeof(List<OrderModel>), orders);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            {
                await formatter.WriteResponseBodyAsync(writeContext, Encoding.UTF8);
            });
        }

        [Fact]
        public async Task WriteResponseBodyAsync_HandlesNullAndEmptyPayload()
        {
            var services = new ServiceCollection();
            services.AddColumnWeaver(builder =>
            {
                builder.AddConfiguration("OrdersCsv", CreateCsvConfig());
                builder.SetDefaultConfiguration("OrdersCsv");
            });
            var sp = services.BuildServiceProvider();

            var formatter = new ColumnWeaverOutputFormatter();

            var httpContext = new DefaultHttpContext();
            httpContext.RequestServices = sp;
            var responseBody = new MemoryStream();
            httpContext.Response.Body = responseBody;

            var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

            // Null payload
            var writeContextNull = CreateContext(httpContext, typeof(OrderModel), null);

            await formatter.WriteResponseBodyAsync(writeContextNull, utf8NoBom);
            Assert.Equal(0, responseBody.Length);

            // Empty collection
            var writeContextEmpty = CreateContext(httpContext, typeof(List<OrderModel>), new List<OrderModel>());

            await formatter.WriteResponseBodyAsync(writeContextEmpty, utf8NoBom);
            Assert.Equal(0, responseBody.Length);
        }

        [Fact]
        public void AddColumnWeaverAspNetCore_RegistersBothDiAndMvcOptions()
        {
            var services = new ServiceCollection();
            services.AddColumnWeaverAspNetCore(
                di =>
                {
                    di.AddConfiguration("OrdersCsv", CreateCsvConfig());
                    di.SetDefaultConfiguration("OrdersCsv");
                },
                formatting =>
                {
                    formatting.BufferSize = 32768;
                    formatting.MediaTypeToSchemaMap["text/csv"] = "OrdersCsv";
                });

            var sp = services.BuildServiceProvider();

            var factory = sp.GetService<IColumnWeaverFactory>();
            Assert.NotNull(factory);

            var formattingOptions = sp.GetService<ColumnWeaverFormattingOptions>();
            Assert.NotNull(formattingOptions);
            Assert.Equal(32768, formattingOptions.BufferSize);
            Assert.Equal("OrdersCsv", formattingOptions.MediaTypeToSchemaMap["text/csv"]);

            var mvcOptions = sp.GetRequiredService<IOptions<MvcOptions>>().Value;
            var formatter = mvcOptions.OutputFormatters.OfType<ColumnWeaverOutputFormatter>().FirstOrDefault();
            Assert.NotNull(formatter);
        }

        #endregion

        #endif
    }
}
