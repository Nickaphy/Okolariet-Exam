using Web.Api.Contracts;

namespace Web.Ports.Items
{
    // Same methods as IItemsApi in Output.cs.
    public interface IItemGateway
    {
        Task<ModdedTemplateItem> SetItem(Guid moddedTemplateId, string slotKey, ModdedTemplateItemInput body, CancellationToken cancellationToken = default);
        Task ClearItem(Guid moddedTemplateId, string slotKey, CancellationToken cancellationToken = default);
    }
}