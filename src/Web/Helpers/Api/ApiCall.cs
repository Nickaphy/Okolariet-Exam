using System.Net;
using Web.Exceptions;
using Web.Ports.Helpers;

namespace Web.Api;

// How pages and services call a gateway: every call ends in a result or a Danish error message (ApiErrors), so pages never write try/catch.
// Gateways throw GatewayException (API error status) or HttpRequestException (no connection); these are caught here.
// Anything else is a real bug and is allowed to crash.
public static class ApiCall
{
    // null = it worked, otherwise the message. ignoreNotFound: a 404 counts as success (someone already deleted it).
    public static async Task<string?> Run(Func<Task> call, bool ignoreNotFound = false,
        params (HttpStatusCode Status, string Message)[] overrides)
    {
        try
        {
            await call();
            return null;
        }
        catch (GatewayException e) when (ignoreNotFound && e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (Exception e) when (e is GatewayException or HttpRequestException)
        {
            return ApiErrors.For(e, overrides);
        }
    }

    // Exactly one of the two is set.
    public static async Task<(T? Value, string? Error)> Get<T>(Func<Task<T>> call,
        params (HttpStatusCode Status, string Message)[] overrides) where T : class
    {
        try
        {
            return (await call(), null);
        }
        catch (Exception e) when (e is GatewayException or HttpRequestException)
        {
            return (null, ApiErrors.For(e, overrides));
        }
    }

    // Every item of a paged list (the API gives at most 100 per page).
    public static async Task<(List<T> Items, string? Error)> GetAll<T>(Func<int, Task<PagedResult<T>>> fetchPage)
    {
        const int maxPages = 50;   // guard so a wrong answer can never loop forever (5000 items)

        var all = new List<T>();
        for (var page = 1; page <= maxPages; page++)
        {
            var (result, error) = await Get(() => fetchPage(page));
            if (error is not null) return (new List<T>(), error);

            all.AddRange(result!.Items);

            // Stop when everything is here or the page wasn't full. The second check matters with the Prism mock,
            // which returns the same example on every page.
            if (all.Count >= result.TotalCount || result.Items.Count < result.PageSize) break;
        }
        return (all, null);
    }

    // For work that already returns null/message: also turns a gateway exception inside it into a message.
    // Used by the dialogs, ExhibitionEditor and AppearanceEditor.
    public static async Task<string?> Try(Func<Task<string?>> work)
    {
        try
        {
            return await work();
        }
        catch (Exception e) when (e is GatewayException or HttpRequestException)
        {
            return ApiErrors.For(e);
        }
    }
}
