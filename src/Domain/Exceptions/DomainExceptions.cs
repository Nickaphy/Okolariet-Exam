namespace Domain.Exceptions
{
    // Hand written exceptions, to catch in the Try-catch on the use case level. The message is safe to show to the user.
    // The base class is DomainException, which is caught in the use case.
    public class DomainException(string message) : Exception(message);

    public sealed class ValidationException(string message) : DomainException(message);

    public sealed class UserInvalidInputException(string message) : DomainException(message);

    public sealed class NotFoundException(string message) : DomainException(message);
}
