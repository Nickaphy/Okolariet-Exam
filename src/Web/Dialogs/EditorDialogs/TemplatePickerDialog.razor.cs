using Microsoft.AspNetCore.Components;
using Web.Api;
using Web.Api.Contracts;
using Web.Services.Editor;
using Web.Templates;

namespace Web.Dialogs.EditorDialogs
{
    public partial class TemplatePickerDialog
    {
        [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;
        [Parameter, EditorRequired] public IReadOnlyList<Template> Templates { get; set; } = [];

        [Parameter] public Func<Template, IEnumerable<string>>? Notes { get; set; }

        [Parameter] public string? Warning { get; set; }

        [Parameter] public string SubmitText { get; set; } = "Tilføj side →";
        [Parameter] public string BusyText { get; set; } = "Tilføjer…";

        [Parameter] public bool OfferQuizParts { get; set; }

        [Parameter, EditorRequired] public Func<TemplateChoice, Task<string?>> Submit { get; set; } = default!;

        [Parameter] public EventCallback<string> OnDone { get; set; }
        [Parameter] public EventCallback OnCancel { get; set; }

        private string? selected;
        private bool busy;
        private string? error;

        // Both ticked by default: a quiz normally has a start and a result page.
        private bool addStart = true;
        private bool addResult = true;

        private bool ShowQuizParts
        {
            get
            {
                var chosen = Templates.FirstOrDefault(t => t.Type == selected);
                return OfferQuizParts && chosen is not null && QuizParts.IsGame(chosen);
            }
        }

        private bool HasTemplate(string type) => Templates.Any(t => t.Type == type);

        private bool CanSubmit => !busy && selected is not null;

        private void Select(string? type) => selected = type;

        private Task CancelAsync() => busy ? Task.CompletedTask : OnCancel.InvokeAsync();

        private async Task SubmitAsync()
        {
            if (!CanSubmit) return;

            var type = selected!;
            var choice = new TemplateChoice(type,
                AddQuizStart: ShowQuizParts && addStart && HasTemplate(QuizParts.StartType),
                AddQuizResult: ShowQuizParts && addResult && HasTemplate(QuizParts.ResultType));

            busy = true;
            error = null;
            error = await ApiCall.Try(() => Submit(choice));
            busy = false;

            if (error is null) await OnDone.InvokeAsync(type);
        }
    }
}