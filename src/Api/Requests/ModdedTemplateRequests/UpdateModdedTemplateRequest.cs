using System.ComponentModel.DataAnnotations;   // [Required], [StringLength]

namespace Api.Requests.ModdedTemplateRequests
{
    //No TemplateType: it can't be changed.
    public record UpdateModdedTemplateRequest(
        [Required, StringLength(120, MinimumLength = 1)] string Title,
        AppearanceRequest? Appearance,
        int SortOrder,
        int? IdleSeconds = null);   // omitted = unchanged
}