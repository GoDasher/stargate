using Microsoft.EntityFrameworkCore;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using StargateAPI.Business.Queries;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Business.Commands;

public sealed class UpdatePersonHandlerSpecs : IDisposable
{
    private readonly TestDatabase database = new();

    [Fact]
    public async Task Renames_the_person_and_returns_their_id()
    {
        Person person = database.AddPerson("Sally Ride");

        UpdatePersonResult result = await Handle(new UpdatePerson { Name = "Sally Ride", NewName = "Sally K. Ride" });

        using StargateContext verification = database.CreateContext();
        Person stored = await verification.People.AsNoTracking().SingleAsync();
        Assert.Equal("Sally K. Ride", stored.Name);
        Assert.Equal(person.Id, result.Id);
        Assert.True(result.Success);
    }

    [Fact]
    public async Task Keeps_the_astronaut_career_after_a_rename()
    {
        database.AddPerson("Sally Ride");
        await AddDuty(new CreateAstronautDuty
        {
            Name = "Sally Ride",
            Rank = "LT",
            DutyTitle = "Mission Specialist",
            DutyStartDate = new DateTime(1983, 6, 18)
        });

        await Handle(new UpdatePerson { Name = "Sally Ride", NewName = "Sally K. Ride" });

        GetAstronautDutiesByNameResult career = await DutiesOf("Sally K. Ride");
        Assert.Equal("Mission Specialist", career.Person.CurrentDutyTitle);
        Assert.Equal(new[] { "Mission Specialist" }, career.AstronautDuties.Select(duty => duty.DutyTitle));
    }

    [Fact]
    public async Task Stops_without_renaming_when_the_request_is_cancelled()
    {
        database.AddPerson("Sally Ride");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Handle(
            new UpdatePerson { Name = "Sally Ride", NewName = "Sally K. Ride" }, new CancellationToken(canceled: true)));

        using StargateContext verification = database.CreateContext();
        Person stored = await verification.People.AsNoTracking().SingleAsync();
        Assert.Equal("Sally Ride", stored.Name);
    }

    private async Task<UpdatePersonResult> Handle(UpdatePerson request, CancellationToken cancellationToken = default)
    {
        using StargateContext context = database.CreateContext();
        return await new UpdatePersonHandler(context).Handle(request, cancellationToken);
    }

    private async Task AddDuty(CreateAstronautDuty request)
    {
        using StargateContext context = database.CreateContext();
        await new CreateAstronautDutyHandler(context).Handle(request, CancellationToken.None);
    }

    private async Task<GetAstronautDutiesByNameResult> DutiesOf(string name)
    {
        using StargateContext context = database.CreateContext();
        return await new GetAstronautDutiesByNameHandler(context)
            .Handle(new GetAstronautDutiesByName { Name = name }, CancellationToken.None);
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
