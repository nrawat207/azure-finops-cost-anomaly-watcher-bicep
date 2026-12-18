using System.Collections.Concurrent;

namespace FinOpsWatcher.Function.Queries;

/// <summary>Loads the KQL files that are compiled into the assembly as embedded resources.</summary>
public static class KqlQueries
{
    public const string OrphanedDisks = "orphaned-disks.kql";
    public const string OrphanedPublicIps = "orphaned-public-ips.kql";
    public const string OrphanedNics = "orphaned-nics.kql";
    public const string StoppedNotDeallocatedVms = "stopped-not-deallocated-vms.kql";
    public const string RunningVms = "running-vms.kql";

    private static readonly ConcurrentDictionary<string, string> Cache = new(StringComparer.Ordinal);

    public static string Load(string fileName) => Cache.GetOrAdd(fileName, Read);

    private static string Read(string fileName)
    {
        using var stream = typeof(KqlQueries).Assembly.GetManifestResourceStream(fileName)
            ?? throw new InvalidOperationException($"Embedded KQL query '{fileName}' was not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
