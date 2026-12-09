using Domain.Exceptions;

namespace Domain.ValueObjects
{
    public class Score
    {
        // Only {get}, so the score is immutable after creation.
        public int Correct {get;} 
        public int TotalQuestions {get;}
        public double Percentage => 100.0 * Correct / TotalQuestions;


        public Score(int correct, int totalQuestions)
        {
            if (totalQuestions <= 0)
                throw new ValidationException("Total questions must be greater than zero.");

            if (correct < 0 || correct > totalQuestions)
                throw new ValidationException("Correct answers must be between 0 and total questions.");

            Correct = correct;
            TotalQuestions = totalQuestions;
        }
    }
}
