using Application.Commands.QuestionCommands;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.QuestionUseCases
{
    public interface IDeleteQuestionUseCase
    {
        Task<Result> DeleteAsync(DeleteQuestionCommand command, CancellationToken ct);
    }
}