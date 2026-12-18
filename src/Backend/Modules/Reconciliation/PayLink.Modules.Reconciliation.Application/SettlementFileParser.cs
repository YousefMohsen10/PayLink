using System.Globalization;
using System.Text.Json;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Application;

public sealed class SettlementFileParser : ISettlementFileParser
{
    private static readonly string[] ReferenceHeaders = ["paymentreference", "reference", "transactionreference"];
    private static readonly string[] AmountHeaders = ["amount", "settledamount"];
    private static readonly string[] DateHeaders = ["settledatutc", "settledat", "settlementdate", "date"];
    private static readonly string[] StatusHeaders = ["status", "settlementstatus"];

    public IReadOnlyList<SettlementRecord> Parse(Stream content, string fileName, string billerCode)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(billerCode);

        using var reader = new StreamReader(content, leaveOpen: true);
        var text = reader.ReadToEnd();
        var extension = Path.GetExtension(fileName);
        return extension.Equals(".json", StringComparison.OrdinalIgnoreCase)
            ? ParseJson(text, billerCode)
            : extension.Equals(".csv", StringComparison.OrdinalIgnoreCase)
                ? ParseCsv(text, billerCode)
                : throw new FormatException("Settlement files must use .csv or .json format.");
    }

    private static IReadOnlyList<SettlementRecord> ParseJson(string text, string billerCode)
    {
        using var document = JsonDocument.Parse(text);
        var rows = document.RootElement.ValueKind == JsonValueKind.Array
            ? document.RootElement.EnumerateArray().ToArray()
            : TryGetProperty(document.RootElement, "records", out var records) && records.ValueKind == JsonValueKind.Array
                ? records.EnumerateArray().ToArray()
                : throw new FormatException("JSON settlement must be an array or contain a 'records' array.");

        return rows.Select(row => new SettlementRecord(
            GetString(row, "billerCode") ?? billerCode,
            RequiredString(row, "paymentReference", "reference", "transactionReference"),
            ParseAmount(RequiredString(row, "amount", "settledAmount")),
            ParseDate(RequiredString(row, "settledAtUtc", "settledAt", "settlementDate", "date")),
            GetString(row, "status") ?? "Settled",
            GetString(row, "currencyCode") ?? "EGP")).ToArray();
    }

    private static IReadOnlyList<SettlementRecord> ParseCsv(string text, string billerCode)
    {
        var lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 1) throw new FormatException("CSV settlement file is empty.");
        var headers = SplitCsvLine(lines[0]).Select(Normalize).ToArray();
        var rows = new List<SettlementRecord>();
        for (var i = 1; i < lines.Length; i++)
        {
            var values = SplitCsvLine(lines[i]);
            if (values.Count != headers.Length) throw new FormatException($"CSV row {i + 1} has {values.Count} values; expected {headers.Length}.");
            var map = headers.Select((header, index) => (header, value: values[index])).ToDictionary(x => x.header, x => x.value);
            string Find(string[] aliases, bool required = true)
            {
                foreach (var alias in aliases) if (map.TryGetValue(alias, out var value) && !string.IsNullOrWhiteSpace(value)) return value.Trim();
                if (!required) return string.Empty;
                throw new FormatException($"CSV row {i + 1} is missing required column '{aliases[0]}'.");
            }
            rows.Add(new SettlementRecord(
                Find(["billercode"], false) is { Length: > 0 } code ? code : billerCode,
                Find(ReferenceHeaders), ParseAmount(Find(AmountHeaders)), ParseDate(Find(DateHeaders)),
                Find(StatusHeaders, false) is { Length: > 0 } status ? status : "Settled",
                Find(["currencycode", "currency"], false) is { Length: > 0 } currency ? currency : "EGP"));
        }
        return rows;
    }

    private static List<string> SplitCsvLine(string line)
    {
        var fields = new List<string>(); var field = new System.Text.StringBuilder(); var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"' && quoted && i + 1 < line.Length && line[i + 1] == '"') { field.Append('"'); i++; }
            else if (c == '"') quoted = !quoted;
            else if (c == ',' && !quoted) { fields.Add(field.ToString()); field.Clear(); }
            else field.Append(c);
        }
        if (quoted) throw new FormatException("CSV contains an unterminated quoted field.");
        fields.Add(field.ToString());
        return fields;
    }

    private static decimal ParseAmount(string value) => decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) && amount >= 0
        ? amount : throw new FormatException($"Invalid settlement amount '{value}'.");
    private static DateTimeOffset ParseDate(string value) => DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date)
        ? date.ToUniversalTime() : throw new FormatException($"Invalid settlement date '{value}'.");
    private static string Normalize(string value) => new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    private static string? GetString(JsonElement row, string name) => TryGetProperty(row, name, out var property) ? property.ToString() : null;
    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
            foreach (var property in element.EnumerateObject())
                if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) { value = property.Value; return true; }
        value = default;
        return false;
    }
    private static string RequiredString(JsonElement row, params string[] names) => names.Select(n => GetString(row, n)).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim()
        ?? throw new FormatException($"JSON settlement row is missing '{names[0]}'.");
}
