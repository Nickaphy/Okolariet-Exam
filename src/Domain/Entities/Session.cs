using Domain.ValueObjects;
using Domain.Exceptions; 

namespace Domain.Entities
{
    public class Session : Aggregateroot
    {
        public Guid ProjectId {get; private set;}
        public DateTime StartedAt {get;}


        private Session(Guid projectId, DateTime startedAt)
        {
            ProjectId = projectId;
            StartedAt = startedAt;
        }

        public static Session Create(Guid projectId)
        {
            if (projectId == Guid.Empty)
                throw new ValidationException("ProjectId cannot be an empty GUID.");

            return new Session(projectId, DateTime.UtcNow);
        }
    }
}