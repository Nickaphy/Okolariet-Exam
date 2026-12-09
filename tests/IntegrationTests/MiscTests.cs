using System.Net;
using System.Net.Http.Headers;

namespace IntegrationTests;

// Nickname words, uploaded files and the template catalog.
[Collection(ApiCollection.Name)]
public class MiscTests(ApiFactory api)
{
    // A 1x1 transparent PNG.
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    private Task<HttpResponseMessage> UploadAsync(byte[] bytes, string fileName, string contentType)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        var form = new MultipartFormDataContent { { file, "file", fileName } };
        return api.Admin.PostAsync("/api/v1/assets", form);
    }

    [Fact]
    public async Task Nickname_suggestions_are_public_for_the_kiosk()
    {
        var response = await api.Anonymous().GetAsync("/api/v1/nickname-suggestions");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await Api.BodyAsync(response)).GetArrayLength() >= 2);
    }

    [Fact]
    public async Task Admin_can_add_a_nickname_word_and_a_duplicate_is_409()
    {
        var text = "Ord" + new string(Guid.NewGuid().ToString("N").Where(char.IsLetter).Take(8).Select(c => (char)('a' + c % 26)).ToArray());

        var first = await Api.PostAsync(api.Admin, "/api/v1/nickname-words", new { text });
        var again = await Api.PostAsync(api.Admin, "/api/v1/nickname-words", new { text });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task Uploaded_picture_can_be_downloaded_without_a_login()
    {
        var upload = await UploadAsync(Png, "odder.png", "image/png");
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var id = (await Api.BodyAsync(upload)).Id();

        var download = await api.Anonymous().GetAsync($"/api/v1/assets/{id}");

        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("image/png", download.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Png, await download.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Unsupported_file_type_is_422()
    {
        var response = await UploadAsync("hej"u8.ToArray(), "noter.txt", "text/plain");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Template_catalog_lists_the_quiz_templates()
    {
        var response = await api.Admin.GetAsync("/api/v1/templates");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var types = (await Api.BodyAsync(response)).EnumerateArray().Select(t => t.GetProperty("type").GetString()).ToList();
        Assert.Contains("quiz-classic", types);
        Assert.Contains("menu-buttons", types);
    }
}
