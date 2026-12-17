using System.Net;
using System.Globalization;
using System.Text.Json;

// Durable synthetic-only claim store. One local portal instance per storage directory.
var builder = WebApplication.CreateBuilder(args);
var store = Environment.GetEnvironmentVariable("RPA_DEMO_STORE") ?? "demo-state";
Directory.CreateDirectory(store);
using var storeLock = new FileStream(Path.Combine(store, ".lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
var app = builder.Build();
var gate = new object();
bool ValidId(string id) => System.Text.RegularExpressions.Regex.IsMatch(id, "^DEMO-[A-Z0-9-]{1,40}$");
string ClaimPath(string id) => Path.Combine(store, id + ".json");
DemoClaim? ReadClaim(string id) => File.Exists(ClaimPath(id))
    ? JsonSerializer.Deserialize<DemoClaim>(File.ReadAllText(ClaimPath(id))) ?? throw new IOException("Corrupt claim store") : null;
app.Use(async (context, next) =>
{
    var remote = context.Connection.RemoteIpAddress;
    if (remote is null || !IPAddress.IsLoopback(remote)) { context.Response.StatusCode = 403; return; }
    await next();
});
app.MapGet("/", () => Results.Content("""
<!doctype html><html lang="en"><meta charset="utf-8"><title>Demo Claims</title>
<h1>Register a synthetic claim</h1>
<form method="post" action="/claims">
<label>Reference <input name="reference" required></label>
<label>Policy <input name="policy" required></label>
<label>Amount <input name="amount" type="number" step="0.01" min="0.01" required></label>
<button type="submit">Register claim</button></form>
</html>
""", "text/html"));
app.MapPost("/claims", async (HttpRequest request) => {
    if (request.ContentLength is > 8192 || !request.HasFormContentType) return Results.BadRequest("Invalid form");
    var form = await request.ReadFormAsync();
    var id = form["reference"].ToString();
    var policy = form["policy"].ToString();
    if (!ValidId(id) || policy != "DEMO-POLICY" ||
        !decimal.TryParse(form["amount"].ToString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount)
        || amount <= 0 || amount > 10000 || decimal.Round(amount, 2) != amount)
        return Results.BadRequest("Invalid synthetic claim");
    var proposed = new DemoClaim(id, policy, amount);
    lock (gate)
    {
        var existing = ReadClaim(id);
        if (existing is not null && existing != proposed) return Results.Conflict("Reference already exists with different data");
        if (existing is null)
        {
            var temp = ClaimPath(id) + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    JsonSerializer.Serialize(stream, proposed);
                    stream.Flush(true);
                }
                File.Move(temp, ClaimPath(id), false);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
    return Results.Redirect("/claims/" + Uri.EscapeDataString(id));
});
app.MapGet("/claims/{id}", (string id) => {
    if (!ValidId(id)) return Results.NotFound();
    DemoClaim? claim;
    lock (gate) { claim = ReadClaim(id); }
    if (claim is null) return Results.NotFound();
    return Results.Content($"""
<!doctype html><html lang="en"><meta charset="utf-8"><title>Registered</title>
<h1>Claim registered</h1><p data-testid="reference">{WebUtility.HtmlEncode(claim.Reference)}</p>
<p data-testid="policy">{WebUtility.HtmlEncode(claim.Policy)}</p>
<p data-testid="amount">{claim.Amount.ToString("F2", CultureInfo.InvariantCulture)}</p></html>
""", "text/html");
});
app.MapGet("/health", () => Results.Ok("ready"));
app.Run();
record DemoClaim(string Reference, string Policy, decimal Amount);
