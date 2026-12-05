using Microsoft.AspNetCore.Http;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Business.Commands;

public sealed class CreatePersonPreProcessorSpecs : IDisposable
{
    private readonly TestDatabase database = new();

    [Fact]
    public async Task Accepts_a_name_that_is_not_taken()
    {
        using StargateContext context = database.CreateContext();
        var preProcessor = new CreatePersonPreProcessor(context);

        Exception? exception = await Record.ExceptionAsync(
            () => preProcessor.Process(new CreatePerson { Name = "Sally Ride" }, CancellationToken.None));

        Assert.Null(exception);
    }

    [Fact]
    public async Task Rejects_a_name_that_is_already_taken()
    {
        database.AddPerson("Sally Ride");
        using StargateContext context = database.CreateContext();
        var preProcessor = new CreatePersonPreProcessor(context);

        await Assert.ThrowsAsync<BadHttpRequestException>(
            () => preProcessor.Process(new CreatePerson { Name = "Sally Ride" }, CancellationToken.None));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rejects_a_blank_name(string name)
    {
        using StargateContext context = database.CreateContext();
        var preProcessor = new CreatePersonPreProcessor(context);

        BadHttpRequestException exception = await Assert.ThrowsAsync<BadHttpRequestException>(
            () => preProcessor.Process(new CreatePerson { Name = name }, CancellationToken.None));

        Assert.Equal(StatusCodes.Status400BadRequest, exception.StatusCode);
    }

    [Fact]
    public async Task Stops_before_checking_the_name_when_the_request_is_cancelled()
    {
        database.AddPerson("Sally Ride");
        using StargateContext context = database.CreateContext();
        var preProcessor = new CreatePersonPreProcessor(context);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => preProcessor.Process(new CreatePerson { Name = "Sally Ride" }, new CancellationToken(canceled: true)));
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
