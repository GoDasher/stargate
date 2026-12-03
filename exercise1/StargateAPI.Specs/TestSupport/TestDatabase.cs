using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StargateAPI.Business.Data;

namespace StargateAPI.Specs.TestSupport;

/// <summary>
/// A private in-memory SQLite database with the real migrations applied. It lives as long as this
/// object does. The handlers use raw SQL through Dapper, so a relational database is needed; EF
/// Core's InMemory provider can't run those queries.
/// </summary>
internal sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection connection;

    public TestDatabase()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        using StargateContext context = CreateContext();
        context.Database.Migrate();
    }

    /// <summary>
    /// Creates a new context on the shared connection. Use one per handler call, as the API does
    /// with one per request, so change tracking from one step doesn't leak into the next.
    /// </summary>
    public StargateContext CreateContext()
    {
        DbContextOptions<StargateContext> options = new DbContextOptionsBuilder<StargateContext>()
            .UseSqlite(connection)
            .Options;

        return new StargateContext(options);
    }

    public Person AddPerson(string name)
    {
        using StargateContext context = CreateContext();

        var person = new Person { Name = name };
        context.People.Add(person);
        context.SaveChanges();

        return person;
    }

    public void Dispose()
    {
        connection.Dispose();
    }
}
