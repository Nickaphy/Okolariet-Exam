using Domain.Entities;
using Domain.ValueObjects;

namespace Api.Responses.VersionResponses
{
    // Field names must match VersionSummary in Generated/Output.cs.
    public record VersionSummaryResponse(int VersionNumber, DateTimeOffset PublishedAt)
    {
        public static VersionSummaryResponse From(PublishedVersion v) => new(v.VersionNumber, v.PublishedAt);
    }

    // Field names must match PublishedVersion in Generated/Output.cs. PublishedAt is null for a preview, which is never published.
    // Pages are sent as snapshot records directly; that is safe because they don't say which answers are correct.
    public record PublishedVersionResponse(Guid ProjectId, int VersionNumber, DateTimeOffset? PublishedAt,
        Appearance Appearance, Guid MainModdedTemplateId, IReadOnlyList<ModdedTemplateSnapshot> ModdedTemplates)
    {
        // A preview isn't a stored version, so it uses version 0 and a null time.
        public static PublishedVersionResponse From(Guid projectId, int versionNumber, DateTimeOffset? publishedAt, VersionSnapshot s)
            => new(projectId, versionNumber, publishedAt, s.Appearance, s.MainModdedTemplateId, s.ModdedTemplates);
    }
}