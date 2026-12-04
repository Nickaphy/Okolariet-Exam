namespace Api.Responses.SessionsResponses
{
    public record SessionResponse(Guid Id, Guid ProjectId, DateTime StartedAt); 
}