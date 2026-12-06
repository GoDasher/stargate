using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using StargateAPI.Business.Data;
using StargateAPI.Business.Queries;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Controllers;

[Trait("Category", TestCategories.Integration)]
public sealed class ProcessLogEndpointSpecs
{
    [Fact]
    public async Task Lists_the_logs_stored_in_the_database()
    {
        using var factory = new StargateApiFactory();
        HttpClient client = factory.CreateClient();
        AddLog(factory, "Error", "Unhandled exception while processing GET /Person");

        GetProcessLogsResult? body = await client.GetFromJsonAsync<GetProcessLogsResult>("/ProcessLog?level=Error&take=10");

        ProcessLog log = Assert.Single(body!.ProcessLogs);
        Assert.Equal("Unhandled exception while processing GET /Person", log.Message);
    }

    [Fact]
    public async Task Rejects_too_many_entries_as_a_bad_request()
    {
        using var factory = new StargateApiFactory();

        HttpResponseMessage response = await factory.CreateClient().GetAsync("/ProcessLog?take=501");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Is_not_available_outside_development()
    {
        using var factory = new StargateApiFactory(environment: "Production");

        HttpResponseMessage response = await factory.CreateClient().GetAsync("/ProcessLog");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static void AddLog(StargateApiFactory factory, string level, string message)
    {
        using IServiceScope scope = factory.Services.CreateScope();
        StargateContext context = scope.ServiceProvider.GetRequiredService<StargateContext>();
        context.ProcessLogs.Add(new ProcessLog { Timestamp = DateTime.UtcNow, Level = level, Message = message });
        context.SaveChanges();
    }
}
