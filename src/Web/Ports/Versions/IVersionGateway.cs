using Web.Api.Contracts;

namespace Web.Ports.Versions
{
    // Contract for versions; pages know nothing about HTTP or Refit.
    public interface IVersionGateway
    {
        Task<IReadOnlyList<VersionSummary>> ListVersions(Guid projectId, CancellationToken ct = default);

        Task<VersionSummary> PublishVersion(Guid projectId, CancellationToken ct = default);

        // The latest published version (what the kiosk shows).
        Task<PublishedVersion> GetLatestVersion(Guid projectId, CancellationToken ct = default);

        // Preview of the project as it is now, without publishing.
        Task<PublishedVersion> GetDraftVersion(Guid projectId, CancellationToken ct = default);
    }
}