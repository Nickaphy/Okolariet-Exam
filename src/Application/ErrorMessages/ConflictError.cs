using FluentResults;

namespace Application.ErrorMessages
{
    // 409 Conflict, mostly for updates.
    public class ConflictError(string message) : Error(message);
}
