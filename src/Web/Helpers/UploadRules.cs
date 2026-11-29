using Microsoft.AspNetCore.Components.Forms;
using Web.Api.Contracts;

namespace Web.Helpers;

// Which files can be uploaded, and how big they may be. Shared by Medier and the page editor's file fields.
//
// Suggested limits from the API spec. The server has the last word (413 if a file is too big),
// but checking here saves a long upload that is going to fail anyway.
public static class UploadRules
{
    public const long ImageLimit = 10L * 1024 * 1024; // 10mb
    public const long AudioLimit = 50L * 1024 * 1024; // 50mb
    public const long VideoLimit = 500L * 1024 * 1024; // 0,5gb

    private const string ImageTypes = "image/png,image/jpeg,image/webp,image/gif";
    private const string VideoTypes = "video/mp4,video/webm,video/x-matroska,.mkv";
    private const string AudioTypes = "audio/mpeg,audio/wav,audio/mp4,.mp3,.wav,.m4a";

    // For <InputFile accept="...">: every kind (Medier) or only one kind (a slot in the page editor).
    public const string AcceptAll = ImageTypes + "," + VideoTypes + "," + AudioTypes;

    public static string AcceptFor(AssetKind kind) => kind switch
    {
        AssetKind.Image => ImageTypes,
        AssetKind.Video => VideoTypes,
        _ => AudioTypes
    };

    // What kind of file this is, judged by its type (and the extension, since browsers often send no type
    // for .mkv/.m4a). Null means "not something we accept".
    public static AssetKind? KindOf(IBrowserFile file)
    {
        var type = file.ContentType ?? string.Empty;
        var name = file.Name.ToLowerInvariant();

        if (type.StartsWith("image/")) return AssetKind.Image;
        if (type.StartsWith("audio/") || name.EndsWith(".mp3") || name.EndsWith(".wav") || name.EndsWith(".m4a")) return AssetKind.Audio;
        if (type.StartsWith("video/") || name.EndsWith(".mkv")) return AssetKind.Video;
        return null;
    }

    public static long LimitFor(AssetKind kind) => kind switch
    {
        AssetKind.Image => ImageLimit,
        AssetKind.Video => VideoLimit,
        _ => AudioLimit
    };

    // The size limit for this file. Null means "not something we accept".
    public static long? LimitFor(IBrowserFile file) => KindOf(file) is AssetKind kind ? LimitFor(kind) : null;

    // The content type to send. Some browsers send none; the server then decides from the file itself.
    public static string ContentTypeOf(IBrowserFile file) =>
        string.IsNullOrEmpty(file.ContentType) ? "application/octet-stream" : file.ContentType;

    // "Billede", "Video", "Lyd"
    public static string KindName(AssetKind kind) => kind switch
    {
        AssetKind.Image => "Billede",
        AssetKind.Video => "Video",
        _ => "Lyd"
    };
}
