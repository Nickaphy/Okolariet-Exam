namespace Application.OutBoundPort.ModdedTemplateRepository
{
    public interface ITemplateSupportsQuestionsAsync
    {
        Task<bool> SupportsQuestionsAsync(Guid moddedTemplateId, CancellationToken ct);
    }
}