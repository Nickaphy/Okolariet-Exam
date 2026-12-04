using Application.ErrorMessages;
using Domain.Exceptions;
using FluentResults;

namespace Application.Helpers
{
    // Turns a domain exception into the Result error the API maps to HTTP (HTTPResultMapperHelper).
    // Every use case calls it from its first catch. The message is written for users, so it is safe to show.
    public static class DomainErrors
    {
        public static IError From(DomainException ex) => ex switch
        {
            NotFoundException => new NotFoundError(ex.Message),
            ConcurrencyException => new ConflictError(ex.Message),
            ValidationException => new BusinessRuleError(ex.Message),
            UserInvalidInputException => new BusinessRuleError(ex.Message),
            _ => new BusinessRuleError(ex.Message)
        };
    }
}
