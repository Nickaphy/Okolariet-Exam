using Domain.Enums;          // TemplateCategory
using Domain.ValueObjects;   // SlotDefinition, AppearanceFieldDefinition, QuestionRules

namespace Domain.Entities
{
    // A template is a fixed blueprint (menu, quiz, fact page) that staff build ModdedTemplates from.

    public class Template
    {
        public string Type { get; }
        public string DisplayName { get; }
        public TemplateCategory Category { get; }
        public IReadOnlyList<SlotDefinition> Slots { get; }
        public IReadOnlyList<AppearanceFieldDefinition> AppearanceFields { get; }
        public QuestionRules? QuestionRules { get; }
        // How long a guest may leave a page of this kind alone before the kiosk returns to the main menu (seconds, 0 = never).
        // This is only what a NEW page starts with: staff can change it per page (ModdedTemplate.IdleSeconds).
        // A quiz is short and moves fast, a fact page takes longer to read, a menu is where the kiosk returns to.
        public int DefaultIdleSeconds => Category switch
        {
            TemplateCategory.Quiz => 60,
            TemplateCategory.Fact => 120,
            _ => 0
        };

        // Used to decide what order a template needs to come when it's a part of multiple templates. Such as a Quiz' 2nd question
        public const string NextSlotKey = "next";

        private Template(string type, string displayName, TemplateCategory category,
                         IReadOnlyList<SlotDefinition> slots,
                         IReadOnlyList<AppearanceFieldDefinition> appearanceFields,
                         QuestionRules? questionRules)
        {
            Type = type;
            DisplayName = displayName;
            Category = category;
            Slots = slots;
            AppearanceFields = appearanceFields;
            QuestionRules = questionRules;
        }

        public static Template Create(string type, string displayName, 
        TemplateCategory category, 
        IReadOnlyList<SlotDefinition> slots,
        IReadOnlyList<AppearanceFieldDefinition>? appearanceFields = null,
        QuestionRules? questionRules = null)
        {
            if (string.IsNullOrWhiteSpace(type))
                throw new ArgumentException("Template type is required.", nameof(type));
            if (string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("Display name is required.", nameof(displayName));
            if (slots.Select(s => s.Key).Distinct().Count() != slots.Count)
                throw new ArgumentException("Slot keys must be unique within a template.", nameof(slots));
            // A Quiz template without question rules is allowed: the start screen and the result page that go
            // around a quiz are in the Quiz category but hold no questions themselves (SupportsQuestions = false).

            // Every page except a menu can lead on to a next page. Added here once, so no template has to list it.
            if (category != TemplateCategory.Menu && slots.All(s => s.Key != NextSlotKey))
                slots = [.. slots, new SlotDefinition(NextSlotKey, "Næste side", SlotKind.Button)];

            return new Template(type, displayName, category, slots, appearanceFields ?? [], questionRules);
        }

        // find a slot by its key, or null if it doesn't exist.
        public SlotDefinition? FindSlot(string key) => Slots.FirstOrDefault(s => s.Key == key);

        // only templates with question rules can hold questions.
        public bool SupportsQuestions() => QuestionRules is not null;
    }
}