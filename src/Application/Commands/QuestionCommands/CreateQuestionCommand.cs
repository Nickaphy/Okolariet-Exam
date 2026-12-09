using Domain.ValueObjects;

namespace Application.Commands.QuestionCommands
{
    // Answers null = none yet.
    public record CreateQuestionCommand(Guid ModdedTemplateId, string Text, Guid? AssetId, int SortOrder, IReadOnlyList<AnswerData>? Answers = null);
}