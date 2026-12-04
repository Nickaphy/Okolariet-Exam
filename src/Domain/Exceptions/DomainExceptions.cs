namespace Domain.Exceptions
{
    // Exceptions thrown by the domain. Use cases catch DomainException; the message is safe to show to users.
    public class DomainException(string message) : Exception(message);

    public sealed class ValidationException(string message) : DomainException(message);

    public sealed class UserInvalidInputException(string message) : DomainException(message);

    public sealed class NotFoundException(string message) : DomainException(message);
}
