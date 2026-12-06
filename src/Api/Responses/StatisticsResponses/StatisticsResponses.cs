using Application.Helpers;

namespace Api.Responses.StatisticsResponses
{
    // Match ProjectStatistics / QuestionStatistics in openapi.yaml (and Generated/Output.cs in Web).

    public record ProjectStatisticsResponse(Guid ProjectId, int TotalSessions, int TotalAnswers, double AverageCorrectPercentage)
    {
        public static ProjectStatisticsResponse From(ProjectStatistics s)
            => new(s.ProjectId, s.TotalSessions, s.TotalAnswers, s.AverageCorrectPercentage);
    }

    public record AnswerStatisticsResponse(Guid AnswerId, int Count, double Percentage);

    public record QuestionStatisticsResponse(Guid QuestionId, int TotalAnswers, double CorrectPercentage, IReadOnlyList<AnswerStatisticsResponse> Answers)
    {
        public static QuestionStatisticsResponse From(QuestionStatistics s)
            => new(s.QuestionId, s.TotalAnswers, s.CorrectPercentage,
                s.Answers.Select(a => new AnswerStatisticsResponse(a.AnswerId, a.Count, a.Percentage)).ToList());
    }
}
