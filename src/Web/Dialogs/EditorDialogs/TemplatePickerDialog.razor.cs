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

        // Small chips on a card ("Brugt på side 1"). They only inform.
        [Parameter] public Func<Template, IEnumerable<string>>? Notes { get; set; }

        // A warning shown above the cards, e.g. what is lost when a quiz changes template. Optional.
        [Parameter] public string? Warning { get; set; }

        [Parameter] public string SubmitText { get; set; } = "Tilføj side →";
        [Parameter] public string BusyText { get; set; } = "Tilføjer…";

        // Offer to add a quiz's start and result pages too (only for "add page", not for "change template").
        [Parameter] public bool OfferQuizParts { get; set; }

        // Gets the choice (the template type, and for a quiz which extra pages to add).
        // Returns null on success, or a message to show.
        [Parameter, EditorRequired] public Func<TemplateChoice, Task<string?>> Submit { get; set; } = default!;

        // Called after a successful submit, with the chosen template type.
        [Parameter] public EventCallback<string> OnDone { get; set; }
        [Parameter] public EventCallback OnCancel { get; set; }

        private string? selected;
        private bool busy;
        private string? error;

        // Both ticked by default: a quiz normally has a start screen and a result page.
        private bool addStart = true;
        private bool addResult = true;

        // The quiz options only show when a quiz with questions is chosen.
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
            error = await ApiCall.Try(() => Submit(choice));   // null = it worked
            busy = false;

            if (error is null) await OnDone.InvokeAsync(type);
        }
    }
}