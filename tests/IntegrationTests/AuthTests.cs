using System.Net;
using System.Net.Http.Headers;

namespace IntegrationTests;

// POST /auth/tokens (rate limited to 10 per minute per client, so this class logs in as few times as possible)
// and DELETE /auth/tokens/current. The full refresh flow is also in Host/Testing/auth.http.
[Collection(ApiCollection.Name)]
public class AuthTests(ApiFactory api)
{
    [Fact]
    public async Task Login_with_valid_credentials_returns_201_with_both_tokens()
    {
        var response = await Api.PostAsync(api.Anonymous(), "/api/v1/auth/tokens",
            new { grantType = "password", email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await Api.BodyAsync(response);
        Assert.False(string.IsNullOrEmpty(body.GetProperty("accessToken").GetString()));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("refreshToken").GetString()));
        Assert.Equal("Bearer", body.GetProperty("tokenType").GetString());
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Login_with_unknown_email_is_401()
    {
        var response = await Api.PostAsync(api.Anonymous(), "/api/v1/auth/tokens",
            new { grantType = "password", email = $"nobody-{Guid.NewGuid():N}@example.com", password = "Wrong#Password123" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_without_password_is_400()
    {
        var response = await Api.PostAsync(api.Anonymous(), "/api/v1/auth/tokens",
            new { grantType = "password", email = ApiFactory.AdminEmail });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_grant_type_is_400()
    {
        var response = await Api.PostAsync(api.Anonymous(), "/api/v1/auth/tokens", new { grantType = "client_credentials" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_rotates_the_token_and_the_old_one_cannot_be_used_again()
    {
        var client = api.Anonymous();
        var login = await Api.BodyAsync(await Api.PostAsync(client, "/api/v1/auth/tokens",
            new { grantType = "password", email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword }));
        var firstRefresh = login.GetProperty("refreshToken").GetString();

        var refreshed = await Api.PostAsync(client, "/api/v1/auth/tokens", new { grantType = "refresh_token", refreshToken = firstRefresh });
        var reused = await Api.PostAsync(client, "/api/v1/auth/tokens", new { grantType = "refresh_token", refreshToken = firstRefresh });

        Assert.Equal(HttpStatusCode.Created, refreshed.StatusCode);
        Assert.NotEqual(firstRefresh, (await Api.BodyAsync(refreshed)).GetProperty("refreshToken").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);
    }

    [Fact]
    public async Task Logout_with_a_token_is_204()
    {
        var client = api.Anonymous();
        var token = await Api.LoginAsync(client, ApiFactory.AdminEmail, ApiFactory.AdminPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.DeleteAsync("/api/v1/auth/tokens/current");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
