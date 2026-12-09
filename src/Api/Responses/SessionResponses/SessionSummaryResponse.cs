namespace Api.Responses.SessionResponses
{
public record SessionSummaryResponse(
    Guid Id,
    DateTimeOffset StartedAt,
    int TotalQuestions,
    int Answered,
    int Correct,
    double Percentage,
    double AllGuestsAveragePercentage);
}