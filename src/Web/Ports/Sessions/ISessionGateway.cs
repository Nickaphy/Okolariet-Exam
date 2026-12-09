using Web.Api.Contracts;

namespace Web.Ports.Sessions
{
    // A guest playing at the kiosk (anonymous). A session starts with a quiz and every answer is sent to it;
    // the server says whether it was right.
    public interface ISessionGateway
    {
        // versionNumber = the published version the kiosk shows, so the server scores against what the guest sees.
        Task<Session> CreateSession(Guid projectId, int? versionNumber, CancellationToken ct = default);
        Task<QuizResult> SubmitResult(Guid sessionId, Guid questionId, Guid answerId, CancellationToken ct = default);
        Task<SessionSummary> GetSession(Guid sessionId, CancellationToken ct = default);
    }
}
