using Application.ErrorMessages;
using FluentResults;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Api.Helpers
{
    // Translates a FluentResults error into an HTTP status.
    public static class HTTPResultMapperHelper
    {
        public static ActionResult ToProblem(this ControllerBase controller, IResultBase result)
        {
            var error = result.Errors.FirstOrDefault();
            var (status, title) = error switch
            {
                NotFoundError => (StatusCodes.Status404NotFound, "Not Found"),
                ConflictError => (StatusCodes.Status409Conflict, "Conflict"),
                PreconditionFailedError => (StatusCodes.Status412PreconditionFailed, "Precondition Failed"),
                PreconditionRequiredError => (StatusCodes.Status428PreconditionRequired, "Precondition Required"),
                TooManyRequestsError => (StatusCodes.Status429TooManyRequests, "Too Many Requests"),
                UnauthorizedError => (StatusCodes.Status401Unauthorized, "Unauthorized"),
                BusinessRuleError => (StatusCodes.Status422UnprocessableEntity, "Unprocessable Entity"),
                UnexpectedError => (StatusCodes.Status500InternalServerError, "Controlled Internal Server Error"),
                _ => (StatusCodes.Status500InternalServerError, "Internal Server Error")
            };

            // 429: tell the client how long to wait.
            if (error is TooManyRequestsError tooMany)
                controller.Response.Headers.RetryAfter = tooMany.RetryAfterSeconds.ToString();

            // never leak internal error text
            var detail = status == 500 ? "An unexpected error occurred." : error?.Message;
            return controller.Problem(detail: detail, statusCode: status, title: title);
        }
    }
}
