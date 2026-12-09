namespace Application.Commands.SessionCommands
{
    // VersionNumber = the published version the kiosk shows; null = the latest.
    public record CreateSessionCommand(Guid ProjectId, int? VersionNumber = null);
}
