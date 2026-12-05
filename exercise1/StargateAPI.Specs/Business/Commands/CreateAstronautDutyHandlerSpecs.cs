using Microsoft.EntityFrameworkCore;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Business.Commands;

public sealed class CreateAstronautDutyHandlerSpecs : IDisposable
{
    private readonly TestDatabase database = new();

    [Fact]
    public async Task Creates_astronaut_details_from_the_first_duty()
    {
        database.AddPerson("Sally Ride");

        await Handle(Duty("Sally Ride", "Mission Specialist", "LT", new DateTime(1983, 6, 18)));

        AstronautDetail detail = await SingleDetail();
        Assert.Equal("Mission Specialist", detail.CurrentDutyTitle);
        Assert.Equal("LT", detail.CurrentRank);
        Assert.Equal(new DateTime(1983, 6, 18), detail.CareerStartDate);
        Assert.Null(detail.CareerEndDate);
    }

    [Fact]
    public async Task Stores_the_new_duty_as_current_without_an_end_date()
    {
        database.AddPerson("Sally Ride");

        CreateAstronautDutyResult result =
            await Handle(Duty("Sally Ride", "Mission Specialist", "LT", new DateTime(1983, 6, 18)));

        using StargateContext context = database.CreateContext();
        AstronautDuty duty = await context.AstronautDuties.AsNoTracking().SingleAsync();
        Assert.Equal(duty.Id, result.Id);
        Assert.Equal("Mission Specialist", duty.DutyTitle);
        Assert.Equal(new DateTime(1983, 6, 18), duty.DutyStartDate);
        Assert.Null(duty.DutyEndDate);
    }

    [Fact]
    public async Task Ends_the_previous_duty_the_day_before_the_new_duty_starts()
    {
        database.AddPerson("Sally Ride");
        await Handle(Duty("Sally Ride", "Mission Specialist", "LT", new DateTime(1983, 6, 18)));

        await Handle(Duty("Sally Ride", "Flight Engineer", "CPT", new DateTime(1984, 10, 5)));

        List<AstronautDuty> duties = await DutiesOldestFirst();
        Assert.Equal(new DateTime(1984, 10, 4), duties[0].DutyEndDate);
        Assert.Null(duties[1].DutyEndDate);
    }

    [Fact]
    public async Task Updates_the_current_title_and_rank_but_keeps_the_career_start_date()
    {
        database.AddPerson("Sally Ride");
        await Handle(Duty("Sally Ride", "Mission Specialist", "LT", new DateTime(1983, 6, 18)));

        await Handle(Duty("Sally Ride", "Flight Engineer", "CPT", new DateTime(1984, 10, 5)));

        AstronautDetail detail = await SingleDetail();
        Assert.Equal("Flight Engineer", detail.CurrentDutyTitle);
        Assert.Equal("CPT", detail.CurrentRank);
        Assert.Equal(new DateTime(1983, 6, 18), detail.CareerStartDate);
    }

    [Fact]
    public async Task Ends_the_career_the_day_before_retirement_for_an_existing_astronaut()
    {
        database.AddPerson("Sally Ride");
        await Handle(Duty("Sally Ride", "Mission Specialist", "LT", new DateTime(1983, 6, 18)));

        await Handle(Duty("Sally Ride", "RETIRED", "CPT", new DateTime(1987, 8, 15)));

        AstronautDetail detail = await SingleDetail();
        Assert.Equal("RETIRED", detail.CurrentDutyTitle);
        Assert.Equal(new DateTime(1987, 8, 14), detail.CareerEndDate);
    }

    [Fact]
    public async Task Ends_the_career_on_the_retirement_date_when_retirement_is_the_first_duty()
    {
        // Rule 7 would put the end date the day before retirement, but the career also starts on
        // that date, so it would end before it began. The end date matches the start date instead.
        database.AddPerson("Sally Ride");

        await Handle(Duty("Sally Ride", "RETIRED", "CPT", new DateTime(1987, 8, 15)));

        AstronautDetail detail = await SingleDetail();
        Assert.Equal(new DateTime(1987, 8, 15), detail.CareerStartDate);
        Assert.Equal(new DateTime(1987, 8, 15), detail.CareerEndDate);
    }

    [Fact]
    public async Task Adds_a_duty_for_a_person_whose_name_contains_an_apostrophe()
    {
        database.AddPerson("Miles O'Brien");

        await Handle(Duty("Miles O'Brien", "Chief Engineer", "CPO", new DateTime(2024, 1, 15)));

        AstronautDetail detail = await SingleDetail();
        Assert.Equal("Chief Engineer", detail.CurrentDutyTitle);
    }

    [Fact]
    public async Task Stops_without_storing_anything_when_the_request_is_cancelled()
    {
        database.AddPerson("Sally Ride");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Handle(
            Duty("Sally Ride", "Mission Specialist", "LT", new DateTime(1983, 6, 18)), new CancellationToken(canceled: true)));

        using StargateContext verification = database.CreateContext();
        Assert.False(await verification.AstronautDuties.AnyAsync());
        Assert.False(await verification.AstronautDetails.AnyAsync());
    }

    private async Task<CreateAstronautDutyResult> Handle(CreateAstronautDuty request, CancellationToken cancellationToken = default)
    {
        using StargateContext context = database.CreateContext();
        return await new CreateAstronautDutyHandler(context).Handle(request, cancellationToken);
    }

    private async Task<AstronautDetail> SingleDetail()
    {
        using StargateContext context = database.CreateContext();
        return await context.AstronautDetails.AsNoTracking().SingleAsync();
    }

    private async Task<List<AstronautDuty>> DutiesOldestFirst()
    {
        using StargateContext context = database.CreateContext();
        return await context.AstronautDuties.AsNoTracking().OrderBy(duty => duty.DutyStartDate).ToListAsync();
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
