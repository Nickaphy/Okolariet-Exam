using System.ComponentModel.DataAnnotations;
using Application.Commands.ModdedTemplateCommands;

namespace Api.Requests.ModdedTemplateRequests
{
    // All fields optional. The regex rejects bad colours with a 400 before the use case.
    public record AppearanceRequest(
        [RegularExpression("^#[0-9A-Fa-f]{6}$")] string? BackgroundColor,
        [RegularExpression("^#[0-9A-Fa-f]{6}$")] string? ButtonColor,
        [RegularExpression("^#[0-9A-Fa-f]{6}$")] string? TextColor,
        [StringLength(60, MinimumLength = 1)] string? FontFamily)
    {
        public AppearanceInput ToInput() => new(BackgroundColor, ButtonColor, TextColor, FontFamily);
    }
}