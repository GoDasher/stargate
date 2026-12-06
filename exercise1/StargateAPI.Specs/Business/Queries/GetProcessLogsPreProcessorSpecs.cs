using Microsoft.AspNetCore.Http;
using StargateAPI.Business.Queries;

namespace StargateAPI.Specs.Business.Queries;

public sealed class GetProcessLogsPreProcessorSpecs
{
    private readonly GetProcessLogsPreProcessor preProcessor = new();

    [Theory]
    [InlineData(1)]
    [InlineData(500)]
    public async Task Accepts_a_number_of_entries_from_1_to_500(int take)
    {
        Exception? exception = await Record.ExceptionAsync(
            () => preProcessor.Process(new GetProcessLogs { Take = take }, CancellationToken.None));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(501)]
    public async Task Rejects_a_number_of_entries_outside_1_to_500(int take)
    {
        BadHttpRequestException exception = await Assert.ThrowsAsync<BadHttpRequestException>(
            () => preProcessor.Process(new GetProcessLogs { Take = take }, CancellationToken.None));

        Assert.Equal(StatusCodes.Status400BadRequest, exception.StatusCode);
        Assert.Equal("Take must be between 1 and 500", exception.Message);
    }
}
