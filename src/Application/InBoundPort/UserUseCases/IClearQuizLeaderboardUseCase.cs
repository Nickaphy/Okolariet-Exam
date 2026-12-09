using FluentResults;

namespace Application.InBoundPort.UserUseCases;

public interface IClearQuizLeaderboardUseCase
{
    Task<Result> ClearAsync(
        Guid moddedTemplateId,
        CancellationToken ct);
}