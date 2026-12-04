using Application.ErrorMessages;   // NotFoundError, BusinessRuleError
using Domain.Exceptions;           // DomainException and its kinds
using FluentResults;               // IError

namespace Application.Helpers
{
    // Turns an exception from the domain into the Result error the API knows how to answer (HTTPResultMapperHelper).
    // Every use case calls it from its first catch:  catch (DomainException ex) { return Result.Fail(DomainErrors.From(ex)); }
    // The message is the domain's own text, written for this purpose, so it is safe to show to the user.
    public static class DomainErrors
    {
        public static IError From(DomainException ex) => ex switch
        {
            NotFoundException => new NotFoundError(ex.Message),               // 404: points at something that does not exist
            ValidationException => new BusinessRuleError(ex.Message),         // 422: a value has the wrong form
            UserInvalidInputException => new BusinessRuleError(ex.Message),   // 422: the values don't fit together
            _ => new BusinessRuleError(ex.Message)                            // 422: any other rule in the domain
        };
    }
}
