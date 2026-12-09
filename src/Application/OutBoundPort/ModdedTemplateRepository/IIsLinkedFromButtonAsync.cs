namespace Application.OutBoundPort.ModdedTemplateRepository
{
    public interface IIsLinkedFromButtonAsync
    {
        // True if a button on another page leads here (Delete is then blocked with 409).
        Task<bool> IsLinkedFromButtonAsync(Guid moddedTemplateId, CancellationToken ct);
    }
}