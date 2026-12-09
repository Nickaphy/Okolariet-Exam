using System.Net;

namespace IntegrationTests;

// /questions: a question and its answers are one aggregate, saved together in one PUT with one ETag.
[Collection(ApiCollection.Name)]
public class QuestionTests(ApiFactory api)
{
    private async Task<Guid> QuizPageAsync()
    {
        var (projectId, _) = await Api.CreateProjectAsync(api.Admin);
        return (await Api.CreatePageAsync(api.Admin, projectId, "quiz-classic")).Id;
    }

    [Fact]
    public async Task Question_on_a_page_without_questions_is_422()
    {
        var (projectId, _) = await Api.CreateProjectAsync(api.Admin);
        var (menuId, _) = await Api.CreatePageAsync(api.Admin, projectId, "menu-buttons");

        var response = await Api.PostAsync(api.Admin, $"/api/v1/modded-templates/{menuId}/questions", new { text = "Hvorfor?", sortOrder = 0 });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Create_with_answers_returns_201_with_the_answers_and_an_etag()
    {
        var quizId = await QuizPageAsync();

        var response = await Api.PostAsync(api.Admin, $"/api/v1/modded-templates/{quizId}/questions", new
        {
            text = "Hvor gammel bliver en odder?",
            sortOrder = 0,
            answers = new[] { new { text = "10 år", isCorrect = true, sortOrder = 0 }, new { text = "50 år", isCorrect = false, sortOrder = 1 } }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(2, (await Api.BodyAsync(response)).GetProperty("answers").GetArrayLength());
        Assert.NotNull(response.Headers.ETag);
    }

    [Fact]
    public async Task Put_replaces_the_answers_in_one_save()
    {
        var question = await Api.CreateQuestionAsync(api.Admin, await QuizPageAsync());

        // Keep and rename the first answer, leave the second out (removed), add a new one.
        var response = await Api.PutAsync(api.Admin, $"/api/v1/questions/{question.Id}", new
        {
            text = "Hvad spiser en odder?",
            sortOrder = 0,
            answers = new object[]
            {
                new { id = question.FirstAnswerId, text = "Fisk og krebs", isCorrect = true, sortOrder = 0 },
                new { text = "Bær", isCorrect = false, sortOrder = 1 },
            }
        }, question.ETag);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var answers = (await Api.BodyAsync(response)).GetProperty("answers").EnumerateArray().ToList();
        Assert.Equal(2, answers.Count);
        Assert.Contains(answers, a => a.Id() == question.FirstAnswerId && a.GetProperty("text").GetString() == "Fisk og krebs");
        Assert.DoesNotContain(answers, a => a.Id() == question.SecondAnswerId);
    }

    [Fact]
    public async Task Put_without_if_match_is_428()
    {
        var question = await Api.CreateQuestionAsync(api.Admin, await QuizPageAsync());

        var response = await Api.PutAsync(api.Admin, $"/api/v1/questions/{question.Id}", new { text = "Ny tekst", sortOrder = 0 }, null);

        Assert.Equal((HttpStatusCode)428, response.StatusCode);
    }

    [Fact]
    public async Task Put_with_a_stale_etag_after_an_answer_change_is_412()
    {
        var question = await Api.CreateQuestionAsync(api.Admin, await QuizPageAsync());
        var answersOnly = new
        {
            text = "Hvad spiser en odder?",
            sortOrder = 0,
            answers = new[] { new { id = question.FirstAnswerId, text = "Fisk", isCorrect = true, sortOrder = 0 } }
        };
        await Api.PutAsync(api.Admin, $"/api/v1/questions/{question.Id}", answersOnly, question.ETag);   // someone else saves first

        var response = await Api.PutAsync(api.Admin, $"/api/v1/questions/{question.Id}", new { text = "Min tekst", sortOrder = 0 }, question.ETag);

        Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
    }

    [Fact]
    public async Task Put_with_an_answer_from_another_question_is_404()
    {
        var quizId = await QuizPageAsync();
        var question = await Api.CreateQuestionAsync(api.Admin, quizId);
        var other = await Api.CreateQuestionAsync(api.Admin, quizId);

        var response = await Api.PutAsync(api.Admin, $"/api/v1/questions/{question.Id}", new
        {
            text = "Hvad spiser en odder?",
            sortOrder = 0,
            answers = new[] { new { id = other.FirstAnswerId, text = "Fisk", isCorrect = true, sortOrder = 0 } }
        }, question.ETag);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Deleted_question_is_gone_afterwards()
    {
        var question = await Api.CreateQuestionAsync(api.Admin, await QuizPageAsync());

        var response = await api.Admin.DeleteAsync($"/api/v1/questions/{question.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Admin.GetAsync($"/api/v1/questions/{question.Id}")).StatusCode);
    }
}
