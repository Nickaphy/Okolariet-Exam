using Domain.ValueObjects;
using Domain.Exceptions; 


namespace Domain.Entities
{
    public class QuizResult : Entity
    {
        public Guid SessionId {get;}
        public Guid QuestionId{get;}
        public Guid AnswerId{get;}
        public bool IsCorrect{get;}


        // Constructor
        private QuizResult(
            Guid sessionId,
            Guid questionId,
            Guid answerId,
            bool isCorrect)
        {
            SessionId = sessionId;
            QuestionId = questionId;
            AnswerId = answerId;
            IsCorrect = isCorrect;
        }

        // Factory method
        public static QuizResult Create(
            Guid sessionId,
            Question question,
            Answer answer
        )
        {
            // Rejects ampty sessionId
            if (sessionId == Guid.Empty)
                throw new ValidationException("SessionId cannot be empty.");
            // Question cannot be null
            ArgumentNullException.ThrowIfNull(question);
            // Answer cannot be null
            ArgumentNullException.ThrowIfNull(answer);

            // The Answer must belong to the question
            if (answer.QuestionId != question.Id)
                throw new UserInvalidInputException("The answer must belong to the question");

            // Return the QuizResult entity
            return new QuizResult(
                sessionId,
                question.Id,
                answer.Id,
                answer.IsCorrect);

        }
    }
}