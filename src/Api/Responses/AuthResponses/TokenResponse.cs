namespace Api.Responses.AuthResponses
{
    // ExpiresAt = when the access token (JWT) stops working (15 min); RefreshExpiresAt = when the whole login ends (8 h).
    // The editor refreshes just before the access token runs out.
    public sealed record TokenResponse(
        string AccessToken,
        string TokenType,
        DateTimeOffset ExpiresAt,
        string RefreshToken,
        DateTimeOffset RefreshExpiresAt);
}
