using Domain.ValueObjects;
using Domain.Exceptions;

namespace Domain.Entities
{
    // An immutable published version of a project: number, time and a snapshot of its content.
    // New content means a new version.
    public class PublishedVersion : AggregateRoot
    {
        public Guid ProjectId { get; private set; }

        public int VersionNumber { get; private set; }

        public DateTimeOffset PublishedAt { get; private set; }

        // null! because Create and EF Core always set it.
        public VersionSnapshot Snapshot { get; private set; } = null!;

        // The correct answer of every question in the snapshot (question id -> answer id). Kept beside the snapshot and never
        // inside it, because the snapshot is sent to the kiosk. The server scores the kiosk's answers against this, so a guest
        // is scored against the version they see, even after staff have changed the draft.
        public IReadOnlyDictionary<Guid, Guid> CorrectAnswers { get; private set; } = new Dictionary<Guid, Guid>();

        private PublishedVersion() { }

        public static PublishedVersion Create(Guid projectId, int versionNumber, DateTimeOffset publishedAt, VersionSnapshot snapshot,
            IReadOnlyDictionary<Guid, Guid>? correctAnswers = null)
        {
            if (projectId == Guid.Empty) throw new ValidationException("ProjectId is required.");

            // Version 0 is reserved for the draft preview, which is never stored.
            if (versionNumber < 1) throw new ValidationException("Version numbers start at 1.");

            ArgumentNullException.ThrowIfNull(snapshot);

            return new PublishedVersion
            {
                ProjectId = projectId,
                VersionNumber = versionNumber,
                PublishedAt = publishedAt,
                Snapshot = snapshot,
                CorrectAnswers = correctAnswers ?? new Dictionary<Guid, Guid>()
            };
        }

        public ModdedTemplateSnapshot? FindPage(Guid moddedTemplateId) =>
            Snapshot.ModdedTemplates.FirstOrDefault(p => p.Id == moddedTemplateId);

        public QuestionSnapshot? FindQuestion(Guid questionId) =>
            Snapshot.ModdedTemplates.SelectMany(p => p.Questions).FirstOrDefault(q => q.Id == questionId);

        public Guid? CorrectAnswerFor(Guid questionId) =>
            CorrectAnswers.TryGetValue(questionId, out var answerId) ? answerId : null;
    }
}