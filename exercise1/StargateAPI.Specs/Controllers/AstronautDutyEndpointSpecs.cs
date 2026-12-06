using System.Net;
using System.Net.Http.Json;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Queries;
using StargateAPI.Controllers;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Controllers;

[Trait("Category", TestCategories.Integration)]
public sealed class AstronautDutyEndpointSpecs : IDisposable
{
    private readonly StargateApiFactory factory = new();
    private readonly HttpClient client;

    public AstronautDutyEndpointSpecs()
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task Adds_a_duty_for_an_existing_person_and_returns_its_id()
    {
        await client.PostAsJsonAsync("/Person", "Sally Ride");

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/AstronautDuty", Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CreateAstronautDutyResult? body = await response.Content.ReadFromJsonAsync<CreateAstronautDutyResult>();
        Assert.NotNull(body?.Id);
    }

    [Fact]
    public async Task Returns_the_duty_history_for_a_person()
    {
        await client.PostAsJsonAsync("/Person", "Sally Ride");
        await client.PostAsJsonAsync("/AstronautDuty", Duty("Sally Ride", "Mission Specialist", new DateTime(1983, 6, 18)));
        await client.PostAsJsonAsync("/AstronautDuty", Duty("Sally Ride", "Flight Engineer", new DateTime(1984, 10, 5)));

        GetAstronautDutiesByNameResult? body =
            await client.GetFromJsonAsync<GetAstronautDutiesByNameResult>("/AstronautDuty/Sally Ride");

        Assert.Equal(
            new[] { "Flight Engineer", "Mission Specialist" },
            body?.AstronautDuties.Select(duty => duty.DutyTitle));
    }

    [Fact]
    public async Task Responds_not_found_with_a_json_response_when_adding_a_duty_for_an_unknown_person()
    {
        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/AstronautDuty", Duty("Nobody", "Mission Specialist", new DateTime(1983, 6, 18)));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        BaseResponse? body = await response.Content.ReadFromJsonAsync<BaseResponse>();
        Assert.False(body?.Success);
        Assert.Equal("Person not found", body?.Message);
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
        client.Dispose();
        factory.Dispose();
    }
}
