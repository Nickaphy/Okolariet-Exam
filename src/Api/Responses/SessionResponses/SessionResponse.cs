namespace Api.Responses.SessionResponses
{
    public record SessionResponse(Guid Id, Guid ProjectId, int VersionNumber, DateTimeOffset StartedAt);
}
