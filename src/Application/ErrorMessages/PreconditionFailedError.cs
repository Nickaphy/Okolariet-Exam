using FluentResults;

namespace Application.ErrorMessages
{
    // 412: the If-Match ETag no longer matches.
    public class PreconditionFailedError(string message) : Error(message);
}
