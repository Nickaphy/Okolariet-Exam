using Domain.Exceptions;

namespace Domain.Entities
{
    // One guest's visit at the kiosk. Quiz answers and saved scores belong to it.
    public class Session : AggregateRoot
    {
        public Guid ProjectId { get; private set; }

        // The published version the guest plays. Answers are scored against this version, not against the draft.
        public int VersionNumber { get; private set; }

        public DateTimeOffset StartedAt { get; private set; }

        private Session() { }

        public static Session Create(Guid projectId, int versionNumber, DateTimeOffset startedAt)
        {
            if (projectId == Guid.Empty)
                throw new ValidationException("ProjectId cannot be an empty GUID.");

            if (versionNumber < 1)
                throw new ValidationException("A session must play a published version (1 or higher).");

            return new Session { ProjectId = projectId, VersionNumber = versionNumber, StartedAt = startedAt };
        }
    }
}
