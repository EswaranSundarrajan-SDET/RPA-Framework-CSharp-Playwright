using Microsoft.Playwright;
using Rpa.Bot.Core;
using Rpa.Bot.Pages;
using Rpa.Framework.Browser;
namespace Rpa.Bot.Workflows;
public sealed class ClaimWorkflow(IBrowser browser, Settings settings, Journal journal)
{
    public async Task<Outcome> RunAsync(Claim claim, CancellationToken ct)
    {
        // Assume ambiguity until a state read succeeds; corrupted state must not permit another submission.
        var intent = true;
        try
        {
            ct.ThrowIfCancellationRequested();
            var previous = journal.Read(claim);
            if (previous is not null && previous.Fingerprint != claim.Fingerprint())
                return new(claim.Reference, "Review", "Reference reused with different input");
            intent = previous is not null;
            await using var context = await BrowserContexts.CreateAsync(browser, settings.BaseUrl, settings.TimeoutMs);
            var portal = new ClaimsPage(await context.NewPageAsync(), settings);
            var found = await Retry.ReadAsync(() => portal.LookupAsync(claim), ct);
            if (found == "Match") { journal.Write(claim, "Complete"); return new(claim.Reference, "AlreadyRegistered", "Verified existing record"); }
            if (found == "Conflict" || previous is not null)
                return new(claim.Reference, "Review", "Conflict or previous intent requires reconciliation");
            await portal.FillAsync(claim);
            ct.ThrowIfCancellationRequested();
            intent = true;
            journal.Write(claim, "Pending");
            // The business write has no automatic retry, including when the browser loses its response.
            await portal.SubmitAsync();
            found = await Retry.ReadAsync(() => portal.LookupAsync(claim), ct);
            if (found != "Match") return new(claim.Reference, "Review", "Submission could not be verified");
            journal.Write(claim, "Complete");
            return new(claim.Reference, "Registered", "Verified new record");
        }
        catch (Exception ex)
        {
            return new(claim.Reference, intent ? "Review" : "Failed", ex.GetType().Name);
        }
    }
}
