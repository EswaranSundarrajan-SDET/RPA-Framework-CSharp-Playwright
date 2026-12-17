using System.Text.Json;
using Rpa.Framework.Storage;
namespace Rpa.Bot.Core;
public sealed class Journal(string folder)
{
    public sealed record Entry(string Fingerprint, string State);
    private string PathFor(Claim claim) => Path.Combine(folder, claim.Reference + ".json");
    public Entry? Read(Claim claim)
    {
        var path = PathFor(claim);
        if (!File.Exists(path)) return null;
        var entry = JsonSerializer.Deserialize<Entry>(File.ReadAllText(path)) ?? throw new IOException("Invalid state");
        if (entry.State is not ("Pending" or "Complete") || entry.Fingerprint is null ||
            entry.Fingerprint.Length != 64 || !entry.Fingerprint.All(Uri.IsHexDigit))
            throw new IOException("Invalid state");
        return entry;
    }
    public void Write(Claim claim, string state)
    {
        if (state is not ("Pending" or "Complete")) throw new ArgumentException("Invalid state");
        AtomicFile.Write(PathFor(claim), stream => JsonSerializer.Serialize(stream, new Entry(claim.Fingerprint(), state)));
    }
}
