using FluentResults;

namespace Application.InBoundPort.IUserUsecases;

public interface IClearQuizLeaderboardUseCase
{
    Task<Result> ClearAsync(
        Guid moddedTemplateId,
        CancellationToken ct);
}