using System.Net;

namespace IntegrationTests;

// /projects, including optimistic concurrency with ETag / If-Match.
[Collection(ApiCollection.Name)]
public class ProjectTests(ApiFactory api)
{
    [Fact]
    public async Task Create_returns_201_with_location_and_etag()
    {
        var response = await Api.PostAsync(api.Admin, "/api/v1/projects", new { name = Api.Unique("Udstilling") });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await Api.BodyAsync(response)).Id();
        Assert.EndsWith($"/api/v1/projects/{id}", response.Headers.Location?.ToString());
        Assert.NotNull(response.Headers.ETag);
    }

    [Fact]
    public async Task Create_with_empty_name_is_400()
    {
        var response = await Api.PostAsync(api.Admin, "/api/v1/projects", new { name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_unknown_project_is_404()
    {
        var response = await api.Admin.GetAsync($"/api/v1/projects/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_with_the_current_etag_saves_and_returns_a_new_etag()
    {
        var (id, etag) = await Api.CreateProjectAsync(api.Admin);

        var response = await Api.PutAsync(api.Admin, $"/api/v1/projects/{id}", new { name = "Nyt navn" }, etag);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Nyt navn", (await Api.BodyAsync(response)).GetProperty("name").GetString());
        Assert.NotEqual(etag, Api.ETag(response));
    }

    [Fact]
    public async Task Update_without_if_match_is_428()
    {
        var (id, _) = await Api.CreateProjectAsync(api.Admin);

        var response = await Api.PutAsync(api.Admin, $"/api/v1/projects/{id}", new { name = "Nyt navn" }, ifMatch: null);

        Assert.Equal((HttpStatusCode)428, response.StatusCode);
    }

    [Fact]
    public async Task Update_with_a_stale_etag_is_412_and_keeps_the_first_save()
    {
        var (id, etag) = await Api.CreateProjectAsync(api.Admin);
        await Api.PutAsync(api.Admin, $"/api/v1/projects/{id}", new { name = "Første" }, etag);

        var second = await Api.PutAsync(api.Admin, $"/api/v1/projects/{id}", new { name = "Anden" }, etag);

        Assert.Equal(HttpStatusCode.PreconditionFailed, second.StatusCode);
        var current = await Api.BodyAsync(await api.Admin.GetAsync($"/api/v1/projects/{id}"));
        Assert.Equal("Første", current.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Delete_removes_the_project()
    {
        var (id, _) = await Api.CreateProjectAsync(api.Admin);

        var response = await api.Admin.DeleteAsync($"/api/v1/projects/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Admin.GetAsync($"/api/v1/projects/{id}")).StatusCode);
    }
}
