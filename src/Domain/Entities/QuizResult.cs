using Domain.Exceptions;

namespace Domain.Entities
{
    // One answer a guest gave in a session. IsCorrect is decided by the server (see PublishedVersion.CorrectAnswers).
    public class QuizResult : Entity
    {
        public Guid SessionId { get; }
        public Guid QuestionId { get; }
        public Guid AnswerId { get; }
        public bool IsCorrect { get; }

        private QuizResult(Guid sessionId, Guid questionId, Guid answerId, bool isCorrect)
        {
            SessionId = sessionId;
            QuestionId = questionId;
            AnswerId = answerId;
            IsCorrect = isCorrect;
        }

        public static QuizResult Create(Guid sessionId, Guid questionId, Guid answerId, bool isCorrect)
        {
            if (sessionId == Guid.Empty)
                throw new ValidationException("SessionId cannot be empty.");
            if (questionId == Guid.Empty || answerId == Guid.Empty)
                throw new ValidationException("A result needs a question and an answer.");

            return new QuizResult(sessionId, questionId, answerId, isCorrect);
        }
    }
}
