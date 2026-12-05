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
        BadHttpRequestException exception = await Assert.ThrowsAsync<BadHttpRequestException>(
            () => Process(Duty("Nobody", "Mission Specialist", new DateTime(1983, 6, 18))));

        Assert.Equal("Person not found", exception.Message);
        Assert.Equal(StatusCodes.Status404NotFound, exception.StatusCode);
    }

    [Fact]
    public async Task Rejects_the_same_duty_twice_for_the_same_person()
    {
        database.AddPerson("Sally Ride");
        await AddDuty(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18)));

        BadHttpRequestException exception = await Assert.ThrowsAsync<BadHttpRequestException>(
            () => Process(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18))));

        Assert.Equal("Sally Ride already has a Mission Specialist duty starting on 1983-06-18", exception.Message);
    }

    [Fact]
    public async Task Accepts_the_same_title_and_start_date_for_a_different_person()
    {
        database.AddPerson("Sally Ride");
        database.AddPerson("Guion Bluford");
        await AddDuty(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 8, 30)));

        Exception? exception = await Record.ExceptionAsync(
            () => Process(Duty("Guion Bluford", "Mission Specialist", new DateTime(1983, 8, 30))));

        Assert.Null(exception);
    }

    [Fact]
    public async Task Rejects_a_repeated_duty_when_the_start_date_includes_a_time_of_day()
    {
        // The handler stores only the date, so the check must ignore the request's time of day.
        database.AddPerson("Sally Ride");
        await AddDuty(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18, 11, 33, 0)));

        BadHttpRequestException exception = await Assert.ThrowsAsync<BadHttpRequestException>(
            () => Process(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18, 11, 33, 0))));

        Assert.Equal("Sally Ride already has a Mission Specialist duty starting on 1983-06-18", exception.Message);
    }

    [Fact]
    public async Task Rejects_a_duty_that_starts_on_the_same_day_as_the_current_duty()
    {
        // The handler would end the current duty the day before it started (rule 5).
        database.AddPerson("Sally Ride");
        await AddDuty(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18)));

        BadHttpRequestException exception = await Assert.ThrowsAsync<BadHttpRequestException>(
            () => Process(Duty("Sally Ride", "Flight Engineer", new DateTime(1983, 6, 18))));

        Assert.Equal("A new duty must start after Sally Ride's current duty, which started on 1983-06-18", exception.Message);
    }

    [Fact]
    public async Task Rejects_a_duty_that_starts_before_the_current_duty()
    {
        // The handler would end the current duty before it started and leave the backdated duty
        // open, giving the person two current duties (rules 3 and 4).
        database.AddPerson("Sally Ride");
        await AddDuty(Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18)));

        BadHttpRequestException exception = await Assert.ThrowsAsync<BadHttpRequestException>(
            () => Process(Duty("Sally Ride", "Flight Engineer", new DateTime(1983, 1, 1))));

        Assert.Equal("A new duty must start after Sally Ride's current duty, which started on 1983-06-18", exception.Message);
    }

    [Fact]
    public async Task Stops_before_checking_the_duty_when_the_request_is_cancelled()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Process(Duty("Nobody", "Mission Specialist", new DateTime(1983, 6, 18)), new CancellationToken(canceled: true)));
    }

    private async Task Process(CreateAstronautDuty request, CancellationToken cancellationToken = default)
    {
        using StargateContext context = database.CreateContext();
        await new CreateAstronautDutyPreProcessor(context).Process(request, cancellationToken);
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
