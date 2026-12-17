using System.Text.Json;
namespace Rpa.Bot.Core;

// One process per state directory. Persist intent before submitting a write.
public sealed class Journal(string folder)
{
    public sealed record Entry(string Fingerprint, string State);
    private string PathFor(Claim claim) => Path.Combine(folder, claim.Reference + ".json");
    public Entry? Read(Claim claim) => File.Exists(PathFor(claim))
        ? JsonSerializer.Deserialize<Entry>(File.ReadAllText(PathFor(claim))) ?? throw new IOException("Invalid state") : null;
    public void Write(Claim claim, string state)
    {
        var path = PathFor(claim);
        var temp = path + ".tmp";
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, new Entry(claim.Fingerprint(), state));
            stream.Flush(true);
        }
        File.Move(temp, path, true);
    }
}
