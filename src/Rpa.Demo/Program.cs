using System.Collections.Concurrent;
using System.Net;
using System.Globalization;

// Local, synthetic claims portal. The server is intentionally in-memory.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var claims = new ConcurrentDictionary<string, DemoClaim>();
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
    var form = await request.ReadFormAsync();
    var id = form["reference"].ToString();
    var policy = form["policy"].ToString();
    if (!System.Text.RegularExpressions.Regex.IsMatch(id, "^DEMO-[A-Z0-9-]{1,40}$") ||
        policy != "DEMO-POLICY" || !decimal.TryParse(form["amount"].ToString(), NumberStyles.Number,
        CultureInfo.InvariantCulture, out var amount) || amount <= 0 || amount > 10000)
        return Results.BadRequest("Invalid synthetic claim");
    var proposed = new DemoClaim(id, policy, amount);
    var existing = claims.GetOrAdd(id, proposed);
    if (existing != proposed) return Results.Conflict("Reference already exists with different data");
    return Results.Redirect("/claims/" + Uri.EscapeDataString(id));
});
app.MapGet("/claims/{id}", (string id) => {
    if (!claims.TryGetValue(id, out var claim)) return Results.NotFound();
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
