using System.ComponentModel.DataAnnotations;
using Api.Requests.AnswerRequests;

namespace Api.Requests.QuestionRequests
{
    public record QuestionRequest(
    [Required, StringLength(500, MinimumLength = 1)] string Text,
    Guid? AssetId,
    int SortOrder,
    // Null = leave the answers alone (PUT) / none yet (POST); a list replaces them.
    IReadOnlyList<AnswerRequest>? Answers = null);
}