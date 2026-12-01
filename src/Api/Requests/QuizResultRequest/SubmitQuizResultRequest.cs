namespace Api.Requests.QuizResultRequest
{
    public record SubmitQuizResultRequest(Guid QuestionId, Guid AnswerId);
}