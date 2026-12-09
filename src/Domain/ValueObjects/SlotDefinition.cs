using Domain.Enums;

namespace Domain.ValueObjects
{
    // A slot is a fixed spot in a template that staff can fill in.
    // Key = technical name ("button1"), Label = name shown in the editor.
    public record SlotDefinition(string Key, string Label, SlotKind Kind, bool Required = false, int? MaxLength = null);
}