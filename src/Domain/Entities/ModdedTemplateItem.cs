using Domain.ValueObjects;

namespace Domain.Entities
{
    // The content of one slot. Only exists inside its ModdedTemplate.
    public class ModdedTemplateItem : Entity
    {
        public Guid ModdedTemplateId { get; private set; }
        public string SlotKey { get; private set; } = "";
        public string? Text { get; private set; }
        public Guid? AssetId { get; private set; }
        public Guid? TargetModdedTemplateId { get; private set; }

        private ModdedTemplateItem() { }

        internal static ModdedTemplateItem Create(Guid moddedTemplateId, string slotKey, string? text, Guid? assetId, Guid? targetModdedTemplateId)
            => new()
            {
                ModdedTemplateId = moddedTemplateId,
                SlotKey = slotKey,
                Text = text,
                AssetId = assetId,
                TargetModdedTemplateId = targetModdedTemplateId
            };

        internal void Update(string? text, Guid? assetId, Guid? targetModdedTemplateId)
        {
            Text = text;
            AssetId = assetId;
            TargetModdedTemplateId = targetModdedTemplateId;
        }
    }
}