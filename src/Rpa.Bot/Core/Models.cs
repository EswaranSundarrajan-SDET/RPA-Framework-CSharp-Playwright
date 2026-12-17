using System.Text.RegularExpressions;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Rpa.Bot.Core;
public sealed record Claim(string Reference, string Policy, decimal Amount)
{
    // Reject non-demo data before any browser transaction is attempted.
    public bool IsValid() => Reference is not null && Regex.IsMatch(Reference, "^DEMO-[A-Z0-9-]{1,40}$") &&
        Policy == "DEMO-POLICY" && Amount > 0 && Amount <= 10000 && decimal.Round(Amount, 2) == Amount;
    public string Fingerprint() => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
        $"{Reference}|{Policy}|{Amount.ToString("F2", CultureInfo.InvariantCulture)}")));
}
public sealed record Outcome(string Reference, string Status, string Detail);
public sealed record Settings(Uri BaseUrl, int Workers, int TimeoutMs, bool Headless)
{
    public static Settings Load()
    {
        var url = new Uri(Environment.GetEnvironmentVariable("RPA_BASE_URL") ?? "http://127.0.0.1:5075/");
        if (!url.IsLoopback || url.Scheme is not ("http" or "https") || url.UserInfo.Length != 0 ||
            url.AbsolutePath != "/" || url.Query.Length != 0 || url.Fragment.Length != 0)
            throw new ArgumentException("This demo accepts a loopback origin only.");
        var workers = int.Parse(Environment.GetEnvironmentVariable("RPA_WORKERS") ?? "2");
        var timeout = int.Parse(Environment.GetEnvironmentVariable("RPA_TIMEOUT_MS") ?? "15000");
        if (workers is < 1 or > 8 || timeout is < 1000 or > 60000) throw new ArgumentException("Invalid settings range.");
        return new(url, workers, timeout, !string.Equals(Environment.GetEnvironmentVariable("RPA_HEADLESS"), "false", StringComparison.OrdinalIgnoreCase));
    }
}
