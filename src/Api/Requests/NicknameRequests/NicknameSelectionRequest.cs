namespace Api.Requests.NicknameRequests
{
    public record NicknameSelectionRequest(
    Guid FirstWordId,
    Guid SecondWordId,
    int Number);
}