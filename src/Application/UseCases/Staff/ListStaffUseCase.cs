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
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(ListStaffUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
