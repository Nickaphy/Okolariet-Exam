using Application.ErrorMessages;
using Application.OutBoundPort.VersionRepository;
using Domain.Enums;
using Domain.ValueObjects;
using FluentResults;
using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Adapters.Versions
{
    // Builds the project as it looks now; used by Publish (saved) and the draft preview (not saved).
    // Answers are included without IsCorrect, so the kiosk can't reveal the right answer; the correct answers are returned apart.
    public sealed class BuildSnapshotAdapter(OkolarietDbContext db) : IBuildSnapshotAsync
    {
        public async Task<Result<BuiltSnapshot>> BuildAsync(Guid projectId, CancellationToken ct)
        {
            var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == projectId, ct);
            if (project is null)
                return Result.Fail<BuiltSnapshot>(new NotFoundError("Project not found."));

            if (project.MainModdedTemplateId is not Guid startScreenId)
                return Result.Fail<BuiltSnapshot>(new BusinessRuleError("Choose a start screen before previewing or publishing."));

            var screens = await db.ModdedTemplates
                .AsNoTracking()
                .Include(m => m.Items)
                .Where(m => m.ProjectId == projectId)
                .OrderBy(m => m.SortOrder)
                .ToListAsync(ct);

            if (!screens.Any(s => s.Id == startScreenId))
                return Result.Fail<BuiltSnapshot>(new BusinessRuleError("The start screen does not belong to this project."));

            // Soft-deleted questions are excluded.
            var screenIds = screens.Select(s => s.Id).ToList();
            var questions = await db.Questions
                .AsNoTracking()
                .Include(q => q.Answers)
                .Where(q => q.IsActive && screenIds.Contains(q.ModdedTemplateId))
                .OrderBy(q => q.SortOrder)
                .ToListAsync(ct);

            var invalid = questions.FirstOrDefault(q => !q.HasExactlyOneCorrectAnswer());
            if (invalid is not null)
                return Result.Fail<BuiltSnapshot>(new BusinessRuleError($"The question '{invalid.Text}' must have exactly one correct answer."));

            var assetIds = screens.SelectMany(s => s.Items).Select(i => i.AssetId)
                .Concat(questions.Select(q => q.AssetId))
                .Concat(questions.SelectMany(q => q.Answers).Select(a => a.AssetId))
                .OfType<Guid>()
                .Distinct()
                .ToList();

            var assetKinds = await db.Assets
                .AsNoTracking()
                .Where(a => assetIds.Contains(a.Id))
                .ToDictionaryAsync(a => a.Id, a => a.Kind, ct);

            AssetKind? KindOf(Guid? assetId)
            {
                if (assetId is null) return null;
                if (assetKinds.TryGetValue(assetId.Value, out var kind)) return kind;
                return null;
            }

            var screenSnapshots = screens.Select(s => new ModdedTemplateSnapshot(
                s.Id,
                s.TemplateType,
                s.Title,
                s.Appearance,
                s.Items
                    .OrderBy(i => i.SlotKey)
                    .Select(i => new ItemSnapshot(i.SlotKey, i.Text, i.AssetId, KindOf(i.AssetId), i.TargetModdedTemplateId))
                    .ToList(),
                questions
                    .Where(q => q.ModdedTemplateId == s.Id)
                    .Select(q => new QuestionSnapshot(
                        q.Id,
                        q.Text,
                        q.AssetId,
                        KindOf(q.AssetId),
                        q.Answers
                            .Where(a => a.IsActive)
                            .OrderBy(a => a.SortOrder)
                            .Select(a => new AnswerSnapshot(a.Id, a.Text, a.AssetId, KindOf(a.AssetId), a.SortOrder))
                            .ToList()))
                    .ToList(),
                s.IdleSeconds))
                .ToList();

            var correctAnswers = questions.ToDictionary(q => q.Id, q => q.Answers.Single(a => a.IsActive && a.IsCorrect).Id);

            return Result.Ok(new BuiltSnapshot(new VersionSnapshot(project.Appearance, startScreenId, screenSnapshots), correctAnswers));
        }
    }
}
