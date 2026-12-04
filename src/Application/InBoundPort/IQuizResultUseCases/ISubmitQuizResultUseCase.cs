using Application.Commands.QuizResultCommands;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.IQuizResultUseCases
{
    public interface ISubmitQuizResultUseCase
    {
        Task<Result<SubmittedQuizAnswer>> SubmitAsync(
            SubmitQuizResultCommand command,
            CancellationToken ct);
    }
}