using Domain.Enums;

namespace Domain.ValueObjects
{
    // A frozen picture of a project's content at publish time; this is what the kiosk plays. Records only: no ids, no behaviour.
    // AnswerSnapshot deliberately does not say whether an answer is correct: the server decides,
    // so correct answers can't be read from the data sent to the kiosk.

    public record VersionSnapshot(Appearance Appearance, Guid MainModdedTemplateId, IReadOnlyList<ModdedTemplateSnapshot> ModdedTemplates);

    // One page: template type (decides the Blazor component), title, own appearance (null = project's), items and quiz questions.
    // IdleSeconds comes last with a default so older stored versions still load (they get 0).
    public record ModdedTemplateSnapshot(Guid Id, string TemplateType, string? Title, Appearance? Appearance,
        IReadOnlyList<ItemSnapshot> Items, IReadOnlyList<QuestionSnapshot> Questions, int IdleSeconds = 0);

    // One filled slot: text, a file (AssetId + AssetKind) or a button leading to another page.
    public record ItemSnapshot(string SlotKey, string? Text, Guid? AssetId, AssetKind? AssetKind, Guid? TargetModdedTemplateId);

    public record QuestionSnapshot(Guid Id, string Text, Guid? AssetId, AssetKind? AssetKind, IReadOnlyList<AnswerSnapshot> Answers);

    public record AnswerSnapshot(Guid Id, string Text, Guid? AssetId, AssetKind? AssetKind, int SortOrder);

    // What building a snapshot gives: the snapshot plus each question's correct answer (question id -> answer id),
    // which PublishedVersion stores beside the snapshot (see PublishedVersion.CorrectAnswers).
    public record BuiltSnapshot(VersionSnapshot Snapshot, IReadOnlyDictionary<Guid, Guid> CorrectAnswers);
}