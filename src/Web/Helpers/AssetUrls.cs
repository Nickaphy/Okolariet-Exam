namespace Web.Helpers;

// The address of an uploaded file, served by the API itself (GET /assets/{id}), so a plain <img src> or <video src> works, also in the kiosk.
public sealed class AssetUrls(Uri apiBaseUrl)
{
    private readonly string root = apiBaseUrl.ToString().TrimEnd('/');

    public string For(Guid assetId) => $"{root}/assets/{assetId}";
}
