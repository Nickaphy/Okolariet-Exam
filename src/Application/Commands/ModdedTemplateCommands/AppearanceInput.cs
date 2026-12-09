using Domain.ValueObjects;

namespace Application.Commands.ModdedTemplateCommands
{
    // Raw colours/font from the user; turned into a domain Appearance inside the use case, so validation errors become 422 and not a 500.
    public record AppearanceInput(string? BackgroundColor, string? ButtonColor, string? TextColor, string? FontFamily)
    {
        public Appearance ToDomain() => new(BackgroundColor, ButtonColor, TextColor, FontFamily);
    }
}