namespace Rpa.Framework.Execution;
public static class ReadRetry
{
    // Retry only operations whose repeatability has been established by the caller.
    public static async Task<T> RunAsync<T>(Func<Task<T>> operation, Func<Exception,bool> transient,
        int maxAttempts, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxAttempts, 5);
        for (int attempt = 1; ; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            try { return await operation(); }
            catch (Exception ex) when (attempt < maxAttempts && transient(ex))
            { await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt), ct); }
        }
    }
}
