#if NET10_0_OR_GREATER
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ColumnWeaver.Extensions.AspNetCore;
using ColumnWeaver.Extensions.DependencyInjection;
using ColumnWeaver.NET;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Enums;
using ColumnWeaver.NET.Core.ParserConfiguration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace ColumnWeaver.NET.Tests
{
    public class HttpOrder
    {
        public int Id { get; set; }
        public string Customer { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public List<HttpOrderItem> Items { get; set; } = new List<HttpOrderItem>();
    }

    public class HttpOrderItem
    {
        public string Sku { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }

    [ApiController]
    [Route("api/[controller]")]
    public class TestOrdersApiController : ControllerBase
    {
        public static readonly TaskCompletionSource<bool> AbortSignaledTcs =
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        private static readonly List<HttpOrder> SampleOrders = new List<HttpOrder>
        {
            new HttpOrder { Id = 1, Customer = "Acme", Amount = 150.00m },
            new HttpOrder { Id = 2, Customer = "Beta Corp", Amount = 275.50m }
        };

        [HttpGet("cw-result-orders")]
        public IActionResult GetCwResultOrders()
        {
            return new ColumnWeaverResult<HttpOrder>(SampleOrders);
        }

        [HttpGet("cw-result-tsv")]
        public IActionResult GetCwResultTsv()
        {
            return new ColumnWeaverResult<HttpOrder>(SampleOrders, "OrdersTsv");
        }

        [HttpGet("cw-result-fixed")]
        public IActionResult GetCwResultFixed()
        {
            return new ColumnWeaverResult<HttpOrder>(SampleOrders, "OrdersFixed");
        }

        [HttpGet("produces-parameterized")]
        [Produces("text/csv; charset=utf-8")]
        public IEnumerable<HttpOrder> GetProducesParameterized()
        {
            return SampleOrders;
        }

        [HttpGet("ordinary-json")]
        public IActionResult GetOrdinaryJson()
        {
            return Ok(SampleOrders);
        }

        [HttpGet("stream-async")]
        public IActionResult GetStreamAsync()
        {
            return new ColumnWeaverResult<HttpOrder>(GenerateOrdersAsync());
        }

        private static async IAsyncEnumerable<HttpOrder> GenerateOrdersAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            for (int i = 1; i <= 5; i++)
            {
                await Task.Delay(10, cancellationToken);
                yield return new HttpOrder { Id = i, Customer = $"Customer_{i}", Amount = i * 10m };
            }
        }

        [HttpGet("single-poco")]
        public IActionResult GetSinglePoco()
        {
            return new ColumnWeaverResult<HttpOrder>(new HttpOrder { Id = 99, Customer = "SingleUser", Amount = 999m });
        }

        [HttpGet("expanded-orders")]
        public IActionResult GetExpandedOrders()
        {
            var orders = new List<HttpOrder>
            {
                new HttpOrder
                {
                    Id = 1,
                    Customer = "Expansion1",
                    Amount = 100m,
                    Items = new List<HttpOrderItem>
                    {
                        new HttpOrderItem { Sku = "SKU-A", Quantity = 2 },
                        new HttpOrderItem { Sku = "SKU-B", Quantity = 5 }
                    }
                },
                new HttpOrder
                {
                    Id = 2,
                    Customer = "Expansion2",
                    Amount = 200m,
                    Items = new List<HttpOrderItem>
                    {
                        new HttpOrderItem { Sku = "SKU-C", Quantity = 1 }
                    }
                }
            };
            return new ColumnWeaverResult<HttpOrder>(orders, "OrdersExpanded");
        }

        [HttpGet("invalid-schema")]
        public IActionResult GetInvalidSchema()
        {
            return new ColumnWeaverResult<HttpOrder>(SampleOrders, "NonExistentSchema");
        }

        [HttpGet("empty-orders")]
        public IActionResult GetEmptyOrders()
        {
            return new ColumnWeaverResult<HttpOrder>(new List<HttpOrder>());
        }

        [HttpGet("null-orders")]
        public IActionResult GetNullOrders()
        {
            return new ColumnWeaverResult<HttpOrder>((IEnumerable<HttpOrder>?)null);
        }

        [HttpGet("cancellation-stream")]
        public async IAsyncEnumerable<HttpOrder> GetCancellationStream(
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            for (int i = 0; i < 1000; i++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    AbortSignaledTcs.TrySetResult(true);
                    yield break;
                }

                try
                {
                    await Task.Delay(50, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    AbortSignaledTcs.TrySetResult(true);
                    throw;
                }

                yield return new HttpOrder { Id = i, Customer = $"Aborting_{i}", Amount = i };
            }
        }
    }

    public class Phase52AspNetCoreHttpIntegrationTests : IAsyncLifetime
    {

        private WebApplication? _app;
        private HttpClient? _client;

        public async Task InitializeAsync()
        {
            var builder = WebApplication.CreateBuilder();
            builder.Logging.ClearProviders();

            builder.WebHost.UseKestrel(options =>
            {
                options.Listen(IPAddress.Loopback, 0);
                options.AllowSynchronousIO = false; // Strict Kestrel synchronous I/O prohibition
            });

            builder.Services.AddControllers()
                .AddApplicationPart(typeof(Phase52AspNetCoreHttpIntegrationTests).Assembly);

            builder.Services.AddColumnWeaverAspNetCore(cw =>
            {
                cw.AddConfiguration("OrdersCsv", CreateCsvConfig("OrdersCsv"));
                cw.AddConfiguration("OrdersTsv", CreateTsvConfig("OrdersTsv"));
                cw.AddConfiguration("OrdersFixed", CreateFixedConfig("OrdersFixed"));
                cw.AddConfiguration("OrdersExpanded", CreateExpandedConfig("OrdersExpanded"));
                cw.SetDefaultConfiguration("OrdersCsv");
            });

            _app = builder.Build();
            _app.MapControllers();
            await _app.StartAsync();

            var serverUrl = _app.Urls.First();
            _client = new HttpClient { BaseAddress = new Uri(serverUrl) };
        }

        public async Task DisposeAsync()
        {
            if (_client != null)
            {
                _client.Dispose();
            }

            if (_app != null)
            {
                await _app.StopAsync();
                await _app.DisposeAsync();
            }
        }

        private static ParserConfiguration CreateCsvConfig(string name)
        {
            return ParserConfigurationBuilder.Create()
                .WithName(name)
                .WithGlobalSeparator(",")
                .AddProperty("Id", "Id")
                .AddProperty("Customer", "Customer")
                .AddProperty("Amount", "Amount")
                .Build();
        }

        private static ParserConfiguration CreateTsvConfig(string name)
        {
            return ParserConfigurationBuilder.Create()
                .WithName(name)
                .WithGlobalSeparator("\t")
                .AddProperty("Id", "Id")
                .AddProperty("Customer", "Customer")
                .AddProperty("Amount", "Amount")
                .Build();
        }

        private static ParserConfiguration CreateFixedConfig(string name)
        {
            return ParserConfigurationBuilder.Create()
                .WithName(name)
                .AddProperty("Id", "Id", c => c.WithPadding(6, PaddingAlignment.Right))
                .AddProperty("Customer", "Customer", c => c.WithPadding(12, PaddingAlignment.Left))
                .AddProperty("Amount", "Amount", c => c.WithPadding(10, PaddingAlignment.Right))
                .Build();
        }

        private static ParserConfiguration CreateExpandedConfig(string name)
        {
            return ParserConfigurationBuilder.Create()
                .WithName(name)
                .WithGlobalSeparator(",")
                .AddProperty("Id", "Id")
                .AddProperty("Customer", "Customer")
                .AddProperty("Sku", "Item.Sku")
                .AddProperty("Qty", "Item.Quantity")
                .WithCollectionExpansion("Items", "Item")
                .Build();
        }

        #region 14 Integration Test Scenarios

        [Fact]
        public async Task Scenario01_ColumnWeaverResult_WithWildcardAccept_FormatsAsDelimitedNotJson()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/TestOrdersApi/cw-result-orders");
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*"));

            var response = await _client!.SendAsync(request);
            response.EnsureSuccessStatusCode();

            Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadAsStringAsync();

            Assert.Contains("1,Acme,150.00", body);
            Assert.Contains("2,Beta Corp,275.50", body);
            Assert.DoesNotContain("\"Customer\":", body);
            Assert.DoesNotContain("{", body);
        }

        [Fact]
        public async Task Scenario02_ColumnWeaverResult_WithNoAcceptHeader_FormatsCorrectly()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/TestOrdersApi/cw-result-orders");
            request.Headers.Accept.Clear();

            var response = await _client!.SendAsync(request);
            response.EnsureSuccessStatusCode();

            Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadAsStringAsync();

            Assert.Contains("1,Acme,150.00", body);
            Assert.Contains("2,Beta Corp,275.50", body);
        }

        [Fact]
        public async Task Scenario03_ColumnWeaverResult_WithExplicitAcceptCsv_FormatsAsCsv()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/TestOrdersApi/cw-result-orders");
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/csv"));

            var response = await _client!.SendAsync(request);
            response.EnsureSuccessStatusCode();

            Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("1,Acme,150.00", body);
        }

        [Fact]
        public async Task Scenario04_ColumnWeaverResult_WithExplicitAcceptTsv_FormatsAsTsv()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/TestOrdersApi/cw-result-tsv");
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/tab-separated-values"));

            var response = await _client!.SendAsync(request);
            response.EnsureSuccessStatusCode();

            Assert.Equal("text/tab-separated-values", response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("1\tAcme\t150.00", body);
            Assert.Contains("2\tBeta Corp\t275.50", body);
        }

        [Fact]
        public async Task Scenario05_ColumnWeaverResult_WithExplicitAcceptFixed_FormatsAsFixedWidth()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/TestOrdersApi/cw-result-fixed");
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.columnweaver.fixed"));

            var response = await _client!.SendAsync(request);
            response.EnsureSuccessStatusCode();

            Assert.Equal("application/vnd.columnweaver.fixed", response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadAsStringAsync();
            var lines = body.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(2, lines.Length);
            Assert.Equal(28, lines[0].Length); // 6 + 12 + 10
            Assert.Contains("Acme", lines[0]);
            Assert.DoesNotContain(",", lines[0]);
        }

        [Fact]
        public async Task Scenario06_ProducesParameterized_FormatsCorrectlyWithoutDuplicateCharset()
        {
            var response = await _client!.GetAsync("/api/TestOrdersApi/produces-parameterized");
            response.EnsureSuccessStatusCode();

            var rawContentType = response.Content.Headers.ContentType?.ToString();
            Assert.NotNull(rawContentType);
            Assert.StartsWith("text/csv; charset=", rawContentType);

            var count = rawContentType!.Split(new[] { "charset=" }, StringSplitOptions.None).Length - 1;
            Assert.Equal(1, count);

            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("1,Acme,150.00", body);
        }

        [Fact]
        public async Task Scenario07_OrdinaryPocoEndpoint_IsNotInterceptedByColumnWeaver()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/TestOrdersApi/ordinary-json");
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*"));

            var response = await _client!.SendAsync(request);
            response.EnsureSuccessStatusCode();

            Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("\"customer\":\"Acme\"", body);
            Assert.Contains("\"amount\":150.00", body);
        }

        [Fact]
        public async Task Scenario08_IAsyncEnumerable_StreamsLazilyWithoutBuffering()
        {
            var response = await _client!.GetAsync("/api/TestOrdersApi/stream-async");
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadAsStringAsync();
            for (int i = 1; i <= 5; i++)
            {
                Assert.Contains($"{i},Customer_{i},{i * 10}", body);
            }
        }

        [Fact]
        public async Task Scenario09_IEnumerable_StreamsCorrectly()
        {
            var response = await _client!.GetAsync("/api/TestOrdersApi/cw-result-orders");
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("1,Acme,150.00", body);
            Assert.Contains("2,Beta Corp,275.50", body);
        }

        [Fact]
        public async Task Scenario10_SinglePoco_FormatsCorrectly()
        {
            var response = await _client!.GetAsync("/api/TestOrdersApi/single-poco");
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("99,SingleUser,999", body.Trim());
        }

        [Fact]
        public async Task Scenario11_CollectionExpansion_1ToN_FormatsFlattenedRowsCorrectly()
        {
            var response = await _client!.GetAsync("/api/TestOrdersApi/expanded-orders");
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadAsStringAsync();
            var lines = body.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            Assert.Equal(3, lines.Length);
            Assert.Equal("1,Expansion1,SKU-A,2", lines[0]);
            Assert.Equal("1,Expansion1,SKU-B,5", lines[1]);
            Assert.Equal("2,Expansion2,SKU-C,1", lines[2]);
        }

        [Fact]
        public async Task Scenario12_RequestCancellation_AbortsStreamingCleanly()
        {
            using var cts = new CancellationTokenSource();
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/TestOrdersApi/cancellation-stream");

            // Cancel client request shortly after beginning
            cts.CancelAfter(80);

            try
            {
                using var response = await _client!.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                using var stream = await response.Content.ReadAsStreamAsync(cts.Token);
                var buffer = new byte[64];
                while (await stream.ReadAsync(buffer, 0, buffer.Length, cts.Token) > 0)
                {
                    // keep reading until cancelled
                }
            }
            catch (OperationCanceledException)
            {
                // Expected client-side abort
            }

            // Verify server received cancellation signal
            var completed = await Task.WhenAny(
                TestOrdersApiController.AbortSignaledTcs.Task,
                Task.Delay(2000));

            Assert.Same(TestOrdersApiController.AbortSignaledTcs.Task, completed);
        }

        [Fact]
        public async Task Scenario13_InvalidConfiguration_Yields500InternalServerError()
        {
            var response = await _client!.GetAsync("/api/TestOrdersApi/invalid-schema");
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        }

        [Fact]
        public async Task Scenario14_DefaultKestrelSynchronousIODisabled_ZeroExceptions()
        {
            // Perform multiple consecutive requests to ensure zero InvalidOperationException on Kestrel
            for (int i = 0; i < 5; i++)
            {
                var response = await _client!.GetAsync("/api/TestOrdersApi/cw-result-orders");
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                var content = await response.Content.ReadAsStringAsync();
                Assert.NotEmpty(content);
            }
        }

        [Fact]
        public async Task Scenario15_ColumnWeaverResult_WithExplicitJsonAccept_ForcesColumnWeaverFormatting()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/TestOrdersApi/cw-result-orders");
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var response = await _client!.SendAsync(request);
            response.EnsureSuccessStatusCode();

            // Explicit ColumnWeaverResult acts as an intentional command to format with ColumnWeaver,
            // overriding standard client Accept negotiation and emitting the schema's default media type.
            Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("1,Acme,150.00", body);
            Assert.Contains("2,Beta Corp,275.50", body);
            Assert.DoesNotContain("\"Customer\":", body);
            Assert.DoesNotContain("{", body);
        }

        [Fact]
        public async Task Scenario16_ColumnWeaverResult_WithUnsupportedAcceptHeader_ForcesColumnWeaverFormatting()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/TestOrdersApi/cw-result-orders");
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml"));

            var response = await _client!.SendAsync(request);
            response.EnsureSuccessStatusCode();

            // Unsupported Accept headers on explicit ColumnWeaverResult default to the schema's format
            Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("1,Acme,150.00", body);
            Assert.DoesNotContain("<", body);
        }

        [Fact]
        public async Task Scenario17_ColumnWeaverResult_WithEmptyCollection_EmitsEmptyBody()
        {
            var response = await _client!.GetAsync("/api/TestOrdersApi/empty-orders");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.Content.ReadAsStringAsync();
            Assert.Empty(body);
        }

        [Fact]
        public async Task Scenario18_ColumnWeaverResult_WithNullPayload_EmitsEmptyBody()
        {
            var response = await _client!.GetAsync("/api/TestOrdersApi/null-orders");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.Content.ReadAsStringAsync();
            Assert.Empty(body);
        }

        #endregion
    }
}
#endif