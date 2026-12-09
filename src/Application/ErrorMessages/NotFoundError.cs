using FluentResults;

namespace Application.ErrorMessages
{
    public class NotFoundError(string message) : Error(message);
}
