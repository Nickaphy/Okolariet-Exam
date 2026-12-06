namespace Api.Responses
{
    // Response object for score-related API responses
    public record ScoreResponse(int Correct, int TotalQuestions, double Percentage);
}
