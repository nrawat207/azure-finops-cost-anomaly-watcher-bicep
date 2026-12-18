using System.Text.Json;

namespace FinOpsWatcher.Function.Detectors;

/// <summary>Typed accessors for a single Resource Graph row. Missing or mistyped columns return null.</summary>
internal static class ArgRow
{
    public static string? Text(this JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    public static int? Int32(this JsonElement row, string name)
    {
        if (row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
        {
            return number;
        }

        return null;
    }

    public static IReadOnlyDictionary<string, string> Tags(this JsonElement row)
    {
        var tags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (row.TryGetProperty("tags", out var element) && element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.String)
                {
                    tags[property.Name] = property.Value.GetString() ?? string.Empty;
                }
            }
        }

        return tags;
    }
}
