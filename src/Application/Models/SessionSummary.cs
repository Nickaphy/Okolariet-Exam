namespace Application.Models
{
    public record SessionSummary(
        Guid Id,
        DateTimeOffset StartedAt,
        int TotalQuestions,
        int Answered,
        int Correct,
        double Percentage,
        double AllGuestsAveragePercentage);
}