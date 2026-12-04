using Application.Models;
using Application.OutBoundPort.ISessionRepository;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.Sessions
{
    public sealed class GetSessionSummaryAdapter(OkolarietDbContext db) : IGetSessionSummaryAsync
    {
        public async Task<SessionSummary?> GetSummaryAsync(Guid sessionId, CancellationToken ct)
        {
            var session = await db.Sessions.FindAsync([sessionId], ct);

            if (session is null)
                return null;

            var projectTemplateIds = db.ModdedTemplates
                .Where(template => template.ProjectId == session.ProjectId)
                .Select(template => template.Id);

            var projectQuestionIds = db.Questions
                .Where(question => question.IsActive &&
                    projectTemplateIds.Contains(question.ModdedTemplateId))
                .Select(question => question.Id);

            var projectResults = db.QuizResults
                .Where(result => projectQuestionIds.Contains(result.QuestionId));

            var sessionResults = projectResults
                .Where(result => result.SessionId == session.Id);


            var totalQuestions = await projectQuestionIds.CountAsync(ct);
            var answered = await sessionResults.CountAsync(ct);
            var correct = await sessionResults.CountAsync(result => result.IsCorrect, ct);

            var percentage = totalQuestions == 0 ? 0 : 100.0 * correct / totalQuestions;

            // Every session counts, including guests who haven't answered yet.
            var projectSessionIds = db.Sessions
                .Where(guest => guest.ProjectId == session.ProjectId)
                .Select(guest => guest.Id);

            var guestCount = await projectSessionIds.CountAsync(ct);
            var allGuestsCorrect = await projectResults.LongCountAsync(
                result => result.IsCorrect && projectSessionIds.Contains(result.SessionId), ct);

            var allGuestsAveragePercentage = totalQuestions == 0 || guestCount == 0
                ? 0
                : 100.0 * allGuestsCorrect / guestCount / totalQuestions;

            return new SessionSummary(
                session.Id,
                session.StartedAt,
                totalQuestions,
                answered,
                correct,
                percentage,
                allGuestsAveragePercentage);
        }
    }
}
