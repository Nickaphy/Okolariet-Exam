namespace Web.Templates.Quiz
{
    // How a guest's quiz went: handed from the quiz page to the result page that follows it.
    //   QuizPageId = the quiz page (the highscore is saved against it, and "Spil igen" goes back to it);
    //   SessionId  = the guest's session on the server (null in demo mode, where nothing is saved).
    public sealed record QuizOutcome(Guid QuizPageId, IReadOnlyList<AnsweredQuestion> History, Guid? SessionId, bool Demo);

    // The last finished quiz in this browser window. The quiz page (QuizRunner) puts its outcome here when the
    // guest finishes, and the "Quiz – resultat og highscore" page (QuizResultPage) reads it.
    //
    // Pages in the kiosk are separate components and only share what is passed through a service like this one.
    // Registered as scoped in Program.cs, which in Blazor WebAssembly means one per browser window.
    public sealed class QuizOutcomeStore
    {
        public QuizOutcome? Last { get; private set; }

        public void Set(QuizOutcome outcome) => Last = outcome;

        // After the result page has saved a highscore: the same game must not be saved twice.
        public void Clear() => Last = null;
    }
}
