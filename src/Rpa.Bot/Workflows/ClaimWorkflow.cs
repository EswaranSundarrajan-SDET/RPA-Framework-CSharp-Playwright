using Microsoft.Playwright;
using Rpa.Bot.Core;
using Rpa.Bot.Pages;
namespace Rpa.Bot.Workflows;
public sealed class ClaimWorkflow(IBrowser browser, Settings settings, Journal journal)
{
    public async Task<Outcome> RunAsync(Claim claim, CancellationToken ct)
    {
        var intent = false;
        try
        {
            var previous = journal.Read(claim);
            if (previous is not null && previous.Fingerprint != claim.Fingerprint())
                return new(claim.Reference, "Review", "Reference reused with different input");
            intent = previous is not null;
            await using var context = await browser.NewContextAsync();
            context.SetDefaultTimeout(settings.TimeoutMs);
            context.SetDefaultNavigationTimeout(settings.TimeoutMs);
            // Restrict browser requests to the configured local demo origin.
            await context.RouteAsync("**/*", route => {
                var allowed = Uri.TryCreate(route.Request.Url, UriKind.Absolute, out var url) &&
                    url.GetLeftPart(UriPartial.Authority) == settings.BaseUrl.GetLeftPart(UriPartial.Authority);
                return allowed ? route.ContinueAsync() : route.AbortAsync();
            });
            var page = await context.NewPageAsync();
            var portal = new ClaimsPage(page, settings);
            var found = await Retry.ReadAsync(() => portal.LookupAsync(claim), ct);
            if (found == "Match") { journal.Write(claim, "Complete"); return new(claim.Reference, "AlreadyRegistered", "Verified existing record"); }
            if (found == "Conflict" || previous is not null)
                return new(claim.Reference, "Review", "Conflict or previous intent requires reconciliation");
            await portal.FillAsync(claim);
            ct.ThrowIfCancellationRequested();
            journal.Write(claim, "Pending");
            intent = true;
            await portal.SubmitAsync();
            found = await Retry.ReadAsync(() => portal.LookupAsync(claim), ct);
            if (found != "Match") return new(claim.Reference, "Review", "Submission could not be verified");
            journal.Write(claim, "Complete");
            return new(claim.Reference, "Registered", "Verified new record");
        }
        catch (Exception ex)
        {
            // Never log raw exception messages, page contents or credentials.
            return new(claim.Reference, intent ? "Review" : "Failed", ex.GetType().Name);
        }
    }
}
