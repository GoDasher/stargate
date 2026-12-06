using Microsoft.EntityFrameworkCore;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Business.Data;

public sealed class PersonSpecs : IDisposable
{
    private readonly TestDatabase database = new();

    [Fact]
    public void Rejects_a_second_person_with_the_same_name()
    {
        database.AddPerson("Sally Ride");

        Assert.Throws<DbUpdateException>(() => database.AddPerson("Sally Ride"));
    }

    public void Dispose()
    {
        database.Dispose();
    }
}
