namespace Application.Helpers
{
    // ---- Raw counts, as Infrastructure reads them from the database (no maths there).

    // All guest sessions of a project, and how many quiz answers they gave (and how many were correct).
    public record ProjectResultCounts(int TotalSessions, int TotalAnswers, int CorrectAnswers);

    // How many times one answer option was chosen.
    public record AnswerCount(Guid AnswerId, int Count);

    // Every answer option of a question with its count, plus how many of the results were correct
    // (QuizResult stores IsCorrect at answer time, so later edits don't rewrite history).
    public record QuestionResultCounts(IReadOnlyList<AnswerCount> Answers, int CorrectAnswers);

    // ---- What the use cases return (matches ProjectStatistics / QuestionStatistics in openapi.yaml).

    public record ProjectStatistics(Guid ProjectId, int TotalSessions, int TotalAnswers, double AverageCorrectPercentage);

    public record AnswerStatistic(Guid AnswerId, int Count, double Percentage);

    public record QuestionStatistics(Guid QuestionId, int TotalAnswers, double CorrectPercentage, IReadOnlyList<AnswerStatistic> Answers);

    public static class Percent
    {
        // part / total as a percentage with one decimal. 0 when there is nothing to divide by.
        public static double Of(int part, int total) =>
            total == 0 ? 0 : Math.Round(part * 100.0 / total, 1, MidpointRounding.AwayFromZero);
    }
}
