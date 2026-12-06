using Dapper;
using MediatR;
using StargateAPI.Business.Data;
using StargateAPI.Controllers;
using StargateAPI.Logging;

namespace StargateAPI.Business.Queries
{
    // Reading the logs isn't logged, or every look at them would add another entry.
    public class GetProcessLogs : IRequest<GetProcessLogsResult>, INotLogged
    {
        public string? Level { get; set; }
    }

    public class GetProcessLogsHandler : IRequestHandler<GetProcessLogs, GetProcessLogsResult>
    {
        // The table keeps growing, so one request returns only the newest entries.
        private const int MaxEntries = 500;

        private readonly StargateContext _context;
        public GetProcessLogsHandler(StargateContext context)
        {
            _context = context;
        }
        public async Task<GetProcessLogsResult> Handle(GetProcessLogs request, CancellationToken cancellationToken)
        {
            var result = new GetProcessLogsResult();

            var query = "SELECT * FROM [ProcessLog] WHERE @Level IS NULL OR Level = @Level ORDER BY Id DESC LIMIT @MaxEntries";

            var logs = (await _context.Connection.QueryAsync<ProcessLog>(new CommandDefinition(query, new { request.Level, MaxEntries }, cancellationToken: cancellationToken))).ToList();

            // SQLite stores no time zone. The sink writes UTC, so mark it as UTC for clients.
            foreach (var log in logs)
            {
                log.Timestamp = DateTime.SpecifyKind(log.Timestamp, DateTimeKind.Utc);
            }

            result.ProcessLogs = logs;

            return result;
        }
    }

    public class GetProcessLogsResult : BaseResponse
    {
        public List<ProcessLog> ProcessLogs { get; set; } = new List<ProcessLog> { };
    }
}
