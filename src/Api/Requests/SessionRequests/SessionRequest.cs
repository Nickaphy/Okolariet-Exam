using System.ComponentModel.DataAnnotations;

namespace Api.Requests.SessionRequests
{
    // VersionNumber = the published version the kiosk shows; leave it out to play the latest.
    public record SessionRequest(Guid ProjectId, [Range(1, int.MaxValue)] int? VersionNumber = null);
}
