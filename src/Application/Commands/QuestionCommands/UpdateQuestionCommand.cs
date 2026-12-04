using Domain.ValueObjects;

namespace Application.Commands.QuestionCommands
{
    // Answers null = leave the answers as they are; a list replaces them (see Question.ReplaceAnswers).
    public record UpdateQuestionCommand(Guid QuestionId, string Text, Guid? AssetId, int SortOrder, string? IfMatch, IReadOnlyList<AnswerData>? Answers = null);
}