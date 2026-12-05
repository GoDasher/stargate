using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog.Extensions.Logging;
using StargateAPI.Business.Data;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Logging;

[Trait("Category", TestCategories.Integration)]
public sealed class SerilogSetupSpecs : IDisposable
{
    private readonly StargateApiFactory factory = new();

    [Fact]
    public void Routes_the_apps_logging_through_Serilog()
    {
        ILoggerFactory loggerFactory = factory.Services.GetRequiredService<ILoggerFactory>();

        Assert.IsType<SerilogLoggerFactory>(loggerFactory);
    }

    [Fact]
    public void Logs_the_apps_own_information_messages()
    {
        ILogger logger = factory.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger("StargateAPI.Controllers.PersonController");

        Assert.True(logger.IsEnabled(LogLevel.Information));
    }

    [Theory]
    [InlineData("Microsoft.AspNetCore.Routing.EndpointMiddleware")]
    [InlineData("Microsoft.EntityFrameworkCore.Database.Command")]
    public void Only_logs_warnings_and_above_from_noisy_framework_categories(string category)
    {
        ILogger logger = factory.Services.GetRequiredService<ILoggerFactory>().CreateLogger(category);

        Assert.False(logger.IsEnabled(LogLevel.Information));
        Assert.True(logger.IsEnabled(LogLevel.Warning));
    }

    [Fact]
    public async Task Stores_the_apps_log_messages_in_the_database()
    {
        ILogger logger = factory.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger("StargateAPI.Specs.Logging");

        logger.LogInformation("Logged from the {Spec} spec", "database sink");

        // The sink writes in the background in batches, so wait for the row to appear.
        ProcessLog? log = null;
        for (var attempt = 0; attempt < 50 && log is null; attempt++)
        {
            await Task.Delay(100);
            using IServiceScope scope = factory.Services.CreateScope();
            log = scope.ServiceProvider.GetRequiredService<StargateContext>().ProcessLogs
                .AsNoTracking()
                .FirstOrDefault(z => z.SourceContext == "StargateAPI.Specs.Logging");
        }

        Assert.NotNull(log);
        Assert.Equal("Information", log.Level);
        Assert.Equal("Logged from the database sink spec", log.Message);
    }

    public void Dispose()
    {
        factory.Dispose();
    }
}
