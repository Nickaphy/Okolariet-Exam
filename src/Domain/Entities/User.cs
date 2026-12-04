using Domain.ValueObjects;
using Domain.Exceptions;   // ValidationException

namespace Domain.Entities
{
    /* 
        This is an aggregate entity which is why you dont see the userId here,
        But the userId is with us here because its already declared in the Aggregateroot
    */ 

    public class User : Aggregateroot
    {
        public string NickName {get; private set;}
        public Guid ModdedTemplateId {get; private set;} // Unique identifier for the modded template associated with the user
        public Guid SessionId {get; private set;} // Unique identifier for the user's session
        public Score Score {get; private set;} // Value object representing the user's score
        public DateTimeOffset CreatedAt { get; private set; } // Timestamp for sorting


        // Only for EF Core, which creates an empty object and then fills it from the database.
        // EF can't use the constructor below: the parameter "nickname" doesn't match the property
        // "NickName", and Score is an owned type, which EF never passes through a constructor.
        // The values are overwritten by EF straight away; the defaults just keep the compiler happy.
        private User()
        {
            NickName = "";
            Score = null!;
        }

        // Private constructor to enforce the use of the factory method for creating User instances
        private User(string nickname, Guid moddedTemplateId, Guid sessionId, Score score)
        {
            NickName = nickname;
            ModdedTemplateId = moddedTemplateId;
            SessionId = sessionId;
            Score = score;
            CreatedAt = DateTimeOffset.UtcNow;

        }

        // Factory method to create a new User instance with validation
        public static User Create(string nickname, Guid moddedTemplateId, Guid sessionId, Score score)
        {
            // Nickname cannot legally be blank
            if(string.IsNullOrWhiteSpace(nickname))
                throw new ValidationException("NickName cannot be blank.");
            
            // There has to be a score
            ArgumentNullException.ThrowIfNull(score);
            
            // Return a new User object with the provided values after validation
            return new User(nickname, moddedTemplateId, sessionId, score);
        }
        
    }
}