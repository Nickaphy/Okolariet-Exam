using Web.Api.Contracts;
using Web.Templates.Facts;
using Web.Templates.Menus.MenuTemplates;
using Web.Templates.Quiz;

namespace Web.Templates
{
    // One template the app can draw. Type = the server's template type (TemplateCatalog), must match exactly;
    // Component = the Blazor component; Sample = example content; Quiz = for quizzes, which media questions and answers use
    // (the page editor only offers an image or video where the template shows one).
    // No name here on purpose: the displayed name is the server's DisplayName.
    public sealed record TemplateEntry(string Type, Type Component, Func<PageContent> Sample, QuizMedia? Quiz = null);

    // QuestionMedia = file kind each question can have (null = none); AnswerImages = every answer has a picture.
    public sealed record QuizMedia(AssetKind? QuestionMedia, bool AnswerImages = false);

    // The two pages that can go around a quiz: a start screen and the result. Normal Quiz templates, but without questions.
    public static class QuizParts
    {
        public const string StartType = "quiz-start";
        public const string ResultType = "quiz-result";

        // A quiz that holds questions (the game itself).
        public static bool IsGame(Template template) => template.QuestionRules is not null;

        // True on the pages where a quiz is under way (questions and result): the kiosk has no "Tilbage" there.
        // The start page is excluded so a guest can still change their mind.
        public static bool IsUnderway(string? templateType) =>
            templateType == ResultType || TemplateRegistry.Find(templateType)?.Quiz is not null;
    }

    // Which Blazor component draws which template. Adding one = a Razor component, one line here and one entry in TemplateCatalog
    // with the same type and slot keys. The gallery (Admin → Skabeloner) checks that both lists match.
    // Written by hand instead of reflection so WebAssembly trimming can't remove a template.
    public static class TemplateRegistry
    {
        public static readonly IReadOnlyList<TemplateEntry> All =
        [
            // Main menus
            new("menu-buttons",       typeof(MenuButtons),      MenuButtons.Sample),
            new("menu-split-4",       typeof(MenuSplitFour),    MenuSplitFour.Sample),
            new("menu-three",         typeof(MenuThree),        MenuThree.Sample),
            new("menu-six",           typeof(MenuSix),          MenuSix.Sample),
            new("menu-eight",         typeof(MenuEight),        MenuEight.Sample),

            // Facts
            new("fact-image-text",    typeof(FactImageText),    FactImageText.Sample),
            new("fact-hero",          typeof(FactHero),         FactHero.Sample),
            new("fact-stats",         typeof(FactStats),        FactStats.Sample),
            new("fact-steps",         typeof(FactSteps),        FactSteps.Sample),
            new("fact-two-images",    typeof(FactTwoImages),    FactTwoImages.Sample),
            new("fact-list",          typeof(FactList),         FactList.Sample),
            new("fact-video",         typeof(FactVideo),        FactVideo.Sample),
            new("fact-video-only",    typeof(FactVideoOnly),    FactVideoOnly.Sample),

            // Quizzes (they share the game in Templates/Quiz/QuizRunner)
            new("quiz-classic",       typeof(QuizClassic),      QuizClassic.Sample,      new QuizMedia(AssetKind.Image)),
            new("quiz-factbox",       typeof(QuizFactBox),      QuizFactBox.Sample,      new QuizMedia(null)),
            new("quiz-image-answers", typeof(QuizImageAnswers), QuizImageAnswers.Sample, new QuizMedia(null, AnswerImages: true)),
            new("quiz-video",         typeof(QuizVideo),        QuizVideo.Sample,        new QuizMedia(AssetKind.Video)),
            new("quiz-true-false",    typeof(QuizTrueFalse),    QuizTrueFalse.Sample,    new QuizMedia(AssetKind.Image)),

            // The pages around a quiz; the editor adds them unless staff untick them.
            new(QuizParts.StartType,  typeof(QuizStart),        QuizStart.Sample),
            new(QuizParts.ResultType, typeof(QuizResultPage),   QuizResultPage.Sample),
        ];

        public static TemplateEntry? Find(string? templateType) =>
            All.FirstOrDefault(e => e.Type == templateType);
    }
}
