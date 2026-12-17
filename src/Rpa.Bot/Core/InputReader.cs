using System.Globalization;
using System.Text.Json;
using Microsoft.VisualBasic.FileIO;
namespace Rpa.Bot.Core;
public static class InputReader
{
    // Support spreadsheet-exported CSV as well as JSON. Bound input before parsing.
    public static async Task<Claim[]> ReadAsync(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > 4 * 1024 * 1024) throw new ArgumentException("Input exceeds 4 MiB");
        Claim[] claims;
        if (Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase))
            claims = await JsonSerializer.DeserializeAsync<Claim[]>(stream,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? throw new ArgumentException("Invalid input");
        else if (Path.GetExtension(path).Equals(".csv", StringComparison.OrdinalIgnoreCase))
        {
            using var parser = new TextFieldParser(stream);
            parser.SetDelimiters(",");
            parser.HasFieldsEnclosedInQuotes = true;
            var header = parser.ReadFields();
            if (header is null || !header.SequenceEqual(new[] { "reference", "policy", "amount" }, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException("CSV header must be reference,policy,amount");
            var records = new List<Claim>();
            while (!parser.EndOfData)
            {
                var fields = parser.ReadFields();
                if (fields is null || fields.Length != 3 || records.Count >= 1000 ||
                    !decimal.TryParse(fields[2], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount))
                    throw new ArgumentException("Invalid CSV row");
                records.Add(new(fields[0], fields[1], amount));
            }
            claims = records.ToArray();
        }
        else throw new ArgumentException("Input must be JSON or CSV");
        if (claims.Length is < 1 or > 1000 || claims.Any(c => c is null || !c.IsValid()) ||
            claims.Select(c => c.Reference).Distinct(StringComparer.Ordinal).Count() != claims.Length)
            throw new ArgumentException("Invalid or duplicate synthetic input");
        return claims;
    }
}
