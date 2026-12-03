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
/// The type argument only tells the factory which assembly holds the app's entry point. Using
/// a public controller avoids having to change Program.cs to make the generated Program class
/// visible to the tests.
/// </remarks>
public sealed class StargateApiFactory : WebApplicationFactory<PersonController>
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        connection.Open();

        builder.ConfigureTestServices(services =>
        {
            // AddDbContext keeps the app's configuration (its SQLite file and Development seeding)
            // as a separate service, so remove both it and the built options.
            services.RemoveAll<IDbContextOptionsConfiguration<StargateContext>>();
            services.RemoveAll<DbContextOptions<StargateContext>>();
            services.AddDbContext<StargateContext>(options => options.UseSqlite(connection));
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
            connection.Dispose();
        }
    }
}
