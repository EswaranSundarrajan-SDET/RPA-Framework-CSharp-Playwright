using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Playwright;
using Rpa.Bot.Core;
using Rpa.Bot.Workflows;

try
{
    if (args.Length > 1 || (args.Length == 1 && args[0] != "--execute"))
        throw new ArgumentException("Usage: Rpa.Bot [--execute]");
    var execute = args.Length == 1;
    var settings = Settings.Load();
    var input = Environment.GetEnvironmentVariable("RPA_INPUT") ?? "data/claims.json";
    var state = Environment.GetEnvironmentVariable("RPA_STATE") ?? "state";
    var output = Path.Combine(Environment.GetEnvironmentVariable("RPA_REPORTS") ?? "reports", Guid.NewGuid().ToString("N"));
    var claims = JsonSerializer.Deserialize<Claim[]>(await File.ReadAllTextAsync(input), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? throw new ArgumentException("Invalid input");
    if (claims.Length is < 1 or > 1000 || claims.Any(c => c is null || !c.IsValid()) || claims.Select(c => c.Reference).Distinct(StringComparer.Ordinal).Count() != claims.Length)
        throw new ArgumentException("Invalid, empty, excessive or duplicate synthetic records");
    if (!execute)
    {
        Report.Save(output, claims.Select(c => new Outcome(c.Reference, "DryRun", "Validated; no browser or transaction")).ToArray());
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
    var results = new ConcurrentBag<Outcome>();
    await Parallel.ForEachAsync(claims, new ParallelOptions { MaxDegreeOfParallelism = settings.Workers }, async (claim, _) => {
        var result = cancellation.IsCancellationRequested ? new Outcome(claim.Reference, "Skipped", "Cancellation requested") : await workflow.RunAsync(claim, cancellation.Token);
        results.Add(result);
        Console.WriteLine(JsonSerializer.Serialize(result));
    });
    Report.Save(output, results.OrderBy(x => x.Reference, StringComparer.Ordinal).ToArray());
    Console.WriteLine($"Report: {output}");
    return results.Any(x => x.Status is not ("Registered" or "AlreadyRegistered")) ? 1 : 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Fatal error: {ex.GetType().Name}. Check input, settings, browser installation and state directory.");
    return 2;
}
