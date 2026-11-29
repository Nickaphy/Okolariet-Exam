using System.Security.Cryptography;
using System.Text;
using Domain.Entities;

namespace Application.Helpers
{
    // ETag for a project, used for optimistic concurrency on PUT /projects/{id}.
    //
    // The project table has no RowVersion column, so the tag is a hash of the fields a PUT can change
    // (name, main menu and appearance). Same content → same tag; any change → a new tag.
    // This needs no database schema change (EnsureCreated would require a database reset).
    // LatestVersionNumber is left out on purpose: publishing must not make an open editor's tag stale.
    public static class ProjectETag
    {
        // Returns a quoted strong ETag, e.g. "\"3f2a9c0d1e4b5a6f\"", ready for the ETag header.
        public static string For(Project project)
        {
            var a = project.Appearance;
            var content = string.Join('\n',
                project.Name,
                project.MainModdedTemplateId?.ToString() ?? "",
                a.BackgroundColor ?? "", a.ButtonColor ?? "", a.TextColor ?? "", a.FontFamily ?? "");

            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(content));
            return $"\"{Convert.ToHexString(hash, 0, 8).ToLowerInvariant()}\"";
        }

        // True when the client's If-Match value names the project's current content.
        // Accepts the tag with or without quotes and a weak "W/" prefix, and "*" (any version).
        public static bool Matches(Project project, string ifMatch)
        {
            var current = Normalize(For(project));
            return ifMatch.Split(',').Select(Normalize).Any(tag => tag == "*" || tag == current);
        }

        private static string Normalize(string tag)
        {
            var t = tag.Trim();
            if (t.StartsWith("W/", StringComparison.Ordinal)) t = t[2..];
            return t.Trim('"');
        }
    }
}
