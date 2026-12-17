using Microsoft.Playwright;
using Rpa.Framework.Execution;
namespace Rpa.Bot.Core;
public static class Retry
{
    public static Task<T> ReadAsync<T>(Func<Task<T>> operation, CancellationToken ct) =>
        ReadRetry.RunAsync(operation, ex => ex is PlaywrightException or System.TimeoutException, 3, ct);
}
