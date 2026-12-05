using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using StargateAPI.Business.Dtos;
using StargateAPI.Business.Queries;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Business.Queries;

public sealed class GetPeopleHandlerSpecs : IDisposable
{
    private readonly TestDatabase database = new();

    [Fact]
    public async Task Returns_an_empty_list_when_there_are_no_people()
    {
        GetPeopleResult result = await Handle();

        Assert.Empty(result.People);
        Assert.True(result.Success);
    }

    [Fact]
    public async Task Returns_astronauts_with_their_current_details_and_other_people_without()
    {
        database.AddPerson("Sally Ride");
        database.AddPerson("Jane Civilian");
        await AddDuty(Duty("Sally Ride", "Mission Specialist", "LT", new DateTime(1983, 6, 18)));

        GetPeopleResult result = await Handle();

        Assert.Equal(2, result.People.Count);

        PersonAstronaut astronaut = result.People.Single(person => person.Name == "Sally Ride");
        Assert.Equal("Mission Specialist", astronaut.CurrentDutyTitle);
        Assert.Equal("LT", astronaut.CurrentRank);
        Assert.Equal(new DateTime(1983, 6, 18), astronaut.CareerStartDate);

        PersonAstronaut civilian = result.People.Single(person => person.Name == "Jane Civilian");
        Assert.Null(civilian.CareerStartDate);
    }

    [Fact]
    public async Task Stops_without_returning_people_when_the_request_is_cancelled()
    {
        database.AddPerson("Sally Ride");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Handle(new CancellationToken(canceled: true)));
    }

    private async Task<GetPeopleResult> Handle(CancellationToken cancellationToken = default)
    {
        using StargateContext context = database.CreateContext();
        return await new GetPeopleHandler(context).Handle(new GetPeople(), cancellationToken);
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
