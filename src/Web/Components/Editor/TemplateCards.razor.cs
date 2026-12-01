using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Web.Api.Contracts;
using Web.Templates;

namespace Web.Components.Editor
{
    public partial class TemplateCards
    {
        [Parameter, EditorRequired] public IReadOnlyList<Template> Templates { get; set; } = [];

        // The chosen template type. Use @bind-Selected.
        [Parameter] public string? Selected { get; set; }
        [Parameter] public EventCallback<string?> SelectedChanged { get; set; }

        // Chips for a card, e.g. "Brugt på side 1". Optional.
        [Parameter] public Func<Template, IEnumerable<string>>? Notes { get; set; }

        [Parameter] public string Legend { get; set; } = "Vælg skabelon";
        [Parameter] public bool ShowGroupHeadings { get; set; } = true;

        // The card drawn as chosen. Kept here (not only read from Selected), so the outline appears the moment a card
        // is clicked: this component re-renders after its own click, whatever the page around it does.
        private string? current;

        // The last Selected value the page handed in. When the page changes it (e.g. pre-selects a card), follow it.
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
            current = type;                          // show it straight away
            await SelectedChanged.InvokeAsync(type); // and tell the page
        }

        // Enter or Space on a focused card chooses it, like a radio button.
        private Task OnKeyDownAsync(KeyboardEventArgs e, string type) =>
            e.Key is "Enter" or " " ? SelectAsync(type) : Task.CompletedTask;

        private List<string> NotesOf(Template template) => Notes?.Invoke(template).ToList() ?? [];

        // The example content of the template. A template the app can't draw yet gets an empty page,
        // and TemplateHost then says it can't be shown.
        private static PageContent PreviewOf(Template template) =>
            TemplateRegistry.Find(template.Type)?.Sample() ?? PageContent.Empty(template.Type);
    }
}
