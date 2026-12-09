using Web.Api;
using Web.Api.Contracts;
using Web.Helpers;
using Web.Ports.Versions;

namespace Web.Adapters.Versions
{
    // Calls the API through IVersionsApi (Refit); same Unwrap/EnsureSuccess pattern as ProjectGateway.
    public class VersionGateway(IVersionsApi api) : IVersionGateway
    {
        public async Task<IReadOnlyList<VersionSummary>> ListVersions(Guid projectId, CancellationToken ct = default)
            => (await api.ListVersions(projectId, ct)).Unwrap().ToList();

        public async Task<VersionSummary> PublishVersion(Guid projectId, CancellationToken ct = default)
            => (await api.PublishVersion(projectId, ct)).Unwrap();

        // If-None-Match is for caching; we always want the whole version, so null (header omitted).
        public async Task<PublishedVersion> GetLatestVersion(Guid projectId, CancellationToken ct = default)
            => (await api.GetLatestVersion(projectId, null!, ct)).Unwrap();

        public async Task<PublishedVersion> GetDraftVersion(Guid projectId, CancellationToken ct = default)
            => (await api.GetDraftVersion(projectId, ct)).Unwrap();
    }
}