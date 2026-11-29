using FluentResults;

namespace Application.ErrorMessages
{ // 412 Precondition Failed. The If-Match ETag no longer matches: someone else changed the resource meanwhile.
    public class PreconditionFailedError(string message) : Error(message);
}
