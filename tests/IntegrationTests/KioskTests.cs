using System.Net;

namespace IntegrationTests;

// The guest's way through a quiz at the kiosk (all anonymous): session, answers, saved score, summary.
// A session plays one published version, and answers are scored against that version, not against the draft.
[Collection(ApiCollection.Name)]
public class KioskTests(ApiFactory api)
{
    [Fact]
    public async Task Session_plays_the_latest_published_version()
    {
        var quiz = await Api.PublishedQuizAsync(api.Admin);

        var response = await Api.PostAsync(api.Anonymous(), "/api/v1/sessions", new { projectId = quiz.ProjectId });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(1, (await Api.BodyAsync(response)).GetProperty("versionNumber").GetInt32());
    }

    [Fact]
    public async Task Session_can_play_the_version_the_kiosk_shows()
    {
        var quiz = await Api.PublishedQuizAsync(api.Admin);
        await Api.PublishAsync(api.Admin, quiz.ProjectId);   // version 2 exists, the kiosk still shows 1

        var response = await Api.PostAsync(api.Anonymous(), "/api/v1/sessions", new { projectId = quiz.ProjectId, versionNumber = 1 });

        Assert.Equal(1, (await Api.BodyAsync(response)).GetProperty("versionNumber").GetInt32());
    }

    [Fact]
    public async Task Session_for_an_unpublished_project_is_422()
    {
        var (projectId, _) = await Api.CreateProjectAsync(api.Admin);

        var response = await Api.PostAsync(api.Anonymous(), "/api/v1/sessions", new { projectId });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Correct_answer_is_recorded_as_correct()
    {
        var quiz = await Api.PublishedQuizAsync(api.Admin);
        var kiosk = api.Anonymous();
        var sessionId = await Api.StartSessionAsync(kiosk, quiz.ProjectId);

        var response = await Api.AnswerAsync(kiosk, sessionId, quiz.Question.Id, quiz.Question.FirstAnswerId);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await Api.BodyAsync(response);
        Assert.True(body.GetProperty("isCorrect").GetBoolean());
        Assert.Equal(quiz.Question.FirstAnswerId, body.GetProperty("correctAnswerId").GetGuid());
    }

    [Fact]
    public async Task Answering_the_same_question_twice_is_409()
    {
        var quiz = await Api.PublishedQuizAsync(api.Admin);
        var kiosk = api.Anonymous();
        var sessionId = await Api.StartSessionAsync(kiosk, quiz.ProjectId);
        await Api.AnswerAsync(kiosk, sessionId, quiz.Question.Id, quiz.Question.FirstAnswerId);

        var second = await Api.AnswerAsync(kiosk, sessionId, quiz.Question.Id, quiz.Question.SecondAnswerId);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Answer_is_scored_against_the_published_version_after_the_draft_changed()
    {
        var quiz = await Api.PublishedQuizAsync(api.Admin);
        var kiosk = api.Anonymous();
        var sessionId = await Api.StartSessionAsync(kiosk, quiz.ProjectId);

        // Staff make the other answer the correct one in the draft, without publishing.
        var edit = await Api.PutAsync(api.Admin, $"/api/v1/questions/{quiz.Question.Id}", new
        {
            text = "Hvad spiser en odder?",
            sortOrder = 0,
            answers = new[]
            {
                new { id = quiz.Question.FirstAnswerId, text = "Fisk", isCorrect = false, sortOrder = 0 },
                new { id = quiz.Question.SecondAnswerId, text = "Græs", isCorrect = true, sortOrder = 1 },
            }
        }, quiz.Question.ETag);
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);

        var response = await Api.AnswerAsync(kiosk, sessionId, quiz.Question.Id, quiz.Question.FirstAnswerId);

        Assert.True((await Api.BodyAsync(response)).GetProperty("isCorrect").GetBoolean());
    }

    [Fact]
    public async Task Saving_a_score_after_answering_every_question_returns_201()
    {
        var quiz = await Api.PublishedQuizAsync(api.Admin);
        var kiosk = api.Anonymous();
        var sessionId = await Api.StartSessionAsync(kiosk, quiz.ProjectId);
        await Api.AnswerAsync(kiosk, sessionId, quiz.Question.Id, quiz.Question.FirstAnswerId);
        var words = (await Api.BodyAsync(await kiosk.GetAsync("/api/v1/nickname-suggestions"))).EnumerateArray().Select(w => w.Id()).Distinct().ToList();

        var response = await Api.PostAsync(kiosk, "/api/v1/users", new
        {
            sessionId,
            moddedTemplateId = quiz.QuizPageId,
            nickname = new { firstWordId = words[0], secondWordId = words[1], number = 7 }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var score = (await Api.BodyAsync(response)).GetProperty("score");
        Assert.Equal(1, score.GetProperty("correct").GetInt32());
        Assert.Equal(1, score.GetProperty("totalQuestions").GetInt32());
    }

    [Fact]
    public async Task Saving_a_score_before_answering_is_422()
    {
        var quiz = await Api.PublishedQuizAsync(api.Admin);
        var kiosk = api.Anonymous();
        var sessionId = await Api.StartSessionAsync(kiosk, quiz.ProjectId);
        var words = (await Api.BodyAsync(await kiosk.GetAsync("/api/v1/nickname-suggestions"))).EnumerateArray().Select(w => w.Id()).Distinct().ToList();

        var response = await Api.PostAsync(kiosk, "/api/v1/users", new
        {
            sessionId,
            moddedTemplateId = quiz.QuizPageId,
            nickname = new { firstWordId = words[0], secondWordId = words[1], number = 7 }
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Session_summary_counts_the_questions_of_the_published_version()
    {
        var quiz = await Api.PublishedQuizAsync(api.Admin);
        var kiosk = api.Anonymous();
        var sessionId = await Api.StartSessionAsync(kiosk, quiz.ProjectId);
        await Api.AnswerAsync(kiosk, sessionId, quiz.Question.Id, quiz.Question.FirstAnswerId);
        await Api.CreateQuestionAsync(api.Admin, quiz.QuizPageId);   // added to the draft only

        var summary = await Api.BodyAsync(await kiosk.GetAsync($"/api/v1/sessions/{sessionId}"));

        Assert.Equal(1, summary.GetProperty("totalQuestions").GetInt32());
        Assert.Equal(1, summary.GetProperty("correct").GetInt32());
    }
}
