using Microsoft.AspNetCore.Http;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using StargateAPI.Business.Queries;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Business.Queries;

public sealed class GetPersonByNameHandlerSpecs : IDisposable
{
    private readonly TestDatabase database = new();

    [Fact]
    public async Task Returns_the_person_with_their_current_astronaut_details()
    {
        database.AddPerson("Sally Ride");
        await AddDuty(Duty("Sally Ride", "Mission Specialist", "LT", new DateTime(1983, 6, 18)));

        GetPersonByNameResult result = await Handle("Sally Ride");

        Assert.NotNull(result.Person);
        Assert.Equal("Sally Ride", result.Person.Name);
        Assert.Equal("Mission Specialist", result.Person.CurrentDutyTitle);
    }

    [Fact]
    public async Task Reports_not_found_for_an_unknown_name()
    {
        database.AddPerson("Sally Ride");

        BadHttpRequestException exception =
            await Assert.ThrowsAsync<BadHttpRequestException>(() => Handle("Nobody"));

        Assert.Equal(StatusCodes.Status404NotFound, exception.StatusCode);
    }

    [Fact]
    public async Task Finds_a_person_whose_name_contains_an_apostrophe()
    {
        database.AddPerson("Miles O'Brien");

        GetPersonByNameResult result = await Handle("Miles O'Brien");

        Assert.Equal("Miles O'Brien", result.Person?.Name);
    }

    [Fact]
    public async Task Treats_sql_in_the_name_as_plain_text()
    {
        // If the name were pasted into the SQL text, this would close the quoted string, add
        // "OR 1=1" and comment out the rest, matching every row and returning someone else's record.
        database.AddPerson("Sally Ride");

        BadHttpRequestException exception =
            await Assert.ThrowsAsync<BadHttpRequestException>(() => Handle("x' OR 1=1 --"));

        Assert.Equal(StatusCodes.Status404NotFound, exception.StatusCode);
    }

    [Fact]
    public async Task Stops_without_returning_the_person_when_the_request_is_cancelled()
    {
        database.AddPerson("Sally Ride");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Handle("Sally Ride", new CancellationToken(canceled: true)));
    }

    private async Task<GetPersonByNameResult> Handle(string name, CancellationToken cancellationToken = default)
    {
        using StargateContext context = database.CreateContext();
        return await new GetPersonByNameHandler(context)
            .Handle(new GetPersonByName { Name = name }, cancellationToken);
    }

    private async Task AddDuty(CreateAstronautDuty request)
    {
        using StargateContext context = database.CreateContext();
        await new CreateAstronautDutyHandler(context).Handle(request, CancellationToken.None);
    }

    private static CreateAstronautDuty Duty(string name, string dutyTitle, string rank, DateTime dutyStartDate)
    {
        return new CreateAstronautDuty
        {
            Name = name,
            Rank = rank,
            DutyTitle = dutyTitle,
            DutyStartDate = dutyStartDate
        };
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
