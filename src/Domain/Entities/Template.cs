using Domain.Enums;       
using Domain.ValueObjects;  
using Domain.Exceptions; 

namespace Domain.Entities
{
    // A fixed blueprint (menu, quiz, fact page) that staff build ModdedTemplates from.

    public class Template
    {
        public string Type { get; }
        public string DisplayName { get; }
        public TemplateCategory Category { get; }
        public IReadOnlyList<SlotDefinition> Slots { get; }
        public IReadOnlyList<AppearanceFieldDefinition> AppearanceFields { get; }
        public QuestionRules? QuestionRules { get; }
        // Seconds a page of this kind may sit untouched before the kiosk returns to the main menu (0 = never).
        // Only the starting value for new pages; staff can change it per page (ModdedTemplate.IdleSeconds).
        public int DefaultIdleSeconds => Category switch
        {
            TemplateCategory.Quiz => 60,
            TemplateCategory.Fact => 120,
            _ => 0
        };

        // Slot key for the link to the next page (e.g. the next quiz question).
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
                throw new ValidationException("Template type is required.");
            if (string.IsNullOrWhiteSpace(displayName))
                throw new ValidationException("Display name is required.");
            if (slots.Select(s => s.Key).Distinct().Count() != slots.Count)
                throw new ValidationException("Slot keys must be unique within a template.");
            // A Quiz template without question rules is allowed: the start screen and result page around a quiz
            // are in the Quiz category but hold no questions themselves (SupportsQuestions = false).

            // Every page except a menu can lead on to a next page; added here so no template has to list it.
            if (category != TemplateCategory.Menu && slots.All(s => s.Key != NextSlotKey))
                slots = [.. slots, new SlotDefinition(NextSlotKey, "Næste side", SlotKind.Button)];

            return new Template(type, displayName, category, slots, appearanceFields ?? [], questionRules);
        }

        public SlotDefinition? FindSlot(string key) => Slots.FirstOrDefault(s => s.Key == key);

        public bool SupportsQuestions() => QuestionRules is not null;
    }
}