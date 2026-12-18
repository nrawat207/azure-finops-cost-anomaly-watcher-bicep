namespace FinOpsWatcher.Function.Options;

public sealed class ScanOptions
{
    public const string SectionName = "Scan";

    /// <summary>Empty means every subscription the identity can read.</summary>
    public List<string> SubscriptionIds { get; set; } = [];

    public int OrphanedDiskMinAgeDays { get; set; } = 7;

    public IdleVmOptions IdleVm { get; set; } = new();

    /// <summary>Resources carrying this tag (any value) are never reported.</summary>
    public string ExemptTagName { get; set; } = "finops-exempt";

    /// <summary>Empty means every registered detector runs.</summary>
    public List<string> EnabledDetectors { get; set; } = [];
}

public sealed class IdleVmOptions
{
    public int LookbackDays { get; set; } = 7;

    /// <summary>Average CPU (%) at or below which a VM is considered idle.</summary>
    public double AvgCpuPercentThreshold { get; set; } = 5;

    /// <summary>Maximum CPU (%) at or below which a VM is considered idle.</summary>
    public double MaxCpuPercentThreshold { get; set; } = 15;

    /// <summary>Network bytes per second at or below which a VM is considered idle.</summary>
    public double NetworkBytesPerSecThreshold { get; set; } = 1000;

    /// <summary>Maximum number of VMs whose metrics are queried at the same time.</summary>
    public int MaxConcurrency { get; set; } = 8;

    /// <summary>When true, VMs tagged <c>environment=prod</c> are not evaluated.</summary>
    public bool SkipProdTagged { get; set; }
}
