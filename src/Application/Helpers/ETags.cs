using System.Security.Cryptography;
using System.Text;
using Application.ErrorMessages;
using Domain.Entities;
using Domain.ValueObjects;
using FluentResults;

namespace Application.Helpers
{
    // ETags for optimistic concurrency: two staff members must not overwrite each other's changes without noticing.
    //
    // How it works: every GET (and every create/update) sends the resource's ETag in a header. When the client
    // saves (PUT), it sends that ETag back in If-Match. If someone else saved in the meantime, the content and
    // therefore the tag have changed, and the save is refused with 412. No If-Match at all is refused with 428.
    //
    // The tag is a hash of exactly the fields a PUT replaces. Same content → same tag; any change → a new tag.
    // That way no extra "version" column is needed in the database (EnsureCreated would need a database reset).
    // Used for projects, modded templates (pages) and questions: the three resources openapi.yaml protects.
    public static class ETags
    {
        // Name, start page and appearance. LatestVersionNumber is left out on purpose:
        // publishing must not make an open editor's tag stale.
        public static string For(Project project) =>
            Hash($"{project.Name}\n{project.MainModdedTemplateId}\n{AppearanceText(project.Appearance)}");

        // Title, appearance, sort order and idle time. The slots (items) are saved separately and are not part of it.
        public static string For(ModdedTemplate page) =>
            Hash($"{page.Title}\n{AppearanceText(page.Appearance)}\n{page.SortOrder}\n{page.IdleSeconds}");

        // Text, picture and sort order. The answers are saved separately and are not part of it.
        public static string For(Question question) =>
            Hash($"{question.Text}\n{question.AssetId}\n{question.SortOrder}");

        // The check every update use case does before saving. null = the save may go ahead.
        //   no If-Match                 → PreconditionRequiredError (HTTP 428)
        //   If-Match with an old tag    → PreconditionFailedError   (HTTP 412)
        // "*" means "whatever version is there" (allowed by the HTTP standard), so it always matches.
        public static IError? Check(string currentETag, string? ifMatch)
        {
            if (string.IsNullOrWhiteSpace(ifMatch))
                return new PreconditionRequiredError("The If-Match header is required.");

            // Compared without the quotes around the tag, so "abc" and abc count as the same.
            var sent = ifMatch.Trim().Trim('"');
            var current = currentETag.Trim('"');
            if (sent == "*" || sent == current)
                return null;

            return new PreconditionFailedError("It was changed by someone else. Reload and retry.");
        }

        private static string AppearanceText(Appearance a) =>
            $"{a.BackgroundColor}\n{a.ButtonColor}\n{a.TextColor}\n{a.FontFamily}";

        // Turns the content into a short fingerprint: the same content always gives the same tag,
        // and any change gives a different one. The steps are the same as in HashTokenAdapter.
        private static string Hash(string content)
        {
            byte[] contentBytes = Encoding.UTF8.GetBytes(content);
            byte[] hashBytes = SHA256.HashData(contentBytes);
            string hex = Convert.ToHexString(hashBytes);   // 64 hex characters, e.g. "3F2A9C0D..."

            // The first 16 characters are plenty to tell versions apart. An ETag is written with quotes around it.
            return "\"" + hex[..16] + "\"";
        }
    }
}
