using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using WarehouseExecution.Api;
using WarehouseExecution.Api.Data;
using WarehouseExecution.Api.Repositories;
using WarehouseExecution.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// --- Persistence (relational: SQLite via EF Core) ---
var connectionString = builder.Configuration.GetConnectionString("Warehouse")
                       ?? "Data Source=warehouse.db";
builder.Services.AddDbContext<WarehouseDbContext>(options => options.UseSqlite(connectionString));

// --- Application wiring (SOLID: program to interfaces) ---
builder.Services.AddScoped<IFulfillmentOrderRepository, FulfillmentOrderRepository>();
builder.Services.AddScoped<IFulfillmentService, FulfillmentService>();
builder.Services.AddSingleton(TimeProvider.System);

// --- Cross-cutting concerns ---
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddHealthChecks().AddDbContextCheck<WarehouseDbContext>();

// --- Observability (metrics + tracing instrumentation) ---
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("WarehouseExecution.Api"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddConsoleExporter())
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddConsoleExporter());

var app = builder.Build();

// Create the schema on startup. A production service would use EF migrations.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WarehouseDbContext>();
    db.Database.EnsureCreated();
}

app.UseExceptionHandler();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Exposed so WebApplicationFactory in the integration tests can boot the real app.
public partial class Program { }
