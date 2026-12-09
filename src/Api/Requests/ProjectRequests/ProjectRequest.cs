using System.ComponentModel.DataAnnotations;
using Domain.ValueObjects;

namespace Api.Requests.ProjectRequests
{
    // Sent on create and update (same body, see ProjectInput in openapi.yaml).
    // Validation attributes sit directly on the record parameters (no "property:"), because ASP.NET only reads them
    // from constructor parameters. A violation gives HTTP 400 before the use case runs.
    public record ProjectRequest(
        [Required, StringLength(120, MinimumLength = 1)] string Name,
        Guid? MainModdedTemplateId,
        AppearanceRequest? Appearance);

    public record AppearanceRequest(
        // Must be a # followed by exactly 6 hex digits (e.g. #0A6E8A); null skips the check.
        [RegularExpression("^#[0-9A-Fa-f]{6}$")] string? BackgroundColor,
        [RegularExpression("^#[0-9A-Fa-f]{6}$")] string? ButtonColor,
        [RegularExpression("^#[0-9A-Fa-f]{6}$")] string? TextColor,
        [StringLength(100)] string? FontFamily)
    {
        public Appearance ToDomain() => new(BackgroundColor, ButtonColor, TextColor, FontFamily);
    }
}