namespace Web.Components
{
    // A message at the top of a page, shown by NoticeBar. Kind is "success", "error" or "info" (colour and icon).
    // Pages keep one field: private Notice? notice.
    public sealed record Notice(string Kind, string Text)
    {
        public static Notice Success(string text) => new("success", text);
        public static Notice Error(string text) => new("error", text);
        public static Notice Info(string text) => new("info", text);
    }

    // Where a page is with fetching its data: "Henter…", an error with "Prøv igen", or the content.
    public enum LoadState { Loading, Loaded, Failed }
}
