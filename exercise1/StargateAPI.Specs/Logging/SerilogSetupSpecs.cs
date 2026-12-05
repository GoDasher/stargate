using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog.Extensions.Logging;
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

    public void Dispose()
    {
        factory.Dispose();
    }
}
