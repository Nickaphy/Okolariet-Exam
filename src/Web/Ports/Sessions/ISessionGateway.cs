using Web.Api.Contracts;

namespace Web.Ports.Sessions
{
    // A guest playing at the kiosk (anonymous). A session starts with a quiz and every answer is sent to it;
    // the server says whether it was right.
    public interface ISessionGateway
    {
        Task<Session> CreateSession(Guid projectId, CancellationToken ct = default);
        Task<QuizResult> SubmitResult(Guid sessionId, Guid questionId, Guid answerId, CancellationToken ct = default);
        Task<SessionSummary> GetSession(Guid sessionId, CancellationToken ct = default);
    }
}
