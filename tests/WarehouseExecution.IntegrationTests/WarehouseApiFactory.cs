using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WarehouseExecution.Api.Data;

namespace WarehouseExecution.IntegrationTests;

/// <summary>
/// Boots the real API in-process against a private in-memory SQLite database.
/// A single connection is held open for the lifetime of the factory so the
/// database survives between the requests EF makes, and the app's own SQLite
/// registration is swapped out so each test class runs isolated.
/// </summary>
public sealed class WarehouseApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;

    public WarehouseApiFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            // Remove the application's SQLite-file registration (options, context,
            // and the provider configuration that carries the UseSqlite call).
            var toRemove = services.Where(d =>
                    d.ServiceType == typeof(DbContextOptions<WarehouseDbContext>)
                    || d.ServiceType == typeof(DbContextOptions)
                    || d.ServiceType == typeof(WarehouseDbContext)
                    || (d.ServiceType.FullName?.Contains("IDbContextOptionsConfiguration") ?? false))
                .ToList();

            foreach (var descriptor in toRemove)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<WarehouseDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
