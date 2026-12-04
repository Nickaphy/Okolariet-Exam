using Web.Api;
using Web.Api.Contracts;
using Web.Ports.ModdedTemplates;
using Web.Ports.Projects;
using Web.Ports.Templates;

namespace Web.Services.Editor
{
    public sealed record LoadResult(ExhibitionModel? Model, string? Error);

    // Loads everything the editor page shows and works out which pages belong to which menu button
    // (see ExhibitionModel for the "next" convention).
    public sealed class ExhibitionLoader(IProjectGateway projects, ITemplateGateway templates, IModdedTemplateGateway pages)
    {
        public async Task<LoadResult> LoadAsync(Guid projectId, CancellationToken ct = default)
        {
            ExhibitionModel? model = null;

            var error = await ApiCall.Try(async () =>
            {
                var projectTask = projects.GetProjectWithETag(projectId, ct);
                var templatesTask = templates.ListTemplates(ct);
                var summariesTask = pages.ListModdedTemplates(projectId, ct);
                await Task.WhenAll(projectTask, templatesTask, summariesTask);

                // The list has only summaries, so every page is fetched in full (fine for an MVP: a handful of pages).
                var fullPages = await Task.WhenAll(summariesTask.Result.Select(s => pages.GetModdedTemplate(s.Id, ct)));

                var project = projectTask.Result;
                model = Build(project.Value, project.ETag, templatesTask.Result.ToList(), fullPages.OrderBy(p => p.SortOrder).ToList());
                return null;
            });

            return new LoadResult(model, error);
        }

        private static ExhibitionModel Build(Project project, string? etag, List<Template> templates, List<ModdedTemplate> all)
        {
            var byId = all.ToDictionary(p => p.Id);
            var byType = templates.ToDictionary(t => t.Type);

            // Every page reached from the main menu; what is left over are orphans.
            var used = new HashSet<Guid>();

            ModdedTemplate? menu = null;
            Template? menuTemplate = null;
            if (project.MainModdedTemplateId is Guid menuId && byId.TryGetValue(menuId, out var found))
            {
                menu = found;
                used.Add(menu.Id);
                byType.TryGetValue(menu.TemplateType, out menuTemplate);
            }

            IReadOnlyList<ButtonPath> buttons = menu is not null && menuTemplate is not null
                ? ButtonsOf(menu, menuTemplate, byId, byType, used)
                : [];

            return new ExhibitionModel
            {
                Project = project,
                ETag = etag,
                Templates = templates,
                Pages = all,
                Menu = menu,
                MenuTemplate = menuTemplate,
                Buttons = buttons,
                Orphans = all.Where(p => !used.Contains(p.Id)).ToList()
            };
        }

        // The buttons of one menu with the pages each leads through, in order: follow the button to its first page, then each page's "next".
        // A sub-menu ends the path; its own buttons are found by calling this again. "used" stops loops and pages two buttons point at.
        private static List<ButtonPath> ButtonsOf(
            ModdedTemplate menu, Template menuTemplate,
            Dictionary<Guid, ModdedTemplate> byId, Dictionary<string, Template> byType, HashSet<Guid> used)
        {
            var result = new List<ButtonPath>();

            foreach (var slot in menuTemplate.Slots.Where(s => s.Kind == SlotDefinitionKind.Button))
            {
                var buttonItem = ItemOf(menu, slot.Key);
                var path = new List<PathPage>();

                var nextId = buttonItem?.TargetModdedTemplateId;
                while (nextId is Guid id && byId.TryGetValue(id, out var page) && used.Add(id))
                {
                    byType.TryGetValue(page.TemplateType, out var pageTemplate);
                    var isMenu = pageTemplate?.Category == TemplateCategory.Menu;

                    IReadOnlyList<ButtonPath> subButtons = isMenu ? ButtonsOf(page, pageTemplate!, byId, byType, used) : [];
                    path.Add(new PathPage(page, pageTemplate, subButtons));

                    nextId = isMenu ? null : ItemOf(page, PathConvention.NextSlotKey)?.TargetModdedTemplateId;
                }

                result.Add(new ButtonPath(menu.Id, slot, buttonItem?.Text ?? string.Empty, path));
            }

            return result;
        }

        private static ModdedTemplateItem? ItemOf(ModdedTemplate page, string slotKey) =>
            page.Items?.FirstOrDefault(i => i.SlotKey == slotKey);
    }
}
