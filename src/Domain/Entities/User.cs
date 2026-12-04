using Domain.ValueObjects;
using Domain.Exceptions;

namespace Domain.Entities
{
    public class User : Aggregateroot
    {
        public string NickName {get; private set;}
        public Guid ModdedTemplateId {get; private set;}
        public Guid SessionId {get; private set;}
        public Score Score {get; private set;}
        public DateTimeOffset CreatedAt { get; private set; }


        // Only for EF Core, which can't use the constructor below (and Score is an owned type).
        private User()
        {
            NickName = "";
            Score = null!;
        }

        private User(string nickname, Guid moddedTemplateId, Guid sessionId, Score score)
        {
            NickName = nickname;
            ModdedTemplateId = moddedTemplateId;
            SessionId = sessionId;
            Score = score;
            CreatedAt = DateTimeOffset.UtcNow;

        }

        public static User Create(string nickname, Guid moddedTemplateId, Guid sessionId, Score score)
        {
            if(string.IsNullOrWhiteSpace(nickname))
                throw new ValidationException("NickName cannot be blank.");
            
            ArgumentNullException.ThrowIfNull(score);
            
            return new User(nickname, moddedTemplateId, sessionId, score);
        }
        
    }
}