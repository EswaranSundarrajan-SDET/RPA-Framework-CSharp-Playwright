using Rpa.Framework.Execution;
using Rpa.Framework.Storage;
using Rpa.Bot.Core;
static void Check(bool condition, string name) { if (!condition) throw new Exception(name); Console.WriteLine("PASS " + name); }
int attempts = 0;
var result = await ReadRetry.RunAsync(() => ++attempts < 3 ? Task.FromException<int>(new TimeoutException()) : Task.FromResult(7),
    ex => ex is TimeoutException, 3, CancellationToken.None);
Check(result == 7 && attempts == 3, "Transient read retry");
attempts = 0;
try { await ReadRetry.RunAsync<int>(() => { attempts++; throw new InvalidOperationException(); }, ex => ex is TimeoutException, 3, CancellationToken.None); }
catch (InvalidOperationException) { }
Check(attempts == 1, "Non-transient error not retried");
var active = 0; var peak = 0; var sync = new object();
var batch = await BatchRunner.RunAsync<int,int>(Enumerable.Range(1,12).ToArray(), 3, async (i, ct) =>
{
    lock (sync) { active++; peak = Math.Max(peak,active); }
    await Task.Delay(50,ct);
    lock (sync) { active--; }
    return i * 2;
}, _ => -1, CancellationToken.None);
Check(peak is > 1 and <= 3 && batch.SequenceEqual(Enumerable.Range(1,12).Select(i => i * 2)), "Bounded parallelism and ordered results");
using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
Check((await BatchRunner.RunAsync<int,int>(new[] {1,2}, 2, (i, ct) => throw new Exception("Must not execute"), _ => -1, cancelled.Token)).All(i => i == -1), "Pre-cancelled batch");
var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
try
{
    var file = Path.Combine(dir,"test.txt");
    AtomicFile.Write(file,s => s.WriteByte(42));
    try { AtomicFile.Write(file,s => { s.WriteByte(1); throw new IOException("simulated failure"); }); }
    catch (IOException) { }
    Check(File.ReadAllBytes(file).SequenceEqual(new byte[] {42}) && Directory.GetFiles(dir,"*.tmp").Length == 0, "Atomic replacement failure preserves prior data");
    var journal = new Journal(dir); var claim = new Claim("DEMO-TEST","DEMO-POLICY",12);
    journal.Write(claim,"Pending");
    Check(journal.Read(claim)?.State == "Pending", "Pending intent persisted");
    journal.Write(claim,"Complete");
    Check(journal.Read(claim)?.Fingerprint == claim.Fingerprint(), "Completion persisted");
    File.WriteAllText(Path.Combine(dir,"DEMO-TEST.json"),"{}");
    bool rejected = false; try { journal.Read(claim); } catch (IOException) { rejected = true; }
    Check(rejected, "Corrupt journal rejected");
    var csv = Path.Combine(dir,"claims.csv");
    File.WriteAllText(csv,"reference,policy,amount\nDEMO-CSV,DEMO-POLICY,12.50\n");
    Check((await InputReader.ReadAsync(csv)).Single().Amount == 12.50m, "CSV input");
    File.AppendAllText(csv,"DEMO-CSV,DEMO-POLICY,12.50\n");
    rejected = false; try { await InputReader.ReadAsync(csv); } catch (ArgumentException) { rejected = true; }
    Check(rejected,"Duplicate input rejected");
}
finally { Directory.Delete(dir,true); }
Console.WriteLine("Framework checks passed");
