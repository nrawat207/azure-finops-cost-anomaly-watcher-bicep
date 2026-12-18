namespace FinOpsWatcher.Function.Options;

public sealed class AlertOptions
{
    public const string SectionName = "Alerts";

    /// <summary>Optional Teams incoming webhook. Treated as a secret: never logged.</summary>
    public string? TeamsWebhookUrl { get; set; }

    /// <summary>Findings below this monthly USD estimate are not alerted.</summary>
    public decimal MinMonthlyCostUsdToAlert { get; set; } = 5;
}

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>Storage account for report output. Empty disables report writing.</summary>
    public string? AccountName { get; set; }

    public string ReportsContainer { get; set; } = "finops-reports";
}
