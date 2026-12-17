namespace Rpa.Framework.Storage;
public static class AtomicFile
{
    // Flush the temporary file before replacing a destination in the same directory.
    // This is local storage, not a distributed database or power-loss guarantee.
    public static void Write(string path, Action<Stream> write)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                write(stream);
                stream.Flush(true);
            }
            File.Move(temp, path, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
