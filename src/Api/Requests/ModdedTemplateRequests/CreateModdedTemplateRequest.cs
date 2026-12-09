using System.ComponentModel.DataAnnotations;

namespace Api.Requests.ModdedTemplateRequests
{
    public record CreateModdedTemplateRequest(
        [Required] string TemplateType,
        [Required, StringLength(120, MinimumLength = 1)] string Title,
        AppearanceRequest? Appearance,
        int SortOrder,
        int? IdleSeconds = null);   // omitted = template default
}