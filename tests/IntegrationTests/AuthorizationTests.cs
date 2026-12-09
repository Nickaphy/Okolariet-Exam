using System.Net;

namespace IntegrationTests;

// The fallback policy: every endpoint needs a logged-in Admin unless it is marked [AllowAnonymous] for the kiosk.
[Collection(ApiCollection.Name)]
public class AuthorizationTests(ApiFactory api)
{
    [Fact]
    public async Task Admin_endpoint_without_a_token_is_401_problem_details()
    {
        var response = await api.Anonymous().GetAsync("/api/v1/projects");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(401, (await Api.BodyAsync(response)).GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Logout_without_a_token_is_401()
    {
        var response = await api.Anonymous().DeleteAsync("/api/v1/auth/tokens/current");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Staff_me_returns_the_logged_in_admin()
    {
        var response = await api.Admin.GetAsync("/api/v1/staff/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ApiFactory.AdminEmail, (await Api.BodyAsync(response)).GetProperty("email").GetString());
    }
}
