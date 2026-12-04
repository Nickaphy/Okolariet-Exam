using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Web.Api;
using Web.Api.Contracts;
using Web.Components;
using Web.Services.Editor;
using Web.Templates;

namespace Web.Pages.Admin
{
    public partial class PageEdit
    {
        [Parameter] public Guid ProjectId { get; set; }
        [Parameter] public Guid PageId { get; set; }

        // Everything shown (see PageEditModel). null until loaded.
        private PageEditModel? model;
        private string? loadError;
        private Notice? notice;

        // True while a field is being saved. Locks the fields, so two saves never run at once.
        private bool busy;

        // Quiz: is the "new question" form open, which question is about to be deleted,
        // and which question the preview shows (0-based).
        private bool adding;
        private Question? deleting;
        private int previewQuestion;

        private (Guid Project, Guid Page)? loadedFor;

        // ---- worked out from the model ----

        // The page as the template components draw it, at the quiz step chosen above the preview.
        private PageContent PreviewPage => PageContent.From(model!.Page) with { PreviewQuestion = previewQuestion };

        private string TemplateIcon => model?.Template?.Category switch
        {
            TemplateCategory.Menu => "dashboard",
            TemplateCategory.Quiz => "quiz",
            _ => "article"
        };

        private static string FieldId(SlotDefinition slot) => $"slot-{slot.Key}";

        private static int MaxOf(SlotDefinition slot) => slot.MaxLength ?? 500;

        // Long texts get a text area instead of a one-line field.
        private static bool IsLong(SlotDefinition slot) => MaxOf(slot) > 100;

        private string TextOf(SlotDefinition slot) => model?.ItemOf(slot.Key)?.Text ?? string.Empty;

        private static AssetKind? KindOf(SlotDefinition slot) => slot.Kind switch
        {
            SlotDefinitionKind.Image => AssetKind.Image,
            SlotDefinitionKind.Video => AssetKind.Video,
            SlotDefinitionKind.Audio => AssetKind.Audio,
            _ => null
        };

        // ---- loading ----

        protected override async Task OnParametersSetAsync()
        {
            // Only start over when the address points at another page (Blazor may call this again for the same one).
            if (loadedFor == (ProjectId, PageId)) return;
            loadedFor = (ProjectId, PageId);

            model = null;
            notice = null;
            adding = false;
            deleting = null;
            previewQuestion = 0;
            await LoadAsync();
        }

        private async Task LoadAsync()
        {
            loadError = null;
            var result = await Editing.LoadAsync(ProjectId, PageId);
            model = result.Model;
            loadError = result.Error;
        }

        // After a change only the page itself is fetched again (the project, templates and files stay the same).
        private async Task ReloadPageAsync()
        {
            var (page, error) = await Editing.ReloadPageAsync(PageId);
            if (page is not null && model is not null)
            {
                model = model with { Loaded = page };   // the reloaded page, with fresh ETags

                // Keep the preview on an existing step (a question may have been deleted).
                if (previewQuestion >= model.Questions.Count) previewQuestion = Math.Max(0, model.Questions.Count - 1);
            }
            else if (error is not null)
            {
                notice = Notice.Error(error);
            }
        }

        // The pattern every save follows: lock the page, save, show the error (or the success text), reload.
        // Reloading also on failure puts the saved value back into a field the user had changed.
        private async Task SaveAsync(Func<Task<string?>> save, string? successText = null)
        {
            busy = true;
            notice = null;

            var error = await save();
            if (error is not null) notice = Notice.Error(error);
            else if (successText is not null) notice = Notice.Success(successText);

            await ReloadPageAsync();
            busy = false;
        }

        // ---- the fields ----

        private Task RenameAsync(string title)
        {
            title = title.Trim();
            if (title == model!.Page.Title) return Task.CompletedTask;
            if (title.Length == 0)
            {
                notice = Notice.Error("Siden skal have et navn.");
                return ReloadPageAsync();   // puts the old name back in the field
            }
            return SaveAsync(() => Editing.RenameAsync(model, title));
        }

        private Task SaveIdleSecondsAsync(string? text)
        {
            var valid = int.TryParse(text?.Trim(), out var seconds)
                && (seconds == 0 || (seconds >= PageEditor.MinIdleSeconds && seconds <= PageEditor.MaxIdleSeconds));
            if (!valid)
            {
                notice = Notice.Error($"Skriv 0 (aldrig) eller et antal sekunder mellem {PageEditor.MinIdleSeconds} og {PageEditor.MaxIdleSeconds}.");
                return ReloadPageAsync();   // puts the saved value back into the field
            }

            return seconds == model!.Page.IdleSeconds
                ? Task.CompletedTask   // nothing changed
                : SaveAsync(() => Editing.SetIdleSecondsAsync(model, seconds));
        }

        private Task SaveTextAsync(SlotDefinition slot, string text) =>
            text.Trim() == TextOf(slot)
                ? Task.CompletedTask   // nothing changed
                : SaveAsync(() => Editing.SaveTextAsync(model!.Page, slot.Key, text));

        private Task SaveFileAsync(SlotDefinition slot, Guid? assetId) =>
            assetId == model!.ItemOf(slot.Key)?.AssetId
                ? Task.CompletedTask
                : SaveAsync(() => Editing.SaveFileAsync(model.Page, slot.Key, assetId));

        // From a file field: upload a new file. On success it is added to the list of files right away,
        // so every field on the page can choose it (the field then saves its choice and the page reloads).
        private async Task<(Asset? Asset, string? Error)> UploadAsync(IBrowserFile file, AssetKind kind)
        {
            var (asset, error) = await Editing.UploadAsync(file, kind);
            if (asset is not null && model is not null)
            {
                model = model with { Assets = model.Assets.Append(asset).ToList() };
            }
            return (asset, error);
        }

        // ---- quiz questions ----

        // Handed to a QuestionCard as Save. When the save fails (e.g. 412: someone else changed the question),
        // the page is fetched again, so the next try is made with the question's current ETag.
        // The card keeps the user's unsaved text, so nothing typed is lost.
        private async Task<string?> SaveQuestionAsync(Question question, QuestionDraft draft)
        {
            var error = await Editing.SaveQuestionAsync(model!, question, draft);
            if (error is null) return null;

            await ReloadPageAsync();
            return error == ApiErrors.Describe(System.Net.HttpStatusCode.PreconditionFailed)
                ? "En anden har ændret spørgsmålet imens. Det nyeste er hentet. Tryk «Gem spørgsmål» igen for at gemme dine ændringer oven i."
                : error;
        }

        private async Task AfterQuestionSavedAsync(int index)
        {
            notice = Notice.Success($"Spørgsmål {index + 1} er gemt.");
            previewQuestion = index;
            await ReloadPageAsync();
        }

        private async Task AfterQuestionCreatedAsync()
        {
            adding = false;
            notice = Notice.Success("Spørgsmålet er oprettet.");
            await ReloadPageAsync();
            previewQuestion = Math.Max(0, model!.Questions.Count - 1);   // show the new question
        }

        private async Task MoveQuestionAsync(int index, int direction)
        {
            await SaveAsync(() => Editing.MoveQuestionAsync(model!, index, direction));
            previewQuestion = Math.Clamp(index + direction, 0, Math.Max(0, model!.Questions.Count - 1));
        }

        private async Task OnQuestionDeletedAsync()
        {
            deleting = null;
            notice = Notice.Success("Spørgsmålet er slettet.");
            await ReloadPageAsync();
        }
    }
}
