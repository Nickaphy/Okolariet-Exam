using System.Net;

namespace IntegrationTests;

// /modded-templates (the pages of an exhibition) and their slots (/items).
[Collection(ApiCollection.Name)]
public class PageTests(ApiFactory api)
{
    [Fact]
    public async Task Create_page_returns_201_with_etag()
    {
        var (projectId, _) = await Api.CreateProjectAsync(api.Admin);

        var response = await Api.PostAsync(api.Admin, $"/api/v1/projects/{projectId}/modded-templates",
            new { templateType = "fact-hero", title = "Odderen", sortOrder = 0 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("fact-hero", (await Api.BodyAsync(response)).GetProperty("templateType").GetString());
        Assert.NotNull(response.Headers.ETag);
    }

    [Fact]
    public async Task Create_page_with_unknown_template_type_is_422()
    {
        var (projectId, _) = await Api.CreateProjectAsync(api.Admin);

        var response = await Api.PostAsync(api.Admin, $"/api/v1/projects/{projectId}/modded-templates",
            new { templateType = "does-not-exist", title = "Side", sortOrder = 0 });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Update_page_without_if_match_is_428()
    {
        var (projectId, _) = await Api.CreateProjectAsync(api.Admin);
        var (pageId, _) = await Api.CreatePageAsync(api.Admin, projectId, "menu-buttons");

        var response = await Api.PutAsync(api.Admin, $"/api/v1/modded-templates/{pageId}", new { title = "Ny titel", sortOrder = 0 }, null);

        Assert.Equal((HttpStatusCode)428, response.StatusCode);
    }

    [Fact]
    public async Task Update_page_with_idle_time_out_of_range_is_422()
    {
        var (projectId, _) = await Api.CreateProjectAsync(api.Admin);
        var (pageId, etag) = await Api.CreatePageAsync(api.Admin, projectId, "menu-buttons");

        var response = await Api.PutAsync(api.Admin, $"/api/v1/modded-templates/{pageId}",
            new { title = "Ny titel", sortOrder = 0, idleSeconds = 5 }, etag);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Delete_page_is_204()
    {
        var (projectId, _) = await Api.CreateProjectAsync(api.Admin);
        var (pageId, _) = await Api.CreatePageAsync(api.Admin, projectId, "fact-hero");

        var response = await api.Admin.DeleteAsync($"/api/v1/modded-templates/{pageId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Admin.GetAsync($"/api/v1/modded-templates/{pageId}")).StatusCode);
    }

    [Fact]
    public async Task Setting_a_slot_creates_it_first_and_replaces_it_after()
    {
        var (projectId, _) = await Api.CreateProjectAsync(api.Admin);
        var (pageId, _) = await Api.CreatePageAsync(api.Admin, projectId, "menu-buttons");

        var first = await Api.PutAsync(api.Admin, $"/api/v1/modded-templates/{pageId}/items/title", new { text = "Velkommen" }, null);
        var second = await Api.PutAsync(api.Admin, $"/api/v1/modded-templates/{pageId}/items/title", new { text = "Hej" }, null);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal("Hej", (await Api.BodyAsync(second)).GetProperty("text").GetString());
    }

    [Fact]
    public async Task Text_longer_than_the_slot_allows_is_422()
    {
        var (projectId, _) = await Api.CreateProjectAsync(api.Admin);
        var (pageId, _) = await Api.CreatePageAsync(api.Admin, projectId, "menu-buttons");

        var response = await Api.PutAsync(api.Admin, $"/api/v1/modded-templates/{pageId}/items/title", new { text = new string('a', 61) }, null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Button_to_a_page_in_another_project_is_422()
    {
        var (projectId, _) = await Api.CreateProjectAsync(api.Admin);
        var (menuId, _) = await Api.CreatePageAsync(api.Admin, projectId, "menu-buttons");
        var (otherProjectId, _) = await Api.CreateProjectAsync(api.Admin);
        var (otherPageId, _) = await Api.CreatePageAsync(api.Admin, otherProjectId, "fact-hero");

        var response = await Api.PutAsync(api.Admin, $"/api/v1/modded-templates/{menuId}/items/button1",
            new { text = "Gå", targetModdedTemplateId = otherPageId }, null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }
}
