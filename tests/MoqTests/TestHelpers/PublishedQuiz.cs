using Domain.Entities;
using Domain.ValueObjects;

namespace MoqTests.TestHelpers
{
    // A published version with one quiz page holding the given questions (active answers only, correct answers in the key).
    internal static class PublishedQuiz
    {
        public static PublishedVersion Of(Guid projectId, Guid quizId, int versionNumber, params Question[] questions)
        {
            var page = new ModdedTemplateSnapshot(quizId, "quiz-classic", "Quiz", null, [],
                questions.Select(q => new QuestionSnapshot(q.Id, q.Text, null, null,
                    q.Answers.Where(a => a.IsActive).Select(a => new AnswerSnapshot(a.Id, a.Text, null, null, a.SortOrder)).ToList()))
                .ToList());
            var correct = questions.ToDictionary(q => q.Id, q => q.Answers.Single(a => a.IsActive && a.IsCorrect).Id);
            return PublishedVersion.Create(projectId, versionNumber, MockTime.Now, new VersionSnapshot(Appearance.Empty, quizId, [page]), correct);
        }
    }
}
