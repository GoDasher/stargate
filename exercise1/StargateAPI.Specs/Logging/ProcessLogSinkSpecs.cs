using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Events;
using Serilog.Parsing;
using StargateAPI.Business.Data;
using StargateAPI.Logging;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Logging;

public sealed class ProcessLogSinkSpecs : IDisposable
{
    private readonly TestDatabase database = new();
    private readonly ServiceProvider services;
    private readonly ProcessLogSink sink;

    public ProcessLogSinkSpecs()
    {
        services = new ServiceCollection()
            .AddScoped(_ => database.CreateContext())
            .BuildServiceProvider();
        sink = new ProcessLogSink(services.GetRequiredService<IServiceScopeFactory>());
    }

    [Fact]
    public async Task Stores_a_log_event_as_a_process_log_row()
    {
        var timestamp = new DateTimeOffset(2026, 12, 5, 14, 30, 15, TimeSpan.FromHours(-6));
        var exception = new InvalidOperationException("boom");
        LogEvent logEvent = Event(
            timestamp,
            LogEventLevel.Error,
            "Could not create {Name} with id {Id}",
            exception,
            ("SourceContext", "StargateAPI.Business.Commands.CreatePersonHandler"),
            ("Name", "Sally Ride"),
            ("Id", 3));

        await sink.EmitBatchAsync([logEvent]);

        ProcessLog log = Assert.Single(StoredLogs());
        Assert.Equal(timestamp.UtcDateTime, log.Timestamp);
        Assert.Equal("Error", log.Level);
        Assert.Equal("StargateAPI.Business.Commands.CreatePersonHandler", log.SourceContext);
        Assert.Equal("Could not create Sally Ride with id 3", log.Message);
        Assert.Equal(exception.ToString(), log.Exception);
        Assert.Equal("{\"Name\":\"Sally Ride\",\"Id\":3}", log.Properties);
    }

    [Fact]
    public async Task Leaves_the_optional_columns_empty_when_the_event_has_nothing_for_them()
    {
        LogEvent logEvent = Event(DateTimeOffset.UtcNow, LogEventLevel.Information, "Application started", null);

        await sink.EmitBatchAsync([logEvent]);

        ProcessLog log = Assert.Single(StoredLogs());
        Assert.Null(log.SourceContext);
        Assert.Null(log.Exception);
        Assert.Null(log.Properties);
    }

    [Fact]
    public async Task Stores_every_event_in_a_batch()
    {
        LogEvent first = Event(DateTimeOffset.UtcNow, LogEventLevel.Information, "First", null);
        LogEvent second = Event(DateTimeOffset.UtcNow, LogEventLevel.Warning, "Second", null);

        await sink.EmitBatchAsync([first, second]);

        Assert.Equal(["First", "Second"], StoredLogs().Select(log => log.Message));
    }

    [Fact]
    public async Task Skips_events_from_Entity_Framework_Core()
    {
        // Saving log rows makes EF Core log too; storing those would feed back into the sink.
        LogEvent efEvent = Event(
            DateTimeOffset.UtcNow,
            LogEventLevel.Error,
            "Failed executing DbCommand",
            null,
            ("SourceContext", "Microsoft.EntityFrameworkCore.Database.Command"));

        await sink.EmitBatchAsync([efEvent]);

        Assert.Empty(StoredLogs());
    }

    private List<ProcessLog> StoredLogs()
    {
        using StargateContext context = database.CreateContext();
        return context.ProcessLogs.AsNoTracking().OrderBy(log => log.Id).ToList();
    }

    private static LogEvent Event(
        DateTimeOffset timestamp,
        LogEventLevel level,
        string messageTemplate,
        Exception? exception,
        params (string Name, object Value)[] properties)
    {
        return new LogEvent(
            timestamp,
            level,
            exception,
            new MessageTemplateParser().Parse(messageTemplate),
            properties.Select(property => new LogEventProperty(property.Name, new ScalarValue(property.Value))));
    }

    public void Dispose()
    {
        services.Dispose();
        database.Dispose();
    }
}
