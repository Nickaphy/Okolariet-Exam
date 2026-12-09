using Domain.Enums;

namespace Application.Auth
{
    // The role names used for authorization. Every staff member is an Admin today.
    // Enforced in one place: JwtTokenGenerator writes it as the "role" claim, and the Api's fallback policy requires it
    // on every endpoint that isn't [AllowAnonymous] (kiosk) or [Authorize] (any logged-in staff). Controllers don't repeat it.
    // A new role would be a new StaffRole value, a constant here and a named policy on its endpoints.
    public static class AuthRoles
    {
        public const string Admin = nameof(StaffRole.Admin);
    }
}
