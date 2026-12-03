using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;

namespace StargateAPI.Specs.TestSupport;

/// <summary>
/// Builds up a person's astronaut career through the real command handler, so query specs
/// read data shaped exactly as the API writes it.
/// </summary>
internal sealed class AstronautCareer
{
    private readonly TestDatabase database;
    private readonly string name;

    public AstronautCareer(TestDatabase database, string name)
    {
        this.database = database;
        this.name = name;
    }

    public async Task AddDuty(string dutyTitle, string rank, DateTime dutyStartDate)
    {
        using StargateContext context = database.CreateContext();

        var request = new CreateAstronautDuty
        {
            Name = name,
            Rank = rank,
            DutyTitle = dutyTitle,
            DutyStartDate = dutyStartDate
        };

        await new CreateAstronautDutyHandler(context).Handle(request, CancellationToken.None);
    }
}
