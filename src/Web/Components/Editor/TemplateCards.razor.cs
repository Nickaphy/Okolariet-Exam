using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Web.Api.Contracts;
using Web.Templates;

namespace Web.Components.Editor
{
    public partial class TemplateCards
    {
        [Parameter, EditorRequired] public IReadOnlyList<Template> Templates { get; set; } = [];

        [Parameter] public string? Selected { get; set; }
        [Parameter] public EventCallback<string?> SelectedChanged { get; set; }

        [Parameter] public Func<Template, IEnumerable<string>>? Notes { get; set; }

        [Parameter] public string Legend { get; set; } = "Vælg skabelon";
        [Parameter] public bool ShowGroupHeadings { get; set; } = true;

        // Kept here (not only read from Selected) so the outline appears the moment a card is clicked.
        private string? current;

        // Last Selected value from the page; follow it when the page changes it.
        private string? lastSelected;

        protected override void OnParametersSet()
        {
            if (Selected == lastSelected) return;
            lastSelected = Selected;
            current = Selected;
        }

        private async Task SelectAsync(string type)
        {
            if (type == current) return;
            current = type;
            await SelectedChanged.InvokeAsync(type);
        }

        private Task OnKeyDownAsync(KeyboardEventArgs e, string type) =>
            e.Key is "Enter" or " " ? SelectAsync(type) : Task.CompletedTask;

        private List<string> NotesOf(Template template) => Notes?.Invoke(template).ToList() ?? [];

        // A template the app can't draw gets an empty page, and TemplateHost says so.
        private static PageContent PreviewOf(Template template) =>
            TemplateRegistry.Find(template.Type)?.Sample() ?? PageContent.Empty(template.Type);
    }
}
