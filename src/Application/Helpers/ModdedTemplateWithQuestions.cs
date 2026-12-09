using Domain.Entities;

namespace Application.Helpers
{
    // Questions are their own aggregate, so they're fetched separately and bundled here.
    public record ModdedTemplateWithQuestions(ModdedTemplate ModdedTemplate, IReadOnlyList<Question> Questions);
}