using Microsoft.Playwright;
namespace Rpa.Bot.Core;
public static class Retry
{
    // Only use for read-only or otherwise safely repeatable operations.
    public static async Task<T> ReadAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        for (int attempt = 1; ; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            try { return await operation(); }
            catch (PlaywrightException) when (attempt < 3) { await Task.Delay(250 * attempt, ct); }
            catch (System.TimeoutException) when (attempt < 3) { await Task.Delay(250 * attempt, ct); }
        }
    }
}
