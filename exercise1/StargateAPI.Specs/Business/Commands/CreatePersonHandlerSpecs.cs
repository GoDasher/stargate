using Microsoft.EntityFrameworkCore;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Business.Commands;

public sealed class CreatePersonHandlerSpecs : IDisposable
{
    private readonly TestDatabase database = new();

    [Fact]
    public async Task Stores_the_person_and_returns_the_new_id()
    {
        CreatePersonResult result;
        using (StargateContext context = database.CreateContext())
        {
            result = await new CreatePersonHandler(context)
                .Handle(new CreatePerson { Name = "Sally Ride" }, CancellationToken.None);
        }

        using StargateContext verification = database.CreateContext();
        Person stored = await verification.People.AsNoTracking().SingleAsync();
        Assert.Equal("Sally Ride", stored.Name);
        Assert.Equal(stored.Id, result.Id);
        Assert.True(result.Success);
    }

    [Fact]
    public async Task Stops_without_storing_the_person_when_the_request_is_cancelled()
    {
        using (StargateContext context = database.CreateContext())
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new CreatePersonHandler(context)
                .Handle(new CreatePerson { Name = "Sally Ride" }, new CancellationToken(canceled: true)));
        }

        using StargateContext verification = database.CreateContext();
        Assert.False(await verification.People.AnyAsync());
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
