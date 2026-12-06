namespace Api.Responses.QuizResultResponses
{
    public record QuizResultResponse(
        Guid QuestionId,
        Guid AnswerId,
        bool IsCorrect,
        Guid CorrectAnswerId
    );
}