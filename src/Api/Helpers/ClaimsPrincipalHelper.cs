using System.Security.Claims;

namespace Api.Helpers
{
    public static class ClaimsPrincipalExtensions
    {
        public static Guid GetStaffId(this ClaimsPrincipal user) =>
            Guid.TryParse(user.FindFirstValue("sub"), out var id) ? id : Guid.Empty;

        public static Guid GetLoginId(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("sid")!);
    }
}
