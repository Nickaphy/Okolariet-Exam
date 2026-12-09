using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Web.Api;
using Web.Api.Contracts;
using Web.Services.Editor;
using Web.Templates;
using Web.Theming;

namespace Web.Pages.Kiosk
{
    public partial class KioskStart : IAsyncDisposable
    {
        [Parameter] public Guid ProjectId { get; set; }

        private PublishedVersion? version;

        // Every page of the published version by id, so a button's target can be looked up directly.
        private Dictionary<Guid, PageContent> pages = new();

        private PageContent? current;

        // Pages visited before this one, newest on top; "Tilbage" pops one.
        private readonly Stack<Guid> history = new();

        private string? errorMessage;
        private bool isFullscreen;

        // The inactivity timer (see watchIdle in wwwroot/js/oekolariet.js). idleFor is the page it was last set for,
        // so it is only set again when the page changes.
        private DotNetObjectReference<KioskStart>? self;
        private Guid? idleFor;

        private Guid? NextId
        {
            get
            {
                var next = current?.Slots.GetValueOrDefault(PathConvention.NextSlotKey)?.TargetId;
                if (next is null || !pages.ContainsKey(next.Value)) return null;
                return next;
            }
        }

        // "Tilbage" is not offered while a quiz is being played (questions and result), see QuizParts.IsUnderway.
        private bool CanGoBack => !QuizParts.IsUnderway(current?.TemplateType);

        private PathPosition? Progress => current is null ? null : PathProgress.Of(current, pages);

        // The page's colours on the whole window too, so the bars around the 16:9 screen and the nav buttons match.
        private string KioskStyle => current is null ? string.Empty : Theme.Style(current.Appearance, version?.Appearance);

        private PageContent? MainMenu => version is null ? null : pages.GetValueOrDefault(version.MainModdedTemplateId);

        protected override async Task OnParametersSetAsync()
        {
            var (latest, error) = await ApiCall.Get(() => VersionGateway.GetLatestVersion(ProjectId),
                (HttpStatusCode.NotFound, "Udstillingen er ikke udgivet endnu."));
            if (error is not null)
            {
                errorMessage = error;
                return;
            }

            version = latest!;
            pages = (version.ModdedTemplates ?? []).Select(p => PageContent.From(p)).ToDictionary(p => p.Id);
            history.Clear();

            current = MainMenu ?? pages.Values.FirstOrDefault();
            if (current is null) errorMessage = "Udstillingen har ingen sider.";
        }

        private void GoTo(Guid id)
        {
            if (current is null || !pages.TryGetValue(id, out var target)) return;
            history.Push(current.Id);
            current = target;
        }

        private void Back()
        {
            if (history.Count > 0 && pages.TryGetValue(history.Pop(), out var previous))
                current = previous;
        }

        private void Home()
        {
            history.Clear();
            current = MainMenu ?? current;
        }

        // Switches off right-click, dragging, selecting and the developer-tools keys (wwwroot/js).
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender) await JS.InvokeVoidAsync("oekolariet.lockKiosk");
            await UpdateIdleTimerAsync();
        }

        // Each page says how long it may be left alone (PageContent.IdleSeconds). The main menu is where the kiosk returns to, so it never has a timer.
        private async Task UpdateIdleTimerAsync()
        {
            if (current is null || idleFor == current.Id) return;
            idleFor = current.Id;

            var seconds = current.Id == MainMenu?.Id ? 0 : current.IdleSeconds;
            self ??= DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("oekolariet.watchIdle", self, seconds);
        }

        // Called by the browser timer when nobody has touched the screen long enough.
        [JSInvokable]
        public async Task OnIdle()
        {
            Home();
            await InvokeAsync(StateHasChanged);
        }

        public async ValueTask DisposeAsync()
        {
            self?.Dispose();
            try
            {
                await JS.InvokeVoidAsync("oekolariet.stopIdle");
            }
            catch (JSDisconnectedException)
            {
                // The browser is already gone: nothing to stop.
            }
        }

        private async Task EnterFullscreenAsync()
        {
            // Must run from a tap (browsers only allow full screen after a user action).
            // If the browser refuses, the overlay is hidden anyway so the kiosk stays usable.
            await JS.InvokeAsync<bool>("oekolariet.enterFullscreen");
            isFullscreen = true;
        }
    }
}
