namespace Domain.ValueObjects
{
    // One answer as the editor sends it with its question. Id null = a new answer.
    public sealed record AnswerData(Guid? Id, string Text, Guid? AssetId, bool IsCorrect, int SortOrder);
}
