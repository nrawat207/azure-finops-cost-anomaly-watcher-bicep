using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace FinOpsWatcher.Function.Options;

/// <summary>Validates <see cref="ScanOptions"/> at startup so misconfiguration fails fast.</summary>
public sealed class ScanOptionsValidator : IValidateOptions<ScanOptions>
{
    public ValidateOptionsResult Validate(string? name, ScanOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.ExemptTagName))
        {
            failures.Add("Scan:ExemptTagName must not be empty.");
        }

        if (options.OrphanedDiskMinAgeDays < 0)
        {
            failures.Add("Scan:OrphanedDiskMinAgeDays must be zero or greater.");
        }

        foreach (var id in options.SubscriptionIds)
        {
            if (!Guid.TryParse(id, out _))
            {
                failures.Add($"Scan:SubscriptionIds contains an invalid subscription id '{id}'.");
            }
        }

        var idle = options.IdleVm;
        if (idle.LookbackDays is < 1 or > 90)
        {
            failures.Add("Scan:IdleVm:LookbackDays must be between 1 and 90.");
        }

        if (idle.AvgCpuPercentThreshold > idle.MaxCpuPercentThreshold)
        {
            failures.Add("Scan:IdleVm:AvgCpuPercentThreshold must not exceed MaxCpuPercentThreshold.");
        }

        if (idle.NetworkBytesPerSecThreshold < 0)
        {
            failures.Add("Scan:IdleVm:NetworkBytesPerSecThreshold must be zero or greater.");
        }

        if (idle.MaxConcurrency is < 1 or > 64)
        {
            failures.Add("Scan:IdleVm:MaxConcurrency must be between 1 and 64.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}

/// <summary>Validates <see cref="AlertOptions"/>. The webhook is optional but must be an absolute HTTPS URL when set.</summary>
public sealed class AlertOptionsValidator : IValidateOptions<AlertOptions>
{
    public ValidateOptionsResult Validate(string? name, AlertOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.TeamsWebhookUrl))
        {
            return ValidateOptionsResult.Success;
        }

        return Uri.TryCreate(options.TeamsWebhookUrl, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("Alerts:TeamsWebhookUrl must be an absolute https URL when set.");
    }
}

/// <summary>Validates <see cref="StorageOptions"/> container naming rules (3-63 chars, lowercase letters, digits, hyphens).</summary>
public sealed partial class StorageOptionsValidator : IValidateOptions<StorageOptions>
{
    public ValidateOptionsResult Validate(string? name, StorageOptions options)
    {
        return ContainerNamePattern().IsMatch(options.ReportsContainer)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("Storage:ReportsContainer must be 3-63 characters of lowercase letters, digits or hyphens.");
    }

    [GeneratedRegex("^[a-z0-9](?:[a-z0-9-]{1,61})[a-z0-9]$")]
    private static partial Regex ContainerNamePattern();
}
