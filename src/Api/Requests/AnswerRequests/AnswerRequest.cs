using System.ComponentModel.DataAnnotations;

namespace Api.Requests.AnswerRequests
{
    // Id null = a new answer, otherwise the existing answer to update.
    public record AnswerRequest(
    Guid? Id,
    [Required, StringLength(200, MinimumLength = 1)] string Text,
    Guid? AssetId,
    bool IsCorrect,
    int SortOrder);
}