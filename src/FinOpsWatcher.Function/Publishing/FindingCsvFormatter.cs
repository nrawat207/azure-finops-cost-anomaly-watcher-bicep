using System.Globalization;
using System.Text;
using FinOpsWatcher.Function.Models;

namespace FinOpsWatcher.Function.Publishing;

/// <summary>RFC 4180 CSV for findings, with a guard against spreadsheet formula injection.</summary>
public static class FindingCsvFormatter
{
    public const string Header =
        "id,name,resourceType,category,subscriptionId,resourceGroup,location,skuOrSize,ageDays,sizeGb,estimatedMonthlyCostUsd,costSource,confidence,reason,recommendation";

    public static string Format(ScanResult result)
    {
        var sb = new StringBuilder();
        sb.Append(Header).Append("\r\n");
        foreach (var f in result.Findings)
        {
            sb.Append(string.Join(',',
                Cell(f.Id),
                Cell(f.Name),
                Cell(f.ResourceType),
                Cell(f.Category.ToString()),
                Cell(f.SubscriptionId),
                Cell(f.ResourceGroup),
                Cell(f.Location),
                Cell(f.SkuOrSize),
                f.AgeDays?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                f.SizeGb?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                f.EstimatedMonthlyCostUsd.ToString("0.00", CultureInfo.InvariantCulture),
                Cell(f.CostSource),
                Cell(f.Confidence.ToString()),
                Cell(f.Reason),
                Cell(f.Recommendation)));
            sb.Append("\r\n");
        }

        return sb.ToString();
    }

    /// <summary>Quotes a value when needed. Values starting with = + - @ get a leading apostrophe.</summary>
    internal static string Cell(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Length > 0 && "=+-@".Contains(text[0]))
        {
            text = "'" + text;
        }

        if (text.IndexOfAny([',', '"', '\r', '\n']) < 0)
        {
            return text;
        }

        return "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }
}
