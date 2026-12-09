using Refit;
using Web.Exceptions;

namespace Web.Helpers
{
    // Used inside the gateways only. Refit returns an IApiResponse instead of throwing, so every method ends with
    // Unwrap() (data, or throw GatewayException) or EnsureSuccess() (no data, e.g. deletes).
    public static class ApiResponseExceptionHelper
    {
        public static T Unwrap<T>(this IApiResponse<T> response)
        {
            if (!response.IsSuccessStatusCode || response.Content is null)
                throw Failure(response);
            return response.Content;
        }

        public static void EnsureSuccess(this IApiResponse response)
        {
            if (!response.IsSuccessStatusCode)
                throw Failure(response);
        }

        // The status code, plus Retry-After if sent (e.g. after 5 wrong passwords).
        private static GatewayException Failure(IApiResponse response) =>
            new(response.StatusCode ?? System.Net.HttpStatusCode.InternalServerError, response.Headers?.RetryAfter?.Delta);
    }
}
