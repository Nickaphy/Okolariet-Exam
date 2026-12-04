using System.Net;
using Web.Api;
using Web.Api.Contracts;
using Web.Exceptions;
using Web.Ports.Answers;
using Web.Ports.Items;
using Web.Ports.ModdedTemplates;
using Web.Ports.Projects;
using Web.Ports.Questions;
using Web.Ports.Versions;
using Web.Templates;

namespace Web.Services.Editor
{
    public sealed record PublishResult(int? Version, string? Error);

    // What staff chose in the template picker: the template, and for a quiz whether its start and result pages are added too.
    public sealed record TemplateChoice(string TemplateType, bool AddQuizStart = false, bool AddQuizResult = false);

    // Every change the editor page can make to an exhibition. Methods return null when it worked, or a Danish error message,
    // so dialogs can use them directly. The page reloads the whole ExhibitionModel afterwards, so there is no state here.
    // The rules of an exhibition live here: the main menu comes first; pages are only created, linked and removed through
    // this class, so the "next" links (PathConvention) stay whole; a page built from a Menu template is a sub-menu and ends its path.
    // Gateways throw when the API says no; ApiCall.Try around a method catches that, so the code inside reads as if every call works.
    // ApiCall.Run is used where a step needs its own message.
    public sealed class ExhibitionEditor(
        IProjectGateway projects,
        IModdedTemplateGateway pages,
        IItemGateway items,
        IVersionGateway versions,
        IQuestionGateway questions,
        IAnswerGateway answers)
    {
        // Project

        public Task<string?> RenameProjectAsync(ExhibitionModel m, string name) =>
            ApiCall.Try(() => SaveProjectAsync(m, name, m.Project.MainModdedTemplateId, m.Project.Appearance));

        public Task<string?> SaveAppearanceAsync(ExhibitionModel m, Appearance? appearance) =>
            ApiCall.Try(() => SaveProjectAsync(m, m.Project.Name, m.Project.MainModdedTemplateId, appearance));

        public Task<string?> CreateMenuAsync(ExhibitionModel m, string menuTemplateType) => ApiCall.Try(async () =>
        {
            var menu = await pages.CreateModdedTemplate(m.Project.Id,
                new ModdedTemplateCreate { TemplateType = menuTemplateType, Title = "Hovedmenu", SortOrder = 0 });

            return await SaveProjectAsync(m, m.Project.Name, menu.Id, m.Project.Appearance);
        });

        public async Task<PublishResult> PublishAsync(Guid projectId)
        {
            var (version, error) = await ApiCall.Get(() => versions.PublishVersion(projectId),
                (HttpStatusCode.UnprocessableEntity, "Udstillingen er ikke færdig endnu. Udfyld det, der mangler på siderne, og prøv igen."));
            return new PublishResult(version?.VersionNumber, error);
        }

        // Texts

        public Task<string?> SaveTextAsync(Guid pageId, string slotKey, string text) =>
            ApiCall.Try(async () =>
            {
                await WriteSlotAsync(pageId, slotKey, text.Trim(), target: null);
                return null;
            });

        // Menu buttons and their paths

        // The button knows its menu (OwnerId) and keeps pointing at the first page of its path.
        public Task<string?> SaveButtonLabelAsync(ButtonPath button, string label) =>
            ApiCall.Try(async () =>
            {
                await WriteSlotAsync(button.OwnerId, button.Slot.Key, label.Trim(), button.FirstPageId);
                return null;
            });

        // Creates a page from a template and puts it last in the button's path (also a menu template: the page becomes a sub-menu).
        // A quiz can also add its start page before and result page after: start → quiz → result.
        public Task<string?> AddPageAsync(ExhibitionModel m, ButtonPath button, TemplateChoice choice) => ApiCall.Try(async () =>
        {
            if (m.Menu is null) return "Opret hovedmenuen, før du tilføjer sider.";
            if (button.EndsInMenu)
                return "Forløbet slutter i en undermenu. Tilføj siden på en af undermenuens knapper i stedet.";

            var types = new List<string>();
            if (choice.AddQuizStart) types.Add(QuizParts.StartType);
            types.Add(choice.TemplateType);
            if (choice.AddQuizResult) types.Add(QuizParts.ResultType);

            var created = new List<Guid>();
            foreach (var type in types)
            {
                var page = await pages.CreateModdedTemplate(m.Project.Id, new ModdedTemplateCreate
                {
                    TemplateType = type,
                    Title = TitleFor(m, type),
                    SortOrder = m.Pages.Count + created.Count
                });
                created.Add(page.Id);
            }

            // Link at the end of the path: the last page so far points at the first new page, each new page at the next.
            var linkError = await ApiCall.Run(async () =>
            {
                await PointAtAsync(button, button.Pages.Count, created[0]);
                for (var i = 0; i + 1 < created.Count; i++)
                    await WriteNextAsync(created[i], created[i + 1]);
            });

            var what = created.Count == 1 ? "Siden blev oprettet" : "Siderne blev oprettet";
            return linkError is null
                ? null
                : $"{what}, men kunne ikke sættes ind i forløbet (se «Sider uden knap»). {linkError}";
        });

        // Takes page number "index" out, joins its neighbours and deletes it. A sub-menu takes the pages below it along.
        public Task<string?> RemovePageAsync(ButtonPath button, int index) => ApiCall.Try(async () =>
        {
            var removed = button.Pages[index];
            Guid? after = index + 1 < button.Pages.Count ? button.Pages[index + 1].Page.Id : null;

            await PointAtAsync(button, index, after);

            // Parents before children: the server refuses to delete a page another page still links to.
            foreach (var page in removed.WithSubPages())
            {
                var error = await ApiCall.Run(() => pages.DeleteModdedTemplate(page.Id), ignoreNotFound: true);
                if (error is not null) return error;
            }
            return null;
        });

        public Task<string?> DeletePageAsync(ModdedTemplate page) =>
            ApiCall.Run(() => pages.DeleteModdedTemplate(page.Id), ignoreNotFound: true);

        // Re-routing

        public Task<string?> MovePageAsync(ButtonPath button, int index, int direction) => ApiCall.Try(async () =>
        {
            var upper = direction < 0 ? index - 1 : index;
            if (upper < 0 || upper + 1 >= button.Pages.Count) return null;

            var a = button.Pages[upper];
            var b = button.Pages[upper + 1];
            if (b.IsMenu) return "En undermenu er altid den sidste side i et forløb, så den kan ikke rykkes op.";
            Guid? afterB = upper + 2 < button.Pages.Count ? button.Pages[upper + 2].Page.Id : null;

            // Before: … → A → B → (after B), after: … → B → A → (after B)
            await PointAtAsync(button, upper, b.Page.Id);
            await WriteNextAsync(b.Page.Id, a.Page.Id);
            await WriteNextAsync(a.Page.Id, afterB);
            return null;
        });

        // Takes a page out of its path without deleting it; it shows under "Sider uden knap" and can be put in again (AttachPageAsync).
        // A sub-menu takes the pages below it along.
        public Task<string?> DetachPageAsync(ButtonPath button, int index) => ApiCall.Try(async () =>
        {
            var page = button.Pages[index];
            Guid? after = index + 1 < button.Pages.Count ? button.Pages[index + 1].Page.Id : null;

            await PointAtAsync(button, index, after);
            if (!page.IsMenu) await WriteNextAsync(page.Page.Id, null);
            return null;
        });

        public Task<string?> AttachPageAsync(ButtonPath button, ModdedTemplate page) => ApiCall.Try(async () =>
        {
            if (button.EndsInMenu)
                return "Forløbet slutter i en undermenu. Vælg en af undermenuens knapper i stedet.";
            if (button.Pages.Any(p => p.Page.Id == page.Id)) return null;

            await PointAtAsync(button, button.Pages.Count, page.Id);
            return null;
        });

        // Changing a page's template

        // The API can't change a page's template type, so: create a new page from the new template, copy what fits, point whatever
        // led to the old page at the new one, delete the old one. If a step fails before the switch, the new page is removed
        // and the old one is untouched.
        // Kept: title, colours, idle time, every field whose key exists in the new template (including where buttons lead), and for
        // quizzes the questions and answers (as many as fit). Only templates of the same kind can be swapped.
        // Not kept: a quiz's highscores and statistics; they belong to the old page and are deleted with it
        // (the dialog warns, see ProjectEdit.ChangeQuizWarning).
        public Task<string?> ChangeTemplateAsync(ExhibitionModel m, ModdedTemplate old, string newType) => ApiCall.Try(async () =>
        {
            if (newType == old.TemplateType) return null;
            if (m.TemplateOf(newType) is not { } newTemplate) return "Skabelonen findes ikke på serveren.";
            var oldTemplate = m.TemplateOf(old.TemplateType);
            if (oldTemplate is not null && !SameKind(oldTemplate, newTemplate))
                return "En side kan kun skifte til en skabelon af samme slags (menu, fakta eller quiz).";

            var created = await pages.CreateModdedTemplate(m.Project.Id, new ModdedTemplateCreate
            {
                TemplateType = newType,
                Title = old.Title,
                SortOrder = old.SortOrder,
                Appearance = old.Appearance,
                IdleSeconds = old.IdleSeconds   // also kept: set for this page, not the template
            });

            // Removes the new page again when a later step fails.
            async Task<string> Undo(string error)
            {
                await ApiCall.Run(() => pages.DeleteModdedTemplate(created.Id), ignoreNotFound: true);
                return error;
            }

            var copyError = await ApiCall.Run(() => CopyContentAsync(old, oldTemplate, created.Id, newTemplate));
            if (copyError is not null) return await Undo(copyError);

            string? switchError = null;
            var spot = m.FindSpot(old.Id);
            if (m.Menu?.Id == old.Id)
            {
                switchError = await SaveProjectAsync(m, m.Project.Name, created.Id, m.Project.Appearance);
            }
            else if (spot is not null)
            {
                switchError = await ApiCall.Run(() => PointAtAsync(spot.Value.Button, spot.Value.Index, created.Id));
            }
            if (switchError is not null) return await Undo(switchError);

            var deleteError = await ApiCall.Run(() => pages.DeleteModdedTemplate(old.Id), ignoreNotFound: true);
            return deleteError is null
                ? null
                : $"Skabelonen er skiftet, men den gamle side kunne ikke slettes (den står under «Sider uden knap»). {deleteError}";
        });

        private async Task CopyContentAsync(ModdedTemplate old, Template? oldTemplate, Guid newPageId, Template newTemplate)
        {
            foreach (var item in old.Items ?? [])
            {
                // Same kind only (a text field can't hold a picture).
                var slot = newTemplate.Slots?.FirstOrDefault(s => s.Key == item.SlotKey);
                var oldSlot = oldTemplate?.Slots?.FirstOrDefault(s => s.Key == item.SlotKey);
                if (slot is null || (oldSlot is not null && oldSlot.Kind != slot.Kind)) continue;

                await items.SetItem(newPageId, item.SlotKey, new ModdedTemplateItemInput
                {
                    Text = Shorten(item.Text, slot.MaxLength),   // e.g. an 8-button menu allows shorter button texts
                    AssetId = item.AssetId,
                    TargetModdedTemplateId = item.TargetModdedTemplateId
                });
            }

            if (newTemplate.QuestionRules is not { } rules) return;

            foreach (var question in (old.Questions ?? []).OrderBy(q => q.SortOrder).Take(rules.MaxQuestions))
            {
                var copy = await questions.CreateQuestion(newPageId,
                    new QuestionInput { Text = question.Text, AssetId = question.AssetId, SortOrder = question.SortOrder });

                foreach (var answer in AnswersToKeep(question, rules.AnswersPerQuestion))
                {
                    await answers.CreateAnswer(copy.Id, new AnswerInput
                    {
                        Text = answer.Text,
                        AssetId = answer.AssetId,
                        IsCorrect = answer.IsCorrect,
                        SortOrder = answer.SortOrder
                    });
                }
            }
        }

        // When the new quiz allows fewer answers (e.g. true/false has 2): keep the correct answer(s) first,
        // fill up with the others and keep their original order.
        public static IEnumerable<Answer> AnswersToKeep(Question question, int limit) =>
            (question.Answers ?? [])
                .OrderByDescending(a => a.IsCorrect).ThenBy(a => a.SortOrder)
                .Take(limit)
                .OrderBy(a => a.SortOrder);

        private static string? Shorten(string? text, int? maxLength)
        {
            if (text is null || maxLength is null || text.Length <= maxLength) return text;
            return text.Substring(0, maxLength.Value);
        }

        // Helpers

        // Templates a page can switch between: same category, and for quizzes both with questions
        // (a quiz can't become a start or result page).
        public static bool SameKind(Template a, Template b) =>
            a.Category == b.Category && (a.QuestionRules is null) == (b.QuestionRules is null);

        // The link into position "position": position 0 → the button itself; otherwise the "next" slot of the page before it.
        // target null = point at nothing.
        private Task PointAtAsync(ButtonPath button, int position, Guid? target) => position == 0
            ? WriteSlotAsync(button.OwnerId, button.Slot.Key, button.Label, target)
            : WriteNextAsync(button.Pages[position - 1].Page.Id, target);

        // Named after their template ("Faktaside", "Faktaside 2" ...), max 120 characters (API rule).
        private static string TitleFor(ExhibitionModel m, string templateType)
        {
            var name = m.DisplayNameOf(templateType);
            var sameType = m.Pages.Count(p => p.TemplateType == templateType);
            var title = sameType == 0 ? name : $"{name} {sameType + 1}";
            return title.Length > 120 ? title[..120] : title;
        }

        // PUT replaces name, main menu and appearance together, so all three are always sent.
        // The ETag makes the server refuse the save if someone else changed the project meanwhile.
        private async Task<string?> SaveProjectAsync(ExhibitionModel m, string name, Guid? mainMenuId, Appearance? appearance)
        {
            if (m.ETag is null) return "Siden skal hentes igen, før ændringen kan gemmes. Genindlæs siden.";

            await projects.UpdateProject(m.Project.Id, new ProjectInput
            {
                Name = name,
                MainModdedTemplateId = mainMenuId,
                Appearance = appearance
            }, m.ETag);
            return null;
        }

        // One slot item holds both a text and (for buttons) its target, so they are written together. Nothing left → the item is removed.
        private async Task WriteSlotAsync(Guid pageId, string slotKey, string text, Guid? target)
        {
            if (text.Length == 0 && target is null)
            {
                try
                {
                    await items.ClearItem(pageId, slotKey);
                }
                catch (GatewayException e) when (e.StatusCode == HttpStatusCode.NotFound)
                {
                }
                return;
            }

            await items.SetItem(pageId, slotKey, new ModdedTemplateItemInput
            {
                Text = text.Length == 0 ? null : text,
                TargetModdedTemplateId = target
            });
        }

        private Task WriteNextAsync(Guid pageId, Guid? next) =>
            WriteSlotAsync(pageId, PathConvention.NextSlotKey, text: string.Empty, next);
    }
}
