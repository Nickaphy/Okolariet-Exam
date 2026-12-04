using Domain.ValueObjects;
using Domain.Exceptions;

namespace Domain.Entities
{
    public class Question : Aggregateroot
    {
        private readonly List<Answer> answers = new();

        public Guid ModdedTemplateId { get; private set; }
        public string Text { get; private set; } = "";
        public Guid? AssetId { get; private set; }
        public int SortOrder { get; private set; }
        public bool IsActive { get; private set; } = true;
        public IReadOnlyList<Answer> Answers => answers;

        private Question() { }

        public static Question Create(Guid moddedTemplateId, string text, Guid? assetId, int sortOrder)
        {
            Validate(text);
            return new Question { ModdedTemplateId = moddedTemplateId, Text = text, AssetId = assetId, SortOrder = sortOrder };
        }

        public void Update(string text, Guid? assetId, int sortOrder)
        {
            Validate(text);
            Text = text; AssetId = assetId; SortOrder = sortOrder;
        }

        public Answer AddAnswer(string text, bool isCorrect, Guid? assetId, int sortOrder)
        {
            var a = Answer.Create(Id, text, isCorrect, assetId, sortOrder);
            answers.Add(a);
            return a;
        }

        // Makes the active answers exactly "wanted": a known Id is updated, no Id is added, and an active answer that is
        // not listed is soft-deleted (statistics survive). Everything is validated before anything changes.
        public void ReplaceAnswers(IReadOnlyList<AnswerData> wanted)
        {
            foreach (var w in wanted) Answer.Validate(w.Text);

            var ids = wanted.Where(w => w.Id is not null).Select(w => w.Id!.Value).ToList();
            if (ids.Distinct().Count() != ids.Count)
                throw new ValidationException("The same answer is listed twice.");

            var active = answers.Where(a => a.IsActive).ToDictionary(a => a.Id);
            if (ids.Any(id => !active.ContainsKey(id)))
                throw new NotFoundException("An answer in the list does not belong to this question.");

            foreach (var w in wanted)
            {
                if (w.Id is { } id) active[id].Update(w.Text, w.IsCorrect, w.AssetId, w.SortOrder);
                else answers.Add(Answer.Create(Id, w.Text, w.IsCorrect, w.AssetId, w.SortOrder));
            }

            foreach (var unlisted in active.Values.Where(x => !ids.Contains(x.Id)))
                unlisted.Deactivate();
        }

        // Soft delete.
        public void Deactivate() => IsActive = false;

        public bool HasExactlyOneCorrectAnswer() => answers.Count(a => a.IsActive && a.IsCorrect) == 1;

        private static void Validate(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length > 500)
                throw new ValidationException("Question text must be 1-500 characters.");
        }
    }
}