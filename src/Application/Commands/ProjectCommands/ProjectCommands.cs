using Domain.ValueObjects;

namespace Application.Commands.ProjectCommands
{
    // Commands carry what a use case needs. The controller translates its Request into a command, so Application doesn't depend on Api.

    public record CreateProjectCommand(string Name, Guid? MainModdedTemplateId, Appearance? Appearance);

    // IfMatch is the ETag from the client's last GET (If-Match header); it stops one user overwriting another's change.
    public record UpdateProjectCommand(Guid Id, string Name, Guid? MainModdedTemplateId, Appearance? Appearance, string? IfMatch);

    public record DeleteProjectCommand(Guid Id);
}