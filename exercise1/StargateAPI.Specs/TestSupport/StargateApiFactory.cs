using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using StargateAPI.Business.Data;
using StargateAPI.Controllers;

namespace StargateAPI.Specs.TestSupport;

/// <summary>
/// Runs the real API in memory (same Program.cs, controllers, MediatR setup) against a private
/// in-memory SQLite database with the real migrations applied.
/// </summary>
/// <remarks>
/// Each context opens its own connection to a named, shared-cache in-memory database, as the app
/// does with its database file. Sharing one SqliteConnection object isn't safe, because the
/// logging sink writes on a background thread while requests run. The factory holds one extra
/// connection open, which keeps the in-memory database alive until the factory is disposed.
/// </remarks>
/// <remarks>
/// The type argument only tells the factory which assembly holds the app's entry point. Using
/// a public controller avoids having to change Program.cs to make the generated Program class
/// visible to the tests.
/// </remarks>
public sealed class StargateApiFactory : WebApplicationFactory<PersonController>
{
    private readonly string connectionString =
        $"DataSource=stargate-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
    private readonly SqliteConnection keepAliveConnection;
    private readonly string environment;

    /// <param name="environment">The hosting environment to run the API in; Development by default.</param>
    public StargateApiFactory(string environment = "Development")
    {
        keepAliveConnection = new SqliteConnection(connectionString);
        this.environment = environment;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        keepAliveConnection.Open();
        builder.UseEnvironment(environment);

        builder.ConfigureTestServices(services =>
        {
            // AddDbContext keeps the app's configuration (its SQLite file and Development seeding)
            // as a separate service, so remove both it and the built options.
            services.RemoveAll<IDbContextOptionsConfiguration<StargateContext>>();
            services.RemoveAll<DbContextOptions<StargateContext>>();
            services.AddDbContext<StargateContext>(options => options.UseSqlite(connectionString));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        IHost host = base.CreateHost(builder);

        using IServiceScope scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<StargateContext>().Database.Migrate();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            keepAliveConnection.Dispose();
        }
    }
}
