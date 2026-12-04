using Microsoft.AspNetCore.Components;

namespace Web.Templates.Slots
{
    // What every slot component has in common; each starts with @inherits SlotBase.
    public abstract class SlotBase : ComponentBase
    {
        // The page being drawn, handed down by TemplateHost (cascading).
        [CascadingParameter] public TemplateScope Scope { get; set; } = default!;

        // Which slot this is, e.g. "title" or "button1"; must match a slot key in TemplateCatalog.
        [Parameter, EditorRequired] public string Key { get; set; } = string.Empty;

        [Parameter] public string? Class { get; set; }

        protected SlotContent? Content => Scope.Slot(Key);
    }
}
