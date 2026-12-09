using System.ComponentModel.DataAnnotations;
using Domain.Enums;

namespace Api.Requests.StaffRequests
{
    // Basic length validation.
    public record CreateStaffRequest(
        [Required, EmailAddress, MaxLength(254)] string Email,
        [Required, MinLength(12), MaxLength(128)] string Password,
        StaffRole Role);
}
