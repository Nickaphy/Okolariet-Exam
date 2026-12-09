using Domain.Exceptions; 

namespace Domain.ValueObjects
{
    // Only quiz templates have these rules.
    public record QuestionRules
    {
        public int MaxQuestions { get; }
        public int AnswersPerQuestion { get; }

        public QuestionRules(int maxQuestions, int answersPerQuestion)
        {
            if (maxQuestions < 1)
                throw new ValidationException("A quiz must allow at least 1 question.");
            if (answersPerQuestion < 2)
                throw new ValidationException("A question needs at least 2 answers to choose between.");

            MaxQuestions = maxQuestions;
            AnswersPerQuestion = answersPerQuestion;
        }
    }
}