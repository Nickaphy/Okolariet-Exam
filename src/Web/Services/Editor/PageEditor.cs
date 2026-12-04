using System.Net;
using Microsoft.AspNetCore.Components.Forms;
using Web.Api;
using Web.Api.Contracts;
using Web.Exceptions;
using Web.Helpers;
using Web.Ports.Answers;
using Web.Ports.Assets;
using Web.Ports.Items;
using Web.Ports.ModdedTemplates;
using Web.Ports.Projects;
using Web.Ports.Questions;
using Web.Ports.Templates;
using Web.Templates;

namespace Web.Services.Editor
{
    // One page as it was loaded, with the ETags needed to save it (If-Match, see Versioned):
    //   ETag         = the page's own (for its name);
    //   QuestionTags = one per question (for the question's text, picture and order).
    // A save with an old ETag is refused by the server (412), so nobody overwrites someone else's change unseen.
    public sealed record LoadedPage(ModdedTemplate Page, string? ETag, IReadOnlyDictionary<Guid, string?> QuestionTags);

    // Everything the page editor (Admin → udstilling → Indhold) shows for ONE page.
    //   Assets = the whole media library, so a file field can offer every file of its kind.
    // A record, so the page can swap in a reloaded page with "model with { Loaded = ... }".
    public sealed record PageEditModel
    {
        public required Project Project { get; init; }
        public required LoadedPage Loaded { get; init; }
        public required Template? Template { get; init; }
        public required IReadOnlyList<Asset> Assets { get; init; }

        public ModdedTemplate Page => Loaded.Page;

        // What the app knows about drawing the template (null if this version of the app can't draw it).
        public TemplateEntry? Entry => TemplateRegistry.Find(Page.TemplateType);

        public bool IsMenu => Template?.Category == TemplateCategory.Menu;
        public bool IsQuiz => Template?.QuestionRules is not null;

        // The fields staff fill in: every slot except buttons. Menu buttons (and their paths) are edited in the
        // exhibition overview, and the hidden "next" slot of other pages is the path itself (PathConvention).
        public IReadOnlyList<SlotDefinition> ContentSlots =>
            Template?.Slots?.Where(s => s.Kind != SlotDefinitionKind.Button).ToList() ?? [];

        public IReadOnlyList<Question> Questions =>
            (Page.Questions ?? []).OrderBy(q => q.SortOrder).ToList();

        public ModdedTemplateItem? ItemOf(string slotKey) =>
            Page.Items?.FirstOrDefault(i => i.SlotKey == slotKey);

        public IReadOnlyList<Asset> AssetsOf(AssetKind kind) =>
            Assets.Where(a => a.Kind == kind).OrderBy(a => a.OriginalName).ToList();
    }

    public sealed record PageLoadResult(PageEditModel? Model, string? Error);

    // A question as the question form edits it, before it is saved.
    //   Answers has one entry per answer field (QuestionRules.AnswersPerQuestion). Id is null for a field
    //   that has no saved answer yet. CorrectIndex is the field marked as the right answer.
    public sealed class QuestionDraft
    {
        public string Text { get; set; } = string.Empty;
        public Guid? AssetId { get; set; }
        public List<AnswerDraft> Answers { get; init; } = [];
        public int? CorrectIndex { get; set; }

        // An empty form with "count" answer fields.
        public static QuestionDraft New(int count) =>
            new() { Answers = Enumerable.Range(0, count).Select(_ => new AnswerDraft()).ToList() };

        // A form filled with a saved question. Extra answer fields are added up to "count"; answers beyond
        // "count" (e.g. after a change to a template with fewer answers) are kept, so nothing disappears unseen.
        public static QuestionDraft From(Question question, int count)
        {
            var saved = (question.Answers ?? []).OrderBy(a => a.SortOrder).ToList();
            var answers = saved.Select(a => new AnswerDraft { Id = a.Id, Text = a.Text ?? string.Empty, AssetId = a.AssetId }).ToList();
            while (answers.Count < count) answers.Add(new AnswerDraft());

            var correct = saved.FindIndex(a => a.IsCorrect);
            return new QuestionDraft
            {
                Text = question.Text ?? string.Empty,
                AssetId = question.AssetId,
                Answers = answers,
                CorrectIndex = correct >= 0 ? correct : null
            };
        }

        // The rules the form checks before saving. null = fine, otherwise a Danish message.
        // The server only checks lengths; "one right answer" is checked when publishing, so it is checked here
        // already, where staff can still see which question it is about.
        public string? Problem(bool answerImages)
        {
            if (string.IsNullOrWhiteSpace(Text)) return "Skriv spørgsmålet.";

            var filled = Answers.Count(a => a.HasText);
            if (filled < 2) return "Skriv mindst to svarmuligheder.";

            if (CorrectIndex is not int correct || correct >= Answers.Count || !Answers[correct].HasText)
                return "Vælg, hvilket svar der er det rigtige.";

            if (answerImages && Answers.Any(a => a.HasText && a.AssetId is null))
                return "Giv hvert svar et billede.";

            return null;
        }
    }

    public sealed class AnswerDraft
    {
        public Guid? Id { get; init; }
        public string Text { get; set; } = string.Empty;
        public Guid? AssetId { get; set; }
        public bool HasText => !string.IsNullOrWhiteSpace(Text);
    }

    // Every change the page editor can make to one page: its name, its slots, its quiz questions, and uploads.
    //
    // Like ExhibitionEditor: every method returns null when it worked, or a Danish error message.
    // The page reloads the page after each change, so this class keeps no state.
    public sealed class PageEditor(
        IProjectGateway projects,
        ITemplateGateway templates,
        IModdedTemplateGateway pages,
        IItemGateway items,
        IQuestionGateway questions,
        IAnswerGateway answers,
        IAssetGateway assets)
    {
        // Shown when a save has no ETag to send (the page was loaded without one).
        private const string NoETag = "Siden skal hentes igen, før ændringen kan gemmes. Genindlæs siden.";

        // ---- loading ----

        public async Task<PageLoadResult> LoadAsync(Guid projectId, Guid pageId, CancellationToken ct = default)
        {
            PageEditModel? model = null;

            var error = await ApiCall.Try(async () =>
            {
                var projectTask = projects.GetProject(projectId, ct);
                var pageTask = LoadPageAsync(pageId, ct);
                var templatesTask = templates.ListTemplates(ct);
                await Task.WhenAll(projectTask, pageTask, templatesTask);

                // A page id from another exhibition in the address: show it as "not found" instead of editing it here.
                var loaded = pageTask.Result;
                if (loaded.Page.ProjectId != projectId)
                    return "Siden findes ikke i denne udstilling.";

                var (library, libraryError) = await ApiCall.GetAll(page => assets.ListAssets(null, page, 100, ct));
                if (libraryError is not null) return libraryError;

                model = new PageEditModel
                {
                    Project = projectTask.Result,
                    Loaded = loaded,
                    Template = templatesTask.Result.FirstOrDefault(t => t.Type == loaded.Page.TemplateType),
                    Assets = library
                };
                return null;
            });

            return new PageLoadResult(model, error);
        }

        // Only the page itself, after a change (the project, the templates and the library stay the same).
        public async Task<(LoadedPage? Page, string? Error)> ReloadPageAsync(Guid pageId) =>
            await ApiCall.Get(() => LoadPageAsync(pageId));

        // The page with its ETag, and every question's ETag. The page's answer already contains the questions,
        // but not their ETags (those are only in the header of GET /questions/{id}), so each question is
        // fetched once more for it. A quiz has at most 10 questions, and the calls run at the same time.
        private async Task<LoadedPage> LoadPageAsync(Guid pageId, CancellationToken ct = default)
        {
            var page = await pages.GetModdedTemplateWithETag(pageId, ct);
            var tagged = await Task.WhenAll((page.Value.Questions ?? []).Select(q => questions.GetQuestionWithETag(q.Id, ct)));
            return new LoadedPage(page.Value, page.ETag, tagged.ToDictionary(q => q.Value.Id, q => q.ETag));
        }

        // ---- the page's own settings: its name (only staff see it) and the time before the kiosk returns home ----

        // The limits for "back to the main menu after ... seconds" (0 = never). The server checks the same limits
        // (ModdedTemplate.MinIdleSeconds / MaxIdleSeconds), so these only let the editor give a friendly message first.
        public const int MinIdleSeconds = 10;
        public const int MaxIdleSeconds = 3600;

        public Task<string?> RenameAsync(PageEditModel m, string title) =>
            UpdatePageAsync(m, title.Trim(), m.Page.IdleSeconds);

        public Task<string?> SetIdleSecondsAsync(PageEditModel m, int seconds) =>
            UpdatePageAsync(m, m.Page.Title, seconds);

        // A PUT replaces everything, so what is not being changed is sent back unchanged.
        private Task<string?> UpdatePageAsync(PageEditModel m, string title, int idleSeconds)
        {
            if (m.Loaded.ETag is not { } etag) return Task.FromResult<string?>(NoETag);

            return ApiCall.Run(() => pages.UpdateModdedTemplate(m.Page.Id, new ModdedTemplateUpdate
            {
                Title = title,
                Appearance = m.Page.Appearance,
                SortOrder = m.Page.SortOrder,
                IdleSeconds = idleSeconds
            }, etag));
        }

        // ---- slots ----

        // A text slot. The slot's file and target (if any) are kept; nothing left at all → the slot is cleared.
        public Task<string?> SaveTextAsync(ModdedTemplate page, string slotKey, string text)
        {
            var current = page.Items?.FirstOrDefault(i => i.SlotKey == slotKey);
            var trimmed = text.Trim();
            return WriteSlotAsync(page.Id, slotKey, trimmed.Length == 0 ? null : trimmed, current?.AssetId, current?.TargetModdedTemplateId);
        }

        // An image, video or sound slot. null removes the file from the slot (the file stays in Medier).
        public Task<string?> SaveFileAsync(ModdedTemplate page, string slotKey, Guid? assetId)
        {
            var current = page.Items?.FirstOrDefault(i => i.SlotKey == slotKey);
            return WriteSlotAsync(page.Id, slotKey, current?.Text, assetId, current?.TargetModdedTemplateId);
        }

        private Task<string?> WriteSlotAsync(Guid pageId, string slotKey, string? text, Guid? assetId, Guid? target) =>
            ApiCall.Run(async () =>
            {
                if (text is null && assetId is null && target is null)
                {
                    try
                    {
                        await items.ClearItem(pageId, slotKey);
                    }
                    catch (GatewayException e) when (e.StatusCode == HttpStatusCode.NotFound)
                    {
                        // Already empty: that is what we wanted.
                    }
                    return;
                }

                await items.SetItem(pageId, slotKey, new ModdedTemplateItemInput
                {
                    Text = text,
                    AssetId = assetId,
                    TargetModdedTemplateId = target
                });
            },
            false,
            (HttpStatusCode.UnprocessableEntity, "Indholdet passer ikke i feltet (forkert filtype eller for lang tekst)."));

        // ---- uploading a new file from a file field (it lands in Medier too) ----

        public async Task<(Asset? Asset, string? Error)> UploadAsync(IBrowserFile file, AssetKind expected)
        {
            if (UploadRules.KindOf(file) != expected)
                return (null, $"Vælg en fil af typen {UploadRules.KindName(expected).ToLowerInvariant()}.");

            var limit = UploadRules.LimitFor(expected);
            if (file.Size > limit)
                return (null, $"Filen er for stor (højst {Display.FileSize(limit)}).");

            // Without the limit argument Blazor only allows 500 KB.
            await using var stream = file.OpenReadStream(limit);
            return await ApiCall.Get(() => assets.UploadAsset(stream, file.Name, UploadRules.ContentTypeOf(file)),
                (HttpStatusCode.BadRequest, "Filtypen understøttes ikke, eller filen er ødelagt."),
                (HttpStatusCode.UnsupportedMediaType, "Filtypen understøttes ikke."));
        }

        // ---- quiz questions ----

        // Creates a question with its answers. It goes last in the quiz.
        public Task<string?> CreateQuestionAsync(PageEditModel m, QuestionDraft draft) => ApiCall.Try(async () =>
        {
            var sortOrder = m.Questions.Count == 0 ? 0 : m.Questions.Max(q => q.SortOrder) + 1;
            var question = await questions.CreateQuestion(m.Page.Id, new QuestionInput
            {
                Text = draft.Text.Trim(),
                AssetId = draft.AssetId,
                SortOrder = sortOrder
            });

            for (var i = 0; i < draft.Answers.Count; i++)
            {
                var answer = draft.Answers[i];
                if (!answer.HasText) continue;
                await answers.CreateAnswer(question.Id, AnswerInputOf(draft, i));
            }
            return null;
        });

        // Saves the changes made in the form of a saved question. Only what changed is sent:
        //   a new text in an empty field → a new answer;  a field emptied → the answer is removed
        //   (soft delete on the server, so the statistics survive);  anything else changed → updated.
        // The question itself is sent with its ETag (If-Match), so a change someone else saved meanwhile is not
        // overwritten (412). The answers have no ETag in the API.
        public Task<string?> SaveQuestionAsync(PageEditModel m, Question saved, QuestionDraft draft) => ApiCall.Try(async () =>
        {
            var text = draft.Text.Trim();
            if (text != saved.Text || draft.AssetId != saved.AssetId)
            {
                if (m.Loaded.QuestionTags.GetValueOrDefault(saved.Id) is not { } etag) return NoETag;

                await questions.UpdateQuestion(saved.Id,
                    new QuestionInput { Text = text, AssetId = draft.AssetId, SortOrder = saved.SortOrder }, etag);
            }

            var before = (saved.Answers ?? []).ToDictionary(a => a.Id);
            for (var i = 0; i < draft.Answers.Count; i++)
            {
                var answer = draft.Answers[i];
                var input = AnswerInputOf(draft, i);

                if (answer.Id is not Guid id)
                {
                    if (answer.HasText) await answers.CreateAnswer(saved.Id, input);
                    continue;
                }

                if (!answer.HasText)
                {
                    await answers.DeleteAnswer(id);
                    continue;
                }

                if (before.TryGetValue(id, out var old) && Unchanged(old, input)) continue;
                await answers.UpdateAnswer(id, input);
            }
            return null;
        });

        // Moves question number "index" (0-based) one place up (-1) or down (+1).
        // Every question gets its position as SortOrder, so two questions with the same SortOrder are sorted out too.
        public Task<string?> MoveQuestionAsync(PageEditModel m, int index, int direction) => ApiCall.Try(async () =>
        {
            var list = m.Questions.ToList();
            var target = index + direction;
            if (index < 0 || index >= list.Count || target < 0 || target >= list.Count) return null;

            (list[index], list[target]) = (list[target], list[index]);
            for (var position = 0; position < list.Count; position++)
            {
                var q = list[position];
                if (q.SortOrder == position) continue;
                if (m.Loaded.QuestionTags.GetValueOrDefault(q.Id) is not { } etag) return NoETag;

                await questions.UpdateQuestion(q.Id,
                    new QuestionInput { Text = q.Text, AssetId = q.AssetId, SortOrder = position }, etag);
            }
            return null;
        });

        public Task<string?> DeleteQuestionAsync(Question question) =>
            ApiCall.Run(() => questions.DeleteQuestion(question.Id), ignoreNotFound: true);

        private static AnswerInput AnswerInputOf(QuestionDraft draft, int index)
        {
            var answer = draft.Answers[index];
            return new AnswerInput
            {
                Text = answer.Text.Trim(),
                AssetId = answer.AssetId,
                IsCorrect = draft.CorrectIndex == index,
                SortOrder = index
            };
        }

        private static bool Unchanged(Answer old, AnswerInput input) =>
            old.Text == input.Text && old.AssetId == input.AssetId &&
            old.IsCorrect == input.IsCorrect && old.SortOrder == input.SortOrder;
    }
}
