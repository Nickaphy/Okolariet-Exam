namespace Api.Requests.QuizResultRequests
{
    public record SubmitQuizResultRequest(Guid QuestionId, Guid AnswerId);
}