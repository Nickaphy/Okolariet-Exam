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

        public static QuizResult Create(
            Guid sessionId,
            Question question,
            Answer answer
        )
        {
            if (sessionId == Guid.Empty)
                throw new ValidationException("SessionId cannot be empty.");
            ArgumentNullException.ThrowIfNull(question);
            ArgumentNullException.ThrowIfNull(answer);

            if (answer.QuestionId != question.Id)
                throw new UserInvalidInputException("The answer must belong to the question");

            return new QuizResult(
                sessionId,
                question.Id,
                answer.Id,
                answer.IsCorrect);

        }
    }
}