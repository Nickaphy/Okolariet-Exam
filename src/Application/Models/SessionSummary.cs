namespace Application.Models
{
    public record SessionSummary(
        Guid Id,
        DateTime StartedAt,
        int TotalQuestions,
        int Answered,
        int Correct,
        double Percentage,
        double AllGuestsAveragePercentage);
}