using FluentResults;

namespace Application.ErrorMessages
{ // 428 Precondition Required. The request must carry an If-Match header (optimistic concurrency).
    public class PreconditionRequiredError(string message) : Error(message);
}
