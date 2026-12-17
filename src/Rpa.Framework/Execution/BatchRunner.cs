using System.Collections.Concurrent;
namespace Rpa.Framework.Execution;

// A bounded batch runner. Each item owns its own resources; cancellation records items not started.
public static class BatchRunner
{
    public static async Task<TOut[]> RunAsync<TIn,TOut>(IReadOnlyList<TIn> items, int workers,
        Func<TIn,CancellationToken,Task<TOut>> execute, Func<TIn,TOut> skipped,
        CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfLessThan(workers, 1);
        var results = new ConcurrentDictionary<int,TOut>();
        await Parallel.ForEachAsync(Enumerable.Range(0, items.Count),
            new ParallelOptions { MaxDegreeOfParallelism = workers }, async (index, _) =>
            {
                results[index] = cancellation.IsCancellationRequested
                    ? skipped(items[index]) : await execute(items[index], cancellation);
            });
        return Enumerable.Range(0, items.Count).Select(i => results[i]).ToArray();
    }
}
