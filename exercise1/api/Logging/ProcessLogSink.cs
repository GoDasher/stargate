using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Display;
using Serilog.Formatting.Json;
using StargateAPI.Business.Data;

namespace StargateAPI.Logging
{
    /// <summary>
    /// Writes batches of log events to the ProcessLog table. Serilog collects the events in the
    /// background and hands them over in batches, so logging never waits on the database.
    /// </summary>
    public class ProcessLogSink : IBatchedLogEventSink
    {
        private const string SourceContextProperty = "SourceContext";

        // Saving log rows makes EF Core log as well. Storing those events would feed back into
        // this sink, and a failing save would log errors about itself forever.
        private const string EntityFrameworkSource = "Microsoft.EntityFrameworkCore";

        // "lj" renders string values without quotes: Created Sally Ride, not Created "Sally Ride".
        private static readonly MessageTemplateTextFormatter MessageFormatter = new("{Message:lj}");
        private static readonly JsonValueFormatter PropertyFormatter = new(typeTagName: null);

        private readonly IServiceScopeFactory _scopeFactory;

        public ProcessLogSink(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public async Task EmitBatchAsync(IReadOnlyCollection<LogEvent> batch)
        {
            var logs = batch
                .Where(z => !(SourceContext(z)?.StartsWith(EntityFrameworkSource) ?? false))
                .Select(ToProcessLog)
                .ToList();

            if (logs.Count == 0) return;

            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<StargateContext>();

            context.ProcessLogs.AddRange(logs);
            await context.SaveChangesAsync();
        }

        private static ProcessLog ToProcessLog(LogEvent logEvent)
        {
            return new ProcessLog()
            {
                Timestamp = logEvent.Timestamp.UtcDateTime,
                Level = logEvent.Level.ToString(),
                SourceContext = SourceContext(logEvent),
                Message = RenderMessage(logEvent),
                Exception = logEvent.Exception?.ToString(),
                Properties = PropertiesAsJson(logEvent)
            };
        }

        private static string? SourceContext(LogEvent logEvent)
        {
            return logEvent.Properties.TryGetValue(SourceContextProperty, out var value)
                && value is ScalarValue { Value: string sourceContext }
                ? sourceContext
                : null;
        }

        private static string RenderMessage(LogEvent logEvent)
        {
            using var writer = new StringWriter();
            MessageFormatter.Format(logEvent, writer);
            return writer.ToString();
        }

        /// <summary>The event's structured values as a JSON object, leaving out SourceContext, which has its own column.</summary>
        private static string? PropertiesAsJson(LogEvent logEvent)
        {
            var properties = logEvent.Properties.Where(z => z.Key != SourceContextProperty).ToList();

            if (properties.Count == 0) return null;

            using var writer = new StringWriter();
            writer.Write('{');
            for (var i = 0; i < properties.Count; i++)
            {
                if (i > 0) writer.Write(',');
                JsonValueFormatter.WriteQuotedJsonString(properties[i].Key, writer);
                writer.Write(':');
                PropertyFormatter.Format(properties[i].Value, writer);
            }
            writer.Write('}');
            return writer.ToString();
        }
    }
}
