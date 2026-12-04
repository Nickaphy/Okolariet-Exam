using Application.ErrorMessages;
using Application.OutBoundPort.INicknameWordRepository;
using Application.InBoundPort.INicknameUseCases;
using Domain.Entities;
using FluentResults;
using Application.Commands.NicknameCommands;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Nickname
{
    public class AddWordUseCase : IAddWordAsync
    {
        private readonly IExistsAsync exists;
        private readonly IAddAsync add;
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log;

        public AddWordUseCase(IExistsAsync exists, IAddAsync add, ILogger<AddWordUseCase>? logger = null)
        {
            log = logger ?? NullLogger<AddWordUseCase>.Instance;
            this.exists = exists;
            this.add = add;
        }
        public async Task<Result<NicknameWord>> AddWordAsync(AddNicknameWordCommand command, CancellationToken ct)
        {
            try
            {
                if (await exists.ExistsAsync(command.Text, ct))
                    return Result.Fail<NicknameWord>(new ConflictError($"The word '{command.Text}' already exists."));

                var word = NicknameWord.Create(command.Text, true);
                await add.AddAsync(word, ct);
                return Result.Ok(word);
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(AddWordUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
