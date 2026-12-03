using Microsoft.AspNetCore.Http;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Business.Commands;

public sealed class CreateAstronautDutyPreProcessorSpecs : IDisposable
{
    private readonly TestDatabase database = new();

    [Fact]
    public async Task Accepts_a_first_duty_for_an_existing_person()
    {
        database.AddPerson("Sally Ride");

        Exception? exception = await Record.ExceptionAsync(
            () => Process(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18))));

        Assert.Null(exception);
    }

    [Fact]
    public async Task Rejects_a_duty_for_a_person_who_does_not_exist()
    {
        await Assert.ThrowsAsync<BadHttpRequestException>(
            () => Process(Duty("Nobody", "Mission Specialist", new DateTime(1983, 6, 18))));
    }

    [Fact]
    public async Task Rejects_the_same_duty_twice_for_the_same_person()
    {
        database.AddPerson("Sally Ride");
        await AddDuty(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18)));

        await Assert.ThrowsAsync<BadHttpRequestException>(
            () => Process(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18))));
    }

    [Fact]
    [Trait("Category", TestCategories.KnownBug)]
    public async Task Accepts_the_same_title_and_start_date_for_a_different_person()
    {
        // Bug: the duplicate check matches on title and start date only, ignoring PersonId.
        database.AddPerson("Sally Ride");
        database.AddPerson("Guion Bluford");
        await AddDuty(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 8, 30)));

        Exception? exception = await Record.ExceptionAsync(
            () => Process(Duty("Guion Bluford", "Mission Specialist", new DateTime(1983, 8, 30))));

        Assert.Null(exception);
    }

    [Fact]
    [Trait("Category", TestCategories.KnownBug)]
    public async Task Rejects_a_repeated_duty_when_the_start_date_includes_a_time_of_day()
    {
        // Bug: the handler stores DutyStartDate.Date, but the check compares the full DateTime,
        // so a request with a time of day never matches the stored duty.
        database.AddPerson("Sally Ride");
        await AddDuty(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18, 11, 33, 0)));

        await Assert.ThrowsAsync<BadHttpRequestException>(
            () => Process(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18, 11, 33, 0))));
    }

    [Fact]
    [Trait("Category", TestCategories.KnownBug)]
    public async Task Rejects_a_duty_that_starts_on_the_same_day_as_the_current_duty()
    {
        // Bug: only an exact repeat (same title and start date) is rejected. A different duty on
        // the same day is accepted, and the handler then ends the current duty the day before
        // its own start date (rule 5 can only hold if the new duty starts later).
        database.AddPerson("Sally Ride");
        await AddDuty(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18)));

        await Assert.ThrowsAsync<BadHttpRequestException>(
            () => Process(Duty("Sally Ride", "Flight Engineer", new DateTime(1983, 6, 18))));
    }

    [Fact]
    [Trait("Category", TestCategories.KnownBug)]
    public async Task Rejects_a_duty_that_starts_before_the_current_duty()
    {
        // Bug: a backdated duty is accepted. The handler then ends the current duty before it
        // started and leaves the backdated duty open, so the person has two current duties
        // (rules 3 and 4).
        database.AddPerson("Sally Ride");
        await AddDuty(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18)));

        await Assert.ThrowsAsync<BadHttpRequestException>(
            () => Process(Duty("Sally Ride", "Flight Engineer", new DateTime(1983, 1, 1))));
    }

    private async Task Process(CreateAstronautDuty request)
    {
        using StargateContext context = database.CreateContext();
        await new CreateAstronautDutyPreProcessor(context).Process(request, CancellationToken.None);
    }

    private async Task AddDuty(CreateAstronautDuty request)
    {
        using StargateContext context = database.CreateContext();
        await new CreateAstronautDutyHandler(context).Handle(request, CancellationToken.None);
    }

    private static CreateAstronautDuty Duty(string name, string dutyTitle, DateTime dutyStartDate)
    {
        return new CreateAstronautDuty
        {
            Name = name,
            Rank = "LT",
            DutyTitle = dutyTitle,
            DutyStartDate = dutyStartDate
        };
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
