namespace Web.Templates.Quiz
{
    // Example quizzes for the gallery and the picker, with the right answers included so the gallery can play
    // the whole quiz in demo mode (see QuizRunner.Demo).
    public static class QuizSamples
    {
        public static PageContent Page(string templateType, IReadOnlyList<QuizQuestion> questions) =>
            PageContent.Sample(templateType,
                ("title", "Sortér dit affald"),
                ("intro", "Ved du, hvor tingene skal hen? Svar på spørgsmålene og få point."),
                ("factTitle", "Vidste du?"),
                ("factText", "En plastflaske kan ligge 450 år i naturen, før den er væk. Når du sorterer den, kan den blive til en ny flaske."))
            with { Questions = questions };

        // Four answers per question; the text marked with * is the right one.
        public static readonly IReadOnlyList<QuizQuestion> FourAnswers =
        [
            Question("Hvor skal et tomt syltetøjsglas hen?", "Glas*", "Metal", "Restaffald", "Papir"),
            Question("Hvor lang tid tager det for en plastflaske at forsvinde i naturen?", "1 år", "10 år", "100 år", "450 år*"),
            Question("Hvad kan en gammel avis blive til?", "Nyt papir*", "Glas", "Metal", "Ingenting"),
        ];

        public static readonly IReadOnlyList<QuizQuestion> TrueFalse =
        [
            Question("En mælkekarton skal i papir.", "Sandt", "Falsk*"),
            Question("Batterier må ikke komme i skraldespanden.", "Sandt*", "Falsk"),
            Question("Madrester kan blive til biogas.", "Sandt*", "Falsk"),
        ];

        private static QuizQuestion Question(string text, params string[] answers) => new(
            Guid.NewGuid(), text, null,
            answers.Select(a => new QuizAnswer(Guid.NewGuid(), a.TrimEnd('*'), null, IsCorrect: a.EndsWith('*'))).ToList());
    }
}
