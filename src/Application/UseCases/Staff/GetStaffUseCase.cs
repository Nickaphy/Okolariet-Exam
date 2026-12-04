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
    // Use case for retrieving a staff member by ID
    public class GetStaffUseCase : IGetStaffUseCase
    {
        private readonly IGetByIdAsync getById;

        // Unexpected errors (database down, a bug ...) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out: in the app ASP.NET always hands in the real logger.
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
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetStaffUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
