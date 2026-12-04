using Domain.ValueObjects;
using Domain.Exceptions;  

namespace Domain.Entities
{
    // An answer always belongs to a Question. It can only be created through Question.AddAnswer.
    public class Answer : Entity   // Entity, NOT Aggregateroot, because Question is bawzzz
    {
        public Guid QuestionId { get; private set; }
        public string Text { get; private set; } = "";
        public Guid? AssetId { get; private set; }
        public bool IsCorrect { get; private set; }
        public int SortOrder { get; private set; }
        public bool IsActive { get; private set; } = true;

        private Answer() { } // EF Core

        // internal = only code inside the Domain project can call this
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
        // soft delete, just like Question
        public void Deactivate() => IsActive = false;

        private static void Validate(string text)
        {   // 200 comes from AnswerInput in Output.cs
            if (string.IsNullOrWhiteSpace(text) || text.Length > 200)
                throw new ValidationException("Answer text must be 1-200 characters.");
        }
    }
}