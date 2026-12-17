using Microsoft.Playwright;
namespace Rpa.Framework.Browser;
public static class BrowserContexts
{
    // A fresh context per transaction; deny non-approved HTTP origins and downloads.
    public static async Task<IBrowserContext> CreateAsync(IBrowser browser, Uri origin, int timeoutMs)
    {
        if (origin.Scheme is not ("http" or "https") || origin.UserInfo.Length != 0)
            throw new ArgumentException("Invalid browser origin");
        var authority = origin.GetLeftPart(UriPartial.Authority);
        var context = await browser.NewContextAsync(new()
        {
            AcceptDownloads = false, ServiceWorkers = ServiceWorkerPolicy.Block
        });
        try
        {
            context.SetDefaultTimeout(timeoutMs);
            context.SetDefaultNavigationTimeout(timeoutMs);
            await context.RouteAsync("**/*", route =>
            {
                var allowed = Uri.TryCreate(route.Request.Url, UriKind.Absolute, out var url)
                    && string.Equals(url.GetLeftPart(UriPartial.Authority), authority, StringComparison.OrdinalIgnoreCase);
                return allowed ? route.ContinueAsync() : route.AbortAsync();
            });
            return context;
        }
        catch { await context.DisposeAsync(); throw; }
    }
}
