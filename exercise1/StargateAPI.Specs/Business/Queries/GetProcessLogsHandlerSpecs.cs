using StargateAPI.Business.Data;
using StargateAPI.Business.Queries;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Business.Queries;

public sealed class GetProcessLogsHandlerSpecs : IDisposable
{
    private readonly TestDatabase database = new();

    [Fact]
    public async Task Returns_the_newest_entries_first()
    {
        AddLog("Information", "First");
        AddLog("Information", "Second");

        GetProcessLogsResult result = await Handle(new GetProcessLogs());

        Assert.Equal(new[] { "Second", "First" }, result.ProcessLogs.Select(log => log.Message));
        Assert.True(result.Success);
    }

    [Fact]
    public async Task Returns_only_entries_at_the_requested_level()
    {
        AddLog("Information", "CreatePerson succeeded");
        AddLog("Warning", "Rejected POST /Person");

        GetProcessLogsResult result = await Handle(new GetProcessLogs { Level = "Warning" });

        ProcessLog log = Assert.Single(result.ProcessLogs);
        Assert.Equal("Rejected POST /Person", log.Message);
    }

    [Fact]
    public async Task Returns_only_the_newest_500_entries()
    {
        using (StargateContext context = database.CreateContext())
        {
            context.ProcessLogs.AddRange(Enumerable.Range(1, 501).Select(number => new ProcessLog
            {
                Timestamp = DateTime.UtcNow,
                Level = "Information",
                Message = $"Entry {number}"
            }));
            context.SaveChanges();
        }

        GetProcessLogsResult result = await Handle(new GetProcessLogs());

        Assert.Equal(500, result.ProcessLogs.Count);
        Assert.Equal("Entry 501", result.ProcessLogs.First().Message);
        Assert.Equal("Entry 2", result.ProcessLogs.Last().Message);
    }

    [Fact]
    public async Task Returns_every_column_with_the_timestamp_marked_as_utc()
    {
        var timestamp = new DateTime(2026, 12, 6, 19, 47, 39, DateTimeKind.Utc);
        AddLog("Error", "Unhandled exception", timestamp, "StargateAPI.ExceptionHandling.GlobalExceptionHandler",
            "System.InvalidOperationException: Boom", "{\"Method\":\"GET\"}");

        ProcessLog log = Assert.Single((await Handle(new GetProcessLogs())).ProcessLogs);

        Assert.Equal(timestamp, log.Timestamp);
        Assert.Equal(DateTimeKind.Utc, log.Timestamp.Kind);
        Assert.Equal("Error", log.Level);
        Assert.Equal("StargateAPI.ExceptionHandling.GlobalExceptionHandler", log.SourceContext);
        Assert.Equal("System.InvalidOperationException: Boom", log.Exception);
        Assert.Equal("{\"Method\":\"GET\"}", log.Properties);
    }

    private async Task<GetProcessLogsResult> Handle(GetProcessLogs request)
    {
        using StargateContext context = database.CreateContext();
        return await new GetProcessLogsHandler(context).Handle(request, CancellationToken.None);
    }

    private void AddLog(string level, string message, DateTime? timestamp = null, string? sourceContext = null,
        string? exception = null, string? properties = null)
    {
        using StargateContext context = database.CreateContext();
        context.ProcessLogs.Add(new ProcessLog
        {
            Timestamp = timestamp ?? DateTime.UtcNow,
            Level = level,
            Message = message,
            SourceContext = sourceContext,
            Exception = exception,
            Properties = properties
        });
        context.SaveChanges();
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
