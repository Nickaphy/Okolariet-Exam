using Api.Responses.QuestionResponses;
using Domain.Entities;

namespace Api.Responses.ModdedTemplateResponses
{
    // Questions is null unless fetched (only GET does that).
    public record ModdedTemplateResponse(
        Guid Id,
        Guid ProjectId,
        string TemplateType,
        string Title,
        AppearanceResponse Appearance,
        int SortOrder,
        int IdleSeconds,
        IReadOnlyList<ModdedTemplateItemResponse> Items,
        IReadOnlyList<QuestionResponse>? Questions)
    {
        public static ModdedTemplateResponse From(ModdedTemplate m, IReadOnlyList<Question>? questions = null) => new(
            m.Id,
            m.ProjectId,
            m.TemplateType,
            m.Title,
            AppearanceResponse.From(m.Appearance),
            m.SortOrder,
            m.IdleSeconds,
            m.Items.Select(ModdedTemplateItemResponse.From).ToList(),
            questions?.Select(QuestionResponse.From).ToList());
    }
}