namespace Infrastructure.Storage
{
    // Where uploaded files are stored on disk (config section "FileStorage"). Always use FullRootPath so everything agrees on the folder.
    public sealed class FileStorageSettings
    {
        // Relative paths resolve from the working directory; in Docker it is /app/uploads, backed by a named volume.
        public string RootPath { get; set; } = "uploads";

        public string FullRootPath => Path.GetFullPath(RootPath);
    }
}