using Application.Helpers;
using Application.OutBoundPort.IStatisticsRepository;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.Statistics
{
    // They only count and delete; percentages are calculated in Application. All counting happens in SQL.

    public sealed class GetProjectResultCountsAdapter(OkolarietDbContext db) : IGetProjectResultCountsAsync
    {
        public async Task<ProjectResultCounts> GetProjectResultCountsAsync(Guid projectId, CancellationToken ct)
        {
            var sessions = db.Sessions.Where(s => s.ProjectId == projectId);

            // QuizResult has no ProjectId: it belongs to a project through its session.
            var results = db.QuizResults.Where(r => sessions.Any(s => s.Id == r.SessionId));

            var totalSessions = await sessions.CountAsync(ct);
            var totalAnswers = await results.CountAsync(ct);
            var correctAnswers = await results.CountAsync(r => r.IsCorrect, ct);
            return new ProjectResultCounts(totalSessions, totalAnswers, correctAnswers);
        }
    }

    public sealed class GetQuestionResultCountsAdapter(OkolarietDbContext db) : IGetQuestionResultCountsAsync
    {
        public async Task<QuestionResultCounts> GetQuestionResultCountsAsync(Guid questionId, CancellationToken ct)
        {
            var results = db.QuizResults.Where(r => r.QuestionId == questionId);

            var countByAnswer = await results
                .GroupBy(r => r.AnswerId)
                .Select(g => new { AnswerId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.AnswerId, x => x.Count, ct);

            var correctAnswers = await results.CountAsync(r => r.IsCorrect, ct);

            // Every current option (0 if nobody picked it), in the question's order; a removed option is listed only if it has results.
            var options = await db.Answers
                .AsNoTracking()
                .Where(a => a.QuestionId == questionId)
                .OrderBy(a => a.SortOrder)
                .Select(a => new { a.Id, a.IsActive })
                .ToListAsync(ct);

            var answers = new List<AnswerCount>();
            foreach (var option in options)
            {
                var count = countByAnswer.GetValueOrDefault(option.Id);
                if (option.IsActive || count > 0)
                    answers.Add(new AnswerCount(option.Id, count));
            }

            return new QuestionResultCounts(answers, correctAnswers);
        }
    }

    public sealed class DeleteProjectResultsAdapter(OkolarietDbContext db) : IDeleteProjectResultsAsync
    {
        // One DELETE on Sessions: the foreign keys from QuizResults and Users are ON DELETE CASCADE,
        // so answers and saved scores go in the same statement.
        public Task DeleteProjectResultsAsync(Guid projectId, CancellationToken ct) =>
            db.Sessions.Where(s => s.ProjectId == projectId).ExecuteDeleteAsync(ct);
    }

    public sealed class DeleteQuestionResultsAdapter(OkolarietDbContext db) : IDeleteQuestionResultsAsync
    {
        public Task DeleteQuestionResultsAsync(Guid questionId, CancellationToken ct) =>
            db.QuizResults.Where(r => r.QuestionId == questionId).ExecuteDeleteAsync(ct);
    }
}
