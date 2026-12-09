using Application.Commands.QuestionCommands;
using Domain.Entities;
using FluentResults;

namespace Application.InBoundPort.QuestionUseCases
{
    public interface ICreateQuestionUseCase
    {
        Task<Result<Question>> CreateAsync(CreateQuestionCommand command, CancellationToken ct);
    }
}