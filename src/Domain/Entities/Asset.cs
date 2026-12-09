using Domain.Enums;
using Domain.ValueObjects;
using Domain.Exceptions;   

namespace Domain.Entities
{
    // The uploaded files (images, audio, video) that slots can use.
    public class Asset : AggregateRoot
    {
        public AssetKind Kind { get; private set; }
        public string OriginalName { get; private set; } = "";
        public string StoredName { get; private set; } = "";   // File name on disk; never shown to the user.
        public string ContentType { get; private set; } = "";
        public long SizeBytes { get; private set; }
        public DateTimeOffset UploadedAt { get; private set; }

        private Asset() { }

        public static long MaxBytesFor(AssetKind kind) => kind switch
        {
            AssetKind.Image => 10_000_000,   // Size limits come from the API contract.
            AssetKind.Audio => 50_000_000,
            AssetKind.Video => 500_000_000,
            _ => 0
        };

        // Allowed content types and the kind they map to; null if not allowed.
        public static AssetKind? KindFromContentType(string contentType) => contentType switch
        {
            "image/png" or "image/jpeg" or "image/webp" or "image/gif" => AssetKind.Image,
            "video/mp4" or "video/webm" or "video/x-matroska"          => AssetKind.Video,
            "audio/mpeg" or "audio/wav" or "audio/mp4"                 => AssetKind.Audio,
            _ => null
        };

        public static Asset Create(AssetKind kind, string originalName, string storedName,
                                string contentType, long sizeBytes, DateTimeOffset now)
        {
            if (string.IsNullOrWhiteSpace(originalName)) throw new ValidationException("Name required.");
            if (sizeBytes <= 0) throw new ValidationException("File is empty.");
            return new Asset { Kind = kind, OriginalName = originalName, StoredName = storedName,
                            ContentType = contentType, SizeBytes = sizeBytes, UploadedAt = now };
        }
        
        // An audio file can't go in an image slot; text and button slots take no files.
        public bool FitsSlot(SlotKind slotKind) => (slotKind, Kind) switch
        {
            (SlotKind.Image, AssetKind.Image) => true,
            (SlotKind.Video, AssetKind.Video) => true,
            (SlotKind.Audio, AssetKind.Audio) => true,
            _ => false   
        };
    }
}