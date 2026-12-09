using System.ComponentModel.DataAnnotations;

namespace Api.Requests.StaffRequests
{
    // Basic validation only; the use case does the detailed checks.
    public record SetStaffPasswordRequest(
    string? CurrentPassword,
    [Required, MinLength(12), MaxLength(128)] string NewPassword);
}
