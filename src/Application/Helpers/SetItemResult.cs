using Domain.Entities;

namespace Application.Helpers
{
    // Tells the controller whether the item is new (201) or replaced (200).
    public record SetItemResult(ModdedTemplateItem Item, bool Created);
}