namespace Application.Auth
{
    public sealed class JwtSettings
    {
        public string Secret { get; init; } = "";            // at least 32 characters, or the JWT library throws
        public string Issuer { get; init; } = "";
        public string Audience { get; init; } = "";
        public int AccessTokenMinutes { get; init; } = 15;
        public int RefreshTokenHours { get; init; } = 8;
    }
}
