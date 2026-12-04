using Web.Services.Editor;

namespace Web.Templates
{
    public sealed record PathPosition(int Index, int Total);

    // Where the kiosk's current page sits in its path, for "Side 2 / 5" and the dots. Pages store only the page AFTER them
    // (the "next" slot, see PathConvention), so we count backwards (who points at this page) and forwards (this page's next).
    // A page alone has no position.
    public static class PathProgress
    {
        public static PathPosition? Of(PageContent current, IReadOnlyDictionary<Guid, PageContent> pages)
        {
            // Turn the "next" links around: which page comes BEFORE each page.
            var previousOf = new Dictionary<Guid, Guid>();
            foreach (var page in pages.Values)
            {
                if (NextOf(page) is Guid next && pages.ContainsKey(next))
                    previousOf.TryAdd(next, page.Id);
            }

            // Stops us counting forever if the links ever form a loop.
            var seen = new HashSet<Guid> { current.Id };

            var before = 0;
            var id = current.Id;
            while (previousOf.TryGetValue(id, out var earlier) && seen.Add(earlier))
            {
                before++;
                id = earlier;
            }

            var after = 0;
            var at = current;
            while (NextOf(at) is Guid next && pages.TryGetValue(next, out var following) && seen.Add(next))
            {
                after++;
                at = following;
            }

            if (before + after == 0) return null;
            return new PathPosition(before + 1, before + after + 1);
        }

        private static Guid? NextOf(PageContent page) =>
            page.Slots.GetValueOrDefault(PathConvention.NextSlotKey)?.TargetId;
    }
}
