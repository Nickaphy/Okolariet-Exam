namespace Api.Responses.SessionsResponses
{
public record SessionSummaryResponse(
    Guid Id,
    DateTime StartedAt,
    int TotalQuestions,
    int Answered,
    int Correct,
    double Percentage,
    double AllGuestsAveragePercentage);
}