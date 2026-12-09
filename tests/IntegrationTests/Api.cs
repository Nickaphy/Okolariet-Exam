using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace IntegrationTests;

// Small helpers so the tests read like the HTTP calls they make. JSON is read as JsonElement, so the tests check the
// wire format the contract describes (camelCase) instead of the server's own C# types.
public static class Api
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/tokens", new { grantType = "password", email, password }, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await BodyAsync(response)).GetProperty("accessToken").GetString()!;
    }

    public static async Task<JsonElement> BodyAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Json);

    public static string ETag(HttpResponseMessage response) =>
        response.Headers.ETag?.Tag ?? throw new InvalidOperationException("The response has no ETag.");

    public static Guid Id(this JsonElement element) => element.GetProperty("id").GetGuid();

    public static Task<HttpResponseMessage> PostAsync(HttpClient client, string url, object body) =>
        client.PostAsJsonAsync(url, body, Json);

    public static Task<HttpResponseMessage> PutAsync(HttpClient client, string url, object body, string? ifMatch)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent.Create(body, options: Json) };
        if (ifMatch is not null)
            request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return client.SendAsync(request);
    }

    public static string Unique(string prefix) => $"{prefix} {Guid.NewGuid().ToString("N")[..8]}";

    // ---------- building blocks ----------

    public static async Task<(Guid Id, string ETag)> CreateProjectAsync(HttpClient admin)
    {
        var response = await PostAsync(admin, "/api/v1/projects", new { name = Unique("Projekt") });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ((await BodyAsync(response)).Id(), ETag(response));
    }

    public static async Task<(Guid Id, string ETag)> CreatePageAsync(HttpClient admin, Guid projectId, string templateType, int sortOrder = 0)
    {
        var response = await PostAsync(admin, $"/api/v1/projects/{projectId}/modded-templates",
            new { templateType, title = Unique("Side"), sortOrder });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ((await BodyAsync(response)).Id(), ETag(response));
    }

    public static async Task SetStartScreenAsync(HttpClient admin, Guid projectId, string etag, Guid startPageId)
    {
        var response = await PutAsync(admin, $"/api/v1/projects/{projectId}",
            new { name = Unique("Projekt"), mainModdedTemplateId = startPageId }, etag);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // A question with two answers; the first is the correct one unless noneCorrect.
    public static async Task<Question> CreateQuestionAsync(HttpClient admin, Guid quizPageId, bool noneCorrect = false)
    {
        var response = await PostAsync(admin, $"/api/v1/modded-templates/{quizPageId}/questions", new
        {
            text = "Hvad spiser en odder?",
            sortOrder = 0,
            answers = new[]
            {
                new { text = "Fisk", isCorrect = !noneCorrect, sortOrder = 0 },
                new { text = "Græs", isCorrect = false, sortOrder = 1 },
            }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await BodyAsync(response);
        var answers = body.GetProperty("answers").EnumerateArray().OrderBy(a => a.GetProperty("sortOrder").GetInt32()).ToList();
        return new Question(body.Id(), answers[0].Id(), answers[1].Id(), ETag(response));
    }

    public static async Task<int> PublishAsync(HttpClient admin, Guid projectId)
    {
        var response = await admin.PostAsync($"/api/v1/projects/{projectId}/versions", null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await BodyAsync(response)).GetProperty("versionNumber").GetInt32();
    }

    // A published exhibition: a start menu and a quiz page with one question (first answer correct). Version 1.
    public static async Task<PublishedQuiz> PublishedQuizAsync(HttpClient admin)
    {
        var (projectId, projectETag) = await CreateProjectAsync(admin);
        var (menuId, _) = await CreatePageAsync(admin, projectId, "menu-buttons", 0);
        var (quizId, _) = await CreatePageAsync(admin, projectId, "quiz-classic", 1);
        await SetStartScreenAsync(admin, projectId, projectETag, menuId);
        var question = await CreateQuestionAsync(admin, quizId);
        Assert.Equal(1, await PublishAsync(admin, projectId));
        return new PublishedQuiz(projectId, quizId, question);
    }

    public static async Task<Guid> StartSessionAsync(HttpClient kiosk, Guid projectId, int? versionNumber = null)
    {
        var response = await PostAsync(kiosk, "/api/v1/sessions", new { projectId, versionNumber });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await BodyAsync(response)).Id();
    }

    public static Task<HttpResponseMessage> AnswerAsync(HttpClient kiosk, Guid sessionId, Guid questionId, Guid answerId) =>
        PostAsync(kiosk, $"/api/v1/sessions/{sessionId}/results", new { questionId, answerId });
}

public sealed record Question(Guid Id, Guid FirstAnswerId, Guid SecondAnswerId, string ETag);

public sealed record PublishedQuiz(Guid ProjectId, Guid QuizPageId, Question Question);
