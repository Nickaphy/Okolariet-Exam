using Domain.ValueObjects;
using Domain.Exceptions;  

namespace Domain.Entities
{
    // An answer belongs to a Question (an Entity, not an aggregate root) and is created through Question.AddAnswer.
    public class Answer : Entity
    {
        public Guid QuestionId { get; private set; }
        public string Text { get; private set; } = "";
        public Guid? AssetId { get; private set; }
        public bool IsCorrect { get; private set; }
        public int SortOrder { get; private set; }
        public bool IsActive { get; private set; } = true;

        private Answer() { }

        internal static Answer Create(Guid questionId, string text, bool isCorrect, Guid? assetId, int sortOrder)
        {
            Validate(text);
            return new Answer
            {
                QuestionId = questionId,
                Text = text,
                IsCorrect = isCorrect,
                AssetId = assetId,
                SortOrder = sortOrder
            };
        }

        public void Update(string text, bool isCorrect, Guid? assetId, int sortOrder)
        {
            Validate(text);
            Text = text; IsCorrect = isCorrect; AssetId = assetId; SortOrder = sortOrder;
        }
        // Soft delete.
        public void Deactivate() => IsActive = false;

        internal static void Validate(string text)
        {   // Limit comes from the API contract (openapi.yaml).
            if (string.IsNullOrWhiteSpace(text) || text.Length > 200)
                throw new ValidationException("Answer text must be 1-200 characters.");
        }
    }
}