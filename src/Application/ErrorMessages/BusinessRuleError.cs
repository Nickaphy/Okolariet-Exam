using FluentResults;

namespace Application.ErrorMessages
{
    // 422: a business rule was violated.
    public class BusinessRuleError(string message) : Error(message);
}
