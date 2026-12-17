using System.Net;
using System.Text.Json;
namespace Rpa.Bot.Core;
public static class Report
{
    public static void Save(string folder, IReadOnlyList<Outcome> results)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "report.json"), JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
        var rows = string.Join("", results.Select(x => $"<tr><td>{WebUtility.HtmlEncode(x.Reference)}</td><td>{WebUtility.HtmlEncode(x.Status)}</td><td>{WebUtility.HtmlEncode(x.Detail)}</td></tr>"));
        File.WriteAllText(Path.Combine(folder, "report.html"), $"<!doctype html><html lang='en'><meta charset='utf-8'><title>RPA results</title><style>body{{font:16px system-ui;margin:2rem}}table{{border-collapse:collapse}}td,th{{border:1px solid #aaa;padding:.6rem}}</style><h1>Claims automation report</h1><p>Records: {results.Count}</p><table><thead><tr><th>Reference</th><th>Status</th><th>Detail</th></tr></thead><tbody>{rows}</tbody></table></html>");
    }
}
