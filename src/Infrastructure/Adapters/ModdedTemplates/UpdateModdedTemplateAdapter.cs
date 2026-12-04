using Application.OutBoundPort.IModdedTemplateRepository;
using Domain.Entities;
using Infrastructure.Database;

namespace Infrastructure.Adapters.ModdedTemplates
{
    public sealed class UpdateModdedTemplateAdapter(OkolarietDbContext db) : IUpdateModdedTemplateAsync
    {
        // No db.Update(): the page is already tracked. New items already have an Id, so Update() would mark them Modified
        // and EF would UPDATE a row that doesn't exist. Change detection inserts, updates and deletes correctly.
        public Task UpdateModdedTemplateAsync(ModdedTemplate moddedTemplate, CancellationToken ct) =>
            db.SaveChangesAsync(ct);
    }
}