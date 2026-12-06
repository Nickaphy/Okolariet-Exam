using Application.Helpers;
using Application.OutBoundPort.IStatisticsRepository;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.Statistics
{
    // EF Core adapters for the Statistics ports. They only count and delete; the percentages are
    // calculated in Application (UseCases/Statistics). All counting happens in SQL (COUNT/GROUP BY).

    public sealed class GetProjectResultCountsAdapter(OkolarietDbContext db) : IGetProjectResultCountsAsync
    {
        public async Task<ProjectResultCounts> GetProjectResultCountsAsync(Guid projectId, CancellationToken ct)
        {
            var sessions = db.Sessions.Where(s => s.ProjectId == projectId);

            // QuizResult has no ProjectId: a result belongs to the project through its session.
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

            // Every current answer option (also those nobody picked yet, with 0), in the question's order.
            // A removed (inactive) option is only listed when it still has results.
            var options = await db.Answers
                .AsNoTracking()
                .Where(a => a.QuestionId == questionId)
                .OrderBy(a => a.SortOrder)
                .Select(a => new { a.Id, a.IsActive })
                .ToListAsync(ct);

            var answers = new List<AnswerCount>();
            foreach (var option in options)
            {
                var count = countByAnswer.GetValueOrDefault(option.Id);   // 0 if nobody picked it
                if (option.IsActive || count > 0)
                    answers.Add(new AnswerCount(option.Id, count));
            }

            return new QuestionResultCounts(answers, correctAnswers);
        }
    }

    public sealed class DeleteProjectResultsAdapter(OkolarietDbContext db) : IDeleteProjectResultsAsync
    {
        // One DELETE on Sessions. The foreign keys from QuizResults and Users to Sessions are
        // ON DELETE CASCADE (QuizResultConfiguration / UserConfiguration), so the database removes
        // the project's answers and saved nicknames/scores in the same statement.
        public Task DeleteProjectResultsAsync(Guid projectId, CancellationToken ct) =>
            db.Sessions.Where(s => s.ProjectId == projectId).ExecuteDeleteAsync(ct);
    }

    public sealed class DeleteQuestionResultsAdapter(OkolarietDbContext db) : IDeleteQuestionResultsAsync
    {
        public Task DeleteQuestionResultsAsync(Guid questionId, CancellationToken ct) =>
            db.QuizResults.Where(r => r.QuestionId == questionId).ExecuteDeleteAsync(ct);
    }
}
