using System.Net;
using System.Text.Json;
using Rpa.Framework.Storage;
namespace Rpa.Bot.Core;
public static class Report
{
    public static void Save(string folder, IReadOnlyList<Outcome> results, DateTimeOffset started)
    {
        Directory.CreateDirectory(folder);
        var summary = results.GroupBy(x => x.Status).ToDictionary(g => g.Key, g => g.Count());
        var elapsed = DateTimeOffset.UtcNow - started;
        AtomicFile.Write(Path.Combine(folder, "report.json"), s => JsonSerializer.Serialize(s, results, new JsonSerializerOptions { WriteIndented = true }));
        AtomicFile.Write(Path.Combine(folder, "summary.json"), s => JsonSerializer.Serialize(s,
            new { StartedUtc = started, FinishedUtc = DateTimeOffset.UtcNow, DurationMs = elapsed.TotalMilliseconds, Total = results.Count, Counts = summary }));
        var rows = string.Join("", results.Select(x => $"<tr><td>{WebUtility.HtmlEncode(x.Reference)}</td><td>{WebUtility.HtmlEncode(x.Status)}</td><td>{WebUtility.HtmlEncode(x.Detail)}</td></tr>"));
        var totals = string.Join(" | ", summary.Select(x => $"{WebUtility.HtmlEncode(x.Key)}: {x.Value}"));
        AtomicFile.Write(Path.Combine(folder, "report.html"), s =>
        {
            using var writer = new StreamWriter(s, leaveOpen: true);
            writer.Write($"<!doctype html><html lang='en'><meta charset='utf-8'><title>RPA results</title><style>body{{font:16px system-ui;margin:2rem}}table{{border-collapse:collapse}}td,th{{border:1px solid #aaa;padding:.6rem}}</style><h1>Claims automation report</h1><p>Records: {results.Count} | {totals}</p><table><thead><tr><th>Reference</th><th>Status</th><th>Detail</th></tr></thead><tbody>{rows}</tbody></table></html>");
        });
    }
}
