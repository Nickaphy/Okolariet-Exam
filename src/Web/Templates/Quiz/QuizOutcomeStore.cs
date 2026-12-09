namespace Web.Templates.Quiz
{
    // How a guest's quiz went, handed from the quiz page to the result page after it. QuizPageId = the quiz page
    // (the highscore is saved against it, "Spil igen" goes back to it); SessionId = the guest's server session (null in demo mode).
    public sealed record QuizOutcome(Guid QuizPageId, IReadOnlyList<AnsweredQuestion> History, Guid? SessionId, bool Demo);

    // The last finished quiz in this browser window: QuizRunner puts its outcome here and QuizResultPage reads it.
    // Kiosk pages are separate components and only share what a service like this passes along.
    // Scoped = one per browser window in Blazor WebAssembly.
    public sealed class QuizOutcomeStore
    {
        public QuizOutcome? Last { get; private set; }

        public void Set(QuizOutcome outcome) => Last = outcome;

        // After the result page saved a highscore: the same game must not be saved twice.
        public void Clear() => Last = null;
    }
}
