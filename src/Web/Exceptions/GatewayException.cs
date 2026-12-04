using System.Net;

namespace Web.Exceptions
{
    // Thrown by a gateway when the API answers with an error status (4xx/5xx), so pages never see Refit or HTTP types.
    // ApiCall catches it and turns StatusCode into a Danish message from ApiErrors; the English Message is only for developers.
    // RetryAfter: how long the server asked us to wait (429).
    public class GatewayException(HttpStatusCode statusCode, TimeSpan? retryAfter = null)
        : Exception($"The API answered {(int)statusCode} {statusCode}.")
    {
        public HttpStatusCode StatusCode { get; } = statusCode;
        public TimeSpan? RetryAfter { get; } = retryAfter;
    }
}
