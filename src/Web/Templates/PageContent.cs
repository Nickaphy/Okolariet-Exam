using Microsoft.AspNetCore.Components;
using Web.Api.Contracts;
using Web.Helpers;
using Web.Templates.Quiz;

namespace Web.Templates
{
    // What staff filled into one slot: a text, a media file (AssetId) and/or, for buttons, the target page (TargetId).
    public sealed record SlotContent(string? Text, Guid? AssetId = null, Guid? TargetId = null);

    // One page as the template components see it: template, colours, and slot key → content.
    // The kiosk (published snapshot) and the editor (live data) are both converted to this.
    public sealed record PageContent(
        Guid Id,
        string TemplateType,
        string? Title,
        Appearance? Appearance,
        IReadOnlyDictionary<string, SlotContent> Slots)
    {
        public IReadOnlyList<QuizQuestion> Questions { get; init; } = [];

        // Seconds without a touch before the kiosk returns to the main menu (0 = never). Only the kiosk uses it.
        public int IdleSeconds { get; init; }

        // Previews only: which question of a quiz to show (0-based), e.g. the one being edited.
        public int PreviewQuestion { get; init; }

        // From the published snapshot (kiosk). Answers have no IsCorrect here, on purpose (see QuizAnswer).
        public static PageContent From(PublishedModdedTemplate p) => new(
            p.Id, p.TemplateType, p.Title, p.Appearance,
            ToSlots(p.Items?.Select(i => (i.SlotKey, new SlotContent(i.Text, i.AssetId, i.TargetModdedTemplateId)))))
        {
            IdleSeconds = p.IdleSeconds,
            Questions = (p.Questions ?? []).Select(q => new QuizQuestion(q.Id, q.Text, q.AssetId,
                (q.Answers ?? []).OrderBy(a => a.SortOrder).Select(a => new QuizAnswer(a.Id, a.Text, a.AssetId, null)).ToList())).ToList()
        };

        public static PageContent From(ModdedTemplate m) => new(
            m.Id, m.TemplateType, m.Title, m.Appearance,
            ToSlots(m.Items?.Select(i => (i.SlotKey, new SlotContent(i.Text, i.AssetId, i.TargetModdedTemplateId)))))
        {
            IdleSeconds = m.IdleSeconds,
            Questions = (m.Questions ?? []).OrderBy(q => q.SortOrder).Select(q => new QuizQuestion(q.Id, q.Text, q.AssetId,
                (q.Answers ?? []).OrderBy(a => a.SortOrder).Select(a => new QuizAnswer(a.Id, a.Text, a.AssetId, a.IsCorrect)).ToList())).ToList()
        };

        public static PageContent Empty(string templateType) =>
            new(Guid.Empty, templateType, null, null, new Dictionary<string, SlotContent>());

        // Example content for the gallery and the picker: only texts, as (key, text) pairs.
        public static PageContent Sample(string templateType, params (string Key, string Text)[] texts) =>
            new(Guid.Empty, templateType, null, null, texts.ToDictionary(t => t.Key, t => new SlotContent(t.Text)));

        private static Dictionary<string, SlotContent> ToSlots(IEnumerable<(string Key, SlotContent Content)>? items)
        {
            var result = new Dictionary<string, SlotContent>();
            foreach (var (key, content) in items ?? [])
            {
                if (!string.IsNullOrEmpty(key)) result[key] = content;
            }
            return result;
        }
    }

    // Everything the components inside a template get from TemplateHost (as a cascading value).
    public sealed class TemplateScope(
        PageContent page,
        Template? definition,
        bool preview,
        bool placeholders,
        Guid? projectId,
        AssetUrls assets,
        EventCallback<Guid> navigate,
        IReadOnlyDictionary<Guid, PageContent>? pages = null,
        int? versionNumber = null)
    {
        public PageContent Page { get; } = page;

        // Only the kiosk sets it: a quiz needs it to start a guest session.
        public Guid? ProjectId { get; } = projectId;

        // Only the kiosk sets it: the published version on screen, sent with the guest session so answers are scored against it.
        public int? VersionNumber { get; } = versionNumber;

        public Template? Definition { get; } = definition;

        // Preview = nothing can be tapped.
        public bool Preview { get; } = preview;

        // Placeholders = empty slots are drawn as dashed boxes.
        public bool Placeholders { get; } = placeholders;

        public EventCallback<Guid> Navigate { get; } = navigate;

        public SlotContent? Slot(string key) => Page.Slots.GetValueOrDefault(key);

        public bool HasText(string key) => !string.IsNullOrWhiteSpace(Slot(key)?.Text);

        public bool HasAny(params string[] keys) => keys.Any(key => HasText(key) || Slot(key)?.AssetId is not null);

        // Should a group of slots (a card, a step ...) be drawn? Yes if something is filled in, and always in placeholder mode.
        // Empty groups are left out so the rest share the space.
        public bool Show(params string[] keys) => Placeholders || HasAny(keys);

        public string LabelOf(string key) =>
            Definition?.Slots?.FirstOrDefault(s => s.Key == key)?.Label ?? key;

        public string AssetUrl(Guid id) => assets.For(id);

        // The template type of another page in the exhibition (e.g. "quiz-result"); null if unknown (outside the kiosk).
        public string? TemplateTypeOf(Guid pageId)
        {
            if (pages is null) return null;
            if (!pages.TryGetValue(pageId, out var page)) return null;
            return page.TemplateType;
        }
    }
}
