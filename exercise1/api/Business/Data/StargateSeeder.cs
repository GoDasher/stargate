using Microsoft.EntityFrameworkCore;
using StargateAPI.Business.Commands;

namespace StargateAPI.Business.Data;

/// <summary>
/// Sample data for local development. Register <see cref="Seed"/> with <c>UseSeeding</c> and
/// <see cref="SeedAsync"/> with <c>UseAsyncSeeding</c>; EF Core calls them whenever migrations
/// are applied, so only register them in Development.
/// </summary>
/// <remarks>
/// The data goes through the same command handlers the API uses, so duty end dates, astronaut
/// details and retirement follow the business rules instead of being written by hand.
/// </remarks>
public static class StargateSeeder
{
    public static void Seed(DbContext context, bool storeManagementPerformed)
    {
        // The handlers are async only. Migrate() runs without a synchronization context, so
        // blocking here can't deadlock.
        SeedAsync(context, storeManagementPerformed, CancellationToken.None).GetAwaiter().GetResult();
    }

    public static async Task SeedAsync(DbContext context, bool storeManagementPerformed, CancellationToken cancellationToken)
    {
        var stargateContext = (StargateContext)context;

        if (await stargateContext.People.AnyAsync(cancellationToken))
        {
            return;
        }

        foreach (string name in PeopleNames())
        {
            await new CreatePersonHandler(stargateContext).Handle(new CreatePerson { Name = name }, cancellationToken);
        }

        foreach (CreateAstronautDuty duty in DutiesOldestFirst())
        {
            await new CreateAstronautDutyHandler(stargateContext).Handle(duty, cancellationToken);

            // The handler reads rows with Dapper and then attaches them, which fails if the
            // context still tracks the same rows from the previous duty.
            stargateContext.ChangeTracker.Clear();
        }
    }

    private static string[] PeopleNames()
    {
        // Jane Doe and Priya Nair never get an astronaut assignment.
        return
        [
            "John Doe",
            "Jane Doe",
            "Maria Alvarez",
            "Kenji Watanabe",
            "Amara Okafor",
            "Liam Fitzgerald",
            "Priya Nair"
        ];
    }

    private static CreateAstronautDuty[] DutiesOldestFirst()
    {
        // Each person's duties must be in start date order: the handler ends the current duty
        // the day before the next one starts.
        return
        [
            Duty("John Doe", "Commander", "1LT", new DateTime(2020, 1, 15)),

            Duty("Maria Alvarez", "Pilot", "2LT", new DateTime(2015, 3, 1)),
            Duty("Maria Alvarez", "Flight Engineer", "1LT", new DateTime(2017, 6, 15)),
            Duty("Maria Alvarez", "Mission Specialist", "CPT", new DateTime(2020, 10, 1)),
            Duty("Maria Alvarez", "Commander", "MAJ", new DateTime(2023, 5, 1)),

            Duty("Kenji Watanabe", "Mission Specialist", "CPT", new DateTime(2008, 2, 1)),
            Duty("Kenji Watanabe", "Commander", "MAJ", new DateTime(2012, 8, 1)),
            Duty("Kenji Watanabe", "RETIRED", "LTC", new DateTime(2019, 1, 1)),

            Duty("Amara Okafor", "Pilot", "1LT", new DateTime(2021, 6, 1)),
            Duty("Amara Okafor", "Flight Engineer", "CPT", new DateTime(2024, 3, 1)),

            Duty("Liam Fitzgerald", "Mission Specialist", "2LT", new DateTime(2025, 9, 1))
        ];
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
}
