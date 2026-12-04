using Application.ErrorMessages;
using Application.InBoundPort.IStaffUseCases;
using Application.OutBoundPort.IStaffRepository;
using Domain.Entities;
using FluentResults;
using Application.Helpers;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Application.UseCases.Staff
{
    public class GetStaffUseCase : IGetStaffUseCase
    {
        private readonly IGetByIdAsync getById;

        private readonly ILogger log;

        public GetStaffUseCase(IGetByIdAsync getById, ILogger<GetStaffUseCase>? logger = null)
        {
            log = logger ?? NullLogger<GetStaffUseCase>.Instance;
            this.getById = getById;
        }

        public async Task<Result<StaffMember>> GetAsync(Guid id, CancellationToken ct)
        {
            try
            {
                var member = await getById.GetByIdAsync(id, ct);
                return member is null
                    ? Result.Fail<StaffMember>(new NotFoundError("Staff member not found."))
                    : Result.Ok(member);
            }
            catch (DomainException ex)
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetStaffUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
