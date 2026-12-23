# ColumnWeaver.NET — ASP.NET Core Integration Guide

The **ColumnWeaver.Extensions.AspNetCore** and **ColumnWeaver.Extensions.DependencyInjection** packages provide native integration between ColumnWeaver.NET and ASP.NET Core web applications, REST APIs, and minimal API endpoints.

---

## 1. Architectural Architecture & Principles

To maintain strict adherence to Clean Architecture, ColumnWeaver.NET splits dependency injection and web framework capabilities into two decoupled satellite packages:

```
┌────────────────────────────────────────────────────────┐
│           ASP.NET Core Web Application                 │
│         Controllers / Minimal APIs / Endpoints         │
└──────────────────────────┬─────────────────────────────┘
                           │ references
                           ▼
┌────────────────────────────────────────────────────────┐
│         ColumnWeaver.Extensions.AspNetCore             │
│   • TextOutputFormatter (ColumnWeaverOutputFormatter)  │
│   • Content Negotiation & MIME Media Type Handlers     │
│   • ColumnWeaverResult / ColumnWeaverResult<T>         │
│   • [ColumnWeaverSchema] Endpoint Metadata Attribute   │
│   • Unbuffered IAsyncEnumerable & IEnumerable Streaming│
│   • Pure Asynchronous StreamWriter Disposal            │
│   (Target: net10.0)                                    │
└──────────────────────────┬─────────────────────────────┘
                           │ references
                           ▼
┌────────────────────────────────────────────────────────┐
│      ColumnWeaver.Extensions.DependencyInjection       │
│   • IColumnWeaverFactory (Precompiled, Cached Clients) │
│   • services.AddColumnWeaver(...) Fluent Registration  │
│   • Defensive Deep Copy Configuration Snapshotting     │
│   • JSON / XML / Builder Schema Migration & Caching    │
│   (Target: netstandard2.0)                             │
└──────────────────────────┬─────────────────────────────┘
                           │ references
                           ▼
┌────────────────────────────────────────────────────────┐
│                 ColumnWeaver.NET                       │
│   • High-Performance Execution Engine & Precompilation │
│   • Zero ASP.NET Core / Web Dependencies               │
│   (Target: netstandard2.0; net48)                      │
└────────────────────────────────────────────────────────┘
```

### Key Architectural Safeguards:
- **Zero Web Dependencies in Core:** The Core engine and facade remain 100% agnostic of ASP.NET Core and Microsoft.Extensions abstractions.
- **Unbuffered Streaming:** Responses stream directly to `HttpContext.Response.Body` through a configurable `StreamWriter` buffer (default 64 KB), preventing memory materialization of large result sets.
- **Async Cancellation:** Request cancellations (`HttpContext.RequestAborted`) propagate instantly to the formatting loop, terminating database and network enumeration immediately.
- **High-Performance Caching:** `IColumnWeaverFactory` maintains a thread-safe singleton cache of precompiled `ColumnWeaverClient` instances, eliminating reflection overhead and schema validation on steady-state requests.

---

## 2. Installation & Setup

### Package References

In your `.csproj`:

```xml
<ItemGroup>
  <PackageReference Include="ColumnWeaver.Extensions.AspNetCore" Version="3.1.0" />
</ItemGroup>
```

*(Note: `ColumnWeaver.Extensions.DependencyInjection` and `ColumnWeaver.NET` are resolved transitively).*

---

## 3. Service Registration

Register ColumnWeaver schemas in your `Program.cs`:

```csharp
var builder = WebApplication.CreateBuilder(args);

// Register ColumnWeaver DI factory and ASP.NET Core output formatter
builder.Services.AddColumnWeaverAspNetCore(
    di =>
    {
        // 1. Fluent schema registration
        di.AddConfiguration("OrdersCsv", c => c
            .WithName("OrdersCsv")
            .WithGlobalSeparator(",")
            .AddProperty("OrderId", "Id")
            .AddProperty("Customer", "Customer")
            .AddProperty("Amount", "Amount", col => col.WithFormat("F2")));

        // 2. Fixed-width schema registration
        di.AddConfiguration("OrdersFixed", c => c
            .WithName("OrdersFixed")
            .AddProperty("OrderId", "Id", col => col.WithPadding(8, PaddingAlignment.Right))
            .AddProperty("Customer", "Customer", col => col.WithPadding(20, PaddingAlignment.Left))
            .AddProperty("Amount", "Amount", col => col.WithPadding(10, PaddingAlignment.Right)));

        // 3. Schema from external JSON / XML file
        di.AddConfigurationFromJsonFile("LegacyExport", "Configurations/legacy_export.json");

        // 4. Default configuration
        di.SetDefaultConfiguration("OrdersCsv");
    },
    formatting =>
    {
        formatting.BufferSize = 65536; // 64 KB stream buffer
        formatting.SchemaQueryParameterName = "schema"; // e.g., ?schema=OrdersFixed
        formatting.MediaTypeToSchemaMap["text/csv"] = "OrdersCsv";
        formatting.MediaTypeToSchemaMap["application/x-fixedwidth"] = "OrdersFixed";
    });

builder.Services.AddControllers();

var app = builder.Build();
app.MapControllers();
app.Run();
```

---

## 4. Content Negotiation & Supported Media Types

The output formatter registers the following standard MIME types:

| Media Type | Description | Default Schema Format |
| :--- | :--- | :--- |
| `text/csv` | Comma-Separated Values (RFC 4180) | Delimited (`,`) |
| `text/tab-separated-values` | Tab-Separated Values | Delimited (`\t`) |
| `text/plain` | Plain formatted text / custom delimiters | Delimited (`\|`, `;`, etc.) |
| `application/x-fixedwidth` | Fixed-width columnar records | Fixed-Width |
| `text/x-columnweaver` | Generic ColumnWeaver representation | Any |

Clients can request formatted records via HTTP headers:

```http
GET /api/orders HTTP/1.1
Host: example.com
Accept: text/csv
```

---

## 5. Controller & Minimal API Usage

### Approach A: Using `ColumnWeaverResult<T>`

`ColumnWeaverResult<T>` derives from `ObjectResult` and provides compile-time safety and explicit schema selection:

```csharp
[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;

    public OrdersController(AppDbContext db) => _db = db;

    // Explicit schema name
    [HttpGet("export")]
    public IActionResult ExportOrders()
    {
        var orders = _db.Orders.AsNoTracking();
        return new ColumnWeaverResult<Order>(orders, "OrdersCsv");
    }

    // Default schema with content negotiation
    [HttpGet]
    public IActionResult GetOrders()
    {
        return new ColumnWeaverResult<Order>(_db.Orders.ToList());
    }
}
```

> [!NOTE]
> **Explicit Result Semantics:** Returning `ColumnWeaverResult` signals explicit intent from the controller to produce ColumnWeaver-formatted tabular data. If a client sends an Accept header for a supported format (`text/csv`, `text/tab-separated-values`, `application/vnd.columnweaver.fixed`), that specific format is honored. If a client sends `Accept: */*`, no Accept header, `Accept: application/json`, or an unsupported media type, `ColumnWeaverResult` ensures the data is formatted according to the schema rather than falling back to standard JSON. Conversely, ordinary controller actions returning plain POCOs/collections (e.g. `Ok(orders)`) are never intercepted and continue to serialize as JSON.

### Approach B: Using `[ColumnWeaverSchema]` Attribute

Decorate endpoints or controllers with `[ColumnWeaverSchema("SchemaName")]`. Return standard domain collections or POCOs:

```csharp
[HttpGet("fixed")]
[ColumnWeaverSchema("OrdersFixed")]
[Produces("application/x-fixedwidth")]
public IEnumerable<Order> GetFixedWidthOrders([FromServices] AppDbContext db)
{
    return db.Orders.ToList();
}
```

### Approach C: Query Parameter Schema Selection

Allow API consumers to select the layout schema via query string (e.g. `?schema=OrdersCsv` or `?schema=OrdersFixed`):

```csharp
[HttpGet("custom")]
public IActionResult GetOrdersDynamicQuery([FromServices] AppDbContext db)
{
    // The formatter inspects ?schema=... automatically!
    return new ColumnWeaverResult(db.Orders.ToList());
}
```

### Approach D: Minimal APIs

```csharp
app.MapGet("/orders/stream", (AppDbContext db) =>
{
    var asyncStream = db.Orders.AsNoTracking().AsAsyncEnumerable();
    return new ColumnWeaverResult<Order>(asyncStream, "OrdersCsv");
});
```

---

## 6. Unbuffered `IAsyncEnumerable` Streaming (EF Core & Large Batches)

For enterprise-scale datasets with hundreds of thousands or millions of rows, returning `IAsyncEnumerable<T>` completely avoids buffering records into web server memory:

```csharp
[HttpGet("stream-large")]
public IActionResult StreamLargeReport([FromServices] AppDbContext db)
{
    // Fetches and formats record by record directly into HTTP response socket
    var stream = db.Transactions
        .AsNoTracking()
        .Where(t => t.Status == "SETTLED")
        .AsAsyncEnumerable();

    return new ColumnWeaverResult<Transaction>(stream, "SettledCsv");
}
```

### Memory Footprint:
- **Traditional Formatter:** Collects 1,000,000 entities in memory (`List<T>`), causing GC pressure and potential `OutOfMemoryException`.
- **ColumnWeaver Output Formatter:** Holds only the current row + 64 KB buffer in flight. Memory consumption is **$O(1)$ constant**.

---

## 7. 1:N Collection Flattening in Web APIs

When an object hierarchy contains child collections (e.g. `Order` with `List<OrderItem> Items`), register a configuration with `WithCollectionExpansion`:

```csharp
di.AddConfiguration("OrdersFlattened", c => c
    .WithName("OrdersFlattened")
    .WithGlobalSeparator(",")
    .WithCollectionExpansion("Items", itemAlias: "Item")
    .AddProperty("OrderId", "Id")
    .AddProperty("Customer", "Customer")
    .AddProperty("Sku", "Item.Sku")
    .AddProperty("Qty", "Item.Quantity")
    .AddProperty("Price", "Item.Price"));
```

When returned from an action:
```csharp
[HttpGet("flattened")]
public IActionResult GetFlattenedOrders([FromServices] AppDbContext db)
{
    var orders = db.Orders.Include(o => o.Items).ToList();
    return new ColumnWeaverResult<Order>(orders, "OrdersFlattened");
}
```
The formatter detects `client.HasCollectionExpansion == true` and automatically streams flattened rows across all child items!

---

## 8. Cancellation & Request Abort Propagation

If a client disconnects or aborts the HTTP request mid-stream (e.g. browser closes or timeout occurs):
- `context.HttpContext.RequestAborted` fires.
- The formatter checks `cancellationToken.ThrowIfCancellationRequested()` between record emissions.
- An `OperationCanceledException` is thrown, instantly halting stream processing and releasing database connections without generating broken orphaned records.

---

## 9. Performance & Production Recommendations

1. **Precompile Schemas:** Pass the model type when registering schemas (`di.AddConfiguration("Name", config, precompileFor: typeof(Order))`) to enable high-throughput precompiled execution plans.
2. **Buffer Sizing:** The default buffer size is 64 KB (`65,536` bytes). For high-throughput internal service-to-service transfers, tuning `BufferSize` to 128 KB (`131,072` bytes) may yield further throughput gains.
3. **Encoding:** ColumnWeaver defaults to UTF-8 without BOM (`new UTF8Encoding(false)`), adhering to modern web standards and RFC 4180.
4. **Client Caching & Configuration Isolation:**
   - `IColumnWeaverFactory.GetClient(configurationName)` returns the same precompiled, thread-safe `ColumnWeaverClient` singleton instance for repeated requests of the same schema name.
   - The exposed `.Configuration` property on a retrieved client instance is shared among callers using that same cached client. Clients should not be mutated after initialization.
   - Registration-time `.Snapshot()` deep-copy isolation protects registered schemas from subsequent mutations made to the original configuration object.
   - Different configuration names and clients created across separate factory or container instances remain completely isolated.
