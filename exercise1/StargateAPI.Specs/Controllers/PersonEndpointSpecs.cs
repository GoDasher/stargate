using System.Net;
using System.Net.Http.Json;
using StargateAPI.Business.Commands;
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
    public async Task Rejects_a_duplicate_name_as_a_bad_request()
    {
        await client.PostAsJsonAsync("/Person", "Sally Ride");

        HttpResponseMessage response = await client.PostAsJsonAsync("/Person", "Sally Ride");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        BaseResponse? body = await response.Content.ReadFromJsonAsync<BaseResponse>();
        Assert.Equal("A person named Sally Ride already exists", body?.Message);
    }

    [Fact]
    public async Task Rejects_a_blank_name_as_a_bad_request()
    {
        HttpResponseMessage response = await client.PostAsJsonAsync("/Person", "  ");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Renames_a_person_who_can_then_be_retrieved_by_the_new_name()
    {
        HttpResponseMessage created = await client.PostAsJsonAsync("/Person", "Sally Ride");
        CreatePersonResult? person = await created.Content.ReadFromJsonAsync<CreatePersonResult>();

        HttpResponseMessage response = await client.PutAsJsonAsync("/Person/Sally Ride", "Sally K. Ride");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        UpdatePersonResult? body = await response.Content.ReadFromJsonAsync<UpdatePersonResult>();
        Assert.Equal(person?.Id, body?.Id);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Person/Sally K. Ride")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/Person/Sally Ride")).StatusCode);
    }

    [Fact]
    public async Task Responds_not_found_when_renaming_an_unknown_person()
    {
        HttpResponseMessage response = await client.PutAsJsonAsync("/Person/Nobody", "Sally K. Ride");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        BaseResponse? body = await response.Content.ReadFromJsonAsync<BaseResponse>();
        Assert.Equal("Person not found", body?.Message);
    }

    [Fact]
    public async Task Rejects_a_rename_to_a_name_that_is_taken_as_a_bad_request()
    {
        await client.PostAsJsonAsync("/Person", "Sally Ride");
        await client.PostAsJsonAsync("/Person", "Guion Bluford");

        HttpResponseMessage response = await client.PutAsJsonAsync("/Person/Sally Ride", "Guion Bluford");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        BaseResponse? body = await response.Content.ReadFromJsonAsync<BaseResponse>();
        Assert.Equal("A person named Guion Bluford already exists", body?.Message);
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
