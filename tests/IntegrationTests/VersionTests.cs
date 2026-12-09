using System.Net;

namespace IntegrationTests;

// Publishing (/versions) and what the kiosk reads.
[Collection(ApiCollection.Name)]
public class VersionTests(ApiFactory api)
{
    [Fact]
    public async Task Publishing_twice_gives_version_1_then_2_and_updates_the_project()
    {
        var quiz = await Api.PublishedQuizAsync(api.Admin);

        var second = await Api.PublishAsync(api.Admin, quiz.ProjectId);

        Assert.Equal(2, second);
        var project = await Api.BodyAsync(await api.Admin.GetAsync($"/api/v1/projects/{quiz.ProjectId}"));
        Assert.Equal(2, project.GetProperty("latestVersionNumber").GetInt32());
    }

    [Fact]
    public async Task Publishing_without_a_start_screen_is_422()
    {
        var (projectId, _) = await Api.CreateProjectAsync(api.Admin);

        var response = await api.Admin.PostAsync($"/api/v1/projects/{projectId}/versions", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Publishing_a_question_without_a_correct_answer_is_422()
    {
        var (projectId, etag) = await Api.CreateProjectAsync(api.Admin);
        var (menuId, _) = await Api.CreatePageAsync(api.Admin, projectId, "menu-buttons");
        var (quizId, _) = await Api.CreatePageAsync(api.Admin, projectId, "quiz-classic", 1);
        await Api.SetStartScreenAsync(api.Admin, projectId, etag, menuId);
        await Api.CreateQuestionAsync(api.Admin, quizId, noneCorrect: true);

        var response = await api.Admin.PostAsync($"/api/v1/projects/{projectId}/versions", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Latest_version_is_public_and_never_reveals_the_correct_answer()
    {
        var quiz = await Api.PublishedQuizAsync(api.Admin);

        var response = await api.Anonymous().GetAsync($"/api/v1/projects/{quiz.ProjectId}/versions/latest");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains(quiz.Question.FirstAnswerId.ToString(), json);
        Assert.DoesNotContain("isCorrect", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("correctAnswers", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Draft_preview_requires_a_login()
    {
        var quiz = await Api.PublishedQuizAsync(api.Admin);

        var response = await api.Anonymous().GetAsync($"/api/v1/projects/{quiz.ProjectId}/versions/draft");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
