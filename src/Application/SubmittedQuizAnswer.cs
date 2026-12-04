using Domain.Entities;

namespace Application
{
    // What a guest submitted, plus the actual correct answer.
   public record SubmittedQuizAnswer(
    QuizResult RecordResult,
    Guid CorrectAnswerId
   );
}