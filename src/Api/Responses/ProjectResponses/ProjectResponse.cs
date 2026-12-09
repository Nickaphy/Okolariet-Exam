using Domain.Entities;
using Domain.ValueObjects;

namespace Api.Responses.ProjectResponses
{
    // Field names must match Project in Generated/Output.cs, or the client can't read the response.
    public record ProjectResponse(Guid Id, string Name, Appearance Appearance, Guid? MainModdedTemplateId, int? LatestVersionNumber)
    {
        public static ProjectResponse From(Project p)
            => new(p.Id, p.Name, p.Appearance, p.MainModdedTemplateId, p.LatestVersionNumber);
    }
}