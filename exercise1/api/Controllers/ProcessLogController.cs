using MediatR;
using Microsoft.AspNetCore.Mvc;
using StargateAPI.Business.Queries;

namespace StargateAPI.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ProcessLogController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly IWebHostEnvironment _environment;
        public ProcessLogController(IMediator mediator, IWebHostEnvironment environment)
        {
            _mediator = mediator;
            _environment = environment;
        }

        [HttpGet("")]
        public async Task<IActionResult> GetProcessLogs(string? level, int take = 100, CancellationToken cancellationToken = default)
        {
            // The logs hold request contents such as names, and the API has no sign-in yet, so
            // they're only available while developing.
            if (!_environment.IsDevelopment()) return NotFound();

            var result = await _mediator.Send(new GetProcessLogs()
            {
                Level = level,
                Take = take
            }, cancellationToken);

            return this.GetResponse(result);
        }
    }
}
