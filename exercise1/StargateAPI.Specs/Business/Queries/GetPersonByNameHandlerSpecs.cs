using System.Net;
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
    [Trait("Category", TestCategories.KnownBug)]
    public async Task Reports_not_found_for_an_unknown_name()
    {
        // Bug: an unknown name returns a successful 200 response with a null person,
        // instead of reporting that the person wasn't found.
        database.AddPerson("Sally Ride");

        GetPersonByNameResult result = await Handle("Nobody");

        Assert.Null(result.Person);
        Assert.False(result.Success);
        Assert.Equal((int)HttpStatusCode.NotFound, result.ResponseCode);
    }

    [Fact]
    [Trait("Category", TestCategories.KnownBug)]
    public async Task Finds_a_person_whose_name_contains_an_apostrophe()
    {
        // Bug: the name is pasted into the SQL text instead of being passed as a parameter.
        database.AddPerson("Miles O'Brien");

        GetPersonByNameResult result = await Handle("Miles O'Brien");

        Assert.Equal("Miles O'Brien", result.Person?.Name);
    }

    [Fact]
    [Trait("Category", TestCategories.KnownBug)]
    public async Task Treats_sql_in_the_name_as_plain_text()
    {
        // Bug: SQL injection. This name closes the quoted string, adds "OR 1=1" and comments
        // out the rest of the query, so it matches every row and returns someone else's record.
        database.AddPerson("Sally Ride");

        GetPersonByNameResult result = await Handle("x' OR 1=1 --");

        Assert.Null(result.Person);
    }

    private async Task<GetPersonByNameResult> Handle(string name)
    {
        using StargateContext context = database.CreateContext();
        return await new GetPersonByNameHandler(context)
            .Handle(new GetPersonByName { Name = name }, CancellationToken.None);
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
