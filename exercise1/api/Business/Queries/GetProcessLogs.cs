using Dapper;
using MediatR;
using MediatR.Pipeline;
using StargateAPI.Business.Data;
using StargateAPI.Controllers;
using StargateAPI.Logging;

namespace StargateAPI.Business.Queries
{
    // Reading the logs isn't logged, or every look at them would add another entry.
    public class GetProcessLogs : IRequest<GetProcessLogsResult>, INotLogged
    {
        public string? Level { get; set; }

        public int Take { get; set; } = 100;
    }

    public class GetProcessLogsPreProcessor : IRequestPreProcessor<GetProcessLogs>
    {
        public Task Process(GetProcessLogs request, CancellationToken cancellationToken)
        {
            if (request.Take < 1 || request.Take > 500) throw new BadHttpRequestException("Take must be between 1 and 500");

            return Task.CompletedTask;
        }
    }

    public class GetProcessLogsHandler : IRequestHandler<GetProcessLogs, GetProcessLogsResult>
    {
        private readonly StargateContext _context;
        public GetProcessLogsHandler(StargateContext context)
        {
            _context = context;
        }
        public async Task<GetProcessLogsResult> Handle(GetProcessLogs request, CancellationToken cancellationToken)
        {
            var result = new GetProcessLogsResult();

            var query = "SELECT * FROM [ProcessLog] WHERE @Level IS NULL OR Level = @Level ORDER BY Id DESC LIMIT @Take";

            var logs = (await _context.Connection.QueryAsync<ProcessLog>(new CommandDefinition(query, new { request.Level, request.Take }, cancellationToken: cancellationToken))).ToList();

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
