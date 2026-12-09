using Microsoft.AspNetCore.Components;
using Web.Api.Contracts;

namespace Web.Templates.Quiz
{
    // One quiz question as the templates see it (from the published snapshot or the editor data, see PageContent).
    // AssetId = its picture or video.
    public sealed record QuizQuestion(Guid Id, string Text, Guid? AssetId, IReadOnlyList<QuizAnswer> Answers);

    // One answer option. IsCorrect is only known in the editor and gallery examples; in the kiosk it is always null:
    // the server says it after the guest has answered.
    public sealed record QuizAnswer(Guid Id, string Text, Guid? AssetId, bool? IsCorrect);

    // What the parts of a question screen (QuizQuestionText, QuizMedia, AnswerTiles) need right now.
    // QuizRunner makes a new one on every change and passes it down as a cascading value.
    public sealed record QuizTurn(
        QuizQuestion Question,
        int Number,                   // 1-based: "Spørgsmål 3 / 10"
        int Total,
        Guid? ChosenId,               // the answer the guest tapped (null = not answered yet)
        Guid? CorrectId,              // the right answer, once known
        bool Locked,                  // true = tapping does nothing (answered, sending or a preview)
        EventCallback<Guid> Choose)   // tells QuizRunner which answer was tapped
    {
        public bool Answered => CorrectId is not null;
    }

    // Answers differ by position (▲ ● ■ ◆), not just colour, so colour-blind guests can tell them apart.
    public static class AnswerShapes
    {
        private static readonly string[] Shapes = ["▲", "●", "■", "◆"];

        public static string Of(int index) => Shapes[index % Shapes.Length];
    }

    // The guest's highscore name: two approved words and a number (0-99). See NicknamePicker.
    public sealed record NicknameChoice(NicknameWord First, NicknameWord Second, int Number);
}
