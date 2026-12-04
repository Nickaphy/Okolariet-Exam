using Domain.ValueObjects;
using Domain.Exceptions;

namespace Domain.Entities
{
    // An immutable published version of a project: number, time and a snapshot of its content.
    // New content means a new version.
    public class PublishedVersion : Aggregateroot
    {
        public Guid ProjectId { get; private set; }

        public int VersionNumber { get; private set; }

        public DateTimeOffset PublishedAt { get; private set; }

        // null! because Create and EF Core always set it.
        public VersionSnapshot Snapshot { get; private set; } = null!;

        private PublishedVersion() { }

        public static PublishedVersion Create(Guid projectId, int versionNumber, DateTimeOffset publishedAt, VersionSnapshot snapshot)
        {
            if (projectId == Guid.Empty) throw new ValidationException("ProjectId is required.");

            // Version 0 is reserved for the draft preview, which is never stored.
            if (versionNumber < 1) throw new ValidationException("Version numbers start at 1.");

            ArgumentNullException.ThrowIfNull(snapshot);

            return new PublishedVersion { ProjectId = projectId, VersionNumber = versionNumber, PublishedAt = publishedAt, Snapshot = snapshot };
        }
    }
}