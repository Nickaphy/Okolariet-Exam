using Microsoft.AspNetCore.Components;
using Web.Api;
using Web.Api.Contracts;
using Web.Components;
using Web.Services.Editor;
using Web.Templates;

namespace Web.Pages.Admin
{
    public partial class ProjectEdit
    {
        private enum DialogKind { None, Rename, AddPage, RemovePage, DeleteOrphan, ChangeTemplate, AttachPage, Publish }

        [Parameter] public Guid ProjectId { get; set; }

        private ExhibitionModel? model;
        private string? loadError;
        private Notice? notice;

        private bool busy;

        private DialogKind dialog;
        private ButtonPath? activeButton;
        private int removeIndex;
        private ModdedTemplate? orphan;
        private ModdedTemplate? changing;
        private ModdedTemplate? attaching;
        private int? publishedVersion;

        private string? selectedMenuType;
        private Guid? loadedProjectId;

        private PageContent? MenuPage => model?.Menu is null ? null : PageContent.From(model.Menu);

        // Only a Menu template can be the main menu; pages can use any template (a menu becomes a sub-menu).
        private IReadOnlyList<Template> MenuTemplates =>
            model!.Templates.Where(t => t.Category == TemplateCategory.Menu).ToList();

        // The first menu template is pre-selected, so the common case is one click.
        private string? SelectedMenuType => selectedMenuType ?? MenuTemplates.FirstOrDefault()?.Type;

        private void SelectMenuType(string? type) => selectedMenuType = type;

        private IReadOnlyList<SlotDefinition> MenuTextSlots =>
            model?.MenuTemplate?.Slots?.Where(s => s.Kind == SlotDefinitionKind.Text).ToList() ?? [];

        private string ContentHref(ModdedTemplate page) => $"admin/projects/{ProjectId}/pages/{page.Id}";

        private string MenuText(string slotKey) =>
            model?.Menu?.Items?.FirstOrDefault(i => i.SlotKey == slotKey)?.Text ?? string.Empty;

        protected override async Task OnParametersSetAsync()
        {
            // Only start over when the address points at another project: Blazor can call this again (e.g. when the layout re-renders),
            // which must not close an open dialog.
            if (loadedProjectId == ProjectId) return;
            loadedProjectId = ProjectId;

            model = null;
            loadError = null;
            notice = null;
            dialog = DialogKind.None;
            await ReloadAsync();
        }

        private async Task ReloadAsync()
        {
            var result = await Loader.LoadAsync(ProjectId);

            if (result.Model is not null)
            {
                model = result.Model;
                loadError = null;
            }
            else if (model is null)
            {
                loadError = result.Error;   // nothing to show yet → the whole page shows the error
            }
            else
            {
                notice = Notice.Error(result.Error ?? ApiErrors.Offline);   // keep showing the old model, with a message
            }
        }

        // Direct saves: lock the page, save, show the error or success text, reload (also on failure).
        private async Task SaveAsync(Func<Task<string?>> save, string? successText = null)
        {
            busy = true;
            notice = null;

            var error = await save();
            if (error is not null) notice = Notice.Error(error);
            else if (successText is not null) notice = Notice.Success(successText);

            await ReloadAsync();
            busy = false;
        }

        // The main menu is required: nothing else can be added before it exists.
        private Task CreateMenuAsync() => SelectedMenuType is { } type
            ? SaveAsync(() => Editing.CreateMenuAsync(model!, type), "Hovedmenuen er oprettet.")
            : Task.CompletedTask;

        private Task SaveMenuTextAsync(SlotDefinition slot, string text) =>
            model?.Menu is null || text.Trim() == MenuText(slot.Key)
                ? Task.CompletedTask
                : SaveAsync(() => Editing.SaveTextAsync(model!.Menu!.Id, slot.Key, text));

        private Task SaveLabelAsync((ButtonPath Button, string Label) change) =>
            change.Label.Trim() == change.Button.Label
                ? Task.CompletedTask
                : SaveAsync(() => Editing.SaveButtonLabelAsync(change.Button, change.Label));

        private void Open(DialogKind kind) => dialog = kind;

        private void CloseDialog()
        {
            dialog = DialogKind.None;
            activeButton = null;
            orphan = null;
            changing = null;
            attaching = null;
        }

        private void AskAdd(ButtonPath button)
        {
            activeButton = button;
            dialog = DialogKind.AddPage;
        }

        private void AskRemove((ButtonPath Button, int Index) page)
        {
            activeButton = page.Button;
            removeIndex = page.Index;
            dialog = DialogKind.RemovePage;
        }

        private void AskDeleteOrphan(ModdedTemplate page)
        {
            orphan = page;
            dialog = DialogKind.DeleteOrphan;
        }

        private void AskChangeTemplate(ModdedTemplate page)
        {
            changing = page;
            dialog = DialogKind.ChangeTemplate;
        }

        private void AskAttach(ModdedTemplate page)
        {
            attaching = page;
            dialog = DialogKind.AttachPage;
        }

        // Re-routing straight from the list (no dialog: both are easy to undo)

        private Task MovePageAsync((ButtonPath Button, int Index, int Direction) move) =>
            SaveAsync(() => Editing.MovePageAsync(move.Button, move.Index, move.Direction));

        private Task DetachPageAsync((ButtonPath Button, int Index) spot) =>
            SaveAsync(() => Editing.DetachPageAsync(spot.Button, spot.Index),
                $"«{spot.Button.Pages[spot.Index].Page.Title}» er taget ud af forløbet. Den står nu under «Sider uden knap».");

        // A quiz with questions (not its start or result page): deleting it also deletes its highscores and answers.
        private bool IsQuiz(ModdedTemplate page) => model!.TemplateOf(page.TemplateType)?.QuestionRules is not null;

        private const string QuizDataWarning =
            "Quizzens highscores og statistik (gæsternes svar) bliver også slettet.";

        // Changing template = a new page with copies of the questions, and the old page is deleted (see ChangeTemplateAsync).
        private const string ChangeQuizWarning =
            "Spørgsmål og svar flytter med til den nye skabelon, men quizzens highscores og statistik (gæsternes svar) " +
            "hører til den gamle side og bliver slettet. Det kan ikke fortrydes.";

        // Only templates of the same kind as the page, so its content has somewhere to go.
        // A quiz's start and result pages only swap with each other.
        private IReadOnlyList<Template> SameKindTemplates
        {
            get
            {
                var current = changing is null ? null : model!.TemplateOf(changing.TemplateType);
                if (current is null) return model!.Templates;
                return model!.Templates.Where(t => ExhibitionEditor.SameKind(t, current)).ToList();
            }
        }

        // Chips in the "change template" dialog: what the page is now and what wouldn't fit. Nothing is thrown away silently.
        private IEnumerable<string> ChangeNotesFor(Template candidate)
        {
            if (changing is null) yield break;
            if (candidate.Type == changing.TemplateType)
            {
                yield return "Nuværende skabelon";
                yield break;
            }

            var current = model!.TemplateOf(changing.TemplateType);
            var items = changing.Items ?? [];

            var lostItems = items
                .Where(i => i.Text is not null || i.AssetId is not null || i.TargetModdedTemplateId is not null)
                .Where(i => !HasSlot(candidate, i.SlotKey))
                .ToList();
            var lost = lostItems.Select(i => current?.Slots?.FirstOrDefault(s => s.Key == i.SlotKey)?.Label ?? i.SlotKey).ToList();
            if (lost.Count > 0) yield return "Forsvinder: " + string.Join(", ", lost);

            // Buttons that disappear take their path out of the menu; the pages are kept under "Sider uden knap".
            if (lostItems.Any(i => i.TargetModdedTemplateId is not null))
                yield return "Sider bag fjernede knapper bevares under «Sider uden knap»";

            if (candidate.QuestionRules is { } rules)
            {
                var count = changing.Questions?.Count ?? 0;
                if (count > rules.MaxQuestions) yield return $"Kun de første {rules.MaxQuestions} spørgsmål kommer med";
                if (changing.Questions?.Any(q => (q.Answers?.Count ?? 0) > rules.AnswersPerQuestion) == true)
                    yield return $"Kun {rules.AnswersPerQuestion} svar pr. spørgsmål (det rigtige beholdes)";
            }

            if (lost.Count == 0) yield return "Alt indhold flytter med";
        }

        private static bool HasSlot(Template template, string slotKey) =>
            template.Slots is not null && template.Slots.Any(s => s.Key == slotKey);

        // Publishing also returns the version number.
        private async Task<string?> PublishAsync()
        {
            var result = await Editing.PublishAsync(ProjectId);
            publishedVersion = result.Version;
            return result.Error;
        }

        private IEnumerable<string> NotesFor(Template template)
        {
            if (activeButton is null) yield break;

            var lastIsThis = activeButton.LastIs(template.Type);
            var earlier = activeButton.PositionsOf(template.Type)
                .Where(number => !(lastIsThis && number == activeButton.Pages.Count))
                .ToList();

            if (earlier.Count > 0) yield return "Brugt på side " + JoinNumbers(earlier);
            if (lastIsThis) yield return "Brugt på forrige side";
            if (template.Category == TemplateCategory.Menu) yield return "Undermenu";
        }

        // 1 → "1",  1,3 → "1 og 3",  1,3,4 → "1, 3 og 4"
        private static string JoinNumbers(IReadOnlyList<int> numbers) => numbers.Count == 1
            ? numbers[0].ToString()
            : string.Join(", ", numbers.Take(numbers.Count - 1)) + " og " + numbers[^1];

        private Task OnRenamed(string name) => Finish($"Udstillingen hedder nu «{name}».");

        private Task OnPageAdded(string templateType) => Finish($"«{model!.DisplayNameOf(templateType)}» er tilføjet.");

        private Task OnPageRemoved() => Finish("Siden er fjernet.");

        private Task OnOrphanDeleted() => Finish("Siden er slettet.");

        private Task OnAppearanceSaved() => Finish("Udseendet er gemt.");

        private Task OnTemplateChanged(string templateType) =>
            Finish($"Siden bruger nu «{model!.DisplayNameOf(templateType)}». Indholdet er flyttet med.");

        private Task OnPageAttached() => Finish("Siden er sat ind. Gæsterne kan nu nå den.");

        private Task OnPublished() => Finish(publishedVersion is { } v
            ? $"Udstillingen er udgivet som version {v}."
            : "Udstillingen er udgivet.");

        private async Task Finish(string successText)
        {
            CloseDialog();
            notice = Notice.Success(successText);
            await ReloadAsync();
        }
    }
}
