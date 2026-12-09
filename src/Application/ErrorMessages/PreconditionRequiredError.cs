using FluentResults;

namespace Application.ErrorMessages
{
    // 428: the request must carry an If-Match header.
    public class PreconditionRequiredError(string message) : Error(message);
}
