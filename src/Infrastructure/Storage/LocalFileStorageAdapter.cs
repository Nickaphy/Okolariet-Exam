using Application.OutBoundPort.IFileStorage;
using Microsoft.Extensions.Options;

namespace Infrastructure.Storage
{
    // One class behind all three file ports.
    public sealed class LocalFileStorageAdapter(IOptions<FileStorageSettings> options)
        : ISaveFileAsync, IOpenFileAsync, IDeleteFileAsync
    {
        private readonly string root = options.Value.FullRootPath;

        public async Task<string> SaveFileAsync(Stream content, string contentType, CancellationToken ct)
        {
            // We pick the name, never the uploaded file's name.
            var storedName = $"{Guid.NewGuid():N}{ExtensionFor(contentType)}";
            await using var file = File.Create(PathFor(storedName));
            await content.CopyToAsync(file, ct);
            return storedName;
        }

        public Task<Stream?> OpenFileAsync(string storedName, CancellationToken ct)
        {
            var path = PathFor(storedName);
            if (!File.Exists(path))
                return Task.FromResult<Stream?>(null);

            Stream stream = File.OpenRead(path);
            return Task.FromResult<Stream?>(stream);
        }

        // A file that is already gone is fine. The check matters: File.Delete throws if the folder is missing.
        public Task DeleteFileAsync(string storedName, CancellationToken ct)
        {
            var path = PathFor(storedName);
            if (File.Exists(path))
                File.Delete(path);
            return Task.CompletedTask;
        }

        // Path.GetFileName strips any folder part, so "../x" can't escape the root.
        private string PathFor(string storedName) => Path.Combine(root, Path.GetFileName(storedName));

        private static string ExtensionFor(string contentType) => contentType switch
        {
            "image/png" => ".png",
            "image/jpeg" => ".jpg",
            "image/webp" => ".webp",
            "image/gif" => ".gif",
            "video/mp4" => ".mp4",
            "video/webm" => ".webm",
            "video/x-matroska" => ".mkv",
            "audio/mpeg" => ".mp3",
            "audio/wav" => ".wav",
            "audio/mp4" => ".m4a",
            _ => ""
        };
    }
}