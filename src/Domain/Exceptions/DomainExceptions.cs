namespace Domain.Exceptions
{
    // Exceptions thrown by the domain. Use cases catch DomainException; the message is safe to show to users.
    public class DomainException(string message) : Exception(message);

    public sealed class ValidationException(string message) : DomainException(message);

    public sealed class UserInvalidInputException(string message) : DomainException(message);

    public sealed class NotFoundException(string message) : DomainException(message);

    // Someone else changed or deleted the data between our load and our save (optimistic concurrency).
    // Thrown by the persistence layer, not by a domain rule; it lives here so every use case's first catch already handles it.
    public sealed class ConcurrencyException(string message) : DomainException(message);
}
