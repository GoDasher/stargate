using System.Net;
using System.Net.Http.Json;
using StargateAPI.Business.Queries;
using StargateAPI.Controllers;
using StargateAPI.Specs.TestSupport;

namespace StargateAPI.Specs.Controllers;

[Trait("Category", TestCategories.Integration)]
public sealed class PersonEndpointSpecs : IDisposable
{
    private readonly StargateApiFactory factory = new();
    private readonly HttpClient client;

    public PersonEndpointSpecs()
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task Creates_a_person_who_can_then_be_retrieved_by_name()
    {
        HttpResponseMessage created = await client.PostAsJsonAsync("/Person", "Sally Ride");

        HttpResponseMessage retrieved = await client.GetAsync("/Person/Sally Ride");

        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        GetPersonByNameResult? body = await retrieved.Content.ReadFromJsonAsync<GetPersonByNameResult>();
        Assert.Equal("Sally Ride", body?.Person?.Name);
    }

    [Fact]
    public async Task Lists_everyone_who_has_been_created()
    {
        await client.PostAsJsonAsync("/Person", "Sally Ride");
        await client.PostAsJsonAsync("/Person", "Guion Bluford");

        GetPeopleResult? body = await client.GetFromJsonAsync<GetPeopleResult>("/Person");

        Assert.Equal(
            new[] { "Guion Bluford", "Sally Ride" },
            body?.People.Select(person => person.Name).Order());
    }

    [Fact]
    public async Task Responds_not_found_for_an_unknown_name()
    {
        HttpResponseMessage response = await client.GetAsync("/Person/Nobody");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        BaseResponse? body = await response.Content.ReadFromJsonAsync<BaseResponse>();
        Assert.False(body?.Success);
        Assert.Equal("Person not found", body?.Message);
    }

    [Fact]
    [Trait("Category", TestCategories.KnownBug)]
    public async Task Rejects_a_duplicate_name_as_a_bad_request()
    {
        // Bug: rule 1 says a person is uniquely identified by name. CreatePersonPreProcessor
        // has the right check, but Program.cs only registers CreateAstronautDutyPreProcessor and
        // MediatR's assembly scan doesn't pick up pre-processors, so the check never runs and
        // the duplicate is stored with 200 OK.
        await client.PostAsJsonAsync("/Person", "Sally Ride");

        HttpResponseMessage response = await client.PostAsJsonAsync("/Person", "Sally Ride");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    [Trait("Category", TestCategories.KnownBug)]
    public async Task Rejects_a_blank_name_as_a_bad_request()
    {
        // Bug: no defensive checks on input, so a person with an empty name is stored.
        HttpResponseMessage response = await client.PostAsJsonAsync("/Person", "  ");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Retrieves_a_person_whose_name_contains_an_apostrophe()
    {
        await client.PostAsJsonAsync("/Person", "Miles O'Brien");

        HttpResponseMessage response = await client.GetAsync("/Person/Miles O'Brien");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        GetPersonByNameResult? body = await response.Content.ReadFromJsonAsync<GetPersonByNameResult>();
        Assert.Equal("Miles O'Brien", body?.Person?.Name);
    }

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
    }
}
