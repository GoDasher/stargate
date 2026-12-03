using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StargateAPI.Business.Data;

namespace StargateAPI.Specs.Business.Data;

public sealed class StargateSeederSpecs : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public StargateSeederSpecs()
    {
        connection.Open();
    }

    [Fact]
    public void Seeds_sample_people_when_migrations_are_applied()
    {
        using (StargateContext context = CreateSeedingContext())
        {
            context.Database.Migrate();
        }

        Assert.Equal(
            ["John Doe", "Jane Doe", "Maria Alvarez", "Kenji Watanabe", "Amara Okafor", "Liam Fitzgerald", "Priya Nair"],
            PeopleNames());
    }

    [Fact]
    public async Task Seeds_sample_people_when_migrations_are_applied_asynchronously()
    {
        await using (StargateContext context = CreateSeedingContext())
        {
            await context.Database.MigrateAsync();
        }

        Assert.Equal(7, PeopleNames().Count);
    }

    [Fact]
    public void Gives_an_astronaut_with_several_duties_a_continuous_duty_history()
    {
        using (StargateContext context = CreateSeedingContext())
        {
            context.Database.Migrate();
        }

        using StargateContext query = CreateSeedingContext();
        List<AstronautDuty> duties = query.AstronautDuties.AsNoTracking()
            .Where(duty => duty.Person.Name == "Maria Alvarez")
            .OrderBy(duty => duty.DutyStartDate)
            .ToList();

        Assert.Equal(["Pilot", "Flight Engineer", "Mission Specialist", "Commander"], duties.Select(duty => duty.DutyTitle));
        Assert.Equal(new DateTime(2017, 6, 14), duties[0].DutyEndDate);
        Assert.Equal(new DateTime(2020, 9, 30), duties[1].DutyEndDate);
        Assert.Equal(new DateTime(2023, 4, 30), duties[2].DutyEndDate);
        Assert.Null(duties[3].DutyEndDate);

        AstronautDetail detail = query.AstronautDetails.AsNoTracking().Single(detail => detail.Person.Name == "Maria Alvarez");
        Assert.Equal("Commander", detail.CurrentDutyTitle);
        Assert.Equal("MAJ", detail.CurrentRank);
        Assert.Equal(new DateTime(2015, 3, 1), detail.CareerStartDate);
        Assert.Null(detail.CareerEndDate);
    }

    [Fact]
    public void Ends_a_retired_astronauts_career_the_day_before_retirement()
    {
        using (StargateContext context = CreateSeedingContext())
        {
            context.Database.Migrate();
        }

        using StargateContext query = CreateSeedingContext();
        AstronautDetail detail = query.AstronautDetails.AsNoTracking().Single(detail => detail.Person.Name == "Kenji Watanabe");
        Assert.Equal("RETIRED", detail.CurrentDutyTitle);
        Assert.Equal(new DateTime(2008, 2, 1), detail.CareerStartDate);
        Assert.Equal(new DateTime(2018, 12, 31), detail.CareerEndDate);
    }

    [Fact]
    public void Leaves_a_database_that_already_has_people_unchanged()
    {
        using (StargateContext context = CreateContextWithoutSeeding())
        {
            context.Database.Migrate();
            context.People.Add(new Person { Name = "Sally Ride" });
            context.SaveChanges();
        }

        using (StargateContext context = CreateSeedingContext())
        {
            context.Database.Migrate();
        }

        Assert.Equal(["Sally Ride"], PeopleNames());
    }

    [Fact]
    public void Does_not_seed_twice_when_migrations_are_applied_again()
    {
        using (StargateContext context = CreateSeedingContext())
        {
            context.Database.Migrate();
        }

        using (StargateContext context = CreateSeedingContext())
        {
            context.Database.Migrate();
        }

        Assert.Equal(7, PeopleNames().Count);
    }

    private StargateContext CreateSeedingContext()
    {
        DbContextOptions<StargateContext> options = new DbContextOptionsBuilder<StargateContext>()
            .UseSqlite(connection)
            .UseSeeding(StargateSeeder.Seed)
            .UseAsyncSeeding(StargateSeeder.SeedAsync)
            .Options;

        return new StargateContext(options);
    }

    private StargateContext CreateContextWithoutSeeding()
    {
        DbContextOptions<StargateContext> options = new DbContextOptionsBuilder<StargateContext>()
            .UseSqlite(connection)
            .Options;

        return new StargateContext(options);
    }

    private List<string> PeopleNames()
    {
        using StargateContext context = CreateContextWithoutSeeding();
        return context.People.AsNoTracking().OrderBy(person => person.Id).Select(person => person.Name).ToList();
    }

    public void Dispose()
    {
        connection.Dispose();
    }
}
