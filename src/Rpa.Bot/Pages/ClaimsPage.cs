using Microsoft.Playwright;
using Rpa.Bot.Core;
using System.Globalization;
namespace Rpa.Bot.Pages;
public sealed class ClaimsPage(IPage page, Settings settings)
{
    // Lookup is read-only and checks the complete expected business record.
    public async Task<string> LookupAsync(Claim claim)
    {
        var response = await page.GotoAsync(new Uri(settings.BaseUrl, "claims/" + Uri.EscapeDataString(claim.Reference)).AbsoluteUri);
        if (response?.Status == 404) return "Missing";
        if (response?.Status != 200) throw new InvalidOperationException("Lookup failed");
        var reference = await page.GetByTestId("reference").InnerTextAsync();
        var policy = await page.GetByTestId("policy").InnerTextAsync();
        var amount = await page.GetByTestId("amount").InnerTextAsync();
        return reference == claim.Reference && policy == claim.Policy && amount == claim.Amount.ToString("F2", CultureInfo.InvariantCulture) ? "Match" : "Conflict";
    }
    public async Task FillAsync(Claim claim)
    {
        var response = await page.GotoAsync(settings.BaseUrl.AbsoluteUri);
        if (response?.Status != 200) throw new InvalidOperationException("Portal unavailable");
        await page.GetByLabel("Reference").FillAsync(claim.Reference);
        await page.GetByLabel("Policy").FillAsync(claim.Policy);
        await page.GetByLabel("Amount").FillAsync(claim.Amount.ToString("F2", CultureInfo.InvariantCulture));
    }
    // Do not retry this click blindly; reconcile the transaction instead.
    public async Task SubmitAsync() => await page.GetByRole(AriaRole.Button, new() { Name = "Register claim", Exact = true }).ClickAsync();
}
