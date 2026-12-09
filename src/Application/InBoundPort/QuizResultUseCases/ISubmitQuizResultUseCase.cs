using Application.Commands.QuizResultCommands;
using Application.Models;
using FluentResults;

namespace Application.InBoundPort.QuizResultUseCases
{
    public interface ISubmitQuizResultUseCase
    {
        Task<Result<SubmittedQuizAnswer>> SubmitAsync(
            SubmitQuizResultCommand command,
            CancellationToken ct);
    }
}