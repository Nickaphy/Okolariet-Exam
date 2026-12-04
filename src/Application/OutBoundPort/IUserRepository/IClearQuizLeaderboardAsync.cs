

namespace Application.OutBoundPort.IUserRepository;

public interface IClearQuizLeaderboardAsync
{
    // Deletes all entries for this quiz. False if the quiz doesn't exist; true otherwise, also for an empty leaderboard.
    Task<bool> ClearAsync(
        Guid moddedTemplateId,
        CancellationToken ct);
}