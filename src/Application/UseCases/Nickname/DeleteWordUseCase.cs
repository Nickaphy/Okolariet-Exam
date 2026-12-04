using Application.ErrorMessages;
using Application.OutBoundPort.INicknameWordRepository;
using Application.InBoundPort.INicknameUseCases;
using FluentResults;
using Application.Commands.NicknameCommands;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Nickname
{
    public class DeleteWordUseCase : IDeleteWordAsync
    {
        private readonly IGetAsync get;
        private readonly IRemoveAsync remove;
        private readonly ICountActiveAsync countActive;
        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log;

        public DeleteWordUseCase(IGetAsync get, IRemoveAsync remove, ICountActiveAsync countActive, ILogger<DeleteWordUseCase>? logger = null)
        {
            log = logger ?? NullLogger<DeleteWordUseCase>.Instance;
            this.get = get;
            this.remove = remove;
            this.countActive = countActive;
        }
        public async Task<Result> DeleteWordAsync(DeleteNicknameWordCommand command, CancellationToken ct)
        {
            try
            {
                var word = await get.GetAsync(command.Id, ct);
                if (word is null)
                    return Result.Fail(new NotFoundError("Nickname word not found."));

                if (await countActive.CountActiveAsync(ct) <= 10)   // spec: the kiosk needs 10 words
                    return Result.Fail(new BusinessRuleError("At least 10 words must remain."));

                await remove.RemoveAsync(word, ct);
                return Result.Ok();
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteWordUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
