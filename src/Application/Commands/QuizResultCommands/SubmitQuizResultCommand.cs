namespace Application.Commands.QuizResultCommands
{
    public record SubmitQuizResultCommand(
        Guid SessionId,
        Guid QuestionId,
        Guid AnswerId
    );
}