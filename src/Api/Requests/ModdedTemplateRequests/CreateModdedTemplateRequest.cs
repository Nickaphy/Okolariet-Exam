using System.ComponentModel.DataAnnotations;   // [Required], [StringLength]

namespace Api.Requests.ModdedTemplateRequests
{
    public record CreateModdedTemplateRequest(
        [Required] string TemplateType,
        [Required, StringLength(120, MinimumLength = 1)] string Title,
        AppearanceRequest? Appearance,
        int SortOrder,
        int? IdleSeconds = null);   // omitted = what the template starts with
}