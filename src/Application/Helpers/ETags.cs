using System.Security.Cryptography;
using System.Text;
using Application.ErrorMessages;
using Domain.Entities;
using Domain.ValueObjects;
using FluentResults;

namespace Application.Helpers
{
    // ETags for optimistic concurrency: two staff members must not overwrite each other's changes unnoticed.
    // Every GET/create/update returns the ETag; a PUT sends it back in If-Match. If someone saved meanwhile the tag has changed: 412. No If-Match: 428.
    // The tag is a hash of the fields a PUT replaces, so no version column is needed.
    // Used for projects, modded templates and questions (the resources openapi.yaml protects).
    public static class ETags
    {
        // LatestVersionNumber is left out on purpose: publishing must not make an open editor's tag stale.
        public static string For(Project project) =>
            Hash($"{project.Name}\n{project.MainModdedTemplateId}\n{AppearanceText(project.Appearance)}");

        // The slots (items) are saved separately and aren't part of it.
        public static string For(ModdedTemplate page) =>
            Hash($"{page.Title}\n{AppearanceText(page.Appearance)}\n{page.SortOrder}\n{page.IdleSeconds}");

        // The active answers are saved together with the question, so they are part of the tag.
        public static string For(Question question)
        {
            var answers = question.Answers
                .Where(a => a.IsActive)
                .OrderBy(a => a.SortOrder).ThenBy(a => a.Id)
                .Select(a => $"{a.Id}:{a.Text}:{a.AssetId}:{a.IsCorrect}:{a.SortOrder}");
            return Hash($"{question.Text}\n{question.AssetId}\n{question.SortOrder}\n{string.Join("|", answers)}");
        }

        // null = the save may go ahead. No If-Match: 428, old tag: 412. "*" always matches.
        public static IError? Check(string currentETag, string? ifMatch)
        {
            if (string.IsNullOrWhiteSpace(ifMatch))
                return new PreconditionRequiredError("The If-Match header is required.");

            var sent = ifMatch.Trim().Trim('"');
            var current = currentETag.Trim('"');
            if (sent == "*" || sent == current)
                return null;

            return new PreconditionFailedError("It was changed by someone else. Reload and retry.");
        }

        private static string AppearanceText(Appearance a) =>
            $"{a.BackgroundColor}\n{a.ButtonColor}\n{a.TextColor}\n{a.FontFamily}";

        private static string Hash(string content)
        {
            byte[] contentBytes = Encoding.UTF8.GetBytes(content);
            byte[] hashBytes = SHA256.HashData(contentBytes);
            string hex = Convert.ToHexString(hashBytes);

            // 16 hex characters are enough to tell versions apart.
            return "\"" + hex[..16] + "\"";
        }
    }
}
