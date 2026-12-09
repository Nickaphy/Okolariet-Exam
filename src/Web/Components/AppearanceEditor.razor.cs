using Microsoft.AspNetCore.Components;
using Web.Api;
using Web.Api.Contracts;
using Web.Templates;
using Web.Theming;

namespace Web.Components
{
    public partial class AppearanceEditor
    {
        [Parameter] public Appearance? Value { get; set; }

        // What applies where this Appearance is empty (the project's look when editing a page). null = the neutral default.
        [Parameter] public Appearance? Inherited { get; set; }

        // The page shown in the preview; without one, the first template's example content is used.
        [Parameter] public PageContent? PreviewPage { get; set; }
        [Parameter] public Template? PreviewDefinition { get; set; }

        [Parameter, EditorRequired] public Func<Appearance?, Task<string?>> Save { get; set; } = default!;
        [Parameter] public EventCallback OnSaved { get; set; }

        // Look is a record, so == compares the four values: "has anything changed?" and "is this preset chosen?" are one comparison each.
        private Look draft = Look.Empty;
        private Look saved = Look.Empty;

        private bool busy;
        private string? error;

        private bool Dirty => draft != saved;

        private bool IsChosen(AppearancePreset preset) => draft == Look.From(preset.Appearance);

        private Appearance Resolved => Theme.Resolve(draft.ToAppearance(), Inherited);

        private PageContent PreviewWithLook =>
            (PreviewPage ?? TemplateRegistry.All[0].Sample()) with { Appearance = Resolved };

        protected override void OnParametersSet()
        {
            // Start over only when a different saved value arrives; Blazor also calls this on unrelated parent re-renders, which must not throw away the draft.
            var incoming = Look.From(Value);
            if (incoming == saved) return;

            saved = incoming;
            draft = incoming;
            error = null;
        }

        private void Apply(AppearancePreset preset) => draft = Look.From(preset.Appearance);

        private void Revert()
        {
            draft = saved;
            error = null;
        }

        private async Task SaveAsync()
        {
            busy = true;
            error = null;
            error = await ApiCall.Try(() => Save(draft.ToAppearance()));
            busy = false;

            if (error is null) await OnSaved.InvokeAsync();
        }

        // The four choices, cleaned up so they compare well: empty → null, colours in upper case.
        private sealed record Look(string? Background, string? Button, string? Text, string? Font)
        {
            public static readonly Look Empty = new(null, null, null, null);

            public static Look From(Appearance? a) => new(
                Colour(a?.BackgroundColor), Colour(a?.ButtonColor), Colour(a?.TextColor), Clean(a?.FontFamily));

            public Appearance? ToAppearance() => this == Empty
                ? null
                : new Appearance { BackgroundColor = Background, ButtonColor = Button, TextColor = Text, FontFamily = Font };

            private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            private static string? Colour(string? value) => Clean(value)?.ToUpperInvariant();
        }
    }
}
