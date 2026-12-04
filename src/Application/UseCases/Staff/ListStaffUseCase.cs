using Application.Helpers;
using Application.InBoundPort.IStaffUseCases;
using Application.OutBoundPort.IStaffRepository;
using Domain.Entities;
using FluentResults;
using Application.ErrorMessages;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Staff
{
    public class ListStaffUseCase : IListStaffUseCase
    {
        private readonly IListAsync list;

        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
        private readonly ILogger log;

        public ListStaffUseCase(IListAsync list, ILogger<ListStaffUseCase>? logger = null)
        {
            log = logger ?? NullLogger<ListStaffUseCase>.Instance;
            this.list = list;
        }

        public async Task<Result<PagedList<StaffMember>>> ListAsync(int page, int pageSize, CancellationToken ct)
        {
            try
            {
                return Result.Ok(await list.ListAsync(page, pageSize, ct));
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListStaffUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
