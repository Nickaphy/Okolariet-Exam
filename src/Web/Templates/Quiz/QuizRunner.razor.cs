using Microsoft.AspNetCore.Components;
using Web.Api;
using Web.Ports.Sessions;
using Web.Services.Editor;

namespace Web.Templates.Quiz
{
    public sealed record AnsweredQuestion(QuizQuestion Question, Guid ChosenId, Guid CorrectId)
    {
        public bool IsCorrect => ChosenId == CorrectId;
    }

    public partial class QuizRunner
    {
        private enum Phase { Question, Finished }

        // Points are only for fun on screen; the saved highscore is the server's own count of right answers.
        public const int PointsPerAnswer = 10;

        [CascadingParameter] public TemplateScope Scope { get; set; } = default!;

        [Parameter, EditorRequired] public RenderFragment ChildContent { get; set; } = default!;

        [Inject] private ISessionGateway SessionGateway { get; set; } = default!;
        [Inject] private QuizOutcomeStore Outcomes { get; set; } = default!;

        private Phase phase = Phase.Question;
        private int index;
        private Guid? chosenId;
        private Guid? correctId;
        private bool lastWasCorrect;
        private bool busy;
        private string? error;
        private Guid? sessionId;
        private readonly List<AnsweredQuestion> history = [];

        private IReadOnlyList<QuizQuestion> Questions => Scope.Page.Questions;
        private QuizQuestion Current => Questions[index];
        private bool IsLastQuestion => index == Questions.Count - 1;
        private int Correct => history.Count(h => h.IsCorrect);
        private int Points => Correct * PointsPerAnswer;

        // The page after the quiz (normally the result page), from the hidden "next" slot.
        private Guid? NextPageId => Scope.Slot(PathConvention.NextSlotKey)?.TargetId;

        // Demo: the right answers are in the data (editor, gallery), so we judge ourselves and save nothing.
        // Live: the kiosk, where the server judges every answer and keeps the session.
        private bool Demo => Questions.Any(q => q.Answers.Any(a => a.IsCorrect is not null));

        // Text on the button after an answer: always "Næste spørgsmål" within the quiz. After the last question it depends on the next page
        // (kiosk only): result page or none → "Se dit resultat"; another quiz → "Næste spørgsmål"; any other page → "Videre".
        private string NextButtonText
        {
            get
            {
                if (!IsLastQuestion) return "Næste spørgsmål →";
                if (NextPageId is not Guid next) return "Se dit resultat →";

                var nextType = Scope.TemplateTypeOf(next);
                if (nextType is null || nextType == QuizParts.ResultType) return "Se dit resultat →";
                if (TemplateRegistry.Find(nextType)?.Quiz is not null) return "Næste spørgsmål →";
                return "Videre →";
            }
        }

        private string CorrectAnswerText => Current.Answers.FirstOrDefault(a => a.Id == correctId)?.Text ?? "";

        // A new one each render, so the parts always see the latest state.
        private QuizTurn Turn => new(
            Current, index + 1, Questions.Count, chosenId, correctId,
            Locked: Scope.Preview || busy || correctId is not null,
            Choose: EventCallback.Factory.Create<Guid>(this, ChooseAsync));

        protected override void OnParametersSet()
        {
            // In a preview nothing can be tapped; it shows the question the page asks for (PageContent.PreviewQuestion).
            if (!Scope.Preview || Questions.Count == 0) return;

            phase = Phase.Question;
            index = Math.Clamp(Scope.Page.PreviewQuestion, 0, Questions.Count - 1);
        }

        private async Task ChooseAsync(Guid answerId)
        {
            if (chosenId is not null || busy || Scope.Preview) return;

            chosenId = answerId;
            error = null;

            if (Demo)
            {
                correctId = Current.Answers.FirstOrDefault(a => a.IsCorrect == true)?.Id ?? answerId;
            }
            else
            {
                busy = true;
                var (result, resultError) = await SubmitLiveAsync(answerId);
                busy = false;
                if (resultError is not null)
                {
                    error = resultError + " Tryk på et svar igen.";
                    chosenId = null;   // let the guest try again
                    return;
                }
                correctId = result;
            }

            lastWasCorrect = answerId == correctId;
            history.Add(new AnsweredQuestion(Current, answerId, correctId!.Value));
        }

        // Live mode: the session is created with the first answer, so a guest who only looks at the quiz leaves no empty session behind.
        private async Task<(Guid? CorrectId, string? Error)> SubmitLiveAsync(Guid answerId)
        {
            if (sessionId is null)
            {
                if (Scope.ProjectId is not Guid projectId)
                    return (null, "Quizzen kan kun spilles på skærmen i udstillingen.");

                var (session, sessionError) = await ApiCall.Get(() => SessionGateway.CreateSession(projectId, Scope.VersionNumber));
                if (sessionError is not null) return (null, sessionError);
                sessionId = session!.Id;
            }

            var (result, resultError) = await ApiCall.Get(() => SessionGateway.SubmitResult(sessionId.Value, Current.Id, answerId));
            return (result?.CorrectAnswerId, resultError);
        }

        private async Task NextAsync()
        {
            if (!IsLastQuestion)
            {
                index++;
                ResetQuestion();
                return;
            }

            // Done: the outcome is handed to the page after the quiz (QuizResultPage) ...
            Outcomes.Set(new QuizOutcome(Scope.Page.Id, history.ToList(), sessionId, Demo));

            // ... and the guest is sent there. Without a next page (or in a preview) a short card ends the quiz.
            if (NextPageId is Guid next && !Scope.Preview)
            {
                await Scope.Navigate.InvokeAsync(next);
                return;
            }
            phase = Phase.Finished;
        }

        private void Restart()
        {
            sessionId = null;
            history.Clear();
            index = 0;
            ResetQuestion();
            phase = Phase.Question;
        }

        private void ResetQuestion()
        {
            chosenId = null;
            correctId = null;
            error = null;
        }
    }
}
