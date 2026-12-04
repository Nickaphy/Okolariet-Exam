using Domain.ValueObjects;
using Domain.Exceptions;  

namespace Domain.Entities
{
    // Nicknames a user can pick after finishing a quiz or game.
    public class NicknameWord : Aggregateroot
    {
        public string Text { get; private set; } = "";
        public bool IsActive { get; private set; }

        private NicknameWord() { }

        public NicknameWord(string text, bool isActive = true)
        {
            Text = text;
            IsActive = isActive;
        }

        public static void Validate (string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ValidationException("Nickname text cannot be null or whitespace.");
        }
        
        public static NicknameWord Create(string text, bool isActive = true)
        {
            var nickname = new NicknameWord(text, isActive);
            Validate(nickname.Text);
            return nickname;
        }
    }
}
