using Microsoft.EntityFrameworkCore;
using StargateAPI.Business.Data;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Business.Data;

public sealed class ProcessLogSpecs : IDisposable
{
    private readonly TestDatabase database = new();

    [Fact]
    public void Stores_a_log_entry_with_all_of_its_details()
    {
        var timestamp = new DateTime(2026, 12, 5, 20, 30, 15, DateTimeKind.Utc);
        using (StargateContext context = database.CreateContext())
        {
            context.ProcessLogs.Add(new ProcessLog
            {
                Timestamp = timestamp,
                Level = "Error",
                SourceContext = "StargateAPI.ExceptionHandling.GlobalExceptionHandler",
                Message = "Unhandled exception",
                Exception = "System.InvalidOperationException: boom",
                Properties = "{\"RequestPath\":\"/Person\"}"
            });
            context.SaveChanges();
        }

        using StargateContext readContext = database.CreateContext();
        ProcessLog log = readContext.ProcessLogs.AsNoTracking().Single();

        Assert.True(log.Id > 0);
        Assert.Equal(timestamp, log.Timestamp);
        Assert.Equal("Error", log.Level);
        Assert.Equal("StargateAPI.ExceptionHandling.GlobalExceptionHandler", log.SourceContext);
        Assert.Equal("Unhandled exception", log.Message);
        Assert.Equal("System.InvalidOperationException: boom", log.Exception);
        Assert.Equal("{\"RequestPath\":\"/Person\"}", log.Properties);
    }

    [Fact]
    public void Stores_a_log_entry_without_an_exception_source_or_properties()
    {
        using (StargateContext context = database.CreateContext())
        {
            context.ProcessLogs.Add(new ProcessLog
            {
                Timestamp = DateTime.UtcNow,
                Level = "Information",
                Message = "CreatePerson succeeded"
            });
            context.SaveChanges();
        }

        using StargateContext readContext = database.CreateContext();
        ProcessLog log = readContext.ProcessLogs.AsNoTracking().Single();

        Assert.Null(log.SourceContext);
        Assert.Null(log.Exception);
        Assert.Null(log.Properties);
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
