using Web.Api.Contracts;

namespace Web.Services.Editor
{
    // How pages after each other are stored: a menu button points (targetModdedTemplateId) at the FIRST page of its path,
    // and every page points at the NEXT through a slot called "next".
    // If this changes, only this file, the loader and ExhibitionEditor need updating.
    public static class PathConvention
    {
        public const string NextSlotKey = "next";
    }

    // A page built from a Menu template is a sub-menu: it has buttons and paths of its own and ends the path it sits in.
    public sealed record PathPage(ModdedTemplate Page, Template? Template, IReadOnlyList<ButtonPath> Buttons)
    {
        public bool IsMenu => Template?.Category == TemplateCategory.Menu;

        // Every page below this one, parents before children (goes through sub-sub-menus). Empty for a normal page.
        public IEnumerable<ModdedTemplate> SubPages() =>
            Buttons.SelectMany(button => button.Pages.SelectMany(page => page.WithSubPages()));

        // This page first, then everything below it: a safe order for deletes.
        public IEnumerable<ModdedTemplate> WithSubPages() => SubPages().Prepend(Page);
    }

    // One button on a menu and the pages it leads through, in order. OwnerId is the menu it sits on.
    public sealed record ButtonPath(Guid OwnerId, SlotDefinition Slot, string Label, IReadOnlyList<PathPage> Pages)
    {
        public Guid? FirstPageId => Pages.Count > 0 ? Pages[0].Page.Id : null;

        // A path ending in a sub-menu can't get more pages: the sub-menu's own buttons lead on.
        public bool EndsInMenu => Pages.Count > 0 && Pages[^1].IsMenu;

        public bool LastIs(string templateType) => Pages.Count > 0 && Pages[^1].Page.TemplateType == templateType;

        // 1-based page numbers using the template (for "Brugt på side 1").
        public IReadOnlyList<int> PositionsOf(string templateType)
        {
            var numbers = new List<int>();
            for (var i = 0; i < Pages.Count; i++)
            {
                if (Pages[i].Page.TemplateType == templateType) numbers.Add(i + 1);
            }
            return numbers;
        }
    }

    public sealed class ExhibitionModel
    {
        public required Project Project { get; init; }

        // ETag of the project from the last GET, needed as If-Match when saving.
        public required string? ETag { get; init; }

        public required IReadOnlyList<Template> Templates { get; init; }
        public required IReadOnlyList<ModdedTemplate> Pages { get; init; }

        public ModdedTemplate? Menu { get; init; }
        public Template? MenuTemplate { get; init; }
        public IReadOnlyList<ButtonPath> Buttons { get; init; } = [];

        // Pages no button leads to (e.g. after a half-failed save), shown so they can be cleaned up.
        public IReadOnlyList<ModdedTemplate> Orphans { get; init; } = [];

        public string DisplayNameOf(string templateType) =>
            TemplateOf(templateType)?.DisplayName ?? templateType;

        public Template? TemplateOf(string templateType) =>
            Templates.FirstOrDefault(t => t.Type == templateType);

        // Every button in the exhibition with a short description of where it is ("Hovedmenu · Knap 2 «Quiz»"), used to pick where a page goes.
        public IEnumerable<(ButtonPath Button, string Where)> AllButtons() => ButtonsBelow(Buttons, "Hovedmenu");

        private static IEnumerable<(ButtonPath, string)> ButtonsBelow(IReadOnlyList<ButtonPath> buttons, string menuName)
        {
            foreach (var button in buttons)
            {
                var label = button.Label.Length > 0 ? $" «{button.Label}»" : "";
                yield return (button, $"{menuName} · {button.Slot.Label}{label}");

                foreach (var page in button.Pages.Where(p => p.IsMenu))
                    foreach (var below in ButtonsBelow(page.Buttons, $"Undermenu «{page.Page.Title}»"))
                        yield return below;
            }
        }

        // Which button's path a page sits in, and its 0-based position. null for the main menu and pages no button leads to.
        public (ButtonPath Button, int Index)? FindSpot(Guid pageId)
        {
            foreach (var (button, _) in AllButtons())
            {
                for (var i = 0; i < button.Pages.Count; i++)
                    if (button.Pages[i].Page.Id == pageId) return (button, i);
            }
            return null;
        }
    }
}