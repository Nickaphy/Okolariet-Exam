namespace Application.Helpers
{
    // Raw counts, as Infrastructure reads them from the database (no maths there).

    public record ProjectResultCounts(int TotalSessions, int TotalAnswers, int CorrectAnswers);

    public record AnswerCount(Guid AnswerId, int Count);

    // QuizResult stores IsCorrect at answer time, so later edits don't rewrite history.
    public record QuestionResultCounts(IReadOnlyList<AnswerCount> Answers, int CorrectAnswers);

    // What the use cases return (matches openapi.yaml).

    public record ProjectStatistics(Guid ProjectId, int TotalSessions, int TotalAnswers, double AverageCorrectPercentage);

    public record AnswerStatistic(Guid AnswerId, int Count, double Percentage);

    public record QuestionStatistics(Guid QuestionId, int TotalAnswers, double CorrectPercentage, IReadOnlyList<AnswerStatistic> Answers);

    public static class Percent
    {
        // Percentage with one decimal; 0 when there is nothing to divide by.
        public static double Of(int part, int total) =>
            total == 0 ? 0 : Math.Round(part * 100.0 / total, 1, MidpointRounding.AwayFromZero);
    }
}
