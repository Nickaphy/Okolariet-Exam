namespace Application.OutBoundPort.IModdedTemplateRepository
{
    // Checks that a quiz page belongs to the project the guest is visiting.
    public interface ITemplateBelongsToProjectAsync
    {
        Task<bool> BelongsToProjectAsync(
            Guid moddedTemplateId,
            Guid projectId,
            CancellationToken ct
        );
    }
}