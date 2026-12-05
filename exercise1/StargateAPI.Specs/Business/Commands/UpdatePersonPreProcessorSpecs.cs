using Microsoft.AspNetCore.Http;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Business.Commands;

public sealed class UpdatePersonPreProcessorSpecs : IDisposable
{
    private readonly TestDatabase database = new();

    [Fact]
    public async Task Accepts_a_new_name_that_is_not_taken()
    {
        database.AddPerson("Sally Ride");

        Exception? exception = await Record.ExceptionAsync(() => Process(Rename("Sally Ride", "Sally K. Ride")));

        Assert.Null(exception);
    }

    [Fact]
    public async Task Accepts_the_current_name_as_the_new_name()
    {
        database.AddPerson("Sally Ride");

        Exception? exception = await Record.ExceptionAsync(() => Process(Rename("Sally Ride", "Sally Ride")));

        Assert.Null(exception);
    }

    [Fact]
    public async Task Rejects_a_person_who_does_not_exist_as_not_found()
    {
        BadHttpRequestException exception = await Assert.ThrowsAsync<BadHttpRequestException>(
            () => Process(Rename("Nobody", "Sally K. Ride")));

        Assert.Equal(StatusCodes.Status404NotFound, exception.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rejects_a_blank_new_name(string newName)
    {
        database.AddPerson("Sally Ride");

        BadHttpRequestException exception = await Assert.ThrowsAsync<BadHttpRequestException>(
            () => Process(Rename("Sally Ride", newName)));

        Assert.Equal(StatusCodes.Status400BadRequest, exception.StatusCode);
    }

    [Fact]
    public async Task Rejects_a_new_name_that_belongs_to_another_person()
    {
        database.AddPerson("Sally Ride");
        database.AddPerson("Guion Bluford");

        BadHttpRequestException exception = await Assert.ThrowsAsync<BadHttpRequestException>(
            () => Process(Rename("Sally Ride", "Guion Bluford")));

        Assert.Equal(StatusCodes.Status400BadRequest, exception.StatusCode);
    }

    [Fact]
    public async Task Stops_before_checking_the_person_when_the_request_is_cancelled()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Process(Rename("Nobody", "Sally K. Ride"), new CancellationToken(canceled: true)));
    }

    private async Task Process(UpdatePerson request, CancellationToken cancellationToken = default)
    {
        using StargateContext context = database.CreateContext();
        await new UpdatePersonPreProcessor(context).Process(request, cancellationToken);
    }

    private static UpdatePerson Rename(string name, string newName)
    {
        return new UpdatePerson { Name = name, NewName = newName };
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
