using Domain.ValueObjects;

namespace Domain.Entities.AuthEntities
{
    public class RefreshToken : Entity
    {
        public Guid LoginId { get; init; } // Staff member id, not the token.
        public string TokenHash { get; init; } = "";      // Hash only, never the raw token.
        public DateTimeOffset CreatedAt { get; init; }
        public DateTimeOffset ExpiresAt { get; init; }
        public DateTimeOffset? UsedAt { get; set; }      // Set on rotation; a token with UsedAt set must not be reused.
    }
}
