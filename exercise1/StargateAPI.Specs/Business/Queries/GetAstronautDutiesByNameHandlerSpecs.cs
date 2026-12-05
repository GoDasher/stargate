using Microsoft.AspNetCore.Http;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using StargateAPI.Business.Queries;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Business.Queries;

public sealed class GetAstronautDutiesByNameHandlerSpecs : IDisposable
{
    private readonly TestDatabase database = new();

    [Fact]
    public async Task Returns_the_person_and_their_duties_newest_first()
    {
        database.AddPerson("Sally Ride");
        await AddDuty(Duty("Sally Ride", "Mission Specialist", "LT", new DateTime(1983, 6, 18)));
        await AddDuty(Duty("Sally Ride", "Flight Engineer", "CPT", new DateTime(1984, 10, 5)));

        GetAstronautDutiesByNameResult result = await Handle("Sally Ride");

        Assert.Equal("Sally Ride", result.Person.Name);
        Assert.Equal(
            new[] { "Flight Engineer", "Mission Specialist" },
            result.AstronautDuties.Select(duty => duty.DutyTitle));
    }

    [Fact]
    public async Task Returns_no_duties_for_a_person_who_has_never_been_an_astronaut()
    {
        database.AddPerson("Jane Civilian");

        GetAstronautDutiesByNameResult result = await Handle("Jane Civilian");

        Assert.Equal("Jane Civilian", result.Person.Name);
        Assert.Empty(result.AstronautDuties);
    }

    [Fact]
    public async Task Finds_the_duties_of_a_person_whose_name_contains_an_apostrophe()
    {
        database.AddPerson("Miles O'Brien");
        await AddDuty(Duty("Miles O'Brien", "Chief Engineer", "CPO", new DateTime(2024, 1, 15)));

        GetAstronautDutiesByNameResult result = await Handle("Miles O'Brien");

        Assert.Equal("Miles O'Brien", result.Person.Name);
        Assert.Equal(new[] { "Chief Engineer" }, result.AstronautDuties.Select(duty => duty.DutyTitle));
    }

    [Fact]
    public async Task Reports_not_found_for_an_unknown_name()
    {
        BadHttpRequestException exception =
            await Assert.ThrowsAsync<BadHttpRequestException>(() => Handle("Nobody"));

        Assert.Equal(StatusCodes.Status404NotFound, exception.StatusCode);
    }

    [Fact]
    public async Task Stops_without_returning_the_duties_when_the_request_is_cancelled()
    {
        database.AddPerson("Sally Ride");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Handle("Sally Ride", new CancellationToken(canceled: true)));
    }

    private async Task<GetAstronautDutiesByNameResult> Handle(string name, CancellationToken cancellationToken = default)
    {
        using StargateContext context = database.CreateContext();
        return await new GetAstronautDutiesByNameHandler(context)
            .Handle(new GetAstronautDutiesByName { Name = name }, cancellationToken);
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
