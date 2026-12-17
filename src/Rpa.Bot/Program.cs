using System.Text.Json;
using Microsoft.Playwright;
using Rpa.Bot.Core;
using Rpa.Bot.Workflows;
using Rpa.Framework.Execution;

try
{
    var started = DateTimeOffset.UtcNow;
    if (args.Length > 1 || (args.Length == 1 && args[0] != "--execute"))
        throw new ArgumentException("Usage: Rpa.Bot [--execute]");
    var execute = args.Length == 1;
    var settings = Settings.Load();
    var input = Environment.GetEnvironmentVariable("RPA_INPUT") ?? "data/claims.json";
    var state = Environment.GetEnvironmentVariable("RPA_STATE") ?? "state";
    var output = Path.Combine(Environment.GetEnvironmentVariable("RPA_REPORTS") ?? "reports", Guid.NewGuid().ToString("N"));
    var claims = await InputReader.ReadAsync(input);
    if (!execute)
    {
        Report.Save(output, claims.Select(c => new Outcome(c.Reference, "DryRun", "Validated; no browser or transaction")).ToArray(), started);
        Console.WriteLine($"Dry run: {claims.Length} records; report: {output}");
        return 0;
    }
    Directory.CreateDirectory(state);
    using var processLock = new FileStream(Path.Combine(state, ".lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    using var cancellation = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancellation.Cancel(); };
    using var playwright = await Playwright.CreateAsync();
    await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = settings.Headless });
    var workflow = new ClaimWorkflow(browser, settings, new Journal(state));
    var results = await BatchRunner.RunAsync<Claim,Outcome>(claims, settings.Workers,
        async (claim, ct) => {
            var result = await workflow.RunAsync(claim, ct);
            Console.WriteLine(JsonSerializer.Serialize(result));
            return result;
        }, claim => new Outcome(claim.Reference, "Skipped", "Cancellation requested"), cancellation.Token);
    Report.Save(output, results, started);
    Console.WriteLine($"Report: {output}");
    return results.Any(x => x.Status is not ("Registered" or "AlreadyRegistered")) ? 1 : 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Fatal error: {ex.GetType().Name}. Check input, settings, browser installation and state directory.");
    return 2;
}
